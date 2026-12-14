# AllInOne 配置与迁移

## 在 ConfigurationManager 中设置

按 **F1 → AllInOne → 00 分类导航 → 一级分类**。下拉框默认选「全部」。选「01 生产自动化」后，展开「01 生产自动化 / 炭窑」即可找到「炭窑搜索半径（米）」。整合包预设为 **2 米**，修改它不会影响熔炉或高炉。将鼠标停在选项上可查看用途、单位、联机控制范围和当前配置键。

「一级分类」只在本机保存（`[Display.Menu] TopicFilter`），只筛选 AllInOne 的分组，不会开关功能或更改服务器规则。搜索两个或更多字符时可以跨分类查找，清空搜索框后恢复之前选中的分类。若筛选后仍能看到其他分类，请检查 ConfigurationManager 的「Show unbrowsable settings」是否已开启。

| 在 F1 中查找 | 当前配置节与键 | 整合包预设 |
| --- | --- | --- |
| 共享取材半径 | `[Resources] RangeMeters` | 25 米 |
| 默认保留最后一件 | `[Resources] LeaveOne` | 关闭 |
| 制作保留最后一件 | `[Crafting.Containers] LeaveOne` | `Inherit`，跟随共享规则 |
| 按设备生产保留最后一件 | `[Production.General] LeaveOne` | `On`，独立保留一件 |
| 按设备独立配置 | `[Production] PerStationAutomation` | 开启 |
| 炭窑搜索半径 | `[Production.Kiln] RangeMeters` | 2 米 |
| 容器取材半径 | `[Crafting.Containers] RangeMeters` | 0，继承共享半径 |
| 范围修理半径 | `[Building.Repair] RangeMeters` | 15 米 |
| 冲刺切换耐力消耗 | `[Equipment.FastSwap.Balance] SprintStaminaCost` | 0 |
| 保留物品、保留技能、保留食物效果 | `[Death] KeepInventory / KeepSkills / KeepFood` | 开、开、关 |

制作、各设备和共享生产模式的取材半径设为 0 时继承 `[Resources] RangeMeters`（1 到 200 米）。例如把共享半径改为 12 米，新装时制作可取到 12 米内的材料，炭窑仍为 2 米。将炭窑的 `RangeMeters` 改为 0 后，它才跟随共享半径。维修、附近仓库和快速存入保留各自范围，维修半径设为 0 恢复原版。

制作和按设备生产的 `LeaveOne` 支持 `Inherit`、`On`、`Off`，依次代表跟随共享值、每个箱子内每种材料保留一件、可取完。玩家主动操作优先，自动化会跳过正在使用、已预留或不再有权限的箱子。调整取材范围或保留数量不会扩大访问权限。

设置窗口由 ConfigurationManager 提供。蓝图复制确认和玩家传送列表保留，缩放和透明度只影响游戏窗口。蓝图范围统一在 F1 调整。

- 标记首领祭坛、标记地牢与地标、重载游戏翻译改为可选快捷键。默认均未绑定，打开配置或加载文件不会执行这些操作。
- 箱子行数、自动标记排除名单和共享自动化的设备排除名单使用原有文本格式。例如箱子行数填 `piece_chest_wood=5,piece_chest_blackmetal=8`。多项用英文逗号隔开，具体示例见各项说明。
- 包内 [ConfigurationManager](https://github.com/shudnal/ConfigurationManager) 1.1.28 读取插件注册的 BepInEx 配置项。找不到设置时检查搜索、分类折叠和只读项过滤。服务端无需安装可视化管理器。
- 新增设置时在 [Bindings.cs](Core/Bindings.cs) 或相应模块中使用 [Settings.Bind](Core/Settings.cs)，使用 `Loc.T` 读取[中英文词库](Localization/Translations)中的显示名和说明，在 [ConfigLabels.cs](Localization/ConfigLabels.cs) 中维护一级分类编号和功能分组。注册顺序决定组内排序。配置落盘和同步统一采用 [ConfigSchema.cs](Core/ConfigSchema.cs) 的分节和键名，不随显示语言改变。仅纯本机偏好可加入 `Settings.Local`，新增同步类型需检查 [ServerSync.cs](Core/ServerSync.cs) 的收发类型。

## 简易蓝图

在 **F1 → AllInOne → 04 建造与蓝图** 开启「蓝图工具」（默认关闭）。联机由房主或专服开启。以下是默认快捷键。

- **F7** 以当前位置为中心选择范围，确认复制后保存为本机 `BepInEx/config/AllInOne/Blueprints/*.aiobp`。复制不会带走库存、所有权或标牌文字。
- **F8** 打开本机列表。第一次打开时选择最近修改且可读取的蓝图，再次打开时优先选择本次会话上次复制或选中的文件。手持耕地钯时，若种植切换也绑定 F8，请先收起工具。
- 点击文件可查看部件数、范围和旋转预览。可刷新、重命名或二次确认后永久删除本机文件。删除不拆除已放置的建筑，不影响其他玩家。没有 `.aiobp` 时显示只读的 Unbound `.vtbp` 版本 2 文件。蓝图符文的共享库独立管理。
- **放置** 需要服务器批准。普通加入者还需服务器允许蓝图符文和直接建造。地形需另行授权，超出当前建筑范围时不能放置。48.0.2 新增放置范围校验，客户端、房主和专服均需更新并重启。

## 安装和服务端控制

- 主插件为 `BepInEx/plugins/Anonymous-AllInOne/AllInOne.dll`，配置为 `BepInEx/config/Anonymous.AllInOne.cfg`。单机读本机，开房读房主，专服读专服。所有端安装同一版 DLL，当前为 48.0.8。专服无须打开图形菜单。
- 服务器下发完整配置后，加入者只能查看玩法项。远程管理员仅可通过生物传送的草稿流程提交该模块规则，由服务器验证权限与版本后应用。界面布局、语言、显示和快捷键等偏好保留在本机。离开世界后恢复本机值。
- 房主可在游戏中修改。专服每两秒检查一次配置文件，写入稳定一秒后重新读取，生效的变更同步到在线客户端。初次创建对象时应用的设置（如高炉额外矿种）需要重新加载对象，角色加载和成就补录设置在下次相应加载时应用。修改 DLL、可选扩展或版本后重启各端。
- [整合包清单](../../profiles/valheim.json) 只写预设值，其余项由插件首次启动补齐。升级时清理下表的独立 DLL，保留旧配置备份。各模块支持的旧数据导入范围见升级说明。不要同时加载 Unbound。切换前备份角色和世界，尤其是成就模块默认会清除角色及物品的作弊标记，退服不会撤销已经写入的存档变化。

## 从独立 MOD 迁移

1. 退出游戏并停止服务器，备份角色、世界和整个 BepInEx 目录。各端移走已整合的独立 DLL 和预加载器，保留它们在 `BepInEx/config` 下的原配置。个别模块还需保留角色数据、配方或规则文件，见下文各模块说明。
2. 首次启动时按以下顺序决定各配置项的值。已有 `Anonymous.AllInOne.cfg` 中的当前键优先，其次为独立 MOD 可识别的等价设置，再取整合包 `Anonymous.AllInOne.defaults.cfg` 的预设，最后用代码默认值。多个来源映射到同一项时按[读取顺序](Core/LegacyModuleConfig.cs)取首个映射。保留了旧独立 MOD 的取材范围时，该范围会独立生效。想改用共享范围，请将对应范围设为 0。
3. 核对 BepInEx 日志中的导入、保留和跳过记录。统一导入器按源文件在 `[AllInOne.Migrations]` 记录处理标记，已处理的来源不会因重置某项再次导入。旧配置只读。后续通过 F1 或 `Anonymous.AllInOne.cfg` 调整。独立模块专用的数据导入流程另见下文。
4. 在角色和世界副本里复核物品、技能、船只、传送门和自动化，再正常保存并重进。回退须一起恢复备份的插件、配置、角色和世界。

兼容范围是原独立 MOD 中当前仍有等价实现的设置与支持的旧存档数据。已退役的功能（例如 FortifyFloor）不会自动恢复。未发布的 AllInOne 开发版配置不在迁移范围内。下文带版本号的章节记录各批次功能来源与注意事项，安装时统一使用当前整合包对应版本。

### 支持范围与旧存档

统一导入器识别 50 个独立 `.cfg` 来源。其中 49 个支持全部或部分等价设置，FortifySkillsReborn 的 `FortifyFloor` 仅提示，无对应规则。HammerTime、MorePrefabs、CDEV、SmartCraftStorage、StorageMaster、DeathTweaks 等仅导入已核实的选项。例如 CDEV 只转换快捷键，不能据此推断旧额外栏位中的物品已搬移。独立 YAML 和模块专用导入器另计。

| 来源 | 处理方式 |
| --- | --- |
| Unbound v41 的 `leka2.unbound.cfg` | 优先级低于相应的专项独立 MOD。按原配置节、键和类型匹配 206 个固定配置及 24 个技能倍率。跳过已移除或已替换的 32 个固定选项 |
| Unbound 角色 | 导入锁定格、守护之力和回家、玩家、地图三种传送冷却。已有新值优先，一次导入后解锁不会复活旧锁 |
| Unbound 世界 | 由熔炉当前所有者接管暂存产物并记录导入标记，避免重复产出。蓝图免支撑标记仍受当前服务器开关约束 |
| Unbound 文件 | 没有新蓝图时，从 `Unbound_blueprints/*.vtbp` 读取版本 2 蓝图。没有新标记文件时读取 `Unbound_pins.txt`。均位于 BepInEx/config 下，只读旧文件 |
| 技能、背包、额外栏位及长船 | 保留可识别的旧字段。技能记录逐项校验，坏记录不应覆盖已迁移进度。更换栏位 MOD 前按对应插件说明转移装备并备份角色 |
| LetMeTameYou | [旧 YAML 清单](../../docs/LetMeTameYou/README.md)导入服务器维护的规则，客户端按服务器下发的版本生效 |

## 1.0.24 整合包预设对照

本版使用 AllInOne 48.0.1。所有端同时更新，避免混用旧的交接、种植、驯养和地图协议。迁移只读取被整合的独立 MOD，配置节按玩法命名。全新安装采用下列预设，已有个人设置和已经导入的独立 MOD 配置优先。联机玩法由服务器决定。

- `Inventory` 使用 9 行物品栏，木箱和私人箱各 6 行，其余两类指定箱子各 12 行，堆叠倍率为 3，物品重量倍率为 0.5。`Inventory.Slots.ItemWeightFactor` 中装备、弹药和食物格的重量系数为 0。`Weight` 中的 `NoWeightLimit` 为 `true`，基础负重取角色原有上限与 `MaxCarryWeight`（600）中的较大值，再应用状态效果和世界倍率。
- 负重、航行、驯养分别在 `Skills.Hauling`、`Skills.Sailing`、`Skills.Taming` 下配置。任一组规则打开就显示技能。两组都开启时基础规则负责重复的经验与效果，专属效果仍可生效。旧角色同一技能有两份进度时取较高等级，同级取较高进度。
- 蓝图导入保留布局，可选择地形。为防止复制库存和权限，粘贴不还原容器物品、所有者、标牌文字等对象状态。

### 独立 MOD 预设来源

以整合前的 [valheim.json](../../profiles/valheim.json)（提交 `95ac17d`）为准。移除的 41 个独立包中，以下 10 个在原清单里有自定义设置。下表列出这些来源在当前配置中的位置。整合包预设只分发到 `Anonymous.AllInOne.defaults.cfg`。

| 原模块 | AllInOne 配置节 | 整合包预设与范围 |
| --- | --- | --- |
| ExtraSlots | `Inventory.Slots` | `SlotsProgressionEnabled = false`，额外栏位不按进度解锁。 |
| AAABuildMenu | `Building.Menu.Display` | 建造菜单快捷固定、固定标记、已固定标签页均关闭。保留 RecipePinner 独立快捷键和材料追踪。 |
| CraftFromContainers | `Crafting.Containers` | 原 `ContainerRange` 导入 `RangeMeters`。全新安装为 0，继承公共的 25 米。 |
| LazyVikings | `Production.Kiln` | 开启按设备独立配置，炭窑半径 2 米，其他设备不受影响。 |
| DeathTweaks | `Death` | `KeepAllItems = true` 对应 `KeepInventory = true`，`ReduceSkills = false` 对应 `KeepSkills = true`。普通死亡和世界强制重置技能均保留技能。 |
| FortifySkillsReborn | `Death` | 原 `FortifyFloor` 仅在技能会降低时限制损失。原预设已禁止死亡降级，因此沿用 `KeepSkills = true`。移除强化系统后不再计算强化下限，手动关闭保留技能时按世界规则结算。 |
| FastSwap | `Equipment.FastSwap.General / .Balance / .Features` | 开启，冲刺切换消耗 0，允许攻击取消和跑动切换，仅装备和消耗品免减速。 |
| Quick Stack | `Storage.Stack.Localization` | 三个按钮默认跟随游戏语言，中文显示「整理、补货、存储」。已保存的自定义标签优先。 |
| Recycle N Reclaim | `Crafting.Reclaim.InventoryRecycle` | 拖曳回收快捷键 `DiscardHotkey` 为 `Backspace + LeftAlt`。 |
| LetMeTameYou | `Taming.General` | 驯服后饱食时长倍率 4。原 YAML 的 86 种生物规则已写入 [TameDefaults.cs](Features/Taming/Domestication/TameDefaults.cs)，默认驯服时间 180 秒，可用「生物规则覆盖」单独调整。 |

## 47.4.0 航海、仓储与装备外观

所有客户端、房主和专服统一更新并重启。安装过下表中的独立插件时，先备份角色、世界和配置，再将独立插件移出各端的 `BepInEx/plugins`。如果用过 CDEV EquipmentSlots，移除前先取回墓碑物品，把旧装备栏、快捷槽、箭袋及额外格中的物品移入普通背包或箱子，再保存角色。新规则在 `Anonymous.AllInOne.cfg` 中统一配置。

| 原独立 MOD | AllInOne 中的入口和行为 |
| --- | --- |
| DFG-ShipSense 1.0.0 | 掌舵时按 `Ctrl + F9` 切换本船顺风。乘客可看罗盘。仪表支持四种航速单位、加减速趋势、倒航、耐久格式和警戒线，也可调整位置和缩放。 |
| KalellModding-BoatAnchor 1.3.3 | 对准船舵按 `Shift + E` 抛锚或起锚。锚定水平位置随世界保存。用工具锤的拆除操作回收玩家建造的船，须先下船、离舵并清空船舱。 |
| fabenejr-VikingOarsmen 3.4.0 | 装备船桨在船上入座，按 W/S 调档。俯视图显示乘员及档位，划桨声和水花跟随世界时钟。船桨沿用原预制件 ID，资源附带 [MIT 许可](Features/World/Sailing/Assets/VikingOarsmen-LICENSE.txt)。 |
| CharmingBeaver-StorageMaster 1.2.0 | 按 `左 Shift + F9` 查看附近仓库，默认不随物品栏自动显示。支持原版 Shift 分堆、搜索、分箱、跨箱搬运和同类归集。 |
| ZenDragon-ZenDistributor 1.3.0 | 对准船舱或板车按 `Alt + F9`，也可在面板点击卸货。船舱优先卸至空闲板车，余货进入附近固定箱。板车只卸至固定箱。绿光标记实际收到货物的目标。 |
| Azumatt-AzuAutoStore 3.1.4 | 服务端可启用地面收取及水中吸鱼，两项默认均关闭。兼容 `Azumatt.AzuAutoStore.yml`。按 `左 Shift + .` 临时暂停或恢复自己建造的附近箱子。 |
| Zellds-SmartCraftStorage 0.12.2 | 快速存入、补货、跨箱取材、设备供料和产出收取、动物喂食、装备维修沿用现有模块。联机自动供料与收取按设备建造者的容器和守护石权限执行。 |
| CDEVx-CDEV_EquipmentSlots 0.1.23 | 装备栏和快捷槽由 ExtraSlots 管理。`Shift + F11` 打开装备外观，可选择头盔、胸甲、腿甲和披风的展示样式及隐藏状态。护甲与装备效果按实际装备计算。 |
| mtnewton-ItemStacks 1.2.0 | 在「背包与制作」设置全局堆叠倍率、逐物品堆叠上限和重量规则。首次发现旧配置时尝试导入四项全局设置，AllInOne 已保存的值优先。逐物品设置需按预制件 ID 填写，格式见 F1 说明。 |

[九个独立 MOD 的功能复核和实机验收清单](IntegrationReview.md)

**航行与卸货**

- 新船默认自然风。掌舵人切换顺风时由服务器核对操舵者、距离及权限，状态跟随本船保存。服务器可关闭 `AllowTailwind`，或要求有人掌舵才生效。乘客罗盘、耐久警示线（默认 30%）、单位、位置及缩放可在 F1 自行调整。
- `Sailing.Ships` 下的 `CrewFalloff` 与 `SteeringMultiplier` 沿用独立插件默认值 0。想开启可分别设为 `0.1` 和 `1`。等档三人总推力为单人推力的 2.71 倍，仍受总推力和船速上限限制。左右同档可抵消转向，倒档反向。服务器统一档位倍率、节奏、推力和耐力，玩家可调音量及显示。旧 VikingOarsmen 配置仅导入有对应实现的设置。
- 拆船沿用工具锤、工作台、建造区及守护石检查。有人在船上、船舱非空、正在使用或船只正在卸货、传送或升级时拒绝拆除。材料按游戏规则返还。
- 卸货前离舵或放下板车。以货舱为中心默认 10 米，最多选 12 个有权限的空闲目标。先选板车再选固定箱，每类优先装有同类物品的目标，放不下的留在原处。实际接收目标有可高亮部件时默认亮 5 秒。标准板车的质量默认上限为 100，设 0 可关。助力效果默认匹配 `Potion_strength`，可配置挂接距离及翻车挂接。

**自动入箱与分类**

单机或服务器读取 `BepInEx/config/Azumatt.AzuAutoStore.yml`，每秒检查变更，有效规则同步给加入者。文件可省略。已启用的文件被删除、超过 256 KiB 或语法错误时暂停自动入箱和 P 键存入，修复文件后恢复。写入 `{}` 可清除限制。以下示例按箱子预制件分类，同类箱子共用规则。

```yaml
groups:
  Rocks: [Stone, BlackMarble]
piece_chest_wood:
  range: 8
  exclude: [Rocks, Fish]
  includeOverride: [BlackMarble]
piece_chest_private:
  range: 0
```

木箱拒收石头和鱼，黑色大理石例外。名称区分大小写。`exclude` 和 `includeOverride` 也用于一键存入。半径只影响地面物品，0 停止该类箱子自动吸取。地面收取默认范围 5 米，掉落等待 2 秒，箱内须有同类物品。吸鱼跳过已上钩的鱼。暂停键只影响仓库半径内自己建造且可访问的箱子，默认持续 10 秒。

**锄地耐力**

F1 的「地形工具 → 锄地消耗耐力」默认关闭。原版锄头整地和耕耘机开垦土地时，耐力为零也能操作。开启后按建造耐力设置扣除。播种、锤子、铲子、材料和耐久沿用各自规则。地形锄头使用「地形锄头 · 杂项设置 → 启用耐力消耗」，新配置默认关闭。两项均由房主或专服同步，已有配置保留原值。

**物品栏与附近仓库（Tab）**

- 物品栏超过四行时，第一行快捷栏固定，下方显示三行和下一行的顶部。鼠标放在物品栏内滚动，或拖动右侧滚动条。手柄选中下方格子时自动滚动。装备和额外快捷栏位置不变，滚动不改变背包容量。

- 按 `Tab` 默认只打开物品栏。`左 Shift + F9` 可打开或切换下方的附近仓库。关闭物品栏即清除本次显示选择、搜索和目标箱。想自动显示时，在「附近仓库」开启「随物品栏自动显示」，仅影响本机。服务器仍控制仓库开关、范围和存取权限。直接打开宝箱或随身背包时使用原有界面。
- 对准未打开的箱子时，默认不列出箱内物品。「我的小界面 · 悬停 · 箱子 · 内容」中的「启用箱子内容显示」由房主或专服控制。已有配置保留原值。
- 统一仓库按箱子距离和箱内格子顺序展示每一堆物品。悬停查看来源，按 F 搜索或右键仓库物品查找同类。合计和每箱小计不计玩家物品栏。用目标容器两侧的箭头切换箱子，分箱视图保留实际行列和空位。每页最多 24 格，搜索覆盖所有可访问的箱子。
- 从空格按住左键拖动可框选。按住 `Ctrl + Shift` 可从有物品的格子开始框选，也可以逐个单击增减选择。从选中格开始框选会减选。松开修饰键，从任一高亮格拖到目标格后松开左键，右键取消。关闭窗口、翻页、切换视图会清除选择。
- 物品栏可与打开的宝箱、附近仓库双向批量存取。同栏拖动只放入空格。统一仓库中可跨箱选择，拖到另一堆物品会转入它所在的箱子，拖到目标容器名称或空白格会转入当前目标箱。跨箱操作要求相关箱子空闲。批量移动跳过快捷栏、装备、任务物品、收藏和锁定格，不交换已有物品。空间不足时余量留在原处。每个箱子的存取单独确认。
- 点击拿起物品，再点击目标格放下。Shift + 点击使用游戏原有的分堆数量窗口。Ctrl + 点击仓库物品取回，Ctrl + 点击物品栏物品存入目标箱。可拿起后切换目标箱或翻页，右键取消。不同物品须整堆交换。开启格子锁后可 Alt + 点击物品栏格子切换锁定。
- 选中目标箱点「跳过此箱」，该箱仍可浏览、手动存取。个人跳过名单按角色和世界保存，影响一键存入、补货、批量整理、归集和卸货目标。不会改变其他玩家的选择或服务器地面收取。改名需启用自定义箱名且固定箱空闲，最多 32 个字符，留空恢复默认。名称对所有人可见。
- 「归集到目标箱」优先将所选物品集中到目标，再尝试在剩余的同类箱之间归集。「同类归集」先集中相同物品，再将肉类、木材、矿石、金属、作物等分别放到同类库存多且有空位的箱子。不同物品不会合成一堆。「整理附近箱子」只逐箱整理。三种批量操作均处理最多 24 个有权限的空闲固定容器，指定归集会保留来源箱及目标箱。浏览、搜索和切换视图不移动物品。
- 面板打开时，P 一键存入会先找相同物品，再找同类，最后使用其他空位，包含普通格中的不可堆叠物品。默认范围 10 米，不超过仓库范围（默认 15 米）。面板关闭时 P 沿用快速堆叠。L 补货沿用补货范围、物品类型与上限。O 整理物品栏。搜索不限制范围操作。
- 清空搜索后可全部存入目标箱或全部取出。仓库存入跳过快捷栏、额外栏位、已装备物品、任务物品、收藏物品、收藏格和锁定格。空间不足的余量留在原处。整理使用服务器的排序与合堆设置。
- 单机安装 AllInOne 即可。房主或专服及所有加入者需安装同一构建，更新后重启游戏和服务器。仓库浏览和切换页面只读取库存，联机存取由服务器校验请求、箱子所有者确认。
- 「允许多人同时开箱」默认开启。有权限的玩家可以查看和存取他人正在使用的箱子，当前箱主确认每笔操作。关闭后，面板和合计排除使用中的箱子，存取也会重新检查占用状态。整理箱子、跨箱转移和卸货需要容器空闲。

航行玩法、容器范围、自动化、外观功能开关及物品堆叠和重量均跟随房主或专服。各玩家可自行调整纯显示选项和按键。高炉额外矿种在对象载入时应用，改值后需重新载入相关对象。首次验收请使用角色与世界副本，重点核对旧船桨、锚定船只、超限物品堆叠和旧角色装备槽。开房和专服分别用故意冲突的配置验证服务器规则，再测晚加入、掉线重连、两人同时卸同一艘船和容器装满时的物品总数。

## 47.2.0 多人网络优化

AllInOne 内置 [Smoothbrain Network 1.1.1](https://valheim.hexium.gg/mods/Smoothbrain/Network) 的网络优化，整合包仍为 30 项。**预览版仅供副本测试，尚未完成真实世界和联机验收。**

### 升级与配置

1. 退出游戏并停服，备份角色、世界和 BepInEx。自行安装过 Smoothbrain Network 的用户须将独立插件目录（含 `Network.dll`）移出 BepInEx，保留 `BepInEx/config/org.bepinex.plugins.network.cfg`。两个插件不能共存。
2. 各端安装同版 AllInOne 主插件、预加载器和整合包依赖后重启。
3. 首次找到旧配置时，将 17 个旧选项中缺失的值导入 `Anonymous.AllInOne.cfg` 的 `Network.*` 各节。已有值优先，On/Off 转为布尔值。成功后在 `[AllInOne.Migrations]` 写入 `org.bepinex.plugins.network.cfg = 1`，之后只读新配置。旧文件保留作备份。网络模块不增加角色或世界存档字段。
4. 在 **F1 → AllInOne → 09 世界与采集** 搜索「网络」。新增总开关默认开启。共 18 项，只有「记录补丁冲突」由本机控制，其余单机读本机，联机由房主或专服同步。连接参数在同步完成后应用，改值后最多约一秒刷新。修改插件、切换冲突插件须重启。

### 生效范围

- **世界对象发送**　每帧按人数和经过时间轮转。默认基准间隔 0.05 秒，最多 10 个连接时目标为每个连接每秒 30 次，15 个及以上为 20 次，中间逐步降低。每帧每个连接最多一次，受实际帧率、发送队列及每帧上限限制。默认每批 20480 字节，保留原版排队检查。服务器按归属已核实的角色位置选择附近对象，在原版所有权和类型分组内优先发送玩家、船和生物。不会改写其他系统使用的参考位置。
- **连接与带宽**　只给当前 Steam 连接设置速率、超时和缓冲区，跳过 PlayFab。关闭「启用增强模式」只提高 Steam 发送上限，关闭「自定义 Steam 连接参数」也保留该上限。两种情况下均沿用默认缓冲区和速率下限，避免强制分配大队列。关闭「启用网络优化」恢复原版调度和继承的 Steam 参数。握手时仍保护客户端接收窗口，最多暂存 256 个提前到达的世界数据包或 8 MiB，注册成功后按序回放，超限则断开并记录原因。
- **地图**　服务器默认每 0.5 秒推送已公开位置的角色，最多 256 人。客户端只平滑原版已有的公开标记。位移达到 50 米时直接跳转，快照过期或停用后交回原版。退服时清理连接和标记缓存。
- **Server Devcommands**　1.120.0 仍作为独立插件安装。其隐身补丁与 AllInOne 的发送批量优化可同时运行。开启隐身隐藏时，AllInOne 会从额外的地图快照中排除隐身玩家。只对已识别的 `SendZDOs` 隐身补丁免除冲突警告，其他修改仍按原规则检查。
- **兼容与负载**　检测到 VBNetTweaks 或 Valheim Plus 时暂停本模块。ReturnToSender 已接管调度、或其他插件修改同一轮转方法时保留外部调度。更短间隔和更大批次可能增加 CPU 和上传压力。大型基地可先降低每帧处理的连接数，再比较延迟和帧耗时。

**副本验收**　单机修改配置后保存重进，检查原有建筑和物品。开房与专服分别用冲突配置测试服务器改值、关闭总开关、晚加入、重连、切服和回到单机。专服用两名不同语言的客户端检查同一容器、公开位置开关、传送、Steam 和跨平台连接。验证缺少插件或版本不匹配时的提示与拒绝连接。

## 47.1.0 社区修复与性能优化

整合包由 32 项减至 30 项。AllInOne 47.1.0 的 `CommunityPatch` 统一接管 MidnightMods-ValheimCommunityPatch 0.49.0 和 BarryWhite-ValPerfPatcher 1.0.32 在本包中的一部分修复与优化。**本版供副本试用，尚未完成实机存档及联机验收。**

### 功能与限制

| 新增功能 | 默认行为和边界 |
| --- | --- |
| 建筑渲染批处理 | 客户端按 16 米分区，合并使用相同材质与渲染设置的静态建筑。每组至少 3 个渲染器，每帧最多处理一批 32 件、6 万顶点。动态物件、透明材质、独立 LOD、复杂子网格或不兼容的着色器保持原样。选中、移动、破坏及天气特效变化时恢复独立渲染。只调整显示，不改建筑网络对象、支撑和交互。 |
| 多核群系图 | 以服务器规则为准。游戏主动生成群系图时最多使用 8 个工作线程，共用只读数据，各自维护河流查询缓存。完成全部计算后才交给原版继续划分区域。发现其他生成补丁、签名不匹配或计算失败时走原版流程。不清除旧地图缓存，不强制重新生成世界。 |
| 地形接缝 | 客户端合并处理地形工具、DirtyHoe 和蓝图引发的刷新。显示网格高差在 25 厘米内时取共享高度，更大高差加竖直面遮缝。同步相邻地块的显示涂层、法线和切线，处理泥泞沼泽、黑暗林山与北境平原之间的材质过渡。不会重写碰撞、耕地判定、地形存档或建筑地基。 |

**副本验收建议**　用同一角色和世界副本对比开关前后的大型基地、建筑高亮、雨雪、拆除、蓝图和跨区块地形编辑。保存重进后检查地基、道路、耕地与地图。测试群系图时比较同种子、同游戏版本生成的结果，不要为测速删除旧存档。专服和房主分别测试冲突配置、晚加入、切服和版本不匹配。建筑和地形显示选项可在本机切换，群系图开关在下次游戏请求生成时生效。

### 从独立社区修复插件升级

1. 退出游戏并停服，备份角色、世界和整个 BepInEx 目录。房主、加入者和专服都要升级。
2. 将 `BepInEx/plugins/MidnightMods-ValheimCommunityPatch/`、`BepInEx/plugins/BarryWhite-ValPerfPatcher/` 和 `BepInEx/patchers/BarryWhite-ValPerfPatcher/` 移到 BepInEx 目录外。自定义安装路径也要检查 `ValheimCommunityPatch.dll`、`ValPerfPatcher.dll` 和 `ValPerfPatcher.Preloader.dll`。直接覆盖解压会留下冲突文件，可能导致 AllInOne 无法加载。
3. 各端安装 `BepInEx/plugins/Anonymous-AllInOne/AllInOne.dll` 和 `BepInEx/patchers/Anonymous-AllInOne/AllInOne.Preloader.dll`，保留整合包依赖。预加载器只在内存中补齐旧模组使用的 SoftReference.Name 访问器，不修改游戏文件。更换 DLL 后重启对应进程。
4. 首次启动前，保留 `BepInEx/config/MidnightsFX.ValheimCommunityPatch.cfg` 和 `BepInEx/config/valheimmods.ValPerfPatcher.cfg`。各端只导入已支持的配置，目标为 `BepInEx/config/Anonymous.AllInOne.cfg` 下的 `World.Patches.*` 各节，已有新值优先。寻路连接上限只处理一次，两个旧开关冲突时优先采用 ValPerfPatcher 的设置。成功导入后在 `[AllInOne.Migrations]` 以旧配置文件名记录各自的导入状态，之后只读新值。未支持项留在旧文件中。
5. 在世界和角色副本上检查建筑、箱子、地图、旧模组地点和保存重进。建筑角度纠正和已销毁对象记录回收在新安装时默认关闭，旧配置可能将其打开，请先核对。缺失资源保护只保留尚存的记录，无法还原之前已经丢失的数据。回退时一起恢复升级前的插件、配置、世界和角色备份。

### 生效范围

F1 → AllInOne → 09 世界与采集 → 社区修复。87 个设置中 52 个由 ServerSync 同步，35 个是本地显示、输入和加载偏好。单机使用本机配置，开房以房主为准，专服以专服为准。加入前检查 AllInOne 版本，玩法规则同步后启用。世界读取类选项在下次载入时生效，资源缓存建议重启后比较。

| 范围 | 本版处理 |
| --- | --- |
| 游戏本体 | 耐力异常、配方与缺失图标、盔甲架、旧版地形数据、床重生点、状态效果与部分首领行为。寻路连接紧张时提前回收闲置区块。分帧处理草地、远景、地点生成和场景卸载。 |
| 保存与网络 | 保留无法解析的地点和缺失预制体的持久对象。按本次保存涉及的区块复制对象字段，保留原版连接表和序列化。地图调整探索数据写入，沿用原版图钉和压缩流程。漂浮物、非玩家移动动画减少微小变化的同步。 |
| 内置模块 | 制作、配方固定、回收和材料用途共用配方索引。跨箱制作和快捷堆叠清理失效引用。背包、长船、技能和资源加载直接复用查询结果。玩家已知配方、容器权限和占用状态仍在操作时检查。 |
| 资源包与其他插件 | 在 AllInOne 启动后，对符合条件的单参数同步 UnityFS 加载按内容摘要缓存。另有 Jötunn 手柄名称、HearthBelow 空闲区域与预览、生物等级与战利品控制地图和计时、Server Devcommands 权限分组名称优化。 |

缓存位于 `BepInEx/cache/AllInOne/<Unity 版本>/`，目标容量每个引擎版本 2 GiB。首次加载会增加哈希、临时写盘和重压缩开销，后续命中时才复用。失败时回到源资源。退出所有相关进程后可删除该缓存，不影响存档。

本版没有逐项复现原插件。未覆盖的内容包括共享首领击败标记、旧区域重叠植被清理和未安装模组的专用适配。传送优化只提前发送跨区位置，没有加入目的地预取协议。未对其他插件的配置保存统一拦截。

## 46.0.0 弓术、钓鱼、生态、技能、长船与背包

整合包从 39 项减至 32 项。**先退出游戏并停服，备份角色、世界和整个 BepInEx 目录。先用角色和世界副本试升级。** 房主、加入者和专服都安装同版主插件和清单依赖。专服继续使用主插件同步玩法，传送门服务入口只负责传送门。

| 原独立包 | 内置范围 | 升级时检查 |
| --- | --- | --- |
| ishid4-BetterArchery 2.0.5 | 拉弓变焦、取消、准星、箭矢回收和箭袋 | 保留 LeatherQuiver 物品 ID。快捷键使用 ExtraSlots 的前三个可用弹药槽，不再扩展背包行。原有弹药栏需开启。 |
| Azumatt-Hooked 1.1.3 | 钓鱼小游戏、鱼饵、巨型鱼、水深、宝藏 | 迁移首次钓鱼记录。小游戏开启时优先使用小游戏，关闭后可用原来的立即钓鱼。 |
| ASharpPen-Spawn_That 1.2.20 | 世界生成规则 | 继承整合包的四条规则。只支持下述世界生成字段，不提供 Spawn That 的外部 API、地牢和局部刷怪器。 |
| MidnightMods-ImpactfulSkills 0.27.0 | 技能效果、经验倍率、锻造标记 | 旧负重、航行和驯养技能加载到 15006、15007、15008，锻造保留独立 ID。按物品迁移精工、轻量标记。 |
| Balrond-balrond_extra_skills 0.4.6 | 扩展技能、等级保底、追赶和探索 | 保留技能数值 ID，迁移技能记录、峰值、保底和已知地点。 |
| shudnal-LongshipUpgrades 1.0.24 | 长船升级、船舱、外观和制图桌 | 已加载的船由当前所有者迁移。核对船舱最右列、最下行及地图。自定义 PNG 首次复制到配置目录下的 AllInOne/LongshipUpgrades。 |
| Vapok-AdventureBackpacks 2.4.11 | 冒险背包、制作和自动存放 | 首次使用背包时先验证内容再写入新键。禁止背包嵌套，不触发延迟抛物。见[原许可](Features/Inventory/Compatibility/AdventureBackpacks.LICENSE.md)。 |

### 升级和回退

1. 在所有端移走表中的七个独立插件 DLL，保留旧配置。手动移走整个 BetterArchery 目录前，将其中的 `BetterArcheryRecipes.json` 复制到 `BepInEx/config/`。只覆盖安装 ZIP 不会删除旧 DLL。
2. 各端第一次启动会将旧设置导入 `BepInEx/config/Anonymous.AllInOne.cfg`，已有新值优先。之后只改新文件或 F1。游戏内生效的玩法参数跟随房主或专服，界面及快捷键保留在本机。修改配方、容量、已生成船只的部件或资源后，建议退出世界再进入。变更插件、资源包、贴图和新增技能注册需重启各端。
3. 角色、背包和长船分别在加载或首次访问时迁移，正常保存后才写入存档。不会离线批改世界文件。遇到背包读取错误，先恢复缺失物品的依赖和原容量，再重新进入，避免丢弃、升级或拆解异常物品。旧键保留用于排查，后续进度仅更新新键。回退时一起恢复备份的角色、世界、插件和配置。
4. 用副本验证单机保存重进、房主与加入者冲突设置、无界面专服两个客户端同时升级同一条船、晚加入和换服。核对箭袋和背包内容、钓鱼奖励、技能值和船舱容量。版本不一致时先统一版本，出现同步错误时停止操作并核对日志。

### 世界生成规则

启动时导入配置目录内的 `spawn_that.world_spawners*.cfg`。新位置为 `[World.Spawning]` 下的 `Rules`，格式参考[内置规则](Features/World/WorldSpawns.json)。沿用 `WorldSpawner.编号`，已有编号覆盖对应的游戏列表项，新编号追加。同编号的本机旧规则优先于内置规则。保留相关生物插件，否则该条目无法解析。

支持开关、预制件、群系及群系区域、到世界中心的距离、生成半径、间隔、概率、种群上限、群体大小、等级、昼夜、森林、环境、全局键、海拔、坡度和水深。遇到不支持的 Condition 或 Required 字段时，该条覆盖或新增规则会跳过并记录日志。未移植的生成后修改不会生效。使用自定义扩展条件的服主应先对照 [WorldSpawns.cs](Features/World/WorldSpawns.cs) 核对规则。生成列表只在进入世界或规则变化时重建，实际生成沿用游戏的区域调度。

## 45.0.0 背包、建造与界面整合

整合包由 46 项减至 39 项。请先备份角色、世界和配置。单机、房主、加入者和专服都要保留整合包内的 **Jötunn 2.30.3**，安装相同版本的 AllInOne，并移除下列独立 DLL。重复安装会触发 BepInEx 的冲突检查。原先硬依赖旧 GUID 或按文件名查找旧 DLL 的第三方插件需要单独适配。

| 原独立包及版本 | F1 位置 | 功能和迁移注意事项 |
| --- | --- | --- |
| shudnal-MyLittleUI 1.2.35 | 10 界面与便利 | [我的小界面](Features/Display)提供天气预报、状态、容器、装备及生产倒计时。搜索和批量制作默认沿用现有制作面板，改用小界面对应功能时自动避让。 |
| MSchmoecker-MultiUserChest 0.6.2 | 03 背包与制作 | [多人共用箱](Features/Storage/Transfers)默认开启。箱子所有者确认存取、换位、食用和丢弃。非所有者要回收物品时，先取到背包。 |
| shudnal-ExtraSlots 1.2.25 | 03 背包与制作 | [额外槽位](Features/Inventory/Slots)包括装备、快捷栏、扩展行和墓碑恢复。保留旧角色栏位数据。调低容量或卸载前先清空额外栏位。 |
| Searica-More_Vanilla_Build_Prefabs 1.7.3 | 04 建造与蓝图 | [更多原版建筑部件](Features/Building/Pieces)的「逐件设置」可搜索部件，修改配方和放置规则。只保存改动。已放置部件的舒适度、要塞、基地、床铺、发酵桶和材质更新需重载区域。 |
| MagicMike-MyDirtyHoe 2.4.7 | 04 建造与蓝图 | [地形锄头](Features/Building/Terrain)保留独立工具、整地、道路、河道、水塘和撤销。工具的本地滚轮选择受服务器范围约束。 |
| MathiasDecrock-PlanBuild 0.20.0 | 04 建造与蓝图 | [蓝图建造](Features/Building/Blueprints)包含规划、补料、复制、镜像、撤销和蓝图共享。原 `.blueprint` 和 `.vbuild` 由蓝图符文读取，原有 `.aiobp` 仍由简易蓝图工具读取。 |
| MSchmoecker-VNEI 0.17.6 | 03 背包与制作 | [物品配方图鉴](Features/Crafting/Encyclopedia)保留图鉴、材料用途反查、收藏、历史和导出。整合包预设默认开启，已有配置保留原值。在 F1 搜索「启用物品配方图鉴」，专服设置 `[Crafting.Encyclopedia] Enabled = true`。默认在制作界面显示图鉴标签。关闭「附着到制作界面」后，在背包中按 `左 Alt + H`。 |

首次注册时，如旧配置仍在，可导入 ExtraSlots、MyLittleUI、PlanBuild、MyDirtyHoe 和 VNEI 的匹配项。已有的 AllInOne 值优先，旧配置不会被改写。图鉴收藏与黑名单在新文件不存在时会尝试读取旧文件。独立版建筑部件的个性化配方需要在「逐件设置」里重新核对。切换版本后重启各端。

## 44.0.0 建造、驯养与地图整合

整合包从 57 项减至 46 项。升级前备份世界、角色和旧配置。客户端、房主和专服都应移除下表的十个独立插件及 `ZenDragon-Zen_ModLib 1.15.3`，安装相同版本的 AllInOne。保留整合包中的 BepInEx、JsonDotNET 和 YamlDotNet，其他模块仍需解析 YAML。若自行加装了表外的 Zen 插件，先核对其依赖。

| 原独立包 | 整合后的用法与限制 |
| --- | --- |
| KadrioS-RecipePinner 1.7.0 | 悬停制作配方或建筑部件，按 Insert 固定，长按指定数量，Shift + Insert 取消。PageDown 打开收集列表，End 翻页。分组统计材料，默认扫描 25 米内的箱子。 |
| Azumatt-AAABuildMenu 1.0.6 | 沿用游戏 1.0 建造菜单。Ctrl + F 搜索，Shift + 左键收藏，中键管理收藏分类。排序、数量显示和分类可在 F1 调整。开启「建造菜单快捷固定」后，Alt + 左键可加入同一追踪列表。标签页变更需重新进入世界。未移植旧版经典界面。 |
| MSchmoecker-HammerTime 0.3.11 | 合并兼容的第三方工具锤部件，默认停用已合并工具锤的配方。在 F1 调整附加工具表、排除名单和分类。铲子和 MyDirtyHoe 保留独立工具表。 |
| ZenDragon-ZenUseItem 1.2.0 | 对准目标后打开背包，关闭箱子界面，用 Ctrl + 左键使用物品。快捷栏用左 Shift + 数字键，手柄用 LT + X。 |
| ZenDragon-ZenSign 1.9.6 | 对告示牌使用物品进行登记，再次使用可取消。查看附近箱子的物品统计，用交互键或背包中键查找并高亮，默认半径 20 米、持续 10 秒。手柄查找用 LT + 左摇杆键。 |
| Neobotics-HUDCompass 1.2.1 | Alt + C 切换罗盘，默认显示 300 米内的标记。沿用游戏图标和传送门标记，在已探索区域显示已同步的船只、板车。按住左 Shift 操作船舵或板车可命名。无地图世界仅显示方向。 |
| Azumatt-PetPantry 1.0.7 | 默认每 10 秒检查 15 米内的箱子，允许喂食野生动物，保留量为 0。可关闭野生动物喂食，指定保留量与排除名单。自动和手动喂食共用同一只动物的喂食锁。 |
| Meldurson-LetMeTameYou 0.1.1 | [生物驯养](../../docs/LetMeTameYou/README.md)包含驯养杖、手动喂食、招募、繁殖与孵化。86 种生物的默认规则已内置，首次启动时可从原独立 MOD 的 `LetMeTameYou_*.yml` 导入支持的规则。可在 F1 用单行 JSON 覆盖个别规则。覆盖、龙蛋孵化开关和孵化时间需重启游戏或专服。未接入可选的 MonsterModifiers。 |
| ZenDragon-ZenRedecorate 1.5.0 | 持工具锤按 Ctrl + 左键拿起物件，滚轮旋转，左键放置，右键取消。默认交互范围 5 米、搬动范围 35 米。保留原箱子及内容，不能搬动传送门、护盾发生器和独立同步位置的物件。 |
| Searica-AdvancedTerrainModifiers 1.6.2 | [地形工具](Features/Building/Terrain/README.md)提供 12 种操作和铲子。Shift + 滚轮调整半径，Alt + 滚轮调整硬度。精确抬高每格 0.05 米。MyDirtyHoe 的撤销和地形记录保持独立。 |

### 旧数据与联机检查

- 首次使用时可导入旧的建筑收藏、放置次数和 `RecipePinner_Data/<角色名>.txt`。新追踪数据保存在 `BepInEx/config/AllInOne/RecipePins/<角色ID>.txt`。原告示牌数据继续使用。ZenSign 和 ZenUseItem 会从旧配置补齐部分缺失项，其他模块的等价配置由统一导入器处理。
- 联机时，玩法开关、取材和喂食范围、规则覆盖等由房主或专服下发。按键和界面布局保存在本机。修改服务器规则后，应验证晚加入者使用相同规则，退服后恢复单机配置。
- 上线前在备份世界测试多人操作同一箱子、动物、载具及建筑，以及地形区块所有权变化。跨区块施工时，远端所有者在扣料后断线可能导致部分区块未写入。遇到超时先核对地形和背包，避免重复施工。

## 43.0.0 传送整合

整合包从 60 项减至 57 项。以下三项已由 [AllInOne 传送模块](Features/Teleport/Vehicles) 接管。升级时客户端、房主和专服都应使用相同版本，移除旧的三个独立 DLL，避免重复处理同一次传送。旧配置可以保留作备份。

在 **F1 → AllInOne → 08 地图与传送** 下分别展开各组。快捷键中的 Shift 指左 Shift。

| 原独立包 | 使用方法与默认设置 |
| --- | --- |
| OdinPlus-TeleportEverything 3.0.19 | Shift + ↑ 打开 ConfigurationManager 并选择传送分类。传送门感应 5 米，传送门、地牢额外交互距离均为 0 米，本机音量 100%。旧面板的缩放和紧凑布局由 ConfigurationManager 接管。 |
| OdinPlus-TeleportCarts 0.3.0 | 已挂接的板车可随玩家、坐骑或获准随行的友方生物移动。对准入口按 Shift + C 可选择附近空闲板车。搜索 10 米，落点偏移 0.8 米，重新连接半径 15 米。传送门、地牢、地下室可分别开关，地下室需要对应模组。 |
| OdinPlus-TeleportBoats 0.1.8 | 对准入口按 Shift + B 选择 40 米内最近的无人船。优先在前方 5 米停靠，最大搜索半径 30 米。船体、水深、障碍物或乘员检查未通过时，船留在出发地。 |

- 传送门调整总开关独立于生物、板车、船只和快速传送。服务器控制玩法开关、数值和准入规则。「随行选择」只能缩小服务器允许的范围。快捷键、音量、提示和诊断日志留在本机。载具货物遵循出发传送门的物品限制。
- 服务器按连接身份、载具类型、距离、守护石权限和规则校验请求，暂时保留原网络对象。只有获准的所有者在目标区域加载后执行落点检查及移动。若被拒绝，玩家可能已通过入口，载具仍留在原地。
- 规则文件在 BepInEx/config 下，分别为 `Anonymous.AllInOne.carts.server.yml`、`Anonymous.AllInOne.boats.server.yml`，个人偏好使用相应的 `.player.yml`。首次创建时可导入 odinplus.TeleportCarts 和 odinplus.TeleportBoats 的旧 .server.yml 和个人 .yml。管理员可以在对应分组导出、编辑、提交草稿，旧草稿在规则变更后失效。

### 旧传送配置的迁移

升级时将旧文件保留在各端的 `BepInEx/config`。启动时，AllInOne 逐项补全 `Anonymous.AllInOne.cfg` 中缺少的键，保留旧文件。已有键即使等于默认值也不会被覆盖。需要重新导入某一项时，先退出游戏或停止服务器，备份配置，再删除 AllInOne 中对应的单个键并重启。

| 旧文件 | 新配置节 | 迁移内容 |
| --- | --- | --- |
| `odinplus.TeleportEverything.cfg` | `Teleport.Transport.Portal` | 总开关、传送门感应距离、音量、传送门和地牢各自的交互距离、打开设置快捷键、欢迎提示、诊断 |
| `odinplus.TeleportCarts.cfg` | `Teleport.Transport.Carts` | 总开关、板车快捷键、诊断 |
| `odinplus.TeleportBoats.cfg` | `Teleport.Transport.Boats` | 总开关、船只快捷键、诊断、记录停靠坐标 |

原整合包未单独覆盖这三份配置。没有旧值时沿用插件默认值，F1 重置也使用该默认值。旧面板缩放、紧凑布局不会写入全局 ConfigurationManager。旧版关闭强制同步的选项不迁移，联机仍以服务器规则为准。

## 42.0.0 升级说明

本轮按整合包 1.0.23 锁定的 DLL 移植，反编译对照文件放在仓库本机的 `_temp/checks/`。整合包从 70 个条目减到 60 个。下表 9 个独立插件及 FortifySkillsReborn 均从清单移除。请在各端一起升级，勿保留这些插件的旧 DLL。旧的个人配置文件和存档先留作备份。

| 原独立包 | F1 分组与使用方式 |
| --- | --- |
| Goldenrevolver-Quick_Stack_Store_Sort_Trash_Restock 1.4.16 | [收纳](Features/Storage/InventoryUI) 默认 P 存入、L 补货、O 整理、Delete 丢弃。保留手柄、收藏格、物品收藏、标记、全部存取、排序模板及 ExtraSlots 和 MultiUserChest 适配。范围默认 10 米，和容器取材的 25 米独立。 |
| Azumatt-Recycle_N_Reclaim 1.4.5 | [背包与工作台回收](Features/Crafting/Recycling) 拖曳回收沿用整合包的左 Alt 加退格键，默认需要管理员权限。支持标记、批量回收、预览、撤销、排除清单和 EpicLoot 联动。多人同时使用箱子时，批量回收须由当前箱子所有者执行。原 AllInOne 长按分解是另一个选项，默认关闭。 |
| Azumatt-AAA_Crafting 2.1.12 | [批量制作](Features/Crafting/Queue) 支持输入数量、配方搜索、收藏、网格、分页、追踪和手柄操作。右键领取材料受服务器开关、管理员权限和无消耗模式约束。沿用原插件对 MyLittleUI 重复制作及筛选控件、ZenUI 制作面板的处理。 |
| Advize-PlantEasily 2.3.1 | [网格种植](Features/Farming/Planting) 支持预览、间距、吸附、范围采收和[补种](Features/Farming/Harvest.cs)。手持耕耘机时 F8 优先切换种植工具，F10 切换吸附，F6 切换自动补种。 |
| Advize-PlantEverything 1.21.4 | [扩展种植](Features/Farming/Flora) 支持树苗、采集物、装饰植物、种植条件、单独配方、树种掉落、计时和自定义资源。原版作物跨群系与全局再生倍率仍可单独调整。 |
| blacks7ar-VikingsDoSwim 1.4.2 | [游泳与潜水](Features/Player/Diving) 按住左 Ctrl 向下看可下潜，空格上浮，左 Shift 冲刺。保留技能成长、静止回耐、氧气效果、水下视觉和王冠配方。保留原王冠预制体名。游泳持装单独控制。 |
| SpikeHimself-XPortal 1.2.26 | [传送门目的地列表](Features/Teleport/PortalList) 支持独立命名、默认门、距离、颜色、地图标记、手柄和木门造价。世界连接由服务器维护。地图选门默认关闭，开启后进入门时由地图选择目的地。 |
| OdinPlus-QuickTeleport 2.0.9 | [快速传送](Features/Teleport/FastTeleport.cs) 传送门、地牢分别控制淡入淡出和安全延时。默认 FullWorld 等待地形及物体就绪，TerrainOnly 仅等地形，Immediate 可能提前落地。调试地图和控制台传送保留原生时序。 |
| OdinPlus-TeleportCreatures 0.4.0 | [生物传送](Features/Taming/Transport/README.md) 支持命名、跟随、坐骑、敌人、名单、门规则、地牢和地下室。左 Shift 加左右方向键切换个人随行方式。个人筛选只能收窄服务器规则。 |

**其他变化**

- HappyFunTimeGoGo-FortifySkillsReborn 1.7.1 直接移除。保留 `[Death] KeepSkills = true`，死亡不降技能。以后若关闭该选项，按世界的技能惩罚结算，不再维护 FortifyFloor 等级。
- 已迁移整合包的「整理」「补货」「存储」按钮和拖曳回收快捷键。原快速堆叠、固定 Shift 数量、10 种植物、批量收获、跟随宠物和传送等待时间由对应新模块接管。客户端不能关闭服务端同步。
- 收纳收藏首次登录可从 `QuickStackStore_player_{id}.dat` 导入角色字段。原配方收藏和教学标记从本机偏好读取。XPortal 的世界连接按 ZDO 导入，个人默认门需要保留原 `yay.spikehimself.xportal.cfg` 并能匹配位置。生物传送首次创建规则时可读旧 YAML。其他独立 MOD 的配置按上文的迁移范围处理。
- 仅服务端或单机读取回收规则 `Anonymous.AllInOne.Reclaim.yml` 和扩展种植 `AllInOne/Flora/ExtraResources.json`，进入服务器时同步。扩展种植默认关闭外部资源，启用后生成示例，多个 JSON 对象以半角分号分隔。上述路径都相对于 `BepInEx/config/`。

## 按设备自动化

[StationAutomation.cs](Features/Production/Automation/StationAutomation.cs) 的 `Production.General` 默认保留每种材料最后一件，默认不要求目标箱已有同类物品。开启 `MustHave` 会优先找已有同类物品的箱子。每类设备有独立启用状态和半径。适用的设备还可选 `Fuel` 进料、`Deposit` 出料、`Both` 双向，默认双向。

| 设备 | 默认半径 | 特殊设置 |
| --- | --- | --- |
| 炭窑 | 2 米 | 默认不烧细木和圆木，产物阈值为 0 表示不限量 |
| 高炉 | 5 米 | 可单独设置允许所有矿石 |
| 熔炉、精炼炉、发酵桶、纺车、风车 | 各 5 米 | 分别设置进出料模式 |
| 烹饪架、铁制烹饪架、石炉 | 各 5 米 | 分别设置进出料模式 |
| 蜂箱、树液收集器 | 各 5 米 | 只收取产物 |
| 浴桶、火源 | 各 5 米 | 补充燃料 |

**多人服注意**　沿用旧版默认值，有 `IgnorePrivateAreaCheck` 的设备默认设为 `On`，仅跳过额外的区域检查。容器自身的访问控制和守护石保护始终生效。设为 `Off` 可对其他箱子也执行区域检查。自动化只向当前端拥有且未被打开的箱子写入。

炭窑出料按窑中心或窑口到箱子中心的较短距离计算，进料仍从窑中心测距。箱子由其他玩家控制时，炭窑所有者可请求交接。双方都要有访问权限，非建造者只能请求公共箱。箱子被打开、暂时忙碌或等待交接时，煤炭在窑内暂存最多 10 秒，下一次设备更新仍无法存入时从窑口掉落。拆窑也会释放暂存物。

熔炉、高炉和已安装 OdinSteelworks 时的炼钢窑可从同一箱子自动取煤。将箱子放在炭窑出料范围和用煤设备的进料范围内，两台设备分别开启出料和进料。用煤设备按自己的半径请求箱子交接。按设备模式默认每箱保留最后一块煤，房主或专服把 `[Production.General] LeaveOne` 设为 `Off` 可取消所有设备的保留量。

关闭 `Production` → `PerStationAutomation` 会改用原有共享自动化设置。两套自动化互斥。共享自动化使用 `[Production] ProductionChestRange`，默认 10 米，设为 0 继承公共半径。要停用某种设备，直接关闭该设备的 `Enabled`。

## 先前移植的组件和实现来源

下表记录本地整合包的组件版本。移植实现根据原插件程序集整理，保留作者和版本以便维护。内嵌的 ServerSync 由包内 AzuAreaRepair 所带实现调整，配置改为单向下发。对外发布前需核对各组件的授权和署名要求。

| 原独立包 | AllInOne 设置与差异 |
| --- | --- |
| Azumatt-AzuAreaRepair 1.1.8 | [范围维修](Features/Building/Maintenance/AreaRepair.cs) 默认 15 米，按距离逐件消耗，0 米恢复原版 |
| UnderHeiz-CraftFromContainers 4.1.0 | [容器取材](Features/Crafting/Materials/CraftFromContainers.cs) 默认 25 米，容器过滤、材料、快捷键和连线在 Containers，另有 [PlanBuild 联动](Features/Crafting/Materials/PlanBuildBridge.cs) |
| Muindor-DeathTweaks 1.1.0 | [死亡规则](Features/Player/DeathPenalties.cs) 对齐包内保留物品、不降技能的预设，食物不保留。未移植旧插件的自定义出生点和逐物品规则 |
| Nextek-SpeedyPaths 1.0.9 | [Paths](Features/Player/SurfaceMovement.cs) 分地表和群系设置速度、耐力，状态图标改用程序生成 |
| blacks7ar-WieldEquipmentWhileSwimming 1.1.4 | [Swimming](Features/Equipment/Swimming.cs) 默认允许持装，锄头在黑名单。可切换工具、武器或自定义列表 |
| Azumatt-Build_Camera_Custom_Hammers_Edition 1.3.4 | [Camera](Features/Building/Placement/BuildCameraController.cs) 默认 B 键，支持自定义锤、建造距离、舒适度、灯光和拾取范围 |
| Searica-Extra_Snap_Points_Made_Easy 2.3.0 | [Snaps](Features/Building/Placement/Snapping/SnapModule.cs) 手动、精确、网格和形状吸附。单件排除改用 `ExcludedPrefabs`，逗号分隔预制体名，默认空，避免专服依赖客户端动态列表 |
| Skarif-FastSwap 1.0.20 | [FastSwap](Features/Equipment/EquipmentModule.cs) 冲刺切换消耗 0，允许攻击取消和跑动切换，仅装备和消耗品免减速 |
| blacks7ar-LazyVikings 1.2.5 | [Automation](Features/Production/Automation/StationAutomation.cs) 见上表。若安装 OdinSteelWorks，需保持两端扩展一致 |
| MidnightMods-AchievementEnabler 0.5.2 | [Achievements](Features/Player/AchievementProgress.cs) 开启成就、历史统计补录与最佳记录维护，显示隐藏成就及全部条件默认关闭 |

## 实机验收

本轮重点验证以下操作，均应使用备份世界和角色。

1. 带旧王冠和旧收藏登录，检查王冠配方、上浮后视野恢复、收藏及装备格保护、连续制作与回收撤销。
2. 两人同时整理并回收同一箱子、采摘同一株作物、拆同一灌木，核对材料、种子、掉落和经验只结算一次。
3. 两端用不同范围和名单，分别测试带坐骑穿门、传送到大型基地、地牢过渡、拆除目的门、晚加入和跨服。检查旧传送门、船和板车。
   - 两人同时选择同一载具，确认仅一方成功，车船与货物只保留一份。分别检查矿石、石制传送门、有人乘坐的船、无水落点和板车重新挂接。
   - 专服禁止船只进入地牢、板车搜索范围设为 10 米，客户端设为 30 米。检查个人设置和快捷键无法扩大生效范围，重连后继续服从专服。
4. 确认普通玩家不能提交管理草稿或领取管理员材料，失效草稿无法覆盖新规则。验证专服重新载入 YAML 并广播，断线后恢复单机配置。

按[仓库准则](../../AGENTS.md)分别验证单机、房主与加入者、无界面专服与两位玩家，以及跨服和退服。先检查日志中无 `Patch failed`，再用相互冲突的维修半径和炭窑范围测试。验证改值、禁用、重连、晚加入、两人同时操作同一箱子和设备、所有权切换、退出后本机值及存档。最后测试缺少插件或版本错误时的提示。编译、配置收发测试和精简打包均不能替代这些检查。
