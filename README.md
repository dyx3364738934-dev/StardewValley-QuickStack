# Quick Stack (一键堆叠)

Stardew Valley 1.6+ SMAPI Mod。提供类似泰拉瑞亚的 Quick Stack 一键堆叠体验：按下快捷键即可将背包中的物品智能堆叠、按同种亲和存入附近箱子空位，并支持收藏锁定、物品飞行动画及精致存储联动。

GitHub 仓库：https://github.com/dyx3364738934-dev/StardewValley-QuickStack

## 核心特性

- **两阶段智能堆叠**：
  - 第一阶段：优先补满附近箱子中已有相同物品（同 ID、同品质且满足原版 `canStackWith` 规则）的未满堆叠。
  - 第二阶段（v1.2.0）：支持同种亲和空位存入（`DepositToEmptySlots`），当箱内已有该物品且堆叠已满时，按距离玩家由近到远自动占用同箱空槽位，避免在没有该物品的箱子乱开新槽。
- **严格容器白名单防护（v1.2.0）**：`IsDepositTarget` 仅允许写入玩家普通箱子（`SpecialChestTypes.None`）与大箱子（`SpecialChestTypes.BigChest`），自动排除祝尼魔箱、冰箱、礼物盒、迷你出货箱及非玩家容器，防止跨库存覆盖或物品丢失。
- **优先联动精致存储（v1.2.0）**：优先获取 `Koko.RefinedStorage`（精致存储）API，未安装时自动回退兼容旧版 `Koko.LinkedChests`；堆叠或存入后自动触发跨箱联排整理（`AutoSortLinkedChests`）。
- **收藏锁定**：在背包、箱子或物品栏菜单中鼠标中键点击物品添加紫色收藏标记（持久化在 `item.modData` 中），一键堆叠时跳过已锁定物品。
- **物品飞行动画**：按实际堆叠数量缩放飞行精灵数量（1-5 个，同物品错开 150ms，总时长 1000ms）。
- **智能排除**：默认跳过工具（`Category == -98`）与武器（`Category == -99`）。

## 版本更新日志

### v1.2.0
- 新增 **同种亲和空位存入（`DepositToEmptySlots`）**：补满原有堆叠后若有余量，仅向已包含同类物品（同品质且满足 `canStackWith`）的箱子空槽位按由近及远存入，保持原有箱子分类秩序。
- 新增 **存款白名单防护（`IsDepositTarget`）**：严格限定仅普通箱子与大箱子可接受空位存入，避开祝尼魔箱、冰箱、礼物盒及特殊容器。
- 新增 **优先联动精致存储（`Koko.RefinedStorage`）**：优先调用 `Koko.RefinedStorage` 的 `TriggerSort` 接口进行跨箱整理，未安装时自动回退至 `Koko.LinkedChests`。

### v1.1.0
- 重写飞行动画调度：修复配置未生效问题，改用渐显加缓出飞行曲线并按堆叠数量缩放精灵数。
- 修复 `FindMatchingItem` 及收藏切换循环细节问题。

### v1.0.0
- 初始版本：基础快捷键一键堆叠、收藏锁定及 Linked Chests 联动。

## 配置项 (`config.json`)

```json
{
  "StackKey": "Tab",
  "Range": 5,
  "StackToWholeRoom": true,
  "ExcludeTools": true,
  "ExcludeWeapons": true,
  "ShowNotification": true,
  "EnableAnimation": true,
  "AutoSortLinkedChests": true,
  "DepositToEmptySlots": true,
  "EnableFavoriteLock": true,
  "FavoriteKey": "MouseMiddle"
}
```

| 配置项 | 说明 | 默认值 |
| --- | --- | --- |
| `StackKey` | 触发一键堆叠的快捷键 | `"Tab"` |
| `Range` | 仅在 `StackToWholeRoom` 为 `false` 时的搜索半径（格） | `5` |
| `StackToWholeRoom` | 是否扫描当前所在房间/场景内的全部玩家箱子 | `true` |
| `ExcludeTools` | 堆叠时是否跳过工具 | `true` |
| `ExcludeWeapons` | 堆叠时是否跳过武器 | `true` |
| `ShowNotification` | 堆叠完成后是否在左下角显示 HUD 提示 | `true` |
| `EnableAnimation` | 是否播放物品飞向箱子的动画与音效 | `true` |
| `AutoSortLinkedChests` | 堆叠后是否自动调用精致存储 / LinkedChests 联排整理 | `true` |
| `DepositToEmptySlots` | 同种物品已满堆时是否继续存入该箱空槽位 | `true` |
| `EnableFavoriteLock` | 是否启用鼠标中键收藏锁定功能 | `true` |
| `FavoriteKey` | 切换物品收藏状态的按键 | `"MouseMiddle"` |

## 安装与依赖

- Stardew Valley 1.6+
- SMAPI 4.0.0+
- 解压至 `Stardew Valley/Mods/QuickStack/` 目录即可使用
- 推荐搭配 [精致存储 (RefinedStorage)](https://github.com/dyx3364738934-dev/StardewValley-RefinedStorage) 使用，自动完成跨箱整理
