# Quick Stack 📦

> English | [中文](#quick-stack-1)

A **Stardew Valley** mod that adds **Terraria-style Quick Stack**: press a hotkey to instantly stack items from your backpack into nearby chests that already contain matching items. With beautiful flying item animations and a favorite-lock system!

## Features

- 🎯 **One-key Stack**: Press `Tab` → all matching backpack items fly into nearby chests
- ✈️ **Flight Animation**: Items fade in at your position, then smoothly fly into chests
- ⭐ **Favorite Lock**: Middle-click any item in your inventory to lock it — locked items won't be stacked
- 🔗 **Linked Chests Integration**: Auto-sorts linked chests after stacking (requires [Linked Chests](https://github.com/Koko/LinkedChests))
- 📏 **Configurable Range**: Stack to nearby chests or the entire room
- 🛠️ **Smart Exclusion**: Automatically skips tools and weapons
- ⚙️ Fully configurable

## How It Works

```
Press Tab while standing near chests:

  Inventory:
  ┌────┬────┬────┐      ⭐ = locked (won't move)
  │⭐50│ 30 │ 10 │
  │Wood│Wood│Ore │
  └────┴────┴────┘
        ↓ Tab
  ┌────┬────┬────┐
  │⭐50│    │    │  ← 30 Wood & 10 Ore flew into chests!
  └────┴────┴────┘

Animation: Fade in (0.5s) → Fly to chest (1.0s)
```

## Configuration

```json
{
  "StackKey": "Tab",               // Hotkey to trigger stacking
  "Range": 5,                      // Search range in tiles
  "StackToWholeRoom": true,        // Stack to all chests in room
  "ExcludeTools": true,            // Don't stack tools
  "ExcludeWeapons": true,          // Don't stack weapons
  "ShowNotification": true,        // Show HUD result message
  "EnableAnimation": true,         // Show flight animation
  "AutoSortLinkedChests": true,    // Auto-sort linked chests after stacking
  "EnableFavoriteLock": true,      // Enable favorite lock feature
  "FavoriteKey": "MouseMiddle"     // Key to toggle favorite
}
```

## Favorite Lock

1. Open your inventory
2. **Middle-click** an item → purple ⭐ appears
3. Press `Tab` → locked items stay in your backpack!

The favorite state is saved in `item.modData` — it persists when you drop items, move them between chests, etc.

## Install

1. Install [SMAPI](https://smapi.io) (4.0+)
2. Download and extract to `Mods/QuickStack/`
3. Start the game!

## Compatibility

- ✅ Stardew Valley 1.6+
- ✅ Single-player & Multiplayer
- ✅ Works with any mod that adds chests

---

# Quick Stack 一键堆叠 📦

一个 **星露谷** mod，添加**泰拉瑞亚式一键堆叠**：按快捷键，背包里能匹配附近箱子中已有物品的东西，自动飞进箱子。带飞行特效和收藏锁定！

## 功能

- 🎯 按 `Tab` → 匹配的物品自动飞进附近箱子
- ✈️ 飞行动画：物品从身上渐渐浮现(0.5s)，然后飞入箱子(1.0s)
- ⭐ 收藏锁定：背包中 **鼠标中键** 点物品 → 紫色⭐标记 → 按Tab不会被堆走
- 🔗 联动 Linked Chests：堆叠后自动触发箱子联排整理
- ⚙️ 全配置：按键、范围、动画、排除规则

## 收藏功能

1. 打开背包
2. 对物品按**鼠标中键** → 出现紫色⭐
3. 按 Tab → ⭐物品稳稳不动！
