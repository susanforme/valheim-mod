# AllInOne 48.0.1 整合复核

本次覆盖现有 18 个功能目录。兼容来源是原独立 MOD。配置对应表、导入顺序和安装路径见[迁移说明](Modules.md#从独立-mod-迁移)。**尚未运行真实 Valheim 角色或世界，联机未验证。**

## 1.0.24 发布复核

| 领域 | 合并后的执行路径 | 回归重点 |
| --- | --- | --- |
| [物品栏](Features/Inventory/InventoryModule.cs) | 栏位、背包物品和装备共同处理布局、重量、锁格及刷新。背包配方、存档和格位分别归属相应功能。 | 嵌套重量复原、墓碑有无暂存物品、旧角色格位和未授权转移 |
| [技能](Features/Player/Skills/SkillModule.cs) | 一次注册，固定技能 ID，经验经过同一路由。重叠的负重、航行和驯养能力各保留一份进度。 | 跨服倍率、旧 ID、推车与负重、驯养和繁殖重复通知 |
| [制作](Features/Crafting/CraftingModule.cs)和[显示](Features/Display/DisplayModule.cs) | 材料显示、最大数量和成功确认共用。取消或失败后不继续排队。烹饪按实际放入槽位记录技能。 | 批量输入互斥、跨箱扣料、返还上限、额外种植逐株扣料 |
| [仓储](Features/Storage/StorageDomain.cs)、生产和驯养 | 私有箱、物流占用和操作身份在提交时复核。交接采用独立回包，手动操作优先于同轮自动任务。 | 旧回包、所有权变化、储量跨箱汇总、关闭设备、自动喂食竞争 |
| [建造](Features/Building/BuildingDomain.cs)、地图和传送 | 建筑表按变化重建，地形与建造分别授权。蓝图仅粘贴布局和经许可的地形。地图共享经服务器转发。 | 禁建边界、合表撤销、地图晚加入、重复出发和断线重连 |

服务端可验证连接、角色与对象归属、距离和允许范围。远程烹饪等技能值来自角色所有者的同步数据，服务端无法独立核实其本地存档。旧角色、世界及联机仍需按下方清单实测。

## 规则与操作顺序

1. [配置注册](Core/Settings.cs)使用[稳定名称](Core/ConfigSchema.cs)。联机先等服务器完整配置。热改由服务器分发，客户端只保留本地偏好。预设、导入、翻译和服务器同步使用同一项定义。玩法端通过[共享规则](Core/ResourceRules.cs)解析继承和覆盖。
2. [容器索引](Core/ContainerIndex.cs)只挑选可能在附近的容器。查询结果不能作为授权。实际使用时复核精确距离、[角色和守卫石](Core/Network/WorldAccess.cs)、[容器隐私](Core/ContainerAccess.cs)、占用、当前所有者及对应功能的限制。专服代管的动物只能使用公共且未受守卫石保护的箱子。功能独立设置不能扩大对象权限。
3. [玩家操作与自动化](Core/ResourceTurn.cs)以本轮已到达执行端的请求为准。自动任务在 LateUpdate 复查同一资源是否已有玩家操作，其他资源可继续工作。已经开始提交的事务不被抢占。不同机器不共享帧号，网络延迟下的跨所有者竞争需要实测。
4. [制作授权](Features/Crafting/Materials/CraftAuthority.cs)覆盖远程跨箱配方、升级、批量及原版建造。服务端校验连接身份、材料上限、品质、距离和箱子所有权版本。回包只允许发起方继续原操作。快捷拉取、PlanBuild 自定义库存及直接给设备供料走各自的箱主校验与同步流程，需要单独验收。
5. [共享网络会话](Core/Network/PeerSession.cs)按连接维护通道，处理晚加入、断线和重试。各业务仍需独立校验请求。[会话结束](Features/Network/Session.cs)清理排队任务、连接、索引、角色及世界倍率。自定义网络标识和存档键分别见 [NetworkProtocol](Core/NetworkProtocol.cs) 和 [SaveKeys](Core/SaveKeys.cs)。

## 联动检查

| 功能目录 | 联动点 | 实机复核重点 |
| --- | --- | --- |
| Storage、Inventory、Food | 仓库、快速堆叠、补货、箱子交接与自动进食遵守各自的占用或栏位锁定规则 | 同种食物放在锁定格和普通格，只吃普通格。开箱与物流竞争时只收到一次响应 |
| Crafting、Production、Taming | 配方查询与扣料分离，设备同次循环复用候选，喂食提交前复核权限 | 制作、手动加料、设备与动物争用最后一件材料，核对保留量及物品总数 |
| Building、Farming、Display | 搬家具、改地形、采收、改箱名及交互沿用服务端身份与区域校验 | 改权、跨守卫石边界、操作中移交所有权，确认无越权或重复产出 |
| Map、Teleport、World | 地图传送核对连接，人物确认出发后再登记随行对象，载具传送与升级、货运、拆除互斥 | 取消或重复传送、船内旧格式货物、乘客切换、晚加入 |
| Player、Equipment、Combat | 潜行倍率和技能按基础值组合，退服清理耐久、技能、升级和视觉状态 | 换服、换角色及返回单机，倍率不重复叠加，旧外观不残留 |
| Gathering、CommunityPatch、Network | 关闭采集后取消相应队列，共用容器登记和连接扫描 | 运行中关停、卸载对象、配置分片异常、重连与专服空载 |

## 离线回归与性能

仓库根目录运行 `python3 scripts/test-allinone.py --historical-yaml`。需要 .NET 10 SDK、主项目依赖和历史提交 `95ac17d`。浅克隆可省略历史参数。脚本会检查双语键和预设、构建 Release 主插件与预加载器，再运行 20 个测试项目。历史模式从 Git 读取旧驯养 YAML，在临时目录比较 86 种生物的属性。测试包含真实导入器、部分生产代码及模拟的 Unity 和网络对象。

| .NET 10 离线负载 | 观测结果 |
| --- | --- |
| 80 个分散箱子，32 次同区查询 × 1,000 帧 | 位置读取 2,560,000 → 144,000 |
| 512 个分散箱子，相同查询 | 位置读取 16,384,000 → 800,000 |
| 80 个箱子全部命中，相同查询 | 位置读取 2,560,000 → 2,562,560，密集场景有额外探测开销 |
| 19 个模拟通道、10 个连接、1,000 轮 | 共享连接扫描 1,000 次 |
| 连锁伐木和采矿各空闲轮询 10,000 次 | 两个方法合计托管分配 880,000 → 0 字节 |
| 2,400 项配置中的 10,000 次索引查询 | 预热后查询分配 0 字节 |

以上数据仅描述指定代码路径。客户端帧时间、专服更新耗时、网络流量和实际 GC 仍需用相同世界、相同玩家数和相同负载做前后对照。

## 航海与仓储历史核查

此前核对 9 份独立插件压缩包中的版本、说明和实现，并沿 AllInOne 的按键、界面、权限、状态写入及同步路径检查。以下“已接入”表示有相应实现。**未在真实 Valheim 世界验收，联机未验证。** 原插件的附加功能仍有差异。

## 优先复核的六项

| 独立插件与本地核查版本 | 已接入的核心功能 | 已知差异与限制 |
| --- | --- | --- |
| ShipSense 1.0.0 | [仪表与乘客罗盘](Features/World/Sailing/ShipSenseHud.cs)支持四种航速单位、趋势、倒航、位置、缩放与耐久警示。[顺风](Features/World/Sailing/ShipSenseWind.cs)由掌舵人按 Ctrl + F9 切换。 | 默认自然风，按船保存。乘客航速按位置变化估算，低耐久阈值默认 30%。 |
| VikingOarsmen 3.4.0 | [划桨动画](Features/World/Sailing/RowVisuals.cs)、[音效](Features/World/Sailing/CrewSound.cs)、[服务端确认](Features/World/Sailing/SailingAuthority.cs)和[递减推力与转向](Features/World/Sailing/ShipPhysics.cs)均已接入。 | 递减与转向倍率默认为 0。动画、声音相位和高延迟下船主移交时的体力结算待实测。 |
| BoatAnchor 1.3.3 | [抛锚和保存](Features/World/Sailing/ShipPhysics.cs)兼容旧 BoatAnchored。[工具锤拆船](Features/World/Sailing/BoatDismantle.cs)由服务端授权，所有者复查船员、货物和占用后拆除。 | 针对有 Ship、Piece、WearNTear 的玩家建造船只。材料遵循原生返还规则。 |
| StorageMaster 1.2.0 | [统一与分箱视图](Features/Storage/Logistics/NearbyStorageWindow.cs)保持真实堆。[指定格拖放](Features/Storage/Logistics/NearbyStorageWindow.Input.cs)、[个人跳过与共享箱名](Features/Storage/Logistics/StoragePreferences.cs)、存取和整理共用仓库权限。 | 批量整理及归集最多 24 个空闲固定箱。单次批量请求最多传 512 个跳过 ID，超限拒绝执行。未覆盖拾取后自动整理、背包参与归集和独立设置弹窗。 |
| AzuAutoStore 3.1.4 | [服务器热同步与暂停](Features/Storage/Logistics/GroundStorage.cs)、[YAML 分箱](Features/Storage/Logistics/GroundRules.cs)、[鱼类筛选](Features/Storage/Logistics/LogisticsWorld.cs)已接入。 | 地面收取默认开启，要求箱内已有同类物品。水中吸鱼默认关闭。未开启吸鱼且专服没有水体模拟时跳过该鱼。未移植独立查找命令与存入特效。 |
| ZenDistributor 1.3.0 | [卸货](Features/Storage/Logistics/LogisticsAuthority.cs)支持船到板车、船或板车到箱子。[目标高亮和板车助力](Features/Storage/Logistics/CargoExtras.cs)已接入。 | 一次最多 12 个可用目标。牵引中的板车不可卸货或接货。助力针对标准板车，高亮需要可见的 WearNTear。 |

## 其余三项

| 独立插件 | 可使用的能力 | 仍有差异 |
| --- | --- | --- |
| CDEV EquipmentSlots 0.1.23 | [ExtraSlots](Features/Inventory/Slots) 的装备、弹药和 0–6 个快捷槽，默认 3 个。[外观](Features/Inventory/Equipment)支持四个部位和隐藏。 | 未覆盖角色模型预览、综合信息页、Alt 分页、独立珠宝槽和全部旧槽位数据迁移。卸下独立插件前先移走额外格物品。 |
| ItemStacks 1.2.0 | [堆叠与重量规则](Features/Inventory/Capacity/ItemRules.cs)支持全局和逐预制件设置。沿用已有配置，旧版只导入四个全局值。 | 不会自动按物品生成数百个设置，旧版逐物品键需手工对应预制件。原本不可堆叠的物品保持原样。 |
| SmartCraftStorage 0.12.2 | [附近制作](Features/Crafting/Materials/CraftFromContainers.cs)、[设备自动化](Features/Production/Automation/StationAutomation.cs)、喂养、维修和[附近补货](Features/Storage/Transfers/Restock.cs)已有对应实现。 | 现有补货面向背包中仍有的堆。缺零库存补回、随堆移动的制作锁、成熟作物自动入箱及 Epic Loot 专用献祭保护。制作计数与留一规则存在差异，跨所有者设备可能跳过容器。 |

## 航海与仓储此前的离线检查

- Release 编译及中英文键、占位符、配置清单检查。主插件同时注册单机、开房和专服逻辑，专服入口不依赖绘制面板。所有端需同时更新，旧版不能混用。
- 离线仓储测试用模拟箱子和物品运行实际转移代码及提取出的分组逻辑。甲箱 20、乙箱 10 保持两格，搜索合计 30。80 箱共 160 堆无截断。满箱最后一堆 40/50 可收地面 12 个中的 10 个，剩 2 个。另检查 1,000 组随机库存的 3,000 次归集、整理和卸货。测试未运行 Unity 界面和真实网络传输。
- 航海离线测试使用模拟物理与网络对象，覆盖耐久、航速、倒航、推力、船主变更、耐力倍率、锚定、恢复、递减、转向和推力变化等 24 个检查点。模拟重置不能证明真实存档已持久化。

- 另用模拟输入测试拖放、取消、跳过与改名，用双端规则快照检查 YAML 的范围、优先级、重置和无效文件。检查船到空闲板车优先、溢出再进箱子及实际接收者标记。通过反射核对 67 个补丁绑定。以上没有运行 Unity。

## 实机验收清单

| 环境 | 待验收 |
| --- | --- |
| 单机 | 用独立 MOD 的旧存档副本验证技能、背包、额外槽位与驯养清单。保存并重进，确认未重复导入。两箱石头分别 20 和 10，检查两种视图、Ctrl 与 Shift 操作和查看前后原箱数量。拖放、跳过、改名后重进。测试吸鱼、暂停与满箱溢出。划船、抛锚，保存退出再进世界复查。 |
| 房主和一名加入者 | 房主维修半径 10 米，加入者 30 米，验证双方均只能修到 10 米。房主关闭后加入者不得用本机配置或快捷键恢复。检查只有房主规则生效，双人划船每桨只记一次。开启递减、转向、顺风，检查乘客罗盘和划桨音效。开关共享开箱，核对视图、搜索和实际存取。 |
| 无界面专服和两名客户端 | 一名晚加入，两人操作同一堆、同一载具和地面掉落物。并发拆船、卸货、开箱，核对总数、船主切换、耐久与锚定状态，检查服务端日志。 |
| 会话和语言 | 热改配置和 YAML、断线重连、切换服务器、退回单机，测试缺少插件及版本不匹配。核对简繁中文、英文、其他语言回退及混合语言客户端。 |

## 48.1.0 公共逻辑与验证

- [网络会话](Core/Network/PeerSession.cs) 从实际连接查找当前客户端，管理员权限按服务端当前名单复核。房主保留本地路径。双向 RPC 需分别验证服务器请求和客户端响应。[请求序列和超时清理](Core/Network/PendingRequests.cs) 供各功能域复用，各域负责拒绝、撤销、所有权和回滚。
- [设备冷却](Features/Production/Automation/DeviceCooldown.cs) 按设备共享，普通设备从扫描开始计时，发酵桶从扫描结束计时。有效所有者才可执行补给。切换会话会清除冷却。
- [有界解压](Core/BoundedCompression.cs) 沿用旧存档格式。洞穴兼容每区最多 20,000 条操作，水位数据解压后必须为 8,987 字节。共享地图按本机尺寸校验，最多 8 MiB。压缩蓝图解压后最多 16 MiB、250,000 行，加载 PNG 预览时最多 16,777,216 像素。超出限制时拒绝读取。
- [地形生命周期](Features/World/Terrain/TerrainLifecycle.cs) 在保存、卸载与退出前处理待更新的水面。实机验收应包括挖通海沟后立即保存并退出、重新进入、跨区同时挖掘、切换所有者以及切换世界。
- [性能统计和帧预算](Performance.md#同帧任务调度) 分开控制。复测时让房主和加入者分别关闭和开启本机调试，核对补给、传送、地形变化和物品数量一致，再对比同一路线的长帧。
