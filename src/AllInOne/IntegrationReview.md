# AllInOne 47.4.0 航海与仓储功能复核

本次核对 9 份独立插件压缩包中的版本、说明和实现，并沿 AllInOne 的按键、界面、权限、状态写入及同步路径检查。以下“已接入”表示有相应实现。**未在真实 Valheim 世界验收，联机未验证。** 原插件的附加功能仍有差异。

## 优先复核的六项

| 独立插件与本地核查版本 | 已接入的核心功能 | 已知差异与限制 |
| --- | --- | --- |
| ShipSense 1.0.0 | [仪表与乘客罗盘](Features/World/Sailing/ShipSenseHud.cs)支持四种航速单位、趋势、倒航、位置、缩放与耐久警示。[顺风](Features/World/Sailing/ShipSenseWind.cs)由掌舵人按 Ctrl + F9 切换。 | 默认自然风，按船保存。乘客航速按位置变化估算，低耐久阈值默认 30%。 |
| VikingOarsmen 3.4.0 | [船员图](Features/World/Sailing/CrewHud.cs)、[音效](Features/World/Sailing/CrewSound.cs)、[服务端确认](Features/World/Sailing/SailingAuthority.cs)和[递减推力与转向](Features/World/Sailing/ShipPhysics.cs)均已接入。 | 递减与转向倍率默认为 0。面板、声音相位和高延迟下船主移交时的体力结算待实测。 |
| BoatAnchor 1.3.3 | [抛锚和保存](Features/World/Sailing/ShipPhysics.cs)兼容旧 BoatAnchored。[工具锤拆船](Features/World/Sailing/BoatDismantle.cs)由服务端授权，所有者复查船员、货物和占用后拆除。 | 针对有 Ship、Piece、WearNTear 的玩家建造船只。材料遵循原生返还规则。 |
| StorageMaster 1.2.0 | [统一与分箱视图](Features/Storage/Logistics/NearbyStorageWindow.cs)保持真实堆。[指定格拖放](Features/Storage/Logistics/NearbyStorageWindow.Input.cs)、[个人跳过与共享箱名](Features/Storage/Logistics/StoragePreferences.cs)、存取和整理共用仓库权限。 | 批量整理及归集最多 24 个空闲固定箱。单次批量请求最多传 512 个跳过 ID，超限拒绝执行。未覆盖拾取后自动整理、背包参与归集和独立设置弹窗。 |
| AzuAutoStore 3.1.4 | [服务器热同步与暂停](Features/Storage/Logistics/GroundStorage.cs)、[YAML 分箱](Features/Storage/Logistics/GroundRules.cs)、[鱼类筛选](Features/Storage/Logistics/LogisticsWorld.cs)已接入。 | 地面收取与水中吸鱼默认关闭。未开启吸鱼且专服没有水体模拟时跳过该鱼。未移植独立查找命令与存入特效。 |
| ZenDistributor 1.3.0 | [卸货](Features/Storage/Logistics/LogisticsAuthority.cs)支持船到板车、船或板车到箱子。[目标高亮和板车助力](Features/Storage/Logistics/CargoExtras.cs)已接入。 | 一次最多 12 个可用目标。牵引中的板车不可卸货或接货。助力针对标准板车，高亮需要可见的 WearNTear。 |

## 其余三项

| 独立插件 | 可使用的能力 | 仍有差异 |
| --- | --- | --- |
| CDEV EquipmentSlots 0.1.23 | [ExtraSlots](Features/Inventory/ExtraSlots) 的装备、弹药和 0–6 个快捷槽，默认 3 个。[外观](Features/Inventory/Wardrobe)支持四个部位和隐藏。 | 未覆盖角色模型预览、综合信息页、Alt 分页、独立珠宝槽和全部旧槽位数据迁移。卸下独立插件前先移走额外格物品。 |
| ItemStacks 1.2.0 | [堆叠与重量规则](Features/Inventory/ItemRules.cs)支持全局和逐预制件设置。沿用已有配置，旧版只导入四个全局值。 | 不会自动按物品生成数百个设置，旧版逐物品键需手工对应预制件。原本不可堆叠的物品保持原样。 |
| SmartCraftStorage 0.12.2 | [附近制作](Features/Crafting/CraftFromContainers.cs)、[设备自动化](Features/Production/StationAutomation.cs)、喂养、维修和[附近补货](Features/Storage/Restock.cs)已有对应实现。 | 现有补货面向背包中仍有的堆。缺零库存补回、随堆移动的制作锁、成熟作物自动入箱及 Epic Loot 专用献祭保护。制作计数与留一规则存在差异，跨所有者设备可能跳过容器。 |

## 已做检查

- Release 编译及中英文键、占位符、配置清单检查。主插件同时注册单机、开房和专服逻辑，专服入口不依赖绘制面板。所有端需同时更新，旧版不能混用。
- 离线仓储测试用模拟箱子和物品运行实际转移代码及提取出的分组逻辑。甲箱 20、乙箱 10 保持两格，搜索合计 30。80 箱共 160 堆无截断。满箱最后一堆 40/50 可收地面 12 个中的 10 个，剩 2 个。另检查 1,000 组随机库存的 3,000 次归集、整理和卸货。测试未运行 Unity 界面和真实网络传输。
- 航海离线测试使用模拟物理与网络对象，覆盖耐久、航速、倒航、推力、船主变更、耐力倍率、锚定、恢复、递减、转向和推力变化等 24 个检查点。模拟重置不能证明真实存档已持久化。

- 另用模拟输入测试拖放、取消、跳过与改名，用双端规则快照检查 YAML 的范围、优先级、重置和无效文件。检查船到空闲板车优先、溢出再进箱子及实际接收者标记。通过反射核对 67 个补丁绑定。以上没有运行 Unity。

## 实机验收清单

| 环境 | 待验收 |
| --- | --- |
| 单机 | 两箱石头分别 20 和 10，检查两种视图、Ctrl 与 Shift 操作和查看前后原箱数量。拖放、跳过、改名后重进。测试吸鱼、暂停与满箱溢出。划船、抛锚，保存退出再进世界复查。 |
| 房主和一名加入者 | 主客设置不同的半径、划船开关和耐力倍率。检查只有房主规则生效，双人划船每桨只记一次。开启递减、转向、顺风，检查乘客罗盘和划桨音效。开关共享开箱，核对视图、搜索和实际存取。 |
| 无界面专服和两名客户端 | 一名晚加入，两人操作同一堆、同一载具和地面掉落物。并发拆船、卸货、开箱，核对总数、船主切换、耐久与锚定状态，检查服务端日志。 |
| 会话和语言 | 热改配置和 YAML、断线重连、切换服务器、退回单机，测试缺少插件及版本不匹配。核对简繁中文、英文、其他语言回退及混合语言客户端。 |
