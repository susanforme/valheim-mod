# 沉浸式商人 · ImmersiveTrader 1.6.11

本地维护版基于 Hypnogoogic 的 ImmersiveTrader 1.6.9，沿用原插件标识 `p0kahontazz.immersivetrader`、预制件、商人任务和存档键。保留商人营地、交易、任务、地牢、货运、种植及装备内容。界面跟随游戏语言，简体和繁体中文共用中文词库，其他语言使用英文。

## 安装与升级

1. 关闭游戏与服务器，备份角色、世界和配置。先用存档副本测试。
2. 单机、房主、加入者及无界面专服都安装同版商人和依赖。整合包使用 BepInExPack Valheim 5.4.2360、Jötunn 2.30.3、ValheimCommon 1.0.2 和 YamlDotNet 16.3.1。
3. 将 `plugins/ImmersiveTrader.dll` 放入 `BepInEx/plugins/Hypnogoogic-ImmersiveTrader/`，替换原 DLL。检查其他插件目录，确保只加载一份。原版 1.6.9 和本地版不能混用。
4. 商人中英文词库已嵌入 DLL。无需安装 AllInOne 或 ValheimCN。若在整合包中使用 ValheimCN，请一同更新到 1.3.39。原先的商人语言文件不再读取。

## 联机与配置

- 单机读取本机设置。开房由房主提供规则，专服由服务端提供规则。Jötunn 同步玩法配置。界面布局、语言、快捷键和视觉特效由各客户端选择。修改营地护罩显示后需重启游戏。
- 设置文件为 `BepInEx/config/p0kahontazz.immersivetrader.cfg`。额外货单和改价表分别为同目录下的 `ImmersiveTrader.CustomStock.txt` 和 `ImmersiveTrader.Prices.txt`。服务器加载后每 3 秒检查文件变更，删除文件会清空对应覆盖项。
- 加入者完成版本握手并取得完整货单和价格表后才能交易。遇到同步提示时，请在双方 `BepInEx/LogOutput.log` 检查插件版本和 `Multiplayer handshake` 记录。断开连接时清理本次会话的交易凭据、缓存和远端布局。

## 配置与存档

- 配置只从游戏目录的 `BepInEx/config/` 读取，包括主配置、营地布局、告示牌、额外货单和价格表。删除配置后重启会使用默认设置。已经恢复到这里的旧文件仍然有效，升级时不会覆盖你的自定义配置。
- 商人进度保存在 `BepInEx/data/ImmersiveTrader/`。世界标识、声望、交易记录、冷却、希尔迪的悬赏首领和传奇米特格的日程都使用这个目录。升级前如需保留旧版 `config` 下的 `ImmersiveTrader-hildir-bosses.txt` 和 `ImmersiveTrader-mieteg.txt`，请在停服时手动将它们移入该目录，避免覆盖已有进度。
- `backups/` 保存最近七个有记录的日期及滚动备份。管理员可用 `it backup` 手动备份，`it backup list` 查看，`it restore <名称>` 查看确认提示。手动恢复只处理进度文件，旧备份里的配置不会生效。
- 商人不再读写本地存档目录和游戏根目录的 `HypnoCode-state`，也不会从世界内的旧副本自动恢复。旧文件原样保留。整合包的破坏性安装会清空整个 BepInEx 目录，请提前另存需要保留的数据。

## 本地维护变更

复用 ValheimCommon 的语言判断和嵌入资源读取。商人工作台以外的物品栏跳过重复的标签布局，四处制作说明补丁通过 Harmony 读取选中配方。调整地牢房间与营地地形补丁，保留房间归属和地形着色。在使用整合包时建议配合 AllInOne 48.1.5。

## 作者与授权

原作 [ImmersiveTrader](https://thunderstore.io/c/valheim/p/Hypnogoogic/ImmersiveTrader/) 由 P0KAHONTAZZ（Hypnogoogic）开发，使用 Jötunn。商人建筑与蓝图来自 [Valheimians 社区](https://www.valheimians.com/forums/)，设计权利归各创作者。原作者保留代码权利，第三方素材遵循各自授权。本地维护版的授权范围以原作者书面许可为准。
