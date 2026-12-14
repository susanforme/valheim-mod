# AllInOne

基于 [leka2002 的 Unbound v41](https://www.nexusmods.com/valheim/mods/3702) 整理。项目使用 .NET Framework 4.8，所有功能共用 `AllInOne` 命名空间。

## 从哪里开始

| 位置 | 维护内容 |
| --- | --- |
| [AllInOnePlugin.cs](AllInOnePlugin.cs) | 客户端入口、配置注册、每帧调用和清理 |
| [Core](Core) | 数据路径、共享配置规则、补丁注册顺序 |
| [UI](UI) | 设置窗口、输入、缩放、提示和显示 |
| [Localization](Localization) | 内置翻译、语言文件读写与重载 |
| [Features/Building](Features/Building) | 建筑、蓝图、吸附点、地形和修理 |
| [Features/Combat](Features/Combat) · [Equipment](Features/Equipment) | 瞄准、投射物、装备和耐久 |
| [Features/Crafting](Features/Crafting) · [Production](Features/Production) | 合成、回收、容器取材和生产自动化 |
| [Features/Farming](Features/Farming) · [Gathering](Features/Gathering) · [Taming](Features/Taming) | 种植、收获、采集、钓鱼和驯兽 |
| [Features/Inventory](Features/Inventory) · [Storage](Features/Storage) | 背包、快捷栏、箱子、堆叠和补货 |
| [Features/Map](Features/Map) · [Teleport](Features/Teleport) | 标记、地图共享、传送和[传送门服务端入口](Features/Teleport/Portals/PortalMapServerPlugin.cs) |
| [Features/Player](Features/Player) · [Food](Features/Food) · [World](Features/World) | 角色、技能、食物、时间、天气和世界规则 |

新增功能时，把实现和相关 Harmony 补丁放在同一个功能目录。客户端通过 `PatchEach()` 扫描程序集。如果多个补丁作用于同一方法且有先后要求，在 [PatchOrder.cs](Core/PatchOrder.cs) 中指定后注册的类型。默认顺序为 0，数字越大越晚注册。

## 配置与数据

以下路径均相对于 `BepInEx/config/`。插件 GUID 决定 BepInEx 配置文件名，其他路径统一由 [DataPaths.cs](Core/DataPaths.cs) 管理。

| 路径 | 用途 |
| --- | --- |
| `Anonymous.AllInOne.cfg` | 客户端配置 |
| `AllInOne/Languages/English.cfg` | 每次启动时生成英文模板。自定义翻译请另存为游戏对应的语言名，例如 `Chinese.cfg` |
| `AllInOne/Blueprints/*.aiobp` | 建筑蓝图，文件头必须为 `AllInOne.Blueprint 1` |
| `AllInOne/MapPins.txt` | 可选的地图标记导入文件 |

## 存档与联机

[SaveKeys.cs](Core/SaveKeys.cs) 集中定义以 `AllInOne.` 开头的自定义字段。角色存档记录守护能力、背包锁定和三种传送冷却，世界存档记录熔炉暂存物品及数量、蓝图免支撑标记。游戏原生字段沿用游戏定义。

AllInOne 不读取或迁移 Unbound 的自定义字段、配置和蓝图。切换旧世界前建议备份存档，先取出熔炉暂存产物，并检查依赖免支撑标记的建筑。

服务端插件 GUID 为 `Anonymous.AllInOne.PortalMapServer`。[NetworkProtocol.cs](Core/NetworkProtocol.cs) 定义了地图共享消息 `AllInOne.MapShare` 和传送门消息 `AllInOne.PortalMap.Request`、`AllInOne.PortalMap.Reply`。每个自定义消息包以四字节 `AIO1` 开头。地图共享的参与者以及传送门功能的客户端与服务端须使用同一版协议。请勿与 Unbound 同时加载。

## 构建

在仓库根目录运行 `dotnet build src/AllInOne/AllInOne.csproj -c Release`。生成的插件位于 `src/AllInOne/bin/Release/net48/AllInOne.dll`。
