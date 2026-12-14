# AllInOne

基于 [leka2002 的 Unbound v41](https://www.nexusmods.com/valheim/mods/3702) 整理。项目使用 .NET Framework 4.8，主插件与移植模块编译到同一个 `AllInOne.dll`。

[内置 MOD 清单](MODS.md) · [模块迁移、F1 配置和联机设置](Modules.md) · [整合包预设](../../profiles/valheim.json)

47.4.0 增加[航海、仓储与装备外观](Modules.md#4740-航海仓储与装备外观)。已装相关独立插件的用户按迁移表检查存档和配置，各端一并更新。

47.2.0 内置 [Network](Features/Network)，统一调度世界对象更新、优化 Steam 连接并平滑公开玩家标记。各端移走独立 Network.dll，保留旧配置供首次导入。安装及调优见[网络优化说明](Modules.md#4720-多人网络优化)。

47.1.0 将社区修复与性能优化集中在 [CommunityPatch](Features/CommunityPatch)。升级前先备份角色、世界和配置，按[47.1.0 升级说明](Modules.md#4710-社区修复与性能优化)移走两个独立插件及旧预加载器。所有端一并安装 AllInOne.dll 和 AllInOne.Preloader.dll。先用副本测试。

从 46.0.0 以前的版本升级，请备份角色、世界和配置，并按[46.0.0 迁移清单](Modules.md#4600-弓术钓鱼生态技能长船与背包)移走七个独立插件。保存旧配置和箭袋配方以便首次导入，先用副本检查技能、船舱和背包。

从 45.0.0 之前升级，还需按[上批迁移清单](Modules.md#4500-背包建造与界面整合)移除七个旧插件。图鉴默认关闭，可在 F1 搜索「启用物品配方图鉴」。

如果从 44.0.0 以前的版本升级，还需按[迁移清单](Modules.md#4400-建造驯养与地图整合)清理各端的旧插件及 Zen_ModLib。[生物驯养](../../docs/LetMeTameYou/README.md)已内置默认规则，想调整个别生物时可在 F1 搜索「生物规则覆盖」。

所有配置统一在 **F1 → ConfigurationManager → AllInOne** 中调整。展开 **00 分类导航**，可按一级分类筛选功能组，默认显示全部。名称与说明随游戏语言显示，分类映射见 [ConfigLabels.cs](Localization/ConfigLabels.cs)，排列顺序由[配置注册](Core/Bindings.cs)与各功能模块决定。

## 从哪里开始

| 位置 | 维护内容 |
| --- | --- |
| [AllInOnePlugin.cs](AllInOnePlugin.cs) | 客户端和专服共用入口、配置注册、每帧调用和清理 |
| [Core](Core) | 数据路径、共享配置规则、补丁注册顺序 |
| [UI](UI) | 蓝图与传送等游戏窗口的样式、输入和显示 |
| [Localization](Localization) | 内置翻译、语言文件读写与重载 |
| [Features/Building](Features/Building) | 建筑、蓝图、吸附点、地形和修理 |
| [Features/Combat](Features/Combat) · [Equipment](Features/Equipment) | 瞄准、投射物、装备和耐久 |
| [Features/Crafting](Features/Crafting) · [Production](Features/Production) | 合成、回收、容器取材和生产自动化 |
| [Features/Farming](Features/Farming) · [Gathering](Features/Gathering) · [Taming](Features/Taming) | 种植、收获、采集、钓鱼和驯兽 |
| [Features/Inventory](Features/Inventory) · [Storage](Features/Storage) | 背包、快捷栏、箱子、堆叠和补货 |
| [Features/Map](Features/Map) · [Teleport](Features/Teleport) | 标记、地图共享、传送和[传送门服务端入口](Features/Teleport/Portals/PortalMapServerPlugin.cs) |
| [Features/Player](Features/Player) · [Food](Features/Food) · [World](Features/World) | 角色、技能、食物、时间、天气和世界规则 |

新增功能时，把实现和相关 Harmony 补丁放在同一个功能目录。客户端通过 `PatchEach()` 扫描程序集，专服只注册 `ServerPatch()` 选定的网络及世界处理逻辑。如果多个补丁作用于同一方法且有先后要求，在 [PatchOrder.cs](Core/PatchOrder.cs) 中指定后注册的类型。默认顺序为 0，数字越大越晚注册。

## 语言与翻译

AllInOne 直接使用 Valheim 的语言设置。简体和繁体中文共用 [zh.json](Localization/Translations/zh.json)，其余语言使用 [en.json](Localization/Translations/en.json)。两个词库随 DLL 发布，不需要安装 ValheimCN。专服使用内置英文，不向客户端下发语言偏好。

游戏切换语言后，[Loc.T](Localization/Loc.cs) 和注册给游戏的词条随之更新。F1 的配置分类、说明及部分在初始化时创建的界面需要重启游戏才能全部刷新。自定义文本设置优先于默认译文，清空后跟随游戏语言。

需要自定义个别词条时，在下表对应的语言文件中只写要覆盖的键值，保留原来的 `{0}`、`$1` 等占位符。可使用「重载游戏翻译」快捷键刷新。原有 `English.cfg`、`Chinese.cfg` 和独立 MOD 的语言包不再读取。升级前请备份自定义文本，按新词库的键迁移。

## 配置与数据

以下路径均相对于 `BepInEx/config/`。插件 GUID 决定 BepInEx 配置文件名，其他路径统一由 [DataPaths.cs](Core/DataPaths.cs) 管理。

| 路径 | 用途 |
| --- | --- |
| `Anonymous.AllInOne.cfg` | 本机偏好和玩法规则。联机时采用房主或专服的玩法规则 |
| `AllInOne/Languages/zh.json`、`AllInOne/Languages/en.json` | 可选的本机译文覆盖，默认使用 DLL 中的词库 |
| `AllInOne/Blueprints/*.aiobp` | 建筑蓝图，文件头必须为 `AllInOne.Blueprint 1` |
| `Anonymous.AllInOne.Reclaim.yml` | 工作台、背包和容器回收的排除及覆盖规则 |
| `Anonymous.AllInOne.transport.server.yml`、`Anonymous.AllInOne.transport.player.yml` | 生物传送的服务器规则和个人偏好，详见[生物传送](Features/Taming/Transport/README.md) |
| `AllInOne/Flora/ExtraResources.json` | 可选扩展植物与资源，由服务器下发 |
| `PlanBuild/blueprints/` | 蓝图符文的默认保存目录，支持读取 `.blueprint` 和 `.vbuild` |
| `Anonymous.AllInOne.Encyclopedia.blacklist.txt` | 物品图鉴黑名单，联机使用服务器文件 |
| `Anonymous.AllInOne.Encyclopedia.favourites.txt` | 物品图鉴本地收藏 |
| `AllInOne/MapPins.txt` | 可选的地图标记导入文件 |

## 存档与联机

[SaveKeys.cs](Core/SaveKeys.cs) 集中定义存档字段。新增字段以 `AllInOne.` 开头。为读取已放置的地形、规划件和玩家旧栏位，移植模块保留对应的历史字段。角色存档记录守护能力、收纳偏好、背包锁定和三种传送冷却，世界存档记录目的门、熔炉暂存物品及数量、蓝图免支撑标记。游戏原生字段沿用游戏定义。

AllInOne 不读取或迁移 Unbound 的自定义字段、配置和蓝图。切换旧世界前建议备份存档，先取出熔炉暂存产物，并检查依赖免支撑标记的建筑。

客户端、房主与专服都要安装同一版主插件 `Anonymous.AllInOne`、Jötunn 2.30.3、JsonDotNET 和 YamlDotNet。整合包已包含这些依赖，见[依赖清单](package/manifest.json)。[Settings.cs](Core/Settings.cs) 管理配置分类和注册，[ServerSync.cs](Core/ServerSync.cs) 处理版本检查、会话锁定与断开恢复。

传送门专服辅助插件 GUID 为 `Anonymous.AllInOne.PortalMapServer`。[NetworkProtocol.cs](Core/NetworkProtocol.cs) 定义了地图共享消息 `AllInOne.MapShare` 和传送门消息 `AllInOne.PortalMap.Request`、`AllInOne.PortalMap.Reply`。上述地图和传送门消息包以四字节 `AIO1` 开头。地图共享的参与者以及传送门功能的客户端与服务端须使用同一版协议。请勿与 Unbound 同时加载。

## 构建

在仓库根目录运行 `dotnet build src/AllInOne/AllInOne.csproj -c Release`。生成的插件位于 `src/AllInOne/bin/Release/net48/AllInOne.dll`。
