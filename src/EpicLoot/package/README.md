# 史诗战利品 · 整合包本地版

本地版 0.16.101 基于 RandyKnapp 的 Epic Loot 0.16.1。原插件 GUID、程序集名称、物品 ID、存档字段及配置路径保持不变。单机、房主、专服和加入者使用同一份本地 DLL，联机按补丁版本检查。依赖 BepInExPack Valheim 5.4.2360、Jötunn 2.30.3、JsonDotNET 13.0.4、ValheimCommon 1.0.6 及 YamlDotNet 16.3.1。

## 从 0.16.1 升级

1. 退出游戏并正常关服，备份角色、世界和 `BepInEx/config/EpicLoot`。保留提供已有装备的 MOD。
2. 用本地版替换原 EpicLoot.dll，只保留一份。保留原配置和存档。首次发现旧的 `baseconfig` 文件时，会将 `iteminfo.json`、`loottables.json` 和 `adventuredata.json` 原样复制到 `BepInEx/config/EpicLoot/baseconfig-backup/pre-pack-0.16.101/`，已有备份不会覆盖。这份自动备份只包含配置。
3. 启动后加载原世界。自动扫描会更新装备分类、商人和战利品表，已有物品继续使用保存的附魔数据。回退时还原升级前的整套备份及匹配的 MOD 版本。

## 装备和语言

- 兼容表随 Epic Loot 编译。涵盖 Hugo’s Armory、WeaponAdditions、ChaosArmor、Warfare、Armory、Wizardry、Magic Supremacy、Hunter Legacy、Warrior Glory、OdinHorse 和 Balrond Shipyard。前三个由整合包从 Thunderstore 获取原包，中文由客户端 ValheimCN 提供。Epic Loot 自带简繁共用的中文和英文。
- 装备 MOD 及玩法依赖须在两端安装。新增或移除 MOD 后重启。单机读取本机配置，联机由房主或专服按实际注册物品和启用的配方分级，再由 Jötunn 同步。自动收录、忽略清单、掉落开关及首领限制沿用 Epic Loot 的配置。法典、腰带和戒指沿用实际装备槽，按对应阶段进入饰品池。
- 加入者收到全部 14 份服务器配置后才会出生。已连接并开始等待出生后，若 60 秒内仍缺少配置，或收到的配置无法加载，客户端会断开连接。请在 BepInEx 日志中搜索 `Epic Loot configuration sync failed`。退服后重新读取本地配置。
- Hugo’s Armory 8.3.7 的五把焰金武器改用现版焰金。两把没有制作配方的骨制重武器只按沼泽阶段收录，不补造配方。怪物道具、弹药、消耗型投掷物和未注册的旧物品不加入兼容清单。

## 工具

锄头、耕种耙、建造锤、钓竿、火把、镐及其他工具不参与 Epic Loot 随机装备、怪物、宝箱和商人抽取。保留工具制作、附魔台手动附魔和旧工具上的附魔数据。战锤和可砍树的武器仍按武器分类。

## 回归测试

在仓库根目录运行以下测试。两项 Python 测试都使用隔离的本机 Linux 专服，不读取个人存档。

- `dotnet run --project scripts/EpicLootSyncTests -c Release` 离线检查配置来源、重复到达、缺失超时、解析失败和会话清理。实际联机仍需用游戏客户端验收。
- `python3 scripts/test-epicloot-save.py` 在原版 0.16.1 世界的木箱中保存已附魔的铁剑、耕种耙和四种镐。升级后移动铁镐并保存，重启时检查新位置。每次加载前校验世界文件，加载后逐件对比品质、词条数值和完整自定义数据。角色背包也用 `Inventory.Save` 和 `Inventory.Load` 读写物品，完整角色存档仍需客户端验收。
- `python3 scripts/test-epicloot.py all` 将各装备包放进同一个世界，检查装备注册、手动附魔以及怪物和宝箱的掉落路径。省略 `all` 可分组检查。实际穿戴、掉落和多人联机仍需使用游戏客户端验收。
- 加上 `--with-allinone` 同时载入 AllInOne、预加载器、英灵工坊和专服依赖，检查组合启动及装备兼容性。

---

# Epic Loot

Author: [RandyKnapp](https://discord.gg/ZNhYeavv3C)
Source: [Github](https://github.com/RandyKnapp/ValheimMods/tree/main/EpicLoot)
Patreon: [patreon.com/randyknapp](https://www.patreon.com/randyknapp)
Discord: [RandyKnapp's Mod Community](https://discord.gg/ZNhYeavv3C)
Patch notes: [Github Patchnotes](https://github.com/RandyKnapp/ValheimMods/blob/main/EpicLoot/CHANGELOG.md)

This mod aims to add a loot drop experience to Valheim similar to Diablo or other RPGs. Monsters and chests can now drop Magic, Rare, Epic, Legendary, Mythic, or Ancient magic items. Each magic item has a number of magic effects on it, that give bonuses to the item or your character when that magic item is equipped, and may also come with shard slots you fill yourself.

The mod is currently in ***Early Access***! That means it's **not done**! Be patient as the author adds new features, fixes bugs, and finishes things up. If you want to help, please provide feedback on the [Nexus mod page](https://www.nexusmods.com/valheim/mods/387) or on the [github](https://github.com/RandyKnapp/ValheimMods/tree/main/EpicLoot) for the following:

  * **Bugs** *(check to make sure your bug is new and not already reported)*
  * **Balance Issues** *(drops too strong? Too weak? Ruin the crafting progression?)*
  * **Missing content** *(check the [TODO list](https://github.com/RandyKnapp/ValheimMods/blob/main/EpicLoot/todo.md) to make sure the author isn't already planning to do it)*
  * **Suggestions** for new magic item effects
  * **Suggestions** for something else like UI or art improvements

***EpicLoot works in multiplayer and on dedicated servers!*** The server and all players should have the mod and its dependencies installed.

## Quick Configure

The **Mod Config** button at the bottom right of the main menu and the pause menu opens Epic Loot's
Quick Configure panel. Want to make changes to the mods config but don't want to learn or edit json?
The quick config is the way to do that. It lets you easily adjust balance, tune effects or change
the mod to your liking.

## Documentation

For more information please see the [wiki on thunderstore](https://thunderstore.io/c/valheim/p/RandyKnapp/EpicLoot/wiki/).

## For mod authors

Epic Loot has a supported integration API — no assembly reference and no Harmony patches on its internals
required. It covers registering new content (magic effects, uniques, abilities, bounties, ...) and
hooking into behaviour: contributing items from your own containers or equipment slots, vetoing sacrifices,
subscribing to enchant/socket/loot events, and generating magic items.

See [docs/API.md](docs/API.md) for the reference and a migration table from the internals mods patch today.
The [`EpicLootAPI`](../EpicLootAPI/EpicLootAPI/README.md) shim gives you typed wrappers you can bundle into
your plugin with ILRepack.

### AI Policy
<!--
AI_Assisted_Creation: This assembly was partially or fully created with the assistance of generative AI (Claude Code, using Anthropic's Claude models).
AI_Model_Vendor: Anthropic
-->

We accept AI-assisted changes. All code, assets etc. Must be reviewed and tested before it will be merged or released.

## Credits

Epic Loot Team Members:
  * [Vapok](https://github.com/Vapok) - Joined in Dec 2022, made hundreds of changes and bugfixes since.
  * [OrianaVenture](https://github.com/OrianaVenture) - Joined in Dec 2023, helping with maintenance and improvements.
  * [Warp](https://github.com/jneb802) - Joined in Oct 2024, helped design new magic effects.
  * [MidnightFX](https://github.com/MidnightsFX) - Joined in Oct 2024, helping with maintenance and improvements.
  * [Rusty](https://github.com/RustyMods) - Joined in Oct 2025, helped create the API.
  * [Leslie](https://github.com/Lesliechan201) - Joined in Jan 2026, Helped create effects and improve balance.

Contibutions from the following modders were invaluable and appreciated:
  * Blaxxun (CLLC) - bugfixes, various magic item effects
  * [M3TO](https://github.com/M3TO) - bugfixes
  * [jsza](https://github.com/jsza) - bugfixes
  * [maxrd2](https://github.com/maxrd2) - bugfixes
  * [nanonull](https://github.com/nanonull) - bugfixes, lifesteal
  * [xPucTu4](https://github.com/xPucTu4) - bugfixes
  * LitanyOfFire - unique item definitions
  * [Digitalroot](https://github.com/Digitalroot) - Help with testing

## Installation

Copy the contents of "plugins" to a new folder called "EpicLoot" in your BepInEx/plugins directory (on both clients and dedicated servers). When using a thunderstore mod manager these files should be placed in the correct directory for you.

## Cheats

Moved to a new page on the [Wiki](https://thunderstore.io/c/valheim/p/RandyKnapp/EpicLoot/wiki/2750-7cheatscommands/)!

### Spawn an etched runestone

With `devcommands` enabled, use:

```text
runestone <rarity> <effectID> <value> [amount]
runestone epic ModifyMovementSpeed 12.5
```

This drops an etched runestone near your player with exactly one effect and the specified
value. Rarity names are `magic`, `rare`, `epic`, `legendary`, `mythic`, and `ancient`.
Use Tab to complete rarity names and case-sensitive effect IDs. The optional amount defaults
to 1 and must be between 1 and 100.

Use a period for decimals. Values must be finite. Effects without a numeric strength, such
as `Indestructible`, require value `1`. Numeric values are not limited to normal roll ranges;
normal equipment restrictions still apply when socketing the runestone. Like other Epic Loot
cheats, this command requires cheat confirmation and marks the character as cheated. On a
dedicated server, admins need a mod that enables devcommands for them.

## Current Known Mod Conflicts

  * **BetterUI**: You won't be able to see the magic item properties in the tooltip. Go to the BetterUI config and set `showCustomTooltips = false`.

## Known Bugs

  * Gamepad: Still some gamepad issues, especially when using other mods that change the inventory.
