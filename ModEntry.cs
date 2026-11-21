using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;

namespace QuickStack
{
    public interface ILinkedChestsApi
    {
        void TriggerSort(Chest chest);
    }

    public class ModConfig
    {
        public SButton StackKey { get; set; } = SButton.Tab;
        public int Range { get; set; } = 5;
        public bool StackToWholeRoom { get; set; } = true;
        public bool ExcludeTools { get; set; } = true;
        public bool ExcludeWeapons { get; set; } = true;
        public bool ShowNotification { get; set; } = true;
        public bool EnableAnimation { get; set; } = true;
        public bool AutoSortLinkedChests { get; set; } = true;
        public bool DepositToEmptySlots { get; set; } = true;
        public bool EnableFavoriteLock { get; set; } = true;
        public SButton FavoriteKey { get; set; } = SButton.MouseMiddle;
    }

    public class FlyingItem
    {
        public Item Item { get; init; } = null!;
        public Vector2 StartPos { get; init; }
        public Vector2 TargetPos { get; init; }
        public Vector2 CurrentPos { get; set; }
        public float Alpha { get; set; } = 0f;
        public float Progress { get; set; } = 0f;
        public double StartTimeMs { get; init; }
        public GameLocation Location { get; init; } = null!;

        /// <summary>渐显阶段占比（0.3s / 1.0s = 0.3）</summary>
        public float FadeRatio { get; init; } = 0.3f;

        /// <summary>单精灵总时长（毫秒）</summary>
        public double TotalDurationMs { get; init; } = 1000;

        public int DisplayStack { get; init; }
    }

    public class ModEntry : Mod
    {
        private const string FavoriteKey = "Koko.QuickStack/Favorite";
        private static readonly Rectangle StarSourceRect = new(338, 400, 8, 8);

        private ModConfig config = null!;
        private List<FlyingItem> flyingItems = new();
        private ILinkedChestsApi? linkedChestsApi;

        private struct StackOp
        {
            public Item Item;
            public int Amount;
            public Vector2 ChestPos;
            public GameLocation Location;
        }

        // 动画时间参数（毫秒）
        private const int SingleSpriteDuration = 1000;    // 单精灵总时长
        private const int SpriteStaggerMs = 150;           // 同物品精灵间错开

        public override void Entry(IModHelper helper)
        {
            config = helper.ReadConfig<ModConfig>();
            helper.Events.Input.ButtonPressed += OnButtonPressed;
            helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
            helper.Events.Display.RenderedWorld += OnRenderedWorld;
            helper.Events.Display.RenderedActiveMenu += OnRenderedActiveMenu;

            helper.Events.GameLoop.GameLaunched += (_, _) =>
            {
                // 与上文：Entry 已完成事件注册，此时所有 Mod 已加载完毕
                // 作用：优先获取精致存储 API，未安装时回退旧版 Linked Chests 以联动跨箱整理
                linkedChestsApi = helper.ModRegistry.GetApi<ILinkedChestsApi>("Koko.RefinedStorage")
                    ?? helper.ModRegistry.GetApi<ILinkedChestsApi>("Koko.LinkedChests");
                if (linkedChestsApi != null)
                    Monitor.Log("检测到联排存储 Mod，一键堆叠后将自动触发联排整理。", LogLevel.Info);
            };
        }

        // ═══════════════════════════════════════════════════════════
        // 输入处理
        // ═══════════════════════════════════════════════════════════

        private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
        {
            if (!Context.IsWorldReady) return;

            if (e.Button == config.StackKey && Context.IsPlayerFree)
            {
                DoQuickStack();
                return;
            }

            if (config.EnableFavoriteLock && e.Button == config.FavoriteKey)
                ToggleFavorite(e.Cursor.ScreenPixels);
        }

        private void ToggleFavorite(Vector2 mousePos)
        {
            var inv = GetPlayerInventoryMenu();
            if (inv == null) return;

            for (int i = 0; i < inv.inventory.Count; i++)
            {
                var slot = inv.inventory[i];
                if (!slot.containsPoint((int)mousePos.X, (int)mousePos.Y))
                    continue;

                if (i >= inv.actualInventory.Count) continue;
                var item = inv.actualInventory[i];
                if (item == null) continue;

                if (item.modData.ContainsKey(FavoriteKey))
                {
                    item.modData.Remove(FavoriteKey);
                    Game1.playSound("cancel");
                }
                else
                {
                    item.modData[FavoriteKey] = "true";
                    Game1.playSound("coin");
                }
                return;
            }
        }

        // ═══════════════════════════════════════════════════════════
        // 渲染：收藏星星
        // ═══════════════════════════════════════════════════════════

        private void OnRenderedActiveMenu(object? sender, RenderedActiveMenuEventArgs e)
        {
            if (!config.EnableFavoriteLock) return;

            var inv = GetPlayerInventoryMenu();
            if (inv == null) return;

            SpriteBatch spriteBatch = e.SpriteBatch;

            for (int i = 0; i < inv.inventory.Count && i < inv.actualInventory.Count; i++)
            {
                var item = inv.actualInventory[i];
                if (item == null || !IsFavorite(item)) continue;

                var slot = inv.inventory[i];
                spriteBatch.Draw(
                    Game1.mouseCursors,
                    new Vector2(slot.bounds.X + 2, slot.bounds.Y + 2),
                    StarSourceRect,
                    Color.MediumPurple,
                    0f, Vector2.Zero,
                    2f, SpriteEffects.None, 1f);
            }
        }

        // ═══════════════════════════════════════════════════════════
        // 辅助
        // ═══════════════════════════════════════════════════════════

        private static InventoryMenu? GetPlayerInventoryMenu()
        {
            var menu = Game1.activeClickableMenu;

            if (menu is InventoryPage invPage)
                return invPage.inventory;
            if (menu is ItemGrabMenu grabMenu)
                return grabMenu.inventory;
            if (menu is GameMenu gameMenu &&
                gameMenu.currentTab < gameMenu.pages.Count &&
                gameMenu.pages[gameMenu.currentTab] is InventoryPage tabInv)
                return tabInv.inventory;

            return null;
        }

        private static bool IsFavorite(Item item) => item.modData.ContainsKey(FavoriteKey);

        // ═══════════════════════════════════════════════════════════
        // 动画更新
        // ═══════════════════════════════════════════════════════════

        private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
        {
            if (flyingItems.Count == 0) return;

            double now = Game1.currentGameTime.TotalGameTime.TotalMilliseconds;

            for (int i = flyingItems.Count - 1; i >= 0; i--)
            {
                FlyingItem fi = flyingItems[i];
                if (fi.Location != Game1.player.currentLocation)
                {
                    flyingItems.RemoveAt(i);
                    continue;
                }

                double elapsed = now - fi.StartTimeMs;
                // 还没到启动时间，跳过
                if (elapsed < 0)
                    continue;

                fi.Progress = (float)Math.Min(1.0, elapsed / fi.TotalDurationMs);

                if (fi.Progress < fi.FadeRatio)
                {
                    fi.Alpha = fi.Progress / fi.FadeRatio;
                    fi.CurrentPos = fi.StartPos;
                }
                else
                {
                    fi.Alpha = 1f;
                    float flyT = (fi.Progress - fi.FadeRatio) / (1f - fi.FadeRatio);
                    fi.CurrentPos = Vector2.Lerp(fi.StartPos, fi.TargetPos, EaseOutCubic(flyT));
                }

                if (fi.Progress >= 1f)
                    flyingItems.RemoveAt(i);
            }
        }

        // ═══════════════════════════════════════════════════════════
        // 渲染：飞行物品
        // ═══════════════════════════════════════════════════════════

        private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
        {
            if (flyingItems.Count == 0) return;

            SpriteBatch spriteBatch = e.SpriteBatch;

            foreach (FlyingItem fi in flyingItems)
            {
                if (fi.Location != Game1.player.currentLocation) continue;
                if (fi.Progress <= 0f) continue;

                Vector2 drawPos = fi.CurrentPos - new Vector2(32f, 32f) - new Vector2(Game1.viewport.X, Game1.viewport.Y);

                int savedStack = fi.Item.Stack;
                fi.Item.Stack = fi.DisplayStack;
                fi.Item.drawInMenu(spriteBatch, drawPos, 1f, fi.Alpha, 0f,
                    StackDrawType.Draw, Color.White * fi.Alpha, false);
                fi.Item.Stack = savedStack;
            }
        }

        private static float EaseOutCubic(float t) => 1f - (float)Math.Pow(1f - t, 3f);

        // ═══════════════════════════════════════════════════════════
        // 核心：一键堆叠
        // ═══════════════════════════════════════════════════════════

        private void DoQuickStack()
        {
            Farmer player = Game1.player;
            GameLocation location = player.currentLocation;

            Dictionary<Chest, Vector2> chestData = GetNearbyChestsWithPositions(location, player);
            if (chestData.Count == 0)
            {
                if (config.ShowNotification) ShowHUDMessage("附近没有箱子");
                return;
            }

            int totalStacked = 0;
            int depositedTotal = 0;
            int itemsStacked = 0;
            Vector2 playerPos = player.Position;
            var affectedChests = new HashSet<Chest>();
            var stackOps = new List<StackOp>();

            for (int i = 0; i < player.Items.Count; i++)
            {
                Item? backpackItem = player.Items[i];
                if (backpackItem == null) continue;
                if (ShouldExclude(backpackItem)) continue;

                foreach (var chestEntry in chestData)
                {
                    Chest chest = chestEntry.Key;
                    Vector2 chestPos = chestEntry.Value;

                    Item? matchingItem = FindMatchingItem(chest, backpackItem);
                    if (matchingItem == null) continue;

                    int canStack = matchingItem.maximumStackSize() - matchingItem.Stack;
                    int actualStack = Math.Min(canStack, backpackItem.Stack);
                    if (actualStack <= 0) continue;

                    matchingItem.Stack += actualStack;
                    backpackItem.Stack -= actualStack;
                    totalStacked += actualStack;
                    affectedChests.Add(chest);

                    if (config.EnableAnimation)
                        stackOps.Add(new StackOp { Item = backpackItem, Amount = actualStack, ChestPos = chestPos, Location = location });

                    if (backpackItem.Stack <= 0)
                    {
                        player.Items[i] = null;
                        itemsStacked++;
                        break;
                    }
                }

                // 第二 pass：补满后还有剩 → 按距离存入空格（deposit）
                if (backpackItem.Stack > 0 && config.DepositToEmptySlots)
                {
                    depositedTotal += DepositIntoEmptySlots(backpackItem, chestData, playerPos, location, stackOps, affectedChests);
                    if (backpackItem.Stack <= 0)
                    {
                        player.Items[i] = null;
                        itemsStacked++;
                    }
                }
            }

            // 生成动画（陆陆续续，3s 内收尾）
            if (stackOps.Count > 0)
            {
                Game1.playSound("openChest");
                ScheduleFlyingAnimations(stackOps, playerPos);
            }

            // 联动 LinkedChests
            if ((totalStacked + depositedTotal) > 0 && linkedChestsApi != null && config.AutoSortLinkedChests)
            {
                foreach (var chest in affectedChests)
                    linkedChestsApi.TriggerSort(chest);
            }

            if (config.ShowNotification)
            {
                if ((totalStacked + depositedTotal) > 0)
                    ShowHUDMessage($"堆叠了 {itemsStacked} 种物品，共 {totalStacked} 个"
                        + (depositedTotal > 0 ? $"，存入空位 {depositedTotal} 个" : ""));
                else
                    ShowHUDMessage("没有可堆叠的物品");
            }
        }

        /// <summary>
        /// 根据堆叠操作列表，按时间线调度飞行动画。
        /// 不同物品种类同时启动，同物品的多个精灵间错开 150ms。
        /// 精灵数量按堆叠数缩放（1~5 个），保证 3s 内全部完成。
        /// </summary>
        private void ScheduleFlyingAnimations(List<StackOp> ops, Vector2 playerPos)
        {
            double baseTime = Game1.currentGameTime.TotalGameTime.TotalMilliseconds;

            var startPosCenter = new Vector2(playerPos.X + 32, playerPos.Y);

            foreach (var op in ops)
            {
                int spriteCount = GetSpriteCount(op.Amount);
                int perSpriteStack = op.Amount / spriteCount;
                int remainder = op.Amount % spriteCount;

                var targetPos = new Vector2(op.ChestPos.X + 32, op.ChestPos.Y - 16);

                for (int s = 0; s < spriteCount; s++)
                {
                    int displayStack = perSpriteStack + (s < remainder ? 1 : 0);

                    flyingItems.Add(new FlyingItem
                    {
                        Item = op.Item,
                        StartPos = startPosCenter,
                        TargetPos = targetPos,
                        CurrentPos = startPosCenter,
                        StartTimeMs = baseTime + s * SpriteStaggerMs,
                        Location = op.Location,
                        TotalDurationMs = SingleSpriteDuration,
                        FadeRatio = 0.3f,
                        DisplayStack = displayStack
                    });
                }
            }
        }

        /// <summary>
        /// 按堆叠数量决定精灵数量（1~5）
        /// </summary>
        private static int GetSpriteCount(int stackAmount)
        {
            if (stackAmount <= 20) return 1;
            if (stackAmount <= 40) return 2;
            if (stackAmount <= 60) return 3;
            if (stackAmount <= 80) return 4;
            return 5;
        }

        // ═══════════════════════════════════════════════════════════
        // 辅助方法
        // ═══════════════════════════════════════════════════════════

        private Dictionary<Chest, Vector2> GetNearbyChestsWithPositions(GameLocation location, Farmer player)
        {
            Dictionary<Chest, Vector2> result = new();
            bool wholeRoom = config.StackToWholeRoom;
            Vector2 playerPos = player.Position;
            int rangePixels = config.Range * 64;

            if (location.objects == null) return result;

            foreach (var pair in location.objects.Pairs)
            {
                if (pair.Value is Chest chest && chest.playerChest.Value)
                {
                    Vector2 chestPos = pair.Key * 64;
                    if (wholeRoom || Vector2.Distance(playerPos, chestPos) <= rangePixels)
                        result[chest] = chestPos;
                }
            }

            return result;
        }

        private bool ShouldExclude(Item item)
        {
            if (config.ExcludeWeapons && item.Category == -99) return true;
            if (config.ExcludeTools && item.Category == -98) return true;
            if (config.EnableFavoriteLock && IsFavorite(item)) return true;
            return false;
        }

        private static Item? FindMatchingItem(Chest chest, Item target)
        {
            foreach (Item? item in chest.Items)
            {
                if (item == null) continue;
                if (item.QualifiedItemId != target.QualifiedItemId) continue;

                if (item is StardewValley.Object obj && target is StardewValley.Object targetObj)
                    if (obj.Quality != targetObj.Quality) continue;

                // 原版堆叠规则一票否决（腌制物跨果味、异质 modData 等进不来）
                if (!item.canStackWith(target)) continue;

                if (item.Stack >= item.maximumStackSize()) continue;

                return item;
            }
            return null;
        }

        /// <summary>
        /// 同种亲和：箱子里必须已经有这件东西（满不满不管），才配吃 deposit。
        /// 箱子里没有的东西，Tab 无权开槽——那是“存入”，不是“整理”。
        /// </summary>
        private static bool ChestContains(Chest chest, Item target)
        {
            foreach (Item? item in chest.Items)
            {
                if (item == null) continue;
                if (item.QualifiedItemId != target.QualifiedItemId) continue;
                if (item is StardewValley.Object obj && target is StardewValley.Object targetObj)
                    if (obj.Quality != targetObj.Quality) continue;
                if (!item.canStackWith(target)) continue;
                return true;
            }
            return false;
        }

        /// <summary>
        /// deposit 白名单：只进普通/大箱子。祝尼魔箱的 Items 是本地影子
        /// （真库存走全局，写进去等于丢黑洞），发货箱/礼物/冰箱/机器料斗同理。
        /// </summary>
        private static bool IsDepositTarget(Chest chest)
        {
            try
            {
                if (!chest.playerChest.Value) return false;
                if (chest.fridge.Value || chest.giftbox.Value) return false;
                var sp = chest.SpecialChestType;
                return sp == Chest.SpecialChestTypes.None || sp == Chest.SpecialChestTypes.BigChest;
            }
            catch { return false; }
        }

        /// <summary>
        /// 第二 pass：背包剩余堆按离玩家由近到远存入空格。
        /// 返回实际存入个数；backpackItem.Stack 原地扣减，调用方负责置空。
        /// maxStack=1 的家具/帽子等：每件独占一格，照存不误（武器/工具/收藏早被 ShouldExclude 拦了）。
        /// </summary>
        private int DepositIntoEmptySlots(Item backpackItem, Dictionary<Chest, Vector2> chestData, Vector2 playerPos, GameLocation location, List<StackOp> stackOps, HashSet<Chest> affectedChests)
        {
            int deposited = 0;
            foreach (var chestEntry in chestData.OrderBy(kv => Vector2.Distance(playerPos, kv.Value)))
            {
                Chest chest = chestEntry.Key;
                if (!IsDepositTarget(chest)) continue;
                if (!ChestContains(chest, backpackItem)) continue;
                for (int s = 0; s < chest.Items.Count && backpackItem.Stack > 0; s++)
                {
                    if (chest.Items[s] != null) continue;
                    int put = Math.Min(backpackItem.Stack, backpackItem.maximumStackSize());
                    if (put <= 0) break;
                    // 同一件分身：preserve/modData 原样带过去，无跨物品污染
                    var placed = backpackItem.getOne();
                    placed.Stack = put;
                    chest.Items[s] = placed;
                    backpackItem.Stack -= put;
                    deposited += put;
                    affectedChests.Add(chest);
                    if (config.EnableAnimation)
                        stackOps.Add(new StackOp { Item = backpackItem, Amount = put, ChestPos = chestEntry.Value, Location = location });
                }
                if (backpackItem.Stack <= 0) break;
            }
            return deposited;
        }

        private static void ShowHUDMessage(string message)
        {
            Game1.addHUDMessage(new HUDMessage(message, HUDMessage.newQuest_type)
            {
                noIcon = true,
                timeLeft = 2000f
            });
        }
    }
}
