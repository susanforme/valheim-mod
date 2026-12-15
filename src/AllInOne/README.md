# AllInOne

基于 [leka2002 的 Unbound v41](https://www.nexusmods.com/valheim/mods/3702) 整理。项目使用 .NET Framework 4.8，主插件与移植模块编译到同一个 `AllInOne.dll`。

[中文配置表](Configuration.md) · [内置 MOD 清单](MODS.md) · [模块迁移、F1 配置和联机设置](Modules.md) · [整合包预设](../../profiles/valheim.json)

**48.0.36** 整合包 v1.0.45 调整航行仪表留白和耐久条间距，显示仪表时隐藏原版船桨图标。全新安装默认将[生物生成诊断](Performance.md#生物生成诊断)写入 `BepInEx/LogOutput.log`，控制台级别不变。升级时已有配置优先。

**48.0.35** 整合包 v1.0.44 将所有船只的仪表精简为两行，风向罗盘缩小 15%，移除船员面板和常驻的顺风、划船档位提示。航速默认显示 km/h，完整旧配置中的「节」会切换一次，之后可在 F1 调整。房主、专服和所有客户端请一起更新主插件与预加载器并重启。

**48.0.34** [生物生成查询兼容与掉帧排查](Performance.md#生物生成诊断)。兼容 CLLC 5.0.7 的等级处理，保留沉浸式商人的生成限制和地牢房间查询。新增分阶段计时，仅在本机开启调试日志后输出。各端一起更新主插件与预加载器并重启。

**48.0.33** 修复从附近仓库拖到背包时，物品来源标记变化导致的“本次存取未完成”。房主、专服和所有客户端请一起更新主插件与预加载器并重启。

**48.0.32** [适配新版建筑支撑缓存，修复发酵桶倒计时与自动入箱](Modules.md#48032-建筑支撑与生产设备)。修正种植和设备产物的来源标记。房主、专服与客户端一起更新并重启。

**48.0.31** [适配 Valheim 1.0.32 的两种 ZDO 写入接口](Modules.md#48031-适配-valheim-1032)。支持复用已有字段表，保留原版变更判断。请备份存档，各端一起更新主插件与预加载器并重启。

**48.0.30** [修复 Valheim 1.0.32 网络对象写入异常](Modules.md#48030-网络对象写入兼容性)，避免角色反复生成、怪物初始化中断和传送门更新失败。请先备份角色与世界，各端一起更新主插件和预加载器并重启。

**48.0.29** [划船速度上限按满帆航速的比例设置](Modules.md#48029-划船速度上限)。插件默认 100%，整合包预设不限速，船速为 125%。联机各端请一同更新主插件与预加载器并重启。

**48.0.28** [技能奖励默认逐级增长](Modules.md#48028-技能奖励)。跳跃高度、摔落减伤与安全落差在 25 级一起达到上限。新增两项服务器配置，房主、专服和所有客户端请更新主插件与预加载器并重启。

**48.0.27** 自定义基础负重默认开启，上限 600，保留装备、世界倍率与负重技能加成。无限负重独立控制，默认关闭。[旧配置自动迁移](Modules.md#48027-负重设置)。同步项有变更，房主、专服和所有客户端请一同更新主插件与预加载器并重启。

**48.0.26** 建筑合批先筛选可合并的组，地形接缝只上传变化的通道。移动地点占比高时回到原版查询，小任务减少并行调度，重复采样复用高度缓冲。沿用现有开关。各端一同更新主插件和预加载器并重启。详见[第七轮复查与离线测试](Performance.md)。

**48.0.25** 新增异步地形碰撞烘焙、近远景顶点颜色并行计算和分块世界读档优化。三个开关默认开启，联机由房主或专服同步。各端一同更新主插件和预加载器并重启。详见[第六轮适用条件与离线结果](Performance.md)。

**48.0.24** 减少 ZDO 读取、装备刷新、活动区域判断、迷雾粒子和植被生成中的重复计算。四个开关默认开启，联机由房主或专服同步。各端一同更新主插件和预加载器并重启。详见[第五轮测试和 VPO 对照](Performance.md)。

**48.0.23** 优化区域卸载、同帧地点查询和已有 ZDO 字段表的写入。三项默认开启，联机由房主或专服统一控制。各端一同更新主插件和预加载器并重启。详见[第四轮测试和适用条件](Performance.md)。

**48.0.22** 优化 AI 寻路区块刷新、碰撞高度筛选和建筑支撑计算。修复上版开启性能诊断后地形与存档统计可能越界的问题。联机各端请一同更新主插件和预加载器并重启。详见[第三轮测试及 VPO 对照](Performance.md)。

**48.0.21** 在 CPU 资源充足时，地形采样与大型世界存档快照可分别使用最多四路并行。角色移动、AI 和建筑更新在单次调用内复用自身 Transform 引用。联机各端请一同更新主插件和预加载器并重启。详见[多核设置和离线基准](Performance.md)。

**48.0.20** 优化大型基地的容器查询、取材预览、地面收纳和建筑支撑刷新，复用场景与生物生成查询。客户端的建筑合批和地形接缝默认共享每帧 2 毫秒的处理预算。房主、专服和所有客户端请同时更新主插件与预加载器并重启。详见[性能设置与离线测试](Performance.md)。

**48.0.19** 整合包 v1.0.35 收录附近仓库、共用箱和传送门列表更新。整理背包时从上方的可用格开始排列，方便在多行背包中找到物品。宝箱仍按原有方向设置整理。房主、专服和所有客户端请同步更新并重启。

**48.0.18** 附近仓库沿用共用箱的拖拽检查。其他人取走部分物品时，仅取还能拿到的数量。逐箱整理和跨箱整理选箱时会跳过正在传输的箱子，补货等回执到齐再显示结果。存取失败时区分受保护的格子、容器忙碌、工作台范围和访问权限。联机请将房主、专服及所有客户端一起更新到 48.0.18 并重启。

**48.0.17** 附近仓库右侧的「快速存入」按钮改回「存储」，六个中文按钮均为两字。自定义按钮文字和存取规则保持不变。请房主、专服和所有客户端同步更新并重启。

**48.0.16** 附近仓库的「更多」菜单用「跨箱整理」「逐箱整理」「整理此箱」区分整理范围。要把指定物品优先放到选中的箱子，使用「集中到此箱」。展开仓库时，右侧存储按钮默认显示「快速存入」。整理和存取规则不变。请房主、专服和所有客户端同步更新并重启。

**48.0.15** 附近仓库右侧框外竖排两组按钮。上方是「整理」「补货」「存储」，下方是「分箱」「搜索」「更多」。搜索时标题栏显示关键词和「清空」。物品格仍与背包逐列对齐。请房主、专服和所有客户端同步更新并重启。

**48.0.14** 附近仓库与物品栏等宽，每页 8 列 4 行，逐列对齐。「整理」「补货」「存储」竖排在木框右侧外面。整页 32 格均可框选拖动。请房主、专服和所有客户端同步更新并重启。

**48.0.13** 附近仓库每页 4 列 4 行。展开时「整理」「补货」「存储」移至仓库右侧竖排。背包物品拖到统一仓库任意格都优先跨箱合堆，再找空位，不会置换落点物品。要指定箱子，可拖到目标箱名称或切换到分箱视图。房主、专服和所有客户端请同步更新并重启。

**48.0.12** 在工作台建造范围内按 Tab 默认展开附近仓库。仓库改为八列物品格，支持按住鼠标拖入和拖出，管理操作收入「更多」。传送门目的地列表独立浮动，展开时保持设置窗口大小。详见[仓库操作和旧配置迁移](Modules.md#锄地耐力)。请房主、专服和所有客户端同时更新并重启。

**48.0.11** 普通雾气浓度、已探索区域的传送门标记、公开玩家标记的平滑显示与跳转距离、技能解锁提示、总等级统计和建造操作偏好改由本机控制。服务器继续管理位置广播、技能规则和建造权限。同步项有变更，请所有客户端和服务器更新并重启。

**48.0.10** 箱子内容预览默认关闭。每位玩家可在 F1 搜索「启用箱子内容显示」独立开关，只有通过守护石与箱子访问检查后才显示内容。配方追踪的箱内材料统计和刷新间隔也可单独设置。同步项有变更，客户端和服务器均须更新并重启。

**48.0.9** 物品配方图鉴默认关闭，已有本机配置保留原值。图鉴、配方追踪、罗盘和「我的小界面」的显示偏好由每位玩家独立设置。联机权限见[本机偏好与服务器规则](Modules.md#本机偏好与服务器规则)。同步项有变更，请房主、专服与所有加入者同时更新并重启。

**48.0.8** 物品栏、宝箱和附近仓库支持框选和批量拖放。从空格拖动框选，或按住 Ctrl + Shift 点选，松开按键后拖动高亮物品。锄地默认不耗耐力，可在 F1 调整。详见[锄地和物品栏操作](Modules.md#锄地耐力)。批量存取使用新消息格式，房主、专服和所有玩家请同时更新并重启。

**48.0.7** 修复额外快捷栏按键文字闪动，恢复范围捡起和蜂箱取蜜的提示翻译。炭窑可按窑口距离存煤，熔炉、高炉和炼钢窑可请求交接附近的煤箱。房主、加入者和专服需一同更新。

**48.0.6** 在游戏独占的 Windows 日志窗口关闭快速编辑，避免鼠标选中文字后日志输出阻塞。整合包预设将基础背包设为 7 行。已有配置优先，联机由房主或专服设置。

本版同时修复自动喂食和增强建造菜单的补丁加载失败，兼容独立安装的 Server Devcommands 1.120.0。单机、房主、加入者和专服使用相同版本，安装主插件和预加载器。旧独立 MOD 的配置在首次启动时按等价关系导入。整合包仅分发 `Anonymous.AllInOne.defaults.cfg`，个人设置和专服设置保存在各自的 `Anonymous.AllInOne.cfg`。

如果旧版启动时出现 `FieldAccessException` 或 `JToken.ToString` 的 `MissingMethodException`，请先备份角色和世界，将本机日志级别设为「信息」，更新并重启后确认日志出现“已加载 AllInOne v48.0.36”，再用存档副本检查装备槽、弹药槽和蓝图工具。如果日志出现 `Dropping ... invalid positioned items`，先核对角色背包，再检查当时的出生位置。已被游戏清理的世界对象需要从故障前的世界备份恢复。

本版改用游戏材质显示船桨，并在木筏生成时添加座位。整合包还将 [More World Locations](https://thunderstore.io/c/valheim/p/warpalicious/More_World_Locations_AIO/changelog/) 更新到 5.2.7，修复港口资源和地下遗迹谜题。各端请一并更新该插件的 DLL、资源清单和 Bundles 目录。

安装前备份角色、世界、配置，移走已经整合的独立插件及相应预加载器，保留待导入的旧配置。请先核对[独立 MOD 迁移说明](Modules.md#从独立-mod-迁移)，特别留意额外槽位、背包、箭袋、长船、技能及[驯养清单](../../docs/LetMeTameYou/README.md)。未发布的 AllInOne 开发版不作为迁移来源。

[整合设计、测试范围和实机验收](IntegrationReview.md)记录了各功能如何共享规则、资源与会话。离线检查使用 `python3 scripts/test-allinone.py`，有完整 Git 历史时加 `--historical-yaml` 复核旧整合包驯养清单。

所有配置统一在 **F1 → ConfigurationManager → AllInOne** 中调整。展开 **00 分类导航**，可按一级分类筛选功能组，默认显示全部。名称与说明随游戏语言显示，分类映射见 [ConfigLabels.cs](Localization/ConfigLabels.cs)，排列顺序由[配置注册](Core/Bindings.cs)与各功能模块决定。

**日志**　在「00 分类导航 → 日志级别」设置本机 AllInOne 的输出。客户端、房主和专服分别读取自己的 `BepInEx/config/Anonymous.AllInOne.cfg`，使用 `[Display.Menu]` 下的 `LogLevel`。升级后自动移除旧模块的日志选项，默认值为 `Warning`。

- `Off` 关闭全部 AllInOne 日志。`Fatal`、`Error`、`Warning`、`Info` 记录所选级别及更严重的消息。
- `Debug` 还会开启详细诊断和性能统计，建议排查问题后调回 `Warning`。控制台和文件仍遵循 BepInEx 自身的级别过滤。
- F1 修改即时生效。专服保存配置文件后自动重载。要检查启动阶段的日志，请在启动前设置。游戏内提示和命令结果不受此设置影响。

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

### 基地与制作站范围

各模块统一用 [BaseDetection.At(origin)](Core/BaseDetection.cs) 查询基地。[返回结果](Core/BaseCoverage.cs) 的 `Inside` 表示起点在工作台建造范围内，`Contains(target)` 要求同一张工作台同时覆盖起点和目标。两者只计算水平距离，边界不计入。多张工作台可同时覆盖起点，不能靠相邻工作台继续向外延伸。`Reach` 仅用于筛选候选对象。

客户端查询用于预览。服务端根据实际发送者的位置重新判断，另行校验守护石、容器权限和占用状态。拆船和家具移动按部件指定的制作站调用 [StationCoverage](Core/StationCoverage.cs)，家具移动还会检查高度和扩展件连接。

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

Unbound v41 的独立配置、角色进度和世界字段按[迁移范围](Modules.md#从独立-mod-迁移)读取。请先在存档副本中检查锁格、传送冷却、熔炉暂存产物和依赖免支撑标记的建筑。

客户端、房主与专服都要安装同一版主插件 `Anonymous.AllInOne`、Jötunn 2.30.3、JsonDotNET 和 YamlDotNet。整合包已包含这些依赖，见[依赖清单](package/manifest.json)。[Settings.cs](Core/Settings.cs) 管理配置分类和注册，[ServerSync.cs](Core/ServerSync.cs) 处理版本检查、会话锁定与断开恢复。

传送门专服辅助插件 GUID 为 `Anonymous.AllInOne.PortalMapServer`。[NetworkProtocol.cs](Core/NetworkProtocol.cs) 定义了地图共享消息 `AllInOne.MapShare` 和传送门消息 `AllInOne.PortalMap.Request`、`AllInOne.PortalMap.Reply`。上述地图和传送门消息包以四字节 `AIO2` 开头。地图共享的参与者以及传送门功能的客户端与服务端须使用同一版协议。请勿与 Unbound 同时加载。

## 构建

在仓库根目录运行 `dotnet build src/AllInOne/AllInOne.csproj -c Release`。生成的插件位于 `src/AllInOne/bin/Release/net48/AllInOne.dll`。
