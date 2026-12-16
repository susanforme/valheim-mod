# AllInOne 中文配置表

<a id="index"></a>

适用版本 **48.1.1**。共 **3,080 项**，其中常规配置 3,046 项，另有 34 项取决于联动模组和资源。按配置节与键名去重，按 F1 中文分类排列。

在游戏里打开 **F1 → ConfigurationManager → AllInOne**，用「00 分类导航」筛选，或直接搜索中文名。编辑文件时，在 `BepInEx/config/Anonymous.AllInOne.cfg` 中查找表格上方的 `[配置节]`，再查第一列的键名。

**常用入口**　[泥锄（MyDirtyHoe）](#g04-15) · [原版锄头扩展](#g04-33) · [快速传送](#g08-04) · [地图传送](#g08-06) · [背包与箱子](#g03-01) · [建造与范围维修](#g04-01)

**附表**　[整合包预设差异](#presets) · [外部规则文件](#files) · [结构化配置字段](#fields) · [较长的默认值](#values)

| F1 分类 | 配置数 | 服务器 | 本机 | 其中需联动 |
| --- | --- | --- | --- | --- |
| [00 分类导航](#t00) | 2 | 0 | 2 | 0 |
| [01 生产自动化](#t01) | 87 | 86 | 1 | 8 |
| [02 容器取材](#t02) | 55 | 38 | 17 | 0 |
| [03 背包与制作](#t03) | 895 | 517 | 378 | 26 |
| [04 建造与蓝图](#t04) | 272 | 157 | 115 | 0 |
| [05 角色与技能](#t05) | 533 | 516 | 17 | 0 |
| [06 装备与战斗](#t06) | 53 | 34 | 19 | 0 |
| [07 移动与地表](#t07) | 106 | 69 | 37 | 0 |
| [08 地图与传送](#t08) | 305 | 193 | 112 | 0 |
| [09 世界与采集](#t09) | 534 | 421 | 113 | 0 |
| [10 界面与便利](#t10) | 229 | 15 | 214 | 0 |
| [11 成就](#t11) | 9 | 7 | 2 | 0 |
| **合计** | **3080** | **2053** | **1027** | **34** |

## 如何读表

- **联机**列标明配置归属。单机读取本机值。联机时「服务器」由房主或专服统一提供，「本机」由每位玩家单独设置。个人随行选择仍受服务器规则限制。退服后恢复本机值。
- **默认值**取全新中文配置。已有配置和首次迁移的旧值优先。标有「整合包」的行另列安装预设。界面文本可能随语言变化。
- **取值**列列出注册时的范围或可选值。只有类型时，具体限制见说明。开关用 `true` 和 `false`，枚举、按键、预制体 ID 使用原始拼写。`None` 表示未绑定按键。颜色按红、绿、蓝、透明度显示，向量按分量顺序显示。
- **生效时间**以每行说明为准。生物规则覆盖、龙蛋孵化开关和孵化时间需重启游戏或专服。语言切换后若 F1 仍保留旧译文，重启游戏可刷新。
- **条件项**包括 OdinsSteelworks 的两种设备及 Cheb’s Necromancy 的背包和效果。后者按兼容代码列出，需对应资源加载成功。第三方在运行时另行注册的自定义内容取决于安装环境。

本表根据源码和中文词库离线整理。动态生成的技能、背包和配方按内置定义展开，联动项按兼容代码推导。配置节和键名来自 [ConfigSchema](Core/ConfigSchema.cs)，作用范围见 [Settings](Core/Settings.cs)。分类与中文文案见 [ConfigLabels](Localization/ConfigLabels.cs) 和 [中文词库](Localization/Translations/zh.json)。

<a id="presets"></a>

## 整合包预设差异

[整合包清单](../../profiles/valheim.json) 在 `Anonymous.AllInOne.defaults.cfg` 中指定 52 项。下表只列与插件默认值不同的 24 项。修改本机已有设置请使用主配置文件。

| 配置名称 | 配置节与键 | 插件默认 | 整合包预设 |
| --- | --- | --- | --- |
| [日志级别](#g00-01) | `[Display.Menu]` `LogLevel` | 警告 `Warning` | 调试 `Debug` |
| [回收拖曳物品](#g03-51) | `[Crafting.Reclaim.InventoryRecycle]` `DiscardHotkey` | `Delete` | `Backspace + LeftAlt` |
| [体力消耗](#g05-04) | `[Stamina]` `StaminaCost` | `100` | `50` |
| [耐力恢复速度（%）](#g05-04) | `[Stamina]` `StaminaRegenPercent` | `100` | `200` |
| [耐力恢复延迟](#g05-04) | `[Stamina]` `StaminaRegenDelayPercent` | `100` | `50` |
| [建造耐力消耗（%）](#g05-04) | `[Stamina]` `BuildStaminaRate` | `100` | `0` |
| [食物效果不衰减](#g05-05) | `[Food]` `NoFoodDecay` | 关闭 | 开启 |
| [全局经验倍率](#g05-06) | `[Skills.General]` `GlobalXPMultiplier` | `1` | `2` |
| [跑步耐力消耗（%）](#g07-05) | `[Movement]` `RunStaminaPercent` | `100` | `50` |
| [自定义箱子行数](#g03-01) | `[Inventory]` `ChestSizeEnabled` | 关闭 | 开启 |
| [各类箱子的行数](#g03-01) | `[Inventory]` `ChestRows` | 空文本 | `piece_chest_wood=6,piece_chest=12,piece_chest_blackmetal=12,piece_chest_private=6` |
| [增加背包行数](#g03-01) | `[Inventory]` `InventoryRows` | 关闭 | 开启 |
| [行数（原版 4）](#g03-01) | `[Inventory]` `InventoryRowCount` | `8` | `7` |
| [更大的堆叠](#g03-01) | `[Inventory]` `BigStacks` | 关闭 | 开启 |
| [堆叠上限倍率](#g03-01) | `[Inventory]` `StackSizeMultiplier` | `0` | `3` |
| [调整物品重量](#g03-01) | `[Inventory]` `ItemWeightRules` | 关闭 | 开启 |
| [物品重量倍率](#g03-01) | `[Inventory]` `ItemWeightMultiplier` | `1` | `0.5` |
| [装备槽](#g03-28) | `[Inventory.Slots.ItemWeightFactor]` `EquipmentSlots` | `1` | `0` |
| [弹药槽](#g03-28) | `[Inventory.Slots.ItemWeightFactor]` `AmmoSlots` | `1` | `0` |
| [食物槽](#g03-28) | `[Inventory.Slots.ItemWeightFactor]` `FoodSlots` | `1` | `0` |
| [划船速度上限（满帆比例）](#g08-38) | `[Sailing.Ships]` `MaxRowSpeedRatio` | `1` | `0` |
| [显示挖掘预览](#terrain-controls) | `[World.HearthBelow.DigControls]` `DigPreview` | `On` | `Off` |
| [船速](#g09-01) | `[Sailing]` `BoatSpeed` | `100` | `125` |
| [显示传送门](#g08-02) | `[Map]` `AutoPinPortals` | 关闭 | 开启 |

<a id="t00"></a>

## 00 分类导航

共 2 项　[返回分类目录](#index)

<a id="g00-01"></a>

`[Display.Menu]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 一级分类<br>`TopicFilter` | `全部` | 全部或任一分类 | 本机 | 只显示所选分类的设置。选择「全部」恢复完整列表。使用 F1 搜索时临时显示所有分类，不改变实际玩法。 |
| 日志级别<br>`LogLevel` | 警告 `Warning` | 关闭 `Off`<br>致命错误 `Fatal`<br>错误 `Error`<br>警告 `Warning`<br>信息 `Info`<br>调试 `Debug` | 本机 | 控制本机 AllInOne 的日志，记录所选级别及更严重的消息。调试包含详细诊断和性能统计，可能产生大量日志。 |

<a id="t01"></a>

## 01 生产自动化

共 87 项　[返回分类目录](#index)

[模式与通用规则](#g01-01) · [蜂箱](#g01-02) · [高炉](#g01-03) · [烹饪架](#g01-04) · [精炼炉](#g01-05) · [发酵桶](#g01-06)

[浴桶](#g01-07) · [铁制烹饪架](#g01-08) · [炭窑](#g01-09) · [树液收集器](#g01-10) · [熔炉](#g01-11) · [纺车](#g01-12)

[石炉](#g01-13) · [风车](#g01-14) · [火源](#g01-15) · [炼钢窑](#g01-16) · [淬火槽](#g01-17) · [倍率与显示](#g01-18)

[共享规则](#g01-19) · [动物自动喂食](#g01-20)

<a id="g01-01"></a>

### 模式与通用规则

`[Production]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 按设备独立配置<br>`PerStationAutomation` | 开启 | 开关 | 服务器 | 开启后分别设置炭窑、熔炉等设备。关闭后改用共享自动化规则，两套规则不会叠加。 |

`[Production.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 保留最后一件<br>`LeaveOne` | 保留一件 `On` | 继承共享规则 `Inherit`<br>保留一件 `On`<br>允许取完 `Off` | 服务器 | 按设备自动取料可继承共享规则，或独立指定是否在每个箱子中保留每种材料的最后一件。 |
| 优先存放同类物品<br>`MustHave` | 关闭 `Off` | `On` / `Off` | 服务器 | 出料时优先查找已有同类物品的容器，找不到时再尝试其他容器。 |

<a id="g01-02"></a>

### 蜂箱

`[Production.Beehive]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用蜂箱自动化<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许此类设备自动存取。关闭后仍可手动操作。 |
| 蜂箱搜索半径（米）<br>`RangeMeters` | `5` | 0～50 | 服务器 | 以蜂箱为中心搜索附近可用箱子，只影响此类设备。设为 0 时继承共享取材半径。 |

<a id="g01-03"></a>

### 高炉

`[Production.BlastFurnace]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用高炉自动化<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许此类设备自动存取。关闭后仍可手动操作。 |
| 进出料模式<br>`Automation` | 进料和出料 `Both` | 仅出料 `Deposit`<br>仅进料 `Fuel`<br>进料和出料 `Both` | 服务器 | Both 自动进料和出料，Fuel 只进料或补燃料，Deposit 只出料。 |
| 高炉搜索半径（米）<br>`RangeMeters` | `5` | 0～50 | 服务器 | 以高炉为中心搜索附近可用箱子，只影响此类设备。设为 0 时继承共享取材半径。 |
| 忽略守护石检查<br>`IgnorePrivateAreaCheck` | 开启 `On` | `On` / `Off` | 服务器 | 开启后只跳过额外的区域检查。受守护石保护的箱子仍需通过权限检查。 |
| 允许所有矿石<br>`AllowAllOres` | 关闭 `Off` | `On` / `Off` | 服务器 | 允许高炉处理普通熔炉的矿石。重新加载设备后生效。 |

<a id="g01-04"></a>

### 烹饪架

`[Production.CookingStation]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用烹饪架自动化<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许此类设备自动存取。关闭后仍可手动操作。 |
| 进出料模式<br>`Automation` | 进料和出料 `Both` | 仅出料 `Deposit`<br>仅进料 `Fuel`<br>进料和出料 `Both` | 服务器 | Both 自动进料和出料，Fuel 只进料或补燃料，Deposit 只出料。 |
| 烹饪架搜索半径（米）<br>`RangeMeters` | `5` | 0～50 | 服务器 | 以烹饪架为中心搜索附近可用箱子，只影响此类设备。设为 0 时继承共享取材半径。 |
| 忽略守护石检查<br>`IgnorePrivateAreaCheck` | 开启 `On` | `On` / `Off` | 服务器 | 开启后只跳过额外的区域检查。受守护石保护的箱子仍需通过权限检查。 |

<a id="g01-05"></a>

### 精炼炉

`[Production.EitrRefinery]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用精炼炉自动化<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许此类设备自动存取。关闭后仍可手动操作。 |
| 进出料模式<br>`Automation` | 进料和出料 `Both` | 仅出料 `Deposit`<br>仅进料 `Fuel`<br>进料和出料 `Both` | 服务器 | Both 自动进料和出料，Fuel 只进料或补燃料，Deposit 只出料。 |
| 精炼炉搜索半径（米）<br>`RangeMeters` | `5` | 0～50 | 服务器 | 以精炼炉为中心搜索附近可用箱子，只影响此类设备。设为 0 时继承共享取材半径。 |
| 忽略守护石检查<br>`IgnorePrivateAreaCheck` | 开启 `On` | `On` / `Off` | 服务器 | 开启后只跳过额外的区域检查。受守护石保护的箱子仍需通过权限检查。 |

<a id="g01-06"></a>

### 发酵桶

`[Production.Fermenter]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用发酵桶自动化<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许此类设备自动存取。关闭后仍可手动操作。 |
| 进出料模式<br>`Automation` | 进料和出料 `Both` | 仅出料 `Deposit`<br>仅进料 `Fuel`<br>进料和出料 `Both` | 服务器 | Both 自动进料和出料，Fuel 只进料或补燃料，Deposit 只出料。 |
| 发酵桶搜索半径（米）<br>`RangeMeters` | `5` | 0～50 | 服务器 | 以发酵桶为中心搜索附近可用箱子，只影响此类设备。设为 0 时继承共享取材半径。 |
| 忽略守护石检查<br>`IgnorePrivateAreaCheck` | 开启 `On` | `On` / `Off` | 服务器 | 开启后只跳过额外的区域检查。受守护石保护的箱子仍需通过权限检查。 |

<a id="g01-07"></a>

### 浴桶

`[Production.HotTub]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用浴桶自动化<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许此类设备自动存取。关闭后仍可手动操作。 |
| 浴桶搜索半径（米）<br>`RangeMeters` | `5` | 0～50 | 服务器 | 以浴桶为中心搜索附近可用箱子，只影响此类设备。设为 0 时继承共享取材半径。 |
| 忽略守护石检查<br>`IgnorePrivateAreaCheck` | 开启 `On` | `On` / `Off` | 服务器 | 开启后只跳过额外的区域检查。受守护石保护的箱子仍需通过权限检查。 |

<a id="g01-08"></a>

### 铁制烹饪架

`[Production.IronCookingStation]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用铁制烹饪架自动化<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许此类设备自动存取。关闭后仍可手动操作。 |
| 进出料模式<br>`Automation` | 进料和出料 `Both` | 仅出料 `Deposit`<br>仅进料 `Fuel`<br>进料和出料 `Both` | 服务器 | Both 自动进料和出料，Fuel 只进料或补燃料，Deposit 只出料。 |
| 铁制烹饪架搜索半径（米）<br>`RangeMeters` | `5` | 0～50 | 服务器 | 以铁制烹饪架为中心搜索附近可用箱子，只影响此类设备。设为 0 时继承共享取材半径。 |
| 忽略守护石检查<br>`IgnorePrivateAreaCheck` | 开启 `On` | `On` / `Off` | 服务器 | 开启后只跳过额外的区域检查。受守护石保护的箱子仍需通过权限检查。 |

<a id="g01-09"></a>

### 炭窑

`[Production.Kiln]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用炭窑自动化<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许此类设备自动存取。关闭后仍可手动操作。 |
| 进出料模式<br>`Automation` | 进料和出料 `Both` | 仅出料 `Deposit`<br>仅进料 `Fuel`<br>进料和出料 `Both` | 服务器 | Both 自动进料和出料，Fuel 只进料或补燃料，Deposit 只出料。 |
| 炭窑搜索半径（米）<br>`RangeMeters` | `2` | 0～50 | 服务器 | 以炭窑为中心搜索附近可用箱子，只影响此类设备。整合包默认 2 米。设为 0 时继承共享取材半径。 |
| 忽略守护石检查<br>`IgnorePrivateAreaCheck` | 开启 `On` | `On` / `Off` | 服务器 | 开启后只跳过额外的区域检查。受守护石保护的箱子仍需通过权限检查。 |
| 允许使用优质木材<br>`ProcessAllWoods` | 关闭 `Off` | `On` / `Off` | 服务器 | On 允许炭窑使用细木和圆木。Off 保留这些材料。 |
| 木炭库存上限<br>`ProductThreshold` | `0` | 0～500 | 服务器 | 附近箱子中的木炭达到此数量后停止自动投料。0 表示不限量。 |

<a id="g01-10"></a>

### 树液收集器

`[Production.SapCollector]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用树液收集器自动化<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许此类设备自动存取。关闭后仍可手动操作。 |
| 树液收集器搜索半径（米）<br>`RangeMeters` | `5` | 0～50 | 服务器 | 以树液收集器为中心搜索附近可用箱子，只影响此类设备。设为 0 时继承共享取材半径。 |

<a id="g01-11"></a>

### 熔炉

`[Production.Smelter]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用熔炉自动化<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许此类设备自动存取。关闭后仍可手动操作。 |
| 进出料模式<br>`Automation` | 进料和出料 `Both` | 仅出料 `Deposit`<br>仅进料 `Fuel`<br>进料和出料 `Both` | 服务器 | Both 自动进料和出料，Fuel 只进料或补燃料，Deposit 只出料。 |
| 熔炉搜索半径（米）<br>`RangeMeters` | `5` | 0～50 | 服务器 | 以熔炉为中心搜索附近可用箱子，只影响此类设备。设为 0 时继承共享取材半径。 |
| 忽略守护石检查<br>`IgnorePrivateAreaCheck` | 开启 `On` | `On` / `Off` | 服务器 | 开启后只跳过额外的区域检查。受守护石保护的箱子仍需通过权限检查。 |

<a id="g01-12"></a>

### 纺车

`[Production.SpinningWheel]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用纺车自动化<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许此类设备自动存取。关闭后仍可手动操作。 |
| 进出料模式<br>`Automation` | 进料和出料 `Both` | 仅出料 `Deposit`<br>仅进料 `Fuel`<br>进料和出料 `Both` | 服务器 | Both 自动进料和出料，Fuel 只进料或补燃料，Deposit 只出料。 |
| 纺车搜索半径（米）<br>`RangeMeters` | `5` | 0～50 | 服务器 | 以纺车为中心搜索附近可用箱子，只影响此类设备。设为 0 时继承共享取材半径。 |
| 忽略守护石检查<br>`IgnorePrivateAreaCheck` | 开启 `On` | `On` / `Off` | 服务器 | 开启后只跳过额外的区域检查。受守护石保护的箱子仍需通过权限检查。 |

<a id="g01-13"></a>

### 石炉

`[Production.StoneOven]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用石炉自动化<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许此类设备自动存取。关闭后仍可手动操作。 |
| 进出料模式<br>`Automation` | 进料和出料 `Both` | 仅出料 `Deposit`<br>仅进料 `Fuel`<br>进料和出料 `Both` | 服务器 | Both 自动进料和出料，Fuel 只进料或补燃料，Deposit 只出料。 |
| 石炉搜索半径（米）<br>`RangeMeters` | `5` | 0～50 | 服务器 | 以石炉为中心搜索附近可用箱子，只影响此类设备。设为 0 时继承共享取材半径。 |
| 忽略守护石检查<br>`IgnorePrivateAreaCheck` | 开启 `On` | `On` / `Off` | 服务器 | 开启后只跳过额外的区域检查。受守护石保护的箱子仍需通过权限检查。 |

<a id="g01-14"></a>

### 风车

`[Production.Windmill]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用风车自动化<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许此类设备自动存取。关闭后仍可手动操作。 |
| 进出料模式<br>`Automation` | 进料和出料 `Both` | 仅出料 `Deposit`<br>仅进料 `Fuel`<br>进料和出料 `Both` | 服务器 | Both 自动进料和出料，Fuel 只进料或补燃料，Deposit 只出料。 |
| 风车搜索半径（米）<br>`RangeMeters` | `5` | 0～50 | 服务器 | 以风车为中心搜索附近可用箱子，只影响此类设备。设为 0 时继承共享取材半径。 |
| 忽略守护石检查<br>`IgnorePrivateAreaCheck` | 开启 `On` | `On` / `Off` | 服务器 | 开启后只跳过额外的区域检查。受守护石保护的箱子仍需通过权限检查。 |

<a id="g01-15"></a>

### 火源

`[Production.Fireplace]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用火源自动化<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许此类设备自动存取。关闭后仍可手动操作。 |
| 火源搜索半径（米）<br>`RangeMeters` | `5` | 0～50 | 服务器 | 以火源为中心搜索附近可用箱子，只影响此类设备。设为 0 时继承共享取材半径。 |
| 忽略守护石检查<br>`IgnorePrivateAreaCheck` | 开启 `On` | `On` / `Off` | 服务器 | 开启后只跳过额外的区域检查。受守护石保护的箱子仍需通过权限检查。 |

<a id="g01-16"></a>

### 炼钢窑

`[Production.SteelKiln]`　**需安装 OdinsSteelworks**

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用炼钢窑自动化<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许此类设备自动存取。关闭后仍可手动操作。 |
| 进出料模式<br>`Automation` | 进料和出料 `Both` | 仅出料 `Deposit`<br>仅进料 `Fuel`<br>进料和出料 `Both` | 服务器 | Both 自动进料和出料，Fuel 只进料或补燃料，Deposit 只出料。 |
| 炼钢窑搜索半径（米）<br>`RangeMeters` | `5` | 0～50 | 服务器 | 以炼钢窑为中心搜索附近可用箱子，只影响此类设备。设为 0 时继承共享取材半径。 |
| 忽略守护石检查<br>`IgnorePrivateAreaCheck` | 开启 `On` | `On` / `Off` | 服务器 | 开启后只跳过额外的区域检查。受守护石保护的箱子仍需通过权限检查。 |

<a id="g01-17"></a>

### 淬火槽

`[Production.SteelSlackTub]`　**需安装 OdinsSteelworks**

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用淬火槽自动化<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许此类设备自动存取。关闭后仍可手动操作。 |
| 进出料模式<br>`Automation` | 进料和出料 `Both` | 仅出料 `Deposit`<br>仅进料 `Fuel`<br>进料和出料 `Both` | 服务器 | Both 自动进料和出料，Fuel 只进料或补燃料，Deposit 只出料。 |
| 淬火槽搜索半径（米）<br>`RangeMeters` | `5` | 0～50 | 服务器 | 以淬火槽为中心搜索附近可用箱子，只影响此类设备。设为 0 时继承共享取材半径。 |
| 忽略守护石检查<br>`IgnorePrivateAreaCheck` | 开启 `On` | `On` / `Off` | 服务器 | 开启后只跳过额外的区域检查。受守护石保护的箱子仍需通过权限检查。 |

<a id="g01-18"></a>

### 倍率与显示

`[Production]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 生产速度倍率<br>`ProductionSpeed` | `1` | 1～10 | 服务器 | 适用于熔炉、炭窑、发酵桶等设施，1 为原版，2 表示生产速度翻倍。 |
| 生产容量倍率<br>`ProductionCapacity` | `1` | 1～10 | 服务器 | 放大生产设备的材料或燃料容量，1 为原版。不会改变每件产品的燃料成本。 |
| 火焰燃料永不耗尽<br>`InfiniteFireFuel` | 关闭 | 开关 | 服务器 | 篝火、火炉、火把等火焰无需燃料即可持续燃烧。 |
| 显示剩余时间<br>`ShowProductionTime` | 关闭 | 开关 | 本机 | 看向熔炉、木炭窑、高炉、风车、纺车、Eitr精炼厂、发酵桶、蜂箱和树液提取器时，显示距下一个产物以及全部完成还需多久。烹饪架和烤炉会显示食物何时熟、何时烧焦。 |

<a id="g01-19"></a>

### 共享规则

`[Production]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 产品放入箱子<br>`AutoDeposit` | 关闭 | 开关 | 服务器 | 关闭「按设备独立配置」后生效。把完成的产品(木炭、金属锭、面粉、线、蜂蜜、蜜酒、树液)放进附近的箱子而不是掉在地上。优先放进已有同样物品的箱子。放不下时照常掉落。 |
| 从箱子给火补充燃料<br>`AutoFuel` | 关闭 | 开关 | 服务器 | 关闭「按设备独立配置」后生效。自动用附近箱子里的燃料(木头、树脂等)给点着的火(营火、壁炉、火把等)补充。 |
| 从箱子自动投料<br>`AutoLoadInputs` | 关闭 | 开关 | 服务器 | 关闭「按设备独立配置」后生效。从附近箱子自动把木头放进木炭窑、矿石放进熔炉和高炉、亚麻放进纺车、大麦放进风车、软组织放进埃达精炼器。开启稀有木材保护时不会放入稀有木材。也会把生肉放上点着火的烹饪台，把蜜酒主成分放进发酵桶。也会把冰放进寒冰窑。 |
| 原料保留数量<br>`InputReserve` | `50` | 0～1000 | 服务器 | 关闭「按设备独立配置」后生效。自动进料时为每种材料保留的数量。0 表示允许全部取走。 |
| 箱子中保留的燃料（每种）<br>`FuelReserve` | `0` | 0～1000 | 服务器 | 关闭「按设备独立配置」后生效。给熔炉类设施补充燃料时，附近箱子里每种燃料至少保留这么多。适用于木炭和树液。树液也用于食物和蜜酒。0 则全部使用。 |
| 包括烹饪台<br>`AutoCooking` | 开启 | 开关 | 服务器 | 关闭「按设备独立配置」后生效。烹饪台和石砌烤炉也纳入本组自动化（放入、收取和燃料）。关闭后需手动烹饪。 |
| 箱子里保留的生食材（每种）<br>`CookingReserve` | `0` | 0～1000 | 服务器 | 关闭「按设备独立配置」后生效。烹饪台和石砌烤炉也适用。开启上面的选项后，火点着时会放上生食材，烤焦前取下熟食，并给烤炉补充燃料。这样取下的食物不会获得烹饪技能或额外产出。 有人站在跟前时会留给他拿取，但快烤焦前仍会取下。只有在开启取下熟食时才会放上生食材，所以不会放着烤焦。 |
| 从箱子给熔炉补充燃料<br>`AutoFuelSmelters` | 关闭 | 开关 | 服务器 | 关闭「按设备独立配置」后生效。自动用附近箱子里的木炭等燃料给装有矿石的熔炉和高炉补充。 |
| 容器搜索半径（米）<br>`ProductionChestRange` | `10` | 0～200 | 服务器 | 关闭「按设备独立配置」后生效。所有使用共享自动化的设备在此范围内寻找原料箱和产物箱。设为 0 时继承共享取材半径。 |
| 禁止自动进料的设备<br>`AutomationNoInput` | 空文本 | 文本 | 服务器 | 关闭「按设备独立配置」后生效。填写预制体名，如 charcoal_kiln,smelter。多个名称以英文逗号分隔，留空不排除。 |
| 禁止自动补燃料的设备<br>`AutomationNoFuel` | 空文本 | 文本 | 服务器 | 关闭「按设备独立配置」后生效。填写预制体名，如 smelter,blastfurnace。多个名称以英文逗号分隔，留空不排除。 |
| 禁止自动出料的设备<br>`AutomationNoOutput` | 空文本 | 文本 | 服务器 | 关闭「按设备独立配置」后生效。填写预制体名，如 smelter,fermenter。多个名称以英文逗号分隔，留空不排除。 |

<a id="g01-20"></a>

### 动物自动喂食

`[Taming.Pantry.Feeding]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 禁用自动喂食<br>`DisableFeeding` | 关闭 | 开关 | 服务器 | 开启后，所有饥饿的动物都不会自动从箱子里取食。 |
| 喂食未驯服的动物<br>`FeedWild` | 开启 | 开关 | 服务器 | 允许给符合驯养条件的野生动物自动喂食。关闭后仅喂食已驯服的动物。 |
| 容器搜索半径（米）<br>`RangeMeters` | `15` | 1～50 | 服务器 | 以动物为中心查找有权使用的空闲箱子，不从船只、板车或墓碑中取食。 |
| 喂食检查间隔（秒）<br>`FeedCheckCooldown` | `10` | 1～600 | 服务器 | 同一只饥饿动物两次查找食物的最短间隔。实际检查也取决于动物的进食频率。 |
| 仅使用纯食物容器<br>`RequireOnlyFood` | 关闭 | 开关 | 服务器 | 开启后，仅从全部物品都可供该动物食用的容器中取食。 |
| 保留食物数量<br>`Reserve` | `0` | 0～999 | 服务器 | 每个箱子每种食物至少保留的数量。0 表示可以吃完最后一份。 |
| 排除的容器<br>`ExcludedContainers` | 空文本 | 文本 | 服务器 | 不取食的容器预制体名，用英文逗号分隔，例如 piece_chest_wood,piece_chest_blackmetal。 |

<a id="t02"></a>

## 02 容器取材

共 55 项　[返回分类目录](#index)

[共享规则](#g02-01) · [手动投料](#g02-02) · [范围与用量](#g02-03) · [提示与连线](#g02-04) · [快捷键](#g02-05) · [容器与材料](#g02-06)

[仓储与货运](#g02-07) · [附近仓库](#g02-08)

<a id="g02-01"></a>

### 共享规则

`[Resources]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 共享取材半径（米）<br>`RangeMeters` | `25` | 1～200 | 服务器 | 制作或设备的搜索半径设为 0 时，使用此距离。箱子权限和守护石限制仍然生效。 |
| 默认保留最后一件<br>`LeaveOne` | 关闭 | 开关 | 服务器 | 选择继承共享规则时，每个箱子内的每种材料是否保留一件。保留的材料不计入可用数量。 |

<a id="g02-02"></a>

### 手动投料

`[Production.Manual]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 从附近箱子取料<br>`FeedFromContainers` | 关闭 | 开关 | 服务器 | 适用于烧炭窑、熔炼炉、烹饪架、发酵桶、火堆、弩炮和护盾发生器。使用第 4 项的搜索半径。 |
| 烹饪台也从箱子取用<br>`FeedCookingStations` | 开启 | 开关 | 服务器 | 烹饪台、铁烹饪台和烤炉也会从附近的箱子取用食材和燃料。关闭后只会放上你身上携带的东西，适合把配方要用的生肉放在箱子里的情况。 |
| 长按投料速度（件/秒）<br>`HoldFillRate` | `5` | 5～20 | 服务器 | 按住交互键时每秒向设施投入的物品数量。 |
| 保护稀有木材<br>`ProtectRareWood` | 开启 | 开关 | 服务器 | 从箱子取用时，不把精制木材、核心木材、世界树木材和黑木用于木炭窑等设施。随身携带的按原版处理。 |

<a id="g02-03"></a>

### 范围与用量

`[Crafting.Containers]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 使用附近的箱子<br>`Enabled` | 开启 | 开关 | 服务器 | 附近箱子里的材料视同放在背包中。制作、建造、升级和修理都适用。 |
| 容器取材半径（米）<br>`RangeMeters` | `0` | 0～200 | 服务器 | 制作和建造时查找可用箱子的半径。设为 0 时继承共享取材半径。 |
| 显示 所需 / 拥有<br>`ShowHaveCount` | 关闭 | 开关 | 本机 | 在制作和建造菜单的每种材料旁显示所需数量和你拥有的数量（例如 10/50）。开启“从容器制作”时，附近箱子里的也会计入。 |
| 每种材料保留一件<br>`LeaveOne` | 继承共享规则 `Inherit` | 继承共享规则 `Inherit`<br>保留一件 `On`<br>允许取完 `Off` | 服务器 | 制作和建造可继承共享规则，或独立指定是否在每个箱子中保留每种材料的最后一件。配方追踪使用相同的可用数量。 |

`[Crafting.Containers.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 禁止作为燃料的物品<br>`FuelDisallowTypes` | `RoundLog,FineWood` | 文本 | 服务器 | 填写预制体名并用英文逗号分隔，例如 RoundLog,FineWood。 |
| 禁止自动投放的原料<br>`OreDisallowTypes` | `RoundLog,FineWood` | 文本 | 服务器 | 向熔炼设备投料时跳过这些物品，使用英文逗号分隔预制体名。 |
| 优先使用近处箱子<br>`PullByDistance` | 关闭 | 开关 | 服务器 | 按距离从近到远取料，关闭时使用默认容器顺序。 |

<a id="g02-04"></a>

### 提示与连线

`[Crafting.Containers.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 材料数量格式<br>`ResourceCostString` | `{0}/{1}` | 文本 | 本机 | {0} 为所需数量，{1} 为可用数量。留空使用游戏默认格式。 |
| 缺料闪烁颜色<br>`FlashColor` | `#FFEB04FF` | 颜色 RGBA | 本机 | 材料数量提示开始闪烁时的颜色。 |
| 闪烁结束颜色<br>`UnFlashColor` | `#FFFFFFFF` | 颜色 RGBA | 本机 | 闪烁结束时的文字颜色。设置为与起始颜色相同可取消闪烁。 |
| 取材提示文字<br>`PulledMessage` | `已提取到背包` | 文本 | 本机 | 使用快捷键把材料取到背包后显示的本机提示。 |

`[Crafting.Containers.StationConnections]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 显示容器连线<br>`ShowConnections` | 关闭 | 开关 | 本机 | 预览建造时显示设施与附近可用箱子之间的连接线。 |
| 连线起点高度（米）<br>`ConnectionStartOffset` | `1.25` | 数值 | 本机 | 调整容器连线起点相对设施的垂直偏移。 |
| 连线消失延迟（秒）<br>`ConnectionRemoveDelay` | `0.05` | 数值 | 本机 | 预览位置变化后保留旧连线的时长。 |

<a id="g02-05"></a>

### 快捷键

`[Crafting.Containers.HotKeys]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 反转取材修饰键<br>`SwitchPrevent` | 关闭 | 开关 | 本机 | 关闭时按住修饰键暂停取材，开启时只有按住才从箱子取材。 |
| 取材修饰键<br>`PreventModKey` | `left alt` | 文本 | 本机 | 按键英文名，如 left alt。具体行为由反转取材修饰键决定。 |
| 取入背包修饰键<br>`PullItemsKey` | `left ctrl` | 文本 | 本机 | 制作或建造时按住此键，将所需材料取到背包。填写英文键名，如 left ctrl。 |
| 一次填满修饰键<br>`FillAllModKey` | `left shift` | 文本 | 本机 | 添加燃料或矿石时按住此键，尽量填满设备。填写英文键名，如 left shift。 |

<a id="g02-06"></a>

### 容器与材料

`[Crafting.Containers.ContainerTypes]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 添加燃料<br>`EnablePullFuel` | 开启 | 开关 | 服务器 | 允许与设备交互时从附近箱子补充燃料。 |
| 添加矿石<br>`EnablePullOre` | 开启 | 开关 | 服务器 | 允许向熔炼设备投料时使用箱子中的原料。 |
| 烹饪取材<br>`EnablePullCooking` | 开启 | 开关 | 服务器 | 允许与烹饪设施交互时使用附近箱子内的食材。 |
| 排除船舱<br>`IgnoreShipContainers` | 关闭 | 开关 | 服务器 | 从附近容器取材时跳过船舱，不会从中扣除材料。 |
| 排除手推车<br>`IgnoreWagonContainers` | 关闭 | 开关 | 服务器 | 从附近容器取材时跳过手推车，不会从中扣除材料。 |
| 排除木箱<br>`IgnoreWoodChests` | 关闭 | 开关 | 服务器 | 从附近容器取材时跳过木箱，不会从中扣除材料。 |
| 排除私人箱<br>`IgnorePrivateChests` | 关闭 | 开关 | 服务器 | 从附近容器取材时跳过私人箱，不会从中扣除材料。 |
| 排除黑金属箱<br>`IgnoreBlackMetalChests` | 关闭 | 开关 | 服务器 | 从附近容器取材时跳过黑金属箱，不会从中扣除材料。 |
| 排除加固箱<br>`IgnoreReinforcedChests` | 关闭 | 开关 | 服务器 | 从附近容器取材时跳过加固箱，不会从中扣除材料。 |

<a id="g02-07"></a>

### 仓储与货运

`[Storage.Logistics]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用附近仓库<br>`Warehouse` | 开启 | 开关 | 服务器 | 玩家和箱子须在同一张工作台的建造范围内。仍需通过箱子和守护石的权限检查。 |
| 启用货物卸载<br>`CargoUnloading` | 开启 | 开关 | 服务器 | 船舱优先卸到空闲板车，剩余货物和板车上的货物可卸到附近箱子。 |
| 卸货搜索半径<br>`CargoRange` | `10` | 2～30 | 服务器 | 货物与目标容器之间的最远距离，单位为米。 |
| 地面物品自动入箱<br>`GroundCollection` | 关闭 | 开关 | 服务器 | 箱子建造者有权访问该区域时，将附近地面掉落物自动收入玩家建造的箱子。 |
| 地面物品收集半径<br>`GroundCollectionRange` | `5` | 1～20 | 服务器 | 掉落物到目标容器的最远距离，单位为米。 |
| 要求箱中已有同类物品<br>`GroundCollectionRequiresAMatch` | 开启 | 开关 | 服务器 | 只有目标箱已存放同类物品时才收集。 |
| 允许收集的物品预制件<br>`GroundCollectionItems` | 空文本 | 文本 | 服务器 | 以英文逗号分隔的预制件名，例如 Wood,Stone。留空时可收集所有符合条件的掉落物。 |
| 收取水中的鱼<br>`FishSuction` | 关闭 | 开关 | 服务器 | 允许附近箱子自动收取水中的鱼。关闭时只收取已确认离水的鱼。 |
| 自动入箱检查间隔<br>`CollectionInterval` | `0.5` | 0.25～120 | 服务器 | 每隔多少秒检查一次附近的掉落物。 |
| 掉落后等待时间<br>`CollectionDelay` | `2` | 0～300 | 服务器 | 物品掉落后等待多少秒再自动入箱。 |
| 暂停自动入箱半径<br>`PauseRange` | `15` | 2～40 | 服务器 | 按暂停键时，暂停或恢复此半径内的自动入箱，单位为米。 |
| 暂停自动入箱的时长<br>`PauseSeconds` | `10` | 0～600 | 服务器 | 暂停自动收取掉落物的秒数。设为 0 禁用暂停键。 |
| 暂停或恢复自动入箱<br>`PauseKey` | `Period + LeftShift` | 快捷键 | 本机 | 暂停附近由你建造且有权访问的箱子收取掉落物。再次按下恢复。 |
| 板车质量上限<br>`CartMassCeiling` | `100` | 0～1000 | 服务器 | 限制板车和货物的总物理质量，在搬运技能减重后生效。设为 0 关闭上限和状态效果助力。 |
| 板车助力状态效果<br>`CartAssistEffects` | `Potion_strength` | 文本 | 服务器 | 拉车时若有任一指定状态效果，质量上限降至三分之一，最低为 1，最高为 35。填写以逗号分隔的状态效果 ID，留空禁用助力。 |
| 轻松连接板车<br>`CartEasyAttachment` | 开启 | 开关 | 服务器 | 在车前互动即可连接板车。攻击、格挡、潜行、拉弓和做表情时自动脱离。 |
| 板车连接距离<br>`CartAttachmentDistance` | `7` | 1～10 | 服务器 | 开启轻松连接时，玩家与板车中心的最大距离，单位为米。仍需与板车互动。 |
| 允许连接翻倒的板车<br>`CartAllowUpsideDown` | 开启 | 开关 | 服务器 | 开启轻松连接时，也可以连接翻倒的板车。 |
| 卸货目标高亮时长<br>`UnloadHighlightDuration` | `5` | 0～30 | 本机 | 卸货后高亮实际收到物品的容器，单位为秒。设为 0 关闭高亮。 |

<a id="g02-08"></a>

### 附近仓库

`[Storage.Logistics.NearbyStorage]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 随物品栏自动显示<br>`AutoShow` | 开启 | 开关 | 本机 | 默认开启。在工作台范围内打开物品栏时，自动显示同一工作台覆盖的箱子。仅影响本机显示，仍须有访问权限。 |
| 打开附近仓库<br>`OpenKey` | `F9 + LeftShift` | 快捷键 | 本机 | 打开物品栏并显示附近仓库。物品栏已打开时，切换下方仓库的显示状态。 |
| 卸下船车货物<br>`UnloadKey` | `F9 + LeftAlt` | 快捷键 | 本机 | 对准船只或板车，按服务器规则将货物卸入附近容器。 |

<a id="t03"></a>

## 03 背包与制作

共 895 项　[返回分类目录](#index)

[背包与箱子](#g03-01) · [收纳 · 常规](#g03-02) · [收纳 · 手柄](#g03-03) · [收纳 · 收藏](#g03-04) · [收纳 · 范围操作](#g03-05) · [收纳 · 存入](#g03-06)

[收纳 · 补货](#g03-07) · [收纳 · 全部存取](#g03-08) · [收纳 · 整理](#g03-09) · [收纳 · 垃圾桶](#g03-10) · [收纳 · 调试](#g03-11) · [收纳 · 按钮文字](#g03-12)

[收纳 · 操作提示](#g03-13) · [快捷格与按键](#g03-14) · [快捷栏外观](#g03-15) · [装备栏与配色](#g03-16) · [耐久、维修与重铸](#g03-17) · [制作与分解](#g03-18)

[收纳 · 多人共用箱](#g03-19) · [智能标牌](#g03-20) · [查找物品](#g03-21) · [快捷使用物品](#g03-22) · [装备外观](#g03-23) · [额外槽位 - 通用](#g03-24)

[额外槽位](#g03-25) · [额外槽位 - 拾取墓碑时自动装备](#g03-26) · [额外槽位 - 死亡调整](#g03-27) · [额外槽位 - 物品负重倍率](#g03-28) · [额外槽位 - 轻量化槽位](#g03-29) · [额外槽位 - 快捷键](#g03-30)

[额外槽位 - 面板 - 原版快捷栏](#g03-31) · [额外槽位 - 面板 - 装备槽](#g03-32) · [额外槽位 - 面板 - 物品指示器](#g03-33) · [额外槽位 - 面板 - 杂项槽](#g03-34) · [额外槽位 - 面板 - 快捷槽](#g03-35) · [额外槽位 - 面板 - 弹药槽](#g03-36)

[额外槽位 - 面板 - 食物槽](#g03-37) · [额外槽位 - 面板 - 装备槽 - 标签样式](#g03-38) · [额外槽位 - 面板 - 快捷槽 - 标签样式](#g03-39) · [额外槽位 - 面板 - 弹药槽 - 标签样式](#g03-40) · [额外槽位 - 进度 - 全局标记](#g03-41) · [额外槽位 - 进度 - 探索](#g03-42)

[额外槽位 - 进度 - 物品](#g03-43) · [额外槽位 - 进度 - 物品栏 - 玩家标记](#g03-44) · [额外槽位 - 进度 - 物品栏 - 物品](#g03-45) · [额外槽位 - MOD 兼容性](#g03-46) · [额外槽位 - 模组兼容性 - 缩减物品栏容量](#g03-47)

[冒险背包 · 本地配置](#g03-49) · [冒险背包 · 自动化](#g03-50) · [背包回收](#g03-51) · [回收标记与提示](#g03-52) · [工作台回收](#g03-53) · [回收面板与容器](#g03-54)

[批量制作与配方](#g03-55) · [制作时间](#g03-56) · [制作与追踪快捷键](#g03-57) · [物品配方图鉴](#g03-58) · [配方固定 · 通用](#g03-59) · [配方固定 · 控制](#g03-60)

[配方固定 · 箱子扫描](#g03-61) · [配方固定 · HUD 外观](#g03-62) · [配方固定 · 颜色](#g03-63) · [配方固定 · 分页](#g03-64) · [配方固定 · 收集列表](#g03-65) · [配方固定 · 分组](#g03-66)

[配方固定 · 我的固定面板](#g03-67) · [配方固定 · 布局（纵向）](#g03-68) · [配方固定 · 布局（横向，地图旁）](#g03-69) · [配方固定 · 布局（横向，右下角）](#g03-70) · [冒险背包 · 效果：羽落](#g03-72)

[冒险背包 · 效果：寒冷免疫](#g03-73) · [冒险背包 · 效果：驱雾](#g03-74) · [冒险背包 · 冥火客户端设置](#g03-75) · [冒险背包 · 效果：水抗性](#g03-76) · [冒险背包 · 效果：冰霜抗性](#g03-77) · [冒险背包 · 效果：巨魔护甲套装](#g03-78)

[冒险背包 · 背包：挎包](#g03-79) · [冒险背包 · 背包：粗犷背包](#g03-80) · [冒险背包 · 背包：血囊防水包](#g03-81) · [冒险背包 · 背包：极地雪巴包](#g03-82) · [冒险背包 · 背包：牛龙皮背包](#g03-83) · [冒险背包 · 背包：探险者鬼火包](#g03-84)

[冒险背包 · 背包：烬护背包](#g03-85) · [冒险背包 · 背包：霜缚行囊](#g03-86) · [冒险背包 · 背包：旧粗犷背包](#g03-87) · [冒险背包 · 背包：旧极地背包](#g03-88) · [Cheb’s Necromancy · 联动背包](#g03-89) · [Cheb’s Necromancy · 护甲效果](#g03-90)

<a id="g03-01"></a>

### 背包与箱子

`[Inventory]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 增加背包行数<br>`InventoryRows` | 关闭<br>整合包 开启 | 开关 | 服务器 | 宽度固定为 8，因为最上面一行绑定了数字键 1-8。 |
| 行数（原版 4）<br>`InventoryRowCount` | `8`<br>整合包 `7` | 4～9 | 服务器 | 要移除的行里还有物品时，无法调低行数。 |
| 显示材料的用途<br>`ShowUsedIn` | 关闭 | 开关 | 本机 | 在背包物品提示中显示该材料可以制作的东西。只列出已知的配方，不包括建筑。 |
| 栏位锁定<br>`SlotLockEnabled` | 关闭 | 开关 | 服务器 | 将鼠标指向物品栏中的栏位并按锁定栏位快捷键即可锁定。快速堆叠、整理、箱子的“放置堆叠”、自动进食和回收都不会动锁定的栏位。锁定状态随角色保存。 |
| 锁定栏位快捷键<br>`SlotLockKey` | `Mouse2` | 快捷键 | 本机 | 鼠标指向物品栏中的格子，按键切换锁定状态。 |
| 显示箱子格数<br>`ShowChestSlots` | 关闭 | 开关 | 本机 | 看向箱子时，在箱子名称旁显示已用格数和总格数。 |
| 更大的堆叠<br>`BigStacks` | 关闭<br>整合包 开启 | 开关 | 服务器 | 武器和护甲不受影响，它们在原版中本来也无法堆叠。 |
| 最大堆叠数量<br>`MaxStackSize` | `999` | 50～9999 | 服务器 | 启用大堆叠后，限制可堆叠物品的单组数量。 |
| 堆叠上限倍率<br>`StackSizeMultiplier` | `0`<br>整合包 `3` | 0～100 | 服务器 | 开启更大的堆叠后，按倍率调整原本可堆叠的物品。填 0 使用最大堆叠数量。单项上限优先。 |
| 按物品设置堆叠上限<br>`StackSizeOverrides` | 空文本 | 文本 | 服务器 | 使用区分大小写的预制件 ID 和 1 至 9999 的数量，以英文逗号分隔，例如 Wood=250,Stone=200。仅适用于原本可堆叠的物品。 |
| 调整物品重量<br>`ItemWeightRules` | 关闭<br>整合包 开启 | 开关 | 服务器 | 将全局倍率和单项设置应用于物品的基础重量。品质加成和背包内物品的重量仍按对应规则计算。 |
| 物品重量倍率<br>`ItemWeightMultiplier` | `1`<br>整合包 `0.5` | 0～100 | 服务器 | 调整每种物品的基础重量。填 1 时保留原始重量，单项设置优先。 |
| 按物品设置基础重量<br>`ItemWeightOverrides` | 空文本 | 文本 | 服务器 | 使用区分大小写的预制件 ID 和基础重量，以英文逗号分隔，例如 Wood=1,Stone=0.5。小数用英文句点，0 表示无重量。 |
| 自定义箱子行数<br>`ChestSizeEnabled` | 关闭<br>整合包 开启 | 开关 | 服务器 | 开启后读取本组的箱子行数设置。箱子宽度不变，已有物品占用的行不会被移除。 |
| 各类箱子的行数<br>`ChestRows` | 空文本<br>整合包 `piece_chest_wood=6,piece_chest=12,piece_chest_blackmetal=12,piece_chest_private=6` | 文本 | 服务器 | 格式为预制体名=行数，多项用英文逗号分隔，如 piece_chest_wood=5,piece_chest_blackmetal=8。0 或省略恢复原始行数，最大 20 行。 |

<a id="g03-02"></a>

### 收纳 · 常规

`[Storage.Stack.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 配置预设<br>`ConfigTemplate` | 不载入模板 `NotCurrentlyLoadingTemplate` | 不载入模板 `NotCurrentlyLoadingTemplate`<br>基础手柄按键 `BasicControllerKeybinds`<br>自定义手柄按键 `CustomControllerKeybinds`<br>键鼠与按钮 `MouseAndKeyboardWithButtons`<br>键鼠与快捷键 `MouseAndKeyboardWithHotkeys`<br>Golden 推荐设置 `GoldensChoice`<br>恢复默认 `ResetToDefault` | 本机 | 选择后立即重置收纳模块的非按键选项，再应用该预设。加入者仅能调整本地选项，切换预设不会影响其他模块。 |
| 统一控制按钮<br>`OverrideButtonDisplay` | 按单项设置 `UseIndividualConfigOptions` | 禁用新增按钮 `DisableAllNewButtons`<br>按单项设置 `UseIndividualConfigOptions` | 本机 | DisableAllNewButtons 隐藏全部新增按钮，另一选项按各功能分别显示。 |
| 统一保护快捷栏<br>`OverrideHotkeyBarBehavior` | 排除快捷栏 `NeverAffectHotkeyBar` | 排除快捷栏 `NeverAffectHotkeyBar`<br>按单项设置 `UseIndividualConfigOptions` | 服务器 | NeverAffectHotkeyBar 保护首行免受存入、整理、补货和丢弃影响。另一选项按各功能单独设置。 |
| 统一控制快捷键<br>`OverrideKeybindBehavior` | 按单项设置 `UseIndividualConfigOptions` | 禁用新增快捷键 `DisableAllNewHotkeys`<br>按单项设置 `UseIndividualConfigOptions` | 本机 | DisableAllNewHotkeys 关闭收纳模块的操作快捷键，收藏修饰键仍可用。 |
| 从上往下排列<br>`UseTopDownLogicForEverything` | 关闭 | 开关 | 服务器 | 从背包顶部开始放入物品。关闭时优先使用底部格子。 |

<a id="g03-03"></a>

### 收纳 · 手柄

`[Storage.Stack.1.ControllerGeneral]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 十字键用途<br>`ControllerDPadUsageInInventoryGrid` | 按键绑定 `Keybinds` | 移动背包选择框 `InventorySlotMovement`<br>按键绑定 `Keybinds`<br>按住修饰键时使用绑定 `KeybindsWhileHoldingModifierKey` | 本机 | 在物品栏中选择使用收纳快捷操作或移动光标。 |
| 十字键组合键<br>`ControllerDPadUsageModifierKeybind` | 未绑定 | 快捷键 | 本机 | 在背包中切换十字键用途的修饰键。未绑定时始终使用选定用途。 |
| 隐藏全部取出提示<br>`RemoveControllerButtonHintFromTakeAllButton` | 关闭 | 开关 | 本机 | 移除原版全部取出按钮上的手柄按键提示。 |
| 启用手柄操作<br>`UseHardcodedControllerSupport` | 开启 | 开关 | 本机 | 启用内置手柄方案。关闭后使用自定义快捷键。 |

<a id="g03-04"></a>

### 收纳 · 收藏

`[Storage.Stack.Favoriting]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 收藏物品边框<br>`BorderColorFavoritedItem` | `#FFD800FF` | 颜色 RGBA | 本机 | 收藏的同类物品在物品栏中使用此颜色。 |
| 收藏物品与格子重叠<br>`BorderColorFavoritedItemOnFavoritedSlot` | `#80AC80FF` | 颜色 RGBA | 本机 | 已收藏的物品位于收藏格子中时的边框颜色。 |
| 收藏格子边框<br>`BorderColorFavoritedSlot` | `#0080FFFF` | 颜色 RGBA | 本机 | 收藏格子的边框颜色。 |
| 垃圾物品边框<br>`BorderColorTrashFlaggedItem` | `#800000FF` | 颜色 RGBA | 本机 | 被标记为垃圾的物品的边框颜色。 |
| 收藏格中的垃圾边框<br>`BorderColorTrashFlaggedItemOnFavoritedSlot` | `#000000FF` | 颜色 RGBA | 本机 | 标记为垃圾的物品位于收藏格子时的边框颜色。 |
| 收藏按钮位置<br>`DisplayFavoriteToggleButton` | 上方按钮 `EnabledTopButton` | 禁用 `Disabled`<br>上方按钮 `EnabledTopButton`<br>下方按钮 `EnabledBottomButton` | 本机 | 可在物品栏顶部或底部显示星标按钮，也可以关闭按钮。 |
| 显示标记说明<br>`DisplayTooltipHint` | 开启 | 开关 | 本机 | 在物品说明中显示收藏或垃圾标记。 |
| 收藏修饰键 1<br>`FavoritingModifierKeybind1` | `LeftAlt` | 快捷键 | 本机 | 按住时左击物品收藏同类物品，右击收藏格子。拖至垃圾桶时用于切换垃圾标记。 |
| 收藏修饰键 2<br>`FavoritingModifierKeybind2` | `RightAlt` | 快捷键 | 本机 | 与第一个修饰键等效，可绑定为另一个常用按键。 |
| 收藏按钮样式<br>`FavoriteToggleButtonStyle` | 用收藏颜色显示星标 `TextStarInItemFavoriteColor` | 默认星标 `DefaultTextStar`<br>用收藏颜色显示星标 `TextStarInItemFavoriteColor` | 本机 | 选择星标样式，可使用收藏物品边框的颜色。 |

<a id="g03-05"></a>

### 收纳 · 范围操作

`[Storage.Stack.QuickStackingAndRestocking]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 未装多人共用箱时允许范围操作<br>`AllowAreaStackingInMultiplayerWithoutMUC` | 关闭 | 开关 | 服务器 | 联机未安装 MultiUserChest 时，允许对附近可取得所有权的箱子执行范围存入和补货。船舱仍排除。 |
| 包括非实体容器<br>`AllowAreaStackingToNonPhysicalContainers` | 开启 | 开关 | 服务器 | 范围操作也搜索没有实体建筑部件的容器，例如背包。 |
| 包括非玩家建造的容器<br>`AllowAreaStackingToPhysicalNonPlayerBuiltContainers` | 关闭 | 开关 | 服务器 | 允许范围操作使用地牢宝箱等非玩家建造的实体容器。 |
| 静默访问容器<br>`SuppressContainerSoundAndVisuals` | 开启 | 开关 | 服务器 | 范围操作时不播放开箱音效和动画。若与其他模组冲突可关闭。 |

<a id="g03-06"></a>

### 收纳 · 存入

`[Storage.Stack.1.QuickStacking]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 长按交互使用快速存入<br>`ChangeHoldToStackFeatureToUseModdedQuickStackingLogic` | 开启 | 开关 | 服务器 | 长按容器交互键时使用本模块的存入规则，包括收藏保护。 |
| 存入按钮位置<br>`DisplayQuickStackButtons` | 按当前界面显示 `BothButDependingOnContext` | 显示两个按钮 `Both`<br>仅背包按钮 `OnlyInventoryButton`<br>仅容器按钮 `OnlyContainerButton`<br>按当前界面显示 `BothButDependingOnContext`<br>禁用 `Disabled` | 本机 | 选择背包按钮、箱子按钮、两者或隐藏。按场景显示时，开箱后隐藏背包按钮。 |
| 隐藏原版堆叠按钮<br>`HideBaseGamePlaceStacksButton` | 开启 | 开关 | 本机 | 隐藏原版放入堆叠按钮，避免与新增按钮重叠。 |
| 开箱时按存入快捷键<br>`QuickStackHotkeyBehaviorWhenContainerOpen` | 仅存入当前容器 `QuickStackOnlyToCurrentContainer` | 仅存入当前容器 `QuickStackOnlyToCurrentContainer`<br>两处都存入 `QuickStackToBoth` | 服务器 | 选择只向打开的容器存入，或同时搜索附近容器。 |
| 存入快捷栏物品<br>`QuickStackIncludesHotkeyBar` | 开启 | 开关 | 服务器 | 允许存入首行中未被收藏的物品。受统一保护快捷栏约束。 |
| 快速存入快捷键<br>`QuickStackKeybind` | `P` | 快捷键 | 本机 | 将可堆叠物品转入已有同类物品的容器。 |
| 存入搜索半径（米）<br>`QuickStackToNearbyRange` | `10` | 数值 | 服务器 | 以玩家为中心搜索容器。设为 0 时只使用打开的容器。 |
| 战利品合并收纳<br>`QuickStackTrophiesIntoSameContainer` | 关闭 | 开关 | 服务器 | 任何一种战利品都可存入已有其他战利品的容器。 |
| 显示存入结果<br>`ShowQuickStackResultMessage` | 开启 | 开关 | 本机 | 在屏幕中央提示本次存入的堆叠数量。 |

<a id="g03-07"></a>

### 收纳 · 补货

`[Storage.Stack.2.QuickRestocking]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 补货按钮位置<br>`DisplayRestockButtons` | 按当前界面显示 `BothButDependingOnContext` | 显示两个按钮 `Both`<br>仅背包按钮 `OnlyInventoryButton`<br>仅容器按钮 `OnlyContainerButton`<br>按当前界面显示 `BothButDependingOnContext`<br>禁用 `Disabled` | 本机 | 选择背包按钮、箱子按钮、两者或隐藏。按场景显示时，开箱后隐藏背包按钮。 |
| 补货搜索半径（米）<br>`RestockFromNearbyRange` | `10` | 数值 | 服务器 | 以玩家为中心搜索容器。设为 0 时只使用打开的容器。 |
| 开箱时按补货快捷键<br>`RestockHotkeyBehaviorWhenContainerOpen` | 仅从当前容器补货 `RestockOnlyFromCurrentContainer` | 仅从当前容器补货 `RestockOnlyFromCurrentContainer`<br>从两处补货 `RestockFromBoth` | 服务器 | 选择只从打开的容器补货，或同时搜索附近容器。 |
| 补充快捷栏物品<br>`RestockIncludesHotkeyBar` | 开启 | 开关 | 服务器 | 补满首行符合条件的堆叠。受统一保护快捷栏约束。 |
| 补货快捷键<br>`RestockKeybind` | `L` | 快捷键 | 本机 | 从箱子中取出同类物品，补充背包中的堆叠。 |
| 仅补充弹药与消耗品<br>`RestockOnlyAmmoAndConsumables` | 开启 | 开关 | 服务器 | 开启时不补充其他物品。仍需满足收藏限制。 |
| 仅补充收藏项<br>`RestockOnlyFavoritedItems` | 关闭 | 开关 | 服务器 | 只补充已收藏的物品或格子中的堆叠。 |
| 弹药补货上限<br>`RestockStackSizeLimitAmmo` | `0` | 整数 | 服务器 | 每一叠弹药补到此数量。非正数使用通用上限。 |
| 消耗品补货上限<br>`RestockStackSizeLimitConsumables` | `0` | 整数 | 服务器 | 每一叠消耗品补到此数量。非正数使用通用上限。 |
| 通用补货上限<br>`RestockStackSizeLimitGeneral` | `0` | 整数 | 服务器 | 每一叠物品的目标数量。非正数使用物品最大堆叠数量，弹药和消耗品单独设置优先。 |
| 显示补货结果<br>`ShowRestockResultMessage` | 开启 | 开关 | 本机 | 在屏幕中央提示本次补货进度。 |

<a id="g03-08"></a>

### 收纳 · 全部存取

`[Storage.Stack.StoreAndTakeAll]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 有序全部取出<br>`ChestsUseImprovedTakeAllLogic` | 开启 | 开关 | 服务器 | 从普通箱子按顺序取回物品。墓碑保留原版操作。 |
| 显示全部存入按钮<br>`DisplayStoreAllButton` | 开启 | 开关 | 本机 | 在容器面板上提供全部存入按钮。 |
| 固定全部取出按钮<br>`NeverMoveTakeAllButton` | 关闭 | 开关 | 本机 | 保持原版全部取出按钮的位置。某些兼容模组会强制保留。 |
| 全部存入快捷键<br>`StoreAllKeybind` | 未绑定 | 快捷键 | 本机 | 将符合条件的物品存入当前打开的箱子。 |
| 允许存入已装备物品<br>`StoreAllIncludesEquippedItems` | 关闭 | 开关 | 服务器 | 允许卸下并存入未被收藏保护的装备。 |
| 全部存入包括快捷栏<br>`StoreAllIncludesHotkeyBar` | 开启 | 开关 | 服务器 | 允许移走首行未被收藏的物品。受统一保护快捷栏约束。 |
| 全部取出快捷键<br>`TakeAllKeybind` | 未绑定 | 快捷键 | 本机 | 从当前打开的容器取出所有可携带的物品。 |

<a id="g03-09"></a>

### 收纳 · 整理

`[Storage.Stack.Sorting]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 自动整理<br>`AutoSort` | 从不 `Never` | 从不 `Never`<br>打开时整理容器 `SortContainerOnOpen`<br>打开时整理背包 `SortPlayerInventoryOnOpen`<br>同时整理 `Both` | 服务器 | 选择打开背包、打开箱子、两种情况都自动整理或不自动整理。 |
| 整理按钮位置<br>`DisplaySortButtons` | 同时显示两个按钮 `Both` | 显示两个按钮 `Both`<br>仅背包按钮 `OnlyInventoryButton`<br>仅容器按钮 `OnlyContainerButton`<br>按当前界面显示 `BothButDependingOnContext`<br>禁用 `Disabled` | 本机 | 分别选择是否显示背包和箱子的整理按钮。 |
| 显示排序依据<br>`DisplaySortCriteriaInLabel` | 关闭 | 开关 | 本机 | 整理按钮同时显示当前选用的排序标准。 |
| 排序依据<br>`SortCriteria` | 类型 `Type` | 内部名称 `InternalName`<br>译名 `TranslatedName`<br>价值 `Value`<br>重量 `Weight`<br>类型 `Type` | 服务器 | 可按内部名、译名、价值、重量或类型排序。相同时再比较内部名、品质及数量。 |
| 开箱时按整理快捷键<br>`SortHotkeyBehaviorWhenContainerOpen` | 仅整理容器 `OnlySortContainer` | 仅整理容器 `OnlySortContainer`<br>两处都整理 `SortBoth` | 服务器 | 选择只整理打开的箱子或同时整理背包。 |
| 升序排列<br>`SortInAscendingOrder` | 开启 | 开关 | 服务器 | 按主要排序依据从小到大排列，关闭时反向排列。 |
| 整理快捷栏<br>`SortIncludesHotkeyBar` | 开启 | 开关 | 服务器 | 首行中未收藏的物品也参与整理。受统一保护快捷栏约束。 |
| 整理快捷键<br>`SortKeybind` | `O` | 快捷键 | 本机 | 按指定规则整理背包或打开的容器。 |
| 保留空收藏格<br>`SortLeavesEmptyFavoritedSlotsEmpty` | 开启 | 开关 | 服务器 | 开启时整理不会占用空的收藏格。收藏格中的现有物品始终保留原位。 |
| 合并堆叠<br>`SortMergesStacks` | 开启 | 开关 | 服务器 | 整理时合并同类且品质相同的未满堆叠。有自定义数据的物品不会合并。 |

<a id="g03-10"></a>

### 收纳 · 垃圾桶

`[Storage.Stack.Trashing]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 战利品默认标为垃圾<br>`AlwaysConsiderTrophiesTrashFlagged` | 关闭 | 开关 | 服务器 | 未被收藏的所有战利品视为垃圾，批量丢弃时也会处理。 |
| 显示垃圾桶<br>`DisplayTrashCanUI` | 开启 | 开关 | 本机 | 允许拖动背包物品到垃圾桶，按住收藏修饰键可标记同类物品。 |
| 启用批量丢弃<br>`EnableQuickTrash` | 开启 | 开关 | 服务器 | 允许用快捷键或垃圾桶一次销毁所有符合条件的垃圾物品。 |
| 不自动拾取垃圾<br>`PreventAutoPickupOfTrashFlaggedItems` | 关闭 | 开关 | 服务器 | 关闭对已标记垃圾物品的自动拾取，仍可手动捡起。 |
| 批量丢弃快捷键<br>`QuickTrashKeybind` | 未绑定 | 快捷键 | 本机 | 销毁背包中所有未受保护的垃圾物品，此操作无法撤销。 |
| 单件丢弃确认<br>`ShowConfirmDialogForNormalItem` | 未标为垃圾时 `WhenNotTrashFlagged` | 从不 `Never`<br>未标为垃圾时 `WhenNotTrashFlagged`<br>总是 `Always` | 本机 | 选择总是确认、从不确认或仅丢弃未标记物品时确认。 |
| 批量丢弃确认<br>`ShowConfirmDialogForQuickTrash` | 开启 | 开关 | 本机 | 一次销毁多个垃圾物品前要求确认。 |
| 允许丢弃快捷栏物品<br>`TrashingCanAffectHotkeyBar` | 开启 | 开关 | 服务器 | 允许销毁首行物品。受统一保护快捷栏约束。 |
| 丢弃快捷键<br>`TrashKeybind` | `Delete` | 快捷键 | 本机 | 销毁鼠标拖动的物品。不会返还制作材料。 |
| 垃圾桶文字颜色<br>`TrashLabelColor` | `#FFD800FF` | 颜色 RGBA | 本机 | 设置背包垃圾桶下方标签的颜色。 |

<a id="g03-11"></a>

### 收纳 · 调试

`[Storage.Stack.Debugging]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 清空收藏及垃圾标记<br>`ResetAllFavoritingData` | 否 `No` | 否 `No`<br>删除全部收藏数据 `YesDeleteAllMyFavoritingData` | 本机 | 选择确认后清除当前角色全部收藏物品、收藏格子和垃圾标记，无法撤销。 |

<a id="g03-12"></a>

### 收纳 · 按钮文字

`[Storage.Stack.Localization]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 垃圾桶<br>`TrashLabel` | 空文本 | 文本 | 本机 | 自定义「垃圾桶」的文字。留空时使用游戏所选语言的翻译。 |
| 快速存入<br>`QuickStackLabel` | 空文本 | 文本 | 本机 | 自定义「快速存入」的文字。留空时使用游戏所选语言的翻译。 |
| 全部存入<br>`StoreAllLabel` | 空文本 | 文本 | 本机 | 自定义「全部存入」的文字。留空时使用游戏所选语言的翻译。 |
| 全部取出<br>`TakeAllLabel` | 空文本 | 文本 | 本机 | 自定义「全部取出」的文字。留空时使用游戏所选语言的翻译。 |
| 补货<br>`RestockLabel` | 空文本 | 文本 | 本机 | 自定义「补货」的文字。留空时使用游戏所选语言的翻译。 |
| 整理<br>`SortLabel` | 空文本 | 文本 | 本机 | 自定义「整理」的文字。留空时使用游戏所选语言的翻译。 |
| 存入短标签<br>`QuickStackLabelCharacter` | 空文本 | 文本 | 本机 | 自定义「存入短标签」的文字。留空时使用游戏所选语言的翻译。 |
| 整理短标签<br>`SortLabelCharacter` | 空文本 | 文本 | 本机 | 自定义「整理短标签」的文字。留空时使用游戏所选语言的翻译。 |
| 补货短标签<br>`RestockLabelCharacter` | 空文本 | 文本 | 本机 | 自定义「补货短标签」的文字。留空时使用游戏所选语言的翻译。 |
| 按内部名<br>`SortByInternalNameLabel` | 空文本 | 文本 | 本机 | 自定义「按内部名」的文字。留空时使用游戏所选语言的翻译。 |
| 按译名<br>`SortByTranslatedNameLabel` | 空文本 | 文本 | 本机 | 自定义「按译名」的文字。留空时使用游戏所选语言的翻译。 |
| 按价值<br>`SortByValueLabel` | 空文本 | 文本 | 本机 | 自定义「按价值」的文字。留空时使用游戏所选语言的翻译。 |
| 按重量<br>`SortByWeightLabel` | 空文本 | 文本 | 本机 | 自定义「按重量」的文字。留空时使用游戏所选语言的翻译。 |
| 按类型<br>`SortByTypeLabel` | 空文本 | 文本 | 本机 | 自定义「按类型」的文字。留空时使用游戏所选语言的翻译。 |

<a id="g03-13"></a>

### 收纳 · 操作提示

`[Storage.Stack.Localization]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 无需存入<br>`QuickStackResultMessageNothing` | 空文本 | 文本 | 本机 | 自定义「无需存入」的文字。留空时使用游戏所选语言的翻译。 |
| 未存入<br>`QuickStackResultMessageNone` | 空文本 | 文本 | 本机 | 自定义「未存入」的文字。留空时使用游戏所选语言的翻译。 |
| 存入一叠<br>`QuickStackResultMessageOne` | 空文本 | 文本 | 本机 | 自定义「存入一叠」的文字。留空时使用游戏所选语言的翻译。 |
| 存入多叠<br>`QuickStackResultMessageMore` | 空文本 | 文本 | 本机 | 自定义「存入多叠」的文字。留空时使用游戏所选语言的翻译。用 {0} 表示数量。 |
| 无需补货<br>`RestockResultMessageNothing` | 空文本 | 文本 | 本机 | 自定义「无需补货」的文字。留空时使用游戏所选语言的翻译。 |
| 补货失败<br>`RestockResultMessageNone` | 空文本 | 文本 | 本机 | 自定义「补货失败」的文字。留空时使用游戏所选语言的翻译。用 {0} 表示数量。 |
| 部分补货<br>`RestockResultMessagePartial` | 空文本 | 文本 | 本机 | 自定义「部分补货」的文字。留空时使用游戏所选语言的翻译。用 {0} 表示已补货堆叠数，{1} 表示总堆叠数。 |
| 补货完成<br>`RestockResultMessageFull` | 空文本 | 文本 | 本机 | 自定义「补货完成」的文字。留空时使用游戏所选语言的翻译。用 {0} 表示数量。 |
| 丢弃确认按钮<br>`TrashConfirmationOkayButton` | 空文本 | 文本 | 本机 | 自定义「丢弃确认按钮」的文字。留空时使用游戏所选语言的翻译。 |
| 批量丢弃确认<br>`QuickTrashConfirmation` | 空文本 | 文本 | 本机 | 自定义「批量丢弃确认」的文字。留空时使用游戏所选语言的翻译。 |
| 禁止丢弃收藏物品<br>`CantTrashFavoritedItemWarning` | 空文本 | 文本 | 本机 | 自定义「禁止丢弃收藏物品」的文字。留空时使用游戏所选语言的翻译。 |
| 禁止丢弃快捷栏物品<br>`CantTrashHotkeyBarItemWarning` | 空文本 | 文本 | 本机 | 自定义「禁止丢弃快捷栏物品」的文字。留空时使用游戏所选语言的翻译。 |
| 禁止标记收藏物品<br>`CantTrashFlagFavoritedItemWarning` | 空文本 | 文本 | 本机 | 自定义「禁止标记收藏物品」的文字。留空时使用游戏所选语言的翻译。 |
| 禁止收藏垃圾<br>`CantFavoriteTrashFlaggedItemWarning` | 空文本 | 文本 | 本机 | 自定义「禁止收藏垃圾」的文字。留空时使用游戏所选语言的翻译。 |
| 收藏物品说明<br>`FavoritedItemTooltip` | 空文本 | 文本 | 本机 | 自定义「收藏物品说明」的文字。留空时使用游戏所选语言的翻译。 |
| 垃圾物品说明<br>`TrashFlaggedItemTooltip` | 空文本 | 文本 | 本机 | 自定义「垃圾物品说明」的文字。留空时使用游戏所选语言的翻译。 |

<a id="g03-14"></a>

### 快捷格与按键

`[Inventory.QuickSlots]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 快捷格<br>`QuickSlotsEnabled` | 关闭 | 开关 | 服务器 | 按住组合键再按 1-8，无需打开背包即可使用指定行的物品。 |
| 快捷格所在行<br>`QuickSlotRowFromBottom` | `1` | 1～5 | 服务器 | 从背包底部向上计数，1 表示最底行。 |
| 组合键<br>`QuickSlotModifier` | `LeftAlt` | 快捷键 | 本机 | 按住此键再按数字键 1 至 8 使用额外快捷格。各格也可以单独绑定按键。 |
| 快捷格 1 独立按键<br>`QuickSlotKey1` | 未绑定 | 快捷键 | 本机 | 直接使用第 1 个快捷格。留空时仍可使用组合键与数字键。 |
| 快捷格 2 独立按键<br>`QuickSlotKey2` | 未绑定 | 快捷键 | 本机 | 直接使用第 2 个快捷格。留空时仍可使用组合键与数字键。 |
| 快捷格 3 独立按键<br>`QuickSlotKey3` | 未绑定 | 快捷键 | 本机 | 直接使用第 3 个快捷格。留空时仍可使用组合键与数字键。 |
| 快捷格 4 独立按键<br>`QuickSlotKey4` | 未绑定 | 快捷键 | 本机 | 直接使用第 4 个快捷格。留空时仍可使用组合键与数字键。 |
| 快捷格 5 独立按键<br>`QuickSlotKey5` | 未绑定 | 快捷键 | 本机 | 直接使用第 5 个快捷格。留空时仍可使用组合键与数字键。 |
| 快捷格 6 独立按键<br>`QuickSlotKey6` | 未绑定 | 快捷键 | 本机 | 直接使用第 6 个快捷格。留空时仍可使用组合键与数字键。 |
| 快捷格 7 独立按键<br>`QuickSlotKey7` | 未绑定 | 快捷键 | 本机 | 直接使用第 7 个快捷格。留空时仍可使用组合键与数字键。 |
| 快捷格 8 独立按键<br>`QuickSlotKey8` | 未绑定 | 快捷键 | 本机 | 直接使用第 8 个快捷格。留空时仍可使用组合键与数字键。 |

<a id="g03-15"></a>

### 快捷栏外观

`[Inventory.QuickSlots]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 显示快捷栏<br>`ShowQuickSlotBar` | 开启 | 开关 | 本机 | 在屏幕上显示额外快捷格，需要先启用快捷格。 |
| 横向位置<br>`QuickSlotBarX` | `0.5` | 0～1 | 本机 | 从屏幕左侧到右侧，0 居左，0.5 居中，1 居右。 |
| 纵向位置<br>`QuickSlotBarY` | `0.88` | 0～1 | 本机 | 从屏幕顶部到底部，0 居上，1 居下。 |
| 格子大小（像素）<br>`QuickSlotBarSize` | `48` | 28～80 | 本机 | 调整每个快捷格的显示尺寸，不改变背包容量。 |
| 背景不透明度<br>`QuickSlotBarOpacity` | `0.55` | 0～1 | 本机 | 控制额外快捷栏的背景。0 为透明，1 为不透明。 |
| 打开背包时隐藏<br>`QuickSlotBarHideInInventory` | 关闭 | 开关 | 本机 | 打开物品栏时暂时隐藏额外快捷栏。 |

<a id="g03-16"></a>

### 装备栏与配色

`[Inventory.Equipment]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 为装备保留几行<br>`EquipmentRowEnabled` | 关闭 | 开关 | 服务器 | 已装备的物品会自动移到下面几行，拾取的物品绝不会放进去。物品仍在普通背包里，因此移除模组也不会丢失任何东西。 |
| 装备起始行<br>`EquipmentRowFromBottom` | `2` | 1～8 | 服务器 | 从背包底部向上计数，1 表示最底行。避免与快捷格占用同一行。 |
| 装备保留行数<br>`EquipmentRowCount` | `1` | 1～3 | 服务器 | 从起始行向上划出指定行数，用于存放穿戴中的装备。 |

`[Inventory.SlotColors]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 高亮保留行<br>`HighlightRows` | 关闭 | 开关 | 本机 | 在背包中为快捷格行（蓝色）和装备行（金色）着色。 |
| 快捷格底色<br>`QuickSlotTint` | `#4AA3FF40` | 文本 | 本机 | 使用 #RRGGBBAA 格式，最后两位为不透明度。需要开启保留行高亮。 |
| 装备行底色<br>`EquipmentTint` | `#FFD24A40` | 文本 | 本机 | 使用 #RRGGBBAA 格式，最后两位为不透明度。需要开启保留行高亮。 |
| 品质等级颜色<br>`QualityColors` | 关闭 | 开关 | 本机 | 按等级为物品栏中的品质数字着色（2 绿色，3 蓝色，4 紫色，5 橙色）。 |
| 耐久度条颜色<br>`DurabilityColors` | 关闭 | 开关 | 本机 | 根据剩余耐久度将耐久度条显示为绿色、黄色或红色。适用于物品栏和快捷栏。 |
| 快捷栏显示箭矢数量<br>`HotbarAmmoCount` | 关闭 | 开关 | 本机 | 在快捷栏的弓和弩栏位上显示你携带的箭矢或弩箭数量。 |

<a id="g03-17"></a>

### 耐久、维修与重铸

`[Equipment.Durability]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 耐久度无限<br>`InfiniteDurability` | 关闭 | 开关 | 服务器 | 取消武器、工具和护甲的耐久损耗。关闭后按耐久损耗比例计算。 |
| 耐久损耗（%）<br>`DurabilityLossRate` | `0` | 0～100 | 服务器 | 100 为原版，0 表示物品不损耗耐久。 |
| 在工作台自动修理<br>`AutoRepair` | 关闭 | 开关 | 服务器 | 打开工作台时，一次性修好该工作台能修的所有装备。 |

`[Crafting.Reforging]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 绝不摧毁物品<br>`UpgradeNeverBreak` | 关闭 | 开关 | 服务器 | 重铸失败时只降低等级，不会摧毁物品。 |
| 必定成功<br>`UpgradeAlwaysSucceed` | 关闭 | 开关 | 服务器 | 完全取消失败的可能。 |

<a id="g03-18"></a>

### 制作与分解

`[Crafting.Recycle]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 把物品分解回材料<br>`RecycleEnabled` | 关闭 | 开关 | 服务器 | 在背包中把光标移到物品上并按住按键。制作和升级消耗了多少，就原样返还多少。按住 Shift 可分解整叠。返还数量会显示在物品说明中。 |
| 分解快捷键<br>`RecycleKey` | `R` | 快捷键 | 本机 | 在背包中将鼠标指向物品后按住此键。配合 Shift 可分解整组。 |
| 回收率（%）<br>`RecycleRate` | `100` | 10～300 | 服务器 | 返还材料的比例(%)。100 会返还全部投入的材料。超过 100 时，反复制作再分解可以让材料越来越多。 |
| 分解长按时间（秒）<br>`RecycleHoldSeconds` | `0.5` | 0.1～3 | 服务器 | 按住快捷键达到此时长才会分解，避免误操作。 |

<a id="g03-19"></a>

### 收纳 · 多人共用箱

`[Storage.ConcurrentAccess]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 允许多人同时开箱<br>`Enabled` | 开启 | 开关 | 服务器 | 允许多名有权限的玩家同时使用同一容器。存取、换位、食用和丢弃由当前容器所有者确认。关闭后恢复独占开箱。 |

<a id="g03-20"></a>

### 智能标牌

`[Storage.Signs.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用智能标牌<br>`Enabled` | 开启 | 开关 | 服务器 | 将物品分配给标牌，显示附近宝箱中的总数。再次分配同一种物品可恢复原文。 |
| 标牌搜索半径（米）<br>`SignSearchRadius` | `20` | 1～50 | 服务器 | 统计和查找容器的距离。建议保持在 25 米以内。 |
| 标牌文字颜色<br>`SignTextColor` | `#E0E7DAFF` | 颜色 RGBA | 本机 | 智能标牌上的文字颜色。 |
| 显示物品图标<br>`ShowIcons` | 开启 | 开关 | 本机 | 关闭时用物品名称代替图标。 |
| 仅允许可堆叠物品<br>`StackableItemsOnly` | 关闭 | 开关 | 服务器 | 只允许将可堆叠的物品分配给标牌。 |
| 不跟踪的物品<br>`IgnoredItems` | 空文本 | 文本 | 服务器 | 不能分配给标牌的物品预制体名称，以英文逗号分隔。 |
| 不跟踪的建筑<br>`IgnoredPieces` | 空文本 | 文本 | 服务器 | 不参与统计的建筑预制体名称，以英文逗号分隔。个人宝箱、板车和船舱自动排除。 |
| 纳入统计的资源堆<br>`StaticResourcePieces` | `piece_chest_treasure:Coins:Ruby:SilverNecklace` | 文本 | 服务器 | 以英文逗号分隔建筑，冒号后可限定计入的材料。自动包含名称以 _stack 和 _pile 结尾的资源堆。 |

`[Storage.Signs.Input]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 移除富文本标签<br>`NoRichTextTags` | 开启 | 开关 | 服务器 | 删除标牌新输入的富文本标签，显示原有标牌时也禁用富文本。 |

`[Storage.Signs.Crafting]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 建造材料<br>`CraftingRequirements` | `Wood:2, Coal:1` | 文本 | 服务器 | 原版标牌的建造材料，示例 Wood:2, Coal:1。 |
| 所需制作站<br>`CraftingStation` | `None` | 文本 | 服务器 | 输入制作站预制体名称，例如 piece_workbench。None 表示无需制作站。 |

<a id="g03-21"></a>

### 查找物品

`[Storage.Signs.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 高亮持续时间（秒）<br>`HighlightDuration` | `10` | 0～60 | 本机 | 查找物品时高亮附近所有符合条件的容器和资源堆。设为 0 关闭高亮。 |

`[Storage.Signs.Fuel]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 燃料搜索范围（米）<br>`FuelSearchRange` | `25` | 0～50 | 服务器 | 给火源补充燃料时，若身上没有对应燃料则查找附近的宝箱。设为 0 关闭。 |

`[Storage.Signs.Input]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 从物品栏搜索<br>`InventorySearch` | 开启 | 开关 | 本机 | 指向物品栏中的物品或制作、建造所需的材料时，按搜索键查找附近有权访问的宝箱。 |
| 物品栏搜索键<br>`InventorySearchKey` | `Mouse2` | 按键 | 本机 | 指向物品时按下。手柄按 LT 加左摇杆键。 |
| 临时切换搜索镜头<br>`FocusCameraToggle` | `LeftShift` | 按键 | 本机 | 按住此键搜索，反转默认镜头行为。 |
| 搜索后默认对准结果<br>`FocusCamera` | 开启 | 开关 | 本机 | 搜索后将镜头对准最近的结果。 |

<a id="g03-22"></a>

### 快捷使用物品

`[Inventory.Use.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用快捷使用物品<br>`Enabled` | 开启 | 开关 | 服务器 | 直接对准星目标使用物品，无需先放入快捷栏。 |
| 物品栏使用物品<br>`InventoryUseItem` | `Mouse0 + LeftControl` | 快捷键 | 本机 | 对准目标后打开物品栏，按修饰键加鼠标左键或右键。手柄按 LT 加 X。打开容器或拖动物品时不可用。 |
| 快捷栏使用物品修饰键<br>`HotbarModifierKey` | `LeftShift` | 按键 | 本机 | 按住后用快捷栏数字键对目标使用物品。None 恢复原版行为。 |
| 隐藏快捷栏数字<br>`HotbarHideNumbers` | 开启 | 开关 | 本机 | 只在静止且按住修饰键时显示快捷栏数字。 |

<a id="g03-23"></a>

### 装备外观

`[Inventory.Slots.Appearance]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用装备外观<br>`EnableWardrobe` | 开启 | 开关 | 服务器 | 允许玩家更换或隐藏装备外观。护甲、重量与装备效果按实际装备计算。 |
| 打开装备外观<br>`WardrobeKey` | `F11 + LeftShift` | 快捷键 | 本机 | 打开或关闭装备外观窗口。 |

<a id="g03-24"></a>

### 额外槽位 - 通用

`[Inventory.Slots.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 修正额外行的容器位置<br>`FixContainerPositionForExtraRows` | 开启 | 开关 | 本机 | 若存在额外物品栏行，则下移容器。<br>若有其他模组重新定位容器网格元素，请禁用此项。 |
| 禁止对快捷栏物品执行全部堆叠<br>`PreventStackAllOfHotbarItems` | 开启 | 开关 | 服务器 | 使用“全部堆叠”功能时，禁止将快捷栏槽位（1-8）中的物品放入容器。 |
| 禁止物品在额外槽中自动拾取<br>`PreventItemsAutoPickupInExtraSlots` | 关闭 | 开关 | 服务器 | 额外槽是否用于物品自动拾取。若启用——地面上的物品不会被放入额外槽。<br>这不会阻止同类物品的自动堆叠。 |

<a id="g03-25"></a>

### 额外槽位

`[Inventory.Slots]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 快捷槽数量<br>`AmountOfQuickSlots` | `3` | 0～6 | 服务器 | 应添加的快捷槽数量。 |
| 额外饰品槽数量<br>`AmountOfExtraUtilitySlots` | `2` | 0～4 | 服务器 | 应添加的额外饰品槽数量。 |
| 额外物品栏行数<br>`AmountOfExtraInventoryRows` | `0` | -3～5 | 服务器 | 应从常规物品栏添加或移除的行数。 |
| 启用弹药槽<br>`EnableAmmoSlots` | 开启 | 开关 | 服务器 | 启用 3 个弹药槽。 |
| 启用食物槽<br>`EnableFoodSlots` | 开启 | 开关 | 服务器 | 启用 3 个食物槽。 |
| 启用杂项槽<br>`EnableMiscSlots` | 开启 | 开关 | 服务器 | 为战利品、钱币、鱼、杂物、钥匙与任务物品启用最多 2 个槽位。<br>食物槽提供 1 个，弹药槽提供 1 个。<br>食物槽与弹药槽都关闭时不会有杂物槽。<br>没有快捷槽时也不会有杂物槽。 |
| 槽位备份已启用<br>`SlotsBackupEnabled` | 开启 | 开关 | 服务器 | 角色存档时备份额外槽位里的物品。<br>只保留最新的快照。每次新备份都会替换上一份快照和所有没处理完的记录。<br>装了 ExtraSlots 再加载该角色时，可以从这份快照找回丢失的额外槽位物品。 |
| 按进度解锁槽位<br>`SlotsProgressionEnabled` | 关闭 | 开关 | 服务器 | 开启后按世界进度和角色已发现的物品解锁槽位。关闭时立即开放所有已启用的槽位。 |
| 物品栏行数进程已启用<br>`InventoryRowsProgressionEnabled` | 关闭 | 开关 | 服务器 | 启用物品栏行数获取进程。 |
| 独立饰品<br>`UniqueUtilityItems` | `BeltStrength:BeltYmir_TW:InfusedBeltStrength` | 文本 | 服务器 | 逗号分隔的列表，每项是用 ":" 分隔的一组物品，组内物品不能同时装备。<br>若只想让某一件物品独占装备，直接写它的名字、不加 ":" 即可。<br>支持预制体名（如 BeltStrength）与物品名（如 $item_beltstrength）。 |
| 使用单一快捷栏物品<br>`UseSingleHotbarItem` | 开启 | 开关 | 服务器 | 启用——只使用第一个槽位中的物品，按槽位优先级（快捷 → 弹药 → 食物）。<br>禁用——所有同快捷键的物品会一起使用。 |
| 显示额外饰品<br>`ShowExtraUtilityItems` | 开启 | 开关 | 服务器 | 在玩家模型上显示额外饰品。 |
| 启用常规装备槽<br>`EnableRegularEquipmentSlots` | 开启 | 开关 | 服务器 | 启用防具、辅助装备和饰品共六个常规装备槽。关闭后，这些槽内的物品会在空间足够时移入普通物品栏。自定义装备槽不受影响。 |
| 自定义槽位物品可使用常规装备槽<br>`CustomSlotItemsCanUseRegularEquipmentSlots` | 关闭 | 开关 | 服务器 | 启用时，匹配自定义槽的物品会先尝试自定义槽，再退回原版可用的装备槽。<br>禁用时，这类物品只会放进自定义槽，除非它记录过有效的原槽位。 |

<a id="g03-26"></a>

### 额外槽位 - 拾取墓碑时自动装备

`[Inventory.Slots.AutoEquipOnTombstonePickup]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 装备所有装备槽<br>`EquipAllEquipmentSlots` | 关闭 | 开关 | 服务器 | 若墓碑被整体成功拾取，则自动装备装备槽中的物品。 |
| 装备可增加负重的物品<br>`EquipItemsIncreasingCarryWeight` | 开启 | 开关 | 服务器 | 完整取回墓碑后，自动装备装备槽中提升负重上限的物品（如梅金吉奧德腰带）。<br>这些物品不受黑白名单影响。 |
| 手动全部拾取后应用<br>`ApplyAfterManualTakeAll` | 关闭 | 开关 | 服务器 | 在已开启的墓碑上使用“全部拾取”按钮后，应用墓碑自动装备设置。 |
| 装备先前的武器与盾牌<br>`EquipPreviousWeaponAndShield` | 关闭 | 开关 | 服务器 | 自动装备死亡时所装备的武器与盾牌。<br>这些物品不受黑名单与白名单影响。 |
| 物品白名单<br>`ItemsWhiteList` | 空文本 | 文本 | 服务器 | 若此列表已填写——仅这些物品会被自动装备。可使用预制体名称（如 BeltStrength）与物品名称（如 $item_beltstrength）。 |
| 物品黑名单<br>`ItemsBlackList` | 空文本 | 文本 | 服务器 | 此列表中的物品不会被自动装备。可使用预制体名称（如 BeltStrength）与物品名称（如 $item_beltstrength）。 |
| 始终装备的物品列表<br>`ItemsListToAlwaysEquip` | 空文本 | 文本 | 服务器 | 此列表中的物品始终会被自动装备。可使用预制体名称（如 BeltStrength）与物品名称（如 $item_beltstrength）。 |

<a id="g03-27"></a>

### 额外槽位 - 死亡调整

`[Inventory.Slots.DeathTweaks]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 在装备槽保留物品<br>`KeepItemsAtEquipmentSlots` | 关闭 | 开关 | 服务器 | 死亡后在装备槽保留物品。 |
| 在快捷槽保留物品<br>`KeepItemsAtQuickSlots` | 关闭 | 开关 | 服务器 | 死亡后在快捷槽保留物品。 |
| 在食物槽保留物品<br>`KeepItemsAtFoodSlots` | 关闭 | 开关 | 服务器 | 死亡后在食物槽保留物品。 |
| 在弹药槽保留物品<br>`KeepItemsAtAmmoSlots` | 关闭 | 开关 | 服务器 | 死亡后在弹药槽保留物品。 |
| 在杂项槽保留物品<br>`KeepItemsAtMiscSlots` | 关闭 | 开关 | 服务器 | 死亡后在杂项槽保留物品。 |
| 保留装备状态<br>`KeepEquippedState` | 关闭 | 开关 | 服务器 | 死亡时保留且曾装备的物品，将在复活后再次装备。 |
| 保留物品固定列表<br>`KeepItemsFixedList` | 空文本 | 文本 | 服务器 | 此列表中的物品在死亡时始终保留。可使用预制体名称（如 BeltStrength）与物品名称（如 $item_beltstrength）。 |
| 保留物品白名单<br>`KeepItemsWhiteList` | 空文本 | 文本 | 服务器 | 若此列表已填写——死亡后仅这些物品会被保留。可使用预制体名称（如 BeltStrength）与物品名称（如 $item_beltstrength）。 |
| 保留物品黑名单<br>`KeepItemsBlackList` | 空文本 | 文本 | 服务器 | 此列表中的物品在死亡后不会保留。可使用预制体名称（如 BeltStrength）与物品名称（如 $item_beltstrength）。 |

<a id="g03-28"></a>

### 额外槽位 - 物品负重倍率

`[Inventory.Slots.ItemWeightFactor]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 装备槽<br>`EquipmentSlots` | `1`<br>整合包 `0` | 0～1 | 服务器 | 装备槽中物品的负重倍率。 |
| 快捷槽<br>`QuickSlots` | `1` | 0～1 | 服务器 | 快捷槽中物品的负重倍率。 |
| 食物槽<br>`FoodSlots` | `1`<br>整合包 `0` | 0～1 | 服务器 | 食物槽中物品的负重倍率。 |
| 弹药槽<br>`AmmoSlots` | `1`<br>整合包 `0` | 0～1 | 服务器 | 弹药槽中物品的负重倍率。 |
| 杂项槽<br>`MiscSlots` | `1` | 0～1 | 服务器 | 杂项槽中物品的负重倍率。 |

<a id="g03-29"></a>

### 额外槽位 - 轻量化槽位

`[Inventory.Slots.LightenedSlots]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 首行索引<br>`FirstRowIndex` | `-2` | -9～9 | 服务器 | 决定哪些物品栏行会应用减重效果。<br>值 &lt; 0：受影响的底部行数；默认值 -2 表示作用于最后 2 行。<br>值 = 0：关闭该功能。<br>值 &gt; 0：第一个受影响行的序号（含该行）。 |
| 负重倍率，物品负重将乘以此值。<br>`WeightFactorItemWeightWillBeMultipliedByThisValue` | `0.5` | 0～1 | 服务器 | 轻量化槽位中物品的负重倍率。 |
| 仅额外行<br>`OnlyExtraRows` | 关闭 | 开关 | 服务器 | 设置是否仅影响原生物品栏行之后由 ExtraSlots 添加的行。 |
| 进度 - 玩家标记<br>`ProgressionPlayerKey` | `GP_Yagluth` | 文本 | 服务器 | 以逗号分隔的玩家专属标记列表。<br>轻量化槽位仅在任一标记生效或列表未设置时激活。 |
| 进度 - 物品<br>`ProgressionItem` | `YagluthDrop` | 文本 | 服务器 | 以逗号分隔的物品列表。<br>轻量化槽位仅在任意物品已被发现或列表未设置时激活。 |
| 显示提示图像<br>`ShowHintImage` | 开启 | 开关 | 本机 | 显示槽位背景提示图像。 |
| 显示帮助提示框<br>`ShowHelpTooltip` | 开启 | 开关 | 本机 | 显示含槽位信息的提示框。 |

<a id="g03-30"></a>

### 额外槽位 - 快捷键

`[Inventory.Slots.Hotkeys]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 快捷槽 1<br>`Quickslot1` | `Z + LeftAlt` | 快捷键 | 本机 | 使用配置管理器设置快捷键。 |
| 快捷槽 2<br>`Quickslot2` | `X + LeftAlt` | 快捷键 | 本机 | 使用配置管理器设置快捷键。 |
| 快捷槽 3<br>`Quickslot3` | `C + LeftAlt` | 快捷键 | 本机 | 使用配置管理器设置快捷键。 |
| 快捷槽 4<br>`Quickslot4` | `V + LeftAlt` | 快捷键 | 本机 | 使用配置管理器设置快捷键。 |
| 快捷槽 5<br>`Quickslot5` | `Q + LeftAlt` | 快捷键 | 本机 | 使用配置管理器设置快捷键。 |
| 快捷槽 6<br>`Quickslot6` | `R + LeftAlt` | 快捷键 | 本机 | 使用配置管理器设置快捷键。 |
| 快捷槽 1 文本<br>`Quickslot1Text` | `Alt + Z` | 文本 | 本机 | 快捷键 1 显示文本。留空则使用快捷键本身。 |
| 快捷槽 2 文本<br>`Quickslot2Text` | `Alt + X` | 文本 | 本机 | 快捷键 2 显示文本。留空则使用快捷键本身。 |
| 快捷槽 3 文本<br>`Quickslot3Text` | `Alt + C` | 文本 | 本机 | 快捷键 3 显示文本。留空则使用快捷键本身。 |
| 快捷槽 4 文本<br>`Quickslot4Text` | `Alt + V` | 文本 | 本机 | 快捷键 4 显示文本。留空则使用快捷键本身。 |
| 快捷槽 5 文本<br>`Quickslot5Text` | `Alt + Q` | 文本 | 本机 | 快捷键 5 显示文本。留空则使用快捷键本身。 |
| 快捷槽 6 文本<br>`Quickslot6Text` | `Alt + R` | 文本 | 本机 | 快捷键 6 显示文本。留空则使用快捷键本身。 |
| 弹药 1<br>`Ammo1` | `Alpha1 + LeftAlt` | 快捷键 | 本机 | 使用配置管理器设置快捷键。 |
| 弹药 2<br>`Ammo2` | `Alpha2 + LeftAlt` | 快捷键 | 本机 | 使用配置管理器设置快捷键。 |
| 弹药 3<br>`Ammo3` | `Alpha3 + LeftAlt` | 快捷键 | 本机 | 使用配置管理器设置快捷键。 |
| 弹药 1 文本<br>`Ammo1Text` | `Alt + 1` | 文本 | 本机 | 快捷键 1 显示文本。留空则使用快捷键本身。 |
| 弹药 2 文本<br>`Ammo2Text` | `Alt + 2` | 文本 | 本机 | 快捷键 2 显示文本。留空则使用快捷键本身。 |
| 弹药 3 文本<br>`Ammo3Text` | `Alt + 3` | 文本 | 本机 | 快捷键 3 显示文本。留空则使用快捷键本身。 |
| 食物 1<br>`Food1` | `Q + LeftAlt` | 快捷键 | 本机 | 使用配置管理器设置快捷键。 |
| 食物 2<br>`Food2` | `E + LeftAlt` | 快捷键 | 本机 | 使用配置管理器设置快捷键。 |
| 食物 3<br>`Food3` | `R + LeftAlt` | 快捷键 | 本机 | 使用配置管理器设置快捷键。 |
| 食物 1 文本<br>`Food1Text` | `Alt + Q` | 文本 | 本机 | 快捷键 1 显示文本。留空则使用快捷键本身。 |
| 食物 2 文本<br>`Food2Text` | `Alt + E` | 文本 | 本机 | 快捷键 2 显示文本。留空则使用快捷键本身。 |
| 食物 3 文本<br>`Food3Text` | `Alt + R` | 文本 | 本机 | 快捷键 3 显示文本。留空则使用快捷键本身。 |

<a id="g03-31"></a>

### 额外槽位 - 面板 - 原版快捷栏

`[Inventory.Slots.Panels.VanillaHotbar]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 切换物品栏行<br>`SwitchInventoryRows` | 关闭 | 开关 | 服务器 | 允许用键盘和鼠标在普通物品栏的各行之间切换。 |
| 用手柄切换物品栏行<br>`SwitchInventoryRowsWithGamepad` | 关闭 | 开关 | 服务器 | 按住手柄的辅助动作键，再按方向键左或右，即可循环切换普通物品栏的各行。松开后保留所选行。此功能独立于键鼠切换，并占用原本用于缩放小地图的快捷键。 |
| 切换模式<br>`SwitchMode` | 按住 `Hold` | 按住 `Hold`<br>保持 `Persistent` | 本机 | 键鼠切换模式。按住：仅在按住修饰键时显示另一行。保持：显示快捷键或修饰键加鼠标滚轮选中的那一行。 |
| 切换修饰键<br>`ModifierShortcut` | `LeftAlt` | 快捷键 | 本机 | 在按住模式下，按住此键可显示备用行。在保持模式下，按住此键并滚动鼠标滚轮可选行。 |
| 按住模式显示行<br>`HoldModeRow` | `2` | 整数 | 本机 | 按住修饰键时显示的行。1 为第一行，2 为第二行，-1 为最后一行普通物品栏，-2 为倒数第二行，0 也使用第一行。只可选择普通物品栏的行。 |
| 用鼠标滚轮切换行<br>`SwitchRowsWithMouseWheel` | 开启 | 开关 | 本机 | 仅在保持模式下生效。按住修饰键并滚动鼠标滚轮即可选行，选行期间滚轮不会缩放镜头。 |
| 上一行快捷键<br>`PreviousRowShortcut` | `PageUp` | 快捷键 | 本机 | 仅在保持模式下生效。显示普通物品栏的上一行，从第一行继续切换会回到最后一行。 |
| 下一行快捷键<br>`NextRowShortcut` | `PageDown` | 快捷键 | 本机 | 仅在保持模式下生效。显示普通物品栏的下一行，从最后一行继续切换会回到第一行。 |

<a id="g03-32"></a>

### 额外槽位 - 面板 - 装备槽

`[Inventory.Slots.Panels.EquipmentSlots]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 常规装备槽顺序<br>`RegularEquipmentSlotsOrder` | `Helmet,Chest,Legs,Shoulder,Utility,Trinket` | 文本 | 服务器 | 以逗号分隔的列表，定义原版装备槽的顺序。 |
| 装备槽对齐。<br>`EquipmentSlotsAlignment` | 顶端靠左 `VerticalTopHorizontalLeft` | 顶端靠左 `VerticalTopHorizontalLeft`<br>顶端居中 `VerticalTopHorizontalMiddle`<br>中部靠左 `VerticalMiddleHorizontalLeft` | 本机 | 装备槽对齐。 |
| 偏差<br>`Offset` | `(0, 0)` | 二维坐标 | 本机 | 相对于物品栏右上角的偏差（含侧边元素）。 |
| 吸附<br>`Sticky` | 开启 | 开关 | 本机 | 拖拽时将装备面板吸附到其默认附着点或附近的物品栏界面面板。 |
| 吸附距离<br>`StickyDistance` | `20` | 0～100 | 本机 | 装备面板吸附到附近兼容界面边缘的最大距离。 |
| 快捷槽居中对齐<br>`QuickSlotsAlignmentMiddle` | 关闭 | 开关 | 本机 | 将快捷槽置于装备槽下方居中位置。 |
| 显示帮助提示框<br>`ShowHelpTooltip` | 开启 | 开关 | 本机 | 显示含槽位信息的提示框。 |
| 手柄提示框偏差<br>`GamepadTooltipOffset` | `(0, 0)` | 二维坐标 | 本机 | 相对于物品栏右上角提示框原始位置的偏差（含侧边元素）。 |
| 禁止全部堆叠<br>`PreventStackAll` | 开启 | 开关 | 服务器 | 使用“全部堆叠”功能时，禁止将装备槽中的物品放入容器。 |
| 始终允许拖拽<br>`AlwaysAllowDragging` | 关闭 | 开关 | 本机 | 允许在不按住拖拽按键的情况下拖动装备面板。 |
| 拖拽按键<br>`DragKey` | `LeftAlt` | 快捷键 | 本机 | 拖动装备面板时按住此按键。 |

<a id="g03-33"></a>

### 额外槽位 - 面板 - 物品指示器

`[Inventory.Slots.Panels.ItemIndicators]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 淡出排队装备指示器<br>`FadeQueuedEquipIndicator` | 开启 | 开关 | 本机 | 物品装备过程中，将黄色排队指示器由不透明渐变为透明。 |

<a id="g03-34"></a>

### 额外槽位 - 面板 - 杂项槽

`[Inventory.Slots.Panels.MiscSlots]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 显示标签<br>`ShowLabel` | 关闭 | 开关 | 本机 | 显示槽位标签。 |
| 显示提示图像<br>`ShowHintImage` | 开启 | 开关 | 本机 | 显示槽位背景提示图像。 |
| 显示帮助提示框<br>`ShowHelpTooltip` | 开启 | 开关 | 本机 | 显示含槽位信息的提示框。 |
| 堆叠数量颜色<br>`StackSizeColor` | `#00000000` | 颜色 RGBA | 本机 | 堆叠数量标签的颜色。 |
| 禁止全部堆叠<br>`PreventStackAll` | 开启 | 开关 | 服务器 | 使用“全部堆叠”功能时，禁止将杂项槽中的物品放入容器。 |
| 自定义物品列表<br>`CustomItemList` | `AncientSeed,WitheredBone,BellFragment,DvergrKeyFragment` | 文本 | 服务器 | 逗号分隔的列表，其中的物品会被当作杂物物品。<br>支持预制体名（如 BeltStrength）与物品名（如 $item_beltstrength）。 |
| 自定义物品黑名单<br>`CustomItemBlackList` | 空文本 | 文本 | 服务器 | 逗号分隔的列表，其中的物品不会被当作杂物物品。<br>支持预制体名（如 BeltStrength）与物品名（如 $item_beltstrength）。 |

<a id="g03-35"></a>

### 额外槽位 - 面板 - 快捷槽

`[Inventory.Slots.Panels.QuickSlots]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 服务器 | 启用快捷槽的快捷栏、按键和轮盘操作。 |
| 隐藏快捷栏<br>`HideHotbar` | 关闭 | 开关 | 本机 | 隐藏快捷栏位快捷栏但不禁用其热键。保持“启用”开启以使用热键。物品栏位仍可见；隐藏的快捷栏不会计入手柄快捷栏导航。 |
| 偏差<br>`Offset` | `(230, 156)` | 二维坐标 | 本机 | 快捷槽快捷栏面板在屏幕上的位置。 |
| 偏差锚点<br>`OffsetAnchor` | 左下 `BottomLeft` | 左上 `TopLeft`<br>顶部 `Top`<br>右上 `TopRight`<br>右侧 `Right`<br>右下 `BottomRight`<br>底部 `Bottom`<br>左下 `BottomLeft`<br>左侧 `Left`<br>居中 `Middle` | 本机 | 快捷槽快捷栏面板的锚点。 |
| 大小<br>`Scale` | `1` | 数值 | 本机 | 相对大小。 |
| 始终显示空槽<br>`AlwaysShowEmptySlots` | 关闭 | 开关 | 本机 | 即使为空，也始终显示当前可用的所有快捷栏槽位。 |
| 显示标签<br>`ShowLabel` | 关闭 | 开关 | 本机 | 显示槽位标签。 |
| 显示提示图像<br>`ShowHintImage` | 开启 | 开关 | 本机 | 显示槽位背景提示图像。 |
| 显示帮助提示框<br>`ShowHelpTooltip` | 开启 | 开关 | 本机 | 显示含槽位信息的提示框。 |
| 隐藏快捷栏中的堆叠数量<br>`HideStackSizeInHotbar` | 关闭 | 开关 | 本机 | 隐藏堆叠数量，仅保留快捷栏中消耗品与可装备物品的当前数量。 |
| 快捷栏宽度（元素数）<br>`HotbarWidthInElements` | `6` | 1～6 | 本机 | 一行应显示的快捷槽数量。 |
| 快捷栏填充方向向上<br>`HotbarFillDirectionIsUp` | 关闭 | 开关 | 本机 | 快捷槽快捷栏将从下往上填充。 |
| 快捷栏元素间距<br>`HotbarElementSpace` | `70` | 数值 | 本机 | 快捷槽快捷栏元素大小。同时定义元素之间的间距。 |
| 提示框名称格式<br>`TooltipNameFormat` | `{0} ({1})` | 文本 | 本机 | 其中 {0} 为槽位名称，{1} 为槽位快捷键。 |
| 堆叠数量颜色<br>`StackSizeColor` | `#00000000` | 颜色 RGBA | 本机 | 堆叠数量标签的颜色。 |
| 禁止全部堆叠<br>`PreventStackAll` | 开启 | 开关 | 服务器 | 使用“全部堆叠”功能时，禁止将快捷槽中的物品放入容器。 |

<a id="g03-36"></a>

### 额外槽位 - 面板 - 弹药槽

`[Inventory.Slots.Panels.AmmoSlots]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 服务器 | 启用弹药槽的快捷栏、按键和轮盘操作。 |
| 隐藏快捷栏<br>`HideHotbar` | 关闭 | 开关 | 本机 | 隐藏弹药栏位快捷栏但不禁用其热键。保持“启用”开启以使用热键。物品栏位仍可见；隐藏的快捷栏不会计入手柄快捷栏导航。 |
| 偏差<br>`Offset` | `(230, 228)` | 二维坐标 | 本机 | 弹药槽快捷栏面板在屏幕上的位置。 |
| 偏差锚点<br>`OffsetAnchor` | 左下 `BottomLeft` | 左上 `TopLeft`<br>顶部 `Top`<br>右上 `TopRight`<br>右侧 `Right`<br>右下 `BottomRight`<br>底部 `Bottom`<br>左下 `BottomLeft`<br>左侧 `Left`<br>居中 `Middle` | 本机 | 弹药槽快捷栏面板的锚点。 |
| 大小<br>`Scale` | `1` | 数值 | 本机 | 相对大小。 |
| 始终显示空槽<br>`AlwaysShowEmptySlots` | 关闭 | 开关 | 本机 | 即使为空，也始终显示当前可用的所有弹药快捷栏槽位。 |
| 显示标签<br>`ShowLabel` | 关闭 | 开关 | 本机 | 显示槽位标签。 |
| 显示提示图像<br>`ShowHintImage` | 开启 | 开关 | 本机 | 显示槽位背景提示图像。 |
| 显示帮助提示框<br>`ShowHelpTooltip` | 开启 | 开关 | 本机 | 显示含槽位信息的提示框。 |
| 隐藏快捷栏中的堆叠数量<br>`HideStackSizeInHotbar` | 关闭 | 开关 | 本机 | 隐藏堆叠数量，仅保留快捷栏中消耗品与可装备物品的当前数量。 |
| 快捷栏宽度（元素数）<br>`HotbarWidthInElements` | `3` | 1～3 | 本机 | 一行应显示的弹药槽数量。 |
| 快捷栏填充方向向上<br>`HotbarFillDirectionIsUp` | 关闭 | 开关 | 本机 | 弹药槽快捷栏将从下往上填充。 |
| 快捷栏元素间距<br>`HotbarElementSpace` | `70` | 数值 | 本机 | 弹药槽快捷栏元素大小。同时定义元素之间的间距。 |
| 提示框名称格式<br>`TooltipNameFormat` | `{0} ({1})` | 文本 | 本机 | 其中 {0} 为槽位名称，{1} 为槽位快捷键。 |
| 堆叠数量颜色<br>`StackSizeColor` | `#00000000` | 颜色 RGBA | 本机 | 堆叠数量标签的颜色。 |
| 禁止全部堆叠<br>`PreventStackAll` | 开启 | 开关 | 服务器 | 使用“全部堆叠”功能时，禁止将弹药槽中的物品放入容器。 |
| 允许投掷物<br>`AllowThrowables` | 开启 | 开关 | 服务器 | 是否允许将炸弹与其他投掷物放入弹药槽。 |
| 自定义物品列表<br>`CustomItemList` | 空文本 | 文本 | 服务器 | 逗号分隔的列表，其中的物品会被当作弹药物品，以便放进弹药槽。<br>支持预制体名（如 BeltStrength）与物品名（如 $item_beltstrength）。 |
| 自定义物品黑名单<br>`CustomItemBlackList` | 空文本 | 文本 | 服务器 | 逗号分隔的列表，其中的物品不会被当作弹药物品，不会放进弹药槽。<br>支持预制体名（如 BeltStrength）与物品名（如 $item_beltstrength）。 |

<a id="g03-37"></a>

### 额外槽位 - 面板 - 食物槽

`[Inventory.Slots.Panels.FoodSlots]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 服务器 | 启用食物槽的快捷栏、按键和轮盘操作。 |
| 隐藏快捷栏<br>`HideHotbar` | 关闭 | 开关 | 本机 | 隐藏食物栏位快捷栏但不禁用其热键。保持“启用”开启以使用热键。物品栏位仍可见；隐藏的快捷栏不会计入手柄快捷栏导航。 |
| 偏差<br>`Offset` | `(230, 84)` | 二维坐标 | 本机 | 食物槽快捷栏面板在屏幕上的位置。 |
| 偏差锚点<br>`OffsetAnchor` | 左下 `BottomLeft` | 左上 `TopLeft`<br>顶部 `Top`<br>右上 `TopRight`<br>右侧 `Right`<br>右下 `BottomRight`<br>底部 `Bottom`<br>左下 `BottomLeft`<br>左侧 `Left`<br>居中 `Middle` | 本机 | 食物槽快捷栏面板的锚点。 |
| 大小<br>`Scale` | `1` | 数值 | 本机 | 相对大小。 |
| 始终显示空槽<br>`AlwaysShowEmptySlots` | 关闭 | 开关 | 本机 | 即使为空，也始终显示当前可用的所有食物快捷栏槽位。 |
| 显示标签<br>`ShowLabel` | 关闭 | 开关 | 本机 | 显示槽位标签。 |
| 显示提示图像<br>`ShowHintImage` | 开启 | 开关 | 本机 | 显示槽位背景提示图像。 |
| 显示帮助提示框<br>`ShowHelpTooltip` | 开启 | 开关 | 本机 | 显示含槽位信息的提示框。 |
| 隐藏快捷栏中的堆叠数量<br>`HideStackSizeInHotbar` | 关闭 | 开关 | 本机 | 隐藏堆叠数量，仅保留快捷栏中消耗品与可装备物品的当前数量。 |
| 快捷栏宽度（元素数）<br>`HotbarWidthInElements` | `3` | 1～3 | 本机 | 一行应显示的食物槽数量。 |
| 快捷栏填充方向向上<br>`HotbarFillDirectionIsUp` | 关闭 | 开关 | 本机 | 食物槽快捷栏将从下往上填充。 |
| 快捷栏元素间距<br>`HotbarElementSpace` | `70` | 数值 | 本机 | 食物槽快捷栏元素大小。同时定义元素之间的间距。 |
| 提示框名称格式<br>`TooltipNameFormat` | `{0} ({1})` | 文本 | 本机 | 其中 {0} 为槽位名称，{1} 为槽位快捷键。 |
| 堆叠数量颜色<br>`StackSizeColor` | `#00000000` | 颜色 RGBA | 本机 | 堆叠数量标签的颜色。 |
| 禁止全部堆叠<br>`PreventStackAll` | 开启 | 开关 | 服务器 | 使用“全部堆叠”功能时，禁止将食物槽中的物品放入容器。 |
| 自定义物品列表<br>`CustomItemList` | 空文本 | 文本 | 服务器 | 以逗号分隔的、视为食物以放入食物栏位的物品列表<br>支持预制件名（如 BeltStrength）和物品名（如 $item_beltstrength）。 |
| 自定义物品黑名单<br>`CustomItemBlackList` | 空文本 | 文本 | 服务器 | 以逗号分隔的、不应视为食物以放入食物栏位的物品列表<br>支持预制件名（如 BeltStrength）和物品名（如 $item_beltstrength）。 |

<a id="g03-38"></a>

### 额外槽位 - 面板 - 装备槽 - 标签样式

`[Inventory.Slots.Panels.EquipmentSlots.LabelStyle]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 水平对齐<br>`HorizontalAlignment` | 左侧 `Left` | 左侧 `Left`<br>居中 `Center`<br>右侧 `Right`<br>两端对齐 `Justified`<br>分散对齐 `Flush`<br>几何居中 `Geometry` | 本机 | 装备槽标签中文本组件的水平对齐。 |
| 文本换行模式<br>`TextWrappingMode` | 普通 `Normal` | 不换行 `NoWrap`<br>普通 `Normal`<br>保留空白 `PreserveWhitespace`<br>保留空白且不换行 `PreserveWhitespaceNoWrap` | 本机 | 槽位标签中文本组件的大小。 |
| 边距<br>`Margin` | `(5.00, 0.00, 5.00, 0.00)` | 四个分量 | 本机 | 边距：左 上 右 下。 |
| 字体大小<br>`FontSize` | `(10, 14)` | 二维坐标 | 本机 | 槽位标签中文本的最小与最大大小。 |
| 字体颜色<br>`FontColor` | `#98D0FFFF` | 颜色 RGBA | 本机 | 槽位标签中的文本颜色。 |

<a id="g03-39"></a>

### 额外槽位 - 面板 - 快捷槽 - 标签样式

`[Inventory.Slots.Panels.QuickSlots.LabelStyle]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 水平对齐<br>`HorizontalAlignment` | 左侧 `Left` | 左侧 `Left`<br>居中 `Center`<br>右侧 `Right`<br>两端对齐 `Justified`<br>分散对齐 `Flush`<br>几何居中 `Geometry` | 本机 | 槽位标签中文本组件的水平对齐。 |
| 文本换行模式<br>`TextWrappingMode` | 普通 `Normal` | 不换行 `NoWrap`<br>普通 `Normal`<br>保留空白 `PreserveWhitespace`<br>保留空白且不换行 `PreserveWhitespaceNoWrap` | 本机 | 槽位标签中文本组件的大小。 |
| 边距<br>`Margin` | `(3.00, 0.00, 3.00, 0.00)` | 四个分量 | 本机 | 边距：左 上 右 下。 |
| 字体大小<br>`FontSize` | `(10, 14)` | 二维坐标 | 本机 | 槽位标签中文本的最小与最大大小。 |
| 字体颜色<br>`FontColor` | `#98D0FFFF` | 颜色 RGBA | 本机 | 槽位标签中的文本颜色。 |

<a id="g03-40"></a>

### 额外槽位 - 面板 - 弹药槽 - 标签样式

`[Inventory.Slots.Panels.AmmoSlots.LabelStyle]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 水平对齐<br>`HorizontalAlignment` | 左侧 `Left` | 左侧 `Left`<br>居中 `Center`<br>右侧 `Right`<br>两端对齐 `Justified`<br>分散对齐 `Flush`<br>几何居中 `Geometry` | 本机 | 槽位标签中文本组件的水平对齐。 |
| 文本换行模式<br>`TextWrappingMode` | 普通 `Normal` | 不换行 `NoWrap`<br>普通 `Normal`<br>保留空白 `PreserveWhitespace`<br>保留空白且不换行 `PreserveWhitespaceNoWrap` | 本机 | 槽位标签中文本组件的大小。 |
| 边距<br>`Margin` | `(3.00, 0.00, 3.00, 0.00)` | 四个分量 | 本机 | 边距：左 上 右 下。 |
| 字体大小<br>`FontSize` | `(10, 14)` | 二维坐标 | 本机 | 槽位标签中文本的最小与最大大小。 |
| 字体颜色<br>`FontColor` | `#98D0FFFF` | 颜色 RGBA | 本机 | 槽位标签中的文本颜色。 |

<a id="g03-41"></a>

### 额外槽位 - 进度 - 全局标记

`[Inventory.Slots.Progression.GlobalKeys]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 快捷槽 1<br>`Quickslot1` | `defeated_gdking` | 文本 | 服务器 | 以逗号分隔的全局标记与玩家专属标记列表。仅当任一标记生效或列表未设置时，槽位才会激活。 |
| 快捷槽 2<br>`Quickslot2` | `defeated_gdking` | 文本 | 服务器 | 以逗号分隔的全局标记与玩家专属标记列表。仅当任一标记生效或列表未设置时，槽位才会激活。 |
| 快捷槽 3<br>`Quickslot3` | `defeated_bonemass` | 文本 | 服务器 | 以逗号分隔的全局标记与玩家专属标记列表。仅当任一标记生效或列表未设置时，槽位才会激活。 |
| 快捷槽 4<br>`Quickslot4` | `defeated_dragon` | 文本 | 服务器 | 以逗号分隔的全局标记与玩家专属标记列表。仅当任一标记生效或列表未设置时，槽位才会激活。 |
| 快捷槽 5<br>`Quickslot5` | `defeated_goblinking` | 文本 | 服务器 | 以逗号分隔的全局标记与玩家专属标记列表。仅当任一标记生效或列表未设置时，槽位才会激活。 |
| 快捷槽 6<br>`Quickslot6` | `defeated_queen` | 文本 | 服务器 | 以逗号分隔的全局标记与玩家专属标记列表。仅当任一标记生效或列表未设置时，槽位才会激活。 |
| 弹药槽<br>`AmmoSlots` | 空文本 | 文本 | 服务器 | 以逗号分隔的全局标记与玩家专属标记列表。仅当任一标记生效或列表未设置时，槽位才会激活。 |
| 食物槽<br>`FoodSlots` | 空文本 | 文本 | 服务器 | 以逗号分隔的全局标记与玩家专属标记列表。仅当任一标记生效或列表未设置时，槽位才会激活。 |
| 杂项槽<br>`MiscSlots` | 空文本 | 文本 | 服务器 | 以逗号分隔的全局标记与玩家专属标记列表。仅当任一标记生效或列表未设置时，槽位才会激活。 |
| 额外饰品槽 1<br>`ExtraUtilitySlot1` | `defeated_bonemass` | 文本 | 服务器 | 以逗号分隔的全局标记与玩家专属标记列表。仅当任一标记生效或列表未设置时，槽位才会激活。 |
| 额外饰品槽 2<br>`ExtraUtilitySlot2` | `defeated_goblinking` | 文本 | 服务器 | 以逗号分隔的全局标记与玩家专属标记列表。仅当任一标记生效或列表未设置时，槽位才会激活。 |
| 额外饰品槽 3<br>`ExtraUtilitySlot3` | `defeated_queen` | 文本 | 服务器 | 以逗号分隔的全局标记与玩家专属标记列表。仅当任一标记生效或列表未设置时，槽位才会激活。 |
| 额外饰品槽 4<br>`ExtraUtilitySlot4` | `defeated_queen` | 文本 | 服务器 | 以逗号分隔的全局标记与玩家专属标记列表。仅当任一标记生效或列表未设置时，槽位才会激活。 |

<a id="g03-42"></a>

### 额外槽位 - 进度 - 探索

`[Inventory.Slots.Progression.Discovery]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 弹药槽<br>`AmmoSlots` | 开启 | 开关 | 服务器 | 获得首个弹药物品后弹药槽将激活。 |
| 饰品槽<br>`UtilitySlots` | 开启 | 开关 | 服务器 | 在获得第一件饰品后解锁饰品槽。 |
| 食物槽<br>`FoodSlots` | 开启 | 开关 | 服务器 | 获得首个食物物品后食物槽将激活。 |
| 装备槽<br>`EquipmentSlots` | 开启 | 开关 | 服务器 | 获得首个物品后对应的装备槽将激活。 |

<a id="g03-43"></a>

### 额外槽位 - 进度 - 物品

`[Inventory.Slots.Progression.Items]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 额外饰品槽 1<br>`ExtraUtilitySlot1` | `Wishbone` | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，槽位才会激活。 |
| 额外饰品槽 2<br>`ExtraUtilitySlot2` | `Demister,GoldRubyRing,SilverRing` | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，槽位才会激活。 |
| 额外饰品槽 3<br>`ExtraUtilitySlot3` | 空文本 | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，槽位才会激活。 |
| 额外饰品槽 4<br>`ExtraUtilitySlot4` | 空文本 | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，槽位才会激活。 |
| 快捷槽 1<br>`Quickslot1` | `CryptKey` | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，槽位才会激活。 |
| 快捷槽 2<br>`Quickslot2` | `CryptKey` | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，槽位才会激活。 |
| 快捷槽 3<br>`Quickslot3` | `Wishbone` | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，槽位才会激活。 |
| 快捷槽 4<br>`Quickslot4` | 空文本 | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，槽位才会激活。 |
| 快捷槽 5<br>`Quickslot5` | 空文本 | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，槽位才会激活。 |
| 快捷槽 6<br>`Quickslot6` | 空文本 | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，槽位才会激活。 |

<a id="g03-44"></a>

### 额外槽位 - 进度 - 物品栏 - 玩家标记

`[Inventory.Slots.Progression.Inventory.PlayerKeys]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 额外行 1<br>`ExtraRow1` | `GP_Bonemass` | 文本 | 服务器 | 以逗号分隔的玩家专属标记列表。仅当任一标记生效或列表未设置时，额外物品栏行才会激活。 |
| 额外行 2<br>`ExtraRow2` | `GP_Moder` | 文本 | 服务器 | 以逗号分隔的玩家专属标记列表。仅当任一标记生效或列表未设置时，额外物品栏行才会激活。 |
| 额外行 3<br>`ExtraRow3` | `GP_Yagluth` | 文本 | 服务器 | 以逗号分隔的玩家专属标记列表。仅当任一标记生效或列表未设置时，额外物品栏行才会激活。 |
| 额外行 4<br>`ExtraRow4` | `GP_Queen` | 文本 | 服务器 | 以逗号分隔的玩家专属标记列表。仅当任一标记生效或列表未设置时，额外物品栏行才会激活。 |
| 额外行 5<br>`ExtraRow5` | `GP_Fader` | 文本 | 服务器 | 以逗号分隔的玩家专属标记列表。仅当任一标记生效或列表未设置时，额外物品栏行才会激活。 |
| 常规行 2<br>`RegularRow2` | 空文本 | 文本 | 服务器 | 以逗号分隔的玩家专属标记列表。仅当任一标记生效或列表未设置时，常规物品栏行才会激活。 |
| 常规行 3<br>`RegularRow3` | `GP_Eikthyr` | 文本 | 服务器 | 以逗号分隔的玩家专属标记列表。仅当任一标记生效或列表未设置时，常规物品栏行才会激活。 |
| 常规行 4<br>`RegularRow4` | `GP_TheElder` | 文本 | 服务器 | 以逗号分隔的玩家专属标记列表。仅当任一标记生效或列表未设置时，常规物品栏行才会激活。 |

<a id="g03-45"></a>

### 额外槽位 - 进度 - 物品栏 - 物品

`[Inventory.Slots.Progression.Inventory.Items]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 额外行 1<br>`ExtraRow1` | `Wishbone` | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，额外物品栏行才会激活。 |
| 额外行 2<br>`ExtraRow2` | `DragonTear` | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，额外物品栏行才会激活。 |
| 额外行 3<br>`ExtraRow3` | `YagluthDrop` | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，额外物品栏行才会激活。 |
| 额外行 4<br>`ExtraRow4` | `QueenDrop` | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，额外物品栏行才会激活。 |
| 额外行 5<br>`ExtraRow5` | `FaderDrop` | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，额外物品栏行才会激活。 |
| 常规行 2<br>`RegularRow2` | 空文本 | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，常规物品栏行才会激活。 |
| 常规行 3<br>`RegularRow3` | `HardAntler` | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，常规物品栏行才会激活。 |
| 常规行 4<br>`RegularRow4` | `CryptKey` | 文本 | 服务器 | 以逗号分隔的物品列表。仅当任意物品已被发现或列表未设置时，常规物品栏行才会激活。 |

<a id="g03-46"></a>

### 额外槽位 - MOD 兼容性

`[Inventory.Slots.ModsCompatibility]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| EpicLoot 未装备物品透明度<br>`EpicLootUnequippedItemAlpha` | `0.2` | 数值 | 本机 | 通过使未装备的附魔物品背景更透明，让其在装备面板中更显眼。 |
| EpicLoot 献祭时排除杂项物品<br>`EpicLootExcludeMiscItemsFromSacrifice` | 开启 | 开关 | 服务器 | 当 Epic Loot 在献祭时隐藏已装备与快捷栏物品时，同时排除杂项槽中的物品。 |
| 使用 BowsBeforeHoes 箭袋时修正最佳适配箭矢查找<br>`FixBestFitArrowsFindingWhenUsingBowsBeforeHoesQuiver` | 开启 | 开关 | 服务器 | 让 BowsBeforeHoes 箭袋按物品类型和弹药类型查找并统计弹药。 |
| 禁止 Recycle_N_Reclaim 回收额外槽中的物品<br>`PreventRecycleNReclaimFromRecyclingItemsInExtraSlots` | 开启 | 开关 | 服务器 | Recycle_N_Reclaim 仅忽略快捷栏物品。使其同时忽略额外槽中的物品。 |
| 重新绑定连接面板<br>`RebindConnectPanel` | `F2` | 按键 | 本机 | 更改用于以当前数据打开连接面板的按键。 |
| 物品栏变更批处理<br>`InventoryChangedBatching` | 开启 | 开关 | 本机 | 在 ExtraSlots 物品栏变动期间，将普通的玩家 Inventory.Changed() 调用聚合为单次最终通知。若其他模组依赖中间的 Inventory.Changed 回调，可禁用此项作为兼容性诊断。ExtraSlots 明确的拓扑事务仍保持原子性。 |
| Path of Valheiman - 显示技能按钮<br>`PathOfValheimanShowSkillsButton` | 开启 | 开关 | 本机 | 安装 Path of Valheiman 后，在装备面板下方显示技能按钮。 |
| Path of Valheiman - 技能按钮偏移<br>`PathOfValheimanSkillsButtonOffset` | `(0, 0)` | 二维坐标 | 本机 | 相对技能按钮默认位置的偏移。X 为正时向右移动，Y 为正时向下移动。 |

<a id="g03-47"></a>

### 额外槽位 - 模组兼容性 - 缩减物品栏容量

`[Inventory.Slots.ModsCompatibility.ReducedInventorySize]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 侧边面板组 1<br>`SidePanelsGroup1` | `Armor` | 文本 | 本机 | 以逗号分隔的 transform 名称，应置于顶部组。 |
| 侧边面板组 2<br>`SidePanelsGroup2` | `Jewelcrafting Synergy,Trash` | 文本 | 本机 | 以逗号分隔的 transform 名称，应置于中间组。 |
| 侧边面板组 3<br>`SidePanelsGroup3` | `Weight` | 文本 | 本机 | 以逗号分隔的 transform 名称，应置于底部组。 |
| 1 行时显示的面板<br>`PanelsToShowWith1Row` | `Weight` | 文本 | 本机 | 以逗号分隔的 transform 名称，应在指定物品栏容量下显示。 |
| 2 行时显示的面板<br>`PanelsToShowWith2Rows` | `Armor,Weight` | 文本 | 本机 | 以逗号分隔的 transform 名称，应在指定物品栏容量下显示。 |
| 3 行时显示的面板<br>`PanelsToShowWith3Rows` | `Armor,Weight,Jewelcrafting Synergy,Trash` | 文本 | 本机 | 以逗号分隔的 transform 名称，应在指定物品栏容量下显示。 |

<a id="g03-49"></a>

### 冒险背包 · 本地配置

`[Inventory.Backpacks.LocalConfig]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 打开背包<br>`OpenBackpack` | `I` | 快捷键 | 本机 | 打开背包的快捷键。 |
| 快速丢弃背包<br>`QuickdropBackpack` | `Y` | 快捷键 | 本机 | 奔跑途中快速丢下背包的快捷键。 |
| 随物品栏一起打开<br>`OpenWithInventory` | 关闭 | 开关 | 本机 | 启用后，打开物品栏时背包也会一并打开。 |
| 使用制作站打开<br>`OpenWithCraftingStation` | 开启 | 开关 | 本机 | 使用制作站打开 |
| 交互悬停时打开<br>`OpenWithInteractiveHover` | 关闭 | 开关 | 本机 | 启用后，仅在鼠标悬停于已装备的背包并按快捷键时打开背包。该选项优先于「随物品栏一起打开」。 |
| 启用容器标签页<br>`EnableContainerTabs` | 开启 | 开关 | 本机 | 启用容器标签页 |
| 容器标签页手柄按键<br>`ContainerTabsGamepadButton` | `JoyRTrigger + JoyRStick` | `JoyRStick`、`JoyLStick`、`JoyTabLeft`、`JoyTabRight`、`JoyButtonY`、`JoyButtonX`、`JoyButtonA`、`JoyButtonB`、`JoyBack`、`JoyStart`、`JoyDPadUp`、`JoyDPadDown`、`JoyDPadLeft`、`JoyDPadRight`、`JoyLTrigger`、`JoyRTrigger`、`JoyLTrigger + JoyButtonY`、`JoyLTrigger + JoyTabLeft`、`JoyLTrigger + JoyTabRight`、`JoyLTrigger + JoyRStick`、`JoyLTrigger + JoyLStick`、`JoyRTrigger + JoyButtonY`、`JoyRTrigger + JoyRStick`、`JoyTabLeft + JoyTabRight`、`None` | 本机 | 容器标签页手柄按键 |
| 关闭物品栏<br>`CloseInventory` | 开启 | 开关 | 本机 | 启用后，物品栏打开时按下「打开背包」快捷键会同时关闭背包与物品栏。 |
| 外开模式<br>`OutwardMode` | 关闭 | 开关 | 服务器 | 可用快捷键迅速丢下已装备的背包，以便更快逃离危险。 |
| 替换着色器<br>`ReplaceShader` | 开启 | 开关 | 本机 | 开关材质着色器替换功能（需要重启游戏）。 |
| 启用右键快速转移物品<br>`EnableQuickRightClickItemTransfer` | 关闭 | 开关 | 服务器 | 启用后，可右键在玩家物品栏与容器之间来回移动物品。 |

<a id="g03-50"></a>

### 冒险背包 · 自动化

`[Inventory.Backpacks.AutomationLocalOnly]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 可从背包取物制作<br>`EnableCraftFromBackpack` | 开启 | 开关 | 服务器 | 启用后，制作或建造时会把装备背包中的材料纳入计算。 |
| 制作产物放入背包<br>`EnableCraftOutputToBackpack` | 开启 | 开关 | 服务器 | 启用后，若玩家背包已满，新制作的物品若有空间会放入装备背包。 |
| 材料消耗优先级<br>`MaterialConsumptionPriority` | 物品栏优先 `PlayerInventoryFirst` | 物品栏优先 `PlayerInventoryFirst`<br>背包优先 `BackpackFirst` | 服务器 | 决定制作或建造时优先从玩家背包还是装备背包调取材料。 |
| 背包内保留一件物品<br>`LeaveOneItemInBackpack` | 开启 | 开关 | 服务器 | 启用后，每种资源至少会在背包中保留一件，制作或建造时不被消耗或计入。 |
| 显示材料总数<br>`DisplayTotalIngredientCount` | 开启 | 开关 | 本机 | 启用后，制作面板中的材料需求量会显示为「已有/所需」，并计入背包内的物品。 |
| 材料数量的匹配规则<br>`IngredientCountMatchPattern` | `\d+[/(]\d+` | 文本 | 本机 | 用于识别材料数量标签是否已被其他 MOD 改写过（例如 '123/50' 或 '50(123)'）的匹配规则。一旦匹配，冒险背包就不会覆盖它。 |
| 自动存入背包<br>`EnableAutoStoreToBackpack` | 开启 | 开关 | 服务器 | 启用后，拾取或战利品中已存在于装备背包的物品会自动存入背包。 |
| 物品栏溢出至背包<br>`EnableInventoryOverflowToBackpack` | 开启 | 开关 | 服务器 | 启用后，若玩家背包已满，拾取或战利品会若有空间自动溢出到装备背包。 |

<a id="g03-51"></a>

### 背包回收

`[Crafting.Reclaim.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 返还材料署名<br>`ApplyCraftedBy` | 开启 `On` | `On` / `Off` | 服务器 | 把回收者记为返还材料的制作者，关闭后不署名。 |

`[Crafting.Reclaim.InventoryRecycle]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用背包回收<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 允许拖曳时回收物品和批量回收已标记物品。受管理员权限和排除清单限制。 |
| 仅管理员可背包回收<br>`LockToAdmin` | 开启 `On` | `On` / `Off` | 服务器 | 开房时房主、服务器管理员及单机玩家可使用。工作台和容器回收独立控制。 |
| 回收拖曳物品<br>`DiscardHotkey` | `Delete`<br>整合包 `Backspace + LeftAlt` | 快捷键 | 本机 | 拖起物品或部分堆叠后按下快捷键。没有可用配方时物品会被销毁。 |
| 返还未知配方材料<br>`ReturnUnknownResources` | 关闭 `Off` | `On` / `Off` | 服务器 | 关闭时，配方未知的物品在背包中销毁时不返还材料。 |
| 背包返还附魔材料和宝石<br>`ReturnEnchantedResources` | 开启 `On` | `On` / `Off` | 服务器 | 背包回收时返还 Epic Loot 附魔材料和 Jewelcrafting 镶嵌宝石。 |
| 背包返还比例<br>`ReturnResources` | `1` | 0～1 | 服务器 | 0 只销毁，1 返还全部材料，数量四舍五入。 |

<a id="g03-52"></a>

### 回收标记与提示

`[Crafting.Reclaim.InventoryRecycle]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 标记框颜色<br>`BorderColorTrashedItem` | `#FF0000FF` | 颜色 RGBA | 本机 | 已标记栏位的边框颜色。 |
| 提示回收标记<br>`DisplayTooltipHint` | 开启 | 开关 | 本机 | 在物品说明中标明是否会批量回收。 |
| 预览工作台回收产物<br>`ShowRecycleYieldInTooltip` | 关闭 | 开关 | 本机 | 在物品说明中显示材料数量及无法回收的原因。 |
| 标记修饰键<br>`TrashingModifierKeybind1` | `X` | 快捷键 | 本机 | 按住此键点击背包物品以标记，再次点击取消。松开清除标记。 |
| 批量回收标记物品<br>`TrashingKeybind` | `Mouse2` | 快捷键 | 本机 | 按住标记修饰键时按下此键，回收所有标记物品，无法撤销。 |
| 标记提示文字<br>`TrashedSlotTooltip` | `已标记此格，批量丢弃时将一并删除` | 文本 | 本机 | 自定义已标记栏位的提示。 |

<a id="g03-53"></a>

### 工作台回收

`[Crafting.Reclaim.Reclaiming]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 工作台与容器返还比例<br>`RecyclingRate` | `0.5` | 0～1 | 服务器 | 按制作与升级材料计算后向下取整，0.5 为返还一半。排除清单可按物品和组另设比例。 |
| 不可堆叠物品保底<br>`UnstackableItemsAlwaysReturnAtLeastOneResource` | 开启 `On` | `On` / `Off` | 服务器 | 不可堆叠物品的材料返还不足一件时至少返还一件。 |
| 检查工作台及等级<br>`RequireExactCraftingStationForRecycling` | 开启 `On` | `On` / `Off` | 服务器 | 需要匹配制作配方的工作台和足够等级。 |
| 工作台返还附魔材料和宝石<br>`ReturnEnchantedResources` | 开启 `On` | `On` / `Off` | 服务器 | 工作台或容器回收时返还 Epic Loot 附魔材料和 Jewelcrafting 宝石。 |
| 阻止零产出回收<br>`PreventZeroResourceYields` | 开启 `On` | `On` / `Off` | 服务器 | 某种材料原本有消耗却不能返还时阻止回收。 |
| 允许回收未知配方<br>`AllowRecyclingUnknownRecipes` | 关闭 `Off` | `On` / `Off` | 服务器 | 可回收尚未学会制作的物品。 |
| 撤销工作台回收<br>`UndoRecycleKeybind` | `Z + LeftControl` | 快捷键 | 本机 | 在背包中按键撤销最近一次工作台回收，必须仍有足够的返还材料。 |
| 撤销时限（秒）<br>`UndoRecycleGracePeriodSeconds` | `20` | 数值 | 服务器 | 超过该时间不能撤销。设为 0 可禁用。 |

<a id="g03-54"></a>

### 回收面板与容器

`[Crafting.Reclaim.UI]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 容器回收按钮位置<br>`ContainerButtonPosition` | `(496, -374, -1)` | 三维坐标 | 本机 | 拖动容器回收按钮也会保存位置。 |
| 启用容器回收<br>`ContainerRecyclingEnabled` | 开启 `On` | `On` / `Off` | 服务器 | 容器界面可二次确认回收全部符合条件的物品，材料放回容器。 |
| 提示回收失败原因<br>`NotifyOnSalvagingImpediments` | 开启 `On` | `On` / `Off` | 本机 | 在屏幕中央提示背包空间不足、缺少配方等原因。 |
| 启用工作台回收标签页<br>`EnableExperimentalCraftingTabUI` | 开启 `On` | `On` / `Off` | 服务器 | 在制作和升级之外增加回收标签页。 |
| 隐藏已装备物品<br>`HideRecipesForEquippedItems` | 开启 `On` | `On` / `Off` | 服务器 | 从工作台回收列表中排除已装备物品。 |
| 忽略快捷栏<br>`IgnoreItemsOnHotbar` | 开启 `On` | `On` / `Off` | 服务器 | 从工作台回收列表中排除第一行物品。 |
| 配方滚动速度倍率<br>`RecipeListScrollSpeedMultiplier` | `10` | 1～20 | 本机 | 影响制作和回收列表的滚轮速度，1 为原版。 |
| 按制作工作台过滤<br>`StationFilterEnabled` | 开启 `On` | `On` / `Off` | 服务器 | 不列出来自指定工作台的物品。 |
| 排除工作台名单<br>`StationFilterList` | `piece_cauldron` | 文本 | 服务器 | 用英文逗号分隔预制体名称，例如 piece_cauldron,forge。默认过滤烹饪锅。 |

<a id="g03-55"></a>

### 批量制作与配方

`[Crafting.Batch.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 原版列表布局<br>`VanillaLike` | 关闭 `Off` | `On` / `Off` | 本机 | 使用原版纵向列表。关闭时按下方网格大小显示配方图标。 |
| 配方网格大小<br>`GridSize` | 默认 `Default` | 默认 `Default`<br>中 `Medium`<br>大 `Large` | 本机 | 默认每页 35 个，中号 24 个，大号 15 个。仅在网格布局下生效。 |

`[Crafting.Batch.CraftingTweaks]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 重置制作数量<br>`ResetCraftingValue` | 开启 `On` | `On` / `Off` | 本机 | 切换配方或完成本轮制作时，数量重置为 1。关闭后保留上次输入的数量。 |
| 配方分页<br>`Paginator` | 开启 `On` | `On` / `Off` | 本机 | 显示分页栏和配方搜索框。可用 @ 按 MOD 查找，用 ! 按材料查找。 |
| 启用配方收藏<br>`FavortingSystem` | 开启 `On` | `On` / `Off` | 本机 | 显示星标和收藏筛选按钮。修改后退出世界重进生效。 |
| 每次增减数量<br>`IncrementalAmount` | `10` | 1～100 | 本机 | 按住批量调整键后，滚轮或加减按钮每次调整的数量。 |
| 显示最多可制作数量<br>`ShowMaxCraftAmount` | 开启 `On` | `On` / `Off` | 本机 | 在制作按钮旁显示现有材料支持的最大制作次数。 |
| 无消耗模式限制制作站<br>`LimitRecipesToStationWithNocostMode` | 关闭 `Off` | `On` / `Off` | 服务器 | 无消耗模式下，仅显示能在当前制作站制作的配方。 |
| 无消耗模式检查制作站等级<br>`RespectStationLevelWithNocostMode` | 关闭 `Off` | `On` / `Off` | 服务器 | 开启制作站限制后，隐藏当前制作站等级不足的配方。 |

`[Crafting.Batch.InputTweaks]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 数量文字颜色<br>`InputTextColor` | `#FFB75CFF` | 颜色 RGBA | 本机 | 批量制作数量输入框的文本颜色。 |

`[Crafting.Batch.Game]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 允许管理员领取配方材料<br>`AllowAdminMaterialGrant` | 开启 | 开关 | 服务器 | 无消耗模式下，房主和服务器管理员可右键领取所选材料。数量按本轮制作次数计算。 |

<a id="g03-56"></a>

### 制作时间

`[Crafting.Batch.Game]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 自定义制作时间<br>`OverrideCraftingSpeed` | 关闭 `Off` | `On` / `Off` | 服务器 | 开启后，队列中每次制作都使用下方设置的秒数。 |
| 每次制作时间（秒）<br>`CraftingSpeed` | `2` | 0～3600 | 服务器 | 需要开启自定义制作时间。数值越小，制作越快。 |

<a id="g03-57"></a>

### 制作与追踪快捷键

`[Crafting.Batch.Keys]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 移除追踪修饰键<br>`ShowMinusButton` | `LeftControl` | 快捷键 | 本机 | 按住后点击配方图标，将它从材料追踪列表中移除。 |
| 切换追踪面板<br>`ToggleRecipeUI` | `PageUp + LeftShift` | 快捷键 | 本机 | 显示或隐藏配方材料追踪面板。 |
| 最大数量修饰键<br>`MaxCraftModifier` | `LeftControl` | 快捷键 | 本机 | 按住并向上滚动或点加号调到可制作上限，反向调到 1。 |
| 批量调整修饰键<br>`IncrementalModifier` | `LeftShift` | 快捷键 | 本机 | 按住后，滚轮或加减按钮按设定步长调整制作数量。 |
| 切换配方收藏筛选<br>`FavoriteToggle` | `F` | 快捷键 | 本机 | 在制作界面切换显示全部或仅显示收藏的配方。 |

<a id="g03-58"></a>

### 物品配方图鉴

`[Crafting.Encyclopedia]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用物品配方图鉴<br>`Enabled` | 关闭 | 开关 | 本机 | 在物品栏中查看物品、建筑部件和生物的获取方式及用途。默认关闭，单机和联机均由每位玩家独立开关。 |
| 使用物品黑名单<br>`UseItemBlacklist` | 开启 | 开关 | 服务器 | 隐藏当前游戏中未使用的物品和效果，例如开发测试对象及正常无法取得的内容。占位物品仍会显示。名单由作者手动维护。 |
| 只显示已知<br>`ShowOnlyKnown` | 关闭 | 开关 | 本机 | 隐藏尚未发现的物品和配方。 |
| 强制只显示已知<br>`ForceShowOnlyKnown` | 关闭 | 开关 | 服务器 | 强制隐藏尚未发现的物品和配方。开启后会覆盖「只显示已知」的个人设置，并与服务器同步。 |
| 显示最近物品<br>`ShowRecentItems` | 开启 | 开关 | 本机 | 在图鉴界面显示最近查看过的物品列表。 |
| 反转滚动<br>`InvertScroll` | 关闭 | 开关 | 本机 | 反转滚轮翻页方向。 |
| 统一滚动<br>`NormalizeScroll` | 开启 | 开关 | 本机 | 限制滚轮的翻页速度。即使同一帧内滚动多格，也只翻一页。是否需要启用取决于鼠标。 |
| 打开界面热键<br>`OpenUIHotkey` | `H + LeftAlt` | 快捷键 | 本机 | 打开或关闭图鉴界面的快捷键。仅在关闭「附着到制作界面」时生效。 |
| 查看配方热键<br>`ViewRecipeHotkey` | `R` | 快捷键 | 本机 | 光标悬停在物品上时快速查看配方。在物品栏中也可使用。 |
| 物品作弊鼠标键<br>`ItemCheatMouseButton` | 右键 `Right` | 左键 `Left`<br>右键 `Right`<br>中键 `Middle`<br>无 `None` | 本机 | 用指定鼠标键生成物品。需要启用作弊，且限于单人游戏、服务器管理员或启用了「无建造消耗」或「无制作消耗」世界设置的情况。 |
| 移除最近物品鼠标键<br>`RemoveRecentItemMouseButton` | 中键 `Middle` | 左键 `Left`<br>右键 `Right`<br>中键 `Middle`<br>无 `None` | 本机 | 用指定鼠标键从最近查看列表中移除物品。 |
| 前进热键<br>`GoForwardHotkey` | `RightArrow` | 快捷键 | 本机 | 在浏览记录中前往下一页的快捷键。 |
| 后退热键<br>`GoBackHotkey` | `LeftArrow` | 快捷键 | 本机 | 在浏览记录中返回上一页的快捷键。 |
| 物品横向排列<br>`ItemsHorizontal` | `12` | 1～25 | 本机 | 横向显示的物品数量，决定界面宽度。仅在关闭「附着到制作界面」时生效，可在游戏中修改。 |
| 物品纵向排列<br>`ItemsVertical` | `6` | 1～25 | 本机 | 纵向显示的物品数量，决定界面高度。仅在关闭「附着到制作界面」时生效，可在游戏中修改。 |
| 附着到制作界面<br>`AttachToCrafting` | 开启 | 开关 | 本机 | 将图鉴附在制作标签页上。关闭后以独立窗口显示，可在游戏中切换。 |
| 启动时隐藏界面<br>`HideGUIAtStart` | 关闭 | 开关 | 本机 | 启动时隐藏图鉴，之后可用快捷键打开。仅在关闭「附着到制作界面」时生效。 |
| 背景透明度<br>`BackgroundTransparency` | `0` | 0～100 | 本机 | 图鉴的背景透明度。0 表示完全可见，100 表示完全透明。仅在关闭「附着到制作界面」时生效，可在游戏中修改。 |
| 标签页名称<br>`TabName` | `物品图鉴` | 文本 | 本机 | 图鉴在制作菜单中的标签页显示名称。 |
| 启用作弊<br>`EnableCheating` | 关闭 | 开关 | 服务器 | 允许右键生成物品。限于单人游戏、服务器管理员或启用了「无建造消耗」或「无制作消耗」世界设置的情况。 |
| 启用生物生成<br>`EnableSpawningCreatures` | 关闭 | 开关 | 服务器 | 允许通过作弊生成生物。默认关闭以免误操作，并且需要启用作弊。限于单人游戏、服务器管理员或启用了「无建造消耗」或「无制作消耗」世界设置的情况。 |
| 附加物品黑名单<br>`AdditionalBlacklist` | 空文本 | 文本 | 服务器 | 用逗号分隔物品内部名。与内置黑名单以及房主或专服配置目录里的 Anonymous.AllInOne.Encyclopedia.blacklist.txt 合并。 |

<a id="g03-59"></a>

### 配方固定 · 通用

`[Crafting.Batch.Pins.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用配方固定<br>`EnableMod` | 开启 | 开关 | 本机 | 启用制作和建筑共用的材料追踪面板、分组、收集列表和固定快捷键。 |
| 固定配方布局<br>`LayoutMode` | 自动检测 `Auto` | 自动检测 `Auto`<br>纵向 `Vertical`<br>地图旁横向 `MapHorizontal`<br>右下角横向 `BottomRightHorizontal` | 本机 | 自动检测 MyLittleUI 或强制使用纵向、横向、右下角横向布局。 |
| 最多固定数量<br>`MaximumPins` | `10` | 1～20 | 本机 | 同时允许固定的配方数上限。降低上限会保留已有项目。 |
| 每页固定数量<br>`PinsPerPage` | `5` | 1～10 | 本机 | 每个 HUD 页面显示的固定配方数量。 |
| 制作后自动取消固定<br>`AutoUnpinAfterCrafting` | 开启 | 开关 | 本机 | 完成制作后，自动取消固定对应的配方。 |
| 建造后自动取消固定<br>`AutoUnpinAfterBuilding` | 开启 | 开关 | 本机 | 放置建造部件后，自动取消固定对应的配方。 |

<a id="g03-60"></a>

### 配方固定 · 控制

`[Crafting.Batch.Pins.Controls]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 固定配方快捷键<br>`HotkeyPin` | `Insert` | 按键 | 本机 | 在制作配方或建筑部件上按下可添加一份，长按可设置数量。 |
| 取消固定快捷键<br>`HotkeyUnpin` | `LeftShift` | 按键 | 本机 | 指向配方或建造部件时，按住此键并按下固定配方键，即可减少该项数量或取消固定。 |
| 收集列表快捷键<br>`HotkeyGatheringList` | `PageDown` | 按键 | 本机 | 设置显示或隐藏收集列表的快捷键。 |
| 翻页快捷键<br>`HotkeyPageSwitch` | `End` | 按键 | 本机 | 按下此键可循环切换 HUD 页面。 |
| 清除全部固定项快捷键<br>`HotkeyClearAll` | 未绑定 | 按键 | 本机 | 设置清除全部固定配方的快捷键。 |
| 缩小按键提示栏<br>`FitKeyHintBar` | 开启 | 开关 | 本机 | 如果加入固定和取消固定提示后会超出屏幕，则适当缩小游戏的按键提示栏。 |
| 固定数量快捷键<br>`HotkeyPinCount` | 未绑定 | 按键 | 本机 | 指向配方或建造部件时，按此键打开固定数量面板。设为 None 时，改为长按固定配方键。 |

<a id="g03-61"></a>

### 配方固定 · 箱子扫描

`[Crafting.Batch.Pins.ChestScanner]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用箱子扫描<br>`EnableChestScanning` | 开启 | 开关 | 本机 | 在配方追踪面板中统计附近有权访问的箱子里的材料。只影响显示，不会取走物品。 |
| 箱子扫描范围<br>`ChestScanRange` | `25` | 5～100 | 服务器 | 只统计有权限使用的容器。启用容器取材时还会遵守其范围、保留数量和容器过滤规则。 |
| 箱子扫描间隔<br>`ChestScanInterval` | `1` | 0.5～10 | 本机 | 重新扫描箱子的间隔，单位为秒。 |

<a id="g03-62"></a>

### 配方固定 · HUD 外观

`[Crafting.Batch.Pins.HUDAppearance]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 界面缩放<br>`UIScale` | `0.75` | 0.3～3 | 本机 | 全局界面缩放倍率。 |
| 背景不透明度<br>`BackgroundOpacity` | `0.5` | 0～1 | 本机 | 背景面板的不透明度，0 为透明，1 为不透明。 |
| 配方名称字号<br>`FontSizeRecipeName` | `16` | 8～40 | 本机 | 固定配方 HUD 上配方或分组名称的字号。 |
| 材料字号<br>`FontSizeMaterials` | `15` | 8～40 | 本机 | 固定配方 HUD 上材料名称及数量的字号。 |
| 配方图标大小<br>`HudRecipeIconSize` | `28` | 12～64 | 本机 | 固定配方 HUD 标题中配方图标的大小，单位为像素。 |
| 材料图标大小<br>`HudMaterialIconSize` | `20` | 10～48 | 本机 | 固定配方 HUD 材料列表中图标的大小，单位为像素。 |
| 分组图标大小<br>`HudGroupIconSize` | `28` | 12～64 | 本机 | 固定配方 HUD 标题中叠卡图标的大小，单位为像素。 |
| 显示可制作状态<br>`EnableCraftReadiness` | 开启 | 开关 | 本机 | 用彩色状态条标示配方当前能否制作。 |
| 显示单件材料需求<br>`ShowSingleUnitRequirement` | 开启 | 开关 | 本机 | 配方固定数量大于 1 时，在括号里标出制作单件所需的数量，例如 8/50(5)。括号独立着色，材料够做单件时变绿。 |
| 仅在物品栏或建造时显示<br>`ShowPinsOnlyWithInventory` | 关闭 | 开关 | 本机 | 只在打开物品栏、制作站、铸铁锅、箱子或装备建造工具时显示固定项和收集列表。显示时仍可使用界面和收集列表快捷键。 |
| 使用物品栏背景<br>`InventoryBackground` | 开启 | 开关 | 本机 | 打开物品栏时，固定项和收集列表使用物品栏背景，替换原来的深色背景框。 |
| 显示制作台要求<br>`ShowStationRequirement` | 开启 | 开关 | 本机 | 在 HUD 和“我的固定”里，显示配方需要的制作站及最低等级。在该制作站的建造范围内，等级满足时显示绿色，否则显示红色。 |

<a id="g03-63"></a>

### 配方固定 · 颜色

`[Crafting.Batch.Pins.Colors]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 标题颜色<br>`ColorHeader` | `#FFCE00FF` | 颜色 RGBA | 本机 | 配方和分组名称的文字颜色。 |
| 物品栏材料充足颜色<br>`ColorEnoughInInventory` | `#00FF00FF` | 颜色 RGBA | 本机 | 物品栏内的材料充足时，材料数量显示的颜色。 |
| 计入箱子后充足颜色<br>`ColorEnoughWithChests` | `#FFFF00FF` | 颜色 RGBA | 本机 | 只有计入箱子内的材料才充足时，材料数量显示的颜色。 |
| 缺少材料颜色<br>`ColorMissing` | `#FF5454FF` | 颜色 RGBA | 本机 | 缺少材料时，材料数量显示的颜色。 |
| 材料充足状态颜色<br>`ColorCraftReady` | `#33E64CD9` | 颜色 RGBA | 本机 | 材料全部齐备时状态条的颜色。 |
| 材料不足状态颜色<br>`ColorCraftNotReady` | `#E6404080` | 颜色 RGBA | 本机 | 缺少材料时状态条的颜色。 |

<a id="g03-64"></a>

### 配方固定 · 分页

`[Crafting.Batch.Pins.Pagination]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 当前页指示颜色<br>`ColorPaginationActive` | `#FFB75EFF` | 颜色 RGBA | 本机 | 当前页指示点的颜色。 |
| 非当前页不透明度<br>`PaginationInactiveOpacity` | `0.3` | 0.1～1 | 本机 | 非当前页指示点的不透明度。 |
| 分页指示大小<br>`PaginationDotSize` | `10` | 5～20 | 本机 | 分页指示方块的大小。 |
| 分页指示间距<br>`PaginationDotSpacing` | `8` | 0～20 | 本机 | 分页指示方块之间的间距。 |

<a id="g03-65"></a>

### 配方固定 · 收集列表

`[Crafting.Batch.Pins.GatheringList]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用收集列表<br>`EnableGatheringList` | 开启 | 开关 | 本机 | 启用汇总材料需求的收集列表。 |
| 自动打开收集列表的固定数量<br>`AutoOpenGatheringListAt` | `2` | 0～20 | 本机 | 固定配方达到此数量时自动打开收集列表，低于此数量时关闭。设为 0 时关闭自动打开。用快捷键手动关闭后，数量需先降到阈值以下，再达到阈值才会重新打开。 |
| 收集列表列数<br>`GatheringListColumns` | `4` | 1～10 | 本机 | 横向布局下收集列表网格的列数。面板宽度会按比例调整。 |
| 收集列表标题字号<br>`GatheringListFontSizeTitle` | `20` | 8～40 | 本机 | 收集列表标题的字号。 |
| 收集列表材料字号<br>`GatheringListFontSizeMaterials` | `15` | 8～40 | 本机 | 收集列表内材料数量的字号。 |
| 收集列表与箱子的间距<br>`ContainerGatheringListPosition` | `(90, 10)` | 二维坐标 | 本机 | 打开箱子时，设置容器窗口右上角到收集列表左上角的间距。未打开箱子时，列表会放在物品栏下方原本显示容器窗口的位置。X 向右，Y 向上。1.3.1 以前按屏幕中心计算的负 X 值会被忽略，改用默认值。 |
| 单个固定项移到箱子旁<br>`SinglePinBesideChest` | 开启 | 开关 | 本机 | 只有一个固定项且收集列表关闭时，打开物品栏会把该项移到收集列表的位置。打开箱子时放在箱子旁，沿用“收集列表与箱子的间距”设置。未打开箱子时放在物品栏下方原本显示容器窗口的位置。 |

<a id="g03-66"></a>

### 配方固定 · 分组

`[Crafting.Batch.Pins.Groups]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 紧凑分组材料阈值<br>`GroupCompactThreshold` | `4` | 1～10 | 本机 | 分组中不同材料的种类数超过此值时切换为紧凑网格。默认为 4，即从 5 种起切换。 |
| 紧凑分组最多行数<br>`GroupCompactMaxRows` | `3` | 1～10 | 本机 | 紧凑分组固定项在网格中最多显示的行数，其余内容折叠到“+N”方格中。默认为 3。 |
| 分组图标计数字号<br>`GroupIconFontSize` | `16` | 8～32 | 本机 | 分组图标上显示的成员数量的字号。 |

<a id="g03-67"></a>

### 配方固定 · 我的固定面板

`[Crafting.Batch.Pins.MyPinsPanel]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 我的固定面板宽度<br>`PanelWidth` | `375` | 200～600 | 本机 | “我的固定”面板的宽度。 |
| 我的固定面板高度<br>`PanelHeight` | `480` | 200～800 | 本机 | “我的固定”面板的高度。 |
| 我的固定面板位置<br>`PanelPosition` | `(0, 0)` | 二维坐标 | 本机 | “我的固定”面板相对于屏幕中心的偏移量（X、Y）。（0，0）表示完全居中。 |
| 固定按钮图标颜色<br>`ButtonIconColor` | `#FFA13DFF` | 颜色 RGBA | 本机 | “我的固定”按钮上的图钉颜色，默认为 #ffa13d。 |
| 我的固定按钮位置<br>`MyPinsButtonPosition` | `(-520, 507)` | 二维坐标 | 本机 | “我的固定”按钮相对于物品栏的偏移量（X、Y）。 |
| 我的固定按钮大小<br>`MyPinsButtonSize` | `30` | 20～200 | 本机 | “我的固定”图标按钮的大小，单位为像素。 |
| 材料图标大小<br>`MaterialIconSize` | `18` | 8～64 | 本机 | 每个固定项的材料栏内图标的大小，单位为像素。 |
| 材料数量字号<br>`MaterialFontSize` | `12` | 6～32 | 本机 | 各材料图标旁的持有量和需求量的字号。 |
| 材料栏高度<br>`MaterialStripHeight` | `24` | 12～80 | 本机 | 材料栏为每个固定项增加的高度。此值越大，在同样的面板高度下能显示的固定项越少。 |

<a id="g03-68"></a>

### 配方固定 · 布局（纵向）

`[Crafting.Batch.Pins.LayoutVerticalMode]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 列表宽度<br>`ListWidth` | `265` | 50～1000 | 本机 | 固定配方列表面板的宽度。 |
| 固定项间距<br>`PinSpacing` | `10` | 0～200 | 本机 | 固定项卡片之间的纵向间距。 |
| 锚点位置<br>`Position` | `(-40, -250)` | 二维坐标 | 本机 | 锚点的位置偏移量（X、Y）。 |

<a id="g03-69"></a>

### 配方固定 · 布局（横向，地图旁）

`[Crafting.Batch.Pins.LayoutHorizontal.MapSide]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 列宽<br>`ColumnWidth` | `265` | 50～1000 | 本机 | 固定配方每列的宽度。 |
| 固定项间距<br>`PinSpacing` | `10` | 0～200 | 本机 | 同列固定项卡片之间的间距。 |
| 锚点位置<br>`Position` | `(-250, -40)` | 二维坐标 | 本机 | 锚点的位置偏移量（X、Y）。 |

<a id="g03-70"></a>

### 配方固定 · 布局（横向，右下角）

`[Crafting.Batch.Pins.LayoutHorizontal.BottomRight]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 列宽<br>`ColumnWidth` | `265` | 50～1000 | 本机 | 固定配方每列的宽度。 |
| 固定项间距<br>`PinSpacing` | `10` | 0～200 | 本机 | 同列固定项卡片之间的间距。 |
| 锚点位置<br>`Position` | `(-30, 30)` | 二维坐标 | 本机 | 锚点的位置偏移量（X、Y）。 |
| 避开按键提示栏<br>`AvoidKeyHintBar` | 开启 | 开关 | 本机 | 显示游戏的按键提示栏时向上移动固定列表，防止提示遮挡。游戏设置中默认开启按键提示栏。 |
| 按键提示栏避让高度<br>`KeyHintBarOffset` | `40` | 0～300 | 本机 | 提示栏显示时将此值加到位置的 Y 坐标，向上移动列表。默认位置 30 会变为 70。 |

<a id="g03-72"></a>

### 冒险背包 · 效果：羽落

`[Inventory.Backpacks.EffectFeatherFall]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用效果<br>`EffectEnabled` | 开启 | 开关 | 服务器 | 激活后可从容缓降，从高处落下不受伤害。 |
| 生效品质等级：凛冽雪山<br>`EffectiveQualityLevelMountains` | `4` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：迷雾之地<br>`EffectiveQualityLevelMistlands` | `3` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：青青草原<br>`EffectiveQualityLevelMeadows` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：黑暗林山<br>`EffectiveQualityLevelBlackForest` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：泥泞沼泽<br>`EffectiveQualityLevelSwamp` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：北境平原<br>`EffectiveQualityLevelPlains` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：灰烬之地<br>`EffectiveQualityLevelAshlands` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：极北深境<br>`EffectiveQualityLevelDeepNorth` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 1<br>`EffectiveQualityLevelEffectBiome1` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 2<br>`EffectiveQualityLevelEffectBiome2` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 3<br>`EffectiveQualityLevelEffectBiome3` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 4<br>`EffectiveQualityLevelEffectBiome4` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 5<br>`EffectiveQualityLevelEffectBiome5` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |

<a id="g03-73"></a>

### 冒险背包 · 效果：寒冷免疫

`[Inventory.Backpacks.EffectColdImmunity]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用效果<br>`EffectEnabled` | 开启 | 开关 | 服务器 | 激活后使你不再感到寒冷，但无法抵御冰冻。 |
| 生效品质等级：青青草原<br>`EffectiveQualityLevelMeadows` | `3` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：黑暗林山<br>`EffectiveQualityLevelBlackForest` | `1` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：泥泞沼泽<br>`EffectiveQualityLevelSwamp` | `1` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：凛冽雪山<br>`EffectiveQualityLevelMountains` | `1` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：北境平原<br>`EffectiveQualityLevelPlains` | `1` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：迷雾之地<br>`EffectiveQualityLevelMistlands` | `1` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：灰烬之地<br>`EffectiveQualityLevelAshlands` | `1` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：极北深境<br>`EffectiveQualityLevelDeepNorth` | `1` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 1<br>`EffectiveQualityLevelEffectBiome1` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 2<br>`EffectiveQualityLevelEffectBiome2` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 3<br>`EffectiveQualityLevelEffectBiome3` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 4<br>`EffectiveQualityLevelEffectBiome4` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 5<br>`EffectiveQualityLevelEffectBiome5` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |

<a id="g03-74"></a>

### 冒险背包 · 效果：驱雾

`[Inventory.Backpacks.EffectDemister]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用效果<br>`EffectEnabled` | 开启 | 开关 | 服务器 | 激活后为你提供冥火效果，身处迷雾之地时可清除身边小范围内的迷雾。 |
| 生效品质等级：迷雾之地<br>`EffectiveQualityLevelMistlands` | `2` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：青青草原<br>`EffectiveQualityLevelMeadows` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：黑暗林山<br>`EffectiveQualityLevelBlackForest` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：泥泞沼泽<br>`EffectiveQualityLevelSwamp` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：凛冽雪山<br>`EffectiveQualityLevelMountains` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：北境平原<br>`EffectiveQualityLevelPlains` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：灰烬之地<br>`EffectiveQualityLevelAshlands` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：极北深境<br>`EffectiveQualityLevelDeepNorth` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 1<br>`EffectiveQualityLevelEffectBiome1` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 2<br>`EffectiveQualityLevelEffectBiome2` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 3<br>`EffectiveQualityLevelEffectBiome3` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 4<br>`EffectiveQualityLevelEffectBiome4` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 5<br>`EffectiveQualityLevelEffectBiome5` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |

<a id="g03-75"></a>

### 冒险背包 · 冥火客户端设置

`[Inventory.Backpacks.WisplightClientSettings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 冥火效果快捷键<br>`WisplightEffectKeyToggle` | `L` | 快捷键 | 本机 | 开关冥火的快捷键。 |
| 冥火生物群系自动逻辑<br>`WisplightBiomeLogic` | 开启 | 开关 | 本机 | 启用后，进入迷雾之地时自动开启冥火，离开时自动关闭。 |

<a id="g03-76"></a>

### 冒险背包 · 效果：水抗性

`[Inventory.Backpacks.EffectWaterResistance]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用效果<br>`EffectEnabled` | 开启 | 开关 | 服务器 | 激活后可免于被雨水淋湿，但游泳时仍会湿身。 |
| 生效品质等级：泥泞沼泽<br>`EffectiveQualityLevelSwamp` | `2` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：青青草原<br>`EffectiveQualityLevelMeadows` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：黑暗林山<br>`EffectiveQualityLevelBlackForest` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：凛冽雪山<br>`EffectiveQualityLevelMountains` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：北境平原<br>`EffectiveQualityLevelPlains` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：迷雾之地<br>`EffectiveQualityLevelMistlands` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：灰烬之地<br>`EffectiveQualityLevelAshlands` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：极北深境<br>`EffectiveQualityLevelDeepNorth` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 1<br>`EffectiveQualityLevelEffectBiome1` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 2<br>`EffectiveQualityLevelEffectBiome2` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 3<br>`EffectiveQualityLevelEffectBiome3` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 4<br>`EffectiveQualityLevelEffectBiome4` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 5<br>`EffectiveQualityLevelEffectBiome5` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |

<a id="g03-77"></a>

### 冒险背包 · 效果：冰霜抗性

`[Inventory.Backpacks.EffectFrostResistance]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用效果<br>`EffectEnabled` | 开启 | 开关 | 服务器 | 激活后可在严寒环境中保持温暖，抵消冰冻减益。 |
| 生效品质等级：凛冽雪山<br>`EffectiveQualityLevelMountains` | `1` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：北境平原<br>`EffectiveQualityLevelPlains` | `1` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：迷雾之地<br>`EffectiveQualityLevelMistlands` | `2` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：灰烬之地<br>`EffectiveQualityLevelAshlands` | `1` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：极北深境<br>`EffectiveQualityLevelDeepNorth` | `1` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：青青草原<br>`EffectiveQualityLevelMeadows` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：黑暗林山<br>`EffectiveQualityLevelBlackForest` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：泥泞沼泽<br>`EffectiveQualityLevelSwamp` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 1<br>`EffectiveQualityLevelEffectBiome1` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 2<br>`EffectiveQualityLevelEffectBiome2` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 3<br>`EffectiveQualityLevelEffectBiome3` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 4<br>`EffectiveQualityLevelEffectBiome4` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 5<br>`EffectiveQualityLevelEffectBiome5` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |

<a id="g03-78"></a>

### 冒险背包 · 效果：巨魔护甲套装

`[Inventory.Backpacks.EffectTrollArmorSet]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用效果<br>`EffectEnabled` | 开启 | 开关 | 服务器 | 激活后该背包视作巨魔皮套装的护肩部件，可凑齐套装以触发潜行效果。 |
| 生效品质等级：黑暗林山<br>`EffectiveQualityLevelBlackForest` | `2` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：青青草原<br>`EffectiveQualityLevelMeadows` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：泥泞沼泽<br>`EffectiveQualityLevelSwamp` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：凛冽雪山<br>`EffectiveQualityLevelMountains` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：北境平原<br>`EffectiveQualityLevelPlains` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：迷雾之地<br>`EffectiveQualityLevelMistlands` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：灰烬之地<br>`EffectiveQualityLevelAshlands` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：极北深境<br>`EffectiveQualityLevelDeepNorth` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 1<br>`EffectiveQualityLevelEffectBiome1` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 2<br>`EffectiveQualityLevelEffectBiome2` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 3<br>`EffectiveQualityLevelEffectBiome3` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 4<br>`EffectiveQualityLevelEffectBiome4` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |
| 生效品质等级：效果生物群系 5<br>`EffectiveQualityLevelEffectBiome5` | `0` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |

<a id="g03-79"></a>

### 冒险背包 · 背包：挎包

`[Inventory.Backpacks.BackpackSatchel]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 模型样式<br>`ModelStyle` | 现代 `Modern` | 现代 `Modern`<br>经典 `Classic` | 本机 | 选择这个背包的外观样式。「现代」模型更精细，「经典」沿用 MOD 最初的模型。（需重启游戏） |
| 材质包<br>`TexturePack` | `Native` | `Native` | 本机 | 选择这个背包使用的材质包。「原生」即 MOD 自带的默认材质。（需重启游戏） |
| 背包生物群系<br>`BackpackBiome` | 青青草原 `Meadows` | 无 `None`<br>青青草原 `Meadows`<br>黑暗林山 `BlackForest`<br>泥泞沼泽 `Swamp`<br>凛冽雪山 `Mountains`<br>北境平原 `Plains`<br>迷雾之地 `Mistlands`<br>灰烬之地 `Ashlands`<br>极北深境 `DeepNorth`<br>群系效果 1 `EffectBiome1`<br>群系效果 2 `EffectBiome2`<br>群系效果 3 `EffectBiome3`<br>群系效果 4 `EffectBiome4`<br>群系效果 5 `EffectBiome5` | 服务器 | 该背包获取效果所依据的生物群系。 |
| 背包尺寸 - 等级 1<br>`BackpackSizeLevel1` | `(3, 1)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 2<br>`BackpackSizeLevel2` | `(4, 1)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 3<br>`BackpackSizeLevel3` | `(5, 1)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 4<br>`BackpackSizeLevel4` | `(6, 1)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 显示状态效果<br>`ShowStatusEffect` | 开启 | 开关 | 本机 | 开关背包状态效果的显示。 |
| 自定义效果名称<br>`CustomEffectName` | 空文本 | 文本 | 本机 | 自定义效果名称。留空则使用默认效果名称。 |
| 重量倍率<br>`WeightMultiplier` | `0.5` | 0～1 | 服务器 | 背包内物品的重量乘以该值。设为 100% 或 1.0 表示不减重。 |
| 负重加成<br>`CarryBonus` | `5` | 0～300 | 服务器 | 佩戴背包时增加的最大负重（会乘以物品等级）。 |
| 每级护甲值<br>`ArmorPerLevel` | `1` | 0～50 | 服务器 | 背包每个品质等级提供的护甲值。 |
| 移动速度修正<br>`SpeedModifier` | `-0.15` | -1～0 | 服务器 | 佩戴背包时的移动速度降低幅度。 |
| 按等级调整速度倍率<br>`ScaleSpeedModifierByLevel` | 开启 | 开关 | 服务器 | 启用后，背包每提升一个品质等级就会降低速度修正（按等级均分）。停用后，速度修正在所有品质等级下保持不变。 |
| 制作站<br>`CraftingStation` | 工作台 `Workbench` | 禁用 `Disabled`<br>背包 `Inventory`<br>工作台 `Workbench`<br>坩埚 `Cauldron`<br>熔炉 `Forge`<br>工匠台 `ArtisanTable`<br>切石机 `StoneCutter`<br>法师台 `MageTable`<br>黑熔炉 `BlackForge`<br>料理台 `FoodPreparationTable`<br>药酒锅 `MeadKetill`<br>自定义 `Custom` | 服务器 | 可制作「背包：小肩包」的制作站。 |
| 自定义制作站<br>`CustomCraftingStation` | 空文本 | 文本 | 服务器 | 制作站选用 Custom 时填写对应制作站的预制体 ID。 |
| 制作站等级<br>`CraftingStationLevel` | `2` | 整数 | 服务器 | 制作「背包：小肩包」所需的制作站等级。 |
| 制作站最高等级<br>`MaximumCraftingStationLevel` | `3` | 整数 | 服务器 | 升级与维修「背包：小肩包」所需的最高制作站等级。 |
| 只需一种材料<br>`RequireOnlyOneResource` | 关闭 `Off` | `On` / `Off` | 服务器 | 制作「背包：小肩包」是否只需其中一种材料。 |
| 品质倍率<br>`QualityMultiplier` | `1` | 数值 | 服务器 | 制作「背包：小肩包」时，按材料品质提升产出数量。仅在「只需一种材料」开启时有效。 |
| 制作材料<br>`CraftingCosts` | `CapeDeerHide:1,DeerHide:8,BoneFragments:2` | 文本 | 服务器 | 制作「背包：小肩包」的物品消耗。 |
| 升级材料<br>`UpgradingCosts` | `LeatherScraps:5,DeerHide:3` | 文本 | 服务器 | 升级「背包：小肩包」每级所需的物品消耗。 |
| 启用掉落<br>`DropsEnabled` | 关闭 | 开关 | 服务器 | 启用「背包：小肩包」掉落。 |
| 掉落来源<br>`DropsFrom` | `Greyling:0.002:1:,Eikthyr:0.04:1:` | 文本 | 服务器 | 「背包：小肩包」的掉落来源生物。 |
| 按等级调整掉落数量<br>`AdjustDropCountByLevel` | 关闭 | 开关 | 服务器 | 启用掉落物的等级/星级倍率。 |
| 按世界难度调整掉落数量<br>`AdjustDropCountByWorldScaling` | 关闭 | 开关 | 服务器 | 启用掉落物的世界难度倍率。 |

<a id="g03-80"></a>

### 冒险背包 · 背包：粗犷背包

`[Inventory.Backpacks.BackpackRuggedBackpack]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 模型样式<br>`ModelStyle` | 现代 `Modern` | 现代 `Modern`<br>经典 `Classic` | 本机 | 选择这个背包的外观样式。「现代」模型更精细，「经典」沿用 MOD 最初的模型。（需重启游戏） |
| 材质包<br>`TexturePack` | `Native` | `Native` | 本机 | 选择这个背包使用的材质包。「原生」即 MOD 自带的默认材质。（需重启游戏） |
| 背包生物群系<br>`BackpackBiome` | 黑暗林山 `BlackForest` | 无 `None`<br>青青草原 `Meadows`<br>黑暗林山 `BlackForest`<br>泥泞沼泽 `Swamp`<br>凛冽雪山 `Mountains`<br>北境平原 `Plains`<br>迷雾之地 `Mistlands`<br>灰烬之地 `Ashlands`<br>极北深境 `DeepNorth`<br>群系效果 1 `EffectBiome1`<br>群系效果 2 `EffectBiome2`<br>群系效果 3 `EffectBiome3`<br>群系效果 4 `EffectBiome4`<br>群系效果 5 `EffectBiome5` | 服务器 | 该背包获取效果所依据的生物群系。 |
| 背包尺寸 - 等级 1<br>`BackpackSizeLevel1` | `(3, 2)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 2<br>`BackpackSizeLevel2` | `(4, 2)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 3<br>`BackpackSizeLevel3` | `(5, 2)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 4<br>`BackpackSizeLevel4` | `(6, 2)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 显示状态效果<br>`ShowStatusEffect` | 开启 | 开关 | 本机 | 开关背包状态效果的显示。 |
| 自定义效果名称<br>`CustomEffectName` | 空文本 | 文本 | 本机 | 自定义效果名称。留空则使用默认效果名称。 |
| 重量倍率<br>`WeightMultiplier` | `0.5` | 0～1 | 服务器 | 背包内物品的重量乘以该值。设为 100% 或 1.0 表示不减重。 |
| 负重加成<br>`CarryBonus` | `10` | 0～300 | 服务器 | 佩戴背包时增加的最大负重（会乘以物品等级）。 |
| 每级护甲值<br>`ArmorPerLevel` | `1` | 0～50 | 服务器 | 背包每个品质等级提供的护甲值。 |
| 移动速度修正<br>`SpeedModifier` | `-0.15` | -1～0 | 服务器 | 佩戴背包时的移动速度降低幅度。 |
| 按等级调整速度倍率<br>`ScaleSpeedModifierByLevel` | 开启 | 开关 | 服务器 | 启用后，背包每提升一个品质等级就会降低速度修正（按等级均分）。停用后，速度修正在所有品质等级下保持不变。 |
| 制作站<br>`CraftingStation` | 熔炉 `Forge` | 禁用 `Disabled`<br>背包 `Inventory`<br>工作台 `Workbench`<br>坩埚 `Cauldron`<br>熔炉 `Forge`<br>工匠台 `ArtisanTable`<br>切石机 `StoneCutter`<br>法师台 `MageTable`<br>黑熔炉 `BlackForge`<br>料理台 `FoodPreparationTable`<br>药酒锅 `MeadKetill`<br>自定义 `Custom` | 服务器 | 可制作「背包：耐用背包」的制作站。 |
| 自定义制作站<br>`CustomCraftingStation` | 空文本 | 文本 | 服务器 | 制作站选用 Custom 时填写对应制作站的预制体 ID。 |
| 制作站等级<br>`CraftingStationLevel` | `1` | 整数 | 服务器 | 制作「背包：耐用背包」所需的制作站等级。 |
| 制作站最高等级<br>`MaximumCraftingStationLevel` | `3` | 整数 | 服务器 | 升级与维修「背包：耐用背包」所需的最高制作站等级。 |
| 只需一种材料<br>`RequireOnlyOneResource` | 关闭 `Off` | `On` / `Off` | 服务器 | 制作「背包：耐用背包」是否只需其中一种材料。 |
| 品质倍率<br>`QualityMultiplier` | `1` | 数值 | 服务器 | 制作「背包：耐用背包」时，按材料品质提升产出数量。仅在「只需一种材料」开启时有效。 |
| 制作材料<br>`CraftingCosts` | `CapeTrollHide:1,Copper:5` | 文本 | 服务器 | 制作「背包：耐用背包」的物品消耗。 |
| 升级材料<br>`UpgradingCosts` | `TrollHide:3,Bronze:3` | 文本 | 服务器 | 升级「背包：耐用背包」每级所需的物品消耗。 |
| 启用掉落<br>`DropsEnabled` | 关闭 | 开关 | 服务器 | 启用「背包：耐用背包」掉落。 |
| 掉落来源<br>`DropsFrom` | `Greydwarf:0.002:1:,Greydwarf_Elite:0.004:1:,Greydwarf_Shaman:0.004:1:,Troll:0.01:1:,Bjorn:0.04:1:,gd_king:0.08:1:` | 文本 | 服务器 | 「背包：耐用背包」的掉落来源生物。 |
| 按等级调整掉落数量<br>`AdjustDropCountByLevel` | 关闭 | 开关 | 服务器 | 启用掉落物的等级/星级倍率。 |
| 按世界难度调整掉落数量<br>`AdjustDropCountByWorldScaling` | 关闭 | 开关 | 服务器 | 启用掉落物的世界难度倍率。 |

<a id="g03-81"></a>

### 冒险背包 · 背包：血囊防水包

`[Inventory.Backpacks.BackpackBloodbagWetpack]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 模型样式<br>`ModelStyle` | 现代 `Modern` | 现代 `Modern`<br>经典 `Classic` | 本机 | 选择这个背包的外观样式。「现代」模型更精细，「经典」沿用 MOD 最初的模型。（需重启游戏） |
| 材质包<br>`TexturePack` | `Native` | `Native` | 本机 | 选择这个背包使用的材质包。「原生」即 MOD 自带的默认材质。（需重启游戏） |
| 背包生物群系<br>`BackpackBiome` | 泥泞沼泽 `Swamp` | 无 `None`<br>青青草原 `Meadows`<br>黑暗林山 `BlackForest`<br>泥泞沼泽 `Swamp`<br>凛冽雪山 `Mountains`<br>北境平原 `Plains`<br>迷雾之地 `Mistlands`<br>灰烬之地 `Ashlands`<br>极北深境 `DeepNorth`<br>群系效果 1 `EffectBiome1`<br>群系效果 2 `EffectBiome2`<br>群系效果 3 `EffectBiome3`<br>群系效果 4 `EffectBiome4`<br>群系效果 5 `EffectBiome5` | 服务器 | 该背包获取效果所依据的生物群系。 |
| 背包尺寸 - 等级 1<br>`BackpackSizeLevel1` | `(2, 3)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 2<br>`BackpackSizeLevel2` | `(3, 3)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 3<br>`BackpackSizeLevel3` | `(4, 3)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 4<br>`BackpackSizeLevel4` | `(5, 3)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 显示状态效果<br>`ShowStatusEffect` | 开启 | 开关 | 本机 | 开关背包状态效果的显示。 |
| 自定义效果名称<br>`CustomEffectName` | 空文本 | 文本 | 本机 | 自定义效果名称。留空则使用默认效果名称。 |
| 重量倍率<br>`WeightMultiplier` | `0.5` | 0～1 | 服务器 | 背包内物品的重量乘以该值。设为 100% 或 1.0 表示不减重。 |
| 负重加成<br>`CarryBonus` | `15` | 0～300 | 服务器 | 佩戴背包时增加的最大负重（会乘以物品等级）。 |
| 每级护甲值<br>`ArmorPerLevel` | `1` | 0～50 | 服务器 | 背包每个品质等级提供的护甲值。 |
| 移动速度修正<br>`SpeedModifier` | `-0.15` | -1～0 | 服务器 | 佩戴背包时的移动速度降低幅度。 |
| 按等级调整速度倍率<br>`ScaleSpeedModifierByLevel` | 开启 | 开关 | 服务器 | 启用后，背包每提升一个品质等级就会降低速度修正（按等级均分）。停用后，速度修正在所有品质等级下保持不变。 |
| 制作站<br>`CraftingStation` | 工作台 `Workbench` | 禁用 `Disabled`<br>背包 `Inventory`<br>工作台 `Workbench`<br>坩埚 `Cauldron`<br>熔炉 `Forge`<br>工匠台 `ArtisanTable`<br>切石机 `StoneCutter`<br>法师台 `MageTable`<br>黑熔炉 `BlackForge`<br>料理台 `FoodPreparationTable`<br>药酒锅 `MeadKetill`<br>自定义 `Custom` | 服务器 | 可制作「背包：密封背包」的制作站。 |
| 自定义制作站<br>`CustomCraftingStation` | 空文本 | 文本 | 服务器 | 制作站选用 Custom 时填写对应制作站的预制体 ID。 |
| 制作站等级<br>`CraftingStationLevel` | `2` | 整数 | 服务器 | 制作「背包：密封背包」所需的制作站等级。 |
| 制作站最高等级<br>`MaximumCraftingStationLevel` | `5` | 整数 | 服务器 | 升级与维修「背包：密封背包」所需的最高制作站等级。 |
| 只需一种材料<br>`RequireOnlyOneResource` | 关闭 `Off` | `On` / `Off` | 服务器 | 制作「背包：密封背包」是否只需其中一种材料。 |
| 品质倍率<br>`QualityMultiplier` | `1` | 数值 | 服务器 | 制作「背包：密封背包」时，按材料品质提升产出数量。仅在「只需一种材料」开启时有效。 |
| 制作材料<br>`CraftingCosts` | `Bloodbag:10,Root:4,Guck:4` | 文本 | 服务器 | 制作「背包：密封背包」的物品消耗。 |
| 升级材料<br>`UpgradingCosts` | `Bloodbag:2,Iron:5` | 文本 | 服务器 | 升级「背包：密封背包」每级所需的物品消耗。 |
| 启用掉落<br>`DropsEnabled` | 关闭 | 开关 | 服务器 | 启用「背包：密封背包」掉落。 |
| 掉落来源<br>`DropsFrom` | `Draugr:0.002:1:,Draugr_Ranged:0.004:1:,Draugr_Elite:0.004:1:,Abomination:0.008:1:,Bonemass:0.04:1:` | 文本 | 服务器 | 「背包：密封背包」的掉落来源生物。 |
| 按等级调整掉落数量<br>`AdjustDropCountByLevel` | 关闭 | 开关 | 服务器 | 启用掉落物的等级/星级倍率。 |
| 按世界难度调整掉落数量<br>`AdjustDropCountByWorldScaling` | 关闭 | 开关 | 服务器 | 启用掉落物的世界难度倍率。 |

<a id="g03-82"></a>

### 冒险背包 · 背包：极地雪巴包

`[Inventory.Backpacks.BackpackArcticSherpaPack]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 模型样式<br>`ModelStyle` | 现代 `Modern` | 现代 `Modern`<br>经典 `Classic` | 本机 | 选择这个背包的外观样式。「现代」模型更精细，「经典」沿用 MOD 最初的模型。（需重启游戏） |
| 材质包<br>`TexturePack` | `Native` | `Native` | 本机 | 选择这个背包使用的材质包。「原生」即 MOD 自带的默认材质。（需重启游戏） |
| 背包生物群系<br>`BackpackBiome` | 凛冽雪山 `Mountains` | 无 `None`<br>青青草原 `Meadows`<br>黑暗林山 `BlackForest`<br>泥泞沼泽 `Swamp`<br>凛冽雪山 `Mountains`<br>北境平原 `Plains`<br>迷雾之地 `Mistlands`<br>灰烬之地 `Ashlands`<br>极北深境 `DeepNorth`<br>群系效果 1 `EffectBiome1`<br>群系效果 2 `EffectBiome2`<br>群系效果 3 `EffectBiome3`<br>群系效果 4 `EffectBiome4`<br>群系效果 5 `EffectBiome5` | 服务器 | 该背包获取效果所依据的生物群系。 |
| 背包尺寸 - 等级 1<br>`BackpackSizeLevel1` | `(3, 3)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 2<br>`BackpackSizeLevel2` | `(4, 3)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 3<br>`BackpackSizeLevel3` | `(5, 3)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 4<br>`BackpackSizeLevel4` | `(6, 3)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 显示状态效果<br>`ShowStatusEffect` | 开启 | 开关 | 本机 | 开关背包状态效果的显示。 |
| 自定义效果名称<br>`CustomEffectName` | 空文本 | 文本 | 本机 | 自定义效果名称。留空则使用默认效果名称。 |
| 重量倍率<br>`WeightMultiplier` | `0.5` | 0～1 | 服务器 | 背包内物品的重量乘以该值。设为 100% 或 1.0 表示不减重。 |
| 负重加成<br>`CarryBonus` | `20` | 0～300 | 服务器 | 佩戴背包时增加的最大负重（会乘以物品等级）。 |
| 每级护甲值<br>`ArmorPerLevel` | `1` | 0～50 | 服务器 | 背包每个品质等级提供的护甲值。 |
| 移动速度修正<br>`SpeedModifier` | `-0.15` | -1～0 | 服务器 | 佩戴背包时的移动速度降低幅度。 |
| 按等级调整速度倍率<br>`ScaleSpeedModifierByLevel` | 开启 | 开关 | 服务器 | 启用后，背包每提升一个品质等级就会降低速度修正（按等级均分）。停用后，速度修正在所有品质等级下保持不变。 |
| 制作站<br>`CraftingStation` | 熔炉 `Forge` | 禁用 `Disabled`<br>背包 `Inventory`<br>工作台 `Workbench`<br>坩埚 `Cauldron`<br>熔炉 `Forge`<br>工匠台 `ArtisanTable`<br>切石机 `StoneCutter`<br>法师台 `MageTable`<br>黑熔炉 `BlackForge`<br>料理台 `FoodPreparationTable`<br>药酒锅 `MeadKetill`<br>自定义 `Custom` | 服务器 | 可制作「背包：山地背包」的制作站。 |
| 自定义制作站<br>`CustomCraftingStation` | 空文本 | 文本 | 服务器 | 制作站选用 Custom 时填写对应制作站的预制体 ID。 |
| 制作站等级<br>`CraftingStationLevel` | `3` | 整数 | 服务器 | 制作「背包：山地背包」所需的制作站等级。 |
| 制作站最高等级<br>`MaximumCraftingStationLevel` | `7` | 整数 | 服务器 | 升级与维修「背包：山地背包」所需的最高制作站等级。 |
| 只需一种材料<br>`RequireOnlyOneResource` | 关闭 `Off` | `On` / `Off` | 服务器 | 制作「背包：山地背包」是否只需其中一种材料。 |
| 品质倍率<br>`QualityMultiplier` | `1` | 数值 | 服务器 | 制作「背包：山地背包」时，按材料品质提升产出数量。仅在「只需一种材料」开启时有效。 |
| 制作材料<br>`CraftingCosts` | `CapeWolf:1,WolfHairBundle:10` | 文本 | 服务器 | 制作「背包：山地背包」的物品消耗。 |
| 升级材料<br>`UpgradingCosts` | `WolfPelt:5,Silver:5` | 文本 | 服务器 | 升级「背包：山地背包」每级所需的物品消耗。 |
| 启用掉落<br>`DropsEnabled` | 关闭 | 开关 | 服务器 | 启用「背包：山地背包」掉落。 |
| 掉落来源<br>`DropsFrom` | `Fenring_Cultist:0.002:1:,Ulv:0.001:1:,Fenring:0.008:1:,Dragon:0.04:1:` | 文本 | 服务器 | 「背包：山地背包」的掉落来源生物。 |
| 按等级调整掉落数量<br>`AdjustDropCountByLevel` | 关闭 | 开关 | 服务器 | 启用掉落物的等级/星级倍率。 |
| 按世界难度调整掉落数量<br>`AdjustDropCountByWorldScaling` | 关闭 | 开关 | 服务器 | 启用掉落物的世界难度倍率。 |

<a id="g03-83"></a>

### 冒险背包 · 背包：牛龙皮背包

`[Inventory.Backpacks.BackpackLoxHideKnappsack]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 模型样式<br>`ModelStyle` | 现代 `Modern` | 现代 `Modern`<br>经典 `Classic` | 本机 | 选择这个背包的外观样式。「现代」模型更精细，「经典」沿用 MOD 最初的模型。（需重启游戏） |
| 材质包<br>`TexturePack` | `Native` | `Native` | 本机 | 选择这个背包使用的材质包。「原生」即 MOD 自带的默认材质。（需重启游戏） |
| 背包生物群系<br>`BackpackBiome` | 北境平原 `Plains` | 无 `None`<br>青青草原 `Meadows`<br>黑暗林山 `BlackForest`<br>泥泞沼泽 `Swamp`<br>凛冽雪山 `Mountains`<br>北境平原 `Plains`<br>迷雾之地 `Mistlands`<br>灰烬之地 `Ashlands`<br>极北深境 `DeepNorth`<br>群系效果 1 `EffectBiome1`<br>群系效果 2 `EffectBiome2`<br>群系效果 3 `EffectBiome3`<br>群系效果 4 `EffectBiome4`<br>群系效果 5 `EffectBiome5` | 服务器 | 该背包获取效果所依据的生物群系。 |
| 背包尺寸 - 等级 1<br>`BackpackSizeLevel1` | `(3, 4)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 2<br>`BackpackSizeLevel2` | `(4, 4)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 3<br>`BackpackSizeLevel3` | `(5, 4)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 4<br>`BackpackSizeLevel4` | `(6, 4)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 显示状态效果<br>`ShowStatusEffect` | 开启 | 开关 | 本机 | 开关背包状态效果的显示。 |
| 自定义效果名称<br>`CustomEffectName` | 空文本 | 文本 | 本机 | 自定义效果名称。留空则使用默认效果名称。 |
| 重量倍率<br>`WeightMultiplier` | `0.5` | 0～1 | 服务器 | 背包内物品的重量乘以该值。设为 100% 或 1.0 表示不减重。 |
| 负重加成<br>`CarryBonus` | `25` | 0～300 | 服务器 | 佩戴背包时增加的最大负重（会乘以物品等级）。 |
| 每级护甲值<br>`ArmorPerLevel` | `1` | 0～50 | 服务器 | 背包每个品质等级提供的护甲值。 |
| 移动速度修正<br>`SpeedModifier` | `-0.15` | -1～0 | 服务器 | 佩戴背包时的移动速度降低幅度。 |
| 按等级调整速度倍率<br>`ScaleSpeedModifierByLevel` | 开启 | 开关 | 服务器 | 启用后，背包每提升一个品质等级就会降低速度修正（按等级均分）。停用后，速度修正在所有品质等级下保持不变。 |
| 制作站<br>`CraftingStation` | 熔炉 `Forge` | 禁用 `Disabled`<br>背包 `Inventory`<br>工作台 `Workbench`<br>坩埚 `Cauldron`<br>熔炉 `Forge`<br>工匠台 `ArtisanTable`<br>切石机 `StoneCutter`<br>法师台 `MageTable`<br>黑熔炉 `BlackForge`<br>料理台 `FoodPreparationTable`<br>药酒锅 `MeadKetill`<br>自定义 `Custom` | 服务器 | 可制作「背包：平原牦牛背包」的制作站。 |
| 自定义制作站<br>`CustomCraftingStation` | 空文本 | 文本 | 服务器 | 制作站选用 Custom 时填写对应制作站的预制体 ID。 |
| 制作站等级<br>`CraftingStationLevel` | `3` | 整数 | 服务器 | 制作「背包：平原牦牛背包」所需的制作站等级。 |
| 制作站最高等级<br>`MaximumCraftingStationLevel` | `7` | 整数 | 服务器 | 升级与维修「背包：平原牦牛背包」所需的最高制作站等级。 |
| 只需一种材料<br>`RequireOnlyOneResource` | 关闭 `Off` | `On` / `Off` | 服务器 | 制作「背包：平原牦牛背包」是否只需其中一种材料。 |
| 品质倍率<br>`QualityMultiplier` | `1` | 数值 | 服务器 | 制作「背包：平原牦牛背包」时，按材料品质提升产出数量。仅在「只需一种材料」开启时有效。 |
| 制作材料<br>`CraftingCosts` | `CapeLox:1,Tar:5,BlackMetal:5` | 文本 | 服务器 | 制作「背包：平原牦牛背包」的物品消耗。 |
| 升级材料<br>`UpgradingCosts` | `LoxPelt:2,BlackMetal:5` | 文本 | 服务器 | 升级「背包：平原牦牛背包」每级所需的物品消耗。 |
| 启用掉落<br>`DropsEnabled` | 关闭 | 开关 | 服务器 | 启用「背包：平原牦牛背包」掉落。 |
| 掉落来源<br>`DropsFrom` | `Goblin:0.002:1:,GoblinArcher:0.002:1:,GoblinBrute:0.002:1:,GoblinShaman:0.002:1:,Unbjorn:0.02:1:,GoblinKing:0.04:1:` | 文本 | 服务器 | 「背包：平原牦牛背包」的掉落来源生物。 |
| 按等级调整掉落数量<br>`AdjustDropCountByLevel` | 关闭 | 开关 | 服务器 | 启用掉落物的等级/星级倍率。 |
| 按世界难度调整掉落数量<br>`AdjustDropCountByWorldScaling` | 关闭 | 开关 | 服务器 | 启用掉落物的世界难度倍率。 |

<a id="g03-84"></a>

### 冒险背包 · 背包：探险者鬼火包

`[Inventory.Backpacks.BackpackExplorersWisppack]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 模型样式<br>`ModelStyle` | 现代 `Modern` | 现代 `Modern`<br>经典 `Classic` | 本机 | 选择这个背包的外观样式。「现代」模型更精细，「经典」沿用 MOD 最初的模型。（需重启游戏） |
| 材质包<br>`TexturePack` | `Native` | `Native` | 本机 | 选择这个背包使用的材质包。「原生」即 MOD 自带的默认材质。（需重启游戏） |
| 背包生物群系<br>`BackpackBiome` | 迷雾之地 `Mistlands` | 无 `None`<br>青青草原 `Meadows`<br>黑暗林山 `BlackForest`<br>泥泞沼泽 `Swamp`<br>凛冽雪山 `Mountains`<br>北境平原 `Plains`<br>迷雾之地 `Mistlands`<br>灰烬之地 `Ashlands`<br>极北深境 `DeepNorth`<br>群系效果 1 `EffectBiome1`<br>群系效果 2 `EffectBiome2`<br>群系效果 3 `EffectBiome3`<br>群系效果 4 `EffectBiome4`<br>群系效果 5 `EffectBiome5` | 服务器 | 该背包获取效果所依据的生物群系。 |
| 背包尺寸 - 等级 1<br>`BackpackSizeLevel1` | `(8, 2)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 2<br>`BackpackSizeLevel2` | `(5, 4)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 3<br>`BackpackSizeLevel3` | `(6, 4)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 4<br>`BackpackSizeLevel4` | `(7, 4)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 显示状态效果<br>`ShowStatusEffect` | 开启 | 开关 | 本机 | 开关背包状态效果的显示。 |
| 自定义效果名称<br>`CustomEffectName` | 空文本 | 文本 | 本机 | 自定义效果名称。留空则使用默认效果名称。 |
| 重量倍率<br>`WeightMultiplier` | `0.5` | 0～1 | 服务器 | 背包内物品的重量乘以该值。设为 100% 或 1.0 表示不减重。 |
| 负重加成<br>`CarryBonus` | `30` | 0～300 | 服务器 | 佩戴背包时增加的最大负重（会乘以物品等级）。 |
| 每级护甲值<br>`ArmorPerLevel` | `1` | 0～50 | 服务器 | 背包每个品质等级提供的护甲值。 |
| 移动速度修正<br>`SpeedModifier` | `-0.15` | -1～0 | 服务器 | 佩戴背包时的移动速度降低幅度。 |
| 按等级调整速度倍率<br>`ScaleSpeedModifierByLevel` | 开启 | 开关 | 服务器 | 启用后，背包每提升一个品质等级就会降低速度修正（按等级均分）。停用后，速度修正在所有品质等级下保持不变。 |
| 制作站<br>`CraftingStation` | 黑熔炉 `BlackForge` | 禁用 `Disabled`<br>背包 `Inventory`<br>工作台 `Workbench`<br>坩埚 `Cauldron`<br>熔炉 `Forge`<br>工匠台 `ArtisanTable`<br>切石机 `StoneCutter`<br>法师台 `MageTable`<br>黑熔炉 `BlackForge`<br>料理台 `FoodPreparationTable`<br>药酒锅 `MeadKetill`<br>自定义 `Custom` | 服务器 | 可制作「背包：探险背包」的制作站。 |
| 自定义制作站<br>`CustomCraftingStation` | 空文本 | 文本 | 服务器 | 制作站选用 Custom 时填写对应制作站的预制体 ID。 |
| 制作站等级<br>`CraftingStationLevel` | `1` | 整数 | 服务器 | 制作「背包：探险背包」所需的制作站等级。 |
| 制作站最高等级<br>`MaximumCraftingStationLevel` | `2` | 整数 | 服务器 | 升级与维修「背包：探险背包」所需的最高制作站等级。 |
| 只需一种材料<br>`RequireOnlyOneResource` | 关闭 `Off` | `On` / `Off` | 服务器 | 制作「背包：探险背包」是否只需其中一种材料。 |
| 品质倍率<br>`QualityMultiplier` | `1` | 数值 | 服务器 | 制作「背包：探险背包」时，按材料品质提升产出数量。仅在「只需一种材料」开启时有效。 |
| 制作材料<br>`CraftingCosts` | `CapeFeather:1,ScaleHide:5,Eitr:10` | 文本 | 服务器 | 制作「背包：探险背包」的物品消耗。 |
| 升级材料<br>`UpgradingCosts` | `ScaleHide:4,Eitr:2,Softtissue:5` | 文本 | 服务器 | 升级「背包：探险背包」每级所需的物品消耗。 |
| 启用掉落<br>`DropsEnabled` | 关闭 | 开关 | 服务器 | 启用「背包：探险背包」掉落。 |
| 掉落来源<br>`DropsFrom` | `Dverger:0.002:1:,DvergerMage:0.002:1:,DvergerMageFire:0.002:1:,DvergerMageIce:0.002:1:,DvergerMageSupport:0.002:1:,SeekerQueen:0.08:1:` | 文本 | 服务器 | 「背包：探险背包」的掉落来源生物。 |
| 按等级调整掉落数量<br>`AdjustDropCountByLevel` | 关闭 | 开关 | 服务器 | 启用掉落物的等级/星级倍率。 |
| 按世界难度调整掉落数量<br>`AdjustDropCountByWorldScaling` | 关闭 | 开关 | 服务器 | 启用掉落物的世界难度倍率。 |

<a id="g03-85"></a>

### 冒险背包 · 背包：烬护背包

`[Inventory.Backpacks.BackpackCinderwardPack]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 模型样式<br>`ModelStyle` | 现代 `Modern` | 现代 `Modern`<br>经典 `Classic` | 本机 | 选择这个背包的外观样式。「现代」模型更精细，「经典」沿用 MOD 最初的模型。（需重启游戏） |
| 材质包<br>`TexturePack` | `Native` | `Native` | 本机 | 选择这个背包使用的材质包。「原生」即 MOD 自带的默认材质。（需重启游戏） |
| 背包群系<br>`BackpackBiome` | 灰烬之地 `Ashlands` | 无 `None`<br>青青草原 `Meadows`<br>黑暗林山 `BlackForest`<br>泥泞沼泽 `Swamp`<br>凛冽雪山 `Mountains`<br>北境平原 `Plains`<br>迷雾之地 `Mistlands`<br>灰烬之地 `Ashlands`<br>极北深境 `DeepNorth`<br>群系效果 1 `EffectBiome1`<br>群系效果 2 `EffectBiome2`<br>群系效果 3 `EffectBiome3`<br>群系效果 4 `EffectBiome4`<br>群系效果 5 `EffectBiome5` | 服务器 | 这个背包从哪个群系获取效果。 |
| 背包尺寸 - 1 级<br>`BackpackSizeLevel1` | `(6, 4)` | 宽 × 高 | 服务器 | 背包尺寸（宽、高）。<br>除非你想把存档搞坏，宽度最多填 8。 |
| 背包尺寸 - 2 级<br>`BackpackSizeLevel2` | `(7, 4)` | 宽 × 高 | 服务器 | 背包尺寸（宽、高）。<br>除非你想把存档搞坏，宽度最多填 8。 |
| 背包尺寸 - 3 级<br>`BackpackSizeLevel3` | `(8, 4)` | 宽 × 高 | 服务器 | 背包尺寸（宽、高）。<br>除非你想把存档搞坏，宽度最多填 8。 |
| 背包尺寸 - 4 级<br>`BackpackSizeLevel4` | `(9, 4)` | 宽 × 高 | 服务器 | 背包尺寸（宽、高）。<br>除非你想把存档搞坏，宽度最多填 8。 |
| 显示状态效果<br>`ShowStatusEffect` | 开启 | 开关 | 本机 | 开关背包状态效果的显示。 |
| 自定义效果名<br>`CustomEffectName` | 空文本 | 文本 | 本机 | 自定义状态效果的名称，留空则用默认名称。 |
| 重量折算<br>`WeightMultiplier` | `0.5` | 0～1 | 服务器 | 背包里物品的重量按这个比例计算。设为 100%（1.0）就是不减重。 |
| 负重加成<br>`CarryBonus` | `35` | 0～300 | 服务器 | 背着背包时，负重上限增加这么多（再乘以物品等级）。 |
| 每级护甲<br>`ArmorPerLevel` | `1` | 0～50 | 服务器 | 背包每提升一级品质所提供的护甲值。 |
| 速度影响<br>`SpeedModifier` | `-0.15` | -1～0 | 服务器 | 背着背包会让你慢这么多。 |
| 减速随等级<br>`ScaleSpeedModifierByLevel` | 开启 | 开关 | 服务器 | 启用后，背包升级会减轻减速（按品质等级分摊）。禁用则各品质等级的减速都一样。 |
| 耐热性<br>`HeatResistance` | `0.1` | 0～0.25 | 服务器 | 每级物品品质提供的耐热。减轻岩浆伤害，延后沸水烫伤。对普通火焰灼烧无效。 |
| 制作站<br>`CraftingStation` | 黑熔炉 `BlackForge` | 禁用 `Disabled`<br>背包 `Inventory`<br>工作台 `Workbench`<br>坩埚 `Cauldron`<br>熔炉 `Forge`<br>工匠台 `ArtisanTable`<br>切石机 `StoneCutter`<br>法师台 `MageTable`<br>黑熔炉 `BlackForge`<br>料理台 `FoodPreparationTable`<br>药酒锅 `MeadKetill`<br>自定义 `Custom` | 服务器 | 在哪个制作站可以制作背包：烬护背包。 |
| 自定义制作站<br>`CustomCraftingStation` | 空文本 | 文本 | 服务器 | 制作站选用 Custom 时填写对应制作站的预制体 ID。 |
| 制作站等级<br>`CraftingStationLevel` | `3` | 整数 | 服务器 | 制作背包：烬护背包所需的制作站等级。 |
| 最高制作站等级<br>`MaximumCraftingStationLevel` | `4` | 整数 | 服务器 | 升级和修理背包：烬护背包所需的最高制作站等级。 |
| 只需一种材料<br>`RequireOnlyOneResource` | 关闭 `Off` | `On` / `Off` | 服务器 | 制作背包：烬护背包时，是否只要其中一种材料就够。 |
| 品质产量<br>`QualityMultiplier` | `1` | 数值 | 服务器 | 制作背包：烬护背包时，按材料的品质提高产出数量。仅在启用「只需一种材料」时有效。 |
| 制作材料<br>`CraftingCosts` | `CapeAsh:1,AskHide:6,FlametalNew:5,MorgenSinew:2` | 文本 | 服务器 | 制作背包：烬护背包所需的材料。 |
| 升级材料<br>`UpgradingCosts` | `AskHide:2,FlametalNew:3,CharredBone:5` | 文本 | 服务器 | 背包：烬护背包每升一级所需的材料。 |
| 启用掉落<br>`DropsEnabled` | 关闭 | 开关 | 服务器 | 开启背包：烬护背包的掉落。 |
| 掉落来源<br>`DropsFrom` | `Charred_Melee:0.002:1:,Charred_Archer:0.002:1:,Charred_Mage:0.002:1:,Charred_Twitcher:0.001:1:,Morgen:0.005:1:,Fader:0.08:1:` | 文本 | 服务器 | 哪些生物会掉落背包：烬护背包。 |
| 掉落随等级<br>`AdjustDropCountByLevel` | 关闭 | 开关 | 服务器 | 掉落数量受生物等级/星级影响。 |
| 掉落随世界强度<br>`AdjustDropCountByWorldScaling` | 关闭 | 开关 | 服务器 | 掉落数量受世界强度影响。 |

<a id="g03-86"></a>

### 冒险背包 · 背包：霜缚行囊

`[Inventory.Backpacks.BackpackFrostboundHaversack]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 模型样式<br>`ModelStyle` | 现代 `Modern` | 现代 `Modern`<br>经典 `Classic` | 本机 | 选择这个背包的外观样式。「现代」模型更精细，「经典」沿用 MOD 最初的模型。（需重启游戏） |
| 材质包<br>`TexturePack` | `Native` | `Native` | 本机 | 选择这个背包使用的材质包。「原生」即 MOD 自带的默认材质。（需重启游戏） |
| 背包群系<br>`BackpackBiome` | 极北深境 `DeepNorth` | 无 `None`<br>青青草原 `Meadows`<br>黑暗林山 `BlackForest`<br>泥泞沼泽 `Swamp`<br>凛冽雪山 `Mountains`<br>北境平原 `Plains`<br>迷雾之地 `Mistlands`<br>灰烬之地 `Ashlands`<br>极北深境 `DeepNorth`<br>群系效果 1 `EffectBiome1`<br>群系效果 2 `EffectBiome2`<br>群系效果 3 `EffectBiome3`<br>群系效果 4 `EffectBiome4`<br>群系效果 5 `EffectBiome5` | 服务器 | 这个背包从哪个群系获取效果。 |
| 背包尺寸 - 1 级<br>`BackpackSizeLevel1` | `(6, 4)` | 宽 × 高 | 服务器 | 背包尺寸（宽、高）。<br>除非你想把存档搞坏，宽度最多填 8。 |
| 背包尺寸 - 2 级<br>`BackpackSizeLevel2` | `(7, 4)` | 宽 × 高 | 服务器 | 背包尺寸（宽、高）。<br>除非你想把存档搞坏，宽度最多填 8。 |
| 背包尺寸 - 3 级<br>`BackpackSizeLevel3` | `(8, 4)` | 宽 × 高 | 服务器 | 背包尺寸（宽、高）。<br>除非你想把存档搞坏，宽度最多填 8。 |
| 背包尺寸 - 4 级<br>`BackpackSizeLevel4` | `(9, 4)` | 宽 × 高 | 服务器 | 背包尺寸（宽、高）。<br>除非你想把存档搞坏，宽度最多填 8。 |
| 显示状态效果<br>`ShowStatusEffect` | 开启 | 开关 | 本机 | 开关背包状态效果的显示。 |
| 自定义效果名<br>`CustomEffectName` | 空文本 | 文本 | 本机 | 自定义状态效果的名称，留空则用默认名称。 |
| 重量折算<br>`WeightMultiplier` | `0.5` | 0～1 | 服务器 | 背包里物品的重量按这个比例计算。设为 100%（1.0）就是不减重。 |
| 负重加成<br>`CarryBonus` | `40` | 0～300 | 服务器 | 背着背包时，负重上限增加这么多（再乘以物品等级）。 |
| 每级护甲<br>`ArmorPerLevel` | `1` | 0～50 | 服务器 | 背包每提升一级品质所提供的护甲值。 |
| 速度影响<br>`SpeedModifier` | `-0.15` | -1～0 | 服务器 | 背着背包会让你慢这么多。 |
| 减速随等级<br>`ScaleSpeedModifierByLevel` | 开启 | 开关 | 服务器 | 启用后，背包升级会减轻减速（按品质等级分摊）。禁用则各品质等级的减速都一样。 |
| 回气效果<br>`SecondWindEffect` | `Potion_stamina_medium` | 文本 | 服务器 | 背包达到 4 级后，血怒条充满时触发的状态效果。留空则不触发。Potion_stamina_medium 相当于 2 秒内回复 160 耐力。 |
| 制作站<br>`CraftingStation` | 黑熔炉 `BlackForge` | 禁用 `Disabled`<br>背包 `Inventory`<br>工作台 `Workbench`<br>坩埚 `Cauldron`<br>熔炉 `Forge`<br>工匠台 `ArtisanTable`<br>切石机 `StoneCutter`<br>法师台 `MageTable`<br>黑熔炉 `BlackForge`<br>料理台 `FoodPreparationTable`<br>药酒锅 `MeadKetill`<br>自定义 `Custom` | 服务器 | 在哪个制作站可以制作背包：霜缚行囊。 |
| 自定义制作站<br>`CustomCraftingStation` | 空文本 | 文本 | 服务器 | 制作站选用 Custom 时填写对应制作站的预制体 ID。 |
| 制作站等级<br>`CraftingStationLevel` | `4` | 整数 | 服务器 | 制作背包：霜缚行囊所需的制作站等级。 |
| 最高制作站等级<br>`MaximumCraftingStationLevel` | `4` | 整数 | 服务器 | 升级和修理背包：霜缚行囊所需的最高制作站等级。 |
| 只需一种材料<br>`RequireOnlyOneResource` | 关闭 `Off` | `On` / `Off` | 服务器 | 制作背包：霜缚行囊时，是否只要其中一种材料就够。 |
| 品质产量<br>`QualityMultiplier` | `1` | 数值 | 服务器 | 制作背包：霜缚行囊时，按材料的品质提高产出数量。仅在启用「只需一种材料」时有效。 |
| 制作材料<br>`CraftingCosts` | `CapeDeepNorth:1,MooseHide:6,MooseSinew:2,FrostCore:3` | 文本 | 服务器 | 制作背包：霜缚行囊所需的材料。 |
| 升级材料<br>`UpgradingCosts` | `MooseHide:3,MooseSinew:1,Ice:10` | 文本 | 服务器 | 背包：霜缚行囊每升一级所需的材料。 |
| 启用掉落<br>`DropsEnabled` | 关闭 | 开关 | 服务器 | 开启背包：霜缚行囊的掉落。 |
| 掉落来源<br>`DropsFrom` | `Moose:0.002:1:,JotunWarrior:0.002:1:,JotunWitch:0.002:1:,TrollFrost:0.01:1:,FrozenKing:0.08:1:` | 文本 | 服务器 | 哪些生物会掉落背包：霜缚行囊。 |
| 掉落随等级<br>`AdjustDropCountByLevel` | 关闭 | 开关 | 服务器 | 掉落数量受生物等级/星级影响。 |
| 掉落随世界强度<br>`AdjustDropCountByWorldScaling` | 关闭 | 开关 | 服务器 | 掉落数量受世界强度影响。 |

<a id="g03-87"></a>

### 冒险背包 · 背包：旧粗犷背包

`[Inventory.Backpacks.BackpackOldRuggedBackpack]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 背包生物群系<br>`BackpackBiome` | 无 `None` | 无 `None`<br>青青草原 `Meadows`<br>黑暗林山 `BlackForest`<br>泥泞沼泽 `Swamp`<br>凛冽雪山 `Mountains`<br>北境平原 `Plains`<br>迷雾之地 `Mistlands`<br>灰烬之地 `Ashlands`<br>极北深境 `DeepNorth`<br>群系效果 1 `EffectBiome1`<br>群系效果 2 `EffectBiome2`<br>群系效果 3 `EffectBiome3`<br>群系效果 4 `EffectBiome4`<br>群系效果 5 `EffectBiome5` | 服务器 | 该背包获取效果所依据的生物群系。 |
| 背包尺寸 - 等级 1<br>`BackpackSizeLevel1` | `(6, 3)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 显示状态效果<br>`ShowStatusEffect` | 开启 | 开关 | 本机 | 开关背包状态效果的显示。 |
| 自定义效果名称<br>`CustomEffectName` | 空文本 | 文本 | 本机 | 自定义效果名称。留空则使用默认效果名称。 |
| 重量倍率<br>`WeightMultiplier` | `0.5` | 0～1 | 服务器 | 背包内物品的重量乘以该值。设为 100% 或 1.0 表示不减重。 |
| 负重加成<br>`CarryBonus` | `25` | 0～300 | 服务器 | 佩戴背包时增加的最大负重（会乘以物品等级）。 |
| 每级护甲值<br>`ArmorPerLevel` | `1` | 0～50 | 服务器 | 背包每个品质等级提供的护甲值。 |
| 移动速度修正<br>`SpeedModifier` | `-0.15` | -1～0 | 服务器 | 佩戴背包时的移动速度降低幅度。 |
| 按等级调整速度倍率<br>`ScaleSpeedModifierByLevel` | 开启 | 开关 | 服务器 | 启用后，背包每提升一个品质等级就会降低速度修正（按等级均分）。停用后，速度修正在所有品质等级下保持不变。 |
| 防止冰冻/寒冷？<br>`PreventFreezingCold` | 关闭 | 开关 | 服务器 | 佩戴该背包可像披风一样抵御冰冻/寒冷。 |

<a id="g03-88"></a>

### 冒险背包 · 背包：旧极地背包

`[Inventory.Backpacks.BackpackOldArcticBackpack]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 背包生物群系<br>`BackpackBiome` | 无 `None` | 无 `None`<br>青青草原 `Meadows`<br>黑暗林山 `BlackForest`<br>泥泞沼泽 `Swamp`<br>凛冽雪山 `Mountains`<br>北境平原 `Plains`<br>迷雾之地 `Mistlands`<br>灰烬之地 `Ashlands`<br>极北深境 `DeepNorth`<br>群系效果 1 `EffectBiome1`<br>群系效果 2 `EffectBiome2`<br>群系效果 3 `EffectBiome3`<br>群系效果 4 `EffectBiome4`<br>群系效果 5 `EffectBiome5` | 服务器 | 该背包获取效果所依据的生物群系。 |
| 背包尺寸 - 等级 1<br>`BackpackSizeLevel1` | `(6, 3)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 显示状态效果<br>`ShowStatusEffect` | 开启 | 开关 | 本机 | 开关背包状态效果的显示。 |
| 自定义效果名称<br>`CustomEffectName` | 空文本 | 文本 | 本机 | 自定义效果名称。留空则使用默认效果名称。 |
| 重量倍率<br>`WeightMultiplier` | `0.5` | 0～1 | 服务器 | 背包内物品的重量乘以该值。设为 100% 或 1.0 表示不减重。 |
| 负重加成<br>`CarryBonus` | `45` | 0～300 | 服务器 | 佩戴背包时增加的最大负重（会乘以物品等级）。 |
| 每级护甲值<br>`ArmorPerLevel` | `1` | 0～50 | 服务器 | 背包每个品质等级提供的护甲值。 |
| 移动速度修正<br>`SpeedModifier` | `-0.15` | -1～0 | 服务器 | 佩戴背包时的移动速度降低幅度。 |
| 按等级调整速度倍率<br>`ScaleSpeedModifierByLevel` | 开启 | 开关 | 服务器 | 启用后，背包每提升一个品质等级就会降低速度修正（按等级均分）。停用后，速度修正在所有品质等级下保持不变。 |
| 防止冰冻/寒冷？<br>`PreventFreezingCold` | 开启 | 开关 | 服务器 | 佩戴该背包可像披风一样抵御冰冻/寒冷。 |

<a id="g03-89"></a>

### Cheb’s Necromancy · 联动背包

`[Inventory.Backpacks.BackpackItemFriendlyskeletonwandSpectralshroudBackpack]`　**需加载 Cheb’s Necromancy 联动资源**

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 背包生物群系<br>`BackpackBiome` | 黑暗林山、群系效果 1 `BlackForest, EffectBiome1` | 无 `None`<br>青青草原 `Meadows`<br>黑暗林山 `BlackForest`<br>泥泞沼泽 `Swamp`<br>凛冽雪山 `Mountains`<br>北境平原 `Plains`<br>迷雾之地 `Mistlands`<br>灰烬之地 `Ashlands`<br>极北深境 `DeepNorth`<br>群系效果 1 `EffectBiome1`<br>群系效果 2 `EffectBiome2`<br>群系效果 3 `EffectBiome3`<br>群系效果 4 `EffectBiome4`<br>群系效果 5 `EffectBiome5` | 服务器 | 该背包获取效果所依据的生物群系。 |
| 显示状态效果<br>`ShowStatusEffect` | 开启 | 开关 | 本机 | 开关背包状态效果的显示。 |
| 自定义效果名称<br>`CustomEffectName` | 空文本 | 文本 | 本机 | 自定义效果名称。留空则使用默认效果名称。 |
| 重量倍率<br>`WeightMultiplier` | `20` | 0～1 | 服务器 | 背包内物品的重量倍率。兼容代码的初始值 20 超出注册上限 1，实际生效值需在加载联动资源后核对。 |
| 负重加成<br>`CarryBonus` | `0` | 0～300 | 服务器 | 佩戴背包时增加的最大负重（会乘以物品等级）。 |
| 每级护甲值<br>`ArmorPerLevel` | `1` | 0～50 | 服务器 | 背包每个品质等级提供的护甲值。 |
| 移动速度修正<br>`SpeedModifier` | `0` | -1～0 | 服务器 | 佩戴背包时的移动速度降低幅度。 |
| 按等级调整速度倍率<br>`ScaleSpeedModifierByLevel` | 开启 | 开关 | 服务器 | 启用后，背包每提升一个品质等级就会降低速度修正（按等级均分）。停用后，速度修正在所有品质等级下保持不变。 |
| 制作站<br>`CraftingStation` | 自定义 `Custom` | 禁用 `Disabled`<br>背包 `Inventory`<br>工作台 `Workbench`<br>坩埚 `Cauldron`<br>熔炉 `Forge`<br>工匠台 `ArtisanTable`<br>切石机 `StoneCutter`<br>法师台 `MageTable`<br>黑熔炉 `BlackForge`<br>料理台 `FoodPreparationTable`<br>药酒锅 `MeadKetill`<br>自定义 `Custom` | 服务器 | 可制作「联动背包」的制作站。 |
| 自定义制作站<br>`CustomCraftingStation` | `piece_workbench` | 文本 | 服务器 | 制作站选用 Custom 时填写对应制作站的预制体 ID。 |
| 制作站等级<br>`CraftingStationLevel` | `1` | 整数 | 服务器 | 制作「联动背包」所需的制作站等级。 |
| 制作站最高等级<br>`MaximumCraftingStationLevel` | `4` | 整数 | 服务器 | 升级与维修「联动背包」所需的最高制作站等级。 |
| 只需一种材料<br>`RequireOnlyOneResource` | 关闭 `Off` | `On` / `Off` | 服务器 | 制作「联动背包」是否只需其中一种材料。 |
| 品质倍率<br>`QualityMultiplier` | `1` | 数值 | 服务器 | 制作「联动背包」时，按材料品质提升产出数量。仅在「只需一种材料」开启时有效。 |
| 制作材料<br>`CraftingCosts` | `ChebGonaz_SpectralShroud:1,TrollHide:5` | 文本 | 服务器 | 制作「联动背包」的物品消耗。 |
| 升级材料<br>`UpgradingCosts` | `Chain:1,TrollHide:5` | 文本 | 服务器 | 升级「联动背包」每级所需的物品消耗。 |
| 启用掉落<br>`DropsEnabled` | 关闭 | 开关 | 服务器 | 启用「联动背包」掉落。 |
| 掉落来源<br>`DropsFrom` | `ChebGonaz_GuardianWraith:0.002:1:` | 文本 | 服务器 | 「联动背包」的掉落来源生物。 |
| 按等级调整掉落数量<br>`AdjustDropCountByLevel` | 关闭 | 开关 | 服务器 | 启用掉落物的等级/星级倍率。 |
| 按世界难度调整掉落数量<br>`AdjustDropCountByWorldScaling` | 关闭 | 开关 | 服务器 | 启用掉落物的世界难度倍率。 |
| 背包尺寸 - 等级 1<br>`BackpackSizeLevel1` | `(3, 3)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 2<br>`BackpackSizeLevel2` | `(4, 3)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 3<br>`BackpackSizeLevel3` | `(5, 3)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |
| 背包尺寸 - 等级 4<br>`BackpackSizeLevel4` | `(6, 3)` | 宽 × 高 | 服务器 | 背包尺寸（宽 × 高）。<br>宽度最大为 8，再大就可能出问题。 |

<a id="g03-90"></a>

### Cheb’s Necromancy · 护甲效果

`[Inventory.Backpacks.EffectNecromancyArmorEffect]`　**需加载 Cheb’s Necromancy 联动资源**

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用效果<br>`EffectEnabled` | 开启 | 开关 | 服务器 | 启用 Cheb’s Necromancy 联动背包提供的护甲套装效果。 |
| 生效品质等级：效果生物群系 1<br>`EffectiveQualityLevelEffectBiome1` | `1` | 0～5 | 服务器 | 背包产生该效果所需的品质等级。设为 0 则该生物群系不生效。 |

<a id="t04"></a>

## 04 建造与蓝图

共 272 项　[返回分类目录](#index)

[建造与范围维修](#g04-01) · [蓝图](#g04-02) · [工作台范围与遮蔽](#g04-03) · [手动与网格吸附](#g04-04) · [额外吸附点](#g04-05) · [建造相机](#g04-06)

[相机照明与驱雾](#g04-07) · [相机控制与提示](#g04-08) · [蓝图建造 · 服务器设置](#g04-09) · [蓝图建造 · 蓝图](#g04-10) · [蓝图建造 · 目录](#g04-11) · [蓝图建造 · 按键绑定](#g04-12)

[蓝图建造 · 规划](#g04-13) · [蓝图建造 · 视觉](#g04-14) · [地形锄头 · 通用设置](#g04-15) · [地形锄头 · 锄头半径设置](#g04-16) · [地形锄头 · 地形重置设置](#g04-17) · [地形锄头 · 坡道设置](#g04-18)

[地形锄头 · 道路设置](#g04-19) · [地形锄头 · 河流设置](#g04-20) · [地形锄头 · 地形整修缩放设置](#g04-21) · [地形锄头 · 农田网格设置](#g04-22) · [地形锄头 · 高度图设置](#g04-23) · [地形锄头 · 命令设置](#g04-24)

[地形锄头 · 杂项设置](#g04-25) · [地形锄头 · 土墙设置](#g04-26) · [地形锄头 · 壕沟设置](#g04-27) · [地形锄头 · 水生动植物设置](#g04-28) · [更多原版建筑部件](#g04-29) · [工具锤整合](#g04-30)

[增强建造菜单](#g04-31) · [地形工具](#g04-32) · [地形工具 · 锄头](#g04-33) · [地形工具 · 铲子](#g04-34) · [地形工具 · 耕耘机](#g04-35) · [家具搬移](#g04-36)

<a id="g04-01"></a>

### 建造与范围维修

`[Building]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 建筑不受雨水损耗<br>`NoRainDamage` | 关闭 | 开关 | 服务器 | 没有屋顶的建筑淋雨也不会损耗。缺少支撑而倒塌由结构完整性选项处理。 |
| 忽略结构稳定性<br>`IgnoreStructuralIntegrity` | 关闭 | 开关 | 服务器 | 允许无支撑建造。关闭后失去支撑的建筑件可能倒塌，修改前请备份世界。 |
| 在禁止建造区域建造<br>`BuildInNoBuildZones` | 关闭 | 开关 | 服务器 | 在商人周围等禁止建造的地方（“这片区域的神秘力量阻止了你”）也能放置、拆除建筑和修整地形。其他玩家的守护石保护仍然有效。只对开启的玩家生效。 |
| 无建造成本<br>`NoBuildCost` | 关闭 | 开关 | 服务器 | 无需材料即可建造，与世界设置中的“无建造成本”相同。仍需学会配方并靠近工作台。开启期间拆除的建筑不会返还材料。只对开启的玩家生效。 |
| 无制作成本<br>`NoCraftCost` | 关闭 | 开关 | 服务器 | 无需材料即可制作和升级物品。仍需学会配方并满足工作台等级。只对开启的玩家生效。 |
| 锄头和耕耘机范围<br>`TerrainToolRadius` | `100` | 50～300 | 服务器 | 锄头、耕耘机等改造地面的工具的作业范围（%）。100 为原版，200 为两倍宽。用镐挖掘不变。 |
| 倾斜建筑块<br>`BuildTilt` | 关闭 | 开关 | 服务器 | 按住修饰键并滚动滚轮，可前后或左右倾斜建筑块。每格 22.5 度。 |
| 前后倾斜键<br>`TiltKeyX` | `LeftControl` | 快捷键 | 本机 | 建造时按住此键并滚动滚轮，调整前后倾角。 |
| 左右倾斜键<br>`TiltKeyZ` | `LeftAlt` | 快捷键 | 本机 | 建造时按住此键并滚动滚轮，调整左右倾角。 |
| 重置倾斜键<br>`TiltResetKey` | `K` | 快捷键 | 本机 | 清除当前预览建筑件的额外倾角。 |
| 返还全部建筑材料<br>`ReturnAllBuildMaterials` | 关闭 | 开关 | 服务器 | 用锤子拆除建筑时返还通常不可回收的材料，如树脂。免费建造等情况仍保留原有限制。 |

`[Building.Repair]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 范围修理半径（米，0 = 原版）<br>`RangeMeters` | `15` | 0～30 | 服务器 | 按距离从近到远维修，每件分别消耗耐力和工具耐久。半径设为 0 时使用原版维修。 |

<a id="g04-02"></a>

### 蓝图

`[Building.Blueprint]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 蓝图工具<br>`BlueprintEnabled` | 关闭 | 开关 | 服务器 | 复制有权限访问的建筑布局，在其他位置重建。原建筑保留，容器内物品和所有权不会复制。 |
| 复制蓝图快捷键<br>`BlueprintCopyKey` | `F7` | 快捷键 | 本机 | 打开范围选择，确认选中建筑后复制。 |
| 粘贴蓝图快捷键<br>`BlueprintPasteKey` | `F8` | 快捷键 | 本机 | 打开本机简易蓝图列表，选择、重命名、删除或旋转预览后放置。 |
| 复制半径（米）<br>`BlueprintRadius` | `30` | 5～100 | 服务器 | 以玩家位置为中心，选取此水平距离内的建筑件。 |
| 向上高度（米）<br>`BlueprintUp` | `30` | 5～100 | 服务器 | 限制复制范围在玩家上方的高度。 |
| 向下深度（米）<br>`BlueprintDown` | `15` | 5～100 | 服务器 | 限制复制范围在玩家下方的深度，包含地基时可适当增大。 |
| 每帧放置数量<br>`BlueprintPiecesPerFrame` | `20` | 1～200 | 服务器 | 粘贴大蓝图时每帧生成的建筑件数量。调低可减少卡顿。 |
| 粘贴的建筑永不倒塌<br>`BlueprintNoCollapse` | 开启 | 开关 | 服务器 | 记录在物件数据中，因此重新加载后依然有效。你自己搭建的建筑不受影响。 |
| 同时复制地形<br>`BlueprintCopyTerrain` | 开启 | 开关 | 服务器 | 把新位置的地面整平成与原处相同。在半径内每 1 米取样一次。 |

<a id="g04-03"></a>

### 工作台范围与遮蔽

`[Building.Stations]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 自定义工作台范围<br>`StationRangeEnabled` | 关闭 | 开关 | 服务器 | 对工作台、锻造台等都生效。阻止怪物刷新的区域也会一同扩大，因此不必到处补建工作台。 |
| 工作台建造半径（米）<br>`StationBuildRange` | `50` | 10～100 | 服务器 | 启用自定义工作台范围后生效，原版半径为 10 米。 |

`[Building.Shelter]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 设施无需屋顶也能使用<br>`NoRoofNeeded` | 关闭 | 开关 | 服务器 | 工作台、锻造台、熔炼炉和发酵桶不再需要屋顶。火源等其他条件保持不变。 |

<a id="g04-04"></a>

### 手动与网格吸附

`[Building.Snapping.Global]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 原版手动吸附<br>`VanillaManualSnapping` | 关闭 | 开关 | 服务器 | 是否保留游戏原生的手动吸附操作，避免与额外吸附快捷键冲突。 |

`[Building.Snapping.ManualSnapping]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 切换精确吸附<br>`ToggleManualPlusSnapMode` | `CapsLock` | 按键 | 本机 | 在建造时进入或退出可逐个选择两端吸附点的模式。 |
| 切换手动吸附<br>`ToggleManualSnapMode` | `F3` | 按键 | 本机 | 在建造时切换手动选择最近吸附点的模式。 |
| 切换网格吸附<br>`ToggleGridSnapMode` | `F4` | 按键 | 本机 | 在建造时开启或关闭按网格对齐。 |
| 切换网格间距<br>`CycleGridSnapPrecision` | `Q` | 按键 | 本机 | 使用网格吸附时，依次切换可用的间距。 |
| 自定义网格间距<br>`CustomGridSnapPrecisionList` | 空文本 | 文本 | 服务器 | 按切换顺序填入正数，用英文逗号分隔，如 0.25,0.5,1。留空使用内置间距。 |
| 切换待放置件吸附点<br>`IteratePlacingPieceSnapPoints` | `Q` | 按键 | 本机 | 切换当前建造预览件上的吸附点。 |
| 切换目标件吸附点<br>`IterateTargetedPiecePoints` | `E` | 按键 | 本机 | 切换鼠标所指建筑件上的吸附点。 |
| 反向切换修饰键<br>`ReverseCyclingDirection` | `LeftShift` | 按键 | 本机 | 按住此键切换吸附点时，按相反顺序循环。 |
| 更换建筑件后重置<br>`ResetSnapsOnNewPiece` | 关闭 | 开关 | 本机 | 更换预览件时将已选吸附点恢复为自动选择。 |
| 模式提示位置<br>`NotificationType` | 居中 `Center` | 左上 `TopLeft`<br>居中 `Center` | 本机 | 选择切换吸附模式时提示在游戏界面中的显示位置。 |

<a id="g04-05"></a>

### 额外吸附点

`[Building.Snapping.ExtraSnapPoints]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用额外吸附点<br>`ExtraSnapPoints` | 开启 | 开关 | 服务器 | 按各形状开关为建筑件添加吸附点。关闭后保留建筑件原有的吸附点。 |
| 直线构件吸附点<br>`ExtraSnapPointsLine` | 开启 | 开关 | 服务器 | 开启额外吸附点后，为直线构件添加更多对齐位置。 |
| 三角构件吸附点<br>`ExtraSnapPointsTriangle` | 开启 | 开关 | 服务器 | 开启额外吸附点后，为三角构件添加更多对齐位置。 |
| 矩形平面吸附点<br>`ExtraSnapPoints2DRectangle` | 开启 | 开关 | 服务器 | 开启额外吸附点后，为矩形平面添加更多对齐位置。 |
| 屋顶吸附点<br>`ExtraSnapPointsRoofTop` | 开启 | 开关 | 服务器 | 开启额外吸附点后，为屋顶添加更多对齐位置。 |
| 地形工具吸附点<br>`ExtraSnapPointsTerrain` | 关闭 | 开关 | 服务器 | 开启额外吸附点后，为地形工具添加更多对齐位置。 |
| 排除的建筑件<br>`ExcludedPrefabs` | 空文本 | 文本 | 服务器 | 填写不添加额外吸附点的预制体名，用英文逗号分隔。留空不排除。 |

<a id="g04-06"></a>

### 建造相机

`[Building.Camera.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用建造相机<br>`Enabled` | 开启 | 开关 | 服务器 | 允许使用快捷键进入独立建造视角，支持自定义建造锤。 |
| 距角色最远距离（米）<br>`DistanceCanBuildFromAvatar` | `100` | 数值 | 服务器 | 建造相机模式下，限制建造和维修位置到角色的距离。 |
| 距工作台最远距离（米）<br>`DistanceCanBuildFromWorkbench` | `100` | 数值 | 服务器 | 限制相机与工作台等设施的距离，不改变工作台本身的实际半径。 |
| 资源拾取距离（米）<br>`ResourcePickupRange` | `10` | 数值 | 服务器 | 允许从建造相机附近拾取物品的距离，仍受舒适度限制。 |
| 相机活动范围倍率<br>`CameraRangeMultiplier` | `1` | 数值 | 服务器 | 相机相对工作台可移动的范围，1 表示使用工作台范围。 |
| 相机移动速度倍率<br>`CameraMoveSpeedMultiplier` | `3` | 数值 | 本机 | 调整建造相机的平移速度，数值越大移动越快。 |
| 相机离地高度（米）<br>`CameraTerrainClearance` | `1` | 0.1～2 | 本机 | 贴近地面移动时，镜头与地形之间保留的最小距离。 |
| 舒适度限制方式<br>`RestrictionMode` | 仅拾取时检查 `CameraPickUpNeedsCoziness` | 关闭 `Off`<br>进入相机时检查 `CameraNeedsCoziness`<br>仅拾取时检查 `CameraPickUpNeedsCoziness` | 服务器 | Off 不限制，CameraNeedsCoziness 进入相机时检查，CameraPickUpNeedsCoziness 仅拾取时检查。 |
| 最低舒适度<br>`MinimumComfortLevel` | `1` | 1～30 | 服务器 | 需要检查舒适度时，角色所在位置必须达到此等级。 |
| 按世界方向移动<br>`MoveWithRespectToWorld` | 关闭 `Off` | `On` / `Off` | 本机 | 开启后移动按世界坐标计算，关闭后随镜头朝向移动。 |

`[Building.Camera.Hotkeys]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 切换建造相机<br>`ToggleBuildMode` | `B` | 快捷键 | 本机 | 持建造工具时按此键进入或退出建造相机，默认 B。 |

<a id="g04-07"></a>

### 相机照明与驱雾

`[Building.Camera.Mist]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 驱雾效果跟随相机<br>`DemisterFollowCamera` | 开启 `On` | `On` / `Off` | 服务器 | 开启后让驱雾效果随建造相机移动。 |
| 驱雾范围倍率<br>`DemisterRangeMultiplier` | `2.5` | 数值 | 服务器 | 调整建造相机的驱雾半径，1 保持原范围。 |

`[Building.Camera.HelmetLight]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 头灯跟随相机<br>`FollowDvergrCircletLight` | 开启 `On` | `On` / `Off` | 本机 | 进入建造相机后，让已装备的矮人头环照向相机方向。 |
| 头灯前后偏移<br>`CameraLightForwardBackOffset` | `0.65` | -5～5 | 本机 | 沿相机前方移动光源，负值向后。 |
| 头灯上下偏移<br>`CameraLightUpDownOffset` | `-0.08` | -5～5 | 本机 | 沿相机上方移动光源，负值向下。 |
| 头灯左右偏移<br>`CameraLightLeftRightOffset` | `0` | -5～5 | 本机 | 沿相机右侧移动光源，负值向左。 |
| 头灯亮度倍率<br>`CameraLightIntensityMultiplier` | `1` | 0～5 | 本机 | 相对于原始亮度的倍数，1 保持原亮度。 |
| 头灯照明距离倍率<br>`CameraLightRangeMultiplier` | `1` | 0～5 | 本机 | 调整头灯跟随相机时的照明范围，1 保持原范围。 |
| 头灯颜色<br>`CameraLightColor` | `Original` | 文本 | 本机 | Original 使用原色，也可填写十六进制颜色值，如 #FFD27FFF。 |
| 头灯阴影<br>`CameraLightShadows` | 原版 `Original` | 原版 `Original`<br>关闭 `Off`<br>硬阴影 `Hard`<br>软阴影 `Soft` | 本机 | Original 沿用原设置，Off 关闭，Hard 使用硬阴影，Soft 使用柔和阴影。 |

<a id="g04-08"></a>

### 相机控制与提示

`[Building.Camera.HUD]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 拾取提示横向位置<br>`PickupBlockedHUDX` | `0.3` | 0～1 | 本机 | 设定无法拾取时提示在屏幕上的水平位置。 |
| 拾取提示纵向位置<br>`PickupBlockedHUDY` | `0.3` | 0～1 | 本机 | 设定无法拾取时提示在屏幕上的垂直位置。 |
| 拾取提示字号<br>`PickupBlockedHUDFontSize` | `19` | 12～32 | 本机 | 调整建造相机中无法拾取物品时的提示文字大小。 |

`[Building.Camera.Controls]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 手柄水平反转<br>`InvertControllerLookHorizontal` | 关闭 `Off` | `On` / `Off` | 本机 | 反转建造相机的手柄左右视角输入。 |
| 手柄垂直反转<br>`InvertControllerLookVertical` | 关闭 `Off` | `On` / `Off` | 本机 | 反转建造相机的手柄上下视角输入。 |
| 鼠标水平反转<br>`InvertMouseLookHorizontal` | 关闭 `Off` | `On` / `Off` | 本机 | 反转建造相机的鼠标左右视角输入。 |
| 鼠标垂直反转<br>`InvertMouseLookVertical` | 关闭 `Off` | `On` / `Off` | 本机 | 反转建造相机的鼠标上下视角输入。 |

<a id="g04-09"></a>

### 蓝图建造 · 服务器设置

`[Building.Plans.ServerSettings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 允许蓝图符文<br>`AllowBlueprintRune` | 开启 | 开关 | 服务器 | 允许玩家使用蓝图符文。管理员始终可以使用。 |
| 允许直接建造<br>`AllowDirectBuild` | 关闭 | 开关 | 服务器 | 允许玩家跳过材料直接放置完整建筑。管理员始终可以使用。 |
| 允许地形工具<br>`AllowTerrainTools` | 关闭 | 开关 | 服务器 | 允许使用地形修改工具及蓝图中的地形数据。管理员始终可以使用。 |
| 允许服务端蓝图<br>`AllowServersideBlueprints` | 关闭 | 开关 | 服务器 | 允许在本服务器共享蓝图。 |
| 允许客户端用界面开关键<br>`AllowClientsToUseTheGUIToggleKey` | 开启 | 开关 | 服务器 | 允许玩家用快捷键打开蓝图市场。管理员始终可以使用。 |
| 排除的规划对象<br>`ExcludedPlanPrefabs` | `AltarPrefab,FloatingIslandMO` | 文本 | 服务器 | 用英文逗号分隔禁止规划的预制体名。管理员不受限制。 |

<a id="g04-10"></a>

### 蓝图建造 · 蓝图

`[Building.Plans.Blueprints]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 默认建造模式<br>`DefaultBuildMode` | 规划 `Planned` | 规划 `Planned`<br>直接 `Direct` | 本机 | Planned 为规划，Direct 为直接建造。按住 Ctrl 临时切换模式。直接建造需要服务器许可。 |
| 直接建造时耐久最大化<br>`UnlimitedHealth` | 关闭 | 开关 | 服务器 | 直接建成蓝图时，把建筑部件的耐久直接设为最大值。 |
| 放置距离<br>`PlaceDistance` | `50` | 8～80 | 服务器 | 使用蓝图符文时的放置距离。 |
| 地形平滑<br>`TerrainSmoothing` | `0.5` | 0～1 | 服务器 | 按住平滑修饰键平整地面时，地形工具的平滑强度。 |
| 镜头偏移步进<br>`CameraOffsetIncrement` | `2` | 数值 | 本机 | 按住镜头修饰键滚动滚轮时，镜头高度的改变量。 |
| 反转镜头偏移滚动<br>`InvertCameraOffsetScroll` | 关闭 | 开关 | 本机 | 反转镜头偏差的滚轮方向。 |
| 放置偏移步进<br>`PlacementOffsetIncrement` | `0.1` | 数值 | 本机 | 按住修饰键滚动滚轮时，放置高度的改变量。 |
| 反转高度调整滚动<br>`InvertPlacementHeightChangeScroll` | 关闭 | 开关 | 本机 | 反转放置偏差的滚轮方向。 |
| 选择步进<br>`SelectionIncrement` | `1` | 数值 | 本机 | 滚动滚轮时选择半径的增量。 |
| 反转选择滚动<br>`InvertSelectionScroll` | 关闭 | 开关 | 本机 | 反转选择范围的滚轮方向。 |
| 旋转步进<br>`RotationIncrement` | `5` | 整数 | 本机 | 滚动滚轮时所选内容的旋转角度增量。 |
| 反转旋转滚动<br>`InvertRotationScroll` | 关闭 | 开关 | 本机 | 反转旋转角度的滚轮方向。 |
| 连通判定边距<br>`SelectionConnectedCheckMargin` | `0.01` | 数值 | 服务器 | 判定部件之间是否相连时，向外延伸检测的距离。 |
| 显示边界网格<br>`ShowTheTransformBoundGrid` | 关闭 | 开关 | 本机 | 在蓝图外围显示一圈网格，方便看清蓝图的边界。 |
| 启用悬浮提示<br>`TooltipEnabled` | 开启 | 开关 | 本机 | 显示蓝图部件的悬浮提示，里面带有更大的缩略图。 |
| 提示框颜色<br>`TooltipColor` | `#212121A6` | 颜色 RGBA | 本机 | 设置蓝图部件悬浮提示的背景颜色。 |
| 显示材料消耗<br>`ShowMaterialCost` | 开启 | 开关 | 本机 | 在图纸的部件说明里显示建造所需的材料。清单较长时可能塞不进建造界面。 |
| 撤销队列名<br>`UndoQueueName` | `blueprintqueue` | 文本 | 本机 | bp.undo 和 bp.redo 使用的本机撤销队列，可与兼容模组共用。改名后请重启游戏。 |
| 文件名加玩家前缀<br>`AddPlayerPrefixToFileName` | 开启 | 开关 | 本机 | 用该角色创建的蓝图文件，文件名前面会加上当前角色名。 |
| 镜像旋转覆盖<br>`MirrorRotationOverrides` | 空文本 | 文本 | 服务器 | 按预制体名和角度设置镜像旋转，例如 woodwall:180。可用角度为 0、90、180、270，多个规则用英文逗号分隔。 |

<a id="g04-11"></a>

### 蓝图建造 · 目录

`[Building.Plans.Directories]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 搜索目录<br>`SearchDirectory` | `.` | 文本 | 本机 | 扫描蓝图和 vbuild 文件时的根目录（含子目录），填相对路径时以 valheim.exe 所在位置为基准。 |
| 保存目录<br>`SaveDirectory` | `BepInEx/config/PlanBuild/blueprints` | 文本 | 本机 | 保存蓝图文件的目录，填相对路径时以 valheim.exe 所在位置为基准。 |

<a id="g04-12"></a>

### 蓝图建造 · 按键绑定

`[Building.Plans.Keybindings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 蓝图市场界面开关键<br>`BlueprintMarketplaceGUIToggleKey` | `End` | 按键 | 本机 | 打开蓝图市场界面的快捷键。 |
| Shift 修饰键<br>`ShiftModifier` | `LeftShift` | 按键 | 本机 | 第一个修饰键，用来改变各种工具的行为（默认为左 Shift）。 |
| Ctrl 修饰键<br>`CtrlModifier` | `LeftControl` | 按键 | 本机 | 第二个修饰键，用来改变各种工具的行为（默认为左 Ctrl）。 |
| Alt 修饰键<br>`AltModifier` | `LeftAlt` | 按键 | 本机 | 第三个修饰键，用来改变各种工具的行为（默认为左 Alt）。 |
| 切换<br>`Toggle` | `Q` | 按键 | 本机 | 在各种工具上切换模式的按键。 |
| 镜像<br>`Mirror` | `H` | 按键 | 本机 | 单独按下镜像预览，按住 Ctrl 修饰键再按此键时创建镜像副本。本地蓝图会生成文件，其余蓝图会复制到剪贴板。 |

<a id="g04-13"></a>

### 蓝图建造 · 规划

`[Building.Plans.Plans]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 规划未知部件<br>`PlanUnknownPieces` | 关闭 | 开关 | 服务器 | 显示全部图纸，包括你还没解锁的部件。 |
| 规划图腾建造半径<br>`PlanTotemBuildRadius` | `30` | 数值 | 服务器 | 规划图腾的建造作用范围。 |
| 规划图腾粒子特效<br>`PlanTotemParticleEffects` | 开启 | 开关 | 本机 | 用规划图腾建造部件时显示粒子特效。 |

<a id="g04-14"></a>

### 蓝图建造 · 视觉

`[Building.Plans.Visual]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 幻影半透明放置<br>`TransparentGhostPlacement` | 开启 | 开关 | 本机 | 给正在放置的半透明预览件套用图纸效果。 |
| 支撑不足时的颜色<br>`UnsupportedColor` | `#FFFFFF1A` | 颜色 RGBA | 本机 | 支撑不足的图纸部件显示的颜色。 |
| 支撑充足时的颜色<br>`SupportedColor` | `#FFFFFF80` | 颜色 RGBA | 本机 | 支撑充足的图纸部件显示的颜色。 |
| 透明度<br>`Transparency` | `0.3` | 0～1 | 本机 | 额外叠加的透明度，方便微调。 |
| 规划图腾发光颜色<br>`PlanTotemGlowColor` | `#00FFFFFF` | 颜色 RGBA | 本机 | 规划图腾上发光线条的颜色。 |

<a id="g04-15"></a>

### 地形锄头 · 通用设置

`[Building.Hoe.GeneralSettings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用地形锄头<br>`EnablePlugin` | 开启 | 开关 | 服务器 | 启用独立工具「泥锄」。可在 1 级工作台用 1 木材和 1 石头制作，原版锄头仍可使用。 |
| 启用状态效果<br>`EnableStatusEffect` | 关闭 | 开关 | 服务器 | 使用锄头时启用状态效果。 |
| 启用清除林木工具<br>`EnableClearForestryTool` | 关闭 | 开关 | 服务器 | 在「涂刷」分类的「清除杂物」之后添加「清除林木」部件。<br>它会移除刷圈内的树木、树桩、灌木、岩石、小石块和可采集物，效果类似 remove_forestry 控制台命令。不掉落任何东西。 |
| 启用种植分类<br>`EnablePlantingCategory` | 开启 | 开关 | 服务器 | 给泥锄添加一个种植分类，包含耕地耙的种子和树苗，也包括其他 MOD 加到耕地耙里的那些。用锄头种植会像耕地耙一样提升耕作技能。下次装备锄头时生效。 |
| 启用景观缩放<br>`EnableScaling` | 关闭 | 开关 | 服务器 | 允许用泥锄放置地形整修部件时改变其尺寸。<br>已放置的部件无论如何都保持原尺寸。 |
| 在工具说明中显示快捷键<br>`ShowHotkeysInToolDescriptions` | 开启 | 开关 | 本机 | 在所选部件信息旁的面板中显示每个 泥锄 工具的快捷键（按本配置中的设置）。 |

<a id="g04-16"></a>

### 地形锄头 · 锄头半径设置

`[Building.Hoe.HoeRadiusSettings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 使用滚轮<br>`UseScrollWheel` | 开启 | 开关 | 本机 | 使用滚轮调整半径。 |
| 滚轮每格的调整量<br>`ScrollWheelScale` | `0.3` | 0.1～1 | 本机 | 每滚动一格调整的半径（米）。 |
| 滚轮修饰键<br>`ScrollModKey` | `LeftAlt` | 按键 | 本机 | 允许使用滚轮调整所需的修饰键。 |
| 增大快捷键<br>`IncreaseHotKey` | `Equals` | 按键 | 本机 | 增大半径的快捷键。 |
| 减小快捷键<br>`DecreaseHotKey` | `Minus` | 按键 | 本机 | 减小半径的快捷键。 |
| 快捷键每次调整量<br>`HotkeyScale` | `0.3` | 0.1～1 | 本机 | 每按一次快捷键调整的半径（米）。 |

<a id="g04-17"></a>

### 地形锄头 · 地形重置设置

`[Building.Hoe.TerrainResetSettings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 重置半径<br>`ResetRadius` | `10` | 0～256 | 服务器 | 快捷键命令的重置半径（米）。 |
| 工具重置半径<br>`ToolResetRadius` | `0` | 0～256 | 服务器 | 工具的重置半径（米）。填 0 则使用工具本身的实际半径。 |
| 重置快捷键<br>`ResetHotkey` | 未绑定 | 快捷键 | 本机 | 重置地形的快捷键。<br>可设单个按键，或用 + 组合，例如 LeftControl + F6。设为 None 关闭。<br>请务必谨慎使用！ |
| 重置修饰键<br>`ResetModKey` | `LeftControl` | 按键 | 本机 | 使用工具时按住即可重置地形的修饰键。 |

<a id="g04-18"></a>

### 地形锄头 · 坡道设置

`[Building.Hoe.RampSettings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用坡道工具<br>`EnableRampTool` | 开启 | 开关 | 服务器 | 启用地形坡道工具。 |
| 最大坡度<br>`MaxSlope` | `40` | 5～75 | 服务器 | 坡道和道路工具可以建造的最大坡度（度）。对道路来说，指任意相邻两点之间允许的最大坡度。 |
| 最小宽度<br>`MinWidth` | `2` | 1～10 | 服务器 | 坡道和道路工具可以建造的最小宽度（米）。 |
| 最大宽度<br>`MaxWidth` | `16` | 2～40 | 服务器 | 坡道和道路工具可以建造的最大宽度（米）。 |
| 过渡带宽度<br>`ShoulderWidth` | `3` | 0～10 | 服务器 | 坡道或道路周围地形过渡回原地面的距离（米）。 |
| 最大顶点数<br>`MaxVertices` | `4096` | 64～16384 | 服务器 | 一条坡道或道路可改变的地形点数上限。 |
| 坡道涂装<br>`RampPaint` | 无 `None` | 无 `None`<br>泥土 `Dirt`<br>耕地 `Cultivated`<br>石板 `Paved`<br>草地 `Grass`<br>积雪 `Snow` | 服务器 | 应用到坡道表面的涂刷。立即生效。<br>选中坡道工具后滚动滚轮即可更换。 |
| 后撤键<br>`StepBackKey` | `Z` | 按键 | 本机 | 放置坡道或道路时按此键可回退一个点。<br>选中种植部件时，可移除用锄头放置的最后一株植物并返还其种子。 |
| 启用阶梯平台工具<br>`EnableTerraceTool` | 开启 | 开关 | 服务器 | 像建坡道一样选起点、终点并设置宽度，把两点间的斜坡修成一层层平坦台阶。最小宽度、最大宽度、路肩宽度、最大地形点数和表面材质沿用坡道设置。 |
| 平台台阶高度<br>`TerraceStepHeight` | `2` | 0.5～4 | 服务器 | 每层平台的高度（米）。工具会尽量按此高度划分两点间的坡面。选中阶梯平台工具后滚动鼠标滚轮可调整。 |

<a id="g04-19"></a>

### 地形锄头 · 道路设置

`[Building.Hoe.RoadSettings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用道路工具<br>`EnableRoadTool` | 开启 | 开关 | 服务器 | 启用地形道路工具：沿路依次点击各个点，最后再点一次收尾，就能在它们之间平滑地开出一条路。<br>它使用坡度设置中的「最大坡度」「最小宽度」「最大宽度」「路肩宽度」与「最大顶点数」。 |
| 道路宽度<br>`RoadWidth` | `4` | 1～40 | 服务器 | 道路的宽度（单位：米），会被限制在坡道的「最小宽度」与「最大宽度」之间。<br>选中道路工具时滚动鼠标滚轮即可调整。 |
| 道路铺面<br>`RoadPaint` | 石板 `Paved` | 无 `None`<br>泥土 `Dirt`<br>耕地 `Cultivated`<br>石板 `Paved`<br>草地 `Grass`<br>积雪 `Snow` | 服务器 | 铺在道路表面的材质。<br>选中道路工具时，按住「道路铺面」修饰键并滚动鼠标滚轮即可调整。 |
| 道路涂装修正<br>`RoadPaintModifier` | `LeftShift` | 按键 | 本机 | 按住此键并滚动鼠标滚轮，可改为调整道路铺面，而不是道路宽度。 |
| 土路加成<br>`DirtRoadBonus` | `10` | 0～100 | 服务器 | 在土质地面（道路、坡道、小径以及其他铺过土的表面）上冲刺的速度提升百分比，以及冲刺耐力消耗的降低百分比。0 表示关闭。 |
| 铺装道路加成<br>`PavedRoadBonus` | `20` | 0～100 | 服务器 | 在铺装地面上冲刺的速度提升百分比，以及冲刺耐力消耗的降低百分比。0 表示关闭。 |

<a id="g04-20"></a>

### 地形锄头 · 河流设置

`[Building.Hoe.RiverSettings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用河流工具<br>`EnableRiverTool` | 开启 | 开关 | 服务器 | 从源头到河口依次点击各点，再点最后一点即可挖出河道并注水。水只会从起点向下游流动。河岸宽度和最大地形点数沿用坡道设置。 |
| 河床宽度<br>`RiverWidth` | `6` | 2～30 | 服务器 | 河床宽度（米）。水会漫到两侧河岸。选中河流工具后滚动鼠标滚轮可调整。 |
| 河水深度<br>`RiverDepth` | `2.5` | 0.5～6 | 服务器 | 水深（米）。水深达到 2 米时玩家会开始游泳。选中河流工具后按住河深修饰键并滚动鼠标滚轮可调整。 |
| 河流最大坡度<br>`MaxSlope` | `15` | 1～30 | 服务器 | 河流两点之间仍按斜坡水流处理的最大坡度（度）。更陡且落差至少 1 米的河段会形成瀑布。 |
| 瀑布最大落差<br>`MaxWaterfallHeight` | `30` | 1～100 | 服务器 | 河流工具允许建造的最大瀑布落差（米）。 |
| 瀑布水潭泡沫<br>`WaterfallPoolFoam` | `0.5` | 0～1 | 本机 | 瀑布底部水潭泡沫的浓度（0–1）。0 表示关闭，调整后立即生效。 |
| 河床和河岸材质<br>`RiverPaint` | 泥土 `Dirt` | 无 `None`<br>泥土 `Dirt`<br>耕地 `Cultivated`<br>石板 `Paved`<br>草地 `Grass`<br>积雪 `Snow` | 服务器 | 铺在河床和河岸上的材质。河流不支持积雪材质，选中积雪时会使用泥土。 |
| 河深调节修饰键<br>`RiverDepthModifier` | `LeftShift` | 按键 | 本机 | 按住此键并滚动鼠标滚轮可调节河水深度，松开后滚轮调节河宽。 |
| 移除河流快捷键<br>`RemoveRiverKey` | `Delete` | 按键 | 本机 | 选中河流工具，对准河面后按两次此键，可移除整条河流并恢复改动过的地形。 |
| 河流流速<br>`RiverCurrent` | `1` | 0～5 | 服务器 | 平缓河段的水流携带船只、游泳者和漂浮物的速度（米/秒）。斜坡河段流速最多提高至三倍，河岸附近水流更慢。0 表示关闭水流。 |
| 河流水声音量<br>`RiverSoundVolume` | `0.6` | 0～1 | 本机 | 河流附近流水声的音量（0–1）。声源会随玩家移动到最近的河段。0 表示静音，实际音量也受游戏环境音量影响。 |

<a id="g04-21"></a>

### 地形锄头 · 地形整修缩放设置

`[Building.Hoe.LandscapingScaleSettings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 放大快捷键<br>`ScaleUpKey` | `RightBracket` | 按键 | 本机 | 把正在放置的地形整修部件变大。<br>单独按调整全部轴；按住轴修饰键只调整一个轴。长按键可持续调整。 |
| 缩小快捷键<br>`ScaleDownKey` | `LeftBracket` | 按键 | 本机 | 把正在放置的地形整修部件变小。<br>单独按调整全部轴；按住轴修饰键只调整一个轴。长按键可持续调整。 |
| 重置尺寸快捷键<br>`ScaleResetKey` | `End` | 按键 | 本机 | 把正在放置的地形整修部件恢复为正常尺寸。 |
| X 轴修饰键<br>`XAxisModifier` | `LeftAlt` | 按键 | 本机 | 与大小键同按，只改变 X（宽度）。<br>同时按住两个轴修饰键只改变 Z（深度）。键盘两侧均可。 |
| Y 轴修饰键<br>`YAxisModifier` | `LeftShift` | 按键 | 本机 | 与大小键同按，只改变 Y（高度）。<br>同时按住两个轴修饰键只改变 Z（深度）。键盘两侧均可。 |
| 每次大小量<br>`ScaleStep` | `0.1` | 0.01～1 | 服务器 | 每步改变的尺寸比例（相对当前尺寸）（0.1 = 10%）。 |
| 最小尺寸<br>`MinScale` | `0.1` | 0.01～1 | 服务器 | 任意轴允许的最小尺寸（相对正常尺寸的倍率）。 |
| 最大尺寸<br>`MaxScale` | `5` | 1～20 | 服务器 | 任意轴允许的最大尺寸（相对正常尺寸的倍率）。<br>过大的部件可能超出「移除」按钮的作用范围。 |
| 每步尺寸消耗<br>`CostPerSizeStep` | `1` | 0～10 | 服务器 | 每放大一步，地形整修部件多消耗的材料数；每缩小一步则少消耗同等数量。0 表示任何尺寸都按正常消耗。<br>只改变一个轴的一步按三分之一步计。有消耗的部件永远不会低于 1。<br>仅在启用「启用材料消耗」时生效。 |

<a id="g04-22"></a>

### 地形锄头 · 农田网格设置

`[Building.Hoe.FarmGridSettings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用农田网格<br>`EnableFarmGrid` | 开启 | 开关 | 服务器 | 把泥锄的种植部件吸附到附近作物周围的网格上，间距刚好让每株都有生长空间，并阻止把作物种在会挤到另一株的位置。安装 FarmGrid、Farm Grid Remake、Farming Grid 或 Plant Easily 时会自动关闭，因为这些 MOD 自己就会做这件事。 |
| 吸附角度<br>`SnapAngles` | `16` | 0～360 | 服务器 | 新网格围绕第一株作物可以起始的方向数。游戏建造部件用 16；0 表示任意角度都可起始。 |
| 额外种植间距<br>`ExtraPlantSpacing` | `0.01` | 0～5 | 服务器 | 在每株作物所需生长空间之外，额外加在作物之间的间距（单位为米）。 |
| 网格大小<br>`GridSize` | `2` | 0～10 | 本机 | 网格从中心向每个方向画出多少格。 |
| 网格高度<br>`GridHeight` | `0.1` | 0～2 | 本机 | 网格线画在地面上方多高（单位为米）。 |
| 自定义植物<br>`CustomPlants` | 空文本 | 文本 | 服务器 | 为非作物的预制体设定间距，或覆盖某种作物自身的间距，写成用逗号分隔的 预制体:半径 对。例如：RaspberryBush:0.5, BlueberryBush:0.5 |

<a id="g04-23"></a>

### 地形锄头 · 高度图设置

`[Building.Hoe.HeightmapSettings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用高度图设置<br>`EnableHeightmapSettings` | 关闭 | 开关 | 服务器 | 启用高度图设置。<br>请务必谨慎使用！<br>如果你修改了高度图后卸载本插件，所有地形修改都会被抹除，基地可能因此被毁！ |
| 最大高度<br>`MaxHeight` | `200` | 数值 | 服务器 | 相对高度图原位最多可以堆多高。<br>请务必小心使用！ |
| 最小深度<br>`MinHeight` | `-200` | 数值 | 服务器 | 相对高度图原位最多可以挖多深。<br>请务必小心使用！ |

<a id="g04-24"></a>

### 地形锄头 · 命令设置

`[Building.Hoe.CommandSettings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用控制台命令<br>`EnableConsoleCommands` | 关闭 | 开关 | 服务器 | 允许使用 remove_forestry、remove_pieces 和 resetterrain。清除操作不返还材料。 |
| 林木清除半径<br>`ForestRemoveRadius` | `20` | 1～50 | 服务器 | 使用 remove_forestry 控制台命令时采用的半径。<br>请务必小心使用！ |
| 建筑件清除半径<br>`PieceRemoveRadius` | `20` | 1～50 | 服务器 | 使用 remove_pieces 控制台命令时采用的半径。<br>请务必小心使用！ |

<a id="g04-25"></a>

### 地形锄头 · 杂项设置

`[Building.Hoe.MiscSettings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用耐久消耗<br>`EnableDurabilityDrain` | 开启 | 开关 | 服务器 | 启用锄头的耐久消耗。 |
| 启用耐力消耗<br>`EnableStaminaUsage` | 关闭 | 开关 | 服务器 | 默认关闭。开启后，使用地形锄头会消耗耐力。 |
| 启用资源消耗<br>`EnableResourceCosts` | 开启 | 开关 | 服务器 | 为锄头启用资源消耗。<br>作用于抬高地形、铺装地形、放置石头与岩石、坡道以及道路。 |
| 需要切石机<br>`WorkbenchRequirement` | 开启 | 开关 | 服务器 | 铺设地面和放置地形整修石材需要切石机。 |
| 压平工具形状<br>`FlattenToolShape` | 方形 `Square` | 圆形 `Circle`<br>方形 `Square` | 服务器 | 压平地形时使用圆形或方形。 |
| 提升工具形状<br>`RaiseToolShape` | 方形 `Square` | 圆形 `Circle`<br>方形 `Square` | 服务器 | 抬升地形时使用圆形或方形。<br>圆形中间隆起最高、向边缘渐缓；方形整体抬升。 |
| 重置工具形状<br>`ResetToolShape` | 方形 `Square` | 圆形 `Circle`<br>方形 `Square` | 服务器 | 「重置地形」部件与重置快捷键使用圆形或方形。<br>方形会像方形平整工具一样显示网格。 |
| 形状切换快捷键<br>`ShapeToggleHotkey` | `S + LeftAlt` | 快捷键 | 本机 | 持有锄头时，切换平整、抬升与重置工具形状（圆形/方形）的快捷键。<br>三者一起切换。<br>可设单个按键，或用 + 组合，例如 LeftControl + G。设为 None 关闭。 |
| 植被笔刷密度<br>`ClutterBrushDensity` | `1` | 0.25～8 | 服务器 | 「涂刷」分类中杂物刷的涂刷密度。<br>1 为游戏默认杂物密度，越高越密。<br>只对修改后涂刷的杂物生效。 |
| 高清材质<br>`HDTextures` | 开启 | 开关 | 本机 | 「涂刷」分类的杂物刷与「地形整修」分类的岩石在模组有高清材质时使用高清材质。<br>只改变你涂刷或放置的部分；世界自带的草与岩石保持游戏原材质。 |
| 高清材质快捷键<br>`HDTexturesHotkey` | `H + LeftAlt` | 快捷键 | 本机 | 持有锄头时开关高清材质的快捷键。<br>可设单个按键，或用 + 组合，例如 LeftAlt + H。设为 None 关闭。 |
| 撤销快捷键<br>`UndoHotkey` | `C + LeftAlt` | 快捷键 | 本机 | 手持泥锄时，撤销上一次地形改动的快捷键。<br>涵盖地形工具、坡道、「重置地形」建筑件与重置快捷键。资源与耐久不会返还。<br>用单个按键，或用 + 连接多个键，例如 LeftAlt + C。设为 None 可关闭。 |
| 撤销步数<br>`UndoSteps` | `5` | 1～20 | 服务器 | 撤销快捷键会记住多少次地形改动，以及回退键会记住多少株作物。离开世界时历史会被清空。 |
| 青蛙音量<br>`FrogVolume` | `0.3` | 0～1 | 本机 | 「地形整修」分类里的青蛙叫声有多响。<br>1 为正常音量，0 为静音。 |
| 锁定平整高度的快捷键<br>`HeightLockKey` | `L` | 按键 | 本机 | 选中平整、平地耕作或平地铺路等工具，对准一处后按此键，之后用工具会按照该点高度平整地面。再次按键即可恢复为按脚下高度平整。 |
| 极北深境积雪深度<br>`DeepNorthSnowDepth` | `1` | 0～1 | 服务器 | 控制在极北深境涂刷积雪或铺设积雪坡道、道路时的雪深（0–1）。低于 0.12 为普通积雪，0.12 起为深雪，0.6 起为极深积雪，设为 1 时约深 2 米，设为 0 则露出地面。启用「极北深境积雪再生」后，露天地面的积雪会慢慢恢复到世界原有的深度。凛冽雪山的积雪无深度，此设置对其无效。 |
| 极北深境积雪再生<br>`DeepNorthSnowRegrowth` | 关闭 | 开关 | 服务器 | 开启后，极北深境的露天积雪会像原版一样缓慢恢复到世界原有的深度，包括涂刷、挖掘或清理过的地面。关闭后，改动过的地面会维持最后的雪深。此项适用于极北深境所有改动过的地面。 |

<a id="g04-26"></a>

### 地形锄头 · 土墙设置

`[Building.Hoe.WallSettings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用土墙工具<br>`EnableWallTool` | 开启 | 开关 | 服务器 | 沿途依次点击各点，再点最后一点即可筑起土墙；点击起点可围成一圈。最大地形点数沿用坡道设置。 |
| 土墙高度<br>`WallHeight` | `3` | 0.5～30 | 服务器 | 墙顶高出原地面的高度（米）。堆高时受地形高度限制，默认上限为原始地形上方 8 米，可在高度图设置中调整。选中土墙工具后，按住墙高修饰键并滚动鼠标滚轮可调节。 |
| 墙顶宽度<br>`CrestWidth` | `2` | 1～10 | 服务器 | 土墙顶部平坦部分的宽度（米）。选中土墙工具后滚动鼠标滚轮可调整。 |
| 墙面坡度<br>`FaceSlope` | `60` | 20～80 | 服务器 | 土墙侧面的坡度（度）。坡度越大，土墙越窄也越难攀爬。 |
| 保持墙顶水平<br>`LevelCrest` | 关闭 | 开关 | 服务器 | 关闭时，墙顶随地形起伏，并在几米范围内平缓过渡。开启时，墙顶按沿线最高地面加墙高计算，保持同一高度，因此地势越低处墙越高。 |
| 土墙表面材质<br>`WallPaint` | 泥土 `Dirt` | 无 `None`<br>泥土 `Dirt`<br>耕地 `Cultivated`<br>石板 `Paved`<br>草地 `Grass`<br>积雪 `Snow` | 服务器 | 铺在土墙表面的材质。 |
| 墙高调节修饰键<br>`WallHeightModifier` | `LeftShift` | 按键 | 本机 | 按住此键并滚动鼠标滚轮可调节墙高，松开后滚轮调节墙顶宽度。 |

<a id="g04-27"></a>

### 地形锄头 · 壕沟设置

`[Building.Hoe.MoatSettings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用壕沟工具<br>`EnableMoatTool` | 开启 | 开关 | 服务器 | 沿途依次点击各点，再点最后一点即可开挖壕沟并注入静水；点击起点可围成一圈。水面与所选各点中最低的地面齐平。沿用河流设置中的材质、河深修饰键和移除河流快捷键，以及坡道设置中的河岸宽度和最大地形点数。 |
| 壕沟底宽<br>`MoatWidth` | `6` | 2～30 | 服务器 | 壕沟底的宽度（米）。水会漫到两侧沟岸。选中壕沟工具后滚动鼠标滚轮可调整。 |
| 壕沟水深<br>`MoatDepth` | `2.5` | 0.5～6 | 服务器 | 水深（米）。水深达到 2 米时玩家会开始游泳。选中壕沟工具后按住河深修饰键并滚动鼠标滚轮可调整。 |

<a id="g04-28"></a>

### 地形锄头 · 水生动植物设置

`[Building.Hoe.WaterLifeSettings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 河流和壕沟生成鱼<br>`RiverFish` | 开启 | 开关 | 服务器 | 河流和壕沟深度达到 1.5 米时，会在各段生成少量对应生物群系的鱼，可用常规鱼竿和鱼饵钓起。 |
| 生成岸边植物<br>`BankPlants` | 开启 | 开关 | 服务器 | 在新建河流或壕沟的水边种植芦苇，岸坡根据生物群系生成蕨类或草，壕沟还会生成睡莲。移除或撤销河流、壕沟时，这些植物会一同移除。已建成的河流和壕沟保持原样。 |

<a id="g04-29"></a>

### 更多原版建筑部件

`[Building.Prefabs.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 创造模式<br>`CreativeMode` | 关闭 | 开关 | 服务器 | 允许建造需要创造模式的部件，包括自然、植被、岩石与生成器等。 |
| 启用全部预制体<br>`ForceAllPrefabs` | 关闭 | 开关 | 服务器 | 忽略单件启用开关，仍受创造模式、作物和管理员权限限制。 |
| 仅管理员可用创造商店<br>`CreatorShopAdminOnly` | 关闭 | 开关 | 服务器 | 仅允许房主及服务器管理员建造、拆除创造模式部件。 |
| 管理员拆除其他玩家的部件<br>`AdminDeconstructOtherPlayers` | 开启 | 开关 | 服务器 | 管理员可以拆除其他玩家建造的创造模式部件，仍须遵守守护石权限。 |
| 用工具锤放置作物<br>`HammerCrops` | 关闭 | 开关 | 服务器 | 允许将原版作物加入建造菜单。 |
| 舒适度补丁<br>`ComfortPatches` | 开启 | 开关 | 服务器 | 让新增椅子、床铺和护甲架提供舒适度。已放置物品需重新加载区域。 |
| 基地防刷怪补丁<br>`PlayerBasePatches` | 开启 | 开关 | 服务器 | 让新增火把、火堆与床铺抑制附近生物生成。已放置物品需重新加载区域。 |
| 节日部件<br>`SeasonalPieces` | 开启 | 开关 | 服务器 | 允许在非节日期间建造节日部件。 |
| 要塞部件攻城限制<br>`FortressPieces` | 关闭 | 开关 | 服务器 | 提高玩家建造的要塞部件的最低破坏工具等级。已放置物品需重新加载区域。 |
| 免除结构支撑要求<br>`IgnoreWearNTearPatches` | 空文本 | 文本 | 服务器 | 填入预制体名，用英文逗号或分号分隔。旧建筑缺少支撑时可能坍塌，进入世界前请确认该清单。 |
| 传送门贴图<br>`PortalTexturePatch` | 关闭 | 开关 | 本机 | 为玩家新建的传送门使用迷雾之地贴图。已放置物品需重新加载区域。 |
| 矮人木材贴图<br>`DvergrWoodPatch` | 关闭 | 开关 | 本机 | 让玩家建造的矮人地板和楼梯使用新木材贴图。已放置物品需重新加载区域。 |
| 床铺补丁（有风险）<br>`BedPatches` | 关闭 | 开关 | 服务器 | 允许在新增床铺中睡觉。卸载或关闭后可能丢失重生点。已放置床铺需重新加载区域。 |
| 发酵桶补丁（有风险）<br>`FermenterPatches` | 关闭 | 开关 | 服务器 | 让矮人木桶发酵，耗时缩短 30%。卸载或关闭后可能丢失发酵中的原料。已放置木桶需重新加载区域。 |

`[Building.Prefabs.Pieces]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 逐件设置<br>`Overrides` | `{}` | JSON | 服务器 | 按中文名或预制体名搜索。选择部件后可修改建造材料和放置规则。只保存改过的部件，恢复默认会移除该条覆盖。 规则按预制体 ID 保存。 |

<a id="g04-30"></a>

### 工具锤整合

`[Building.Menu.HammerTime]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 整合自定义工具锤<br>`Enabled` | 开启 | 开关 | 服务器 | 将自定义工具锤的建造部件移入原版工具锤。保留原有材料、制作站和解锁条件。 |
| 禁用已整合工具锤的配方<br>`DisableHammerRecipes` | 开启 | 开关 | 服务器 | 仅禁用已整合工具锤的制作配方。玩家已有的工具锤会保留。 |
| 排除工具锤<br>`ExcludedTables` | 空文本 | 文本 | 服务器 | 填写不参与整合的物品预制体或建造表名，以英文逗号分隔。例如 _HammerPieceTable2。 |
| 额外整合的工具锤<br>`AdditionalTables` | 空文本 | 文本 | 服务器 | 自动识别建造表名或物品名含 Hammer 的工具。其他工具可填写建造表或物品预制体名，以英文逗号分隔。锄头、耕耘机、地形工具和蓝图工具始终独立。 |
| 合并建造分类<br>`CombinedCategories` | 空文本 | 文本 | 本机 | 将整把工具锤或其中一类部件归到指定标签。例如 _HammerPieceTable2=奥丁建筑师 或 _HammerPieceTable2/Furniture=家具。多个规则用英文逗号分隔。留空沿用原分类。 |

<a id="g04-31"></a>

### 增强建造菜单

`[Building.Menu.Display]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 排序方式<br>`DefaultSortMode` | `原版顺序` | `原版顺序`、`字母顺序`、`用料最少优先`、`放置频率` | 本机 | 在按用途和按材料列表中排序。点击搜索框旁的按钮循环切换。 |
| 自定义分类标签<br>`CustomCategoryTags` | 开启 | 开关 | 本机 | 在按用途列表中显示自定义建造分类及整合工具锤的分类。 |
| 显示材料数量<br>`ShowMaterialCounts` | 开启 | 开关 | 本机 | 在材料标签旁显示可用数量。容器材料与配方追踪使用相同的计数规则。 |
| 建造菜单快捷固定<br>`EnableRecipePinning` | 关闭 | 开关 | 本机 | 允许按住修饰键点击部件，开启固定标记和标签页选项。独立配方追踪快捷键仍可使用。 |
| 显示固定标记<br>`ShowPinIndicator` | 关闭 | 开关 | 本机 | 开启建造菜单快捷固定后，在已固定部件左下角显示金色标记。 |
| 已固定标签页<br>`PinnedTab` | 关闭 | 开关 | 本机 | 开启建造菜单快捷固定后，显示统一材料追踪中已固定的部件。标签页变更需重新进入世界。 |
| 聚焦搜索框<br>`FocusSearchHotkey` | `F + LeftControl` | 快捷键 | 本机 | 打开建造菜单后，按此快捷键搜索部件名称、材料、制作站、分类或预制体。 |
| 快捷收藏修饰键<br>`QuickFavoriteModifier` | `LeftShift` | 快捷键 | 本机 | 按住并点击部件以切换原版收藏。鼠标中键仍可管理收藏分类。 |
| 快捷固定修饰键<br>`QuickPinModifier` | `LeftAlt` | 快捷键 | 本机 | 按住并点击部件，在统一的材料追踪面板中固定或取消固定。 |
| 图标大小<br>`IconSize` | `64` | 32～128 | 本机 | 建造部件图标的边长。原版为 64。 |
| 允许调整窗口<br>`ResizableWindow` | 开启 | 开关 | 本机 | 拖动左下角移动建造菜单，拖动右下角调整大小。关闭后恢复原版布局。 |
| 窗口大小调整量<br>`WindowSizeOffset` | `(0, 0)` | 二维坐标 | 本机 | 相对原版窗口的宽度和高度增量，填 0 恢复默认。 |
| 窗口位置偏移<br>`WindowPositionOffset` | `(0, 0)` | 二维坐标 | 本机 | 相对原版窗口的横向和纵向偏移，填 0 恢复默认。 |

<a id="g04-32"></a>

### 地形工具

`[Building.Terrain.Global]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用高级地形修改器<br>`Enabled` | 开启 | 开关 | 服务器 | 为原版锄头和耕耘机增加地形工具，并允许使用铲子。关闭后仍保留已有铲子。 |
| 锄地消耗耐力<br>`HoeStaminaUsage` | 关闭 | 开关 | 服务器 | 默认关闭。开启后，原版锄头整地和耕耘机开垦土地会按建造耐力设置消耗耐力。播种不受影响。地形锄头有独立开关。 |
| 放置检查半径<br>`PlacementCheckRadius` | `0.9` | 0～1 | 服务器 | 按作业半径的指定比例额外检查守护石和禁止建造区域。0 仅检查中心点。 |
| 悬停信息<br>`HoverInfo` | 开启 | 开关 | 本机 | 使用方形地形工具时显示地形高度。 |

`[Building.Terrain.Shovel]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 允许制作铲子<br>`Shovel` | 开启 | 开关 | 服务器 | 在锻造台旁用 5 个木材和 2 个铁制作铲子。关闭后已有铲子仍可使用。 |

`[Building.Terrain.Radius]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 允许调节半径<br>`RadiusModifier` | 开启 | 开关 | 服务器 | 按住半径调节修饰键并滚动滚轮。方形工具的范围固定。 |
| 最大半径（米）<br>`MaxRadius` | `10` | 4～20 | 服务器 | 限制地形工具的实际半径，包括原有范围倍率。 |
| 半径调节修饰键<br>`AdjustRadiusKey` | `LeftShift` | 按键 | 本机 | 按住此键并滚动滚轮调整半径。 |
| 半径滚轮调节倍率<br>`RadiusScrollSpeed` | `0.1` | -1～1 | 本机 | 每格滚轮增减的米数，负数反向。 |

`[Building.Terrain.Sharpness]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 允许调节硬度<br>`SharpnessModifier` | 开启 | 开关 | 服务器 | 调整圆形工具改变高度时的边缘过渡。纯铺路工具不受影响。 |
| 硬度调节修饰键<br>`AdjustSharpnessKey` | `LeftAlt` | 按键 | 本机 | 按住此键并滚动滚轮调整硬度。 |
| 硬度滚轮调节倍率<br>`SharpnessScrollSpeed` | `0.3` | -1～1 | 本机 | 每格滚轮对硬度的调整量，负数反向。 |

<a id="g04-33"></a>

### 地形工具 · 锄头

`[Building.Terrain.Hoe]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 平整地面（方形）<br>`MudRoadV2Sq` | 开启 | 开关 | 服务器 | 沿世界网格以玩家所在处的高度平整地面。按住 Shift 单击可改用指向处的高度，并抚平地形。 |
| 抬高地面（精确）<br>`RaiseV2Precise` | 开启 | 开关 | 服务器 | 用滚轮设置地面高度，精确抬高地面。 |
| 铺设土路（方形）<br>`PathV2Square` | 开启 | 开关 | 服务器 | 沿世界网格铺设土路，不改变地面高度。 |
| 铺设石路（方形）<br>`PavedRoadV2Square` | 开启 | 开关 | 服务器 | 沿世界网格铺设石路，并以玩家所在处的高度平整地面。按住 Shift 单击可改用指向处的高度，并抚平地形。 |
| 铺设石路（路径）<br>`PavedRoadV2Path` | 开启 | 开关 | 服务器 | 铺设石路，不改变地面高度。 |
| 铺设石路（方形路径）<br>`PavedRoadV2PathSquare` | 开启 | 开关 | 服务器 | 沿世界网格铺设石路，不改变地面高度。 |
| 移除地形改动<br>`RemoveTerrainMods` | 开启 | 开关 | 服务器 | 恢复地面原有的高度和地表纹理。 |

<a id="g04-34"></a>

### 地形工具 · 铲子

`[Building.Terrain.Shovel]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 降低地面<br>`LowerV2` | 开启 | 开关 | 服务器 | 和用镐挖掘一样能降低地面，但挖掘时不会产出石头。 |

<a id="g04-35"></a>

### 地形工具 · 耕耘机

`[Building.Terrain.Cultivator]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 耕地（方形）<br>`CultivateV2Square` | 开启 | 开关 | 服务器 | 沿世界网格耕地，并以玩家所在处的高度平整地面。按住 Shift 单击可改用指向处的高度，并抚平地形。 |
| 耕地（路径）<br>`CultivateV2Path` | 开启 | 开关 | 服务器 | 沿路径耕地，不改变地面高度。 |
| 耕地（方形路径）<br>`CultivateV2PathSquare` | 开启 | 开关 | 服务器 | 沿世界网格耕地，不改变地面高度。 |
| 恢复植被（方形）<br>`ReplantV2Square` | 开启 | 开关 | 服务器 | 沿世界网格恢复植被，不改变地面高度。 |

<a id="g04-36"></a>

### 家具搬移

`[Building.Furniture.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用家具搬移<br>`Enabled` | 开启 | 开关 | 服务器 | 装备工具锤后，按住修饰键拿起家具或宝箱，再次点击放置。右键或受伤时取消。 |
| 搬动时进入超重状态<br>`EncumberedWhenRedecorating` | 开启 | 开关 | 服务器 | 搬动家具等物件时，玩家进入超重状态。 |
| 承重物件不可搬动<br>`ProvidesSupportIsImmovable` | 开启 | 开关 | 服务器 | 禁止搬动提供支撑的物件，家具和允许名单中的物件除外。 |
| 搬动承重物件时警告<br>`ProvidesSupportWarning` | 关闭 | 开关 | 本机 | 搬动承重物件前需要再次按键确认。 |
| 始终可搬动的预制体<br>`AllowedPrefabs` | `piece_beehive,piece_birdnest` | 文本 | 服务器 | 允许搬动的建筑或承重物件，英文逗号分隔。权限、距离和占用检查仍生效。 |
| 禁止搬动的预制体<br>`DeniedPrefabs` | `fire_pit,bonfire,hearth,windmill` | 文本 | 服务器 | 英文逗号分隔，优先于允许名单。 |
| 最大搬运距离（米）<br>`MaxCarryRange` | `35` | 5～50 | 服务器 | 从物件原位置算起，超出距离后自动取消。 |
| 最大拿取和放置距离（米）<br>`MaxGripRange` | `5` | 5～50 | 服务器 | 从玩家位置算起，还受实际建造距离限制。 |

`[Building.Furniture.Input]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 搬动模式修饰键<br>`ModeSelectModifierKey` | `LeftControl` | 按键 | 本机 | 按住此键切换到搬动模式。 |
| 拿起物件按键<br>`Pickup` | `Mouse0` | 按键 | 本机 | 按此键拿起或放置，手柄用 X 拿起、建造键放置、B 取消。 |

<a id="t05"></a>

## 05 角色与技能

共 533 项　[返回分类目录](#index)

[死亡与负重](#g05-01) · [技能成长与守护之力](#g05-02) · [单项技能倍率](#g05-03) · [耐力与魔法](#g05-04) · [食物与蜜酒](#g05-05) · [技能 · 通用](#g05-06)

[技能 · 成长](#g05-07) · [技能 · 总等级](#g05-08) · [技能 · 总等级 HUD](#g05-09) · [技能 · 活力](#g05-10) · [技能 · 秘术](#g05-11) · [技能 · 耐力](#g05-12)

[技能 · 探索](#g05-13) · [技能 · 坚韧](#g05-14) · [技能 · 负重](#g05-15) · [技能 · 航行](#g05-16) · [技能 · 驯养](#g05-17) · [技能 · 挖矿](#g05-18)

[技能 · 伐木](#g05-19) · [技能 · 潜行](#g05-20) · [技能 · 耕作](#g05-21) · [技能 · 战斗特性](#g05-22) · [技能 · 制作](#g05-23) · [技能 · 烹饪](#g05-24)

[技能 · 经验倍率](#g05-25) · [技能 · 客户端配置](#g05-27) · [技能 · 格挡](#g05-28) · [技能 · 嗜血魔法](#g05-29) · [技能 · 元素魔法](#g05-30)

[技能 · 闪避](#g05-31) · [技能 · 钓鱼](#g05-32) · [技能 · 锻造](#g05-33) · [技能 · 跳跃](#g05-34) · [技能 · 骑乘](#g05-35) · [技能 · 奔跑](#g05-36)

[技能 · 游泳](#g05-37) · [技能 · 武器技能](#g05-38) · [技能 · 技能成长速率](#g05-39) · [技能 · 额外耐力](#g05-40) · [技能 · 额外埃达](#g05-41) · [技能 · 模组兼容](#g05-42)

<a id="g05-01"></a>

### 死亡与负重

`[Death]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 保留物品<br>`KeepInventory` | 开启 | 开关 | 服务器 | 死亡时保留全部背包物品和装备，不会生成墓碑。 |
| 保留技能<br>`KeepSkills` | 开启 | 开关 | 服务器 | 死亡时技能等级不会下降。 |
| 保留食物效果<br>`KeepFood` | 关闭 | 开关 | 服务器 | 食物效果在死亡后依然保留。 |
| 只保留装备和快捷栏<br>`KeepGearOnDeath` | 关闭 | 开关 | 服务器 | 死亡时保留已装备的物品和快捷栏(最上面一行)，只把背包里其余的东西掉进墓碑。上面的“保留物品”开启时以它为准。 |

`[Weight]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用自定义负重上限<br>`CustomCarryWeightEnabled` | 开启 | 开关 | 服务器 | 开启后使用设定的基础负重上限。关闭后使用角色原有上限。装备、世界倍率和负重技能仍会生效。 |
| 基础负重上限<br>`MaxCarryWeight` | `600` | 300～100000 | 服务器 | 基础负重取此值与角色原有上限中的较大值，再计算装备、世界倍率和负重技能加成。 |
| 无限负重<br>`UnlimitedCarryWeight` | 关闭 | 开关 | 服务器 | 携带物品不会导致超载，自动拾取仍需有足够的背包空间。负重技能仍按正常负重上限计算经验。 |

<a id="g05-02"></a>

### 技能成长与守护之力

`[Skills]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 技能成长倍率（1 = 原版）<br>`SkillGainRate` | `1` | 0.1～20 | 服务器 | 对所有技能生效。等级上限仍为 100。 |

`[ForsakenPower]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 始终生效<br>`PassiveGuardianPower` | 关闭 | 开关 | 服务器 | 你获得的每一种力量都会永久生效。无需按键激活，也没有冷却。在祭祀石处第一次选择某种力量时即被记住。 |
| 守护之力冷却（%）<br>`GuardianPowerCooldown` | `100` | 0～100 | 服务器 | 未开启常驻效果时的冷却时长。100 为原版，50 为一半。 |

<a id="g05-03"></a>

### 单项技能倍率

`[Skills]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 剑经验倍率<br>`RateSwords` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 匕首经验倍率<br>`RateKnives` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 棍棒经验倍率<br>`RateClubs` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 长柄武器经验倍率<br>`RatePolearms` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 长矛经验倍率<br>`RateSpears` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 格挡经验倍率<br>`RateBlocking` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 斧经验倍率<br>`RateAxes` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 弓经验倍率<br>`RateBows` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 弩经验倍率<br>`RateCrossbows` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 元素魔法经验倍率<br>`RateElementalMagic` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 血魔法经验倍率<br>`RateBloodMagic` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 徒手经验倍率<br>`RateUnarmed` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 镐经验倍率<br>`RatePickaxes` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 伐木经验倍率<br>`RateWoodCutting` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 跳跃经验倍率<br>`RateJump` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 潜行经验倍率<br>`RateSneak` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 奔跑经验倍率<br>`RateRun` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 游泳经验倍率<br>`RateSwim` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 钓鱼经验倍率<br>`RateFishing` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 烹饪经验倍率<br>`RateCooking` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 耕作经验倍率<br>`RateFarming` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 制作经验倍率<br>`RateCrafting` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 闪避经验倍率<br>`RateDodge` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |
| 骑乘经验倍率<br>`RateRide` | `1` | 0～10 | 服务器 | 与技能成长总倍率相乘。1 保持原倍率，0 停止该技能成长。 |

<a id="g05-04"></a>

### 耐力与魔法

`[Stamina]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 体力消耗<br>`StaminaCost` | `100`<br>整合包 `50` | 0～100 | 服务器 | 100 为原版，50 为一半，0 为不消耗。适用于奔跑、跳跃、攻击、闪避、采集和制作。 |
| 魔法消耗（%）<br>`EitrCost` | `100` | 0～100 | 服务器 | 调整魔法消耗量。100 为原版，0 表示不消耗。 |
| 耐力恢复速度（%）<br>`StaminaRegenPercent` | `100`<br>整合包 `200` | 100～500 | 服务器 | 100 为原版，200 表示每秒恢复双倍耐力。 |
| 耐力恢复延迟<br>`StaminaRegenDelayPercent` | `100`<br>整合包 `50` | 0～100 | 服务器 | 耐力耗尽或停止动作后，恢复前的等待时间。100 为原版，50 为一半。 |
| 建造耐力消耗（%）<br>`BuildStaminaRate` | `100`<br>整合包 `0` | 0～100 | 服务器 | 调整使用锤子、锄头和耕耘机时的耐力消耗。100 为原版。 |

<a id="g05-05"></a>

### 食物与蜜酒

`[Food]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 食物效果不衰减<br>`NoFoodDecay` | 关闭<br>整合包 开启 | 开关 | 服务器 | 食物在整个持续时间内保持完整的生命与耐力加成，不再逐渐减弱。持续时间不变，食物仍会在原本的时间耗尽。 |
| 食物计时速度（%）<br>`FoodTimerSpeed` | `100` | 0～100 | 服务器 | 100 为原版，50 表示持续时间加倍，0 暂停倒计时。 |
| 蜜酒冷却时间<br>`MeadCooldown` | `100` | 0～100 | 服务器 | 低于 100 时，即使食物栏已满也可以换吃别的食物，剩余时间最少的那个会被替换。 |
| 蜜酒持续时间<br>`MeadDuration` | `100` | 100～1000 | 服务器 | 蜜酒效果的持续时间（%）。100 为原版，200 则持续两倍时间。适用于抗性、速度、持久恢复类等蜜酒。立即恢复生命、耐力或艾特尔的蜜酒不受影响。效果仍在时不能再喝同一种蜜酒，想提早再喝请降低蜜酒冷却时间。 |
| 自动进食<br>`AutoEat` | 关闭 | 开关 | 服务器 | 正在生效的食物降到下面的比例时，会自动再吃一份背包里相同的食物。只补充你正在吃的食物，跳过锁定栏位，不会往空栏里挑新的食物。 |
| 低于此比例时再吃 (%)<br>`AutoEatPercent` | `50` | 1～50 | 服务器 | 剩余时间低于这个比例（%）时再吃。游戏只允许在剩一半以下时再吃同样的食物，所以 50 是最早的。 |
| 自动进食快捷键<br>`AutoEatKey` | 未绑定 | 快捷键 | 本机 | 单机或房主可用此键切换自动进食，加入者使用服务器设置。留空不绑定。 |
| 食物效果下限（%）<br>`FoodMinStrength` | `100` | 0～100 | 服务器 | 食物剩余效果不低于初始强度的此比例。100 表示到期前保持满效果。 |

<a id="g05-06"></a>

### 技能 · 通用

`[Skills.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 全局经验倍率<br>`GlobalXPMultiplier` | `1`<br>整合包 `2` | 0～10 | 服务器 | 应用于技能经验的全局倍率。 |

<a id="g05-07"></a>

### 技能 · 成长

`[Skills.Progression]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用技能下限<br>`SkillFloorsEnabled` | 关闭 | 开关 | 服务器 | 永久里程碑：25→0、50→25、75→50、100→75。 |
| 恢复模式<br>`RecoveryMode` | 旧版 `Legacy` | 旧版 `Legacy`<br>关闭 `Off`<br>技能保底 `SkillFloors`<br>追赶经验 `CatchUpXp` | 服务器 | Legacy 保持旧版「启用技能下限」的行为。Off 不做保护。SkillFloors 采用里程碑下限。CatchUpXp 在低于历史最高值时给予额外使用经验（仅原版技能）。 |
| 每落后一级的追赶加成<br>`CatchUpBonusPerLostLevel` | `0.15` | 0～1 | 服务器 | 追赶时每落后一级技能追加的经验倍率。0.15 表示每级 +15%。 |
| 追赶加成上限<br>`CatchUpMaximumBonus` | `1.5` | 0～5 | 服务器 | 追赶额外倍率的上限。1.5 表示合计 2.5 倍。达到此前最高整级后不再生效。 |
| 保护已达 100 级的精通技能<br>`ProtectMasteredSkillsAt100` | 关闭 | 开关 | 服务器 | 开启后，已解锁 100 级里程碑的技能不会在死亡时掉级。 |

<a id="g05-08"></a>

### 技能 · 总等级

`[Skills.TotalLevel]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 成长体系提供方<br>`ProgressionProvider` | 自动 `Auto` | 自动 `Auto`<br>原版技能 `NativeSkills`<br>`SkillsReworked` | 本机 | 自动模式：若检测到 SkillsReworked，则使用它的角色等级/经验，否则使用原生的连续技能平均值。 |
| 排除的技能 ID<br>`ExcludedSkillIDs` | 空文本 | 文本 | 本机 | 不计入总等级的技能 ID，多个数字 ID 之间用逗号分隔。 |

<a id="g05-09"></a>

### 技能 · 总等级 HUD

`[Skills.TotalLevelHUD]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 本机 | 显示精简版总等级 HUD。 |
| X 位置<br>`PositionX` | `30` | 数值 | 本机 | 本地 HUD 的 X 位置。按住 Shift + 鼠标左键拖动也会更新它。 |
| Y 位置<br>`PositionY` | `-160` | 数值 | 本机 | 本地 HUD 的 Y 位置。按住 Shift + 鼠标左键拖动也会更新它。 |
| 大小<br>`Scale` | `1` | 0.5～2.5 | 本机 | 本地 HUD 的大小。按住 Ctrl + 鼠标左键拖动也会更新它。 |
| 显示百分比<br>`ShowPercent` | 开启 | 开关 | 本机 | 在进度条旁显示进度百分比。 |
| 使用 SkillsReworked 时也显示技能平均值<br>`ShowSkillAverageWithSkillsReworked` | 开启 | 开关 | 本机 | 当主等级/经验由 SkillsReworked 掌管时，同时显示 BES 技能平均值。 |

<a id="g05-10"></a>

### 技能 · 活力

`[Skills.Vitality]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 服务器 | 启用活力。 |
| 经验倍率<br>`XPMultiplier` | `1` | 0～10 | 服务器 | 活力的经验倍率。 |
| 效果倍率<br>`EffectMultiplier` | `1` | 0～10 | 服务器 | 活力的效果倍率。 |
| 100 级时的生命加成<br>`HealthBonusAt100` | `10` | 0～100 | 服务器 | 配合 NegativeSkills 时，带正负号的效果会变为 ±此值。 |
| 100 级生命回复加成 %<br>`HealthRegenBonusPercentAt100` | `10` | 0～500 | 服务器 | 技能 100 级时的生命回复修正。默认 +10%；从 0 级起线性提升，负技能按镜像取值。 |
| 每点食物生命值的经验<br>`FoodXPPerHealth` | `0.01` | 0～1 | 服务器 | 按食物提供的生命值给予经验。 |
| 每次进食的最大食物经验<br>`MaxFoodXPPerEat` | `2` | 0～100 | 服务器 | 每次成功进食（EatFood）的经验上限。 |
| 睡眠经验<br>`SleepXP` | `0.25` | 0～100 | 服务器 | 完成一次真实的入睡/醒来过程后给予经验。 |
| 睡眠经验冷却<br>`SleepXPCooldown` | `2` | 0～120 | 服务器 | 防止重复计数的冷却时间。 |

<a id="g05-11"></a>

### 技能 · 秘术

`[Skills.Arcana]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 服务器 | 启用秘术。 |
| 经验倍率<br>`XPMultiplier` | `1` | 0～10 | 服务器 | 秘术的经验倍率。 |
| 效果倍率<br>`EffectMultiplier` | `1` | 0～10 | 服务器 | 秘术的效果倍率。 |
| 100 级时的埃达加成<br>`EitrBonusAt100` | `10` | 0～100 | 服务器 | 配合 NegativeSkills 时，带正负号的效果会变为 ±此值。 |
| 100 级埃达回复加成 %<br>`EitrRegenBonusPercentAt100` | `10` | 0～500 | 服务器 | 技能 100 级时的埃达回复修正。默认 +10%；从 0 级起线性提升，负技能按镜像取值。 |
| 每点食物埃达的经验<br>`FoodXPPerEitr` | `0.02` | 0～1 | 服务器 | 按食物提供的埃达给予经验。 |
| 每次进食的最大食物经验<br>`MaxFoodXPPerEat` | `2` | 0～100 | 服务器 | 每次成功进食（EatFood）的经验上限。 |
| 每点已消耗埃达的经验<br>`XPPerEitrSpent` | `0.02` | 0～1 | 服务器 | 按实际消耗的埃达给予经验。 |
| 单次消耗事件的经验上限<br>`MaxXPPerSpendEvent` | `2` | 0～100 | 服务器 | 单次埃达消耗事件的经验上限。 |

<a id="g05-12"></a>

### 技能 · 耐力

`[Skills.Endurance]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 服务器 | 启用耐力。 |
| 经验倍率<br>`XPMultiplier` | `1` | 0～10 | 服务器 | 耐力的经验倍率。 |
| 效果倍率<br>`EffectMultiplier` | `1` | 0～10 | 服务器 | 耐力的效果倍率。 |
| 100 级时的耐力加成<br>`StaminaBonusAt100` | `20` | 0～200 | 服务器 | 配合 NegativeSkills 时，带正负号的效果会变为 ±此值。 |
| 100 级耐力回复加成 %<br>`StaminaRegenBonusPercentAt100` | `10` | 0～500 | 服务器 | 技能 100 级时的耐力回复修正。默认 +10%；从 0 级起线性提升，负技能按镜像取值。 |
| 循环启动比例<br>`CycleRearmFraction` | `0.7` | 0.1～1 | 服务器 | 耐力回升到最大耐力的该比例时，循环重新进入待发状态。 |
| 循环完成比例<br>`CycleTriggerFraction` | `0.1` | 0～0.9 | 服务器 | 耐力低于该比例时，循环结算完成。 |
| 最低耐力消耗<br>`MinimumStaminaSpent` | `25` | 0～1000 | 服务器 | 给予经验前需要消耗的最低耐力。 |
| 每点消耗耐力的经验<br>`XPPerStaminaSpent` | `0.02` | 0～1 | 服务器 | 在一次有效循环中，按消耗的耐力给予经验。 |
| 每次循环的经验上限<br>`MaxXPPerCycle` | `5` | 0～100 | 服务器 | 每次体力消耗循环的经验上限。 |
| 旧版力竭界限<br>`LegacyExhaustedThreshold` | `1` | 0～100 | 服务器 | 仅为兼容保留的旧版配置；实际以循环比例为准。 |

<a id="g05-13"></a>

### 技能 · 探索

`[Skills.Exploration]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 服务器 | 启用探索。 |
| 经验倍率<br>`XPMultiplier` | `1` | 0～10 | 服务器 | 探索的经验倍率。 |
| 效果倍率<br>`EffectMultiplier` | `1` | 0～10 | 服务器 | 探索的效果倍率。 |
| 基础半径<br>`BaseRadius` | `100` | 1～1000 | 服务器 | 小地图探索范围的基准半径。 |
| 100 级时的额外像素环<br>`BonusPixelRingsAt100` | `5` | 0～100 | 服务器 | 100 级时的地图探索加成。 |
| 最小半径倍率<br>`MinimumRadiusMultiplier` | `0.5` | 0.1～1 | 服务器 | 探索等级为负时的半径下限保护。 |
| 每个新像素的经验<br>`XPPerNewPixel` | `0.06` | 0～10 | 服务器 | 按新探索出的小地图像素给予经验。 |
| 每轮探索的像素经验上限<br>`MaxPixelXPPerPass` | `1` | 0～100 | 服务器 | 每轮地图探索的经验上限。 |
| 生物群系发现经验<br>`BiomeDiscoveryXP` | `1.5` | 0～100 | 服务器 | 发现新生物群系时给予的经验。 |
| 地点发现经验<br>`LocationDiscoveryXP` | `0.75` | 0～100 | 服务器 | 发现新的具名地点时给予的经验。 |

<a id="g05-14"></a>

### 技能 · 坚韧

`[Skills.Fortitude]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 服务器 | 启用坚韧。 |
| 经验倍率<br>`XPMultiplier` | `1` | 0～10 | 服务器 | 坚韧的经验倍率。 |
| 效果倍率<br>`EffectMultiplier` | `1` | 0～10 | 服务器 | 坚韧的效果倍率。 |
| 100 级时的护甲加成<br>`ArmorBonusAt100` | `10` | 0～100 | 服务器 | 配合 NegativeSkills 时，带正负号的效果会变为 ±此值。 |
| 每点损失生命值的经验<br>`XPPerHPLost` | `0.016` | 0～1 | 服务器 | 按实际损失的生命值给予经验。 |
| 每次受击的经验上限<br>`MaxXPPerHit` | `1` | 0～100 | 服务器 | 每次受伤事件的经验上限。 |
| 元素伤害经验倍率<br>`ElementalXPMultiplier` | `0.5` | 0～2 | 服务器 | 元素伤害与环境类伤害的经验倍率。 |
| 环境伤害经验倍率<br>`EnvironmentalXPMultiplier` | `0.25` | 0～2 | 服务器 | 环境伤害的经验倍率。 |
| 自伤与坠落经验倍率<br>`SelfAndFallXPMultiplier` | `0` | 0～2 | 服务器 | 默认为 0，以防刻意用自伤或坠落刷经验。 |

<a id="g05-15"></a>

### 技能 · 负重

`[Skills.Hauling]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 负重基础规则<br>`Enabled` | 开启 | 开关 | 服务器 | 启用负重基础规则。两组设置共用一个等级。基础规则和扩展效果同时开启时，相同效果和经验只按基础规则计算一次。 |
| 经验倍率<br>`XPMultiplier` | `1` | 0～10 | 服务器 | 负重的经验倍率。 |
| 效果倍率<br>`EffectMultiplier` | `1` | 0～10 | 服务器 | 负重的效果倍率。 |
| 100 级时的负重加成<br>`CarryWeightBonusAt100` | `50` | 0～1000 | 服务器 | 配合 NegativeSkills 时，带正负号的效果会变为 ±此值。 |
| 训练负重上限<br>`TrainingLoadThreshold` | `0.75` | 0.1～2 | 服务器 | 触发训练所需的最低负重/负重上限比例。 |
| 每米经验<br>`XPPerMeter` | `0.04` | 0～10 | 服务器 | 每米有效移动距离的基础经验。 |
| 结算距离<br>`AwardDistance` | `5` | 0.1～100 | 服务器 | 累计多少距离后批量写入技能数据。 |
| 最大超载经验倍率<br>`MaxLoadXPMultiplier` | `2` | 1～10 | 服务器 | 超载训练时的最大经验倍率。 |
| 传送距离上限<br>`TeleportDistanceCutoff` | `5` | 0.1～1000 | 服务器 | 每次更新移动量超过此值将被忽略。 |
| 备用负重值<br>`FallbackCarryWeight` | `300` | 1～100000 | 服务器 | 无法取得实际负重时，用于计算训练上限的替代负重上限。 |
| 负重扩展效果<br>`EnableHauling` | 关闭 | 开关 | 服务器 | 启用负重扩展效果。两组设置都关闭时隐藏技能，保留已获得的等级和经验。 |
| 开启携带负重加成<br>`EnableCarryWeightBonus` | 开启 | 开关 | 服务器 | 开启搬运技能带来的负重加成。 |
| 搬运最大负重加成<br>`HaulingMaxWeightBonus` | `50` | 0～300 | 服务器 | 搬运技能带来的最大负重加成（技能 100 级时获得的值）。 |
| 开启推车重量减少<br>`EnableHaulingCartMassReduction` | 开启 | 开关 | 服务器 | 开启推车重量减少（使推车在重载时更易移动）。 |
| 推车重量减少<br>`HaulingCartMassReduction` | `0.8` | 0.01～1 | 服务器 | 根据搬运技能，推车重量可获得的最大减少。 |
| 搬运经验速度<br>`HaulingXPRate` | `0.2` | 0.01～10 | 服务器 | 每次搬运获得的经验量。 |
| 搬运经验检查间隔<br>`HaulingXPCheckInterval` | `3` | 1～60 | 服务器 | 移动货物（无论是用推车还是徒手搬运）时，检查搬运经验的间隔秒数。 |
| 搬运经验最小距离<br>`HaulingXPMinDistance` | `1` | 0～50 | 服务器 | 在检查间隔内你需移动多远才能获得搬运经验。设为 0 则无需移动也可获得搬运经验。 |
| 开启负重搬运经验<br>`EnableHaulingCarryWeightXP` | 开启 | 开关 | 服务器 | 开启在背负沉重物品栏移动时获得搬运经验。 |
| 负重搬运经验最小重量<br>`HaulingCarryWeightXPMinWeight` | `275` | 0～2000 | 服务器 | 要从负重中获得搬运经验，你必须背负的最小物品栏总重量。 |
| 负重搬运经验速度<br>`HaulingCarryWeightXPRate` | `3` | 0.01～10 | 服务器 | 重载时每个间隔获得的经验量。该经验量随你的负重程度按比例变化。 |
| 搬运最大负重比例<br>`HaulingMaxLoadRatio` | `1.5` | 1～5 | 服务器 | 搬运经验随负载比率提升的上限。超过自身负重会获得额外经验，此项限制该额外经验最高能按多高的负载比率计算。 |
| 搬运加成突破 100 级<br>`HaulingBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 当装备、食物或其他模组把搬运技能推到 100 级以上时，让搬运加成继续增长。关闭后，无论技能被推得多高，所有加成都停在 100 级时的数值。等级需求始终按提升后的等级计算。 |

<a id="g05-16"></a>

### 技能 · 航行

`[Skills.Sailing]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 航行基础规则<br>`Enabled` | 关闭 | 开关 | 服务器 | 启用航行基础规则。两组设置共用一个等级。基础规则和扩展效果同时开启时，相同效果和经验只按基础规则计算一次。 |
| 经验倍率<br>`XPMultiplier` | `1` | 0～10 | 服务器 | 航行的经验倍率。 |
| 效果倍率<br>`EffectMultiplier` | `1` | 0～10 | 服务器 | 航行的效果倍率。 |
| 每米经验<br>`XPPerMeter` | `0.02` | 0～10 | 服务器 | 只有掌舵者能获得这份经验。 |
| 结算距离<br>`AwardDistance` | `25` | 1～1000 | 服务器 | 累计多少航行距离后结算经验。 |
| 100 级时的转向响应<br>`SteeringResponseAt100` | `0.1` | 0～1 | 服务器 | 默认 +10%；配合 NegativeSkills 时按正负号取反。 |
| 100 级时的加速度<br>`AccelerationAt100` | `0.05` | 0～1 | 服务器 | 默认 +5%；不提供最高航速加成。 |
| 100 级最高航速加成<br>`TopSpeedBonusAt100` | `0` | 0～1 | 服务器 | 为当前掌舵者叠加的帆力/最高航速加成层。默认 0%，保持此前的 BES 平衡；服务器管理员可自行开启。安装 NegativeSkills 时按符号取反。 |
| 100 级碰撞伤害减免<br>`CollisionDamageReductionAt100` | `0.2` | 0～0.95 | 服务器 | 该玩家掌舵时降低船只碰撞与水面撞击伤害。默认技能 100 级时 20%。 |
| 顶风助力<br>`HeadwindAssist` | 开启 | 开关 | 服务器 | 随航行等级提升收窄原版的顶风失效区。基于原版 0.75/0.80 的风向点积边界，向设定的 100 级的临界值平滑过渡。 |
| 100 级死角起点<br>`Level100DeadZoneStart` | `0.92` | 0.75～0.99 | 服务器 | 原版在风向点积接近 0.75 时开始损失帆力。航行 100 级时此边界向该值移动。默认 0.92。 |
| 100 级死角终点<br>`Level100DeadZoneEnd` | `0.97` | 0.8～0.999 | 服务器 | 原版在风向点积接近 0.80 时帆力归零。航行 100 级时此边界向该值移动。默认 0.97。 |
| 航行扩展效果<br>`EnableVoyager` | 开启 | 开关 | 服务器 | 启用航行扩展效果。两组设置都关闭时隐藏技能，保留已获得的等级和经验。 |
| 航海技能经验检查频率<br>`VoyagerSkillXPCheckFrequency` | `5` | 5～200 | 服务器 | 航行时航海技能可提升的频率。速度随你的游戏物理引擎速度变化。 |
| 航海减少迎风起始<br>`VoyagerReduceCuttingStart` | `50` | 0～100 | 服务器 | 你的船帆开始能在更接近正前方的角度借风，且其他风角的航行惩罚开始缩小的等级。两者都逐步提升，至 100 级达到最佳。 |
| 航海迎风最小角度<br>`VoyagerCuttingMinAngle` | `15` | 0～41 | 服务器 | 航海 100 级时，船帆仍能完全借风、与正前方（偏离船首的角度）最接近的程度。原版约为 41 度。船只界面上的风环会标出你已夺回的角度。 |
| 航海航行速度倍率<br>`VoyagerSailingSpeedFactor` | `1.5` | 0～20 | 服务器 | 航海 100 级时航行速度的提升程度，随等级递增。1.5 表示 100 级时快 150%，1 为双倍速度，0.05 仅快 5%，0 则取消加成。 |
| 航海提升探索半径<br>`VoyagerIncreaseExplorationRadius` | `3` | 0～20 | 服务器 | 根据航海等级提升的探索半径程度。每级施加的量，1 表示航海 100 级时探索半径增加 100%。 |
| 航海划船速度加成<br>`VoyagerPaddleSpeedBonus` | `2` | 0.01～5 | 服务器 | 根据航海等级提升的划船速度程度。1 表示 100 级时加成 100%。 |
| 航海划船速度加成等级<br>`VoyagerPaddleSpeedBonusLevel` | `25` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。玩家开始获得划船速度加成的等级。 |
| 开启同伴划船速度加成<br>`EnableFriendsRowSpeedBonus` | 开启 | 开关 | 服务器 | 依附于船只的同伴是否会提供“划船”速度加成。 |
| 最大同伴划船速度加成<br>`MaxFriendsRowSpeedBonus` | `0.25` | 0～2 | 服务器 | 每位玩家可贡献的最大速度加成百分比。玩家的贡献基于其自身的航海技能等级。 |
| 开启船只伤害减少<br>`EnableBoatDamageReduction` | 开启 | 开关 | 服务器 | 开启以随航海技能等级提升而减少船只受到的伤害。 |
| 航海伤害减少数值<br>`VoyagerDamageReductionAmount` | `0.9` | 0～1 | 服务器 | 技能 100 级时伤害减少的最大百分比。随技能变化。1 表示玩家技能 100 级时伤害减少 100%。 |
| 船只伤害减少等级<br>`BoatDamageReductionLevel` | `35` | 0～150 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。你在船上开始获得所受伤害减少的等级。 |
| 航海碰撞抗性<br>`VoyagerImpactResistance` | 开启 | 开关 | 服务器 | 是否开启碰撞抗性。 |
| 航海碰撞抗性等级<br>`VoyagerImpactResistanceLevel` | `75` | 0～150 | 服务器 | 碰撞抗性开启时的等级。这可防止你所乘的船撞到东西时受到伤害。 |
| 航海加成突破 100 级<br>`VoyagerBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 当装备、食物或其他模组把航海技能推到 100 级以上时，让航海加成继续增长。关闭后，无论技能被推得多高，所有加成都停在 100 级时的数值。等级需求始终按提升后的等级计算。 |

<a id="g05-17"></a>

### 技能 · 驯养

`[Skills.Taming]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 驯养基础规则<br>`Enabled` | 关闭 | 开关 | 服务器 | 启用驯养基础规则。两组设置共用一个等级。基础规则和扩展效果同时开启时，相同效果和经验只按基础规则计算一次。 |
| 经验倍率<br>`XPMultiplier` | `1` | 0～10 | 服务器 | 驯养经验倍率。 |
| 效果倍率<br>`EffectMultiplier` | `1` | 0～10 | 服务器 | 驯养效果倍率。 |
| 100 级驯服时间缩短<br>`TamingTimeReductionAt100` | `0.3` | 0～0.9 | 服务器 | 为附近对应的玩家缩短所需驯服时间。技能 100 级时默认缩短 30%。 |
| 完全驯服经验<br>`ProgressXPPerFullTame` | `15` | 0～500 | 服务器 | 总 XP 会随驯服进度 0-100% 逐步发放。默认完全驯服一次给 15 XP，另有完成奖励。 |
| 驯服完成经验<br>`TameCompletionXP` | `5` | 0～100 | 服务器 | 附近生物被驯服时额外获得的经验。 |
| 繁殖成功经验<br>`SuccessfulBreedingXP` | `1` | 0～100 | 服务器 | 周围驯服生物成功怀孕时获得的经验。 |
| 影响半径<br>`InfluenceRadius` | `30` | 1～100 | 服务器 | 将驯服与繁殖事件关联到最近玩家的最大距离。 |
| 驯养扩展效果<br>`EnableAnimalWhisper` | 开启 | 开关 | 服务器 | 启用驯养扩展效果。两组设置都关闭时隐藏技能，保留已获得的等级和经验。 |
| 动物驯服速度倍率<br>`AnimalTamingSpeedFactor` | `6` | 1～10 | 服务器 | 动物驯养技能对驯服速度的影响程度。数值为 6 时，100 级驯服速度为 6 倍（默认 30 分钟缩短为 5 分钟）。 |
| 驯服动物掉落物提升倍率<br>`TamedAnimalLootIncreaseFactor` | `3` | 1～10 | 服务器 | 动物驯养技能提升你从驯服生物获得的掉落物。它会乘以生物实际掉落的物品，所以包含星级、世界资源倍率以及其他掉落模组的改动。1 为原版（无加成），3 表示 100 级时掉落为 3 倍。 |
| 动物驯养掉落范围<br>`AnimalHandlingLootRange` | `20` | 1～100 | 服务器 | 驯服生物死亡时，你需离它多近才能获得屠宰经验和额外掉落。 |
| 动物驯养小数掉落按几率算<br>`AnimalHandlingFractionalDropsAsChance` | 开启 | 开关 | 服务器 | 开启时，不足一件的加成会变成获得一件的几率。关闭时则四舍五入为整数件，所以低技能时小额掉落不会给东西。 |
| 开启蜜蜂加成<br>`EnableBeeBonuses` | 开启 | 开关 | 服务器 | 开启与蜜蜂相关的动物驯养加成。 |
| 蜜蜂强化等级<br>`BetterBeesLevel` | `15` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。蜜蜂产能特性开始生效的等级。 |
| 蜜蜂蜂蜜产量随技能提升<br>`BeeHoneyOutputIncreaseBySkill` | `1` | 0～150 | 服务器 | 技能 100 级且数值为 1.0 时，采蜜量提升 100%。 |
| 开启蜜蜂不限群系<br>`EnableBeeBiomeUnrestricted` | 开启 | 开关 | 服务器 | 达到指定等级后，你造的蜂箱可在任意群系产蜜。 |
| 蜜蜂不限群系等级<br>`BeeBiomeUnrestrictedLevel` | `25` | 0～100 | 服务器 | 达到此等级后，若已开启，你造的蜂箱可在任意群系产蜜。 |
| 采蜜经验<br>`BeeHarvestXP` | `2` | 0～20 | 服务器 | 从蜂箱采一份蜂蜜给的动物驯养经验。 |
| 动物繁殖经验<br>`AnimalBreedingXP` | `5` | 0～50 | 服务器 | 驯服动物怀孕或生产时，给附近每位玩家的动物驯养经验。 |
| 动物繁殖经验范围<br>`AnimalBreedingXPRange` | `30` | 1～100 | 服务器 | 玩家需离繁殖中的动物多近，才能获得繁殖经验、并让其后代有机会获得额外星级。 |
| 开启动物额外星级<br>`EnableAnimalBonusStar` | 开启 | 开关 | 服务器 | 动物驯养技能较高时，你驯服或繁殖的生物有机会获得额外星级。由离该生物最近的玩家用自己的技能等级进行判定。除非安装了「星级系统」，否则生物用这种方式最多只能达到 2 星。 |
| 动物额外星级需要等级<br>`AnimalBonusStarRequiredLevel` | `75` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。驯服或繁殖的生物能获得额外星级所需的动物驯养等级。 |
| 动物额外星级几率<br>`AnimalBonusStarChance` | `0.25` | 0～1 | 服务器 | 动物驯养 100 级时，你驯服或繁殖的生物获得额外星级的几率。该几率随技能等级变化，因此在 75 级时为本值的四分之三。 |
| 显示驯服进度<br>`EnableTamingProgressDisplay` | 开启 | 开关 | 本机 | 在耐力条上方显示你正在驯服的生物的驯服进度，方便远距离跟进。显示你正注视的那只，否则显示最近一只正在驯服的。此项为每位玩家单独设置。 |
| 驯服进度显示距离<br>`TamingProgressDisplayRange` | `40` | 5～100 | 本机 | 正在驯服的生物在多远（米）之内才显示驯服进度。此项为每位玩家单独设置。 |
| 驯服安抚<br>`EnableTamingCalm` | 开启 | 开关 | 服务器 | 达到「驯服安抚等级」后，只要你附近有饲料、或它仍处于饱食状态，且近期没被攻击，正在驯服的生物就不会被你惊扰。 |
| 驯服安抚等级<br>`TamingCalmLevel` | `15` | 0～100 | 服务器 | 达到该驯兽等级后，正在驯服的生物在你身边能保持平静。 |
| 安抚失效时长<br>`TamingCalmAttackedCooldown` | `60` | 0～600 | 服务器 | 被攻击之后多少秒内，正在驯服的生物会无视「驯服安抚等级」、照常对玩家作出反应。箭矢等飞行物擦过也算攻击。 |
| 允许手喂<br>`EnableTamingHandFeeding` | 开启 | 开关 | 服务器 | 看向生物时，从快捷栏对它使用它能吃的食物即可手喂。手喂既喂饱它，也推进驯服进度。受惊的生物会拒绝食物。 |
| 手喂冷却<br>`TamingHandFeedCooldown` | `30` | 5～300 | 服务器 | 任何人对某生物手喂之后，要等多少秒才能再次手喂。此值不随技能等级变化。 |
| 手喂进度下限<br>`TamingHandFeedMinPercent` | `2` | 0～50 | 服务器 | 驯兽 0 级时，一次手喂推进的驯服进度（占完整驯服时长的百分比）。 |
| 手喂进度上限<br>`TamingHandFeedMaxPercent` | `25` | 0～50 | 服务器 | 驯兽 100 级时，一次手喂推进的驯服进度（占完整驯服时长的百分比）。随技能提升，从「手喂进度下限」均匀增长。 |
| 手喂经验<br>`TamingHandFeedXP` | `3` | 0～50 | 服务器 | 每次手喂获得的驯兽经验。 |
| 动物驯养加成突破 100 级<br>`AnimalHandlingBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 当装备、食物或其他模组把动物驯养技能推到 100 级以上时，让动物驯养加成继续增长。关闭后，无论技能被推得多高，所有加成都停在 100 级时的数值。等级需求始终按提升后的等级计算。 |

<a id="g05-18"></a>

### 技能 · 挖矿

`[Skills.Mining]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 额外镐击伤害<br>`AdditionalPickaxeDamage` | 开启 | 开关 | 服务器 | BES 已有的额外镐击伤害层。 |
| 伤害加成倍率<br>`DamageBonusMultiplier` | `1` | 0～10 | 服务器 | BES 伤害层的倍率。 |
| 100 级时的伤害加成<br>`DamageBonusAt100` | `0.25` | 0～2 | 服务器 | 默认 +25%；技能等级为负时对称地反向降低。 |
| 临时采矿<br>`ImprovisedMining` | 开启 | 开关 | 服务器 | 符合条件的非镐类物理攻击有较小几率对可采矿物附加少量镐击伤害。 |
| 100 级时的临时采矿几率<br>`ImprovisedMiningChanceAt100` | `0.08` | 0～1 | 服务器 | 镐技能 100 级时默认为 8%。 |
| 临时采矿伤害<br>`ImprovisedPickaxeDamage` | `5` | 0～100 | 服务器 | 固定的少量镐击伤害；目标的掉落逻辑不受影响。 |
| 额外耐力消耗降低<br>`AdditionalStaminaReduction` | 开启 | 开关 | 服务器 | BES 已有的镐类耐力效果。 |
| 耐力效果倍率<br>`StaminaEffectMultiplier` | `1` | 0～10 | 服务器 | BES 耐力效果的倍率。 |
| 100 级时的耐力消耗降低<br>`StaminaReductionAt100` | `0.25` | 0～1 | 服务器 | 默认 -25%；技能等级为负时对称地提高消耗。 |
| 最低消耗倍率<br>`MinimumCostMultiplier` | `0.2` | 0.05～1 | 服务器 | 最终耐力消耗的下限保护。 |
| 开启挖矿<br>`EnableMining` | 开启 | 开关 | 服务器 | 开启挖矿技能改动。 |
| 挖矿伤害模组<br>`MiningDmgMod` | `1.2` | 0～150 | 服务器 | 你的技能等级对挖矿伤害的影响程度。 |
| 开启挖矿暴击<br>`EnableMiningCritHit` | 开启 | 开关 | 服务器 | 允许挖矿时触发暴击。 |
| 挖矿暴击需要等级<br>`RequiredLevelForMiningCrit` | `25` | 0～100 | 服务器 | 线性增长时，暴击几率在此等级达到设定值。设为 0 时立即满额。关闭线性增长后，此项为解锁等级。 |
| 挖矿暴击几率<br>`ChanceForMiningCritHit` | `0.1` | 0～1 | 服务器 | 挖矿时触发暴击的几率。 |
| 暴击伤害倍率<br>`CriticalHitDmgMult` | `3` | 1～20 | 服务器 | 暴击伤害倍率。 |
| 挖矿掉落倍率<br>`MiningLootFactor` | `2` | 1～10 | 服务器 | 挖矿技能提供额外掉落的程度。1 为原版（无加成），2 表示 100 级时掉落为 2 倍。 |
| 开启范围挖矿<br>`EnableMiningAOE` | 开启 | 开关 | 服务器 | 开启范围挖矿技能改动。 |
| 命中时触发范围的几率<br>`ChanceForAOEOnHit` | `0.3` | 0～1 | 服务器 | 一旦开启范围挖矿，此为任意命中时其激活的几率。 |
| 命中触发范围几率随技能变化<br>`ChanceForAOEOnHitScalesWithSkill` | 开启 | 开关 | 服务器 | 根据玩家技能提升范围打击的几率。 |
| 挖矿范围半径<br>`MiningAOERange` | `2` | 0.5～10 | 服务器 | 范围挖矿的作用距离。即范围命中的作用距离。 |
| 范围挖矿等级<br>`MiningAOELevel` | `50` | 0～100 | 服务器 | 范围挖矿激活所需的等级。即范围挖矿生效的技能等级。 |
| 开启挖矿碎岩<br>`EnableMiningRockBreaker` | 开启 | 开关 | 服务器 | 以（较小）几率开启整条矿脉开采。 |
| 挖利维坦时保护它<br>`ProtectLeviathansWhenMined` | 开启 | 开关 | 服务器 | 防止已开采的利维坦（及熔岩利维坦）从你脚下消失。挖完最后一个矿节点通常会立即删除整只生物，使你掉进海洋或岩浆；开启后它会开始下潜并沉没离开。碎岩者和范围挖矿也会对每个节点停止一次触发下潜反应。 |
| 碎岩最大几率<br>`RockBreakerMaxChance` | `0.05` | 0～1 | 服务器 | 击碎整条矿脉的最大几率。0.05 表示 100 级时有 5% 几率击碎整条矿脉。每次命中都会判定。 |
| 碎岩需要等级<br>`RockBreakerRequiredLevel` | `75` | 0～100 | 服务器 | 矿脉击碎激活所需的等级。即整岩击碎生效的技能等级。 |
| 碎岩伤害<br>`RockBreakerDamage` | `300` | 0～10000 | 服务器 | 碎岩者伤害，较小的伤害数值意味着触发后不会摧毁整条矿脉，而是大幅削弱它。较大的数值则确保整条矿脉被摧毁。 |
| 每间隔挖矿命中数<br>`MinehitsPerInterval` | `2` | 1～100 | 服务器 | 开采大型岩石时，每个间隔击碎的块数。 |
| 技能等级影响挖矿掉落几率<br>`SkillLevelBonusEnabledForMiningDropChance` | 关闭 | 开关 | 服务器 | 镐的技能等级为不保证掉落的物品提供掉落几率加成（可显著提升淤泥废堆的掉落）。 |
| 跳过非岩石掉落提升<br>`SkipNonRockDropIncreases` | 开启 | 开关 | 服务器 | 开启时，仅矿石和岩石会获得提升的掉落，这主要影响原版中的淤泥废堆。 |
| 跳过非岩石掉落对象<br>`SkipNonRockDropPrefabs` | `LeatherScraps,WitheredBone` | 文本 | 服务器 | 不会获得提升挖矿掉落的预制体列表。应以逗号分隔且不含空格。 |
| 低数量掉落几率降低<br>`ReducedChanceDropsForLowAmountDrops` | 关闭 | 开关 | 服务器 | 开启时，数量提升低于 1 的掉落将仅有几率发生，而不是向上取整为 1 并必定发生。 |
| 小数掉落按几率算<br>`FractionalDropsAsChance` | 开启 | 开关 | 服务器 | 开启时，数量小于 1 的掉落会变成掉出一件的几率。关闭时小于 1 的掉落永远不会产生掉落。 |
| 距离挖矿掉落倍率检查<br>`DistanceMiningDropMultiplierChecks` | `20` | 10～100 | 服务器 | 岩石被摧毁时，掉落倍率判定的作用距离。显著增大此值可能导致性能下降。 |
| 碎岩者安全重置超时<br>`RockbreakerSafetyResetTimeout` | `30` | 10～120 | 服务器 | 碎岩者上次激活后，重新开启的等待时间。 |
| 挖矿加成突破 100 级<br>`MiningBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 当装备、食物或其他模组把挖矿技能推到 100 级以上时，让镐的加成继续增长。关闭后，无论技能被推得多高，所有加成都停在 100 级时的数值。等级需求始终按提升后的等级计算。 |

<a id="g05-19"></a>

### 技能 · 伐木

`[Skills.Woodcutting]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 额外劈砍伤害<br>`AdditionalChopDamage` | 关闭 | 开关 | 服务器 | BES 已有的劈砍伤害层。 |
| 劈砍加成倍率<br>`ChopBonusMultiplier` | `1` | 0～10 | 服务器 | BES 劈砍效果的倍率。 |
| 100 级时的劈砍加成<br>`ChopBonusAt100` | `0.25` | 0～2 | 服务器 | 默认 +25%；技能等级为负时对称地反向降低。 |
| 劈砍加成的最低伤害<br>`MinimumChopToScale` | `0.001` | 0～1000 | 服务器 | 参与加成所需的最低原有劈砍伤害。 |
| 虚拟劈砍<br>`VirtualChop` | 关闭 | 开关 | 服务器 | 技能等级不为负时，允许物理攻击附带少量仅对树木生效的劈砍成分。 |
| 虚拟劈砍倍率<br>`VirtualChopMultiplier` | `1` | 0～10 | 服务器 | 虚拟劈砍的倍率。 |
| 100 级时的虚拟劈砍<br>`VirtualChopAt100` | `0.12` | 0～1 | 服务器 | 100 级时最多将 12% 的物理伤害转换为劈砍。 |
| 仅在无劈砍伤害时启用虚拟劈砍<br>`VirtualChopOnlyWithoutChopDamage` | 开启 | 开关 | 服务器 | 避免虚拟劈砍与真正的斧头伤害叠加。 |
| 额外种子返还<br>`AdditionalSeedReturn` | 关闭 | 开关 | 服务器 | 用伐木砍伐的可种植树木可额外掉落对应的种子。基于种植/锄头数据，不会替换原版掉落。 |
| 100 级额外种子概率<br>`AdditionalSeedChanceAt100` | `1` | 0～1 | 服务器 | 每次额外种子判定的概率。默认伐木 100 级时 100%，从 0 级起线性提升。 |
| 额外种子上限<br>`MaximumAdditionalSeeds` | `1` | 0～10 | 服务器 | 砍伐已映射可种植树木时的额外种子判定次数上限。 |
| 树木种子覆盖<br>`TreeSeedOverrides` | 空文本 | 文本 | 服务器 | 可选的模组树木映射，格式为 成熟体预制件:种子预制件，逗号分隔，如 MyTree:MyTreeSeeds。优先使用 Plant/Piece 自动发现。 |
| 开启砍树<br>`EnableWoodcutting` | 开启 | 开关 | 服务器 | 开启砍树技能改动。 |
| 砍树伤害模组<br>`WoodCuttingDmgMod` | `1.2` | 0～150 | 服务器 | 你的技能等级对砍树伤害的影响程度。 |
| 砍树掉落倍率<br>`WoodCuttingLootFactor` | `3` | 1～10 | 服务器 | 砍树技能提供额外掉落的程度。1 为原版（无加成），2 表示 100 级时掉落为 2 倍。 |
| 砍树加成突破 100 级<br>`WoodcuttingBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 当装备、食物或其他模组把砍树技能推到 100 级以上时，让砍树加成继续增长。关闭后，无论技能被推得多高，所有加成都停在 100 级时的数值。等级需求始终按提升后的等级计算。 |

<a id="g05-20"></a>

### 技能 · 潜行

`[Skills.Sneak]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 潜行速度特性<br>`CrouchSpeedIdentity` | 开启 | 开关 | 服务器 | 按技能等级提高潜行速度。固定值和百分比加成只取较大值。 |
| 100 级时的速度加成<br>`SpeedBonusAt100` | `0.2` | 0～1 | 服务器 | 默认 +20%；技能等级为负时对称地反向降低。 |
| 开启潜行<br>`EnableStealth` | 开启 | 开关 | 服务器 | 开启潜行技能改动。 |
| 潜行速度倍率<br>`SneakSpeedFactor` | `0.03` | 0.001～0.06 | 服务器 | 每级增加的潜行速度。与百分比加成同时开启时，只使用较大的正向加成。 |
| 潜行噪音减少等级<br>`SneakNoiseReductionLevel` | `50` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。开始根据技能应用噪音减少的等级。 |
| 潜行噪音减少倍率<br>`SneakNoiseReductionFactor` | `0.5` | 0.1～1 | 服务器 | 根据潜行等级降低的噪音程度。每级施加的量，0.5 表示潜行 100 级时噪音降低 50%。 |
| 开启潜行额外伤害<br>`EnableSneakBonusDamage` | 开启 | 开关 | 服务器 | 开启潜行加成伤害改动。 |
| 潜行背刺加成等级<br>`SneakBackstabBonusLevel` | `25` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。开始根据技能应用背刺伤害加成的等级。 |
| 潜行背刺加成倍率<br>`SneakBackstabBonusFactor` | `2` | 0.1～10 | 服务器 | 根据潜行等级提升的背刺伤害程度。1 表示技能 100 级时背刺伤害加成 100%。 |
| 潜行加成突破 100 级<br>`SneakBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 当装备、食物或其他模组把潜行技能推到 100 级以上时，让潜行加成继续增长。关闭后，无论技能被推得多高，所有加成都停在 100 级时的数值。等级需求始终按提升后的等级计算。 |

<a id="g05-21"></a>

### 技能 · 耕作

`[Skills.Farming]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 农耕增强<br>`FarmingEnhancements` | 关闭 | 开关 | 服务器 | 启用 BES 的农耕/采集扩展。原版农耕技能本身不会被停用。 |
| 100 级额外收获概率<br>`BonusHarvestChanceAt100` | `0.25` | 0～1 | 服务器 | 原版可采物满级农耕加成概率。默认农耕 100 级时 25%。 |
| 额外收获数量<br>`BonusHarvestAmount` | `1` | 0～20 | 服务器 | 原版可采物加成数量，农耕加成判定成功时生效。默认 +1。 |
| 采集范围收获<br>`ForagingAOEHarvest` | 开启 | 开关 | 服务器 | 达到设定的农耕等级后，一次成功的野外采集可通过常规交互路径，连带收获周围有限数量内符合条件的可再生可采物。 |
| 采集范围解锁等级<br>`ForagingAOEUnlockLevel` | `25` | 0～100 | 服务器 | 解锁采集范围助手的农耕等级。 |
| 解锁时采集范围半径<br>`ForagingAOERadiusAtUnlock` | `2` | 0.5～20 | 服务器 | 解锁等级时的采集范围半径。 |
| 100 级采集范围半径<br>`ForagingAOERadiusAt100` | `5` | 0.5～30 | 服务器 | 农耕 100 级时的采集范围半径。 |
| 100 级采集范围额外可采物上限<br>`ForagingAOEMaxExtraPickablesAt100` | `8` | 0～50 | 服务器 | 农耕 100 级时，一次交互可连带触发的周围额外可采物数量上限。 |
| 采集范围仅限可再生可采物<br>`ForagingAOERespawningPickablesOnly` | 开启 | 开关 | 服务器 | 安全默认：采集范围只影响可再生时间为正的可采物，排除一次性/特殊拾取物与已种植作物。 |
| 生长时间信息<br>`GrowthTimeInformation` | 开启 | 开关 | 本机 | 达到农耕临界值后，在植物的悬停提示中显示大约剩余生长时间。 |
| 生长时间信息解锁等级<br>`GrowthTimeInfoUnlockLevel` | `12` | 0～100 | 服务器 | 查看植物生长时间信息所需的农耕等级。 |
| 采集可再生信息<br>`ForagingRespawnInformation` | 开启 | 开关 | 本机 | 达到农耕临界值后，在未就绪的可再生可采物上显示设定的再生周期。 |
| 可再生信息解锁等级<br>`RespawnInfoUnlockLevel` | `30` | 0～100 | 服务器 | 查看可采物可再生周期信息所需的农耕等级。 |
| 开启采集<br>`EnableGathering` | 开启 | 开关 | 服务器 | 开启采集技能改动。 |
| 开启范围采集<br>`EnableGatheringAOE` | 开启 | 开关 | 服务器 | 开启范围采集技能改动。 |
| 采集范围倍率<br>`GatheringRangeFactor` | `5` | 3～25 | 服务器 | 你在 100 级时拥有的范围采集半径。 |
| 镰刀收获范围倍率<br>`ScytheHarvestRangeMultiplier` | `3` | 0～10 | 服务器 | 镰刀比徒手范围采集远多少。镰刀在 100 级时的收获半径会按采集范围倍率乘以此值增长，并随技能提升。3 在默认采集范围倍率 5 下，可使镰刀在 100 级时触及 17.5 米，而徒手为 5 米。0 则让镰刀保持原版触及距离。 |
| 范围采集需要等级<br>`GatheringRangeRequiredLevel` | `25` | 0～100 | 服务器 | 范围采集激活所需的等级。 |
| 采集幸运等级<br>`GatheringLuckLevels` | `50,70,90` | 文本 | 服务器 | 数值越高掉落几率越低。每个逗号分隔的数字条目（0-100）对应一次额外掉落几率。留空表示无额外掉落。 |
| 禁止采集物品<br>`GatheringDisallowedItems` | [查看完整值](#value1) | 文本 | 服务器 | 列出可采集、但不参与多份掉落的幸运判定、也不会被自动拾取的物品。如果有物品误得了幸运判定，就把它加到这里。 |
| 允许采集的物品<br>`GatheringAllowedItems` | 空文本 | 文本 | 服务器 | 逗号分隔的物品列表：这些物品总能获得多份掉落的幸运判定，也可自动拾取，用于自身无法被识别的新增植物。由树苗种出的植物、掉落同一物品的野生采集物、以及掉落食物的采集物会自动识别。若某物品同时出现在两张表里，以「禁止采集的物品」为准。 |
| 开启种植不限群系<br>`EnableFarmingBiomeUnrestricted` | 开启 | 开关 | 服务器 | 达到指定等级后，你照料的植物可在任意群系生长。 |
| 种植不限群系等级<br>`FarmingBiomeUnrestrictedLevel` | `50` | 0～100 | 服务器 | 达到此等级后，若已开启，你照料的植物会忽略种植时的群系，以及灰烬之地的炎热和山脉、深北的严寒。它们仍需要耕地、阳光和生长空间。 |
| 开启生长时间显示<br>`EnableFarmingGrowthTimeDisplay` | 开启 | 开关 | 本机 | 达到「显示生长时间需要等级」后，观察健康的植物时会大致显示它还有多久长成。如果其他 MOD 已经显示生长时间，请关闭此项。 |
| 显示生长时间需要等级<br>`FarmingGrowthTimeDisplayLevel` | `12` | 0～100 | 服务器 | 植物开始大致显示剩余生长时间所需的耕作等级。 |
| 开启一次种多株<br>`EnableFarmingMultiPlant` | 开启 | 开关 | 服务器 | 开启一次种多株。 |
| 一次种多株需要等级<br>`FarmingMultiplantRequiredLevel` | `25` | 0～100 | 服务器 | 一次种多株开启所需的等级。 |
| 一次最多种多少株<br>`FarmingMultiplantMaxPlantedAtOnce` | `12` | 0～150 | 服务器 | 最大采集等级时一次可种的总株数。 |
| 多种植数量增量<br>`FarmingMultiplantCountIncrement` | `2` | 1～12 | 服务器 | 随种植等级提升，种植网格增长的调整量。默认 2 时网格依次为 1 -&gt; 2 -&gt; 4 -&gt; 6 -&gt; 8…，所以数量保持偶数并整齐成行，不会参差不齐。设为 1 则每次只种一株。 |
| 多种植列数<br>`FarmingMultiplantColumnCount` | `4` | 1～12 | 服务器 | 种植网格的最大列数。网格会尽量排成最接近的正方形，且不超过此限制。 |
| 多种植吸附到现有植物<br>`FarmingMultiPlantSnapToExisting` | 开启 | 开关 | 服务器 | 自动将新网格与附近的现有植物对齐。 |
| 多种植距离缓冲修正<br>`FarmingMultiPlantDistanceBufferModifier` | `1.1` | 0～150 | 服务器 | 为所有植物的各项要求增加的距离，确保它们不会长坏。基于生长半径和碰撞体（幼苗期与成熟后）得出的每株最小值始终强制保留，所以降低此项不会让作物挤死。 |
| 多种植缓冲间距<br>`FarmingMultiPlantBufferSpace` | `0.2` | 0～5 | 服务器 | 为所有多株种植的植物提供额外间距，确保它们健康。每株最小值始终强制保留，所以部分植物（大麦、亚麻、各类种子作物、冷杉和松树）的实际间距会大于仅按此项设置的间距。 |
| 种植耐力消耗减少<br>`PlantingCostStaminaReduction` | `1` | 0.5～1 | 服务器 | 满级时种植或耕地所消耗耐力的减少百分比。适用于多株网格中的每株植物以及单株植物。为 1 时种植 100 级免费，种植 0 级则为全价。0.5 是游戏自身给的数值，所以这是下限。 |
| 种植吸附距离<br>`PlantingSnapDistance` | `1` | 0～10 | 服务器 | 寻找附近植物吸附时，在种植网格自身范围之外额外增加的边距（米）。基础搜索区域已随网格大小和植物生长半径变化。 |
| 范围收获重置安全时间<br>`PlantingAOEHarvestResetSafety` | `10` | 0～150 | 服务器 | 范围收获后过多少秒会重新开启收获功能，即使它重置失败。 |
| 种植吸附样式<br>`FarmingSnapStyle` | `Grid` | `Grid`、`Legacy` | 服务器 | “网格”会检测现有网格样式并对齐；“传统”只吸附到最近的植物位置。 |
| 种植吸附优先正方向<br>`FarmingSnapPreferCardinal` | 开启 | 开关 | 服务器 | 仅传统吸附样式：优先选择正方向（南北东西）吸附候选，而不是斜向。网格样式始终为晶格对齐，并忽略此项。 |
| 开启吸附到其他植物<br>`EnableSnappingToOtherPlants` | 开启 | 开关 | 服务器 | 开启时，允许种植网格吸附到与当前所种植物不同种类的植物。 |
| 多种植保持朝向<br>`FarmingMultiPlantPersistOrientation` | 开启 | 开关 | 服务器 | 种植后，为下次种植保持相同的网格朝向，而不是重置为你面朝的方向。可旋转（滚动）来改变它。 |
| 多种植随机朝向<br>`FarmingMultiPlantRandomRotation` | 开启 | 开关 | 服务器 | 像原版种植那样，为每株多株作物赋予各自的随机朝向。关闭则网格中所有作物朝向一致。 |
| 多种植居中行<br>`FarmingMultiPlantCenterRows` | 开启 | 开关 | 服务器 | 沿行（前方）轴将种植网格以光标为中心。关闭则从光标处向前扩展网格。 |
| 多种植居中列<br>`FarmingMultiPlantCenterColumns` | 开启 | 开关 | 服务器 | 沿列（侧方）轴将种植网格以光标为中心。关闭则从光标处向侧方扩展网格。 |
| 耕作加成突破 100 级<br>`FarmingBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 当装备、食物或其他模组把耕作技能推到 100 级以上时，让耕作加成继续增长。关闭后，无论技能被推得多高，所有加成都停在 100 级时的数值。等级需求始终按提升后的等级计算。可能使一次多种的种植网格超过“一次最多种多少株”的上限。 |

<a id="g05-22"></a>

### 技能 · 战斗特性

`[Skills.CombatIdentities]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 服务器 | 为武器技能启用 BES 这层小幅特性。 |
| 100 级时的强度额度<br>`PowerBudgetAt100` | `0.04` | 0～0.2 | 服务器 | 各技能共用的特性强度上限，默认 4%。 |

<a id="g05-23"></a>

### 技能 · 制作

`[Skills.Crafting]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 额外产出适用条件<br>`SafeExtraYieldEligibility` | 开启 | 开关 | 服务器 | 仅当配方的 recipe.m_amount &gt;= 2 且产出物 maxStackSize &gt; 1 时才可能获得额外产出，额外产出固定为 +1 个物品。 |
| 装备制作经验<br>`GearCraftingXP` | 开启 | 开关 | 服务器 | 为不同装备类别设置不同的制作经验倍率。只对制作新物品生效，不含建造、修理与升级。 |
| 装备经验 - 弹药<br>`GearXPAmmunition` | `1.25` | 1～5 | 服务器 | 制作弹药时的经验倍率。 |
| 装备经验 - 披风<br>`GearXPCapes` | `1.5` | 1～5 | 服务器 | 制作肩部装备/披风时的经验倍率。 |
| 装备经验 - 护甲<br>`GearXPArmor` | `1.75` | 1～5 | 服务器 | 头盔、上装与腿甲的经验倍率。 |
| 装备经验 - 盾牌<br>`GearXPShields` | `1.75` | 1～5 | 服务器 | 盾牌的经验倍率。 |
| 装备经验 - 单手武器<br>`GearXPOneHanded` | `2` | 1～5 | 服务器 | 单手武器的经验倍率。 |
| 装备经验 - 弓<br>`GearXPBows` | `2` | 1～5 | 服务器 | 弓以及归为弓类的远程武器的经验倍率。 |
| 装备经验 - 双手武器<br>`GearXPTwoHanded` | `2.25` | 1～5 | 服务器 | 双手武器的经验倍率。 |
| 锻造材料节省<br>`BlacksmithingMaterialEfficiency` | 开启 | 开关 | 服务器 | 仅对全新装备生效、按制作等级决定的固定材料节省。界面、判定与消耗都按玩家各自计算；不兼容升级的配方与「只能做一件」的配方仍走原版。开启后会覆盖材料精通的返还效果。 |
| 材质精通<br>`MaterialMastery` | 关闭 | 开关 | 服务器 | 有较小几率省下需求数量最高的那份大宗材料。 |
| 材质精通在满级(100)时的最大触发几率<br>`MaterialMasteryMaxChanceAt100` | `0.05` | 0～0.5 | 服务器 | 需求数量达到 100 及以上时，几率默认上限为 5%。 |
| 材质精通最低要求<br>`MaterialMasteryMinimumRequirement` | `10` | 2～1000 | 服务器 | 需求数量低于该值时，此功能不生效。 |
| 材质精通最大保存值<br>`MaterialMasteryMaxSaved` | `10` | 1～100 | 服务器 | 省下材料数量的硬上限。 |
| 开启制作<br>`EnableCrafting` | 开启 | 开关 | 服务器 | 开启制作技能改动。 |
| 开启防止耐久损耗<br>`EnableDurabilityLossPrevention` | 开启 | 开关 | 服务器 | 开启耐久保护，效果会随玩家技能提升而增强。 |
| 开启节省耐久<br>`EnableDurabilitySaves` | 开启 | 开关 | 服务器 | 开启降低物品耐久损耗频率。 |
| 节省耐久等级<br>`DurabilitySaveLevel` | `25` | 0～150 | 服务器 | 线性增长时，固定几率在此等级达到满额，设为 0 时立即满额。若开启「节省耐久随技能等级变化」，则改为按 100 级计算。关闭线性增长后，此项为解锁等级。 |
| 防止耐久损耗的几率<br>`ChanceForDurabilityLossPrevention` | `0.25` | 0～1 | 服务器 | 使用时不会损耗耐久的几率。 |
| 节省耐久随技能等级变化<br>`ScaleDurabilitySaveBySkillLevel` | 开启 | 开关 | 服务器 | 根据等级降低“使用时耐久保留最大几率”，制作 50 级时该值为其原始值的 50%。 |
| 开启额外制作物品<br>`EnableBonusItemCrafting` | 开启 | 开关 | 服务器 | 开启制作额外物品。 |
| 额外制作次数等级<br>`CraftingBonusCraftsLevel` | `50` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。开始获得额外制作所需的等级。 |
| 最大额外制作次数<br>`CraftingMaxBonus` | `3` | 0～150 | 服务器 | 制作一件物品最多能获得多少次额外制作。 |
| 额外制作几率<br>`CraftingBonusChance` | `0.3` | 0～1 | 服务器 | 制作物品时获得额外制作的几率。0.5 表示 100 级时有 50% 几率获得一次额外制作。额外制作成功最多可叠加至 CraftingMaxBonus 次。 |
| 开启额外制作为小数形式<br>`EnableCraftBonusAsFraction` | 开启 | 开关 | 服务器 | 将制作加成设为制作数量的小数比例（适用于结果多于 1 件的配方）。若关闭，加成固定为 1 件物品。 |
| 额外制作占制作数量的比例<br>`CraftBonusFractionOfCraftNumber` | `0.25` | 0～150 | 服务器 | 若配方制作的物品数量大于 1，则取制作数量的一个百分比作为加成。此项决定该百分比。例：制作 20 支箭（1 次制作），0.25 的数值会给你 5 支箭作为 1 次额外制作。 |
| 开启返还材料<br>`EnableMaterialReturns` | 开启 | 开关 | 服务器 | 开启制作返还材料。 |
| 返还材料等级<br>`CraftingMaterialReturnsLevel` | `75` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。开始根据技能应用材料返还的等级。 |
| 最大材料返还百分比<br>`MaxCraftingMaterialReturnPercent` | `0.3` | 0～1 | 服务器 | 制作最多可返还材料的百分比。0.5 表示 100 级时返还 50%。 |
| 返还材料的几率<br>`ChanceForMaterialReturn` | `0.15` | 0～1 | 服务器 | 制作物品时返还材料的几率。0.25 表示 100 级时有 25% 几率返还材料。 |
| 制作时返还神像<br>`RefundIdolsFromCrafting` | 关闭 | 开关 | 服务器 | 制作新物品返还材料时，也可以把配方里列出的潜能锻造炉神像一并返还。在普通制作台上制作从不消耗神像，所以这样返还出来的是本就没被用掉的神像。升级永远不会返还神像，只会返还升级所消耗的材料。 |
| 潜能锻造炉返还神像<br>`RefundForgeOfPotentialIdols` | 关闭 | 开关 | 服务器 | 在潜能锻造炉精炼物品可触发材料返还，而返还的始终只是精炼时用掉的那枚神像。关闭后，潜能锻造炉永远不会触发材料返还。 |
| 制作装备品质随技能提升<br>`ScaleCraftedEquipmentQuality` | 开启 | 开关 | 服务器 | 消耗带品质等级的物品并产出装备的配方，现在会以更高品质制作该装备，而不是产出更多。给的品质是所用材料品质的平均值（向下取整），并且仍受你的制作站通常能造的上限限制。用十二条好鱼做的钓鱼帽会直接升级产出，给灰烬之地武器注入品质时会保留星级，而不是重置为 1。制作始终消耗能覆盖配方的最低品质材料，所以有更差材料可用时，不会吃掉你最好的材料。 |
| 制作加成突破 100 级<br>`CraftingBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 当装备、食物或其他模组把制作技能推到 100 级以上时，让制作加成继续增长。关闭后，无论技能被推得多高，所有加成都停在 100 级时的数值。等级需求始终按提升后的等级计算。每种材料的返还量不超过该次配方用量。 |

<a id="g05-24"></a>

### 技能 · 烹饪

`[Skills.Cooking]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 烹饪精通<br>`KitchenMastery` | 开启 | 开关 | 服务器 | 启用烹饪流程优化。 |
| 100 级时的烹饪速度<br>`CookingSpeedAt100` | `0.1` | 0～0.5 | 服务器 | 烹饪速度的最大提升幅度，幅度较小。 |
| 100 级时的烧焦宽限<br>`BurnGraceAt100` | `0.2` | 0～2 | 服务器 | 预留的烧焦窗口延长目标；仅在制作台实现提供了安全计时器时才生效。 |
| 影响发酵桶<br>`AffectFermenter` | 关闭 | 开关 | 服务器 | 默认关闭，以免干扰 BAO 的炼金生产链。 |
| 开启烹饪<br>`EnableCooking` | 开启 | 开关 | 服务器 | 开启烹饪技能改动。 |
| 开启烹饪变质减少<br>`EnableCookingDegradeReduction` | 开启 | 开关 | 服务器 | 开启时，烹饪有助于防止食物随时间变质。 |
| 开启额外烹饪物品<br>`EnableCookingBonusItems` | 开启 | 开关 | 服务器 | 开启或关闭获得额外食物。 |
| 额外烹饪物品需要等级<br>`RequiredLevelForBonusCookingItems` | `10` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。开始制作额外食物所需的最低等级。 |
| 获得额外烹饪物品的几率<br>`ChanceForCookingBonusItems` | `0.4` | 0～1 | 服务器 | 100 级时制作额外食物的几率。0.4 即 40% 几率。 |
| 额外烹饪物品最大数量<br>`CookingBonusItemMaxAmount` | `3` | 0～10 | 服务器 | 作为奖励最多能获得多少份熟食，每份都会额外判定一次几率。 |
| 烹饪烧糊减少<br>`CookingBurnReduction` | `0.5` | 0.1～1 | 服务器 | 对食物递减收益施加的偏差量，随玩家烹饪技能变化。数值为 1 且烹饪 100 级时食物永不变质。 |
| 开启烹饪连击<br>`EnableCookingStreak` | 开启 | 开关 | 服务器 | 开启烹饪连击。连续烹饪多种食物可获得额外烹饪经验，且随烹饪数量递增。在煮锅制作以及从烹饪台或烤箱取下熟食都算。 |
| 烹饪连击每份食物加成<br>`CookingStreakBonusPerFood` | `0.1` | 0～1 | 服务器 | 每连续烹饪一份食物，为下一份增加多少额外烹饪经验。0.1 表示连击中的每份食物多 10% 经验。 |
| 烹饪连击最大加成<br>`CookingStreakMaxBonus` | `1` | 0～10 | 服务器 | 烹饪连击能达到的最大加成。1 表示双倍经验。 |
| 烹饪连击超时<br>`CookingStreakTimeout` | `120` | 0～600 | 服务器 | 连击结束前可以多少秒不烹饪。制作其他东西或把生食放到烹饪台不会中断连击。0 表示连击永不结束。 |
| 显示烹饪连击文字<br>`CookingStreakShowText` | 开启 | 开关 | 本机 | 连击提升时弹窗显示当前烹饪连击加成。这是每位玩家自己的设置。 |
| 开启吃东西获得烹饪经验<br>`EnableCookingEatXP` | 开启 | 开关 | 服务器 | 吃东西时给烹饪经验，按食物提供的总生命、耐力和埃达变化。 |
| 每点食物属性给烹饪经验<br>`CookingEatXPPerFoodStat` | `0.01` | 0～1 | 服务器 | 吃东西时每点食物属性（生命 + 耐力 + 埃达）获得的烹饪经验。0.01 时，一份 40 生命、30 耐力的食物给 0.7 经验，约等于从烹饪台取走一份物品。 |
| 烹饪回耐力<br>`EnableCookingStaminaRegen` | 开启 | 开关 | 服务器 | 能回血的食物同时也回复耐力。额外回复和正常耐力回复一样会受到加成，也会被打断。 |
| 烹饪回耐力所需等级<br>`CookingStaminaRegenRequiredLevel` | `25` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。达到该烹饪等级后，食物开始回耐力。 |
| 回耐力系数<br>`CookingStaminaRegenFactor` | `0.25` | 0～2 | 服务器 | 烹饪 100 级时，已吃下的食物每秒回复的耐力，按其治疗量的比例计，并随烹饪等级缩放。0.25 即四分之一：每 10 秒回 4 点生命的食物，每秒也回 1 点耐力。 |
| 烹饪加成突破 100 级<br>`CookingBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 当装备、食物或其他模组把烹饪技能推到 100 级以上时，让烹饪加成继续增长。关闭后，无论技能被推得多高，所有加成都停在 100 级时的数值。等级需求始终按提升后的等级计算。 |

<a id="g05-25"></a>

### 技能 · 经验倍率

`[Skills.Progression.Multipliers]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 剑经验<br>`SwordsXP` | `1` | 0～10 | 服务器 | 剑的经验倍率。 |
| 刀经验<br>`KnivesXP` | `1` | 0～10 | 服务器 | 刀的经验倍率。 |
| 棍经验<br>`ClubsXP` | `1` | 0～10 | 服务器 | 棍的经验倍率。 |
| 长柄武器经验<br>`PolearmsXP` | `1` | 0～10 | 服务器 | 长柄武器的经验倍率。 |
| 矛经验<br>`SpearsXP` | `1` | 0～10 | 服务器 | 矛的经验倍率。 |
| 格挡经验<br>`BlockingXP` | `1` | 0～10 | 服务器 | 格挡的经验倍率。 |
| 斧经验<br>`AxesXP` | `1` | 0～10 | 服务器 | 斧的经验倍率。 |
| 弓经验<br>`BowsXP` | `1` | 0～10 | 服务器 | 弓的经验倍率。 |
| 元素魔法经验<br>`ElementalMagicXP` | `1` | 0～10 | 服务器 | 元素魔法的经验倍率。 |
| 嗜血魔法经验<br>`BloodMagicXP` | `1` | 0～10 | 服务器 | 嗜血魔法的经验倍率。 |
| 小拳拳经验<br>`UnarmedXP` | `1` | 0～10 | 服务器 | 小拳拳的经验倍率。 |
| 镐经验<br>`PickaxesXP` | `1` | 0～10 | 服务器 | 镐的经验倍率。 |
| 伐木经验<br>`WoodCuttingXP` | `1` | 0～10 | 服务器 | 伐木的经验倍率。 |
| 弩经验<br>`CrossbowsXP` | `1` | 0～10 | 服务器 | 弩的经验倍率。 |
| 跳跃经验<br>`JumpXP` | `1` | 0～10 | 服务器 | 跳跃的经验倍率。 |
| 潜行经验<br>`SneakXP` | `1` | 0～10 | 服务器 | 潜行的经验倍率。 |
| 跑经验<br>`RunXP` | `1` | 0～10 | 服务器 | 跑的经验倍率。 |
| 游泳经验<br>`SwimXP` | `1` | 0～10 | 服务器 | 游泳的经验倍率。 |
| 钓鱼经验<br>`FishingXP` | `1` | 0～10 | 服务器 | 钓鱼的经验倍率。 |
| 烹饪经验<br>`CookingXP` | `1` | 0～10 | 服务器 | 烹饪的经验倍率。 |
| 耕作经验<br>`FarmingXP` | `1` | 0～10 | 服务器 | 耕作的经验倍率。 |
| 制作经验<br>`CraftingXP` | `1` | 0～10 | 服务器 | 制作的经验倍率。 |
| 闪避经验<br>`DodgeXP` | `1` | 0～10 | 服务器 | 闪避的经验倍率。 |
| 乘骑经验<br>`RideXP` | `1` | 0～10 | 服务器 | 乘骑的经验倍率。 |

<a id="g05-27"></a>

### 技能 · 客户端配置

`[Skills.ClientConfig]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 范围开关快捷键<br>`AOEToggleHotkey` | `N` | 快捷键 | 本机 | 切换范围收割、范围采矿和范围种植的热键。在制作窗口中，当锻造技能足够高时，改为切换所制物品是否变为轻量化。 |
| 显示解锁提示<br>`ShowUnlockMessages` | 开启 | 开关 | 本机 | 技能升级解锁新功能时，在你的屏幕中央显示提示。 |

<a id="g05-28"></a>

### 技能 · 格挡

`[Skills.Blocking]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 开启格挡<br>`EnableBlocking` | 开启 | 开关 | 服务器 | 开启格挡技能改动。 |
| 格挡强度需要等级<br>`BlockPowerRequiredLevel` | `25` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。开始根据技能应用格挡强度倍率的等级。 |
| 格挡强度倍率<br>`BlockPowerFactor` | `0.75` | 0.5～2 | 服务器 | 格挡强度随技能提升的倍率。原版为 0.5。 |
| 格挡获得耐力需要等级<br>`BlockStaminaGainRequiredLevel` | `40` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。开始根据技能应用格挡获得耐力倍率的等级。 |
| 格挡获得耐力倍率<br>`BlockStaminaGainFactor` | `0.5` | 0.5～2 | 服务器 | 根据格挡等级返还多少格挡耐力。它受角色格挡等级影响。100 级时返还为你格挡耐力消耗的 2 倍。 |
| 开启招架获得耐力<br>`EnableParryStaminaGain` | 关闭 | 开关 | 服务器 | 开启招架时获得耐力。数值基于格挡获得耐力倍率。 |
| 格挡加成突破 100 级<br>`BlockingBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 当装备、食物或其他模组把格挡技能推到 100 级以上时，让格挡加成继续增长。关闭后，无论技能被推得多高，所有加成都停在 100 级时的数值。等级需求始终按提升后的等级计算。 |

<a id="g05-29"></a>

### 技能 · 嗜血魔法

`[Skills.BloodMagic]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 开启嗜血魔法<br>`EnableBloodMagic` | 开启 | 开关 | 服务器 | 开启嗜血魔法技能改动。 |
| 嗜血魔法经验按盾伤害比率<br>`BloodMagicXPForShieldDamageRatio` | `50` | 1～200 | 服务器 | 每造成盾伤害获得多少经验。50 表示每 50 点伤害获得一次。 |
| 嗜血魔法经验<br>`BloodMagicXP` | `1` | 0.1～10 | 服务器 | 获得的经验量，供其他嗜血魔法技能设置使用。 |
| 启用血魔法护盾重置<br>`EnableBloodMagicShieldReset` | 开启 | 开关 | 服务器 | 给已有护盾的目标再套一层新护盾时，是否重置该护盾能吸收的总伤害。原版行为：刷新护盾只延长持续时间，不重置可吸收的总伤害。 |
| 护盾重置所需血魔法等级<br>`BloodMagicShieldResetLevel` | `50` | 1～100 | 服务器 | 重新施加护盾时可重置护盾生命值所需的最低血魔法等级。若未开启血魔法技能改动或未开启「血魔法护盾重置」，此项无效。 |

<a id="g05-30"></a>

### 技能 · 元素魔法

`[Skills.ElementalMagic]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 元素魔法开关<br>`EnableElementalMagic` | 开启 | 开关 | 服务器 | 启用元素魔法技能的相关改动。 |
| 弹道收束<br>`EnableElementalMagicSpreadReduction` | 开启 | 开关 | 服务器 | 启用后，元素魔法技能等级越高，使用该技能的法杖射出的弹道越集中。 |
| 收束起始等级<br>`ElementalMagicSpreadReductionLevel` | `25` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。元素魔法技能达到这个等级后才开始收束弹道。低于此等级时，元素魔法武器维持原本的散布。 |
| 弹道收束程度<br>`ElementalMagicProjectileSpreadReduction` | `0.5` | 0～1 | 服务器 | 技能到 100 级时弹道收束的程度。填 0.5 表示 100 级的元素魔法武器散布减少 50%。原版为 0.0。 |

<a id="g05-31"></a>

### 技能 · 闪避

`[Skills.Dodge]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用闪避技能<br>`EnableDodge` | 开启 | 开关 | 服务器 | 启用闪避技能的改动。 |
| 闪避加成可超 100 级<br>`DodgeBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 装备、食物或其他 MOD 把技能推过 100 级时，闪避加成可继续按 100 级以上的数值增长。关闭则无论技能推多高，所有加成都停在 100 级的数值。等级需求始终按提升后的等级算。 |

<a id="g05-32"></a>

### 技能 · 钓鱼

`[Skills.Fishing]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 开启材料品质影响产出<br>`EnableQualityIngredientScaling` | 开启 | 开关 | 服务器 | 需要整条鱼的配方，现在使用更高品质的鱼时会产出更多，并始终消耗能覆盖配方的最低品质鱼。原版只在把鱼做成生鱼时才结算鱼品质，否则会欣然用掉你最好的渔获，却给出和品质 1 的鱼相同的产出。 |
| 材料品质产出倍率<br>`QualityIngredientOutputMultiplier` | `1` | 0～10 | 服务器 | 鱼品质提升制作数量的强度。1 表示高于 1 级的每级品质多产出 1 份结果，所以品质 5 的鮟鱇鱼会产出 5 份鱼卷而不是 1 份。它会乘以配方自身的品质结果倍率，所以由其他模组修改的配方会保持自身变化。 |
| 品质加成只对鱼有效<br>`RestrictQualityScalingToFish` | 开启 | 开关 | 服务器 | 仅让鱼获得额外产出。此项只限制加成数量——始终消耗能覆盖配方的最低品质材料，以及把材料品质带入制作装备（ScaleCraftedEquipmentQuality），这些无论如何都适用于所有情况。关闭此项会影响灰烬之地武器（同样带有品质等级）以及为其他材料赋予品质等级的模组——那样这些配方也会开始产出更多。 |
| 不可堆叠物品制作产出加成<br>`ScaleNonStackingCraftOutputs` | 开启 | 开关 | 服务器 | 同时让结果不可堆叠的配方也享受产出加成，例如以鱼为基础的蜜酒基底。原版会跳过这些配方的额外制作判定。制作超出容量是安全的——会以免物品栏已满的提示拒绝制作，而不是丢失物品。 |
| 钓鱼加成可超 100 级<br>`FishingBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 装备、食物或其他 MOD 把技能推过 100 级时，钓鱼加成可继续按 100 级以上的数值增长。关闭则无论技能推多高，所有加成都停在 100 级的数值。等级需求始终按提升后的等级算。 |

<a id="g05-33"></a>

### 技能 · 锻造

`[Skills.Forging]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 开启锻造<br>`EnableForging` | 开启 | 开关 | 服务器 | 开启锻造技能。关闭时该技能从技能面板隐藏，玩家保留等级，重新开启后恢复。 |
| 开启一级工作台加成<br>`EnableStationBonusTier1` | 开启 | 开关 | 服务器 | 开启一级制作站等级加成。 |
| 一级工作台加成等级<br>`StationBonusTier1Level` | `25` | 0～100 | 服务器 | 一级工作台加成生效所需的锻造等级。 |
| 一级加成工作台<br>`StationBonusTier1Stations` | `$piece_workbench,$piece_forge` | 文本 | 服务器 | 以逗号分隔的制作站名称列表（例如：$piece_workbench），这些工作台获得一级加成。 |
| 一级工作台加成数量<br>`StationBonusTier1Amount` | `1` | 0～10 | 服务器 | 一级工作台加成为其工作台增加多少等级。 |
| 开启二级工作台加成<br>`EnableStationBonusTier2` | 开启 | 开关 | 服务器 | 开启二级制作站等级加成。 |
| 二级工作台加成等级<br>`StationBonusTier2Level` | `50` | 0～100 | 服务器 | 二级工作台加成生效所需的锻造等级。 |
| 二级加成工作台<br>`StationBonusTier2Stations` | `$piece_blackforge,$piece_magetable` | 文本 | 服务器 | 以逗号分隔的制作站名称列表（例如：$piece_blackforge），这些工作台获得二级加成。同时出现在两阶中的工作台会获得两种加成。 |
| 二级工作台加成数量<br>`StationBonusTier2Amount` | `1` | 0～10 | 服务器 | 二级工作台加成为其工作台增加多少等级。 |
| 开启精炼加成<br>`EnableRefinementBonus` | 开启 | 开关 | 服务器 | 开启锻造以提升你在潜能熔炉的成功率。加成随锻造等级提升，满值于 100 级时生效。 |
| 精炼加成等级<br>`RefinementBonusLevel` | `0` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。潜能熔炉加成开始生效所需的锻造等级。 |
| 精炼成功几率加成<br>`RefineSuccessChanceBonus` | `0.2` | 0～1 | 服务器 | 在锻造 100 级时，加到精炼成功几率上的数值。原版偶像有 0.65 成功率，所以 0.2 会使其变为 0.85。 |
| 精炼损坏几率减少<br>`RefineBreakChanceReduction` | `1` | 0～1 | 服务器 | 在锻造 100 级时，从“精炼失败摧毁物品”的几率中移除多少。1 表示 100 级时失败绝不会摧毁物品，而是降低其等级。 |
| 精炼损坏返还加成<br>`RefineBreakRefundBonus` | `0.35` | 0～1 | 服务器 | 在锻造 100 级时，精炼摧毁物品时返还材料比例上叠加的数值。原版偶像返还 0.35，所以 0.35 会使其变为 0.7。 |
| 开启精炼损耗<br>`EnableRefinementDecay` | 开启 | 开关 | 服务器 | 精炼超过 RefineDecayStartLevel 后，每级都更难：成功率降低，物品损坏时返还的材料更少，锻造的防损坏保护也会衰减。防止物品被精炼到离谱等级。 |
| 精炼损耗起始等级<br>`RefineDecayStartLevel` | `10` | 1～200 | 服务器 | 精炼到该等级及以内保持正常几率，超过后每级受 RefineDecayRate 惩罚。 |
| 精炼损耗速率<br>`RefineDecayRate` | `0.05` | 0～1 | 服务器 | 超过 RefineDecayStartLevel 后每级损失的精炼几率比例，按复利计算。0.05 表示超 1 级剩 95%，超 5 级剩 77%，超 10 级剩 60%。作用于成功率、损坏时的返还材料以及锻造的防损坏保护。 |
| 限制超上限精炼破碎的返还量<br>`CapRefinedBreakRefund` | 开启 | 开关 | 服务器 | 已超过精炼等级上限的物品在潜能熔炉破碎时，只返还上限以内各级消耗的材料。关闭后按原版规则返还，物品每多一级都会增加返还量。 |
| 精炼即时判定<br>`RollRefinementsWhenAttempted` | 开启 | 开关 | 服务器 | 「潜能熔炉」会在你每次尝试精炼的那一刻重新摇一次结果。关掉后改用游戏自带的判定，其结果对每个角色、物品和等级都是提前定好的。即使关闭锻造，此项仍然生效。 |
| 开启精制<br>`EnableMasterwork` | 开启 | 开关 | 服务器 | 开启精制装备。由熟练铁匠制作或升级的武器、护甲和盾牌会得到强化。 |
| 精制等级<br>`MasterworkLevel` | `75` | 0～100 | 服务器 | 制作精制装备所需的锻造等级。 |
| 精制属性加成<br>`MasterworkStatBonus` | `0.1` | 0～2 | 服务器 | 精制强化伤害（武器）、护甲（护甲）和格挡强度（盾牌）的程度。0.1 即 10%。 |
| 开启轻量化<br>`EnableLightweight` | 开启 | 开关 | 服务器 | 开启轻量化装备。由熟练铁匠制作或升级的武器、护甲和盾牌会更轻，并更少拖慢你。 |
| 轻量化等级<br>`LightweightLevel` | `90` | 0～100 | 服务器 | 制作轻量化装备所需的锻造等级。 |
| 轻量化重量减少<br>`LightweightWeightReduction` | `0.9` | 0～1 | 服务器 | 轻量化装备降低物品重量的程度。0.9 使其重量变为正常的 10%。 |
| 轻量化移动惩罚减少<br>`LightweightMovementPenaltyReduction` | `0.5` | 0～1 | 服务器 | 轻量化装备在装备时降低物品移动速度惩罚的程度。0.5 将其减半。 |
| 轻量化无惩罚属性加成<br>`LightweightNoPenaltyStatBonus` | `0.05` | 0～2 | 服务器 | 无移动速度惩罚的轻量化装备，转而获得相应更多的伤害、护甲或格挡强度。0.05 即 5%。 |
| 锻造工作台经验权重<br>`ForgingStationXPWeights` | `$piece_workbench:1,$piece_forge:1.5,$piece_blackforge:2,$piece_magetable:2` | 文本 | 服务器 | 以逗号分隔的制作站名称和经验倍率列表（名称:倍率）。在这些工作台制作的任何物品都会给锻造经验，而在此制作或升级的装备会按倍率给经验。来自其他工作台的装备使用倍率 1。 |
| 锻造工作台制作经验<br>`ForgingStationCraftXP` | `0.5` | 0～20 | 服务器 | 在 ForgingStationXPWeights 中的工作台制作任何物品获得的锻造经验。 |
| 锻造装备制作经验<br>`ForgingEquipmentCraftXP` | `1` | 0～20 | 服务器 | 制作武器、护甲部件或盾牌获得的锻造经验。随工作台倍率和配方的最低工作台等级提升。 |
| 锻造升级经验<br>`ForgingUpgradeXP` | `1` | 0～20 | 服务器 | 升级武器、护甲部件或盾牌获得的锻造经验。随工作台倍率和新的品质等级变化。 |
| 锻造精炼尝试经验<br>`ForgingRefineAttemptXP` | `2` | 0～20 | 服务器 | 在潜能熔炉每次精炼尝试获得的锻造经验。随所尝试的品质等级提升。 |
| 锻造精炼成功经验倍率<br>`ForgingRefineSuccessXPMultiplier` | `2` | 1～10 | 服务器 | 精炼尝试成功时，乘以精炼经验。 |
| 锻造不给经验的物品<br>`ForgingNoXPItems` | [查看完整值](#value2) | 文本 | 服务器 | 以逗号分隔的物品预制件名列表，制作、升级或精炼这些物品不给锻造经验。条目以 \* 结尾可匹配所有以它开头的预制件。 |
| 锻造用金属材料<br>`ForgingMetalIngredients` | [查看完整值](#value3) | 文本 | 服务器 | 以逗号分隔的、视为金属的材料预制件名列表。配方不含这些材料的物品，其锻造经验按 ForgingNonMetalXPMultiplier 折算。条目以 \* 结尾可匹配所有以它开头的预制件。 |
| 锻造非金属经验倍率<br>`ForgingNonMetalXPMultiplier` | `0.5` | 0～1 | 服务器 | 不含金属制作的物品的锻造经验倍率（见 ForgingMetalIngredients）。 |
| 锻造加成突破 100 级<br>`ForgingBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 当装备、食物或其他模组把锻造技能推到 100 级以上时，让锻造加成继续增长。关闭后，无论技能被推得多高，所有加成都停在 100 级时的数值。等级需求始终按提升后的等级计算。可让锻造对损坏的保护在很长一段等级内始终领先于精炼损耗。 |

<a id="g05-34"></a>

### 技能 · 跳跃

`[Skills.Jump]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 开启跳跃<br>`EnableJump` | 开启 | 开关 | 服务器 | 开启跳跃技能改动。 |
| 跳跃三项满额等级<br>`JumpFullRewardLevel` | `25` | 1～100 | 服务器 | 线性增长时，跳跃高度、摔落减伤和安全落差从 0 级同步增长，在此等级达到各自上限。超过此等级不再增加。 |
| 跳跃高度倍率<br>`JumpHeightFactor` | `125` | 50～300 | 服务器 | 满额时的目标跳跃高度百分比。100 表示不变，125 表示跳跃高度提高 25%。关闭线性增长后沿用原起跳速度公式。 |
| 跳跃高度需要等级<br>`JumpHeightRequiredLevel` | `10` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。获得跳跃高度加成所需的最低跳跃技能等级。 |
| 开启摔落伤害减少<br>`EnableFallDamageReduction` | 开启 | 开关 | 服务器 | 开启基于跳跃技能的摔落伤害减少。 |
| 摔落伤害减少倍率<br>`FallDamageReductionFactor` | `0.5` | 0～1 | 服务器 | 满额时减免的摔落伤害比例。0.5 表示减少 50%。 |
| 摔落伤害减少需要等级<br>`FallDamageReductionRequiredLevel` | `15` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。获得摔落伤害减少所需的最低跳跃技能等级。 |
| 开启摔落伤害高度加成<br>`EnableFallDamageHeightBonus` | 开启 | 开关 | 服务器 | 开启跳跃技能影响你摔多高不会受到摔落伤害。 |
| 摔落伤害高度需要等级<br>`FallDamageHeightRequiredLevel` | `25` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。开始提升“不受摔落伤害的最大高度”所需的等级。 |
| 摔落伤害高度加成<br>`FallDamageHeightBonus` | `3` | 0～50 | 服务器 | 满额时额外增加的安全落差（米），基础值为 4 米。 |
| 跳跃加成突破 100 级<br>`JumpBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 仅在关闭「技能奖励线性增长」时允许跳跃加成突破 100 级。线性模式始终以三项满额等级为上限。 |

<a id="g05-35"></a>

### 技能 · 骑乘

`[Skills.Ride]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用骑乘技能<br>`EnableRide` | 开启 | 开关 | 服务器 | 启用骑乘技能的改动。 |
| 骑乘加成可超 100 级<br>`RideBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 装备、食物或其他 MOD 把技能推过 100 级时，骑乘加成可继续按 100 级以上的数值增长。关闭则无论技能推多高，所有加成都停在 100 级的数值。等级需求始终按提升后的等级算。 |

<a id="g05-36"></a>

### 技能 · 奔跑

`[Skills.Run]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 开启奔跑<br>`EnableRun` | 开启 | 开关 | 服务器 | 开启奔跑技能改动。 |
| 奔跑速度倍率<br>`RunSpeedFactor` | `0.005` | 0.001～0.06 | 服务器 | 根据奔跑等级提升的奔跑速度程度。每级施加的量，0.005 表示奔跑 100 级时奔跑速度提升 50%。 |
| 奔跑加成突破 100 级<br>`RunBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 当装备、食物或其他模组把奔跑技能推到 100 级以上时，让奔跑加成继续增长。关闭后，无论技能被推得多高，所有加成都停在 100 级时的数值。等级需求始终按提升后的等级计算。 |

<a id="g05-37"></a>

### 技能 · 游泳

`[Skills.Swimming]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 开启游泳<br>`EnableSwimming` | 开启 | 开关 | 服务器 | 开启游泳技能改动。 |
| 开启游泳耐力消耗减少<br>`EnableSwimStaminaCostReduction` | 开启 | 开关 | 服务器 | 开启游泳耐力消耗减少。 |
| 游泳速度需要等级<br>`SwimSpeedRequiredLevel` | `25` | 0～100 | 服务器 | 线性增长时，基础速度加成 +1 在此等级达到满额，额外加成仍按游泳等级计算。关闭线性增长后，此项为解锁等级。 |
| 游泳速度倍率<br>`SwimmingSpeedFactor` | `3` | 0.1～10 | 服务器 | 根据游泳等级提升的游泳速度程度。它受角色游泳等级影响。技能 100 级时满值生效。 |
| 游泳耐力减少等级<br>`SwimStaminaReductionLevel` | `50` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。开始根据技能应用游泳耐力消耗减少的等级。 |
| 游泳耐力消耗减少倍率<br>`SwimStaminaCostReductionFactor` | `0.5` | 0.1～1 | 服务器 | 根据游泳等级降低的游泳耐力消耗程度。它受角色游泳等级影响。技能 100 级时满值生效。 |
| 游泳加成突破 100 级<br>`SwimmingBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 当装备、食物或其他模组把游泳技能推到 100 级以上时，让游泳加成继续增长。关闭后，无论技能被推得多高，所有加成都停在 100 级时的数值。等级需求始终按提升后的等级计算。 |

<a id="g05-38"></a>

### 技能 · 武器技能

`[Skills.WeaponSkills]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 开启武器技能<br>`EnableWeaponSkill` | 开启 | 开关 | 服务器 | 开启武器技能改动。 |
| 武器技能耐力减少<br>`WeaponSkillStaminaReduction` | `0.5` | 0～1 | 服务器 | 根据武器技能等级、于 100 级时降低的耐力程度。0.5 表示武器技能 100 级时耐力消耗减少 50%。 |
| 武器技能招架加成<br>`WeaponSkillParryBonus` | `1` | 0～10 | 服务器 | 招架攻击可获得的额外经验量。 |
| 武器技能拉弓耐力消耗减少<br>`WeaponSkillBowDrawStaminaCostReduction` | `0.5` | 0～1 | 服务器 | 根据武器技能等级、于 100 级时降低的耐力程度。0.5 表示武器技能 100 级时耐力消耗减少 50%。原版为 0.33。 |
| 武器技能装备需要等级<br>`WeaponSkillEquipRequiredLevel` | `45` | 0～100 | 服务器 | 仅在关闭「技能奖励线性增长」时生效。开始根据技能应用装备速度加成的等级。 |
| 武器技能装备速度倍率<br>`WeaponSkillEquipSpeedFactor` | `2` | 0～20 | 服务器 | 根据武器技能，装备速度的提升程度。 |
| 开启弩的装填停顿<br>`EnableCrossbowReloadPause` | 开启 | 开关 | 服务器 | 当弩术技能达到 CrossbowReloadPauseLevel 后，奔跑、跳跃和闪避会暂停弩的装填，而不是重新开始。 |
| 弩装填停顿等级<br>`CrossbowReloadPauseLevel` | `50` | 0～100 | 服务器 | 奔跑、跳跃和闪避改为暂停装填（而非重新开始）所需的弩术技能等级。 |
| 施法动作暂停装填<br>`EnableMagicReloadPause` | 开启 | 开关 | 服务器 | 当元素或血魔法武器的魔法技能达到「暂停装填所需等级」后，疾跑、跳跃和闪避会暂停其装填，而不是重新开始装填。 |
| 暂停装填所需魔法等级<br>`MagicReloadPauseLevel` | `50` | 0～100 | 服务器 | 元素或血魔法技能（取决于武器所属）达到该等级后，疾跑、跳跃和闪避会暂停装填，而非重新开始装填。 |
| 开启弩距离经验<br>`EnableCrossbowDistanceXP` | 开启 | 开关 | 服务器 | 弩命中时根据目标距离给予额外经验。 |
| 弩距离经验最大加成<br>`CrossbowDistanceXPMaxBonus` | `5` | 0～20 | 服务器 | 命中距离达到 CrossbowDistanceXPMaxDistance 或更远时的额外弩经验，从零距离起线性增长。5 表示 +500% 经验（6 倍）。 |
| 弩距离经验最大距离<br>`CrossbowDistanceXPMaxDistance` | `150` | 10～500 | 服务器 | 达到完整 CrossbowDistanceXPMaxBonus 加成所需的与命中点的距离（米）。 |
| 弓的远距经验<br>`EnableBowDistanceXP` | 开启 | 开关 | 服务器 | 弓命中按箭矢飞行距离给额外经验。近距离几乎或完全不给，远射给得多得多。 |
| 远距经验上限加成<br>`BowDistanceXPMaxBonus` | `8` | 0～20 | 服务器 | 在「远距经验最大距离」及更远处命中时的额外弓经验。8 即 800% 加成（9 倍经验）。 |
| 远距经验起算距离<br>`BowDistanceXPMinDistance` | `15` | 0～100 | 服务器 | 比这更近（米）的弓命中不给额外经验。加成由此处开始增长。 |
| 远距经验最大距离<br>`BowDistanceXPMaxDistance` | `100` | 10～500 | 服务器 | 达到「远距经验上限加成」的距离（米）。应大于「远距经验起算距离」。 |
| 远距经验曲线<br>`BowDistanceXPCurve` | `2` | 1～5 | 服务器 | 加成在起算距离与最大距离之间增长得多陡。1 为均匀增长（弩就是这种），2 把大部分加成留给最远的射击（一半距离只得四分之一），数值越高越陡。 |
| 武器技能加成突破 100 级<br>`WeaponSkillBonusesPastLevel100` | 关闭 | 开关 | 服务器 | 当装备、食物或其他模组把武器技能推到 100 级以上时，让武器加成继续增长。关闭后，无论技能被推得多高，所有加成都停在 100 级时的数值。等级需求始终按提升后的等级计算。 |

<a id="g05-39"></a>

### 技能 · 技能成长速率

`[Skills.Progression.Rates]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 技能奖励线性增长<br>`LinearRewards` | 开启 | 开关 | 服务器 | 数值加成从 0 级起逐级增长。固定奖励在原解锁等级达到上限，跳跃三项共用满额等级。特殊能力保留解锁条件。关闭后恢复原等级门槛。 |
| 开启知识共享<br>`EnableKnowledgeSharing` | 开启 | 开关 | 服务器 | 开启共享知识，若你已有其他高等级技能（例如切换主武器技能），可让低等级技能更快获取经验。 |
| 动物驯服技能经验获取速度<br>`AnimalTamingSkillGainRate` | `1` | 0～50 | 服务器 | 该技能经验的获取速度。 |
| 航海技能经验获取速度<br>`VoyagerSkillGainRate` | `4` | 0～50 | 服务器 | 该技能经验的获取速度。 |
| 共享知识技能经验加成速度<br>`SharedKnowledgeSkillBonusRate` | `1.5` | 0～10 | 服务器 | 追赶低于你最高等级的技能时，共享知识经验加成的最大强度。 |
| 共享知识上限<br>`SharedKnowledgeCap` | `5` | 0～50 | 服务器 | 共享知识停止提供加成时，低于你最高技能等级的级数。例如：最高技能 90，设置为 5 时，任何 85 级及以上的技能都不会获得经验加成。 |
| 共享知识忽略列表<br>`SharedKnowledgeIgnoreList` | 空文本 | 文本 | 服务器 | 计算共享知识时忽略的技能列表，以逗号分隔。这对经验曲线差异极大或你不想加速成长的技能很有用。无效的技能名称会被忽略。 |
| 剑技能经验获取速度<br>`SwordsSkillGainRate` | `1` | 0～50 | 服务器 | 剑技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 刀技能经验获取速度<br>`KnivesSkillGainRate` | `1` | 0～50 | 服务器 | 刀技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 棍技能经验获取速度<br>`ClubsSkillGainRate` | `1` | 0～50 | 服务器 | 棍技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 长柄武器技能经验获取速度<br>`PolearmsSkillGainRate` | `1` | 0～50 | 服务器 | 长柄武器技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 矛技能经验获取速度<br>`SpearsSkillGainRate` | `1` | 0～50 | 服务器 | 矛技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 格挡技能经验获取速度<br>`BlockingSkillGainRate` | `1` | 0～50 | 服务器 | 格挡技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 斧技能经验获取速度<br>`AxesSkillGainRate` | `1` | 0～50 | 服务器 | 斧技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 弓技能经验获取速度<br>`BowsSkillGainRate` | `1` | 0～50 | 服务器 | 弓技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 元素魔法技能经验获取速度<br>`ElementalMagicSkillGainRate` | `1` | 0～50 | 服务器 | 元素魔法技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 嗜血魔法技能经验获取速度<br>`BloodMagicSkillGainRate` | `1` | 0～50 | 服务器 | 嗜血魔法技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 徒手技能经验获取速度<br>`UnarmedSkillGainRate` | `1` | 0～50 | 服务器 | 小拳拳技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 镐技能经验获取速度<br>`PickaxesSkillGainRate` | `1` | 0～50 | 服务器 | 镐技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 砍树技能经验获取速度<br>`WoodCuttingSkillGainRate` | `1` | 0～50 | 服务器 | 伐木技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 弩技能经验获取速度<br>`CrossbowsSkillGainRate` | `1` | 0～50 | 服务器 | 弩技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 跳跃技能经验获取速度<br>`JumpSkillGainRate` | `1` | 0～50 | 服务器 | 跳跃技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 潜行技能经验获取速度<br>`SneakSkillGainRate` | `1` | 0～50 | 服务器 | 潜行技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 奔跑技能经验获取速度<br>`RunSkillGainRate` | `1` | 0～50 | 服务器 | 跑技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 游泳技能经验获取速度<br>`SwimSkillGainRate` | `1` | 0～50 | 服务器 | 游泳技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 钓鱼技能经验获取速度<br>`FishingSkillGainRate` | `1` | 0～50 | 服务器 | 钓鱼技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 烹饪技能经验获取速度<br>`CookingSkillGainRate` | `1` | 0～50 | 服务器 | 烹饪技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 种植技能经验获取速度<br>`FarmingSkillGainRate` | `1` | 0～50 | 服务器 | 耕作技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 制作技能经验获取速度<br>`CraftingSkillGainRate` | `1` | 0～50 | 服务器 | 制作技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 闪避技能经验获取速度<br>`DodgeSkillGainRate` | `1` | 0～50 | 服务器 | 闪避技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 乘骑技能经验获取速度<br>`RideSkillGainRate` | `1` | 0～50 | 服务器 | 乘骑技能经验的获取速度。1 为默认速度，低于 1 会减慢获取，0 则完全停止获取。 |
| 活力技能成长倍率（Balrond）<br>`VitalityskillSkillGainRate` | `1` | 0～50 | 服务器 | 调整活力技能的经验获取量。1 为正常速度，0 停止获取。 |
| 奥秘技能成长倍率（Balrond）<br>`ArcanaskillSkillGainRate` | `1` | 0～50 | 服务器 | 调整奥秘技能的经验获取量。1 为正常速度，0 停止获取。 |
| 耐性技能成长倍率（Balrond）<br>`EnduranceskillSkillGainRate` | `1` | 0～50 | 服务器 | 调整耐性技能的经验获取量。1 为正常速度，0 停止获取。 |
| 探索技能成长倍率（Balrond）<br>`ExplorationskillSkillGainRate` | `1` | 0～50 | 服务器 | 调整探索技能的经验获取量。1 为正常速度，0 停止获取。 |
| 坚毅技能成长倍率（Balrond）<br>`FortitudeskillSkillGainRate` | `1` | 0～50 | 服务器 | 调整坚毅技能的经验获取量。1 为正常速度，0 停止获取。 |
| 负重技能成长倍率（Balrond）<br>`HaulingskillSkillGainRate` | `1` | 0～50 | 服务器 | 调整负重技能的经验获取量。1 为正常速度，0 停止获取。 |
| 航行技能成长倍率（Balrond）<br>`SailingskillSkillGainRate` | `1` | 0～50 | 服务器 | 调整航行技能的经验获取量。1 为正常速度，0 停止获取。 |
| 驯养技能成长倍率（Balrond）<br>`TamingskillSkillGainRate` | `1` | 0～50 | 服务器 | 调整驯养技能的经验获取量。1 为正常速度，0 停止获取。 |

<a id="g05-40"></a>

### 技能 · 额外耐力

`[Skills.ExtraStamina]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 额外基础耐力<br>`EnableExtraStamina` | 关闭 | 开关 | 服务器 | 启用：非战斗体能技能升级时获得额外基础耐力。 |
| 每项技能的额外耐力<br>`ExtraStaminaPerSkill` | `10` | 0～100 | 服务器 | 各项技能在 100 级时提供的额外基础耐力；加成随等级线性增长至 100 级。 |
| 提供额外耐力的技能<br>`EnableExtraStaminaSkills` | 游泳、钓鱼、潜行、跳跃、闪避、骑乘、伐木、挖矿、奔跑、负重 `Swim, Fishing, Sneak, Jump, Dodge, Ride, Woodcutting, Mining, Run, Hauling` | 游泳 `Swim`<br>钓鱼 `Fishing`<br>潜行 `Sneak`<br>跳跃 `Jump`<br>闪避 `Dodge`<br>骑乘 `Ride`<br>伐木 `Woodcutting`<br>挖矿 `Mining`<br>奔跑 `Run`<br>负重 `Hauling` | 服务器 | 哪些技能会随等级提供额外基础耐力。被其自身开关关掉的技能不提供。 |

<a id="g05-41"></a>

### 技能 · 额外埃达

`[Skills.ExtraEitr]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 额外基础埃达<br>`EnableExtraEitr` | 关闭 | 开关 | 服务器 | 启用：法术技能升级时获得额外基础埃达。 |
| 每项技能的额外埃达<br>`ExtraEitrPerSkill` | `40` | 0～100 | 服务器 | 各项技能在 100 级时提供的额外基础埃达；加成随等级线性增长至 100 级。 |
| 提供额外埃达的技能<br>`EnableExtraEitrSkills` | 嗜血魔法、元素魔法 `BloodMagic, ElementalMagic` | 嗜血魔法 `BloodMagic`<br>元素魔法 `ElementalMagic` | 服务器 | 哪些技能会随等级提供额外基础埃达。被其自身开关关掉的技能不提供。 |

<a id="g05-42"></a>

### 技能 · 模组兼容

`[Skills.ModCompatibility]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 优先其他种植网格<br>`PreferOtherPlantGrid` | 开启 | 开关 | 服务器 | 开启时，若存在其他种植网格模组，强力技能的种植网格将被禁用。 |

<a id="t06"></a>

## 06 装备与战斗

共 53 项　[返回分类目录](#index)

[装备与装填](#g06-01) · [快速切换](#g06-02) · [近战瞄准与远程弹道](#g06-03) · [弓术增强 · 箭袋](#g06-04) · [弓术增强 · 箭矢改良](#g06-05) · [弓术增强 · 拉弓变焦](#g06-06)

[弓术增强 · 其他](#g06-07) · [弓术增强 · 可回收箭矢](#g06-08) · [弓术配方](#g06-09)

<a id="g06-01"></a>

### 装备与装填

`[Equipment.Swap]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 奔跑时也能换武器<br>`EquipWhileRunning` | 关闭 | 开关 | 服务器 | 原版在奔跑的每一帧都会清空装备队列，所以必须停下或挥一次才会换成功。换弹之类的其他动作不受影响。 |
| 奔跑时装填<br>`ReloadWhileRunning` | 关闭 | 开关 | 服务器 | 奔跑时弩也会继续装填。原版中奔跑会取消装填。 |
| 单手武器时自动装备盾牌<br>`AutoEquipShield` | 关闭 | 开关 | 服务器 | 装备单手武器且左手为空时，同时装备背包中格挡力最高的盾牌。 |

<a id="g06-02"></a>

### 快速切换

`[Equipment.FastSwap.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用快速切换<br>`Enabled` | 开启 | 开关 | 服务器 | 启用装备切换、攻击取消和移动减速调整。 |

`[Equipment.FastSwap.Balance]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 冲刺切换耐力消耗<br>`SprintStaminaCost` | `0` | 数值 | 服务器 | 冲刺时收起或取出装备的额外耐力消耗。整合包默认 0。 |

`[Equipment.FastSwap.Features]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 允许攻击取消切换动作<br>`AllowAttackCancel` | 开启 | 开关 | 服务器 | 在允许的切换阶段按下攻击键，可提前结束拔出装备的动作。 |
| 允许冲刺时切换武器<br>`AllowWeaponSwitchWhileRunning` | 开启 | 开关 | 服务器 | 冲刺时保留手持武器的切换动作，建造工具仍按原版处理。 |
| 仅装备和消耗品免减速<br>`LimitSlowdownRemovalToEquipmentAndConsumables` | 开启 | 开关 | 服务器 | 开启后开门、采集等交互仍会减速。关闭后其他次要动作也不再减速。 |

<a id="g06-03"></a>

### 近战瞄准与远程弹道

`[Combat.Melee]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 上下瞄准角度 (0 = 原版)<br>`MeleeAimAngle` | `0` | 0～90 | 服务器 | 近战攻击跟随你上下视线方向的最大角度（度）。0 为原版，挥砍和刺击总是水平向前。便于攻击斜坡上略低或略高的敌人。只影响你自己的攻击。 |

`[Combat.Archery]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 箭矢弹道调整<br>`ArcheryTweaks` | 关闭 | 开关 | 服务器 | 只影响你射出的箭，敌人的投射物不受影响。 |
| 箭矢下坠倍率<br>`ProjectileGravity` | `0.5` | 0～1 | 服务器 | 启用弹道调整后生效，1 为原版，0 表示不会下坠。 |
| 箭矢速度倍率<br>`ProjectileVelocity` | `1.5` | 1～4 | 服务器 | 启用弹道调整后生效，1 为原版，2 为双倍速度。 |
| 箭矢命中准星<br>`ConvergeAim` | 关闭 | 开关 | 服务器 | 原版是从弓的位置沿着视角方向平行射出，所以箭总是落在准星下方一点。此选项会瞄准你真正看着的那个点。 |
| 无扩散<br>`NoProjectileSpread` | 关闭 | 开关 | 服务器 | 你的箭和魔法不会随机散开，直接飞向瞄准点。冰片这类多发魔法也会集中到一点。 |

<a id="g06-04"></a>

### 弓术增强 · 箭袋

`[Combat.Bows.Quiver]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用箭袋<br>`EnableQuiver` | 开启 | 开关 | 服务器 | 启用箭袋。请勿在游戏进行中修改此值。若在箭袋中存有箭矢时关闭此功能，你将丢失全部箭矢！ |
| 调整箭袋模型旋转<br>`ChangeQuiverModelRotation` | `(270, 90, -10)` | 三维坐标 | 本机 | 更改箭袋模型的旋转。默认值为 'x:270.0, y:90.0, z:-10.0' |
| 调整箭袋模型大小<br>`ChangeQuiverModelScale` | `(2, 2, 2)` | 三维坐标 | 本机 | 更改箭袋模型的尺寸。默认值为 'x:2.0, y:2.0, z:2.0' |
| 调整箭袋模型位置<br>`ChangeQuiverModelPosition` | `(0.001, 0, 0.003)` | 三维坐标 | 本机 | 更改箭袋模型的位置。默认值为 'x:0.001, y:0.0, z:0.003' |
| 箭袋槽长按选择键<br>`QuiverSlotHotkeyHoldingKey` | `LeftAlt` | 快捷键 | 本机 | 更改按住键。可用按键见：https://docs.unity3d.com/ScriptReference/KeyCode.html |
| 箭袋槽快捷键 1<br>`QuiverSlotHotkey1` | `Alpha1` | 快捷键 | 本机 | 箭袋槽位 1 的快捷键。可用按键见：https://docs.unity3d.com/ScriptReference/KeyCode.html |
| 箭袋槽快捷键 2<br>`QuiverSlotHotkey2` | `Alpha2` | 快捷键 | 本机 | 箭袋槽位 2 的快捷键。可用按键见：https://docs.unity3d.com/ScriptReference/KeyCode.html |
| 箭袋槽快捷键 3<br>`QuiverSlotHotkey3` | `Alpha3` | 快捷键 | 本机 | 箭袋槽位 3 的快捷键。可用按键见：https://docs.unity3d.com/ScriptReference/KeyCode.html |

<a id="g06-05"></a>

### 弓术增强 · 箭矢改良

`[Combat.Bows.ArrowImprovements]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用箭矢改良<br>`EnableArrowImprovements` | 开启 | 开关 | 服务器 | 箭矢改进，包含修复瞄准问题和重力调整。 |
| 设置箭矢速度<br>`SetArrowVelocity` | `70` | 数值 | 服务器 | 更改箭矢速度。原版为 '60'。 |
| 设置箭矢重力<br>`SetArrowGravity` | `15` | 数值 | 服务器 | 更改箭矢重力。原版为 '5'。 |
| 设置箭矢精准度<br>`SetArrowAccuracy` | `0` | 数值 | 服务器 | 更改箭矢精度。原版为 '-1'。 |
| 设置瞄准方向<br>`SetAimDirection` | `(0, 0.05, 0)` | 三维坐标 | 服务器 | 更改瞄准方向。原版为 'x:0.0, y:0.0, z: 0.0'。 |

<a id="g06-06"></a>

### 弓术增强 · 拉弓变焦

`[Combat.Bows.BowZoom]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用拉弓变焦<br>`EnableBowZoom` | 开启 | 开关 | 服务器 | 使用弓时可以拉近视野。 |
| 拉弓自动变焦<br>`AutomaticBowZoom` | 关闭 | 开关 | 本机 | 拉弓时自动拉近。 |
| 启用变焦音效<br>`EnableBowZoomSFX` | 开启 | 开关 | 本机 | 拉近时的音效。 |
| 变焦倍率<br>`ZoomFactor` | `2` | 数值 | 本机 | 最大放大。 |
| 变焦时间恒定<br>`BowZoomConstantTime` | `-1` | 数值 | 本机 | 若不希望拉近使用恒定时间，请将此值改为 '-1'。推荐使用 '1'。 |
| 变焦快捷键<br>`BowZoomHotkey` | `Mouse1` | 快捷键 | 本机 | Mouse0：左键，Mouse1：右键，Mouse2：中键。其他按键见：https://docs.unity3d.com/ScriptReference/KeyCode.html |
| 取消拉弓快捷键<br>`BowDrawCancelHotkey` | `E` | 快捷键 | 本机 | Mouse0：左键，Mouse1：右键，Mouse2：中键。其他按键见：https://docs.unity3d.com/ScriptReference/KeyCode.html |
| 启用取消拉弓<br>`EnableBowDrawCancel` | 开启 | 开关 | 服务器 | 开启后，取消拉弓快捷键可取消拉弓；关闭则恢复原版的取消行为。 |
| 取消拉弓手柄按键<br>`BowDrawCancelGamepadButton` | `JoyBlock` | 文本 | 本机 | 用于取消拉弓的手柄按键（ZInput 按键名）。留空则禁用手柄取消。需先启用「启用取消拉弓」。 |
| 保持变焦时间<br>`StayInZoomTime` | `2` | 数值 | 本机 | 设置射出箭矢后按住鼠标右键时，保持拉近的最长时间。 |

<a id="g06-07"></a>

### 弓术增强 · 其他

`[Combat.Bows.Other]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 显示准星<br>`EnableCrosshair` | 开启 | 开关 | 本机 | 可以隐藏准星。 |
| 显示弓准星<br>`EnableBowCrosshair` | 开启 | 开关 | 本机 | 可以隐藏圆环形的弓准星。 |
| 显示潜行伤害<br>`EnableSneakDamageShowing` | 开启 | 开关 | 本机 | 在左上角显示潜行伤害。 |
| 拉弓时降速<br>`EnableBowDrawMovementSpeedReduction` | 开启 | 开关 | 服务器 | 设置拉弓时的行走速度。 |
| 拉弓时保持蹲下<br>`EnableCrouchBowDraw` | 开启 | 开关 | 服务器 | 拉弓时保持角色蹲下。 |
| 显示搭上的箭<br>`EnableNockedArrow` | 开启 | 开关 | 本机 | 拉弓时在弓弦上显示所选箭矢的模型。 |
| 持弓时允许踢击<br>`EnableBowKick` | 开启 | 开关 | 服务器 | 装备弓时，允许以徒手踢击作为备用攻击。 |
| 随处制作木箭<br>`EnableCraftingWoodenArrowEverywhere` | 开启 | 开关 | 服务器 | 启用后，无需制作站即可制作木箭。 |

<a id="g06-08"></a>

### 弓术增强 · 可回收箭矢

`[Combat.Bows.RetrievableArrows]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用可回收箭矢<br>`EnableRetrievableArrows` | 开启 | 开关 | 服务器 | 启用可回收箭矢。 |
| 箭矢消失时间<br>`ArrowDisappearTime` | `60` | 数值 | 服务器 | 设置箭矢消失的倒计时时间。 |
| 命中后箭矢消失<br>`ArrowDisappearOnHit` | 关闭 | 开关 | 服务器 | 让不可回收的箭矢在命中后消失。 |
| 可回收箭矢可踩踏<br>`RetrievableArrowSolidCollider` | 关闭 | 开关 | 服务器 | 允许玩家站在卡在地里的可回收箭矢上。 |
| 箭矢自动拾取<br>`ArrowAutoPickup` | 关闭 | 开关 | 服务器 | 当附近的箭矢可回收时自动拾取。 |
| 可回收弹药列表<br>`ArrowRetrieveList` | [查看完整值](#value4) | 文本 | 服务器 | 可回收弹药列表。格式：AmmoPrefab=几率&gt;SpawnPrefab，各条目以 ';' 分隔。'&gt;SpawnPrefab' 部分可省略，默认与原弹药相同。示例：ArrowWood=0.2;ArrowPoison=0.7&gt;ArrowObsidian |
| 未列出弹药回收率<br>`UnlistedAmmoRetrieveChance` | `0` | 数值 | 服务器 | 未列入「箭矢回收列表」的弹药（如其他模组添加的箭/弩箭）的回收几率（0-1）。设为 0 表示禁用。 |

<a id="g06-09"></a>

### 弓术配方

`[Combat.Bows.Recipes]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 配方规则<br>`Rules` | [查看完整值](#value5) | JSON | 服务器 | 设置箭袋与箭矢的制作配方，使用 JSON 格式。 |

<a id="t07"></a>

## 07 移动与地表

共 106 项　[返回分类目录](#index)

[游泳持装](#g07-01) · [游泳与潜水](#g07-02) · [水下视觉](#g07-03) · [亚特兰蒂斯王冠](#g07-04) · [移动与耐力](#g07-05) · [地表检测](#g07-06)

[状态图标](#g07-07) · [地表速度](#g07-08) · [地表耐力](#g07-09) · [群系速度](#g07-10) · [群系耐力](#g07-11) · [群系名称](#g07-12)

[地表名称](#g07-13)

<a id="g07-01"></a>

### 游泳持装

`[Movement.Swimming.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用游泳持装<br>`Enabled` | 开启 | 开关 | 服务器 | 游泳时允许手持符合下方规则的物品，不改变游泳本身的动作限制。 |
| 允许持有的类别<br>`Allow` | 全部 `All` | 全部 `All`<br>仅武器 `WeaponsOnly`<br>仅工具 `ToolsOnly`<br>自定义 `Custom` | 服务器 | All 允许全部，ToolsOnly 仅工具，WeaponsOnly 仅武器，Custom 使用自定义名单。禁用名单优先。 |
| 自定义允许名单<br>`Custom` | `Hammer,AxeBronze,Hoe,PickaxeAntler` | 文本 | 服务器 | 仅 Custom 模式生效。填写物品预制体名，如 Hammer,AxeBronze，使用英文逗号分隔。 |
| 禁用名单<br>`BlackList` | `Hoe` | 文本 | 服务器 | 任何模式下都不允许持有的物品预制体名。用英文逗号分隔，默认禁止 Hoe。 |

<a id="g07-02"></a>

### 游泳与潜水

`[Movement.Diving.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 满级游泳速度<br>`MaxSwimSpeed` | `4` | 1～10 | 服务器 | 随游泳技能提升的基础速度，冲刺和负重效果另计。 |
| 游泳冲刺键<br>`SprintHotkey` | `LeftShift` | 按键 | 本机 | 加快游泳速度并额外消耗耐力。 |
| 潜水键<br>`DiveHotkey` | `LeftControl` | 按键 | 本机 | 游泳时按住并向下看可下潜，向上看可逐渐上浮。 |
| 上浮键<br>`AscendHotkey` | `Space` | 按键 | 本机 | 潜水时按下可快速返回水面。 |
| 零级游泳耗耐<br>`SwimStaminaDrainMinSkill` | `5` | 0～10 | 服务器 | 零级时每秒消耗的基础耐力，受游泳耐力消耗百分比影响。 |
| 满级游泳耗耐<br>`SwimStaminaDrainMaxSkill` | `2` | 0～10 | 服务器 | 满级时每秒消耗的基础耐力，技能提升时在两端数值之间变化。 |

`[Movement.Diving.SkillExp]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用额外游泳经验倍率<br>`EnableExpMultiplier` | 开启 `On` | `On` / `Off` | 服务器 | 额外倍率与角色技能分组中的游泳经验倍率相乘。 |
| 额外游泳经验倍率<br>`ExpGainFactor` | `1` | 0.1～5 | 服务器 | 1 保持原有经验增量。 |
| 显示游泳经验<br>`DisplayExpGained` | 开启 `On` | `On` / `Off` | 本机 | 启用额外倍率时显示游泳等级和升级进度。 |

<a id="g07-03"></a>

### 水下视觉

`[Movement.Diving.UnderwaterEffects]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 水下亮度系数<br>`ColorBrightnessFactor` | `-0.0392` | 数值 | 本机 | 按下潜深度调整水下颜色，默认 -0.0392。 |
| 最低水下雾密度<br>`MinimumFogDensity` | `0.065` | 0～1 | 本机 | 设为 0 关闭水下雾效。 |
| 最高水下雾密度<br>`MaximumFogDensity` | `1.8` | 0～3 | 本机 | 限制水下雾效的最大浓度。 |

<a id="g07-04"></a>

### 亚特兰蒂斯王冠

`[Movement.Diving.AtlanteanCrown]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用王冠配方<br>`Recipe` | 开启 | 开关 | 服务器 | 允许在工作台制作提供水下氧气的王冠。 |
| 所需材料 1<br>`RequiredMaterial1` | `Ruby:1` | 文本 | 服务器 | 填写物品预制体名和正整数数量，例如 Ruby:1。材料无效时禁用配方。 |
| 所需材料 2<br>`RequiredMaterial2` | `Silver:10` | 文本 | 服务器 | 填写物品预制体名和正整数数量，例如 Ruby:1。材料无效时禁用配方。 |
| 所需材料 3<br>`RequiredMaterial3` | `Iron:10` | 文本 | 服务器 | 填写物品预制体名和正整数数量，例如 Ruby:1。材料无效时禁用配方。 |
| 所需材料 4<br>`RequiredMaterial4` | `Bronze:10` | 文本 | 服务器 | 填写物品预制体名和正整数数量，例如 Ruby:1。材料无效时禁用配方。 |

<a id="g07-05"></a>

### 移动与耐力

`[Movement]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 游泳速度（%）<br>`SwimSpeedPercent` | `100` | 100～300 | 服务器 | 调整角色的游泳速度。100 为原版，50 为一半，200 为双倍。 |
| 游泳耐力消耗<br>`SwimStaminaPercent` | `100` | 0～100 | 服务器 | 调整游泳时的耐力消耗，100 为原版，50 为一半。 |
| 行走速度（%）<br>`WalkSpeedPercent` | `100` | 50～200 | 服务器 | 调整角色的行走速度。100 为原版，50 为一半，200 为双倍。 |
| 跑步速度（%）<br>`RunSpeedPercent` | `100` | 50～200 | 服务器 | 调整角色的跑步速度。100 为原版，50 为一半，200 为双倍。 |
| 潜行速度（%）<br>`SneakSpeedPercent` | `100` | 50～200 | 服务器 | 调整角色的潜行速度。100 为原版，50 为一半，200 为双倍。 |
| 跳跃高度（%）<br>`JumpHeightPercent` | `100` | 25～200 | 服务器 | 调整角色的跳跃高度。100 为原版，50 为一半，200 为双倍。 |
| 跑步耐力消耗（%）<br>`RunStaminaPercent` | `100`<br>整合包 `50` | 0～200 | 服务器 | 跑步耗耐与全局体力消耗相乘。整合包两项均为 50%，其他条件相同时跑步耗耐为原版的 25%。 |
| 潜行耐力消耗（%）<br>`SneakStaminaPercent` | `100` | 0～200 | 服务器 | 调整角色的潜行耐力消耗。100 为原版，50 为一半，200 为双倍。 |
| 跳跃耐力消耗<br>`JumpStaminaPercent` | `100` | 0～200 | 服务器 | 调整跳跃时的耐力消耗，100 为原版，50 为一半。 |

`[Movement.Running]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 始终奔跑<br>`AlwaysRunEnabled` | 关闭 | 开关 | 服务器 | 不用按住 Shift 也会奔跑。潜行和步行切换不受影响，切到步行仍然可以放慢速度。 |
| 自动奔跑快捷键<br>`AlwaysRunKey` | `J` | 快捷键 | 本机 | 单机或房主可用此键切换自动奔跑，加入者使用服务器设置。 |

<a id="g07-06"></a>

### 地表检测

`[Movement.Surfaces.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用地表效果<br>`Enabled` | 开启 | 开关 | 服务器 | 按脚下地表和群系调整移动速度与奔跑耐力消耗。 |

`[Movement.Surfaces.Performance]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 地面检测间隔（秒）<br>`GroundSensorInterval` | `1` | 数值 | 服务器 | 两次地表检测之间的时间。间隔越短，切换地表时响应越快。 |
| 地面采样半径<br>`GroundSensorRadius` | `1` | 整数 | 服务器 | 检测脚下地表时向周围采样的地形像素半径。 |

<a id="g07-07"></a>

### 状态图标

`[Movement.Surfaces.Hud]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 动态显示地表名称<br>`EnableDynamicStatusText` | 开启 | 开关 | 本机 | 状态图标显示当前地表或群系名，关闭后使用固定文字。 |
| 显示速度变化百分比<br>`ShowStatusEffectPercent` | 开启 | 开关 | 本机 | 在状态图标上显示当前移动速度的增减比例。 |
| 显示地表状态图标<br>`ShowStatusIcon` | 开启 | 开关 | 本机 | 速度发生变化时，在状态栏显示加速或减速图标。 |
| 固定状态文字<br>`StatusText` | `道路加速` | 文本 | 本机 | 关闭动态地表名称后，图标使用这段文字。 |
| 1 级加速图标阈值<br>`BuffIconPlus1` | `1` | 数值 | 本机 | 速度倍率高于此值时显示 1 级加速图标，1 代表原始速度。 |
| 2 级加速图标阈值<br>`BuffIconPlus2` | `1.39` | 数值 | 本机 | 速度倍率高于此值时显示 2 级加速图标，1 代表原始速度。 |
| 1 级减速图标阈值<br>`DebuffIcon1` | `1` | 数值 | 本机 | 速度倍率低于此值时显示 1 级减速图标，1 代表原始速度。 |
| 2 级减速图标阈值<br>`DebuffIcon2` | `0.79` | 数值 | 本机 | 速度倍率低于此值时显示 2 级减速图标，1 代表原始速度。 |

<a id="g07-08"></a>

### 地表速度

`[Movement.Surfaces.SpeedModifiers]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 土路速度倍率<br>`DirtPathSpeed` | `1.15` | 数值 | 服务器 | 在土路上行走和奔跑时的速度倍率，1 为原版。 |
| 石路速度倍率<br>`StonePathSpeed` | `1.4` | 数值 | 服务器 | 在石路上行走和奔跑时的速度倍率，1 为原版。 |
| 耕地速度倍率<br>`CultivatedSpeed` | `1` | 数值 | 服务器 | 在耕地上行走和奔跑时的速度倍率，1 为原版。 |
| 木质建筑速度倍率<br>`StructureWoodSpeed` | `1.15` | 数值 | 服务器 | 在木质建筑上行走和奔跑时的速度倍率，1 为原版。 |
| 硬木建筑速度倍率<br>`StructureHardWoodSpeed` | `1.15` | 数值 | 服务器 | 在硬木建筑上行走和奔跑时的速度倍率，1 为原版。 |
| 石质建筑速度倍率<br>`StructureStoneSpeed` | `1.4` | 数值 | 服务器 | 在石质建筑上行走和奔跑时的速度倍率，1 为原版。 |
| 铁木建筑速度倍率<br>`StructureIronSpeed` | `1.4` | 数值 | 服务器 | 在铁木建筑上行走和奔跑时的速度倍率，1 为原版。 |
| 黑大理石建筑速度倍率<br>`StructureMarbleSpeed` | `1.4` | 数值 | 服务器 | 在黑大理石建筑上行走和奔跑时的速度倍率，1 为原版。 |
| 灰岩建筑速度倍率<br>`StructureGraustenSpeed` | `1.4` | 数值 | 服务器 | 在灰岩建筑上行走和奔跑时的速度倍率，1 为原版。 |

<a id="g07-09"></a>

### 地表耐力

`[Movement.Surfaces.StaminaModifiers]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 土路耐力倍率<br>`DirtPathStamina` | `0.8` | 数值 | 服务器 | 在土路上奔跑时的耐力消耗倍率，1 为原版，0.8 表示消耗减少 20%。 |
| 石路耐力倍率<br>`StonePathStamina` | `0.7` | 数值 | 服务器 | 在石路上奔跑时的耐力消耗倍率，1 为原版，0.8 表示消耗减少 20%。 |
| 耕地耐力倍率<br>`CultivatedStamina` | `1` | 数值 | 服务器 | 在耕地上奔跑时的耐力消耗倍率，1 为原版，0.8 表示消耗减少 20%。 |
| 木质建筑耐力倍率<br>`StructureWoodStamina` | `0.8` | 数值 | 服务器 | 在木质建筑上奔跑时的耐力消耗倍率，1 为原版，0.8 表示消耗减少 20%。 |
| 硬木建筑耐力倍率<br>`StructureHardWoodStamina` | `0.8` | 数值 | 服务器 | 在硬木建筑上奔跑时的耐力消耗倍率，1 为原版，0.8 表示消耗减少 20%。 |
| 石质建筑耐力倍率<br>`StructureStoneStamina` | `0.7` | 数值 | 服务器 | 在石质建筑上奔跑时的耐力消耗倍率，1 为原版，0.8 表示消耗减少 20%。 |
| 铁木建筑耐力倍率<br>`StructureIronStamina` | `0.7` | 数值 | 服务器 | 在铁木建筑上奔跑时的耐力消耗倍率，1 为原版，0.8 表示消耗减少 20%。 |
| 黑大理石建筑耐力倍率<br>`StructureMarbleStamina` | `0.7` | 数值 | 服务器 | 在黑大理石建筑上奔跑时的耐力消耗倍率，1 为原版，0.8 表示消耗减少 20%。 |
| 灰岩建筑耐力倍率<br>`StructureGraustenStamina` | `0.7` | 数值 | 服务器 | 在灰岩建筑上奔跑时的耐力消耗倍率，1 为原版，0.8 表示消耗减少 20%。 |

<a id="g07-10"></a>

### 群系速度

`[Movement.Surfaces.SpeedModifiersBiomes]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 未知速度倍率<br>`UntamedNoneSpeed` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上生效，1 表示不改变移动速度。 |
| 青青草原速度倍率<br>`UntamedMeadowsSpeed` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上生效，1 表示不改变移动速度。 |
| 泥泞沼泽速度倍率<br>`UntamedSwampSpeed` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上生效，1 表示不改变移动速度。 |
| 凛冽雪山速度倍率<br>`UntamedMountainSpeed` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上生效，1 表示不改变移动速度。 |
| 黑暗林山速度倍率<br>`UntamedBlackForestSpeed` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上生效，1 表示不改变移动速度。 |
| 北境平原速度倍率<br>`UntamedPlainsSpeed` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上生效，1 表示不改变移动速度。 |
| 灰烬之地速度倍率<br>`UntamedAshLandsSpeed` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上生效，1 表示不改变移动速度。 |
| 极北深境速度倍率<br>`UntamedDeepNorthSpeed` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上生效，1 表示不改变移动速度。 |
| 无尽之海速度倍率<br>`UntamedOceanSpeed` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上生效，1 表示不改变移动速度。 |
| 迷雾之地速度倍率<br>`UntamedMistlandsSpeed` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上生效，1 表示不改变移动速度。 |
| 陆地速度倍率<br>`UntamedLandSpeed` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上生效，1 表示不改变移动速度。 |
| 所有群系速度倍率<br>`UntamedAllSpeed` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上生效，1 表示不改变移动速度。 |

<a id="g07-11"></a>

### 群系耐力

`[Movement.Surfaces.StaminaModifiersBiomes]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 未知耐力倍率<br>`UntamedNoneStamina` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上奔跑时的耐力消耗倍率，1 表示不改变。 |
| 青青草原耐力倍率<br>`UntamedMeadowsStamina` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上奔跑时的耐力消耗倍率，1 表示不改变。 |
| 泥泞沼泽耐力倍率<br>`UntamedSwampStamina` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上奔跑时的耐力消耗倍率，1 表示不改变。 |
| 凛冽雪山耐力倍率<br>`UntamedMountainStamina` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上奔跑时的耐力消耗倍率，1 表示不改变。 |
| 黑暗林山耐力倍率<br>`UntamedBlackForestStamina` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上奔跑时的耐力消耗倍率，1 表示不改变。 |
| 北境平原耐力倍率<br>`UntamedPlainsStamina` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上奔跑时的耐力消耗倍率，1 表示不改变。 |
| 灰烬之地耐力倍率<br>`UntamedAshLandsStamina` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上奔跑时的耐力消耗倍率，1 表示不改变。 |
| 极北深境耐力倍率<br>`UntamedDeepNorthStamina` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上奔跑时的耐力消耗倍率，1 表示不改变。 |
| 无尽之海耐力倍率<br>`UntamedOceanStamina` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上奔跑时的耐力消耗倍率，1 表示不改变。 |
| 迷雾之地耐力倍率<br>`UntamedMistlandsStamina` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上奔跑时的耐力消耗倍率，1 表示不改变。 |
| 陆地耐力倍率<br>`UntamedLandStamina` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上奔跑时的耐力消耗倍率，1 表示不改变。 |
| 所有群系耐力倍率<br>`UntamedAllStamina` | `1` | 数值 | 服务器 | 在该群系未铺设道路的地面上奔跑时的耐力消耗倍率，1 表示不改变。 |

<a id="g07-12"></a>

### 群系名称

`[Movement.Surfaces.Strings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 未知群系名称<br>`BiomeNone` | `default` | 文本 | 本机 | 状态图标使用的群系名称，default 使用游戏本地化名称。 |
| 青青草原群系名称<br>`BiomeMeadows` | `default` | 文本 | 本机 | 状态图标使用的群系名称，default 使用游戏本地化名称。 |
| 泥泞沼泽群系名称<br>`BiomeSwamp` | `default` | 文本 | 本机 | 状态图标使用的群系名称，default 使用游戏本地化名称。 |
| 凛冽雪山群系名称<br>`BiomeMountain` | `default` | 文本 | 本机 | 状态图标使用的群系名称，default 使用游戏本地化名称。 |
| 黑暗林山群系名称<br>`BiomeBlackForest` | `default` | 文本 | 本机 | 状态图标使用的群系名称，default 使用游戏本地化名称。 |
| 北境平原群系名称<br>`BiomePlains` | `default` | 文本 | 本机 | 状态图标使用的群系名称，default 使用游戏本地化名称。 |
| 灰烬之地群系名称<br>`BiomeAshLands` | `default` | 文本 | 本机 | 状态图标使用的群系名称，default 使用游戏本地化名称。 |
| 极北深境群系名称<br>`BiomeDeepNorth` | `default` | 文本 | 本机 | 状态图标使用的群系名称，default 使用游戏本地化名称。 |
| 无尽之海群系名称<br>`BiomeOcean` | `default` | 文本 | 本机 | 状态图标使用的群系名称，default 使用游戏本地化名称。 |
| 迷雾之地群系名称<br>`BiomeMistlands` | `default` | 文本 | 本机 | 状态图标使用的群系名称，default 使用游戏本地化名称。 |
| 陆地群系名称<br>`BiomeLand` | `default` | 文本 | 本机 | 状态图标使用的群系名称，default 使用游戏本地化名称。 |
| 所有群系群系名称<br>`BiomeAll` | `default` | 文本 | 本机 | 状态图标使用的群系名称，default 使用游戏本地化名称。 |

<a id="g07-13"></a>

### 地表名称

`[Movement.Surfaces.Strings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 土路名称<br>`PathDirt` | `土路` | 文本 | 本机 | 开启动态地表名称后，在土路上显示的状态文字。 |
| 石路名称<br>`PathStone` | `石路` | 文本 | 本机 | 开启动态地表名称后，在石路上显示的状态文字。 |
| 耕地名称<br>`Cultivated` | `耕地` | 文本 | 本机 | 开启动态地表名称后，在耕地上显示的状态文字。 |
| 木质建筑名称<br>`StructureWood` | `木材` | 文本 | 本机 | 开启动态地表名称后，在木质建筑上显示的状态文字。 |
| 硬木建筑名称<br>`StructureHardWood` | `硬木` | 文本 | 本机 | 开启动态地表名称后，在硬木建筑上显示的状态文字。 |
| 石质建筑名称<br>`StructureStone` | `石材` | 文本 | 本机 | 开启动态地表名称后，在石质建筑上显示的状态文字。 |
| 铁木建筑名称<br>`StructureIron` | `铁` | 文本 | 本机 | 开启动态地表名称后，在铁木建筑上显示的状态文字。 |
| 黑大理石建筑名称<br>`StructureMarble` | `黑大理石` | 文本 | 本机 | 开启动态地表名称后，在黑大理石建筑上显示的状态文字。 |
| 灰岩建筑名称<br>`StructureGrausten` | `灰石` | 文本 | 本机 | 开启动态地表名称后，在灰岩建筑上显示的状态文字。 |

<a id="t08"></a>

## 08 地图与传送

共 305 项　[返回分类目录](#index)

[探索、地标与共享](#g08-01) · [自动标记](#g08-02) · [传送门](#g08-03) · [快速传送](#g08-04) · [传送门目的地列表](#g08-05) · [地图传送](#g08-06)

[回家传送](#g08-07) · [玩家传送](#g08-08) · [生物传送](#g08-09) · [传送规则 · 友方生物](#g08-10) · [传送规则 · 友方生物落点](#g08-11) · [传送规则 · 坐骑](#g08-12)

[传送规则 · 敌对生物](#g08-13) · [传送规则 · 敌对生物落点](#g08-14) · [随行选择 · 友方生物](#g08-15) · [随行选择 · 坐骑](#g08-16) · [传送门与地牢](#g08-17) · [板车传送](#g08-18)

[传送规则 · 板车](#g08-19) · [传送规则 · 板车落点](#g08-20) · [随行选择 · 板车](#g08-21) · [船只传送](#g08-22) · [传送规则 · 船只](#g08-23) · [传送规则 · 船只落点](#g08-24)

[随行选择 · 船只](#g08-25) · [维京长船升级 · 通用](#g08-26) · [维京长船升级 · 提示](#g08-27) · [维京长船升级 · 货舱](#g08-28) · [维京长船升级 · 船体](#g08-29) · [维京长船升级 · 灯笼](#g08-30)

[维京长船升级 · 桅杆](#g08-31) · [维京长船升级 · 遮篷](#g08-32) · [维京长船升级 · 冥火之光](#g08-33) · [维京长船升级 · 炮塔](#g08-34) · [维京长船升级 · 战利品展示架](#g08-35) · [维京长船升级 · 制图台](#g08-36)

[维京长船升级 · 外观](#g08-37) · [航海](#g08-38) · [抬头显示罗盘](#g08-39) · [罗盘标记筛选](#g08-40) · [罗盘与地图动态标记](#g08-41) · [载具命名](#g08-42)

<a id="g08-01"></a>

### 探索、地标与共享

`[Map]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 标记首领祭坛快捷键<br>`RevealBossesKey` | 未绑定 | 快捷键 | 本机 | 进世界后按一次标记所有首领祭坛，不会标记商人。留空则不绑定。 |
| 标记地牢与地标快捷键<br>`RevealPlacesKey` | 未绑定 | 快捷键 | 本机 | 进世界后按一次，按本组半径与数量限制标记地牢、商人等地点。留空则不绑定。 |
| 地标搜索半径（米）<br>`DungeonPinRange` | `2000` | 0～10000 | 服务器 | 标记地牢和地标时以玩家为中心搜索。0 表示整张地图。 |
| 地标数量上限（按种类）<br>`DungeonPinRarity` | `30` | 0～500 | 服务器 | 跳过世界中出现次数超过此值的地标种类。0 表示不过滤。 |
| 单次标记上限<br>`DungeonPinMax` | `200` | 10～1000 | 服务器 | 一次搜索最多添加多少个地牢与地标标记，优先显示近处目标。 |
| 地图揭示半径<br>`ExploreRadius` | `100` | 100～1000 | 服务器 | 探索时你周围地图被揭开的范围（%）。100 为原版，300 则揭开三倍远。已揭开的区域不会再被遮住。 |

`[Map.Sharing]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 共享探索地图<br>`MapShare` | 关闭 | 开关 | 服务器 | 联机时在使用相同插件的玩家之间共享已探索的地图区域。 |

<a id="g08-02"></a>

### 自动标记

`[Map]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 自动标记矿脉<br>`AutoPinOres` | 关闭 | 开关 | 服务器 | 在地图上自动标记你靠近的矿脉，如铜、锡、银、黑曜石、废料堆和陨石。矿脉采完后标记会被移除。 |
| 自动标记浆果、蘑菇和草药<br>`AutoPinPickables` | 关闭 | 开关 | 服务器 | 靠近时在地图上标记会再生的采集物，如树莓、蓝莓、云莓、蘑菇和蓟。挨在一起的共用一个标记。自己种的不会标记。 |
| 自动标记半径（米）<br>`AutoPinRadius` | `30` | 10～40 | 服务器 | 自动搜索玩家附近的矿脉和采集物，数值越大，搜索范围越广。 |
| 自动标记排除名单<br>`AutoPinSkip` | 空文本 | 文本 | 服务器 | 填写游戏名称标记，如 $item_dandelion。多个标记用英文逗号分隔，留空表示不排除。 |
| 自动标记附近洞穴与地牢<br>`AutoPinDungeons` | 关闭 | 开关 | 服务器 | 探索时记录附近地表洞穴和地牢入口。 |
| 显示传送门<br>`AutoPinPortals` | 关闭<br>整合包 开启 | 开关 | 本机 | 显示已探索地区的传送门及标签，跟随改名和拆除更新，不修改手动标记。 |
| 显示附近迷雾之地资源<br>`AutoPinMistlands` | 关闭 | 开关 | 服务器 | 临时标记附近的古老树根、软组织和黑色大理石，使用自动标记范围。地牢使用单独按钮。 |

<a id="g08-03"></a>

### 传送门

`[Teleport.Portals]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 传送门无限制<br>`UnrestrictedPortals` | 关闭 | 开关 | 服务器 | 矿石、锭以及其他所有物品都能通过传送门。 |

<a id="g08-04"></a>

### 快速传送

`[Teleport.Transit.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用快速传送<br>`EnableQuickTeleport` | 开启 | 开关 | 服务器 | 分别控制传送门和地牢的过渡时间。关闭后恢复游戏原有流程。 |

`[Teleport.Transit.Portals]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 加速传送门<br>`EnableFasterPortals` | 开启 | 开关 | 服务器 | 仅加速远距离传送。 |
| 传送门淡入淡出（秒）<br>`PortalFadeTime` | `0.2` | 0～2 | 服务器 | 进入和离开传送画面的渐变时间。 |
| 传送门加载缓冲（秒）<br>`PortalLoadSafetyDelay` | `0.5` | 0～2 | 服务器 | 目的地就绪后再等待的时间。大型基地加载不全时可调高。 |

`[Teleport.Transit.Dungeons]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 加速地牢<br>`EnableFasterDungeons` | 开启 | 开关 | 服务器 | 加速地牢出入口等短距离传送。 |
| 地牢淡入淡出（秒）<br>`DungeonFadeTime` | `0.2` | 0～2 | 服务器 | 进入和离开地牢的渐变时间。 |
| 地牢加载缓冲（秒）<br>`DungeonLoadSafetyDelay` | `0` | 0～2 | 服务器 | 地牢就绪后的额外等待时间。 |

`[Teleport.Transit.Safety]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 到达安全策略<br>`ArrivalSafety` | 等待地形与物体 `FullWorld` | 等待地形与物体 `FullWorld`<br>仅等待地形 `TerrainOnly`<br>立即到达 `Immediate` | 服务器 | FullWorld 等待地形与物体。TerrainOnly 仅等地形。Immediate 立即到达，可能落入未加载区域。 |

<a id="g08-05"></a>

### 传送门目的地列表

`[Teleport.Destinations.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 从列表选择目的地<br>`Enabled` | 开启 | 开关 | 服务器 | 使用传送门时可独立设置名称和目的地。仅在切换世界前更改此项，以免原版配对覆盖已有连接。地图选门开启时，穿过门仍按地图选择。 |
| 禁用传送门地图标记<br>`PingMapDisabled` | 关闭 | 开关 | 服务器 | 禁止从目的地列表向所有人发送位置。无地图世界始终禁用此功能。 |
| 木制传送门造价翻倍<br>`DoublePortalCosts` | 关闭 | 开关 | 服务器 | 按木制传送门原始配方的两倍消耗材料。关闭后恢复原始配方。 |
| 隐藏传送门距离<br>`HidePortalDistance` | 关闭 | 开关 | 本机 | 目的地列表不再显示两座传送门之间的直线距离。 |
| 显示传送门颜色<br>`DisplayPortalColour` | 关闭 | 开关 | 本机 | 在目的地前显示同色箭头，支持石制传送门和 Advanced Portals 的灯光颜色。 |
| 个人默认传送门<br>`DefaultPortal` | 空文本 | 文本 | 本机 | 在传送门配置窗口勾选默认门后自动记录当前世界与位置。新门会请求连接到这里，服务器负责核验。清空取消。 |

<a id="g08-06"></a>

### 地图传送

`[Teleport.Map]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 传送门地图旅行<br>`PortalMapEnabled` | 关闭 | 开关 | 服务器 | 进入传送门后，在地图上点击另一个传送门。禁用自由地图传送。服务器需安装相同版本的模组。关闭地图可取消。离开3米后可重新进入。 |
| 应用传送门物品限制<br>`PortalMapRestrictItems` | 开启 | 开关 | 服务器 | 遵守出发传送门类型和世界规则，即使开启无限制传送门。关闭后允许受限物品。下方设置仅用于自由地图传送。 |
| 传送到已探索的地方<br>`TeleportMapEnabled` | 关闭 | 开关 | 服务器 | 打开地图，把光标放在想去的位置并按住按键即可。尚未探索的地方无法前往。 |
| 地图传送快捷键<br>`TeleportMapKey` | `T` | 快捷键 | 本机 | 将鼠标指向已探索的地图位置后按住此键传送。 |
| 地图传送长按时间（秒）<br>`TeleportMapHoldSeconds` | `0.8` | 0.1～3 | 服务器 | 按住地图传送键达到此时长后才触发传送。 |
| 地图传送冷却（秒）<br>`TeleportMapCooldown` | `0` | 0～7200 | 服务器 | 两次地图传送的最短间隔。0 表示不限制。 |
| 战斗中禁用<br>`TeleportMapBlockInCombat` | 关闭 | 开关 | 服务器 | 若你在最近 5 秒内受到伤害则无法使用。 |

<a id="g08-07"></a>

### 回家传送

`[Teleport.Home]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 传送回家<br>`TeleportHomeEnabled` | 关闭 | 开关 | 服务器 | 传送到你最后睡过的那张床。在床上睡一次即可设定。 |
| 回家快捷键<br>`TeleportHomeKey` | `H` | 快捷键 | 本机 | 按下后传送至最后睡过的床，受吟唱时间、战斗限制及冷却影响。 |
| 回家吟唱时间（秒）<br>`TeleportChannelSeconds` | `0` | 0～10 | 服务器 | 传送前需要等待的秒数，0 表示立即传送。 |
| 战斗中禁用<br>`TeleportBlockInCombat` | 关闭 | 开关 | 服务器 | 若你在最近 5 秒内受到伤害则无法使用。 |
| 回家冷却（秒）<br>`TeleportCooldown` | `0` | 0～7200 | 服务器 | 两次回家传送的最短间隔，0 表示不限制。 |

<a id="g08-08"></a>

### 玩家传送

`[Teleport.Player]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 传送到玩家<br>`TeleportPlayerEnabled` | 关闭 | 开关 | 服务器 | 打开在线玩家列表。对方必须开启地图位置共享。 |
| 玩家列表快捷键<br>`TeleportPlayerKey` | `G` | 快捷键 | 本机 | 打开或关闭传送目标列表，对方必须共享地图位置。 |
| 玩家传送冷却（秒）<br>`TeleportPlayerCooldown` | `0` | 0～7200 | 服务器 | 两次传送至玩家的最短间隔，0 表示不限制。 |

<a id="g08-09"></a>

### 生物传送

`[Teleport.Transport.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用生物传送<br>`EnableMod` | 开启 | 开关 | 服务器 | 总开关。允许友方生物、坐骑和敌人依照服务器规则传送。 |
| 友方预览位置<br>`PortalMessageMode` | `Top left` | `No messages`、`Top left`、`Top center`、`Center` | 本机 | 在传送门前显示可随行的友方数量。可选隐藏、左上、上方居中或中央。 |
| 敌人预览与结果位置<br>`TransportMessageMode` | `Center` | `No messages`、`Top left`、`Top center`、`Center` | 本机 | 选择敌人数和传送结果的显示位置。No messages 表示隐藏。 |
| 上一种随行模式<br>`PreviousAlliesModeHotkey` | `LeftArrow + LeftShift` | 快捷键 | 本机 | 向前切换个人随行选择，始终受服务器限制。 |
| 下一种随行模式<br>`NextAlliesModeHotkey` | `RightArrow + LeftShift` | 快捷键 | 本机 | 向后切换个人随行选择，始终受服务器限制。 |
| 远程管理服务器规则<br>`AdminDraft` | `无操作` | `无操作`、`导出草稿`、`提交草稿` | 本机 | 仅限已连接的服务器管理员。从 F1 导出 Anonymous.AllInOne.transport.draft.yml，编辑并保存后选择提交草稿。原规则有变时请重新导出。 |

<a id="g08-10"></a>

### 传送规则 · 友方生物

`[Teleport.Transport.ServerAllies]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 允许友方随行<br>`Enabled` | 开启 | 开关 | 服务器 | 关闭后，所有玩家都不能携带普通驯服生物。坐骑有单独的规则。 |
| 最大水平范围（米）<br>`MaximumSearchRadius` | `20` | 数值 | 服务器 | 玩家选择的范围不超过这个值。 |
| 最大垂直范围（米）<br>`MaximumSearchHeightRadius` | `8` | 数值 | 服务器 | 友方生物与玩家的高度差上限。 |
| 允许名单<br>`Allow` | `all` | 文本 | 服务器 | 用英文逗号分隔预制体名。all 表示全部，none 表示无。支持 \* 和 ? 通配符。 |
| 拒绝名单<br>`Deny` | 空文本 | 文本 | 服务器 | 以英文逗号分隔，支持 \* 和 ? 通配符。拒绝优先于允许。 |
| 通过传送门<br>`TeleportPortalsEnabled` | 开启 | 开关 | 服务器 | 允许在使用普通传送门时同行。 |
| 传送门筛选规则<br>`TeleportPortalsRules` | [查看完整值](#value6) | JSON | 服务器 | 按来源门标签 Tags 或预制体 Prefabs 匹配，JSON 数组。优先级 1 至 100，数字小者优先，同值按先后。空数组表示无额外限制。也可编辑对应 YAML 文件。 |
| 通过地牢<br>`TeleportDungeonsEnabled` | 开启 | 开关 | 服务器 | 进入或离开地牢时允许同行。 |
| 通过地下室<br>`TeleportBasementsEnabled` | 开启 | 开关 | 服务器 | 安装兼容的地下室模组后允许同行。 |

<a id="g08-11"></a>

### 传送规则 · 友方生物落点

`[Teleport.Transport.ServerAllies]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 落点搜索半径（米）<br>`PlacementRadius` | `10` | 数值 | 服务器 | 在目的地周围搜索安全落点。 |
| 最大高度差（米）<br>`PlacementMaximumHeightDifference` | `3` | 数值 | 服务器 | 可接受的落点与玩家之间的高度差。 |
| 距玩家距离（米）<br>`PlacementDistanceFromPlayer` | `3` | 数值 | 服务器 | 从此距离开始查找落点，不应超过搜索半径。 |
| 生物间距（米）<br>`PlacementSpacing` | `2.5` | 数值 | 服务器 | 同批到达的生物之间预留的最小间隔。 |
| 水面策略<br>`PlacementWater` | 允许 `Allow` | 避开 `Avoid`<br>允许 `Allow`<br>必须 `Require` | 服务器 | Allow 允许水面，Avoid 避开水面，Require 必须在水面。 |
| 地牢半径（米）<br>`PlacementDungeonsRadius` | `12` | 数值 | 服务器 | 进入或离开地牢时的落点搜索半径。 |
| 地牢出口要求天然地面<br>`PlacementDungeonsRequireNaturalGroundOnExit` | 开启 | 开关 | 服务器 | 离开地牢时，仅在天然地面放置。 |
| 地下室半径（米）<br>`PlacementBasementsRadius` | `8` | 数值 | 服务器 | 进出地下室时的落点搜索半径。 |
| 地下室检查空间<br>`PlacementBasementsRequireClearance` | 开启 | 开关 | 服务器 | 落点须有足够空间容纳生物。 |

<a id="g08-12"></a>

### 传送规则 · 坐骑

`[Teleport.Transport.ServerMounts]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 坐骑随行<br>`Enabled` | 开启 | 开关 | 服务器 | 允许当前骑乘的坐骑同行，并在到达后尝试重新上鞍。 |
| 允许名单<br>`Allow` | `all` | 文本 | 服务器 | 用英文逗号分隔预制体名。all 表示全部，none 表示无。支持 \* 和 ? 通配符。 |
| 拒绝名单<br>`Deny` | 空文本 | 文本 | 服务器 | 以英文逗号分隔，支持 \* 和 ? 通配符。拒绝优先于允许。 |
| 通过传送门<br>`TeleportPortalsEnabled` | 开启 | 开关 | 服务器 | 允许当前坐骑经过传送门。 |
| 通过地牢<br>`TeleportDungeonsEnabled` | 开启 | 开关 | 服务器 | 进入或离开地牢时允许同行。 |
| 通过地下室<br>`TeleportBasementsEnabled` | 开启 | 开关 | 服务器 | 安装兼容的地下室模组后允许同行。 |

<a id="g08-13"></a>

### 传送规则 · 敌对生物

`[Teleport.Transport.ServerEnemies]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 允许敌人参与<br>`Enabled` | 关闭 | 开关 | 服务器 | 默认关闭。开启后生效方式由敌人模式决定。 |
| 敌人模式<br>`Mode` | 携带敌人 `TakeThemWithYou` | 附近有警觉敌人时阻止传送 `VikingsDontRun`<br>携带敌人 `TakeThemWithYou` | 服务器 | TakeThemWithYou 携带符合条件的敌人。VikingsDontRun 在附近有警觉敌人时阻止传送门逃跑。 |
| 水平范围（米）<br>`MaximumSearchRadius` | `20` | 数值 | 服务器 | 搜索符合条件的敌人。 |
| 垂直范围（米）<br>`MaximumSearchHeightRadius` | `8` | 数值 | 服务器 | 敌人与玩家的高度差上限。 |
| 允许名单<br>`Allow` | `all` | 文本 | 服务器 | 用英文逗号分隔预制体名。all 表示全部，none 表示无。支持 \* 和 ? 通配符。 |
| 拒绝名单<br>`Deny` | 空文本 | 文本 | 服务器 | 以英文逗号分隔，支持 \* 和 ? 通配符。拒绝优先于允许。 |
| 通过传送门<br>`TeleportPortalsEnabled` | 开启 | 开关 | 服务器 | 允许在使用普通传送门时同行。 |
| 传送门筛选规则<br>`TeleportPortalsRules` | [查看完整值](#value7) | JSON | 服务器 | 按来源门标签 Tags 或预制体 Prefabs 匹配，JSON 数组。优先级 1 至 100，数字小者优先，同值按先后。空数组表示无额外限制。也可编辑对应 YAML 文件。 |
| 通过地牢<br>`TeleportDungeonsEnabled` | 开启 | 开关 | 服务器 | 进入或离开地牢时允许同行。 |
| 通过地下室<br>`TeleportBasementsEnabled` | 关闭 | 开关 | 服务器 | 安装兼容的地下室模组后允许同行。 |

<a id="g08-14"></a>

### 传送规则 · 敌对生物落点

`[Teleport.Transport.ServerEnemies]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 落点搜索半径（米）<br>`PlacementRadius` | `12` | 数值 | 服务器 | 在目的地周围搜索安全落点。 |
| 最大高度差（米）<br>`PlacementMaximumHeightDifference` | `3` | 数值 | 服务器 | 可接受的落点与玩家之间的高度差。 |
| 距玩家距离（米）<br>`PlacementDistanceFromPlayer` | `6` | 数值 | 服务器 | 从此距离开始查找落点，不应超过搜索半径。 |
| 生物间距（米）<br>`PlacementSpacing` | `2.5` | 数值 | 服务器 | 同批到达的生物之间预留的最小间隔。 |
| 水面策略<br>`PlacementWater` | 允许 `Allow` | 避开 `Avoid`<br>允许 `Allow`<br>必须 `Require` | 服务器 | Allow 允许水面，Avoid 避开水面，Require 必须在水面。 |
| 地牢半径（米）<br>`PlacementDungeonsRadius` | `12` | 数值 | 服务器 | 进入或离开地牢时的落点搜索半径。 |
| 地牢出口要求天然地面<br>`PlacementDungeonsRequireNaturalGroundOnExit` | 开启 | 开关 | 服务器 | 离开地牢时，仅在天然地面放置。 |
| 地下室半径（米）<br>`PlacementBasementsRadius` | `8` | 数值 | 服务器 | 进出地下室时的落点搜索半径。 |
| 地下室检查空间<br>`PlacementBasementsRequireClearance` | 开启 | 开关 | 服务器 | 落点须有足够空间容纳生物。 |

<a id="g08-15"></a>

### 随行选择 · 友方生物

`[Teleport.Transport.PlayerAllies]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 携带友方<br>`Enabled` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。是否请求携带身边的已驯服生物。 |
| 友方随行模式<br>`Mode` | 全部已驯服 `AllTamed` | 全部已驯服 `AllTamed`<br>仅跟随 `OnlyFollow`<br>仅已命名 `OnlyNamed`<br>仅未命名 `AllTamedExceptNamed`<br>无 `None` | 本机 | 仅限服务器允许的范围内。AllTamed 所有已驯服，OnlyFollow 仅跟随，OnlyNamed 仅已命名，AllTamedExceptNamed 仅未命名，None 不携带。 |
| 个人水平范围（米）<br>`SearchRadius` | `10` | 数值 | 本机 | 仅限服务器允许的范围内。希望携带的友方生物搜索半径。 |
| 个人垂直范围（米）<br>`SearchHeightRadius` | `3` | 数值 | 本机 | 仅限服务器允许的范围内。希望携带的友方生物最大高度差。 |
| 允许名单<br>`Allow` | `all` | 文本 | 本机 | 仅限服务器允许的范围内。用英文逗号分隔预制体名。all 表示全部，none 表示无。支持 \* 和 ? 通配符。 |
| 拒绝名单<br>`Deny` | 空文本 | 文本 | 本机 | 仅限服务器允许的范围内。以英文逗号分隔，支持 \* 和 ? 通配符。拒绝优先于允许。 |
| 通过传送门<br>`TeleportPortalsEnabled` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。允许在使用普通传送门时同行。 |
| 传送门筛选规则<br>`TeleportPortalsRules` | `[]` | JSON | 本机 | 仅限服务器允许的范围内。按来源门标签 Tags 或预制体 Prefabs 匹配，JSON 数组。优先级 1 至 100，数字小者优先，同值按先后。空数组表示无额外限制。也可编辑对应 YAML 文件。 |
| 通过地牢<br>`TeleportDungeonsEnabled` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。进入或离开地牢时允许同行。 |
| 通过地下室<br>`TeleportBasementsEnabled` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。安装兼容的地下室模组后允许同行。 |

<a id="g08-16"></a>

### 随行选择 · 坐骑

`[Teleport.Transport.PlayerMounts]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 坐骑随行<br>`Enabled` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。允许当前骑乘的坐骑同行，并在到达后尝试重新上鞍。 |
| 允许名单<br>`Allow` | `all` | 文本 | 本机 | 仅限服务器允许的范围内。用英文逗号分隔预制体名。all 表示全部，none 表示无。支持 \* 和 ? 通配符。 |
| 拒绝名单<br>`Deny` | 空文本 | 文本 | 本机 | 仅限服务器允许的范围内。以英文逗号分隔，支持 \* 和 ? 通配符。拒绝优先于允许。 |
| 通过传送门<br>`TeleportPortalsEnabled` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。允许当前坐骑经过传送门。 |
| 通过地牢<br>`TeleportDungeonsEnabled` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。进入或离开地牢时允许同行。 |
| 通过地下室<br>`TeleportBasementsEnabled` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。安装兼容的地下室模组后允许同行。 |

<a id="g08-17"></a>

### 传送门与地牢

`[Teleport.Transport.Portal]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用传送门调整<br>`EnableMod` | 开启 | 开关 | 服务器 | 控制感应、音量、交互距离和传送设置快捷键。各随行模块独立开关。 |
| 感应距离（米）<br>`PortalActivationDistance` | `5` | 0～10 | 服务器 | 玩家靠近时，传送门亮起并提示已连接的距离。 |
| 传送门额外交互距离（米）<br>`PortalHoverBonus` | `0` | 0～2 | 服务器 | 在原有交互距离上增加的距离。 |
| 地牢额外交互距离（米）<br>`DungeonHoverBonus` | `0` | 0～2 | 服务器 | 增加地牢出入口的交互距离。 |
| 传送门音量<br>`SoundVolume` | `1` | 0～1 | 本机 | 0 为静音，1 为游戏原始音量。 |
| 打开传送设置<br>`OpenConfigurationHotkey` | `UpArrow + LeftShift` | 快捷键 | 本机 | 打开 ConfigurationManager 并选中「08 地图与传送」。 |
| 显示快捷键提示<br>`ShowWelcomeMessage` | 开启 | 开关 | 本机 | 每次进入世界提示一次。使用快捷键打开设置后自动关闭提示。 |

<a id="g08-18"></a>

### 板车传送

`[Teleport.Transport.Carts]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用板车传送<br>`EnableMod` | 开启 | 开关 | 服务器 | 服务器总开关。关闭后所有入口及个人按键均失效。 |
| 传送板车快捷键<br>`Hotkey` | `C + LeftShift` | 快捷键 | 本机 | 对准传送门或地牢入口，携带已连接或最近的空闲板车。 |
| 远程管理服务器规则<br>`AdminDraft` | `无操作` | `无操作`、`导出草稿`、`提交草稿` | 本机 | 仅限已连接的服务器管理员。从 F1 导出 Anonymous.AllInOne.carts.draft.yml，编辑并保存后选择提交草稿。原规则有变时请重新导出。 |

<a id="g08-19"></a>

### 传送规则 · 板车

`[Teleport.Transport.ServerCarts]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 允许板车随行<br>`Enabled` | 开启 | 开关 | 服务器 | 关闭后所有入口都无法携带板车。 |
| 传送门<br>`TeleportPortalsEnabled` | 开启 | 开关 | 服务器 | 允许使用传送门携带板车。 |
| 地牢出入口<br>`TeleportDungeonsEnabled` | 开启 | 开关 | 服务器 | 允许通过地牢入口和出口携带板车。 |
| 地下室<br>`TeleportBasementsEnabled` | 开启 | 开关 | 服务器 | 安装地下室模组时，独立控制地下室出入口。 |
| 坐骑拉车<br>`PulledByCreaturesMounts` | 开启 | 开关 | 服务器 | 允许骑乘中的坐骑带上板车。 |
| 友方生物拉车<br>`PulledByCreaturesAllies` | 开启 | 开关 | 服务器 | 仅随已获准传送的友方生物移动板车。 |
| 搜索半径（米）<br>`SearchRadius` | `10` | 0.01～100 | 服务器 | 从玩家周围选择最近可用的板车。 |

<a id="g08-20"></a>

### 传送规则 · 板车落点

`[Teleport.Transport.ServerCarts]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 前方偏移（米）<br>`PlacementForwardOffset` | `0.8` | 0.01～20 | 服务器 | 板车落点向前偏移的距离。 |
| 重新连接半径（米）<br>`PlacementReattachRadius` | `15` | 0.01～100 | 服务器 | 到达后在此距离内尝试重新挂车。 |

<a id="g08-21"></a>

### 随行选择 · 板车

`[Teleport.Transport.PlayerCarts]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 允许板车随行<br>`Enabled` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。关闭后所有入口都无法携带板车。 |
| 传送门<br>`TeleportPortalsEnabled` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。允许使用传送门携带板车。 |
| 地牢出入口<br>`TeleportDungeonsEnabled` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。允许通过地牢入口和出口携带板车。 |
| 地下室<br>`TeleportBasementsEnabled` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。安装地下室模组时，独立控制地下室出入口。 |
| 坐骑拉车<br>`PulledByCreaturesMounts` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。允许骑乘中的坐骑带上板车。 |
| 友方生物拉车<br>`PulledByCreaturesAllies` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。仅随已获准传送的友方生物移动板车。 |

<a id="g08-22"></a>

### 船只传送

`[Teleport.Transport.Boats]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用船只传送<br>`EnableMod` | 开启 | 开关 | 服务器 | 服务器总开关。关闭后所有入口及个人按键均失效。 |
| 传送船只快捷键<br>`Hotkey` | `B + LeftShift` | 快捷键 | 本机 | 对准传送门或地牢入口，携带最近的无人船。目的地需要可停靠的水域。 |
| 远程管理服务器规则<br>`AdminDraft` | `无操作` | `无操作`、`导出草稿`、`提交草稿` | 本机 | 仅限已连接的服务器管理员。从 F1 导出 Anonymous.AllInOne.boats.draft.yml，编辑并保存后选择提交草稿。原规则有变时请重新导出。 |

<a id="g08-23"></a>

### 传送规则 · 船只

`[Teleport.Transport.ServerBoats]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 允许船只随行<br>`Enabled` | 开启 | 开关 | 服务器 | 关闭后所有入口都无法携带船只。 |
| 传送门<br>`TeleportPortalsEnabled` | 开启 | 开关 | 服务器 | 允许使用传送门携带船只。 |
| 地牢出入口<br>`TeleportDungeonsEnabled` | 开启 | 开关 | 服务器 | 允许通过地牢入口和出口携带船只。 |
| 搜索半径（米）<br>`SearchRadius` | `40` | 0.01～500 | 服务器 | 从玩家周围选择最近可用的船只。 |

<a id="g08-24"></a>

### 传送规则 · 船只落点

`[Teleport.Transport.ServerBoats]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 前方偏移（米）<br>`PlacementForwardOffset` | `5` | 0.01～100 | 服务器 | 船只首选停靠距离，不能大于搜索水域的半径。 |
| 水域搜索半径（米）<br>`PlacementRadius` | `30` | 0.01～100 | 服务器 | 在此范围内寻找水深和净空足够的停靠点。 |

<a id="g08-25"></a>

### 随行选择 · 船只

`[Teleport.Transport.PlayerBoats]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 允许船只随行<br>`Enabled` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。关闭后所有入口都无法携带船只。 |
| 传送门<br>`TeleportPortalsEnabled` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。允许使用传送门携带船只。 |
| 地牢出入口<br>`TeleportDungeonsEnabled` | 开启 | 开关 | 本机 | 仅限服务器允许的范围内。允许通过地牢入口和出口携带船只。 |

<a id="g08-26"></a>

### 维京长船升级 · 通用

`[Sailing.Upgrades.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 仅建造者可以升级船只<br>`OnlyCreatorCanUpgradeShip` | 开启 | 开关 | 服务器 | 只有造船者可以升级这艘船。 |
| 仅建造者可以更换战利品<br>`OnlyCreatorCanChangeTrophy` | 开启 | 开关 | 服务器 | 只有造船者可以在展示架上放置或取下战利品。 |

<a id="g08-27"></a>

### 维京长船升级 · 提示

`[Sailing.Upgrades.Hint]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 制作台颜色<br>`StationColor` | `#BFFFBFFF` | 颜色 RGBA | 本机 | 升级提示中制作台的显示颜色。 |
| 提示颜色<br>`HintColor` | `#ADD8E6FF` | 颜色 RGBA | 本机 | 升级提示的文字颜色。 |
| 物品数量颜色<br>`EntryAmountColor` | `#FFEB04FF` | 颜色 RGBA | 本机 | 物品数量的显示颜色。 |
| 物品名称颜色<br>`EntryItemNameColor` | `#D9D9D9FF` | 颜色 RGBA | 本机 | 物品名称的显示颜色。 |

<a id="g08-28"></a>

### 维京长船升级 · 货舱

`[Sailing.Upgrades.Container]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用货舱升级<br>`EnableUpgrades` | 开启 | 开关 | 服务器 | 启用货舱升级。停用 MOD 后将无法取用扩展格中的物品，船只被毁时这些物品仍会掉落。 |
| 一级升级 - 货舱宽度<br>`UpgradeLvl1ContainerWidth` | `8` | 整数 | 服务器 | 完成一级升级后，货舱的宽度。 |
| 一级升级 - 制作站名称<br>`UpgradeLvl1StationName` | `$piece_workbench` | 文本 | 服务器 | 制作站的本地化键或预制体名称，不区分大小写。以船体中心为起点检查。 |
| 一级升级 - 制作站等级<br>`UpgradeLvl1StationLevel` | `4` | 整数 | 服务器 | 制作站所需等级。范围内至少要有一座制作站达到此等级。 |
| 一级升级 - 制作站范围<br>`UpgradeLvl1StationRange` | `100` | 整数 | 服务器 | 制作站的检查范围。只要在范围内即可升级，无需把船停进主屋。 |
| 一级升级 - 配方<br>`UpgradeLvl1Recipe` | `ElderBark:15,Silver:4,Obsidian:8` | 文本 | 服务器 | 货舱一级升级配方。物品可用预制体名称或本地化键指定，不区分大小写。重启世界或重建船只后生效。 |
| 二级升级 - 货舱高度<br>`UpgradeLvl2ContainerHeight` | `5` | 整数 | 服务器 | 完成二级升级后，货舱的高度。 |
| 二级升级 - 制作站名称<br>`UpgradeLvl2StationName` | `$piece_artisanstation` | 文本 | 服务器 | 制作站的本地化键或预制体名称，不区分大小写。以船体中心为起点检查。 |
| 二级升级 - 制作站等级<br>`UpgradeLvl2StationLevel` | `1` | 整数 | 服务器 | 制作站所需等级。范围内至少要有一座制作站达到此等级。 |
| 二级升级 - 制作站范围<br>`UpgradeLvl2StationRange` | `100` | 整数 | 服务器 | 制作站的检查范围。只要在范围内即可升级，无需把船停进主屋。 |
| 二级升级 - 配方<br>`UpgradeLvl2Recipe` | `BlackMetal:15,YggdrasilWood:15,FineWood:15` | 文本 | 服务器 | 货舱二级升级配方。物品可用预制体名称或本地化键指定，不区分大小写。重启世界或重建船只后生效。 |

<a id="g08-29"></a>

### 维京长船升级 · 船体

`[Sailing.Upgrades.Hull]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用船体升级<br>`EnableUpgrades` | 开启 | 开关 | 服务器 | 启用提升船体耐久度的升级。 |
| 一级升级 - 耐久度<br>`UpgradeLvl1Health` | `2250` | 整数 | 服务器 | 完成一级升级后，船体的耐久度。 |
| 一级升级 - 制作站名称<br>`UpgradeLvl1StationName` | `$piece_forge` | 文本 | 服务器 | 制作站的本地化键或预制体名称，不区分大小写。以船体中心为起点检查。 |
| 一级升级 - 制作站等级<br>`UpgradeLvl1StationLevel` | `7` | 整数 | 服务器 | 制作站所需等级。范围内至少要有一座制作站达到此等级。 |
| 一级升级 - 制作站范围<br>`UpgradeLvl1StationRange` | `100` | 整数 | 服务器 | 制作站的检查范围。只要在范围内即可升级，无需把船停进主屋。 |
| 一级升级 - 配方<br>`UpgradeLvl1Recipe` | `FineWood:15,BlackMetal:8,Raspberry:2,Blueberries:2,Coal:2` | 文本 | 服务器 | 船体一级升级配方。物品可用预制体名称或本地化键指定，不区分大小写。重启世界或重建船只后生效。 |
| 二级升级 - 耐久度<br>`UpgradeLvl2Health` | `3000` | 整数 | 服务器 | 完成二级升级后，船体的耐久度。设为 0 时停用该升级。 |
| 二级升级 - 灰烬之地防护<br>`UpgradeLvl2AshlandsProtection` | 开启 | 开关 | 服务器 | 完成二级升级后，保护船只免受灰烬之地海水的侵蚀。关闭此设置会让二级升级不可用。 |
| 二级升级 - 制作站名称<br>`UpgradeLvl2StationName` | `$piece_blackforge` | 文本 | 服务器 | 制作站的本地化键或预制体名称，不区分大小写。以船体中心为起点检查。 |
| 二级升级 - 制作站等级<br>`UpgradeLvl2StationLevel` | `3` | 整数 | 服务器 | 制作站所需等级。范围内至少要有一座制作站达到此等级。 |
| 二级升级 - 制作站范围<br>`UpgradeLvl2StationRange` | `100` | 整数 | 服务器 | 制作站的检查范围。只要在范围内即可升级，无需把船停进主屋。 |
| 二级升级 - 配方<br>`UpgradeLvl2Recipe` | `CeramicPlate:15,Tar:15,YggdrasilWood:15,IronNails:38` | 文本 | 服务器 | 船体二级升级配方。物品可用预制体名称或本地化键指定，不区分大小写。重启世界或重建船只后生效。 |

<a id="g08-30"></a>

### 维京长船升级 · 灯笼

`[Sailing.Upgrades.Lantern]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用灯笼升级<br>`EnableUpgrades` | 开启 | 开关 | 服务器 | 需要先升级桅杆，才能安装灯笼。 |
| 允许拆卸灯笼<br>`MakeRemovable` | 开启 | 开关 | 服务器 | 允许拆下灯笼。重启世界或重建船只后生效。 |
| 自动开关灯<br>`LightAutoEnabledAndDisabled` | 开启 | 开关 | 服务器 | 入夜或进入黑暗环境时自动点亮灯笼，白天自动熄灭。 |
| 启用手动开关灯<br>`LightSwitchEnabled` | 开启 | 开关 | 服务器 | 允许手动开关灯笼。重启世界或重建船只后生效。 |
| 灯光颜色<br>`LightColor` | `#F5C7ADFF` | 颜色 RGBA | 本机 | 灯笼的灯光颜色。开关灯笼后生效。 |
| 升级配方<br>`Recipe` | `SurtlingCore:2,BronzeNails:8,FineWood:5,Chain:1` | 文本 | 服务器 | 灯笼升级配方。物品可用预制体名称或本地化键指定，不区分大小写。重启世界或重建船只后生效。 |
| 制作站名称<br>`StationName` | `$piece_forge` | 文本 | 服务器 | 制作站的本地化键或预制体名称，不区分大小写。以船体中心为起点检查。 |
| 制作站等级<br>`StationLevel` | `4` | 整数 | 服务器 | 制作站所需等级。范围内至少要有一座制作站达到此等级。 |
| 制作站范围<br>`StationRange` | `100` | 整数 | 服务器 | 制作站的检查范围。只要在范围内即可升级，无需把船停进主屋。 |

<a id="g08-31"></a>

### 维京长船升级 · 桅杆

`[Sailing.Upgrades.Mast]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用桅杆升级<br>`EnableUpgrades` | 开启 | 开关 | 服务器 | 升级桅杆后才能安装灯笼、遮篷和冥火之光。 |
| 允许拆卸桅杆<br>`MakeRemovable` | 开启 | 开关 | 服务器 | 允许拆下桅杆。重启世界或重建船只后生效。 |
| 升级配方<br>`Recipe` | `RoundLog:2,IronNails:8,FineWood:3,Raspberry:2,Blueberries:2,Coal:2` | 文本 | 服务器 | 桅杆升级配方。物品可用预制体名称或本地化键指定，不区分大小写。重启世界或重建船只后生效。 |
| 制作站名称<br>`StationName` | `$piece_workbench` | 文本 | 服务器 | 制作站的本地化键或预制体名称，不区分大小写。以船体中心为起点检查。 |
| 制作站等级<br>`StationLevel` | `4` | 整数 | 服务器 | 制作站所需等级。范围内至少要有一座制作站达到此等级。 |
| 制作站范围<br>`StationRange` | `100` | 整数 | 服务器 | 制作站的检查范围。只要在范围内即可升级，无需把船停进主屋。 |

<a id="g08-32"></a>

### 维京长船升级 · 遮篷

`[Sailing.Upgrades.Tent]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用遮篷升级<br>`EnableUpgrades` | 开启 | 开关 | 服务器 | 需要先升级桅杆，才能安装遮篷。 |
| 启用遮篷供暖<br>`HeatEnabled` | 开启 | 开关 | 服务器 | 在遮篷下创建温暖的休息区域。需要点亮灯笼。 |
| 允许拆卸遮篷<br>`MakeRemovable` | 开启 | 开关 | 服务器 | 允许拆下遮篷。重启世界或重建船只后生效。 |
| 升级配方<br>`Recipe` | `JuteRed:2,LoxPelt:2,LinenThread:5,RoundLog:2` | 文本 | 服务器 | 遮篷升级配方。物品可用预制体名称或本地化键指定，不区分大小写。重启世界或重建船只后生效。 |
| 制作站名称<br>`StationName` | `$piece_workbench` | 文本 | 服务器 | 制作站的本地化键或预制体名称，不区分大小写。以船体中心为起点检查。 |
| 制作站等级<br>`StationLevel` | `4` | 整数 | 服务器 | 制作站所需等级。范围内至少要有一座制作站达到此等级。 |
| 制作站范围<br>`StationRange` | `100` | 整数 | 服务器 | 制作站的检查范围。只要在范围内即可升级，无需把船停进主屋。 |

<a id="g08-33"></a>

### 维京长船升级 · 冥火之光

`[Sailing.Upgrades.WispTorch]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用冥火之光升级<br>`EnableUpgrades` | 开启 | 开关 | 服务器 | 冥火之光可驱散周围的魔法迷雾。 |
| 升级配方<br>`Recipe` | `YggdrasilWood:8,Wisp:4,Eitr:4` | 文本 | 服务器 | 冥火之光升级配方。物品可用预制体名称或本地化键指定，不区分大小写。重启世界或重建船只后生效。 |
| 制作站名称<br>`StationName` | `$piece_magetable` | 文本 | 服务器 | 制作站的本地化键或预制体名称，不区分大小写。以船体中心为起点检查。 |
| 制作站等级<br>`StationLevel` | `1` | 整数 | 服务器 | 制作站所需等级。范围内至少要有一座制作站达到此等级。 |
| 制作站范围<br>`StationRange` | `100` | 整数 | 服务器 | 制作站的检查范围。只要在范围内即可升级，无需把船停进主屋。 |

<a id="g08-34"></a>

### 维京长船升级 · 炮塔

`[Sailing.Upgrades.Turrets]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用炮塔升级<br>`EnableUpgrades` | 开启 | 开关 | 服务器 | 允许安装炮塔。 |
| 升级配方<br>`Recipe` | `BlackMetal:11,YggdrasilWood:11,MechanicalSpring:4` | 文本 | 服务器 | 炮塔升级配方。物品可用预制体名称或本地化键指定，不区分大小写。重启世界或重建船只后生效。 |
| 制作站名称<br>`StationName` | `$piece_artisanstation` | 文本 | 服务器 | 制作站的本地化键或预制体名称，不区分大小写。以船体中心为起点检查。 |
| 制作站等级<br>`StationLevel` | `1` | 整数 | 服务器 | 制作站所需等级。范围内至少要有一座制作站达到此等级。 |
| 制作站范围<br>`StationRange` | `100` | 整数 | 服务器 | 制作站的检查范围。只要在范围内即可升级，无需把船停进主屋。 |

<a id="g08-35"></a>

### 维京长船升级 · 战利品展示架

`[Sailing.Upgrades.ItemStand]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用战利品展示架<br>`Enabled` | 开启 | 开关 | 服务器 | 在船首放置可展示战利品的架子。 |
| 关闭战利品语音<br>`TrophySpeakingDisabled` | 关闭 | 开关 | 本机 | 战利品不再随机说话。重启世界或重建船只后生效。 |
| 战利品缩放<br>`TrophyRescale` | `TrophyBonemass:0,7;TrophyBonemawSerpent:0,7;TrophySeekerQueen:0,7;TrophyGoblinKing:0,7` | 文本 | 本机 | 调整展示战利品的大小，例如缩小体型过大的战利品。重新悬挂战利品后生效。 |
| 启用放逐之力<br>`ForsakenPowerEnabled` | 开启 | 开关 | 服务器 | 在船上可通过首领战利品施展另一种放逐之力。 |

<a id="g08-36"></a>

### 维京长船升级 · 制图台

`[Sailing.Upgrades.MapTable]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用制图台升级<br>`EnableUpgrades` | 开启 | 开关 | 服务器 | 制图台可让玩家交换地图数据。关闭此设置会永久清除所有维京长船（包括未加载的维京长船）记录的地图数据。船只升级、货舱、个人探索进度和陆地制图台不受影响。关闭后，服务器会在每次保存世界前检查是否还有残留数据。停用或卸载 Longship Upgrades 前，请先关闭此设置，成功保存一次世界，再退出服务器或游戏并移除 MOD。 |
| 升级配方<br>`Recipe` | `FineWood:8,Bronze:2,LeatherScraps:4,Raspberry:3` | 文本 | 服务器 | 制图台升级配方。物品可用预制体名称或本地化键指定，不区分大小写。重启世界或重建船只后生效。 |
| 制作站名称<br>`StationName` | `$piece_forge` | 文本 | 服务器 | 制作站的本地化键或预制体名称，不区分大小写。以船体中心为起点检查。 |
| 制作站等级<br>`StationLevel` | `3` | 整数 | 服务器 | 制作站所需等级。范围内至少要有一座制作站达到此等级。 |
| 制作站范围<br>`StationRange` | `100` | 整数 | 服务器 | 制作站的检查范围。只要在范围内即可升级，无需把船停进主屋。 |

<a id="g08-37"></a>

### 维京长船升级 · 外观

`[Sailing.Upgrades.Style]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 更换船首像<br>`ChangeHeads` | 开启 | 开关 | 服务器 | 允许更换船首像样式。 |
| 更换盾牌颜色<br>`ChangeShieldsColor` | 开启 | 开关 | 服务器 | 允许更换盾牌颜色。重启世界或重建船只后生效。 |
| 更换遮篷颜色<br>`ChangeTentColor` | 开启 | 开关 | 服务器 | 允许更换遮篷颜色。重启世界或重建船只后生效。 |
| 更换船帆颜色<br>`ChangeSailColor` | 开启 | 开关 | 服务器 | 允许更换船帆颜色。重启世界或重建船只后生效。 |
| 最多盾牌样式数<br>`MaxShieldsAmount` | `0` | 整数 | 服务器 | 盾牌样式上限。设为 0 时按自定义贴图数量计算，默认每张贴图算作三面盾牌。重启世界或重建船只后生效。 |
| 最多遮篷样式数<br>`MaxTentsAmount` | `0` | 整数 | 服务器 | 遮篷样式上限。设为 0 时按自定义贴图数量计算。重启世界或重建船只后生效。 |
| 最多船帆样式数<br>`MaxSailsAmount` | `0` | 整数 | 服务器 | 船帆样式上限。设为 0 时按自定义贴图数量计算。 |

<a id="g08-38"></a>

### 航海

`[Sailing.Ships]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 船锚<br>`Anchor` | 开启 | 开关 | 服务器 | 允许有权限的玩家在船舵处抛锚和起锚。 |
| 多人划船<br>`Rowing` | 开启 | 开关 | 服务器 | 允许坐在船上并装备船桨的玩家划船。 |
| 划船速度上限（满帆比例）<br>`MaxRowSpeedRatio` | `1` | 0～3 | 服务器 | 按本船强风满帆时的预计航速限制前进和倒划。1 表示 100%，0.5 表示 50%，0 表示不限速。只限制划桨加速，不会降低已有航速。 |
| 每桨耐力消耗<br>`StaminaPerStroke` | `3` | 0～40 | 服务器 | 每名划船者划一桨消耗的耐力。 |
| 船锚快捷键<br>`AnchorShortcut` | `E + LeftShift` | 快捷键 | 本机 | 在船舵处使用的键盘快捷键。手柄玩家按住替代操作修饰键，再按使用键。 |
| 船舵提示显示船体耐久<br>`RudderHealth` | 开启 | 开关 | 本机 | 对准船舵时显示当前和最大船体耐久。 |
| 允许用工具锤拆船<br>`BoatDismantling` | 开启 | 开关 | 服务器 | 使用工具锤的拆除功能拆除无人且船舱已清空的船只，按游戏规则返还建造材料。关闭后不干预船只拆除。 |
| 航行仪表<br>`ShipHud` | 开启 | 开关 | 本机 | 在船上用两行显示船名、航速和耐久。 |
| 乘员显示航行仪表<br>`PassengerHud` | 开启 | 开关 | 本机 | 驾驶员和乘员均可看到航行仪表。 |
| 乘客风向罗盘<br>`ShowCompassForPassengers` | 开启 | 开关 | 本机 | 乘客显示航行仪表时，同时显示原版风向罗盘。 |
| 显示航速<br>`ShowSpeed` | 开启 | 开关 | 本机 | 在航行仪表中显示船只的水平速度。 |
| 航速单位<br>`SpeedUnit` | 千米/小时 `KilometersPerHour` | 节 `Knots`<br>米/秒 `MetersPerSecond`<br>千米/小时 `KilometersPerHour`<br>英里/小时 `MilesPerHour` | 本机 | 默认显示 km/h。完整旧配置中的「节」首次升级时会切换一次，之后可自由选择。 |
| 航速变化<br>`ShowTrendIndicator` | 开启 | 开关 | 本机 | 加速或减速时显示箭头。 |
| 显示船体耐久<br>`ShowHealth` | 开启 | 开关 | 本机 | 在航行仪表中显示船体耐久。 |
| 船体耐久格式<br>`HealthFormat` | 耐久值与百分比 `Both` | 耐久值与百分比 `Both`<br>当前值和上限 `CurrentAndMax`<br>仅百分比 `PercentageOnly` | 本机 | 选择船舵提示中的耐久格式。航行仪表始终显示当前值和上限。 |
| 船体耐久条<br>`ShowHealthBar` | 开启 | 开关 | 本机 | 在船体耐久值下方显示彩色耐久条。 |
| 低耐久警告<br>`LowHealthWarning` | 开启 | 开关 | 本机 | 船体耐久过低时，耐久条闪烁，每 20 秒最多提醒一次。 |
| 低耐久警戒线<br>`LowHealthThreshold` | `0.3` | 0～1 | 本机 | 船体耐久比例降到此值或以下时警告。0.3 表示 30%。 |
| 航行仪表位置<br>`HudPosition` | 罗盘下方 `BelowCompass` | 罗盘下方 `BelowCompass`<br>罗盘上方 `AboveCompass`<br>罗盘左侧 `LeftOfCompass`<br>右下角 `BottomRight`<br>底部居中 `BottomCenter`<br>自定义 `Custom` | 本机 | 选择仪表的停靠位置。自定义位置从屏幕左上角计算偏移。 |
| 仪表水平偏移<br>`HudOffsetX` | `0` | 数值 | 本机 | 正值向右移动航行仪表。 |
| 仪表垂直偏移<br>`HudOffsetY` | `0` | 数值 | 本机 | 正值向下移动航行仪表。 |
| 航行仪表缩放<br>`HudScale` | `1` | 0.5～2 | 本机 | 在整体界面缩放的基础上调整航行仪表大小。 |
| 允许强制顺风<br>`AllowTailwind` | 开启 | 开关 | 服务器 | 允许掌舵人为当前船只切换顺风。新船默认使用自然风，切换状态随船保存。关闭时所有船只恢复自然风。 |
| 顺风需要掌舵<br>`TailwindRequiresRudder` | 关闭 | 开关 | 服务器 | 启用后仅在有人掌舵时维持顺风。关闭时只要船上有人就能维持。 |
| 增强顺风风力<br>`BoostWindForce` | 关闭 | 开关 | 服务器 | 开启顺风时，保证风力不低于设定的下限。 |
| 顺风风力下限<br>`MinWindIntensity` | `1` | 0.5～1 | 服务器 | 增强顺风时的最低风力，1 代表最大风力。 |
| 切换顺风<br>`TailwindHotkey` | `F9 + LeftControl` | 快捷键 | 本机 | 掌舵时为当前船只切换强制顺风。 |
| 单人划船推力<br>`PowerPerRower` | `0.08` | 0～2 | 服务器 | 一档划船推力占强顺风满帆推力的比例。 |
| 二档推力倍率<br>`Gear2Multiplier` | `1.4` | 0～5 | 服务器 | 此档推力相对一档的倍数。 |
| 三档推力倍率<br>`Gear3Multiplier` | `1.8` | 0～5 | 服务器 | 此档推力相对一档的倍数。 |
| 倒档推力倍率<br>`ReverseMultiplier` | `-1` | -5～0 | 服务器 | 倒档推力相对一档的倍数，负值表示向后。 |
| 划船总推力上限<br>`MaxRowingPower` | `1.5` | 0～5 | 服务器 | 所有划船者的合计推力上限，1 表示强顺风满帆推力。 |
| 多人划船推力递减<br>`CrewFalloff` | `0` | 0～0.5 | 服务器 | 按推力从大到小计算。设为 0.1 时，第二人贡献 90%，第三人贡献 81%。同等推力者平分该组贡献。 |
| 划船转向倍率<br>`SteeringMultiplier` | `0` | -2～2 | 服务器 | 正值使船头转向划船者的对侧，负值转向同侧。倒档方向相反，0 关闭划船转向。 |
| 划船加速时间<br>`RampUpTime` | `1.5` | 0～10 | 服务器 | 从静止增加到最大划船推力所需的秒数，也影响推力减弱速度。 |
| 一档及倒档划桨间隔<br>`StaminaDrainIntervalSlow` | `1.8` | 0.5～5 | 服务器 | 每次划桨并消耗耐力的间隔，单位为秒。 |
| 二档划桨间隔<br>`StaminaDrainIntervalHalf` | `1.4` | 0.5～5 | 服务器 | 每次划桨并消耗耐力的间隔，单位为秒。 |
| 三档划桨间隔<br>`StaminaDrainIntervalFull` | `1` | 0.5～5 | 服务器 | 每次划桨并消耗耐力的间隔，单位为秒。 |
| 船桨提示<br>`ShowOarHint` | 开启 | 开关 | 本机 | 没有装备合适的船桨时提示更换。 |
| 船桨水花<br>`Splash` | 开启 | 开关 | 本机 | 船桨入水时显示水花并播放溅水声。 |
| 划桨音效<br>`RowingSound` | 开启 | 开关 | 本机 | 随划桨节奏播放单人或多人划桨声。 |
| 划桨音量<br>`RowingSoundVolume` | `1` | 0～1 | 本机 | 划桨声相对游戏音效音量的比例。 |
| 划桨动画速度<br>`StrokeSpeed` | `1` | 0.5～2 | 服务器 | 由服务器统一设置划桨动作和音效的节奏，不改变推力和耐力消耗。 |

<a id="g08-39"></a>

### 抬头显示罗盘

`[Map.Compass.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用罗盘<br>`Enabled` | 开启 | 开关 | 本机 | 允许罗盘与动态载具标记。无地图世界只显示方位。 |
| 显示罗盘<br>`Visible` | 开启 | 开关 | 本机 | 切换屏幕顶部的罗盘。 |
| 罗盘切换键<br>`Toggle` | `C + LeftAlt` | 快捷键 | 本机 | 显示或隐藏罗盘。 |
| 按角色朝向定位<br>`PlayerDirection` | 关闭 | 开关 | 本机 | 开启时以角色面朝的方向为准，关闭时使用镜头方向。 |
| 罗盘缩放<br>`Scale` | `0.75` | 0.4～2 | 本机 | 调整罗盘整体大小。 |
| 垂直偏移<br>`OffsetY` | `0` | 0～1000 | 本机 | 距屏幕顶部的像素数。 |
| 最小显示距离<br>`MinimumDistance` | `1` | 0～1000 | 本机 | 比此距离更近的标记不显示，单位为米。 |
| 最大显示距离<br>`MaximumDistance` | `300` | 1～20000 | 本机 | 罗盘显示标记的最远距离，单位为米。 |
| 标记缩放<br>`PinScale` | `1` | 0.3～3 | 本机 | 调整罗盘上图标大小。 |
| 最小标记尺寸<br>`MinimumPinSize` | `0.25` | 0.1～1 | 本机 | 最远处图标的尺寸比例。 |
| 显示中央标记<br>`Center` | 开启 | 开关 | 本机 | 标明当前方位。 |
| 打开地图时隐藏罗盘<br>`HideOnMap` | 开启 | 开关 | 本机 | 展开大地图时隐藏罗盘。 |
| 玩家标记可见性<br>`Players` | 开启 | 开关 | 本机 | 允许显示原版地图上已公开位置的其他玩家。 |
| 在罗盘上显示动态标记<br>`Dynamic` | 开启 | 开关 | 本机 | 显示允许的传送门、船只和板车标记。 |
| 显示标记名称<br>`Names` | 开启 | 开关 | 本机 | 在中央显示最接近当前方位的标记名称和距离。 |
| 罗盘颜色<br>`Color` | `#FFDE9EFF` | 颜色 RGBA | 本机 | 方位文字与刻度颜色。 |
| 标记颜色<br>`PinColor` | `#FFFFFFFF` | 颜色 RGBA | 本机 | 普通地点标记颜色。 |
| 中央标记颜色<br>`Needle` | `#FFEB04FF` | 颜色 RGBA | 本机 | 罗盘中心指针颜色。 |
| 在迷雾中隐藏罗盘<br>`HideInMist` | 关闭 | 开关 | 本机 | 进入迷雾时隐藏。 |
| 在浓雾中隐藏罗盘<br>`HideInFog` | 关闭 | 开关 | 本机 | 环境浓雾遮挡视野时隐藏。 |
| 奔跑时隐藏罗盘<br>`HideRunning` | 关闭 | 开关 | 本机 | 奔跑时隐藏。 |
| 在室内隐藏罗盘<br>`HideIndoors` | 关闭 | 开关 | 本机 | 在地牢或遮蔽处隐藏。 |
| 战斗时隐藏罗盘<br>`HideCombat` | 关闭 | 开关 | 本机 | 攻击或硬直时隐藏。 |
| 战斗后恢复显示的延迟<br>`CombatDelay` | `2` | 0～60 | 本机 | 单位为秒。 |
| 自动移除死亡标记<br>`RemoveDeath` | 关闭 | 开关 | 本机 | 取回自己墓碑的全部物品后移除对应的死亡标记。 |

<a id="g08-40"></a>

### 罗盘标记筛选

`[Map.Compass.Filters]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 忽略的标记名称<br>`IgnoreNames` | 空文本 | 文本 | 本机 | 用英文逗号分隔，星号可放在名称开头或末尾。类型示例为 Shout、Ping、Death。 |
| 忽略的标记类型<br>`IgnoreTypes` | `Shout,Ping` | 文本 | 本机 | 用英文逗号分隔，星号可放在名称开头或末尾。类型示例为 Shout、Ping、Death。 |
| 始终完整显示<br>`FullSize` | 空文本 | 文本 | 本机 | 用英文逗号分隔，星号可放在名称开头或末尾。类型示例为 Shout、Ping、Death。 |

<a id="g08-41"></a>

### 罗盘与地图动态标记

`[Map.Compass.Dynamic]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 显示船只<br>`Ships` | 开启 | 开关 | 本机 | 标记已探索区域内已同步的船只。 |
| 显示板车<br>`Carts` | 开启 | 开关 | 本机 | 标记已探索区域内已同步的板车。传送门沿用「显示传送门」。 |
| 在地图上显示动态标记<br>`OnMap` | 开启 | 开关 | 本机 | 隐藏地图上的动态标记时仍可在罗盘查看。 |
| 在地图上显示动态名称<br>`Names` | 开启 | 开关 | 本机 | 显示载具类型、载具名称和传送门标签。 |
| 船只的颜色<br>`ShipColor` | `#FFEB04FF` | 颜色 RGBA | 本机 | 船只标记颜色。 |
| 板车的颜色<br>`CartColor` | `#00FFFFFF` | 颜色 RGBA | 本机 | 板车标记颜色。 |
| 传送门的颜色<br>`PortalColor` | `#FFFFFFFF` | 颜色 RGBA | 本机 | 未连接传送门的标记颜色。 |
| 已连接传送门的颜色<br>`ConnectedColor` | `#FF9933FF` | 颜色 RGBA | 本机 | 有目的地的传送门标记颜色。 |

<a id="g08-42"></a>

### 载具命名

`[Map.Compass.Naming]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 允许命名<br>`AllowNaming` | 开启 | 开关 | 服务器 | 允许在守护石权限范围内给船只和板车命名。 |
| 名称最大长度<br>`Limit` | `15` | 1～64 | 服务器 | 设置载具名称的最大字符数。 |
| 命名组合键<br>`Modifier` | `LeftShift` | 快捷键 | 本机 | 按住并使用船舵或板车可修改名称。 |

<a id="t09"></a>

## 09 世界与采集

共 534 项　[返回分类目录](#index) · [地下挖掘与水流](#terrain-controls)

[航行、天气与时间](#g09-01) · [掉落与拾取](#g09-02) · [种植快捷键](#g09-03) · [种植限制与消耗](#g09-04) · [网格种植](#g09-05) · [间距与吸附](#g09-06)

[范围采收与补种](#g09-07) · [网格规模与性能](#g09-08) · [采集物种植间距](#g09-09) · [种植界面](#g09-10) · [网格指示颜色](#g09-11) · [种植与收获](#g09-12)

[采矿、伐木与钓鱼](#g09-13) · [驯服与宠物](#g09-14) · [社区修复 · 修复选项](#g09-15) · [社区修复 · 积雪](#g09-16) · [社区修复 · 原版](#g09-17) · [社区修复 · 生物等级与战利品控制](#g09-18)

[社区修复 · 性能修复](#g09-19) · [社区修复 · 客户端设置](#g09-20) · [社区修复 · 地形修复](#g09-21) · [社区修复 · 游戏错误修复](#g09-22) · [社区修复 · 服务器内存修复](#g09-23) · [网络 · 常规](#g09-24)

[网络 · 世界对象发送](#g09-25) · [网络 · 发送优先级](#g09-26) · [网络 · Steam 连接](#g09-27) · [网络 · 地图标记](#g09-28) · [生物驯养](#g09-29) · [世界生物生成](#g09-30)

[鱼儿上钩 · 2 - 钓鱼小游戏](#g09-31) · [鱼儿上钩 · 3 - 鱼类](#g09-32) · [鱼儿上钩 · 3 - 鱼类 / 鱼饵](#g09-33) · [鱼儿上钩 · 4 - 奖励](#g09-34) · [鱼儿上钩 · 4 - 奖励 / 巨型鱼](#g09-35) · [鱼儿上钩 · 4 - 奖励 / 水深](#g09-36)

[鱼儿上钩 · 4 - 奖励 / 新鲜渔获](#g09-37) · [鱼儿上钩 · 5 - 宝藏](#g09-38) · [鱼儿上钩 · 5 - 宝藏 / 生物群系](#g09-39) · [鱼儿上钩 · 6 - 耐力](#g09-40) · [鱼儿上钩 · 7 - 界面](#g09-41) · [万物种植](#g09-42)

[种植与拆除规则](#g09-43) · [浆果灌木](#g09-44) · [作物与种子](#g09-45) · [作物消耗与产量](#g09-46) · [地面杂物](#g09-47) · [蘑菇](#g09-48)

[花草](#g09-49) · [树苗](#g09-50) · [扩展树苗](#g09-51) · [树苗与生长](#g09-52) · [砍树掉落](#g09-53) · [生长计时](#g09-54)

[灰烬藤蔓](#g09-55)

<a id="g09-01"></a>

### 航行、天气与时间

`[Sailing]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 船速<br>`BoatSpeed` | `100` | 100～300 | 服务器 | 100 表示原版船速，125 表示 1.25 倍。提高帆力和划桨推力，同时降低前进阻力。联机时由房主或专服统一设置。 |

`[Weather]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 调整天气<br>`WeatherEnabled` | 关闭 | 开关 | 服务器 | 让天气偏向平静或恶劣。只在各地区本来就有的天气里挑选，所以山地即使平静也照样下雪、寒冷。袭击和首领战保留各自的天气。 |
| 天气强度<br>`WeatherIntensity` | `50` | 0～100 | 服务器 | 0 偏向平静天气，50 为原版，100 偏向恶劣天气。 |
| 雾气浓度<br>`FogDensity` | `100` | 0～200 | 本机 | 雾气浓度（%）。100 为原版，50 为一半，0 则没有雾。与上面的天气设置分开生效，只影响你自己的画面。迷雾之地的迷雾不受影响。 |
| 白天占比（%，70 = 原版）<br>`DaylightPercent` | `70` | 30～90 | 服务器 | 一天（30 分钟）中白天所占的比例（%）。70 为原版（白天 21 分钟，夜晚 9 分钟），80 则为白天 24 分钟、夜晚 6 分钟。一天的长度和天数不会改变，睡觉后会在新的黎明醒来。多人游戏时请所有人设置相同的值。 |
| 冻结时间<br>`FreezeTime` | 关闭 | 开关 | 服务器 | 把一天的时间停在下方的时刻。只有太阳和昼夜停止，天数、作物、发酵和冶炼照常进行。停在夜晚时，怪物也会像夜晚一样出现。只作用于你自己的游戏，多人游戏中其他人看到的仍是实际时间。 |
| 固定时间（小时）<br>`FreezeTimeHour` | `12` | 0～24 | 服务器 | 启用冻结时间后生效。6 为日出，12 为正午，18 为日落。 |
| 航行保持原版风力<br>`KeepSailWind` | 开启 | 开关 | 服务器 | 平静的天气风也弱。开启后风力保持原本的样子，航行不会变慢。 |

<a id="g09-02"></a>

### 掉落与拾取

`[Loot]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 掉落倍率<br>`LootMultiplierEnabled` | 关闭 | 开关 | 服务器 | 提高敌人掉落的数量。掉落的种类不变，只是数量变多。 |
| 掉落数量倍率<br>`LootMultiplier` | `2` | 1～10 | 服务器 | 启用掉落倍率后生效。1 为原版，2 为双倍。 |
| 立即掉落战利品<br>`InstantLootDrop` | 关闭 | 开关 | 服务器 | 敌人死亡的瞬间就掉落，而不必等尸体腐烂消失。尸体依然会留下。 |
| 同时应用于采矿和伐木<br>`ResourceMultiplier` | 关闭 | 开关 | 服务器 | 矿石、木头以及其他敲开得到的东西都适用同样的倍率，箱子和采集物也包含在内。 |
| 自动拾取距离（米）<br>`AutoPickupRange` | `2` | 1～20 | 服务器 | 角色自动捡起地面物品的距离，原版为 2 米。 |
| 物品浮在水面<br>`FloatingItems` | 关闭 | 开关 | 服务器 | 掉进水里的物品会像木头一样浮在水面上，不会下沉。开启后新出现或新加载的物品才会生效。 |

<a id="g09-03"></a>

### 种植快捷键

`[Farming.Planting.Controls]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 切换网格种植<br>`EnableModKey` | `F8` | 快捷键 | 本机 | 装备耕耘机时切换网格种植和采收功能。联机时只能在服务器允许范围内切换。 |
| 切换网格吸附<br>`EnableSnappingKey` | `F10` | 快捷键 | 本机 | 装备耕耘机时切换相邻植物的网格吸附。 |
| 切换自动补种<br>`ToggleAutoReplantKey` | `F6` | 快捷键 | 本机 | 装备耕耘机时切换采收后的自动补种。服务器禁用时无法开启。 |
| 增加列数<br>`IncreaseXKey` | `RightArrow` | 快捷键 | 本机 | 按住调整键后按此键增加一列。 |
| 增加行数<br>`IncreaseYKey` | `UpArrow` | 快捷键 | 本机 | 按住调整键后按此键增加一行。 |
| 减少列数<br>`DecreaseXKey` | `LeftArrow` | 快捷键 | 本机 | 按住调整键后按此键减少一列。 |
| 减少行数<br>`DecreaseYKey` | `DownArrow` | 快捷键 | 本机 | 按住调整键后按此键减少一行。 |
| 键盘调整键<br>`KeyboardModifierKey` | `RightControl` | 快捷键 | 本机 | 按住此键并使用方向键调整网格大小。 |
| 手柄调整键<br>`GamepadModifierKey` | `JoystickButton4` | 快捷键 | 本机 | 按住此键并使用方向键调整网格大小。 |
| 批量收获组合键<br>`KeyboardHarvestModifierKey` | `LeftShift` | 快捷键 | 本机 | 按住此键并交互即可批量收获。手柄使用备用操作键。 |

<a id="g09-04"></a>

### 种植限制与消耗

`[Farming.Planting.Difficulty]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 要求整片有效<br>`PreventPartialPlanting` | 关闭 | 开关 | 服务器 | 当预览中有不可种植或缺少材料的格子时，取消整次种植。 |
| 阻止无效种植<br>`PreventInvalidPlanting` | 开启 | 开关 | 服务器 | 检查生长空间、耕地、日照、群系、温度、附着面与阻挡物。 |
| 逐株消耗耐力<br>`UseStamina` | 开启 | 开关 | 服务器 | 批量种植时，每株额外植物都消耗耕耘机操作耐力。 |
| 逐株消耗耐久<br>`UseDurability` | 开启 | 开关 | 服务器 | 种下每株额外植物时扣除工具耐久。 |

<a id="g09-05"></a>

### 网格种植

`[Farming.Planting.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用网格种植和采收<br>`ModActive` | 开启 | 开关 | 服务器 | 控制网格种植、吸附、范围采收和补种。关闭后只保留游戏原有操作。 |
| 开启网格吸附<br>`SnapActive` | 开启 | 开关 | 服务器 | 让网格自动贴合已有的作物或树苗。 |
| 网格行数<br>`Rows` | `2` | 1～10000 | 服务器 | 网格的初始纵向行数。组合键可在单次种植上限内调整。 |
| 网格列数<br>`Columns` | `2` | 1～10000 | 服务器 | 网格的初始横向列数。组合键可在单次种植上限内调整。 |
| 随机旋转<br>`RandomizeRotation` | 开启 | 开关 | 服务器 | 对额外种下的植物随机设置水平方向，减轻整齐排列感。 |
| 启用随机偏移<br>`EnableScatter` | 开启 | 开关 | 服务器 | 统一控制位置随机偏移和倾斜角度。 |
| 位置偏移幅度（米）<br>`PositionScatterRadius` | `0` | 数值 | 服务器 | 沿横纵两个方向独立随机偏移。建议 0.01 至 0.05，0 表示不偏移。 |
| 倾斜角度（度）<br>`RotationScatterAngle` | `0` | 数值 | 服务器 | 随机改变植物倾斜程度。建议 1 至 3 度，过大可能影响生长。 |

<a id="g09-06"></a>

### 间距与吸附

`[Farming.Planting.Grid]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 对齐世界方向<br>`GloballyAlignGridDirections` | 开启 | 开关 | 服务器 | 默认沿世界坐标轴排列。关闭后改为沿玩家面向排列。 |
| 缩小植物间距<br>`MinimizeGridSpacing` | 关闭 | 开关 | 服务器 | 按生长半径和碰撞体计算更紧密的间距，混合种植时不同作物的间距可能不同。 |
| 网格吸附方式<br>`GridSnappingStyle` | 智能 `Intelligent` | 智能 `Intelligent`<br>旧版 `Legacy` | 服务器 | Intelligent 尽量避免与现有网格重叠，Legacy 允许任意行列方向。 |
| 始终使用备用放置模式<br>`ForceAltPlacement` | 关闭 | 开关 | 服务器 | 吸附到单株植物时允许自由旋转，无需按住备用放置键。 |
| 优先正向吸附<br>`PreferCardinalSnapping` | 关闭 | 开关 | 服务器 | 存在前后左右吸附点时跳过斜向吸附点。 |
| 作物额外间距（米）<br>`ExtraCropSpacing` | `0` | 数值 | 服务器 | 在自动计算的作物间距上增加此距离。负值可能阻碍生长。 |
| 树苗额外间距（米）<br>`ExtraSaplingSpacing` | `0` | 数值 | 服务器 | 在自动计算的树苗间距上增加此距离。负值可能阻碍生长。 |

<a id="g09-07"></a>

### 范围采收与补种

`[Farming.Planting.Harvesting]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用范围采收<br>`EnableBulkHarvest` | 开启 | 开关 | 服务器 | 按住采收组合键交互时，尝试采集附近可采收资源及蜂箱。 |
| 范围采收类型<br>`HarvestStyle` | 全部资源 `AllResources` | 同类资源 `LikeResources`<br>全部资源 `AllResources` | 服务器 | AllResources 采收所有适用资源，LikeResources 只采收与目标同种的资源。 |
| 采收半径（米）<br>`HarvestRadius` | `3` | 0～100 | 服务器 | 以交互目标为中心搜索可采收的植物和蜂箱。 |
| 收获后自动补种<br>`ReplantOnHarvest` | 关闭 | 开关 | 服务器 | 采收成功且材料足够时在原位置重新种植。联机时须由原作物的所有者确认采收成功。 |
| 补种作物选择<br>`ReplantStyle` | 收获的作物 `HarvestedCrop` | 收获的作物 `HarvestedCrop`<br>选中的作物 `SelectedCrop` | 服务器 | HarvestedCrop 补种原作物，SelectedCrop 优先补种上次在耕耘机中选择的作物。 |

<a id="g09-08"></a>

### 网格规模与性能

`[Farming.Planting.Performance]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 单次种植上限<br>`MaxConcurrentPlacements` | `500` | 2～10000 | 服务器 | 每次放置最多允许种植的株数，包含首株。网格超出此数量时截断。 |
| 每帧预览数量<br>`GhostUpdateBatchSize` | `20` | 1～10000 | 本机 | 每帧刷新的预览格数。数值越小帧率越稳定，整片预览完成需要更长时间。 |
| 每帧种植数量<br>`BulkPlantingBatchSize` | `2` | 2～10000 | 服务器 | 每帧允许种下的额外植物数量。数值过高可能造成卡顿。 |

<a id="g09-09"></a>

### 采集物种植间距

`[Farming.Planting.Pickables]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 阻止采集物重叠<br>`PreventOverlappingPlacements` | 开启 | 开关 | 服务器 | 放置浆果丛、蘑菇等可采集物时检查碰撞。 |
| 默认间距（米）<br>`DefaultGridSpacing` | `1` | 0.01～100 | 服务器 | 未单独指定间距的可采集物采用此值。 |
| 蒲公英间距（米）<br>`PickableDandelionGridSpacing` | `0.75` | 0.01～100 | 服务器 | 网格种植蒲公英时的间距。 |
| 蕨菜间距（米）<br>`PickableFiddleheadGridSpacing` | `1` | 0.01～100 | 服务器 | 网格种植蕨菜时的间距。 |
| 红蘑菇间距（米）<br>`PickableMushroomGridSpacing` | `0.5` | 0.01～100 | 服务器 | 网格种植红蘑菇时的间距。 |
| 蓝蘑菇间距（米）<br>`PickableMushroomBlueGridSpacing` | `0.5` | 0.01～100 | 服务器 | 网格种植蓝蘑菇时的间距。 |
| 黄蘑菇间距（米）<br>`PickableMushroomYellowGridSpacing` | `0.5` | 0.01～100 | 服务器 | 网格种植黄蘑菇时的间距。 |
| 烟雾菇间距（米）<br>`PickableSmokePuffGridSpacing` | `1` | 0.01～100 | 服务器 | 网格种植烟雾菇时的间距。 |
| 蓟草间距（米）<br>`PickableThistleGridSpacing` | `0.75` | 0.01～100 | 服务器 | 网格种植蓟草时的间距。 |
| 蓝莓丛间距（米）<br>`BlueberryBushGridSpacing` | `1.5` | 0.01～100 | 服务器 | 网格种植蓝莓丛时的间距。 |
| 树莓丛间距（米）<br>`RaspberryBushGridSpacing` | `1.5` | 0.01～100 | 服务器 | 网格种植树莓丛时的间距。 |
| 云莓丛间距（米）<br>`CloudberryBushGridSpacing` | `1` | 0.01～100 | 服务器 | 网格种植云莓丛时的间距。 |
| 越橘丛间距（米）<br>`LingonberryBushGridSpacing` | `1.5` | 0.01～100 | 服务器 | 网格种植越橘丛时的间距。 |
| 其他采集物间距<br>`AdditionalSpacing` | 空文本 | 文本 | 服务器 | 为其他模组的采集物设置间距（米）。使用预制体名和半角逗号，例如 ModBerry=1.5,ModHerb=0.5。 |

<a id="g09-10"></a>

### 种植界面

`[Farming.Planting.UI]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 显示批量消耗<br>`ShowCost` | 开启 | 开关 | 本机 | 在建造材料栏中显示种植数量或材料总数。 |
| 消耗显示内容<br>`CostDisplayStyle` | 总数 `TotalCount` | 总数 `TotalCount`<br>完整消耗 `FullCost` | 本机 | TotalCount 显示种植数量，FullCost 显示整片种植的材料总数。 |
| 消耗显示位置<br>`CostDisplayLocation` | 右侧 `RightSide` | 左侧 `LeftSide`<br>右侧 `RightSide` | 本机 | LeftSide 将批量信息显示在原数值左侧，RightSide 显示在右侧。 |
| 显示种植按键提示<br>`ShowHUDKeyHints` | 开启 | 开关 | 本机 | 使用耕耘机时在建造界面显示网格调整键。 |
| 显示范围采收提示<br>`ShowHoverKeyHints` | 开启 | 开关 | 本机 | 在作物与蜂箱的悬停文字中显示采收按键。 |
| 显示补种提示<br>`ShowHoverReplantHint` | 开启 | 开关 | 本机 | 在作物的悬停文字中显示将要补种的植物名称。 |
| 种植过程中保留预览<br>`ShowGhostsDuringPlacement` | 开启 | 开关 | 本机 | 分帧种植时以灰色显示尚未种下的植物。 |
| 显示网格方向<br>`ShowGridDirections` | 开启 | 开关 | 本机 | 显示行与列的方向指示线。 |
| 显示吸附方向<br>`ShowSnapDirection` | 开启 | 开关 | 本机 | 显示从首株到吸附点之间的连线。 |
| 突出显示首株<br>`HighlightRootGhost` | 开启 | 开关 | 本机 | 批量种植时高亮网格起点。 |

<a id="g09-11"></a>

### 网格指示颜色

`[Farming.Planting.UI]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 首株高亮颜色<br>`RootGhostHighlightColor` | `#00FF00FF` | 颜色 RGBA | 本机 | 首株预览有效时的高亮颜色。 |
| 行起点颜色<br>`RowStartColor` | `#0000FFFF` | 颜色 RGBA | 本机 | 行方向指示线起始处的颜色。 |
| 行终点颜色<br>`RowEndColor` | `#00FFFFFF` | 颜色 RGBA | 本机 | 行方向指示线末端的颜色。 |
| 列起点颜色<br>`ColumnStartColor` | `#00FF00FF` | 颜色 RGBA | 本机 | 列方向指示线起始处的颜色。 |
| 列终点颜色<br>`ColumnEndColor` | `#FFEB04FF` | 颜色 RGBA | 本机 | 列方向指示线末端的颜色。 |
| 吸附起点颜色<br>`SnapStartColor` | `#FF0000FF` | 颜色 RGBA | 本机 | 吸附指示线起始处的颜色。 |
| 吸附终点颜色<br>`SnapEndColor` | `#FF00FFFF` | 颜色 RGBA | 本机 | 吸附指示线末端的颜色。 |

<a id="g09-12"></a>

### 种植与收获

`[Farming]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 作物可在任何生物群系生长<br>`CropsAnyBiome` | 关闭 | 开关 | 服务器 | 种子和树苗在原本的生物群系之外也能生长。原版中，种在草地的大麦或亚麻在该长成时会消失。耕地、阳光、空间以及山地和灰烬之地的寒冷与炎热条件仍然有效。 |
| 重新生长时间<br>`PickableRegrowPercent` | `100` | 10～300 | 服务器 | 浆果、蘑菇、花等被采摘后重新长出所需的时间（%）。100 为原版，50 为一半，200 为两倍。对野生的和种下的都有效。 |
| 显示重新生长剩余时间<br>`ShowRegrowTime` | 关闭 | 开关 | 本机 | 关闭「采集物再生计时」时仍为已采集的资源显示简略倒计时。 |

<a id="g09-13"></a>

### 采矿、伐木与钓鱼

`[Gathering.Mining]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 矿脉一次挖完（矿石）<br>`VeinMineOre` | 关闭 | 开关 | 服务器 | 用镐子打碎矿脉的一块时，其余部分也会一起碎掉。适用于会掉落矿石或废料的东西，例如铜矿和银矿、泥堆和陨石。你的镐子必须能开采该矿脉。锡矿和黑曜石本来就是一整块，所以不变。多人游戏中只需要挖矿的玩家安装此模组。 |
| 一次挖完（岩石等其他）<br>`VeinMineStone` | 关闭 | 开关 | 服务器 | 用镐子打碎大岩石的一块时，其余部分也会一起碎掉。适用于不掉落矿石的东西，例如石头、黑色大理石、冰和利维坦藤壶。小石头本来就是一整块，所以不变。多人游戏中只需要挖矿的玩家安装此模组。 |
| 砍倒的树自动劈成木材<br>`TreeFellLogs` | 关闭 | 开关 | 服务器 | 用斧头砍倒树后，倒下的原木会自动一直劈开，直到全部变成木材。像橡树这样会分裂多次的原木也一样。掉落的木材数量和所需斧头等级与原版相同，其他站着的树不受影响。多人游戏中只需砍树的玩家安装此模组。 |

`[Gathering.Fishing]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 收线速度（%）<br>`FishingReelSpeed` | `100` | 100～500 | 服务器 | 调整钓鱼时的收线速度，100 为原版。 |
| 立即钓起<br>`FishingInstant` | 关闭 | 开关 | 服务器 | 鱼一咬钩就立即挂上，一挂上就立即钓起。无需收线，也不消耗耐力。 |

<a id="g09-14"></a>

### 驯服与宠物

`[Taming.Pets]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 所有驯服动物都能跟随<br>`CommandAllTamed` | 关闭 | 开关 | 服务器 | 不只是狼，对任何驯服动物按 E 都能在跟随和待命之间切换。包括野猪、洛克斯、驼鹿、母鸡、阿斯克斯文以及其他模组的驯服动物。这会取代抚摸。召唤物保持原版。 |
| 驯服耗时（%）<br>`TamingTime` | `100` | 5～100 | 服务器 | 100 为原版，50 表示只需一半时间。 |
| 对建筑的伤害<br>`TamedBuildDamage` | `100` | 0～100 | 服务器 | 驯服的动物和召唤物对建筑造成的伤害（%）。0 表示没有伤害。牦牛只要跑着撞上墙就会削减耐久。多人游戏中，需要建筑的所有者装有此模组才会生效。 |
| 显示动物和蛋的计时<br>`ShowTameInfo` | 关闭 | 开关 | 本机 | 看向已驯服或正在驯服的动物时，显示它还能饱腹多久、还需多久驯服，以及幼崽还需多久长大。温暖的蛋会显示还需多久孵化。 |

<a id="g09-15"></a>

### 社区修复 · 修复选项

`[World.Patches.Fixes]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 原版：限制物件上的积雪高度<br>`BaseGameSnowCapOnObjects` | 开启 | 开关 | 本机 | 让蜂箱、冶炼炉等物件上的雪最多达到“积雪高度上限”，避免形成雪柱。建筑部件及极北深境由其他积雪设置决定。只影响外观。 |
| 原版：隐藏卡在空中的鱼<br>`BaseGameHideFishStuckInTheAir` | 开启 | 开关 | 本机 | 隐藏归其他客户端所有、超过 3 秒未移动且明显悬空的鱼，直到它动起来。自己的鱼、正在移动或跳跃的鱼、落在岸边或甲板上的鱼始终显示。 |
| 原版：隐藏卡在水面上方的海洋生物<br>`BaseGameHideSeaCreaturesStuckAboveTheWater` | 开启 | 开关 | 本机 | 隐藏归其他客户端所有、超过 3 秒未移动且明显高于正常游动深度的海洋生物，直到它动起来。自己的或正常移动的生物不受影响。 |
| 地图：将其他玩家标记置顶<br>`MapOtherPlayersOnTop` | 开启 | 开关 | 本机 | 让玩家标记显示在普通图钉上方。选择传送门时优先显示传送门。 |
| 生物等级与战利品控制：仅在显示等级范围圈时复制地图<br>`CreatureLevelLootControlCopyTheMapOnlyWhenItsLevelCirclesAreShown` | 开启 | 开关 | 本机 | 延迟复制地图、森林遮罩和高度数据，直到需要绘制等级圈。 |
| 生物等级与战利品控制：重进世界时复用原始物品数据<br>`CreatureLevelLootControlItemDataAddedOnceAfterARelog` | 开启 | 开关 | 服务器 | 重进世界时跳过已经保留原始属性记录的物品，避免重复添加组件。 |
| 原版：距离检查减少临时内存分配<br>`BaseGameDistanceCheckWithoutGarbage` | 开启 | 开关 | 服务器 | 去掉每次玩家距离检查都会创建的临时数组。距离判断结果和所有权检查不变。 |
| 原版：接近寻路连接上限时提前回收闲置区块<br>`BaseGameFreeUnusedPathFindingTilesSoonerNearTheLinkLimit` | 开启 | 开关 | 服务器 | 寻路连接达到 45,000 条时，将闲置区块回收等待时间缩短到 10 秒。低于 40,000 条时恢复常规规则。 |
| 原版：降低静止物体的地面检查频率<br>`BaseGameThrottleStaticObjectGroundChecks` | 开启 | 开关 | 服务器 | 对已静置于地面的物体降低检查频率，间隔由“静止物体地面检查间隔（秒）”控制。 |
| 原版：避免站在冰面不动时反复写日志<br>`BaseGameNoLogFloodWhenStandingStillOnIce` | 开启 | 开关 | 服务器 | 滑动速度为零时保持角色朝向，避免重复输出日志。 |
| 原版：避免不可驯服生物触发繁殖错误<br>`BaseGameNoBreedingErrorForCreaturesThatCannotBeTamed` | 开启 | 开关 | 服务器 | 跳过不可驯服生物的繁殖检查，避免反复报错。只有驯服后的个体才能繁殖的规则照常生效。 |
| 原版：降低漂浮物的同步频率<br>`BaseGameFloatingObjectsSentLessOften` | 开启 | 开关 | 服务器 | 漂浮物归本机所有时，忽略位置与速度的微小变化，保留停止移动时的速度更新。 |
| 原版：降低生物移动和转向速度的同步频率<br>`BaseGameCreatureWalkAndTurnSpeedsSentLessOften` | 开启 | 开关 | 服务器 | 速度变化达到 0.1 时才把行走、侧移及转向速度发给服务器。接近零的速度按零发送，玩家及自己看到的动画不受影响。 |
| 原版：保存世界时只复制有变更的对象<br>`BaseGameWorldSaveWithoutTheFullCopy` | 开启 | 开关 | 服务器 | 分批复制世界对象字段，减少保存时的临时分配。遇到其他模组也修改此步骤时使用原版流程。 |
| 原版：异步处理定时角色存档的地图<br>`BaseGameCharacterSaveWithoutTheMapFreeze` | 开启 | 开关 | 本机 | 按字节展开地图探索数据，减少保存角色时的主线程工作量。图钉和压缩仍由游戏处理。 |
| 植被：新区域去除同一位置的重复植株<br>`VegetationNoStackedCopiesInNewAreas` | 开启 | 开关 | 服务器 | 群生植被缺少分散距离时，只在同一位置生成一株。旧区域保持不变。 |
| HearthBelow：复用挖掘预览的地形拟合<br>`HearthBelowReuseDigPreviewFit` | 开启 | 开关 | 本机 | 瞄准位置不变时短暂复用挖掘预览圆环，减少反复检测地形的次数。 |
| 世界：保留暂时缺失的模组数据<br>`WorldKeepDataOfMissingMods` | 开启 | 开关 | 服务器 | 加载世界时为无法解析的地点保留原记录。服务器创建场景时跳过暂时找不到预制体的持久对象。更改后重新加载世界。 |
| Server Devcommands：复用权限分组名称<br>`ServerDevcommandsReusePermissionSectionName` | 开启 | 开关 | 服务器 | 权限分组名称只转换一次小写，后续权限检查复用该字符串。 |
| Jotunn：复用手柄按键名称<br>`JotunnReuseGamepadButtonNames` | 开启 | 开关 | 本机 | 每种手柄按键只构建一次带 Joy! 前缀的名称，避免反复分配字符串。 |
| 生物等级与战利品控制：降低小地图等级文本刷新频率<br>`CreatureLevelLootControlMinimapLevelTextAFewTimesPerSecond` | 开启 | 开关 | 本机 | 避免每帧重建小地图的区域等级文本。刷新间隔由“小地图等级刷新间隔（秒）”控制。 |
| 生物等级与战利品控制：降低服务器时间查询频率<br>`CreatureLevelLootControlAskTheServerForTheTimeLessOften` | 开启 | 开关 | 服务器 | 连接同一服务器时，限制该模组每 10 秒最多发起一次时间查询。 |
| HearthBelow：跳过空闲地形区域排序<br>`HearthBelowSkipIdleZoneSorting` | 开启 | 开关 | 服务器 | 没有待处理的地形区域时跳过排序，保留远景和可见性更新。 |
| 模组资源包：保留快速加载副本<br>`ModAssetBundlesKeepAFastLoadingCopy` | 开启 | 开关 | 本机 | 为同步加载的兼容资源包（至少 2 MiB）建立压缩缓存。首次加载需计算摘要和写盘，每个引擎版本最多使用 2 GiB。重启后生效。 |
| 原版：每张语言表只读取一次<br>`BaseGameReadTheTranslationTableOnce` | 开启 | 开关 | 本机 | 按文本资源和语言缓存解析结果，切换语言时重新解析。加载词条时保留其他模组的翻译处理。 |
| 原版：并行生成生物群系地图<br>`BaseGameBiomeMapOnAllCPUCores` | 开启 | 开关 | 服务器 | 游戏需要生成群系图时，使用最多 8 个工作线程。发现其他模组改写生成流程或并行计算失败时沿用原版。不会重建已有地图。 |

<a id="g09-16"></a>

### 社区修复 · 积雪

`[World.Patches.Snow]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 同时限制极北深境的积雪<br>`CapDeepNorthToo` | 关闭 | 开关 | 本机 | 关闭时极北深境照常显示，只限制其他群系的积雪。开启时各处均应用上限。 |
| 积雪高度上限（%）<br>`SnowCapPercent` | `10` | 0～100 | 本机 | 受上限约束的部件最多保留原版完整积雪高度的指定百分比。100 表示不限制，0 表示不显示积雪。只影响显示，部件存储的积雪数据不变。 |
| 积雪限制范围<br>`CapAppliesTo` | 物件 `Objects` | 物件 `Objects`<br>仅指定部件 `ListedPieces`<br>所有部件 `AllPieces` | 本机 | “物件”包括制作站、家具、箱子、资源堆以及额外列出的部件，墙、地板、屋顶等维持原样。“仅指定部件”只处理列表，“所有部件”处理全部部件。 |
| 额外限制积雪的部件<br>`CappedPieces` | 空文本 | 文本 | 本机 | 以逗号分隔的预制体名称。选择“仅指定部件”时，仅限制这一列表中的部件。 |

<a id="g09-17"></a>

### 社区修复 · 原版

`[World.Patches.BaseGame]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 静止物体地面检查间隔（秒）<br>`StaticObjectGroundCheckInterval` | `2` | 0～10 | 服务器 | 静置物体按设定间隔错开地面检查，实际间隔为设置值的 75% 到 125%。挖空下方后物体可能延迟下落。设为 0 使用原版间隔。 |
| 漂浮物同步移动阈值（厘米）<br>`FloatingObjectSyncStepCm` | `5` | 0～50 | 服务器 | 设置自己拥有的漂浮箱子、圆木和掉落物离上次同步位置至少移动多远才再次同步。0 表示沿用原版每次变动即同步。 |

<a id="g09-18"></a>

### 社区修复 · 生物等级与战利品控制

`[World.Patches.CreatureLevelLootControl]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 小地图等级刷新间隔（秒）<br>`MinimapLevelRefreshSeconds` | `0.25` | 0～2 | 本机 | 设置小地图区域等级文本的刷新间隔。0 表示沿用模组的每帧刷新。 |

<a id="g09-19"></a>

### 社区修复 · 性能修复

`[World.Patches.Fixes.Performance]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 异步烘焙地形碰撞<br>`AsyncTerrainCollisionBaking` | 开启 | 开关 | 服务器 | 在准备近景地形顶点颜色时后台烘焙碰撞网格。启用多核地形顶点颜色后生效，碰撞在原版时点就绪。 |
| 多核地形顶点颜色<br>`ParallelTerrainVertexColors` | 开启 | 开关 | 服务器 | 按行计算地形顶点颜色并复用纹理坐标。保留原有分辨率、生物群系混合、法线和切线。 |
| 多线程加载世界<br>`ParallelWorldLoading` | 开启 | 开关 | 服务器 | 加载世界时并行计算对象所在区域，并预读较大的本地区块文件。保留原有对象和连接顺序，下次加载世界生效。 |
| 复用植被采样统计<br>`ReuseVegetationSamples` | 开启 | 开关 | 服务器 | 在同一次植被生成中按顺序累计样本并复用空地边界。保留采样点、生成顺序和随机调用。 |
| 复用 ZDO 读取<br>`ReuseZDOReads` | 开启 | 开关 | 服务器 | 读取世界对象数据时减少重复查表。在一次装备外观刷新中复用整数表，仍按原顺序读取各字段。 |
| 复用活动区域边界<br>`ReuseActiveAreaBounds` | 开启 | 开关 | 服务器 | 在一次网络对象所有权检查中复用当前区域的中心和边界。保留原有模拟距离、玩家位置判断和所有权转移规则。 |
| 复用迷雾位置<br>`ReuseMistPositions` | 开启 | 开关 | 服务器 | 在同一批迷雾粒子中复用雾区和驱雾范围的位置数据。粒子数量、大小、可见范围和随机顺序保持不变。 |
| 区域卸载索引<br>`IndexZoneOccupancy` | 开启 | 开关 | 服务器 | 同一轮卸载检查按场景对象的实际位置判断哪些区域仍有对象，保留原有卸载顺序和等待时间。 |
| 地点区域索引<br>`IndexLocationZones` | 开启 | 开关 | 服务器 | 同一帧内按区域查找静态地点，移动地点实时检查。同一区域存在多个地点时仍按原顺序选择。 |
| 复用 ZDO 字段表<br>`ReuseZDOFieldTable` | 开启 | 开关 | 服务器 | 写入已有世界对象字段时减少重复查表。字段变更判断和网络同步规则保持不变。 |
| 动态共享预算上限（毫秒）<br>`AdaptiveWorkCeiling` | `4` | 0～10 | 服务器 | 由服务器设置上限。各端根据实际帧间隔分配时间给可推迟的加载、卸载和显示任务。长帧后减少工作量，稳定后逐步恢复。0 仅保留各模块原有预算。 |
| 预筛生物感知范围<br>`FilterDistantAICandidates` | 开启 | 开关 | 服务器 | 对同时超出视听范围的目标跳过多余检测。保留原版感知频率，遇到不兼容的感知修改时沿用原流程。 |
| 对象卸载时间预算（毫秒）<br>`ObjectUnloadTimeBudget` | `2` | 0～50 | 服务器 | 限制每轮提交对象卸载的耗时，剩余对象下轮重新检查。引擎实际释放可能发生在稍后。0 关闭耗时限制。 |
| 合并寻路区块刷新<br>`MergePathTileUpdates` | 开启 | 开关 | 服务器 | 合并重叠的寻路区块刷新，并在同帧、同一模拟时刻复用已触碰的区块。保留原有寻路频率。 |
| 按需计算碰撞高度<br>`SelectCollisionHeight` | 开启 | 开关 | 服务器 | 保留原有射线范围和碰撞筛选，仅计算所需的命中高度。 |
| 减少建筑支撑点比较<br>`PruneSupportPairs` | 开启 | 开关 | 服务器 | 跳过无法提高支撑值的组合，保留原有角度和材料判定。 |
| 多核地形采样<br>`ParallelTerrainSampling` | 开启 | 开关 | 服务器 | 分行并行计算地形高度和颜色，保留原有的地形精度。线程忙碌或检测到冲突时使用原有流程。 |
| 多核世界存档快照<br>`ParallelSaveSnapshot` | 开启 | 开关 | 服务器 | 启用按变更保存世界时，对大型存档并行复制不同类型的字段。完成后按原顺序保存。 |
| 复用场景区域查询<br>`ReuseSceneSectors` | 开启 | 开关 | 服务器 | 复用未变化区域的对象列表。保留原有的创建和卸载规则。 |
| 复用生物生成查询<br>`ReuseSpawnQueries` | 开启 | 开关 | 服务器 | 在同一轮生成检查内复用区域对象和生物数量。 |
| 合并建筑支撑回调<br>`GroupSupportCallbacks` | 开启 | 开关 | 服务器 | 同一地形上的建筑共享支撑刷新通知。切换后新加载的建筑生效。 |
| 索引配方和状态效果<br>`IndexObjectDB` | 开启 | 开关 | 服务器 | 加速游戏和其他模组通过物品数据库发起的查询。列表变动时重建索引，未命中时使用游戏原有查找方式。 |
| 修复传送门目的地发送延迟<br>`FixPortalDestinationSendDelay` | 开启 | 开关 | 服务器 | 传送等操作使位置一次跨越至少两个区块时，提前通过游戏原有机制向服务器报告位置。 |
| 修复服务器每小时卡顿<br>`FixHourlyServerFreeze` | 开启 | 开关 | 服务器 | 专服有玩家在线时延后每小时的资源清理。空服两分钟后或达到最长等待时间时执行。 |
| 资源卸载最长延迟<br>`AssetUnloadMaxDelay` | `12` | 0～168 | 服务器 | 每小时资源清理最多可等待服务器清空的小时数。超过该时间便照常清理。0 表示一直等到没有玩家在线。 |
| 对象卸载帧预算<br>`ObjectUnloadFrameBudget` | `250` | 0～20000 | 服务器 | 每轮提交给引擎销毁的对象数量上限。0 关闭数量限制，时间预算仍可单独生效。 |
| 排队地形重建预算<br>`QueuedTerrainRebuildBudget` | `1` | 0～16 | 服务器 | 每帧处理的排队地形块数。玩家附近、强制刷新和已等四帧的地形块直接处理。0 沿用原流程。 |
| 场景对象创建数量上限<br>`SceneCreationLimit` | `12` | 0～100 | 服务器 | 每轮近景和远景共用的创建数量上限。近处和优先对象可超出此值，仍受原版上限约束。0 关闭额外数量限制。 |
| 场景对象创建预算<br>`SceneCreationBudget` | `4` | 0～50 | 服务器 | 近景和远景每轮共用的毫秒数。超时后在完成普通对象时暂停，保留近处和优先对象的原版顺序。客户端加载和传送期间不限时。0 关闭时间限制。 |
| 集中生成预算除数<br>`SpawnBurstDivisor` | `100` | 10～2000 | 服务器 | 每帧对象生成预算等于积压数量除以此值。原版为 100。调大会让建筑密集区域每帧生成更少的对象，减轻卡顿，但对象出现更慢。 |
| 草地重建预算<br>`GrassRebuildBudget` | `8` | 1～64 | 本机 | 完全重建时每帧最多重生成多少片草地。数值越高越快完成，但卡顿越明显。64 基本与原版相同。 |
| 远景地形重建预算<br>`DistantTerrainRebuildBudget` | `3` | 1～9 | 本机 | 每帧最多重建的远景地形块数。达到显示任务预算后，剩余地形块留到下一帧。 |
| 对象卸载扫描间隔<br>`ObjectUnloadSweepInterval` | `100` | 0～1000 | 服务器 | 两次对象卸载扫描之间的毫秒数。0 为原版，每次都扫描。调高可降低对象密集区域的开销，但离开范围的对象会多保留一会儿。 |
| 区块生成帧预算<br>`ZoneGenerationFrameBudget` | `30` | 10～100 | 服务器 | 后台区块生成遇到帧耗时超过此毫秒数时等待一次更新，生成本身超时也会触发冷却。调低可更分散生成开销。 |
| 区块生成冷却次数<br>`ZoneGenerationCooldownTicks` | `2` | 0～10 | 服务器 | 一次昂贵的后台区块生成后，等待几个 100 毫秒的更新周期再进行下次生成。0 关闭冷却，只按帧压力调节。 |
| 地点生成预算<br>`LocationSpawnBudget` | `4` | 0～50 | 服务器 | 首次布置和地点外观每帧共用的毫秒数。提前异步加载大型地点的资源，并在原版允许重试时推迟外观生成。单次布置可能超时。0 关闭地点预算和预加载。 |

<a id="g09-20"></a>

### 社区修复 · 客户端设置

`[World.Patches.ClientConfig]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 显示任务预算（毫秒）<br>`DisplayWorkBudget` | `2` | 0.25～10 | 本机 | 建筑合批、地形接缝和远景地形重建共享每帧的显示时间。同帧内已计入预算的地点生成、场景创建和洞穴网格耗时会减少可用时间。已开始的单项任务会完成，排队任务保留最低执行机会。 |
| 合批渲染建筑<br>`BuildingRenderBatching` | 开启 | 开关 | 本机 | 按 16 米区域合并相同材质的静态建筑。高亮、移动和损坏时恢复原物件渲染，保留碰撞和交互。 |
| 火光闪烁更新距离<br>`LightFlickerDistance` | `45` | 10～200 | 本机 | 超过该距离后停止更新火光闪烁，单位为米。光源始终会在游戏本身的停用范围内更新，普通光源 40 米、火把 80 米、火源 100 米。 |

<a id="g09-21"></a>

### 社区修复 · 地形修复

`[World.Patches.Fixes.Terrain]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 修复地形高度接缝<br>`FixTerrainHeightSeams` | 开启 | 开关 | 本机 | 高度差在 25 厘米以内时对齐显示网格，较大落差用竖直面遮挡裂缝。保留碰撞和存档高度。 |
| 修复地面涂绘接缝<br>`FixTerrainPaintSeams` | 开启 | 开关 | 本机 | 在显示用的纹理副本上衔接铺路和耕地等涂层，保留地面原有属性。 |
| 修复地形光照接缝<br>`FixTerrainSeams` | 开启 | 开关 | 本机 | 让相邻地块的法线和切线一致，减轻边缘明暗分界。 |
| 修复泥泞沼泽与北境平原的海岸接缝<br>`FixSwampPlainsShoreSeams` | 开启 | 开关 | 本机 | 在泥泞沼泽与北境平原之间加入过渡地面，避免岸边出现错误的群系材质。 |
| 修复北境平原边缘反光<br>`FixPlainsBorderShine` | 开启 | 开关 | 本机 | 在黑暗林山和北境平原交界处加入草地过渡，减轻边界反光。 |
| 泥泞沼泽与北境平原过渡锐度<br>`SwampPlainsBlendSharpness` | `3` | 1～8 | 本机 | 数值越大，泥泞沼泽与北境平原之间的过渡越窄。 |
| 黑暗林山与北境平原过渡锐度<br>`BlackForestPlainsBlendSharpness` | `3` | 1～8 | 本机 | 数值越大，黑暗林山与北境平原之间的过渡越窄。 |
| 泥泞沼泽与北境平原的过渡地面<br>`SwampPlainsBridgeGround` | 黑暗林山 `BlackForest` | 黑暗林山 `BlackForest`<br>灰烬之地 `Ashlands` | 本机 | 选择泥泞沼泽与北境平原之间过渡带的地表外观，只影响显示。 |
| 修复地面涂绘遮罩索引<br>`FixTerrainPaintMaskIndexing` | 开启 | 开关 | 服务器 | （客户端）让 optterrain 命令在实际位置读写地面涂绘，避免图案发生斜向偏移，或在区块共用边缘留下空隙。 |
| 修复地形处理器初始化时序<br>`FixTerrainCompilerInitRace` | 开启 | 开关 | 服务器 | （客户端与服务端）恢复先于区块高度图加载的地形处理器。原先会每帧报错并忽略该区块的所有地形改动。 |

<a id="g09-22"></a>

### 社区修复 · 游戏错误修复

`[World.Patches.Fixes.Correctness]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 修复负耐力<br>`FixNegativeStamina` | 开启 | 开关 | 服务器 | （客户端）阻止其他 MOD 的错误耐力修改造成负数或永久卡住，并修复已处于该异常状态的角色。 |
| 修复物品图标崩溃<br>`FixItemIconCrash` | 开启 | 开关 | 本机 | （客户端）当存档保存的图标样式已不存在时绘制首个可用图标，避免游戏更新或移除物品 MOD 后物品栏和制作界面崩溃。 |
| 修复物品数据库的非物品条目<br>`FixNonItemObjectDBEntries` | 开启 | 开关 | 服务器 | （客户端与服务端）下次载入世界起，从游戏物品列表中过滤非物品预制体，防止它们让假定所有条目都是物品的 MOD 出错。 |
| 修复配方消耗计算崩溃<br>`FixRecipeAmountCrash` | 开启 | 开关 | 服务器 | 查看任选一种材料的配方时，即使背包中没有对应材料，也能正常显示数量。 |
| 修复配方发现<br>`FixRecipeDiscovery` | 开启 | 开关 | 服务器 | （客户端）认识制作材料后便可解锁配方，即使玩家此时正站在制作站前。 |
| 修复刷怪器缺失预制体<br>`FixSpawnerNullPrefabs` | 开启 | 开关 | 服务器 | （客户端与服务端）加载时从刷怪表中移除缺失的生物，使游戏更新或卸载生物 MOD 后留下的无效条目不再让刷怪器失效。 |
| 驯服后清除巡逻点<br>`ClearPatrolPointOnTaming` | 开启 | 开关 | 服务器 | （客户端与服务端）让新驯服的生物待在安置位置，不再返回最早的生成地点。 |
| 修复盔甲架姿势<br>`FixArmorStandPoses` | 开启 | 开关 | 服务器 | （客户端）让盔甲架选定的姿势在重登后仍然保持，并同步显示给其他玩家。 |
| 修复旧盔甲架栏位<br>`FixOldArmorStandSlots` | 开启 | 开关 | 服务器 | （客户端与服务端）恢复极北深境更新前的旧存档盔甲架上的盾牌、披风和饰品栏位。这些栏位曾因世界升级而无法读取。 |
| 修复布料防风遮蔽报错<br>`FixClothWindShelterErrors` | 开启 | 开关 | 本机 | 缺少布料组件时跳过相应的挡风处理，避免创建物件时重复报错。 |
| 修复死亡时的解锁提示报错<br>`FixUnlockMessageErrorOnDeath` | 开启 | 开关 | 本机 | （客户端）阻止新配方或物品提示尚未播放完时于复活期间逐帧报错，并在复活后显示提示摘要。 |
| 修复储物格对齐<br>`FixContainerGridAlignment` | 开启 | 开关 | 本机 | （客户端）打开另一类箱子时重设储物格布局，避免查看大箱子后打开普通箱子时出现错位。 |
| 修复低帧率下睡眠跳时过慢<br>`FixSlowSleepSkip` | 开启 | 开关 | 服务器 | （服务端）服务器或房主低于 50 帧时，睡眠跳到早晨仍只用通常的约 12 秒，不再耗时数倍。 |
| 修复访客改动未保存<br>`FixUnsavedClientChanges` | 开启 | 开关 | 服务器 | （服务端）将联机访客建造、存放物品等改动标记为需要写入，确保下一次世界保存能够记录。 |
| 修复存档中的旋转角<br>`RepairSavedRotations` | 关闭 | 开关 | 服务器 | 仅在加载世界时将偏差恰好为半度的建筑转回原版角度。可能影响精细旋转放置的建筑，默认关闭。启用前备份世界。 |
| 允许加载含重复 ZDO 的存档<br>`TolerateDuplicateZDOsOnLoad` | 开启 | 开关 | 服务器 | 加载世界时遇到重复对象编号，保留后读取的记录。更改后在下次加载世界时生效。 |
| 修复防叮特调<br>`FixAntiStingConcoction` | 开启 | 开关 | 服务器 | （客户端与服务端）让杀人蜂避开喝过防叮特调的玩家，不受其 AI 由谁运行影响。喝药的玩家和运行杀人蜂 AI 的玩家都需安装本 MOD。 |
| 修复爱之药刷怪<br>`FixLovePotionSpawns` | 开启 | 开关 | 服务器 | 附近有玩家使用爱之药时，根据药效调整对应生物本次生成的概率、数量和等级。 |
| 修复卡尔的化身阶段<br>`FixKallAspectPhase` | 开启 | 开关 | 服务器 | （客户端与服务端）阻止卡尔的化身互相伤害。击败各化身会等量扣除卡尔的生命值。全部击败或一分钟内无化身在场时进入最后阶段。 |
| 修复地形未加载时的水深<br>`FixUnbuiltWaterDepth` | 开启 | 开关 | 本机 | （客户端）当其他 MOD 尚未生成地形时，先加载的水区块会在地形就绪后重新读取水深，避免水深一直被视为平坦。 |
| 修复床铺重生点丢失<br>`FixLostBedSpawnPoint` | 开启 | 开关 | 服务器 | 联机时若床所在的区域数据尚未到达，最多等待 30 秒再清除重生点。 |
| 修复地图自动关闭<br>`FixMapAutoClose` | 开启 | 开关 | 本机 | （客户端）服务器任何地方唤醒或击败 Boss 时，地图只会为 Boss 附近的玩家关闭。 |
| 关闭地图的 Boss 范围<br>`MapAutoCloseBossRange` | `100` | 0～1000 | 本机 | 世界标记变化时，自动关闭地图所允许的玩家与 Boss 最大距离，单位为米。默认与 Boss 生命值条的显示距离相同，设为 0 会禁用自动关闭。 |
| 修复范围伤害日志刷屏<br>`FixAreaDamageLogSpam` | 开启 | 开关 | 服务器 | （客户端与服务端）防止没有接触伤害的范围物体（如摆在物品架上的河豚）为每个接触的对象刷出警告。 |
| 修复设置窗口断线报错<br>`FixSettingsWindowDisconnect` | 开启 | 开关 | 本机 | （客户端）断线或被踢导致设置窗口销毁时移除图形设置回调，防止之后更改画面设置报错。 |
| 修复投射物旋转日志刷屏<br>`FixProjectileRotationSpam` | 开启 | 开关 | 服务器 | 停在原地的投射物不再用零向量计算朝向，避免重复报错。 |
| 修复对象卸载异常<br>`FixObjectUnloadCrash` | 开启 | 开关 | 服务器 | （客户端与服务端）存在孤立场景条目时，保持其他对象正常卸载，避免原版逐帧报错并永久停止卸载。 |
| 修复建造页签按键<br>`FixBuildMenuTabKeys` | 开启 | 开关 | 本机 | （客户端）关闭建造菜单时即使搜索框还在焦点中，再次打开也能用 Q 和 E 切换页签。 |

<a id="g09-23"></a>

### 社区修复 · 服务器内存修复

`[World.Patches.Fixes.ServerMemory]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 淘汰已销毁的 ZDO 记录<br>`EvictDeadZDORecords` | 关闭 | 开关 | 服务器 | （服务端）让服务器在数分钟后清除已销毁对象的记录，而不是保留到世界重载。 |
| 已销毁 ZDO 的保留秒数<br>`DeadZDORetainSeconds` | `600` | 60～3600 | 服务器 | 服务器保留已销毁对象记录的秒数，用于阻止玩家回传的过期副本使其复活。如出现已销毁对象重现，请调高此值。 |

<a id="g09-24"></a>

### 网络 · 常规

`[Network.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用网络优化<br>`Enabled` | 开启 | 开关 | 服务器 | 控制世界对象调度、Steam 连接参数和公开地图标记。关闭后使用原版参数。 |
| 启用增强模式<br>`EnableNetworkingImprovements` | 开启 | 开关 | 服务器 | 关闭后仅提高 Steam 发送速率上限。要恢复原版上限，请关闭网络优化。 |

<a id="g09-25"></a>

### 网络 · 世界对象发送

`[Network.ZDOSending]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 自适应轮流发送<br>`AdaptiveZDOScheduler` | 开启 | 开关 | 服务器 | 按连接数和帧耗时轮流发送世界对象更新。每次更新对同一连接最多处理一次。 |
| 发送间隔<br>`SendInterval` | `0.05` | 0.01～0.2 | 服务器 | 一轮发送的基准间隔（秒）。人数少时频率最高增加 50%。缩短间隔会增加处理器负载和上行流量。 |
| 每帧最多处理的连接数<br>`MaxPeersPerFrame` | `0` | 0～128 | 服务器 | 限制单帧发送工作量。0 表示仅使用自适应预算。数值过低会增加等待时间。 |
| 增大发送批次<br>`IncreaseBatchSize` | 开启 | 开关 | 服务器 | 使用下方的队列限制。关闭时使用原版的 10240 字节。 |
| 发送批次大小<br>`BatchSize` | `20480` | 10240～262144 | 服务器 | 每个连接的世界对象发送预算（字节），包括已经排队的数据。过高可能增加延迟。 |
| 按角色实时位置选择对象<br>`RefreshPeerInterestPosition` | 开启 | 开关 | 服务器 | 服务器根据归属已核实的玩家角色位置选择附近对象。数据不可用时沿用原版参考位置。 |

<a id="g09-26"></a>

### 网络 · 发送优先级

`[Network.SendPriority]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 优先发送玩家、船和生物<br>`PrioritizePlayersAndCreatures` | 开启 | 开关 | 服务器 | 在相同的原版所有权和对象类型优先级内，优先同步玩家、船和其他生物。 |

<a id="g09-27"></a>

### 网络 · Steam 连接

`[Network.Steam]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 自定义 Steam 连接参数<br>`UseImprovedSteamSettings` | 开启 | 开关 | 服务器 | 仅应用于当前 Steam 连接。关闭时仅提高发送速率上限。跨平台连接不受影响。 |
| 连接超时<br>`ConnectionTimeout` | `120000` | 30000～600000 | 服务器 | Steam 判定已建立的连接超时前等待的毫秒数。 |
| 发送速率上限<br>`SendRateCeiling` | `50000000` | 153600～50000000 | 服务器 | Steam 每个连接允许的最高发送速率（字节/秒）。实际速率取决于网络状况。 |
| 发送速率下限<br>`SendRateFloor` | `153600` | 16384～50000000 | 服务器 | Steam 调节速率时的最低值（字节/秒），生效值不会高于上限。 |
| 发送缓冲区大小<br>`SendBufferSize` | `4194304` | 524288～16777216 | 服务器 | 每个 Steam 连接允许排队的字节数。较大的缓冲区会增加潜在内存占用。 |

<a id="g09-28"></a>

### 网络 · 地图标记

`[Network.MapMarkers]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 广播玩家公开位置<br>`SmoothPlayerMarkers` | 开启 | 开关 | 服务器 | 服务器定期发送已公开位置的玩家坐标，供地图平滑显示使用。关闭后沿用原版位置更新。 |
| 平滑公开玩家标记<br>`InterpolatePlayerMarkers` | 开启 | 开关 | 本机 | 平滑移动地图上已有的公开玩家标记。需要服务器广播公开位置，关闭后只影响自己的地图。 |
| 位置广播间隔<br>`PositionSendInterval` | `0.5` | 0.1～2 | 服务器 | 服务器广播公开坐标的间隔（秒）。人数较多时可调高以节省带宽。 |
| 标记跳转距离<br>`TeleportThreshold` | `50` | 10～500 | 本机 | 位置变化达到此距离（米）时，地图标记直接跳到新位置。 |

<a id="g09-29"></a>

### 生物驯养

`[Taming.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 允许龙蛋孵化<br>`HatchlingEgg` | 开启 | 开关 | 服务器 | 允许龙蛋孵出幼龙。重启游戏或服务器后生效。 |
| 龙蛋孵化时间<br>`HatchingTime` | `1800` | 1～864000 | 服务器 | 满足孵化条件后需要的秒数。重启游戏或服务器后生效。 |
| 启用驯养杖<br>`UseTamingTool` | 开启 | 开关 | 服务器 | 启用驯养杖配方和生物详情。 |
| 可驯服的最高等级<br>`MaxTamingLevel` | `-1` | 整数 | 服务器 | 允许驯服的野生生物最高等级。-1 表示不限。 |
| 持杖交互距离<br>`IncreasedInteractDistance` | `20` | 1～100 | 服务器 | 手持驯养杖时查看和交互的最大距离，单位为米。 |
| 加宽悬停提示<br>`IncreasedHoverWidth` | 开启 | 开关 | 本机 | 持杖时加宽提示框，减少文字换行。 |
| 提示框宽度倍率<br>`HoverWidthMultiplier` | `2` | 1～5 | 本机 | 持杖时悬停提示框宽度倍率。 |
| 跟随距离倍率<br>`FollowDistanceMultiplier` | `1` | 0.1～10 | 服务器 | 驯养生物的跟随距离倍率。 |
| 驯服后饱食时长倍率<br>`TamedFedMultiplier` | `4` | 0.1～100 | 服务器 | 清单内的生物驯服后每次进食维持饱食的时长倍率。 |
| 允许手动喂食<br>`CanHandFeed` | 开启 | 开关 | 服务器 | 允许用手给饥饿的已驯服生物喂食。 |
| 生物规则覆盖<br>`CreatureOverrides` | `{}` | JSON | 服务器 | 按预制体 ID 覆盖内置规则，\* 代表全部。例如 {"Wolf":{"tamingTime":120}}。服务端重启后生效。 |

`[Taming.Recipes]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 驯养杖配方<br>`TamingToolRecipe` | `RawMeat:1,Carrot:1,Mushroom:1,Resin:5` | 文本 | 服务器 | 物品 ID:数量，多个材料用英文逗号分隔。 |
| 驯养杖制作台<br>`TamingToolStation` | `piece_workbench:1` | 文本 | 服务器 | 制作台 ID:等级，例如 piece_workbench:3。 |

<a id="g09-30"></a>

### 世界生物生成

`[World.Spawning]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 自定义世界生物生成<br>`Enabled` | 开启 | 开关 | 服务器 | 在区域下次检查生物生成时应用附加规则。 |
| 世界生物生成规则（JSON）<br>`Rules` | [查看完整值](#value8) | JSON | 服务器 | 每个 WorldSpawner 编号对应一个 JSON 对象。SpawnChance 为百分比，SpawnInterval 以秒为单位。联机时由房主或专服控制。 |

<a id="g09-31"></a>

### 鱼儿上钩 · 2 - 钓鱼小游戏

`[Gathering.Angling.Minigame]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用钓鱼小游戏<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 通过移动绿色控制条来钓鱼。关闭后恢复原版收线方式。 |
| 难度预设<br>`Difficulty` | 普通 `Normal` | 休闲 `Relaxed`<br>轻松 `Casual`<br>普通 `Normal`<br>困难 `Challenging`<br>残酷 `Brutal` | 服务器 | 选择钓鱼难度预设。「普通」会沿用下方设置。 |
| 近距离咬钩加成<br>`BiteProximityBonus` | `0.2` | 0～1 | 服务器 | 鱼紧靠浮标时额外增加的咬钩概率。设为 0 时沿用原版概率。 |
| 自动上钩<br>`AutoHook` | 开启 `On` | `On` / `Off` | 服务器 | 鱼一咬饵就自动提竿，让鱼上钩。 |
| 控制条高度<br>`BarHeight` | `96` | 32～400 | 服务器 | 钓鱼技能为 0 级时，绿色控制条的高度。 |
| 每 10 级增加的高度<br>`BarHeightPerLevel` | `8` | 0～40 | 服务器 | 钓鱼技能每提升 10 级，控制条增加的高度。 |
| 初始捕获进度<br>`StartingProgress` | `0.3` | 0～0.9 | 服务器 | 每次开始拉鱼时的捕获进度。 |
| 首次捕获初始进度<br>`FirstCatchProgress` | `0.1` | 0～0.9 | 服务器 | 此角色第一次钓鱼时的初始捕获进度。设为与「初始捕获进度」相同可取消此特殊设置。 |
| 捕获进度增长速度<br>`FillRate` | `0.002` | 0.0002～0.02 | 服务器 | 鱼位于控制条内时，每 1/60 秒增加的捕获进度。 |
| 捕获进度衰减速度<br>`DrainRate` | `0.003` | 0.0002～0.02 | 服务器 | 鱼位于控制条外时，每 1/60 秒减少的捕获进度。 |
| 控制条重力<br>`BarGravity` | `0.25` | 0.05～1 | 服务器 | 控制条上升和下落的力度。 |
| 技能进度增长加成<br>`SkillFillBonus` | `2` | 1～5 | 服务器 | 钓鱼技能为 100 级时，捕获进度增长速度的倍率。 |
| 鱼在条内时的重力倍率<br>`InBarGravityScale` | `0.6` | 0.1～1 | 服务器 | 鱼位于控制条内时，控制条的重力倍率。数值越小，控制条越稳定。 |
| 难度倍率<br>`DifficultyScale` | `1` | 0.1～3 | 服务器 | 鱼类基础难度的倍率。手动覆盖的难度不受此项影响。 |
| 挣扎难度加成<br>`EscapeDifficultyBonus` | `15` | 0～60 | 服务器 | 鱼挣扎时额外增加的难度。 |
| 开始收线的捕获进度<br>`ReelInFrom` | `0.75` | 0～1 | 服务器 | 浮标开始朝你移动时所需的捕获进度。 |
| 最短鱼线长度<br>`MinimumLineLength` | `4` | 0.5～25 | 服务器 | 捕获前浮标能接近你的最短距离，单位为米。 |
| 咬钩范围加成<br>`BiteRangeBonus` | `4` | 0～20 | 服务器 | 钓鱼技能为 100 级时，浮标吸引鱼咬钩的范围额外增加的米数。 |
| 鱼线断裂<br>`LineBreaks` | 开启 `On` | `On` / `Off` | 服务器 | 鱼超出鱼竿最大距离时，鱼线会断裂。 |
| 新手辅助<br>`BeginnerAssist` | 开启 `On` | `On` / `Off` | 服务器 | 启用低等级时的控制条和捕获进度衰减辅助。 |
| 新手技能等级上限<br>`BeginnerSkillLevel` | `10` | 0～100 | 服务器 | 达到此钓鱼等级后，停止提供新手辅助和新手教程。 |
| 新手难度倍率<br>`BeginnerDifficultyScale` | `1` | 0.1～1 | 服务器 | 钓鱼技能为 0 级时的难度倍率。设为 1 时无此加成。 |
| 新手进度衰减倍率<br>`BeginnerDrainScale` | `0.67` | 0～1 | 服务器 | 钓鱼技能为 0 级时，捕获进度衰减速度的倍率。 |
| 新手控制条高度加成<br>`BeginnerBarBonus` | `40` | 0～200 | 服务器 | 钓鱼技能为 0 级时，控制条额外增加的高度。 |

<a id="g09-32"></a>

### 鱼儿上钩 · 3 - 鱼类

`[Gathering.Angling.Fish]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 鱼类难度和游动方式覆盖<br>`Overrides` | 空文本 | 文本 | 服务器 | 示例：Fish1=60:Dart, Fish3=85。游动方式可填 Mixed（混合）、Dart（急冲）、Smooth（平缓）、Sinker（下沉）或 Floater（上浮）。 |

<a id="g09-33"></a>

### 鱼儿上钩 · 3 - 鱼类 / 鱼饵

`[Gathering.Angling.FishBait]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 灵活使用鱼饵<br>`FlexibleBait` | 开启 `On` | `On` / `Off` | 服务器 | 发现某种鱼原本需要的鱼饵后，即可用任意鱼饵钓起这种鱼。仍会消耗当前使用的鱼饵。 |
| 鱼饵效果<br>`BaitBenefits` | 开启 `On` | `On` / `Off` | 服务器 | 使用生物战利品制作的鱼饵会提供对应的固定钓鱼增益。 |

<a id="g09-34"></a>

### 鱼儿上钩 · 4 - 奖励

`[Gathering.Angling.Rewards]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 技能与水深提高品质<br>`SizeFromSkill` | 开启 `On` | `On` / `Off` | 服务器 | 钓鱼技能和深水可使鱼的品质提高一到两级。 |
| 脱离控制条降低品质<br>`MissesLowerQuality` | 开启 `On` | `On` / `Off` | 服务器 | 鱼在控制条外停留太久时，品质可能降低。 |
| 降低一级所需脱离次数<br>`QualityLossSteps` | `4` | 1～40 | 服务器 | 鱼每脱离控制条 0.8 秒计一次。累计达到设定次数后，品质降低一级。 |
| 完美捕获提升品质<br>`PerfectUpgradesQuality` | 开启 `On` | `On` / `Off` | 服务器 | 完美捕获的鱼品质提高一级。 |
| 钓鱼经验倍率<br>`SkillGainScale` | `1` | 0.01～4 | 服务器 | 获得钓鱼技能经验的倍率。 |
| 鱼逃脱时的经验比例<br>`SkillGainOnLoss` | `0.5` | 0～1 | 服务器 | 鱼逃脱时可获得的经验比例。实际经验取决于本次捕获进度的峰值。 |

<a id="g09-35"></a>

### 鱼儿上钩 · 4 - 奖励 / 巨型鱼

`[Gathering.Angling.RewardsLunkers]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用巨型鱼<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 启用稀有的巨型鱼。巨型鱼更难捕获，奖励也更丰厚。 |
| 巨型鱼概率<br>`Chance` | `0.03` | 0～1 | 服务器 | 每次鱼上钩时出现巨型鱼的基础概率。 |
| 钓鱼技能概率加成<br>`SkillBonus` | `0.05` | 0～1 | 服务器 | 钓鱼技能为 100 级时额外增加的巨型鱼概率。 |
| 高难度鱼种概率加成<br>`TierBonus` | `0.04` | 0～1 | 服务器 | 最难捕获的鱼种额外增加的巨型鱼概率。 |
| 巨型鱼难度加成<br>`DifficultyBonus` | `15` | 0～40 | 服务器 | 巨型鱼额外增加的捕获难度。 |
| 巨型鱼转向频率倍率<br>`WanderScale` | `1` | 1～5 | 服务器 | 巨型鱼更换游动目标的频率倍率。设为 1 时沿用原频率。 |
| 巨型鱼经验倍率<br>`SkillScale` | `5` | 1～20 | 服务器 | 捕获巨型鱼时获得钓鱼经验的倍率。 |
| 巨型鱼品质加成<br>`QualityBonus` | `1` | 0～4 | 服务器 | 巨型鱼额外增加的品质等级。 |
| 巨型鱼必带宝藏<br>`GuaranteedTreasure` | 开启 `On` | `On` / `Off` | 服务器 | 巨型鱼必定携带宝藏。 |
| 额外宝藏抽取次数<br>`TreasureRolls` | `1` | 0～10 | 服务器 | 巨型鱼随身宝藏的额外战利品抽取次数。 |

<a id="g09-36"></a>

### 鱼儿上钩 · 4 - 奖励 / 水深

`[Gathering.Angling.RewardsDepth]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用深水奖励<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 启用在较深水域钓鱼的奖励。 |
| 奖励起始水深<br>`ShallowDepth` | `5` | 0～50 | 服务器 | 深水加成开始生效的水深，单位为米。 |
| 奖励上限水深<br>`FullDepth` | `15` | 2～100 | 服务器 | 深水加成达到上限的水深，单位为米。 |
| 宝藏概率加成<br>`TreasureBonus` | `0.08` | 0～1 | 服务器 | 水深达到奖励上限时额外增加的宝藏概率。 |
| 品质提升概率加成<br>`SizeBonus` | `0.25` | 0～1 | 服务器 | 水深达到奖励上限时额外增加的品质提升概率。 |
| 钓鱼经验加成<br>`SkillBonus` | `0.25` | 0～2 | 服务器 | 水深达到奖励上限时的经验加成。0.25 表示增加 25%。 |
| 巨型鱼概率加成<br>`LunkerBonus` | `0.02` | 0～1 | 服务器 | 水深达到奖励上限时额外增加的巨型鱼概率。 |

<a id="g09-37"></a>

### 鱼儿上钩 · 4 - 奖励 / 新鲜渔获

`[Gathering.Angling.RewardsFreshCatch]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用新鲜渔获<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 启用「新鲜渔获」增益。 |
| 需要完美捕获<br>`RequiresPerfect` | 开启 `On` | `On` / `Off` | 服务器 | 需要达成完美捕获或钓到巨型鱼。 |
| 增益持续时间<br>`Duration` | `300` | 10～3600 | 服务器 | 增益持续时间，单位为秒。捕获巨型鱼时持续时间翻倍。 |
| 负重上限加成<br>`CarryWeight` | `50` | 0～300 | 服务器 | 增益额外增加的负重上限。 |
| 耐力恢复倍率<br>`StaminaRegen` | `1.1` | 1～2 | 服务器 | 耐力恢复速度的倍率。1.1 表示恢复速度提高 10%。 |
| 埃达恢复倍率<br>`EitrRegen` | `1` | 1～2 | 服务器 | 埃达恢复速度的倍率。设为 1 时沿用原速度。 |

<a id="g09-38"></a>

### 鱼儿上钩 · 5 - 宝藏

`[Gathering.Angling.Treasure]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用钓鱼宝藏<br>`Enabled` | 开启 `On` | `On` / `Off` | 服务器 | 钓鱼小游戏中有机会出现宝箱。 |
| 宝藏出现概率<br>`Chance` | `0.15` | 0～1 | 服务器 | 每次鱼上钩时出现宝藏的基础概率。 |
| 钓鱼技能概率加成<br>`SkillBonus` | `0.15` | 0～1 | 服务器 | 钓鱼技能为 100 级时额外增加的宝藏概率。 |
| 高难度鱼种概率加成<br>`TierBonus` | `0.1` | 0～1 | 服务器 | 最难捕获的鱼种额外增加的宝藏概率。 |
| 宝藏进度增长速度<br>`FillRate` | `0.0135` | 0.001～0.1 | 服务器 | 宝箱位于控制条内时，每 1/60 秒增加的宝藏进度。 |
| 宝藏进度衰减速度<br>`DrainRate` | `0.01` | 0～0.1 | 服务器 | 宝箱位于控制条外时，每 1/60 秒减少的宝藏进度。 |
| 最少抽取次数<br>`RollsMin` | `1` | 1～10 | 服务器 | 每个宝箱抽取战利品的最少次数。 |
| 最多抽取次数<br>`RollsMax` | `2` | 1～10 | 服务器 | 每个宝箱抽取战利品的最多次数。 |
| 基础战利品<br>`Loot` | `Coins:20:60:30, FishingBait:5:15:25, Amber:1:3:20, AmberPearl:1:2:8, Ruby:1:1:4` | 文本 | 服务器 | 按「预制件名:最少数量:最多数量:权重」填写，条目之间用英文逗号分隔。 |
| 屏蔽流程关键物品<br>`BlockProgressionItems` | 开启 `On` | `On` / `Off` | 服务器 | 宝藏奖励不会发放禁止通过传送门的物品和生物战利品。 |
| 额外屏蔽列表<br>`Blocklist` | 空文本 | 文本 | 服务器 | 填写要额外屏蔽的预制件名，用英文逗号分隔。 |
| 仅限已发现物品<br>`KnownItemsOnly` | 开启 `On` | `On` / `Off` | 服务器 | 宝藏仅掉落当前角色已发现的物品。若没有符合条件的物品，则改用基础战利品。 |

<a id="g09-39"></a>

### 鱼儿上钩 · 5 - 宝藏 / 生物群系

`[Gathering.Angling.TreasureBiome]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 使用生物群系战利品表<br>`BiomeTables` | 开启 `On` | `On` / `Off` | 服务器 | 根据浮标所在的生物群系选用战利品表。 |
| 与基础表合并<br>`AddsToBase` | 开启 `On` | `On` / `Off` | 服务器 | 把群系战利品加入基础表。关闭时，用群系表替换基础表。 |
| 青青草原<br>`Meadows` | `Feathers:2:8:20, Dandelion:1:3:15, Resin:5:15:20, Mushroom:1:3:15, Raspberry:5:10:10` | 文本 | 服务器 | 青青草原的战利品条目，格式为「预制件名:最少数量:最多数量:权重」。留空时使用基础战利品。 |
| 黑暗林山<br>`BlackForest` | `GreydwarfEye:3:8:25, Resin:8:20:20, Thistle:2:5:20, BoneFragments:3:8:15, Ruby:1:1:5, FishingBaitForest:5:15:15` | 文本 | 服务器 | 黑暗林山的战利品条目，格式为「预制件名:最少数量:最多数量:权重」。留空时使用基础战利品。 |
| 泥泞沼泽<br>`Swamp` | `Guck:2:6:20, Ooze:2:5:20, Bloodbag:2:6:20, WitheredBone:1:2:10, Root:1:3:10, Chain:1:1:5, FishingBaitSwamp:5:15:15` | 文本 | 服务器 | 泥泞沼泽的战利品条目，格式为「预制件名:最少数量:最多数量:权重」。留空时使用基础战利品。 |
| 凛冽雪山<br>`Mountain` | `Obsidian:3:8:20, FreezeGland:2:5:20, WolfFang:1:4:15, Crystal:1:3:15, SilverNecklace:1:1:4, OnionSeeds:1:3:10, FishingBaitCave:5:15:15` | 文本 | 服务器 | 凛冽雪山的战利品条目，格式为「预制件名:最少数量:最多数量:权重」。留空时使用基础战利品。 |
| 北境平原<br>`Plains` | `Needle:3:8:20, Barley:2:6:20, Flax:2:6:20, Cloudberry:3:8:15, LinenThread:1:3:10, FishingBaitPlains:5:15:15` | 文本 | 服务器 | 北境平原的战利品条目，格式为「预制件名:最少数量:最多数量:权重」。留空时使用基础战利品。 |
| 迷雾之地<br>`Mistlands` | `Sap:1:3:20, YggdrasilWood:2:6:20, RoyalJelly:1:3:15, Softtissue:2:5:15, Carapace:1:3:10, Eitr:1:2:5, FishingBaitMistlands:5:15:15` | 文本 | 服务器 | 迷雾之地的战利品条目，格式为「预制件名:最少数量:最多数量:权重」。留空时使用基础战利品。 |
| 灰烬之地<br>`AshLands` | `CharredBone:2:6:20, Blackwood:3:8:20, MorgenHeart:1:1:4, FishingBaitAshlands:5:15:15` | 文本 | 服务器 | 灰烬之地的战利品条目，格式为「预制件名:最少数量:最多数量:权重」。留空时使用基础战利品。 |
| 极北深境<br>`DeepNorth` | `FreezeGland:2:5:20, Crystal:1:3:15, FishingBaitDeepNorth:5:15:15` | 文本 | 服务器 | 极北深境的战利品条目，格式为「预制件名:最少数量:最多数量:权重」。留空时使用基础战利品。 |
| 无尽之海<br>`Ocean` | `Chitin:2:6:20, SerpentScale:1:3:15, SerpentMeat:1:2:10, Coins:30:80:20, FishingBaitOcean:5:15:15` | 文本 | 服务器 | 无尽之海的战利品条目，格式为「预制件名:最少数量:最多数量:权重」。留空时使用基础战利品。 |

<a id="g09-40"></a>

### 鱼儿上钩 · 6 - 耐力

`[Gathering.Angling.Stamina]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 上钩后耐力消耗倍率<br>`HookedDrainScale` | `1` | 0～5 | 服务器 | 鱼上钩后，鱼竿消耗耐力的倍率。 |
| 收线耐力消耗倍率<br>`ReelDrainScale` | `1` | 0～5 | 服务器 | 收线时，拉动鱼竿消耗耐力的倍率。 |

<a id="g09-41"></a>

### 鱼儿上钩 · 7 - 界面

`[Gathering.Angling.Interface]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 鱼群探测<br>`FishFinder` | 开启 `On` | `On` / `Off` | 本机 | 显示附近会咬当前鱼饵的鱼。 |
| 收线音效<br>`ReelClip` | 空文本 | 文本 | 本机 | 填写收线音效片段名称，用英文逗号分隔。留空使用默认音效。 |
| 操作教程<br>`Tutorial` | 新手 `Beginner` | 始终 `Always`<br>新手 `Beginner`<br>从不 `Never` | 本机 | 在控制条旁显示操作提示。设为「仅新手」时，达到「新手技能等级上限」便停止显示。 |
| 启用音效<br>`Sound` | 开启 `On` | `On` / `Off` | 本机 | 播放 Hooked 的收线、控制条反弹和捕获结果音效。 |
| 音量<br>`SoundVolume` | `0.7` | 0～1 | 本机 | Hooked 音效的音量。 |
| 屏幕震动幅度<br>`ShakeStrength` | `3` | 0～12 | 本机 | 屏幕震动的像素幅度。设为 0 时关闭震动。 |
| 界面缩放<br>`Scale` | `0.85` | 0.4～2 | 本机 | 钓鱼小游戏界面的缩放倍率。 |
| 鱼图标缩放<br>`FishIconScale` | `1.25` | 0.5～3 | 本机 | 鱼图标的缩放倍率。 |
| 界面侧边<br>`Anchor` | 右侧 `Right` | 左侧 `Left`<br>右侧 `Right` | 本机 | 设置控制条显示在玩家的哪一侧。 |
| 横向偏移<br>`OffsetX` | `0` | -800～800 | 本机 | 横向偏移的像素数。 |
| 纵向偏移<br>`OffsetY` | `0` | -500～500 | 本机 | 纵向偏移的像素数。 |

<a id="g09-42"></a>

### 万物种植

`[Farming.Flora.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 显示已采集的植物<br>`ShowPickableSpawners` | 开启 | 开关 | 本机 | 采集后保留蘑菇、蓟和蒲公英的生长点外观。重新进入世界后生效。 |
| 装饰植物<br>`EnableMiscFlora` | 开启 | 开关 | 服务器 | 在耕耘机中添加小树、灌木、藤蔓等装饰植物。 |
| 可放置地面杂物<br>`EnableDebris` | 开启 | 开关 | 服务器 | 允许使用耕耘机放置树枝、石头和燧石。 |
| 加载自定义资源清单<br>`EnableExtraResources` | 关闭 | 开关 | 服务器 | 从 AllInOne/Flora/ExtraResources.json 读取耕耘机扩展配方，首次启用自动生成示例。联机使用服务器清单。 |
| 藤蔓吸附点<br>`SnappableVines` | 开启 | 开关 | 服务器 | 为相邻的藤蔓提供对齐点。 |
| 禁种预制体<br>`DisabledResourceNames` | 空文本 | 文本 | 服务器 | 填写从耕耘机菜单中移除的扩展资源预制体名，用英文逗号分隔，区分大小写。 |

<a id="g09-43"></a>

### 种植与拆除规则

`[Farming.Flora.Difficulty]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 采集物需要耕地<br>`RequireCultivation` | 关闭 | 开关 | 服务器 | 浆果灌木、蘑菇等可采集资源只能种在耕地上。 |
| 允许离地放置<br>`PlaceAnywhere` | 关闭 | 开关 | 服务器 | 可在地面以外的位置放置植物，不适用于部分蘑菇和花朵。 |
| 限制扩展植物群系<br>`EnforceBiomes` | 关闭 | 开关 | 服务器 | 新增的树苗和采集物只能种在原生群系。 |
| 限制原版植物群系<br>`EnforceBiomesVanilla` | 开启 | 开关 | 服务器 | 原版作物和树苗遵守原生群系限制。 |
| 极端环境需要保护<br>`PlantsRequireShielding` | 开启 | 开关 | 服务器 | 不耐热或不耐寒的植物须有防护才能在相应环境生存。 |
| 允许拆除装饰植物<br>`CanRemoveFlora` | 关闭 | 开关 | 服务器 | 使用耕耘机拆除玩家种下的装饰性植物，不包含树苗。 |
| 拆除时返还材料<br>`RecoverResources` | 关闭 | 开关 | 服务器 | 用耕耘机拆除浆果灌木、蘑菇及花草时返还种植材料，扣除采集产物。 |
| 放置后等待再生<br>`ResourcesSpawnEmpty` | 关闭 | 开关 | 服务器 | 新放置的采集物初始为已采集状态，需等待再生。 |
| 敌人攻击扩展植物<br>`EnemiesTargetPieces` | 开启 | 开关 | 服务器 | 允许敌人以玩家放置的植物为目标。已有植物需重新加载世界才生效。 |

<a id="g09-44"></a>

### 浆果灌木

`[Farming.Flora.Berries]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 树莓放置消耗<br>`RaspberryCost` | `5` | 整数 | 服务器 | 放置一处树莓需要的资源数量。设为 0 时禁用放置。 |
| 蓝莓放置消耗<br>`BlueberryCost` | `5` | 整数 | 服务器 | 放置一处蓝莓需要的资源数量。设为 0 时禁用放置。 |
| 云莓放置消耗<br>`CloudberryCost` | `5` | 整数 | 服务器 | 放置一处云莓需要的资源数量。设为 0 时禁用放置。 |
| 越橘放置消耗<br>`LingonberryCost` | `5` | 整数 | 服务器 | 放置一处越橘需要的资源数量。设为 0 时禁用放置。 |
| 树莓再生时间（分钟）<br>`RaspberryRespawnTime` | `300` | 整数 | 服务器 | 采集树莓后重新长出的时间。0 表示不再生。 |
| 蓝莓再生时间（分钟）<br>`BlueberryRespawnTime` | `300` | 整数 | 服务器 | 采集蓝莓后重新长出的时间。0 表示不再生。 |
| 云莓再生时间（分钟）<br>`CloudberryRespawnTime` | `300` | 整数 | 服务器 | 采集云莓后重新长出的时间。0 表示不再生。 |
| 越橘再生时间（分钟）<br>`LingonberryRespawnTime` | `300` | 整数 | 服务器 | 采集越橘后重新长出的时间。0 表示不再生。 |
| 树莓产量<br>`RaspberryReturn` | `1` | 整数 | 服务器 | 每次采集树莓时的基础产出数量。 |
| 蓝莓产量<br>`BlueberryReturn` | `1` | 整数 | 服务器 | 每次采集蓝莓时的基础产出数量。 |
| 云莓产量<br>`CloudberryReturn` | `1` | 整数 | 服务器 | 每次采集云莓时的基础产出数量。 |
| 越橘产量<br>`LingonberryReturn` | `1` | 整数 | 服务器 | 每次采集越橘时的基础产出数量。 |

<a id="g09-45"></a>

### 作物与种子

`[Farming.Flora.Crops]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用作物参数<br>`EnableCropOverrides` | 关闭 | 开关 | 服务器 | 覆盖原版作物的生长时间、间距、种植消耗和产量等参数。 |
| 应用到其他模组的作物<br>`OverrideModdedCrops` | 开启 | 开关 | 服务器 | 开启「启用作物参数」后生效。启用作物参数后，同时调整其他模组的作物生长规则。 |
| 作物最小尺寸倍率<br>`CropMinScale` | `0.9` | 数值 | 服务器 | 开启「启用作物参数」后生效。作物长成后的最小尺寸倍率。 |
| 作物最大尺寸倍率<br>`CropMaxScale` | `1.1` | 数值 | 服务器 | 开启「启用作物参数」后生效。作物长成后的最大尺寸倍率。 |
| 最短成熟时间（秒）<br>`CropGrowTimeMin` | `4000` | 数值 | 服务器 | 开启「启用作物参数」后生效。作物成熟所需的最少时间，至少为 10 秒。 |
| 最长成熟时间（秒）<br>`CropGrowTimeMax` | `5000` | 数值 | 服务器 | 开启「启用作物参数」后生效。作物成熟所需的最长时间，至少为 10 秒。 |
| 作物生长半径（米）<br>`CropGrowRadius` | `0.5` | 数值 | 服务器 | 开启「启用作物参数」后生效。作物正常生长所需的空旷范围半径。 |
| 作物需要耕地<br>`CropsRequireCultivation` | 开启 | 开关 | 服务器 | 开启「启用作物参数」后生效。作物只能种植在已开垦的土地上。 |
| 作物需要阳光<br>`CropsRequireSunlight` | 开启 | 开关 | 服务器 | 开启「启用作物参数」后生效。作物需在露天环境下生长。 |
| 作物需要生长空间<br>`CropsRequireGrowthSpace` | 开启 | 开关 | 服务器 | 开启「启用作物参数」后生效。关闭后跳过空间检查，网格种植仍可使用生长半径。 |
| 敌人攻击作物<br>`EnemiesTargetCrops` | 开启 | 开关 | 服务器 | 开启「启用作物参数」后生效。允许敌人以作物为目标。已有作物需重新加载世界才生效。 |

<a id="g09-46"></a>

### 作物消耗与产量

`[Farming.Flora.Crops]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 大麦种植消耗<br>`BarleyCost` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。种一株大麦所需的材料数量。 |
| 大麦产量<br>`BarleyReturn` | `2` | 整数 | 服务器 | 开启「启用作物参数」后生效。每次采集大麦时的基础产出数量。 |
| 胡萝卜种植消耗<br>`CarrotCost` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。种一株胡萝卜所需的材料数量。 |
| 胡萝卜产量<br>`CarrotReturn` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。每次采集胡萝卜时的基础产出数量。 |
| 亚麻种植消耗<br>`FlaxCost` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。种一株亚麻所需的材料数量。 |
| 亚麻产量<br>`FlaxReturn` | `2` | 整数 | 服务器 | 开启「启用作物参数」后生效。每次采集亚麻时的基础产出数量。 |
| 洋葱种植消耗<br>`OnionCost` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。种一株洋葱所需的材料数量。 |
| 洋葱产量<br>`OnionReturn` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。每次采集洋葱时的基础产出数量。 |
| 胡萝卜种株种植消耗<br>`SeedCarrotCost` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。种一株胡萝卜种株所需的材料数量。 |
| 胡萝卜种株产量<br>`SeedCarrotReturn` | `3` | 整数 | 服务器 | 开启「启用作物参数」后生效。每次采集胡萝卜种株时的基础产出数量。 |
| 洋葱种株种植消耗<br>`SeedOnionCost` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。种一株洋葱种株所需的材料数量。 |
| 洋葱种株产量<br>`SeedOnionReturn` | `3` | 整数 | 服务器 | 开启「启用作物参数」后生效。每次采集洋葱种株时的基础产出数量。 |
| 芜菁种株种植消耗<br>`SeedTurnipCost` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。种一株芜菁种株所需的材料数量。 |
| 芜菁种株产量<br>`SeedTurnipReturn` | `3` | 整数 | 服务器 | 开启「启用作物参数」后生效。每次采集芜菁种株时的基础产出数量。 |
| 芜菁种植消耗<br>`TurnipCost` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。种一株芜菁所需的材料数量。 |
| 芜菁产量<br>`TurnipReturn` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。每次采集芜菁时的基础产出数量。 |
| 法师帽菇种植消耗<br>`MagecapCost` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。种一株法师帽菇所需的材料数量。 |
| 法师帽菇产量<br>`MagecapReturn` | `3` | 整数 | 服务器 | 开启「启用作物参数」后生效。每次采集法师帽菇时的基础产出数量。 |
| 巨人泡芙种植消耗<br>`JotunPuffsCost` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。种一株巨人泡芙所需的材料数量。 |
| 巨人泡芙产量<br>`JotunPuffsReturn` | `3` | 整数 | 服务器 | 开启「启用作物参数」后生效。每次采集巨人泡芙时的基础产出数量。 |
| 燕麦种植消耗<br>`OatCost` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。种一株燕麦所需的材料数量。 |
| 燕麦产量<br>`OatReturn` | `3` | 整数 | 服务器 | 开启「启用作物参数」后生效。每次采集燕麦时的基础产出数量。 |
| 魔薯种植消耗<br>`PoteitrCost` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。种一株魔薯所需的材料数量。 |
| 魔薯产量<br>`PoteitrReturn` | `3` | 整数 | 服务器 | 开启「启用作物参数」后生效。每次采集魔薯时的基础产出数量。 |
| 羽衣甘蓝种植消耗<br>`KaleCost` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。种一株羽衣甘蓝所需的材料数量。 |
| 羽衣甘蓝产量<br>`KaleReturn` | `3` | 整数 | 服务器 | 开启「启用作物参数」后生效。每次采集羽衣甘蓝时的基础产出数量。 |
| 羽衣甘蓝种株种植消耗<br>`SeedKaleCost` | `1` | 整数 | 服务器 | 开启「启用作物参数」后生效。种一株羽衣甘蓝种株所需的材料数量。 |
| 羽衣甘蓝种株产量<br>`SeedKaleReturn` | `3` | 整数 | 服务器 | 开启「启用作物参数」后生效。每次采集羽衣甘蓝种株时的基础产出数量。 |

<a id="g09-47"></a>

### 地面杂物

`[Farming.Flora.Debris]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 树枝放置消耗<br>`PickableBranchCost` | `5` | 整数 | 服务器 | 放置一处树枝需要的资源数量。设为 0 时禁用放置。 |
| 树枝产量<br>`PickableBranchReturn` | `1` | 整数 | 服务器 | 每次采集树枝时的基础产出数量。 |
| 树枝再生时间（分钟）<br>`PickableBranchRespawnTime` | `240` | 整数 | 服务器 | 采集树枝后重新长出的时间。0 表示不再生。 |
| 石头放置消耗<br>`PickableStoneCost` | `1` | 整数 | 服务器 | 放置一处石头需要的资源数量。设为 0 时禁用放置。 |
| 石头产量<br>`PickableStoneReturn` | `1` | 整数 | 服务器 | 每次采集石头时的基础产出数量。 |
| 石头再生时间（分钟）<br>`PickableStoneRespawnTime` | `0` | 整数 | 服务器 | 采集石头后重新长出的时间。0 表示不再生。 |
| 燧石放置消耗<br>`PickableFlintCost` | `5` | 整数 | 服务器 | 放置一处燧石需要的资源数量。设为 0 时禁用放置。 |
| 燧石产量<br>`PickableFlintReturn` | `1` | 整数 | 服务器 | 每次采集燧石时的基础产出数量。 |
| 燧石再生时间（分钟）<br>`PickableFlintRespawnTime` | `240` | 整数 | 服务器 | 采集燧石后重新长出的时间。0 表示不再生。 |

<a id="g09-48"></a>

### 蘑菇

`[Farming.Flora.Mushrooms]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 红蘑菇放置消耗<br>`MushroomCost` | `5` | 整数 | 服务器 | 放置一处红蘑菇需要的资源数量。设为 0 时禁用放置。 |
| 黄蘑菇放置消耗<br>`YellowMushroomCost` | `5` | 整数 | 服务器 | 放置一处黄蘑菇需要的资源数量。设为 0 时禁用放置。 |
| 蓝蘑菇放置消耗<br>`BlueMushroomCost` | `5` | 整数 | 服务器 | 放置一处蓝蘑菇需要的资源数量。设为 0 时禁用放置。 |
| 烟雾菇放置消耗<br>`SmokepuffCost` | `5` | 整数 | 服务器 | 放置一处烟雾菇需要的资源数量。设为 0 时禁用放置。 |
| 红蘑菇再生时间（分钟）<br>`MushroomRespawnTime` | `240` | 整数 | 服务器 | 采集红蘑菇后重新长出的时间。0 表示不再生。 |
| 黄蘑菇再生时间（分钟）<br>`YellowMushroomRespawnTime` | `240` | 整数 | 服务器 | 采集黄蘑菇后重新长出的时间。0 表示不再生。 |
| 蓝蘑菇再生时间（分钟）<br>`BlueMushroomRespawnTime` | `240` | 整数 | 服务器 | 采集蓝蘑菇后重新长出的时间。0 表示不再生。 |
| 烟雾菇再生时间（分钟）<br>`SmokepuffRespawnTime` | `240` | 整数 | 服务器 | 采集烟雾菇后重新长出的时间。0 表示不再生。 |
| 红蘑菇产量<br>`MushroomReturn` | `1` | 整数 | 服务器 | 每次采集红蘑菇时的基础产出数量。 |
| 黄蘑菇产量<br>`YellowMushroomReturn` | `1` | 整数 | 服务器 | 每次采集黄蘑菇时的基础产出数量。 |
| 蓝蘑菇产量<br>`BlueMushroomReturn` | `1` | 整数 | 服务器 | 每次采集蓝蘑菇时的基础产出数量。 |
| 烟雾菇产量<br>`SmokepuffReturn` | `1` | 整数 | 服务器 | 每次采集烟雾菇时的基础产出数量。 |

<a id="g09-49"></a>

### 花草

`[Farming.Flora.Flowers]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 蓟放置消耗<br>`ThistleCost` | `5` | 整数 | 服务器 | 放置一处蓟需要的资源数量。设为 0 时禁用放置。 |
| 蒲公英放置消耗<br>`DandelionCost` | `5` | 整数 | 服务器 | 放置一处蒲公英需要的资源数量。设为 0 时禁用放置。 |
| 蕨芽放置消耗<br>`FiddleheadCost` | `15` | 整数 | 服务器 | 放置一处蕨芽需要的资源数量。设为 0 时禁用放置。 |
| 蓟再生时间（分钟）<br>`ThistleRespawnTime` | `240` | 整数 | 服务器 | 采集蓟后重新长出的时间。0 表示不再生。 |
| 蒲公英再生时间（分钟）<br>`DandelionRespawnTime` | `240` | 整数 | 服务器 | 采集蒲公英后重新长出的时间。0 表示不再生。 |
| 蕨芽再生时间（分钟）<br>`FiddleheadRespawnTime` | `300` | 整数 | 服务器 | 采集蕨芽后重新长出的时间。0 表示不再生。 |
| 蓟产量<br>`ThistleReturn` | `1` | 整数 | 服务器 | 每次采集蓟时的基础产出数量。 |
| 蒲公英产量<br>`DandelionReturn` | `1` | 整数 | 服务器 | 每次采集蒲公英时的基础产出数量。 |
| 蕨芽产量<br>`FiddleheadReturn` | `3` | 整数 | 服务器 | 每次采集蕨芽时的基础产出数量。 |

<a id="g09-50"></a>

### 树苗

`[Farming.Flora.Saplings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 覆盖其他模组的树苗<br>`OverrideModdedSaplings` | 关闭 | 开关 | 服务器 | 将下方的其他模组树苗参数应用到新树种。 |

<a id="g09-51"></a>

### 扩展树苗

`[Farming.Flora.Saplings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 其他模组树苗最小尺寸倍率<br>`ModdedSaplingMinScale` | `0.5` | 数值 | 服务器 | 其他模组树苗长成后的最小尺寸倍率。 |
| 其他模组树苗最大尺寸倍率<br>`ModdedSaplingMaxScale` | `2` | 数值 | 服务器 | 其他模组树苗长成后的最大尺寸倍率。 |
| 其他模组树苗成熟时间（秒）<br>`ModdedSaplingGrowthTime` | `3000` | 数值 | 服务器 | 其他模组树苗从种下到长成所需的时间。 |
| 其他模组树苗生长半径（米）<br>`ModdedSaplingGrowRadius` | `2` | 数值 | 服务器 | 其他模组树苗正常生长所需的空旷范围半径。 |
| 古树最小尺寸倍率<br>`AncientMinScale` | `0.5` | 数值 | 服务器 | 古树长成后的最小尺寸倍率。 |
| 古树最大尺寸倍率<br>`AncientMaxScale` | `2` | 数值 | 服务器 | 古树长成后的最大尺寸倍率。 |
| 古树成熟时间（秒）<br>`AncientGrowthTime` | `3000` | 数值 | 服务器 | 古树从种下到长成所需的时间。 |
| 古树生长半径（米）<br>`AncientGrowRadius` | `2` | 数值 | 服务器 | 古树正常生长所需的空旷范围半径。 |
| 世界树最小尺寸倍率<br>`YggaMinScale` | `0.5` | 数值 | 服务器 | 世界树长成后的最小尺寸倍率。 |
| 世界树最大尺寸倍率<br>`YggaMaxScale` | `2` | 数值 | 服务器 | 世界树长成后的最大尺寸倍率。 |
| 世界树成熟时间（秒）<br>`YggaGrowthTime` | `3000` | 数值 | 服务器 | 世界树从种下到长成所需的时间。 |
| 世界树生长半径（米）<br>`YggaGrowRadius` | `2` | 数值 | 服务器 | 世界树正常生长所需的空旷范围半径。 |
| 秋色桦树最小尺寸倍率<br>`AutumnBirchMinScale` | `0.5` | 数值 | 服务器 | 秋色桦树长成后的最小尺寸倍率。 |
| 秋色桦树最大尺寸倍率<br>`AutumnBirchMaxScale` | `1` | 数值 | 服务器 | 秋色桦树长成后的最大尺寸倍率。 |
| 秋色桦树成熟时间（秒）<br>`AutumnBirchGrowthTime` | `3000` | 数值 | 服务器 | 秋色桦树从种下到长成所需的时间。 |
| 秋色桦树生长半径（米）<br>`AutumnBirchGrowRadius` | `2` | 数值 | 服务器 | 秋色桦树正常生长所需的空旷范围半径。 |
| 灰烬树最小尺寸倍率<br>`AshwoodMinScale` | `0.5` | 数值 | 服务器 | 灰烬树长成后的最小尺寸倍率。 |
| 灰烬树最大尺寸倍率<br>`AshwoodMaxScale` | `2` | 数值 | 服务器 | 灰烬树长成后的最大尺寸倍率。 |
| 灰烬树成熟时间（秒）<br>`AshwoodGrowthTime` | `3000` | 数值 | 服务器 | 灰烬树从种下到长成所需的时间。 |
| 灰烬树生长半径（米）<br>`AshwoodGrowRadius` | `2` | 数值 | 服务器 | 灰烬树正常生长所需的空旷范围半径。 |

<a id="g09-52"></a>

### 树苗与生长

`[Farming.Flora.Saplings]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 桦树最小尺寸倍率<br>`BirchMinScale` | `0.5` | 数值 | 服务器 | 桦树长成后的最小尺寸倍率。 |
| 桦树最大尺寸倍率<br>`BirchMaxScale` | `1` | 数值 | 服务器 | 桦树长成后的最大尺寸倍率。 |
| 橡树最小尺寸倍率<br>`OakMinScale` | `0.7` | 数值 | 服务器 | 橡树长成后的最小尺寸倍率。 |
| 橡树最大尺寸倍率<br>`OakMaxScale` | `0.9` | 数值 | 服务器 | 橡树长成后的最大尺寸倍率。 |
| 桦树成熟时间（秒）<br>`BirchGrowthTime` | `3000` | 数值 | 服务器 | 桦树从种下到长成所需的时间。 |
| 橡树成熟时间（秒）<br>`OakGrowthTime` | `3000` | 数值 | 服务器 | 橡树从种下到长成所需的时间。 |
| 桦树生长半径（米）<br>`BirchGrowRadius` | `2` | 数值 | 服务器 | 桦树正常生长所需的空旷范围半径。 |
| 橡树生长半径（米）<br>`OakGrowRadius` | `3` | 数值 | 服务器 | 橡树正常生长所需的空旷范围半径。 |
| 山毛榉成熟时间（秒）<br>`BeechGrowthTime` | `3000` | 数值 | 服务器 | 山毛榉从种下到长成所需的时间。 |
| 松树成熟时间（秒）<br>`PineGrowthTime` | `3000` | 数值 | 服务器 | 松树从种下到长成所需的时间。 |
| 冷杉成熟时间（秒）<br>`FirGrowthTime` | `3000` | 数值 | 服务器 | 冷杉从种下到长成所需的时间。 |
| 山毛榉最小尺寸倍率<br>`BeechMinScale` | `0.8` | 数值 | 服务器 | 山毛榉长成后的最小尺寸倍率。 |
| 山毛榉最大尺寸倍率<br>`BeechMaxScale` | `1.5` | 数值 | 服务器 | 山毛榉长成后的最大尺寸倍率。 |
| 松树最小尺寸倍率<br>`PineMinScale` | `1.5` | 数值 | 服务器 | 松树长成后的最小尺寸倍率。 |
| 松树最大尺寸倍率<br>`PineMaxScale` | `2.5` | 数值 | 服务器 | 松树长成后的最大尺寸倍率。 |
| 冷杉最小尺寸倍率<br>`FirMinScale` | `1` | 数值 | 服务器 | 冷杉长成后的最小尺寸倍率。 |
| 冷杉最大尺寸倍率<br>`FirMaxScale` | `2.5` | 数值 | 服务器 | 冷杉长成后的最大尺寸倍率。 |
| 山毛榉生长半径（米）<br>`BeechGrowRadius` | `2` | 数值 | 服务器 | 山毛榉正常生长所需的空旷范围半径。 |
| 松树生长半径（米）<br>`PineGrowRadius` | `2` | 数值 | 服务器 | 松树正常生长所需的空旷范围半径。 |
| 冷杉生长半径（米）<br>`FirGrowRadius` | `2` | 数值 | 服务器 | 冷杉正常生长所需的空旷范围半径。 |
| 北境巨杉最小尺寸倍率<br>`TimberwoodMinScale` | `1` | 数值 | 服务器 | 北境巨杉长成后的最小尺寸倍率。 |
| 北境巨杉最大尺寸倍率<br>`TimberwoodMaxScale` | `2.5` | 数值 | 服务器 | 北境巨杉长成后的最大尺寸倍率。 |
| 北境巨杉成熟时间（秒）<br>`TimberwoodGrowthTime` | `3000` | 数值 | 服务器 | 北境巨杉从种下到长成所需的时间。 |
| 北境巨杉生长半径（米）<br>`TimberwoodGrowRadius` | `2` | 数值 | 服务器 | 北境巨杉正常生长所需的空旷范围半径。 |

<a id="g09-53"></a>

### 砍树掉落

`[Farming.Flora.Seeds]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用种子掉落规则<br>`EnableSeedOverrides` | 关闭 | 开关 | 服务器 | 调整砍倒树木时的种子数量、掉落次数和概率。 |
| 最少种子数量<br>`SeedDropMin` | `1` | 整数 | 服务器 | 开启「启用种子掉落规则」后生效。一次掉落种子时的最少颗数。 |
| 最多种子数量<br>`SeedDropMax` | `2` | 整数 | 服务器 | 开启「启用种子掉落规则」后生效。一次掉落种子时的最多颗数。 |
| 最少抽取次数<br>`TreeDropMin` | `1` | 整数 | 服务器 | 开启「启用种子掉落规则」后生效。树木被摧毁时在掉落表中至少抽取的次数。 |
| 抽取次数上限<br>`TreeDropMax` | `3` | 整数 | 服务器 | 开启「启用种子掉落规则」后生效。树木被摧毁时抽取次数的上界，不包含上界。 |
| 树木掉落概率<br>`DropChance` | `0.5` | 数值 | 服务器 | 开启「启用种子掉落规则」后生效。范围 0 到 1。0.5 表示 50%。 |
| 同种物品只掉一次<br>`OneOfEach` | 关闭 | 开关 | 服务器 | 开启「启用种子掉落规则」后生效。每棵树的掉落表中，同一条目最多被抽中一次。 |

<a id="g09-54"></a>

### 生长计时

`[Farming.Flora.UI]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 采集物再生计时<br>`EnablePickableTimers` | 开启 | 开关 | 本机 | 悬停时显示可采集资源距离下次再生的时间。 |
| 作物与树苗生长计时<br>`EnablePlantTimers` | 开启 | 开关 | 本机 | 悬停时显示健康作物与树苗距离成熟的时间。 |
| 以百分比显示<br>`GrowthAsPercentage` | 关闭 | 开关 | 本机 | 以完成百分比显示再生或成熟进度。 |

<a id="g09-55"></a>

### 灰烬藤蔓

`[Farming.Flora.Vines]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用藤蔓参数<br>`EnableVineOverrides` | 关闭 | 开关 | 服务器 | 使用下方灰烬藤蔓的攀附距离、间距、成熟时间和产量设置。 |
| 藤蔓攀附距离（米）<br>`VineAttachDistance` | `1.8` | 数值 | 服务器 | 开启「启用藤蔓参数」后生效。灰烬藤蔓幼苗可以依附墙壁的最大距离。 |
| 藤蔓生长半径（米）<br>`VineGrowRadius` | `1.8` | 数值 | 服务器 | 开启「启用藤蔓参数」后生效。藤蔓正常生长所需的空旷范围半径。 |
| 藤蔓成熟时间（秒）<br>`VineGrowthTime` | `200` | 数值 | 服务器 | 开启「启用藤蔓参数」后生效。藤蔓从种下到长成所需的时间。 |
| 藤莓再生时间（分钟）<br>`VineBerryRespawnTime` | `200` | 整数 | 服务器 | 开启「启用藤蔓参数」后生效。采集藤莓后重新长出的时间。0 表示不再生。 |
| 藤莓产量<br>`VineBerryReturn` | `3` | 整数 | 服务器 | 开启「启用藤蔓参数」后生效。每次采集藤莓时的基础产出数量。 |

<a id="terrain-controls"></a>

### 地下挖掘

`[World.HearthBelow.Digging]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 体素挖掘<br>`VoxelDigging` | `On` | 开关 | 服务器 | 总开关。开启后，镐可以真的在地形上挖洞和隧道，包括横着挖进山坡、掏空山体。关闭后恢复原版挖掘方式。 |
| 挖掘模式<br>`DigMode` | `Gradual` | Gradual / Blast | 服务器 | 渐进模式沿挥镐方向浅挖，每次挥镐逐步向前，类似原版地形改造。爆破模式一次挖掉整个挖掘半径内的岩土。 |
| 单镐挖掘深度<br>`DigDepthPerHit` | `0.75` | 0.25～2 | 服务器 | 仅适用于渐进模式。设置挥镐一次挖入表面多少米。 |
| 挖掘半径<br>`CarveRadius` | `1.6` | 1～3 | 服务器 | 每次挥镐挖出的洞的半径，单位为米。地形每隔 1 米取样，半径小于 1 米时可能错过所有采样点，导致游戏提示地面太硬。 |
| 挖掘形状<br>`DigShape` | `Cube` | Cube / Sphere | 服务器 | 立方体可挖出平整的地面、墙壁和洞顶，方便建造。球体可挖出圆润的天然洞穴。 |
| 洞穴最大深度<br>`MaxCaveDepth` | `128` | 4～256 | 服务器 | 从原始地表向下可挖掘的最大深度（米），适用于所有工具。此值应不低于镐等级深度上限的最大值（默认黑金属镐为 128 米），否则高等级镐的可挖深度会被截短。数值越高，每个已开挖区域占用的内存越多。已有深洞的世界请避免修改此项。 |
| 按镐等级限制深度<br>`ToolDepthLimits` | `On` | 开关 | 服务器 | 开启后，高等级镐可以挖得更深，具体见「各等级镐的深度上限」。到达镐的深度上限时会留下平整地面，因此也可以换用低等级镐给建筑找平。关闭后，所有镐都可挖至洞穴最大深度。 |
| 各等级镐的深度上限<br>`ToolTierDepthLimits` | `0:8,1:16,2:48,3:128` | 文本 | 服务器 | 以逗号分隔「等级:米数」。等级是决定镐能挖哪些矿石的工具属性，MOD 的镐也按此判断。原版中 0 为鹿角镐或石镐、1 为青铜镐、2 为铁镐、3 为黑金属镐。默认的 8 米沿用原版挖深，16 米是洞穴氛围开始的深度。青铜镐挖到黑暗边缘，铁镐开始真正深入洞穴，黑金属镐可挖至最底层。未列出的等级遵循「推算未列出等级的上限」。 |
| 各等级镐的挖掘宽度上限<br>`ToolTierSizeLimits` | 空 | 文本 | 服务器 | 以逗号分隔「等级:米数」。球体按直径计算，立方体按边长计算。例如 0:3,1:4,2:5,3:6 会依次限制鹿角镐至黑金属镐。留空时，宽度只由「玩家最大挖掘半径」限制。 |
| 推算未列出等级的上限<br>`ExtendToolTierLimits` | `On` | 开关 | 服务器 | 控制如何处理上述两项中未列出的镐等级，例如某个 MOD 的 4 级焰金属镐。开启后沿用已列等级的增幅推算上限，例如按默认深度表计算，4 级镐可挖至 208 米。关闭后，未列出的等级不受工具等级上限限制。 |
| 单区域挖掘记录上限<br>`MaxCarvesPerZone` | `5000` | 100～20000 | 服务器 | 每个 64 × 64 米区域可保存的挖掘操作次数上限。正常游玩很难达到。 |
| 允许玩家调整挖掘方式<br>`AllowDigCustomization` | `On` | 开关 | 服务器 | 开启后，玩家可在下方限制内随时调整自己的挖掘半径、形状和模式。关闭后，所有人都使用此处设定的挖掘半径、形状和模式，相关操作键将失效。 |
| 挖掘消耗倍率指数<br>`RadiusCostScaling` | `2` | 0～3 | 服务器 | 根据每镐挖走的岩土量相对于默认挥镐的大小，调整耐力消耗和工具损耗。设为 3 时消耗与移除的体积成正比，设为 1 时变化较缓，设为 0 时始终按原版消耗计算。消耗最高为默认挥镐的 100 倍。原版技能减免、装备修正与状态效果仍然生效。 |
| 挖掘产量倍率指数<br>`DigYieldScaling` | `3` | 0～3 | 服务器 | 按每镐移除的岩土量调节石头和矿石掉落，与挖掘消耗倍率的计算方式相同。设为 3 时产量与移除体积成正比，设为 1 时增幅较缓，设为 0 时每镐掉落始终沿用原版。小于默认挖掘半径的挖掘仍沿用原版掉落，最低不会减产，最高为默认挥镐的 100 倍。 |
| 还原地形时一并清除洞穴<br>`RemoveTerrainModificationsClearsCaves` | `On` | 开关 | 服务器 | 其他地形 MOD 若有「移除地形改动」工具（例如 Searica 的 AdvancedTerrainModifiers），开启后使用该工具时会一并清除此区域的洞穴，效果同 hearthbelow restore。关闭后工具只还原高度图，已挖出的洞穴会保留。还原区域会埋掉洞内建筑，请谨慎操作。 |
| 无支撑岩土坍落<br>`DropUnsupportedTerrain` | `On` | 开关 | 服务器 | 开启后，挥镐挖断支撑时，刚被切断的岩块会和其上的矿脉一起坍落。只检查落点周围 12 米，特别大的岩层会保留在原处，可能正是你的洞顶。 |
| 玩家最大挖掘半径<br>`MaxPlayerCarveRadius` | `3` | 1～8 | 服务器 | 玩家通过挖掘操作可选的最大半径（米）。该上限由管理员设定，掌管该区域的联机实例也会校验。调大后可以更快挖出大房间，但每镐要重新生成的地形网格也更多。 |

### 地下环境

`[World.HearthBelow.Underground]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 地下环境<br>`UndergroundEnvironment` | `Darklands_dark` | 文本 | 本机 | 进入深洞后应用的氛围和天气，过渡方式与原版地下城天气一样。配置管理器会列出原版 env 命令可用的环境，也可以手动填写 MOD 环境名。不区分大小写。留空可在地下继续使用外界天气。 |
| 地下环境生效深度<br>`UndergroundEnvironmentDepth` | `16` | 2～32 | 本机 | 从原始地表向下多少米后才应用洞穴氛围，浅洞和可直接走入的地下室仍像室外。默认 16 米恰好是青铜镐的深度上限，开始用铁镐深挖才会进入黑暗。 |
| 允许铺设地下地面<br>`UndergroundPainting` | `On` | 开关 | 服务器 | 允许用锄头在洞穴地面铺路或铺石。原版地表纹理从上方投影、不区分深度，洞穴内铺设的纹理也会出现在正上方的地表。需要保持地表干净时可关闭。 |
| 阻挡天气所需遮蔽比例<br>`CaveWeatherShelterCover` | `0.6` | 0.3～1 | 服务器 | 原版会发射 17 条射线检测遮蔽。达到此比例的射线被岩石挡住后，雨雪就无法到达该处。原版房屋要求 0.8。若雨雪深入洞内，可调低此值；若刚进洞口就完全挡住天气，可调高。 |
| 洞穴内屏蔽的天气粒子<br>`CaveWeatherParticles` | `rain,snow,sleet,hail,ash` | 文本 | 本机 | 填写要被头顶岩石阻挡的天气粒子名称片段，以逗号分隔。例如 Rain 环境包含 Rain、GroundMist、FogClouds 和 OceanMist，可借此只阻挡从天而降的雨，保留洞穴内的环境雾效。如果其他 MOD 的天气仍会进入地下，可在这里追加对应名称。 |

### 挖掘操作与预览

`[World.HearthBelow.DigControls]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 显示挖掘预览<br>`DigPreview` | `On`<br>整合包 `Off` | 开关 | 本机 | 在地面上投影下一镐的挖掘范围，大小和形状取当前设置。 |
| 奔跑时隐藏预览<br>`HidePreviewWhileRunning` | `On` | 开关 | 本机 | 奔跑时隐藏覆盖层，避免它随移动在脚下滑动；停下后立即恢复。 |
| 挖掘读数显示时长<br>`DigReadoutTimeout` | `4` | 0～30 | 本机 | 设置发生变化后，预览下方的文字保留多少秒再淡出。此项不影响预览本身。设为 0 时，持镐期间始终显示。 |
| 在读数中显示镐名<br>`DigReadoutToolName` | `Off` | 开关 | 本机 | 在挖掘读数中显示当前镐的名称，默认关闭。 |
| 切换挖掘预览<br>`ToggleDigPreview` | `LeftAlt + B` | 按键 | 本机 | 用此快捷键在游戏中开关预览。即使预览已关闭，此键也有效。开关状态会保存到下次游戏。 |
| 填充挖掘预览区域<br>`DigPreviewFill` | `On` | 开关 | 本机 | 给轮廓内的地面铺一层半透明颜色，使挖掘范围更容易辨认。 |
| 预览轮廓和落点颜色<br>`DigPreviewOutlineColor` | `RGBA(0.5059, 0.5804, 0.7059, 1)` | 颜色 | 本机 | 控制轮廓和落点标记的颜色。建议比填充色更亮，以便辨认。 |
| 预览中心填充不透明度<br>`DigPreviewFillCenterAlpha` | `0.1` | 0～1 | 本机 | 相对于填充色自身的 Alpha 值，预览区域中心的不透明比例。 |
| 预览边缘填充不透明度<br>`DigPreviewFillEdgeAlpha` | `0.42` | 0～1 | 本机 | 相对于填充色自身的 Alpha 值，预览区域边缘的不透明比例。高于中心时会呈现类似原版轮廓环的内淡外浓效果。 |
| 显示预览落点标记<br>`DigPreviewImpactMarker` | `On` | 开关 | 本机 | 挥镐前标出镐头预计击中地形的位置，与实际落点的误差约在 0.15 米内。 |
| 预览落点标记大小<br>`DigPreviewImpactMarkerSize` | `0.14` | 0.05～1 | 本机 | 设置落点标记的半径，单位为米。 |
| 显示挖掘预览轮廓<br>`DigPreviewOutline` | `On` | 开关 | 本机 | 沿预览边缘显示贴合地形表面的轮廓线。关闭预览填充后仍可显示轮廓。 |
| 挖掘预览填充颜色<br>`DigPreviewColor` | `RGBA(0.2392, 0.302, 0.4039, 1)` | 颜色 | 本机 | 设置挖掘预览的填充色。按住挖掘操作修饰键时会提高填充色的不透明度。 |
| 挖掘预览线宽<br>`DigPreviewLineWidth` | `0.03` | 0.01～0.3 | 本机 | 设置预览轮廓线的粗细，单位为米。 |
| 挖掘操作修饰键<br>`DigControlsModifier` | `LeftAlt` | 按键 | 本机 | 按住此键打开挖掘模式栏。按住期间，滚轮可调整范围，下列两个快捷键可切换形状和模式。目前仅支持键盘和鼠标。 |
| 切换挖掘形状<br>`CycleDigShape` | `Z` | 按键 | 本机 | 在球体和立方体之间切换挖掘形状。只在按住挖掘操作修饰键时生效。 |
| 切换挖掘模式<br>`CycleDigMode` | `V` | 按键 | 本机 | 在渐进和爆破模式之间切换。只在按住挖掘操作修饰键时生效。 |
| 挖掘大小调整步长<br>`DigSizeStep` | `0.2` | 0.1～2 | 本机 | 滚轮每滚一格调整的宽度，单位为米，与模式栏和读数显示的宽度一致。例如步长 0.2 会把 2.0 米依次调到 2.2、2.4 米。 |
| 已保存的挖掘半径<br>`SavedDigRadius` | `0` | 数值 | 本机 | 自动记忆，无独立菜单项。记录当前挖掘半径，下次游戏继续使用。0 表示尚未修改，将使用服务器设置的挖掘半径。 |
| 已保存的挖掘形状<br>`SavedDigShape` | `Cube` | Cube / Sphere | 本机 | 自动记忆，无独立菜单项。记录当前挖掘形状，下次游戏继续使用。 |
| 已保存的挖掘模式<br>`SavedDigMode` | `Gradual` | Gradual / Blast | 本机 | 自动记忆，无独立菜单项。记录当前挖掘模式，下次游戏继续使用。 |

### 低洼地水流

`[World.DryPits.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用低洼地水流<br>`Enabled` | `true` | 开关 | 服务器 | 水只能沿相通的地形流入低洼处。封闭的坑即使低于海平面也能保持干燥。关闭后立即恢复原版水面。 |

### 低洼地水流 · 进水

`[World.DryPits.Water]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 进水速度倍率<br>`FillSpeedMultiplier` | `1` | 0～10 | 服务器 | 由服务器控制已连通区域的进水速度。1 为正常速度，2 为两倍速度，0 暂停进水。调整速度不会改变最终水位。 |

### 低洼地水流 · 调试

`[World.DryPits.Debug]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 详细调试日志<br>`VerboseLog` | `false` | 开关 | 本机 | 当 AllInOne 日志级别允许输出信息时，在本地记录区块水位模式切换、新增水位记录和 drypits 命令输出。 |

<a id="t10"></a>

## 10 界面与便利

共 229 项　[返回分类目录](#index)

[时钟、视角与玩家名称](#g10-01) · [游戏窗口与翻译](#g10-02) · [生活便利](#g10-03) · [我的小界面 · 通用](#g10-04) · [我的小界面 · 信息 · 时钟](#g10-05) · [我的小界面 · 信息 · 天气预报](#g10-06)

[我的小界面 · 信息 · 天气预报 · 列表](#g10-07) · [我的小界面 · 信息 · 风向](#g10-08) · [我的小界面 · 信息 · 风向 · 列表](#g10-09) · [我的小界面 · 物品 · 弹药图标与数量](#g10-10) · [我的小界面 · 物品 · 可用材料数量](#g10-11) · [我的小界面 · 物品 · 制作 · 筛选](#g10-12)

[我的小界面 · 物品 · 制作 · 新品标记](#g10-13) · [我的小界面 · 物品 · 耐久度](#g10-14) · [我的小界面 · 物品 · 图标](#g10-15) · [我的小界面 · 物品 · 提示框](#g10-16) · [我的小界面 · 物品 · 品质](#g10-17) · [我的小界面 · 物品 · 品质 · 显示](#g10-18)

[我的小界面 · 物品栏](#g10-19) · [我的小界面 · 属性 · 主菜单](#g10-20) · [我的小界面 · 属性 · 角色](#g10-21) · [我的小界面 · 悬停 · 角色](#g10-22) · [我的小界面 · 悬停 · 生产设施](#g10-23) · [我的小界面 · 悬停 · 通用](#g10-24)

[我的小界面 · 环形菜单](#g10-25) · [我的小界面 · 悬停 · 可驯养生物](#g10-26) · [我的小界面 · 悬停 · 冶炼设施](#g10-27) · [我的小界面 · 悬停 · 箱子](#g10-28) · [我的小界面 · 悬停 · 箱子 · 内容](#g10-29) · [我的小界面 · 状态效果 · 地图 · 列表](#g10-30)

[我的小界面 · 状态效果 · 地图 · 列表元素](#g10-31) · [我的小界面 · 状态效果 · 地图 · 航行指示器](#g10-32) · [我的小界面 · 状态效果 · 无地图 · 列表](#g10-33) · [我的小界面 · 状态效果 · 无地图 · 列表元素](#g10-34) · [我的小界面 · 状态效果 · 无地图 · 航行指示器](#g10-35) · [我的小界面 · 信息 · 物品栏](#g10-36)

[我的小界面 · 信息 · 物品栏 · 颜色](#g10-37) · [我的小界面 · 聊天 · 物品链接](#g10-38) · [我的小界面 · 聊天 · 世界内文字](#g10-39)

<a id="g10-01"></a>

### 时钟、视角与玩家名称

`[Display]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 显示时钟<br>`ShowClock` | 关闭 | 开关 | 本机 | 在屏幕顶部显示游戏内的天数和时间。 |
| 时钟横向位置<br>`ClockX` | `0.5` | 0～1 | 本机 | 0 居左，0.5 居中，1 居右。 |
| 时钟纵向位置<br>`ClockY` | `0` | 0～1 | 本机 | 0 居上，1 居下。 |
| 时钟大小（%）<br>`ClockSize` | `100` | 50～200 | 本机 | 调整游戏内时钟文字的显示比例，100 为默认大小。 |
| 视野角度<br>`CameraFov` | `65` | 40～120 | 本机 | 调整游戏镜头的视野角度，原版为 65 度。 |
| 镜头最远距离（米）<br>`CameraMaxDistance` | `6` | 2～30 | 本机 | 限制镜头拉远的最大距离，原版为 6 米。 |
| 冥火之光驱雾范围（%）<br>`WispRange` | `100` | 50～500 | 服务器 | 100 为原版，200 为双倍驱雾范围。 |
| 受击时不闪红<br>`NoDamageFlash` | 关闭 | 开关 | 本机 | 受到攻击时屏幕不再闪红。 |
| 镜头晃动强度（%）<br>`CameraShakePercent` | `100` | 0～100 | 本机 | 100 为原版，0 关闭镜头晃动。 |

`[Display.Nameplates]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 玩家名称显示距离（米）<br>`PlayerNameplateDistance` | `10` | 10～500 | 本机 | 其他玩家的名字在此距离内显示。原版为 10 米，不改变敌人血条距离。 |

<a id="g10-02"></a>

### 游戏窗口与翻译

`[Display.Menu]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 重载游戏翻译<br>`ReloadTranslationsKey` | 未绑定 | 快捷键 | 本机 | 按下后重新读取游戏提示和对话框的翻译文件。留空则不绑定。 |
| 对话框不透明度<br>`WindowOpacity` | `0.8` | 0.3～1 | 本机 | 控制蓝图和传送列表的背景。0 为透明，1 为不透明，不改变 F1 面板。 |
| 大屏幕自动放大<br>`UiAutoScale` | 开启 | 开关 | 本机 | 屏幕大于 1080p 时，窗口和文字会相应放大。4K 下为两倍。 |
| 游戏窗口缩放（%）<br>`UiScalePercent` | `100` | 50～300 | 本机 | 调整蓝图、传送等游戏窗口的大小，和自动缩放叠加生效。 |

<a id="g10-03"></a>

### 生活便利

`[Comfort]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 可睡任意床<br>`SleepAnyBed` | 关闭 | 开关 | 服务器 | 可以按E睡在其他玩家的床上。在你自己的、非重生点的床上，按Shift+E睡觉不会改变重生点。能否睡觉的条件（夜晚、屋顶、火、附近无敌人）与原版相同。 |
| 跳过开场<br>`SkipIntro` | 关闭 | 开关 | 本机 | 新角色跳过女武神开场，直接出现在起始点。 |
| 自动门<br>`AutoDoors` | 关闭 | 开关 | 服务器 | 朝玩家建造的门走去时门会自动打开，离开后自动关闭。只会关闭你打开的门，有其他人在旁边时不会关闭。需要钥匙的门和地下城的门不受影响。 |
| 休息等待时间（秒）<br>`RestedDelay` | `20` | 0～20 | 服务器 | 满足休息条件后，等待多久获得休息效果。 |
| 穿过驯服的动物和召唤物<br>`PassThroughTamed` | 关闭 | 开关 | 服务器 | 不再撞上或卡在驯服的动物和召唤物（骷髅、灵魂召唤物）身上。其他模组的驯服动物同样适用。攻击和箭矢的命中不变。只影响你自己的角色。 |

<a id="g10-04"></a>

### 我的小界面 · 通用

`[Display.Interface.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 本机 | 仅控制本机的「我的小界面」。联机时，箱子改名、长按修理和加料等操作仍需服务器允许。 |
| 按钮按键不翻译<br>`NonlocalizedButtonKeys` | 开启 | 开关 | 本机 | 在当前键盘布局下，A-Z 按键不会被翻译。若在游戏内更改此项，需要等待一段时间，部分已缓存的本地化字符串才会被清除。 |
| 禁用小地图<br>`DisableMinimap` | 关闭 | 开关 | 本机 | 禁用小型小地图，但保留大地图可用。世界处于无地图模式时此项无效。 |
| 状态效果与天气预报位置修正<br>`StatusEffectsAndForecastPositionFix` | 开启 | 开关 | 本机 | 若在 1.0.11 版本之前没有改动过状态效果位置，则修正天气预报对应的状态效果列表位置。 |

<a id="g10-05"></a>

### 我的小界面 · 信息 · 时钟

`[Display.Interface.Info.Clock]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 显示天数<br>`ShowDay` | 开启 | 开关 | 本机 | 启用天数显示。 |
| 黎明时显示天数<br>`ShowDayAtDawn` | 开启 | 开关 | 本机 | 黎明时在屏幕中央显示天数提示。 |
| 显示时间<br>`ShowTime` | 开启 | 开关 | 本机 | 启用时间显示。 |
| 24 小时制<br>`TimeFormat24h` | 开启 | 开关 | 本机 | 以 HH:mm 格式显示时间 |
| 启用背景<br>`BackgroundEnabled` | 关闭 | 开关 | 本机 | 显示时钟背景 |
| 背景颜色<br>`BackgroundColor` | `#00000000` | 颜色 RGBA | 本机 | 时钟背景颜色。若不设置，则使用小地图的背景颜色。 |
| 内边距<br>`Padding` | `5` | 数值 | 本机 | 同时显示时间与天数时，文字的左右缩进 |
| 位置<br>`Position` | `(-140, -25)` | 二维坐标 | 本机 | 时钟对象的锚点位置 |
| 位置锚点<br>`PositionAnchor` | 右上 `TopRight` | 左上 `TopLeft`<br>顶部 `Top`<br>右上 `TopRight`<br>右侧 `Right`<br>右下 `BottomRight`<br>底部 `Bottom`<br>左下 `BottomLeft`<br>左侧 `Left`<br>居中 `Middle` | 本机 | 时钟对象的锚点 |
| 尺寸<br>`Size` | `(200, 25)` | 二维坐标 | 本机 | 时钟对象的宽度和高度 |
| 交换天数与时间<br>`SwapDayAndTime` | 关闭 | 开关 | 本机 | 交换天数与时间的显示位置 |
| 字体大小<br>`FontSize` | `0` | 数值 | 本机 | 若不设置，则取小地图小号生物群系标签的数值 |
| 字体颜色<br>`FontColor` | `#00000000` | 颜色 RGBA | 本机 | 若不设置，则取小地图小号生物群系标签的数值 |
| 时间类型<br>`TimeType` | 游戏时间 `GameTime` | 游戏时间 `GameTime`<br>模糊时间 `Fuzzy`<br>现实时间 `RealTime`<br>游戏时间与现实时间 `GameAndRealTime` | 本机 | 要显示的时间 |
| 模糊时间用词<br>`TimeFuzzyWords` | `午夜,凌晨,拂晓前,黎明,清晨,上午,正午,午后,下午,傍晚,夜晚,深夜` | 文本 | 本机 | 一天的长度会按所填词语的数量均分为若干时段。 |
| 游戏时间与现实时间的格式<br>`TimeFormatGameAndRealTime` | `{0} ({1})` | 文本 | 本机 | 同时显示游戏时间与现实时间时使用的格式。其中 {0} 为游戏时间，{1} 为现实时间。 |

<a id="g10-06"></a>

### 我的小界面 · 信息 · 天气预报

`[Display.Interface.Info.Forecast]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 本机 | 启用下次天气变化的显示。 |
| 启用天气背景<br>`WeatherBackgroundEnabled` | 关闭 | 开关 | 本机 | 显示天气预报背景 |
| 天气背景颜色<br>`WeatherBackgroundColor` | `#00000000` | 颜色 RGBA | 本机 | 天气预报背景颜色。若不设置，则使用小地图的背景颜色。 |
| 位置锚点<br>`PositionAnchor` | 右上 `TopRight` | 左上 `TopLeft`<br>顶部 `Top`<br>右上 `TopRight`<br>右侧 `Right`<br>右下 `BottomRight`<br>底部 `Bottom`<br>左下 `BottomLeft`<br>左侧 `Left`<br>居中 `Middle` | 本机 | 天气预报对象的锚点 |
| 位置<br>`Position` | `(-78, -255)` | 二维坐标 | 本机 | 天气预报对象的锚点位置 |
| 无地图模式下的位置<br>`PositionInNomap` | `(-78, -55)` | 二维坐标 | 本机 | 无地图模式下天气预报对象的锚点位置 |
| 尺寸<br>`Size` | `(75, 25)` | 二维坐标 | 本机 | 天气预报对象的宽度和高度 |
| 字体大小<br>`FontSize` | `0` | 数值 | 本机 | 若不设置，则取小地图小号生物群系标签的数值 |
| 字体颜色<br>`FontColor` | `#00000000` | 颜色 RGBA | 本机 | 若不设置，则取小地图小号生物群系标签的数值 |
| 文字内边距<br>`TextPadding` | `2` | 数值 | 本机 | 图标与文字之间的间距 |

<a id="g10-07"></a>

### 我的小界面 · 信息 · 天气预报 · 列表

`[Display.Interface.Info.Forecast.Lists]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 雨<br>`Rain` | `Rain,LightRain,MistlandsRain,SlimeRain` | 文本 | 本机 | 与「雨」环境关联的 m_psySystems 或 m_envObject 名称，用逗号分隔 |
| 雪<br>`Snow` | `SnowStorm` | 文本 | 本机 | 与「雪」环境关联的 m_psySystems 或 m_envObject 名称，用逗号分隔 |
| 雷暴<br>`Thunder` | `Thunder,MistlandsThunder,AshlandsThunder` | 文本 | 本机 | 与「雷暴」环境关联的 m_psySystems 或 m_envObject 名称，用逗号分隔 |
| 雾<br>`Mist` | `Mist,Ashlands_Misty` | 文本 | 本机 | 与「雾」环境关联的 m_psySystems 或 m_envObject 名称，用逗号分隔 |
| 灰烬雨<br>`AshRain` | `Ashlands_RainCinder,Ashlands_CinderRain` | 文本 | 本机 | 与「灰烬雨」环境关联的 m_psySystems 或 m_envObject 名称，用逗号分隔 |

<a id="g10-08"></a>

### 我的小界面 · 信息 · 风向

`[Display.Interface.Info.Winds]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 本机 | 启用后续风向的显示。 |
| 启用风向背景<br>`WindsBackgroundEnabled` | 开启 | 开关 | 本机 | 显示风向背景 |
| 风向背景颜色<br>`WindsBackgroundColor` | `#00000000` | 颜色 RGBA | 本机 | 风向背景颜色。若不设置，则使用小地图的背景颜色。 |
| 启用进度条<br>`ProgressEnabled` | 开启 | 开关 | 本机 | 显示风向进度 |
| 进度条颜色<br>`ProgressColor` | `#00000000` | 颜色 RGBA | 本机 | 风向进度颜色。若不设置，则使用小地图的背景颜色。 |
| 风向箭头颜色<br>`WindsArrowColor` | `#FFFFFFFF` | 颜色 RGBA | 本机 | 风向箭头颜色。 |
| 风向箭头最低不透明度<br>`MinimumWindArrowAlpha` | `0.5` | 数值 | 本机 | 风力最弱时箭头的不透明度。 |
| 按风力强度设置箭头不透明度<br>`SetWindArrowAlphaAsIntensity` | 开启 | 开关 | 本机 | 启用后，风力越弱，风向箭头越透明 |

<a id="g10-09"></a>

### 我的小界面 · 信息 · 风向 · 列表

`[Display.Interface.Info.Winds.List]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 风向箭头数量<br>`WindArrowsAmount` | `5` | 整数 | 本机 | 要预报的风的数量 |
| 排列方向<br>`Direction` | 从左到右 `LeftToRight` | 从右到左 `RightToLeft`<br>从左到右 `LeftToRight`<br>从上到下 `TopToBottom`<br>从下到上 `BottomToTop` | 本机 | 排列方向 |
| 间距<br>`Spacing` | `1` | 数值 | 本机 | 箭头之间的间距 |
| 位置锚点<br>`PositionAnchor` | 右上 `TopRight` | 左上 `TopLeft`<br>顶部 `Top`<br>右上 `TopRight`<br>右侧 `Right`<br>右下 `BottomRight`<br>底部 `Bottom`<br>左下 `BottomLeft`<br>左侧 `Left`<br>居中 `Middle` | 本机 | 风向对象的锚点 |
| 位置<br>`Position` | `(-180, -255)` | 二维坐标 | 本机 | 风向对象的锚点位置 |
| 尺寸<br>`Size` | `(119, 25)` | 二维坐标 | 本机 | 风向对象的宽度和高度 |
| 无地图模式风向箭头数量<br>`NomapWindArrowsAmount` | `5` | 整数 | 本机 | 要预报的风的数量 |
| 无地图模式排列方向<br>`NomapDirection` | 从左到右 `LeftToRight` | 从右到左 `RightToLeft`<br>从左到右 `LeftToRight`<br>从上到下 `TopToBottom`<br>从下到上 `BottomToTop` | 本机 | 排列方向 |
| 无地图模式间距<br>`NomapSpacing` | `1` | 数值 | 本机 | 箭头之间的间距 |
| 无地图模式位置<br>`NomapPosition` | `(-180, -55)` | 二维坐标 | 本机 | 无地图模式下风向对象的锚点位置 |
| 无地图模式尺寸<br>`NomapSize` | `(119, 25)` | 二维坐标 | 本机 | 风向对象的宽度和高度 |

<a id="g10-10"></a>

### 我的小界面 · 物品 · 弹药图标与数量

`[Display.Interface.Item.AmmoIconAndCount]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用弹药计数<br>`AmmoCountEnabled` | 开启 | 开关 | 本机 | 显示快捷栏武器可用的弹药数量与弹药图标。 |
| 弹药计数颜色<br>`AmmoCountColor` | `#00000000` | 颜色 RGBA | 本机 | 快捷栏武器可用弹药的颜色 |
| 弹药计数位置<br>`AmmoCountPosition` | `(0, -14)` | 二维坐标 | 本机 | 快捷栏武器可用弹药的位置 |
| 弹药计数字体大小<br>`AmmoCountFontSize` | `14` | 整数 | 本机 | 显示快捷栏武器可用的弹药数量与弹药图标。 |
| 弹药计数对齐方式<br>`AmmoCountAlignment` | 居中 `Center` | 左侧 `Left`<br>居中 `Center`<br>右侧 `Right`<br>两端对齐 `Justified`<br>分散对齐 `Flush`<br>几何居中 `Geometry` | 本机 | 快捷栏武器可用弹药的水平对齐方式 |
| 启用弹药图标<br>`AmmoIconEnabled` | 开启 | 开关 | 本机 | 显示快捷栏武器可用的弹药图标。 |
| 弹药图标位置<br>`AmmoIconPosition` | `(0, -40)` | 二维坐标 | 本机 | 快捷栏武器的弹药图标位置 |
| 弹药图标大小<br>`AmmoIconSize` | `(-10, -10)` | 二维坐标 | 本机 | 快捷栏武器的弹药图标 |
| 启用鱼饵图标<br>`BaitIconEnabled` | 开启 | 开关 | 本机 | 显示快捷栏武器可用的鱼饵数量与鱼饵图标。 |
| 启用鱼饵弹药<br>`BaitAmmoEnabled` | 开启 | 开关 | 本机 | 显示快捷栏武器可用的弹药数量与弹药图标。 |
| 启用蜜酒图标<br>`MeadIconEnabled` | 开启 | 开关 | 本机 | 显示快捷栏武器的蜜酒图标。 |

<a id="g10-11"></a>

### 我的小界面 · 物品 · 可用材料数量

`[Display.Interface.Item.AvailableResourcesAmount]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 本机 | 在材料需求列表中显示可用的制作材料数量（仅统计玩家物品栏）。 |
| 颜色<br>`Color` | `#ADD9E6FF` | 颜色 RGBA | 本机 | 可用材料数量的颜色。 |
| 批量制作<br>`Multicraft` | 关闭 | 开关 | 服务器 | 显示批量制作按钮。启用后接管批量制作模块的对应控件。 |
| 取消时停止批量制作<br>`StopMulticraftOnCancellation` | 开启 | 开关 | 服务器 | 若在完成前取消制作，则停止批量制作队列。手动取消总会停止队列。 |
| 批量制作按钮音效<br>`MulticraftButtonSounds` | 开启 | 开关 | 本机 | 用 +/- 按钮或鼠标滚轮更改批量制作数量时播放点击音效。 |

<a id="g10-12"></a>

### 我的小界面 · 物品 · 制作 · 筛选

`[Display.Interface.Item.Crafting.Filter]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 关闭 | 开关 | 本机 | 启用制作列表筛选。启用后接管批量制作模块的对应控件。 |
| 启用排序面板<br>`EnableSortingPanels` | 开启 | 开关 | 本机 | 启用制作列表的排序与筛选。 |
| 可制作配方优先<br>`CraftableRecipesFirst` | 开启 | 开关 | 本机 | 使用排序面板时，把可制作的配方排在不可用配方之上。各分组内保持所选顺序。 |

<a id="g10-13"></a>

### 我的小界面 · 物品 · 制作 · 新品标记

`[Display.Interface.Item.Crafting.NewMark]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 本机 | 在制作列表中标记新物品。 |
| 只显示可解锁项<br>`ShowOnlyUnlocks` | 开启 | 开关 | 本机 | 只显示制作后有可能解锁新配方的物品。<br>也就是被其他配方用到的物品。<br>关闭后，将显示角色尚不认识的所有物品。 |
| 文本<br>`Text` | `?` | 文本 | 本机 | 要显示的文本。 |
| 颜色<br>`Color` | `#FFA300FF` | 颜色 RGBA | 本机 | 文本颜色。 |
| 字体大小<br>`FontSize` | `16` | 数值 | 本机 | 文本大小。 |
| 字体样式<br>`FontStyle` | 粗体 `Bold` | 普通 `Normal`<br>粗体 `Bold`<br>斜体 `Italic`<br>下划线 `Underline`<br>小写 `LowerCase`<br>大写 `UpperCase`<br>小型大写字母 `SmallCaps`<br>删除线 `Strikethrough`<br>上标 `Superscript`<br>下标 `Subscript`<br>高亮 `Highlight` | 本机 | 文本样式。 |

<a id="g10-14"></a>

### 我的小界面 · 物品 · 耐久度

`[Display.Interface.Item.Durability]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 0 - 启用<br>`Enabled` | 开启 | 开关 | 本机 | 启用耐久度颜色。 |
| 1 - 完好<br>`Fine` | `#1EBA09FF` | 颜色 RGBA | 本机 | 耐久度 &gt; 75% 时的颜色。 |
| 2 - 磨损<br>`Worn` | `#BABA09FF` | 颜色 RGBA | 本机 | 耐久度 &gt; 50% 时的颜色。 |
| 3 - 危险<br>`AtRisk` | `#BA5909FF` | 颜色 RGBA | 本机 | 耐久度 &gt; 25% 时的颜色。 |
| 4 - 损坏<br>`Broken` | `#BA0909FF` | 颜色 RGBA | 本机 | 耐久度 ≥ 0% 时的颜色。 |

<a id="g10-15"></a>

### 我的小界面 · 物品 · 图标

`[Display.Interface.Item.Icon]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 图标大小<br>`IconScale` | `1` | 数值 | 本机 | 物品图标的相对大小大小。 |
| 已装备颜色<br>`EquippedColor` | `#00000000` | 颜色 RGBA | 本机 | 覆盖已装备物品的颜色。 |

<a id="g10-16"></a>

### 我的小界面 · 物品 · 提示框

`[Display.Interface.Item.Tooltip]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 本机 | 改进后的物品提示框。按住 Alt 可查看原始提示框 |
| 原始悬浮提示快捷键已启用<br>`OriginalTooltipShortcutEnabled` | 关闭 | 开关 | 本机 | 允许按住快捷键显示原始物品悬浮提示。 |
| 原始悬浮提示快捷键<br>`OriginalTooltipShortcut` | `LeftAlt` | 快捷键 | 本机 | 按住此快捷键显示原始物品悬浮提示。设为「无」以关闭该快捷键。 |
| 彩色数值<br>`ColoredNumbers` | 开启 | 开关 | 本机 | 提示框中的数值显示为橙色与黄色；关闭后为浅蓝色 |
| 配方说明最小字号<br>`RecipeDescriptionMinFontSize` | `9` | 数值 | 本机 | 缩小说明文字字号以显示更多行 |

<a id="g10-17"></a>

### 我的小界面 · 物品 · 品质

`[Display.Interface.Item.Quality]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 本机 | 以符号显示物品品质 |
| 符号<br>`Symbol` | `★` | 文本 | 本机 | 要显示的符号。 |
| 符号颜色<br>`SymbolColor` | `#FFA600FF` | 颜色 RGBA | 本机 | 符号颜色 |
| 符号大小<br>`SymbolSize` | `10` | 数值 | 本机 | 符号大小 |
| 最多符号数<br>`MaximumSymbols` | `8` | 整数 | 本机 | 最多显示的符号数量。 |
| 超过该等级后以数字显示品质<br>`NumericQualityAboveLevel` | `8` | 整数 | 本机 | 超过该等级时，在品质等级后追加一个符号（例如 9 ★）。最大符号数、行数与列数可能会让符号更早就停止重复。 |
| 最大行数<br>`MaximumRows` | `2` | 整数 | 本机 | 最多显示的行数。 |
| 最大列数<br>`MaximumColumns` | `4` | 整数 | 本机 | 最多显示的列数。 |
| 行间距<br>`SpaceBetweenLines` | `-35` | 数值 | 本机 | 行间距。 |
| 字符间距<br>`SpaceBetweenCharacters` | `8` | 数值 | 本机 | 字符间距。 |
| 忽略装备槽<br>`IgnoreEquipmentSlots` | 关闭 | 开关 | 本机 | 忽略由 AzuEPI 或 EaQS 添加的自定义装备槽。快捷槽中的物品仍会显示。 |
| 忽略所有自定义槽<br>`IgnoreAnyCustomSlot` | 关闭 | 开关 | 本机 | 忽略所显示物品栏行之外的所有自定义槽。 |

<a id="g10-18"></a>

### 我的小界面 · 物品 · 品质 · 显示

`[Display.Interface.Item.Quality.Display]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 1 级物品不显示品质<br>`HideQualityOnLvl1Items` | 关闭 | 开关 | 本机 | 物品等级为 1 时不显示其品质。 |
| 装备槽不显示品质<br>`HideQualityOnEquipmentSlots` | 关闭 | 开关 | 本机 | 物品位于装备槽时不显示品质。 |

<a id="g10-19"></a>

### 我的小界面 · 物品栏

`[Display.Interface.Inventory]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 动画速度<br>`AnimationSpeed` | `1` | 数值 | 本机 | 物品栏打开/关闭的动画速度 |
| 隐藏过长的堆叠数<br>`HideLongStacks` | 开启 | 开关 | 本机 | 最大堆叠数过长、在物品栏或快捷栏中显示不下时，将其隐藏 |
| 启用长按修理<br>`EnableRepairOnHold` | 开启 | 开关 | 服务器 | 在制作站按住键盘或手柄的交互键，即可修理全部物品并关闭制作站界面。还需要开启「悬停 · 生产设施 / 长按批量修理」。 |

<a id="g10-20"></a>

### 我的小界面 · 属性 · 主菜单

`[Display.Interface.Stats.MainMenu]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 在主菜单显示属性<br>`ShowStatsInMainMenu` | 开启 | 开关 | 本机 | 在主菜单显示角色统计。 |
| 在主菜单显示进阶属性<br>`ShowAdvancedStatsInMainMenu` | 开启 | 开关 | 本机 | 在主菜单显示角色进阶统计。 |
| 在主菜单显示全部属性<br>`ShowAllStatsInMainMenu` | 关闭 | 开关 | 本机 | 在主菜单显示角色全部统计。 |

<a id="g10-21"></a>

### 我的小界面 · 属性 · 角色

`[Display.Interface.Stats.Character]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 悬停护甲时显示角色属性<br>`ShowCharacterStatsOnArmorHover` | 开启 | 开关 | 本机 | 在护甲提示框中显示角色属性 |
| 悬停负重时显示角色当前效果<br>`ShowCharacterActiveEffectsOnWeightHover` | 开启 | 开关 | 本机 | 在负重提示框中显示角色当前效果 |

<a id="g10-22"></a>

### 我的小界面 · 悬停 · 角色

`[Display.Interface.Hover.Character]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 角色悬停<br>`CharacterHover` | 原版 `Vanilla` | 原版 `Vanilla`<br>百分比 `Percentage`<br>分秒倒计时 `MinutesSeconds`<br>进度条 `Bar` | 本机 | 幼崽成长所需总时间/百分比的格式。 |
| 显示幼崽成长<br>`ShowBabyGrowth` | 开启 | 开关 | 本机 | 显示幼崽的成长百分比/剩余时间。 |
| 显示后代<br>`ShowOffspring` | 开启 | 开关 | 本机 | 显示新后代的百分比/剩余时间。 |
| 显示蛋的孵化<br>`ShowEggHatching` | 开启 | 开关 | 本机 | 显示蛋孵化的百分比/剩余时间。 |
| 显示爱意值<br>`ShowLovePoints` | 开启 | 开关 | 本机 | 显示生物拥有的爱意值（怀孕的可能性）。 |

<a id="g10-23"></a>

### 我的小界面 · 悬停 · 生产设施

`[Display.Interface.Hover.Stations]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用发酵桶悬停<br>`FermenterHoverEnabled` | 开启 | 开关 | 本机 | 启用发酵桶的悬停文字。 |
| 启用植物悬停<br>`PlantsHoverEnabled` | 开启 | 开关 | 本机 | 启用植物的悬停文字。 |
| 启用可采集物悬停<br>`PickablesHoverEnabled` | 开启 | 开关 | 本机 | 启用可采集物的悬停文字。 |
| 启用烹饪架悬停<br>`CookingStationsHoverEnabled` | 开启 | 开关 | 本机 | 启用烹饪架的悬停文字。 |
| 启用蜂箱悬停<br>`BeeHiveHoverEnabled` | 开启 | 开关 | 本机 | 启用蜂箱的悬停文字。 |
| 发酵桶悬停<br>`FermenterHover` | 原版 `Vanilla` | 原版 `Vanilla`<br>百分比 `Percentage`<br>分秒倒计时 `MinutesSeconds`<br>进度条 `Bar` | 本机 | 发酵桶的悬停文字。 |
| 植物悬停<br>`PlantsHover` | 原版 `Vanilla` | 原版 `Vanilla`<br>百分比 `Percentage`<br>分秒倒计时 `MinutesSeconds`<br>进度条 `Bar` | 本机 | 植物的悬停文字。 |
| 可采集物悬停<br>`PickablesHover` | 原版 `Vanilla` | 原版 `Vanilla`<br>百分比 `Percentage`<br>分秒倒计时 `MinutesSeconds`<br>进度条 `Bar` | 本机 | 可采集物的悬停文字。 |
| 烹饪架悬停<br>`CookingStationsHover` | 原版 `Vanilla` | 原版 `Vanilla`<br>百分比 `Percentage`<br>分秒倒计时 `MinutesSeconds`<br>进度条 `Bar` | 本机 | 烹饪架的悬停文字。 |
| 蜂箱悬停<br>`BeeHiveHover` | 原版 `Vanilla` | 原版 `Vanilla`<br>百分比 `Percentage`<br>分秒倒计时 `MinutesSeconds`<br>进度条 `Bar` | 本机 | 蜂箱的悬停文字。 |
| 蜂箱显示总计<br>`BeeHiveShowTotal` | 开启 | 开关 | 本机 | 显示蜂箱所需的总时间/百分比。 |
| 启用树墩悬停<br>`StumpHoverEnabled` | 开启 | 开关 | 本机 | 安装 Advize_StumpsRegrow 后，启用树墩的悬停文字。 |
| 树墩悬停<br>`StumpHover` | 原版 `Vanilla` | 原版 `Vanilla`<br>百分比 `Percentage`<br>分秒倒计时 `MinutesSeconds`<br>进度条 `Bar` | 本机 | 树墩的悬停文字。 |
| 长按批量修理<br>`HoldToMassRepair` | 开启 | 开关 | 服务器 | 开启「物品栏 / 启用长按修理」后，允许长按交互键批量修理。支持键盘与手柄的交互键。 |

<a id="g10-24"></a>

### 我的小界面 · 悬停 · 通用

`[Display.Interface.Hover.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 悬停文字宽度<br>`HoverTextWidth` | `500` | 200～1000 | 本机 | 显示在准星旁的悬停文字宽度。 |

<a id="g10-25"></a>

### 我的小界面 · 环形菜单

`[Display.Interface.RadialMenu]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 初始光标距离<br>`InitialCursorDistance` | `0.5` | 0～2 | 本机 | 鼠标光标在「环形菜单中心（ElementInfo 标题位置）到初始选中的环形元素」这条连线上的位置。0 为环心，1 为选中元素，2 为选中元素距离的两倍。 |
| 显示环形菜单提示<br>`ShowRadialMenuHint` | 开启 | 开关 | 本机 | 当悬停的对象当前可以通过其上下文环形菜单接收物品时，在悬停文字中显示「打开环形菜单」这一操作。 |
| 悬停时屏蔽默认环形菜单<br>`SuppressDefaultRadialWhileHovering` | 关闭 | 开关 | 本机 | 显示悬停提示时，即使上下文环形菜单尚未打开，也会屏蔽游戏的默认环形菜单。 |
| 发酵桶物品选择<br>`FermenterItemSelection` | 开启 | 开关 | 服务器 | 为发酵桶启用上下文环形物品选择，并且只显示所悬停发酵桶接受的蜜酒原浆。 |
| 护盾生成器物品选择<br>`ShieldGeneratorItemSelection` | 开启 | 开关 | 服务器 | 为护盾生成器启用上下文环形物品选择，并且只显示所悬停生成器接受的燃料。 |
| 使用原生物品查找<br>`UseNativeItemSearch` | 关闭 | 开关 | 服务器 | 使用英灵神殿原生的 IHasHoverMenu/IHasHoverMenuExtended 物品查找方法，而不是 My Little UI 仅限物品栏、无副作用的查找。My Little UI 无法保证被其他 MOD 修补过的方法仍然没有副作用；启用此项即表示接受它们的行为，可能导致物品丢失或其他兼容性问题。仅当服务器/整合包明确要求使用原生查找时才启用。 |

<a id="g10-26"></a>

### 我的小界面 · 悬停 · 可驯养生物

`[Display.Interface.Hover.Tameable]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 可驯养生物悬停<br>`TameableHover` | 原版 `Vanilla` | 原版 `Vanilla`<br>百分比 `Percentage`<br>分秒倒计时 `MinutesSeconds`<br>进度条 `Bar` | 本机 | 驯服或保持饱食所需总时间/百分比的格式。 |
| 显示驯服时间<br>`ShowTimeToTame` | 开启 | 开关 | 本机 | 显示驯服所需的总时间/百分比。 |
| 显示饱食保持时间<br>`ShowTimeToStayFed` | 开启 | 开关 | 本机 | 显示保持饱食所需的总时间/百分比。 |

<a id="g10-27"></a>

### 我的小界面 · 悬停 · 冶炼设施

`[Display.Interface.Hover.Smelters]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 显示预计时间<br>`ShowEstimatedTime` | 开启 | 开关 | 本机 | 显示冶炼类站点（木炭窑、熔炉等，含非原版）的预计完成时间。 |
| 始终显示燃料与物品<br>`AlwaysShowFuelAndItem` | 开启 | 开关 | 本机 | 在燃料槽与矿石槽上都显示当前冶炼的物品与已装燃料。 |
| 显示排队物品<br>`ShowQueuedItems` | 开启 | 开关 | 本机 | 显示当前正在冶炼的排队物品。只有一件物品待冶炼时不显示该列表。 |
| 长按 E 添加多个物品<br>`HoldEToAddSeveralItems` | 开启 | 开关 | 服务器 | 长按 E 可更快地添加多个物品。添加数量不能超过站点容量。 |

<a id="g10-28"></a>

### 我的小界面 · 悬停 · 箱子

`[Display.Interface.Hover.Chests]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用自定义名称<br>`EnableCustomNames` | 开启 | 开关 | 服务器 | 启用箱子的自定义名称。 |
| 悬停物品格式<br>`HoverItemsFormat` | 原版 `Vanilla` | 原版 `Vanilla`<br>百分比 `Percentage`<br>已用格数 / 总格数 `ItemsMaxRoom`<br>空余格数 `FreeSlots` | 本机 | 悬停时显示的箱子物品详情格式。 |
| 悬停名称格式<br>`HoverNameFormat` | 类型在前，名称在后 `TypeThenCustomName` | 原版 `Vanilla`<br>自定义名称 `CustomName`<br>类型在前，名称在后 `TypeThenCustomName`<br>名称在前，类型在后 `CustomNameThenType` | 本机 | 悬停时显示的箱子名称格式。 |
| 悬停时显示重命名提示<br>`ShowRenameHintInHover` | 开启 | 开关 | 本机 | 显示重命名的快捷键提示。隐藏它可以让界面更清爽。 |
| 悬停时显示长按堆叠提示<br>`ShowHoldToStackHintInHover` | 开启 | 开关 | 本机 | 显示长按堆叠的提示。隐藏它可以让界面更清爽。 |

<a id="g10-29"></a>

### 我的小界面 · 悬停 · 箱子 · 内容

`[Display.Interface.Hover.Chests.Content]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用箱子内容显示<br>`EnableChestContent` | 关闭 | 开关 | 本机 | 对准有权访问的箱子时，在交互提示下方列出箱内物品。默认关闭，单机和联机均由每位玩家独立开关。 |
| 显示行数<br>`LinesToShow` | `11` | 整数 | 本机 | 要显示的行数。 |
| 排序方式<br>`SortingType` | 格子位置 `Position` | 格子位置 `Position`<br>名称 `Name`<br>重量 `Weight`<br>数量 `Amount`<br>价值 `Value` | 本机 | 排序方式。「位置」表示按物品在箱子网格中的位置排序。 |
| 排序方向<br>`SortingDirection` | 升序 `Asc` | 升序 `Asc`<br>降序 `Desc` | 本机 | 排序方向。 |
| 条目格式<br>`EntryFormat` | `{1} {0}` | 文本 | 本机 | {0} 表示物品名称，{1} 表示总数量。 |
| 条目数量颜色<br>`EntryAmountColor` | `#FFFF0099` | 颜色 RGBA | 本机 | 数量的颜色 |
| 条目名称颜色<br>`EntryItemNameColor` | `#BFBFBF99` | 颜色 RGBA | 本机 | 物品名称的颜色 |

<a id="g10-30"></a>

### 我的小界面 · 状态效果 · 地图 · 列表

`[Display.Interface.StatusEffects.Map.List]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enable` | 开启 | 开关 | 本机 | 允许重新定位状态效果列表。 |
| 位置<br>`Position` | `(-170, -265)` | 二维坐标 | 本机 | 列表的锚定位置。 |
| 排列方向<br>`Direction` | 从上到下 `TopToBottom` | 从右到左 `RightToLeft`<br>从左到右 `LeftToRight`<br>从上到下 `TopToBottom`<br>从下到上 `BottomToTop` | 本机 | 排列方向 |
| 间距<br>`Spacing` | `8` | 整数 | 本机 | 状态效果之间的间距 |

<a id="g10-31"></a>

### 我的小界面 · 状态效果 · 地图 · 列表元素

`[Display.Interface.StatusEffects.Map.ListElement]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用自定义元素<br>`CustomElementEnabled` | 开启 | 开关 | 本机 | 启用横向的状态效果元素。 |
| 尺寸<br>`Size` | `32` | 整数 | 本机 | 纵向胶囊的尺寸 |

<a id="g10-32"></a>

### 我的小界面 · 状态效果 · 地图 · 航行指示器

`[Display.Interface.StatusEffects.Map.SailingIndicator]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 本机 | 允许修改航行指示器。 |
| 船帆动力指示器位置<br>`SailPowerIndicatorPosition` | `(-350, -290)` | 二维坐标 | 本机 | 船帆大小与船舵指示器的位置 |
| 船帆动力指示器大小<br>`SailPowerIndicatorScale` | `1` | 数值 | 本机 | 船帆大小与船舵指示器的大小 |
| 风向指示器位置<br>`WindIndicatorPosition` | `(-350, -140)` | 二维坐标 | 本机 | 风向指示器（船只朝向与风向）的位置 |
| 风向指示器大小<br>`WindIndicatorScale` | `1` | 数值 | 本机 | 调整船只风向罗盘大小。倍率 1 对应原版大小的 85%。 |

<a id="g10-33"></a>

### 我的小界面 · 状态效果 · 无地图 · 列表

`[Display.Interface.StatusEffects.Nomap.List]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enable` | 开启 | 开关 | 本机 | 允许重新定位状态效果列表。 |
| 位置<br>`Position` | `(-170, -70)` | 二维坐标 | 本机 | 列表的锚定位置。 |
| 排列方向<br>`Direction` | 从上到下 `TopToBottom` | 从右到左 `RightToLeft`<br>从左到右 `LeftToRight`<br>从上到下 `TopToBottom`<br>从下到上 `BottomToTop` | 本机 | 排列方向 |
| 间距<br>`Spacing` | `10` | 整数 | 本机 | 状态效果之间的间距 |

<a id="g10-34"></a>

### 我的小界面 · 状态效果 · 无地图 · 列表元素

`[Display.Interface.StatusEffects.Nomap.ListElement]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用自定义元素<br>`CustomElementEnabled` | 开启 | 开关 | 本机 | 启用横向的状态效果元素。 |
| 尺寸<br>`Size` | `36` | 整数 | 本机 | 纵向胶囊的尺寸 |

<a id="g10-35"></a>

### 我的小界面 · 状态效果 · 无地图 · 航行指示器

`[Display.Interface.StatusEffects.Nomap.SailingIndicator]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 本机 | 允许修改航行指示器。 |
| 船帆动力指示器位置<br>`SailPowerIndicatorPosition` | `(-350, -320)` | 二维坐标 | 本机 | 船帆大小与船舵指示器的位置 |
| 船帆动力指示器大小<br>`SailPowerIndicatorScale` | `1.1` | 数值 | 本机 | 船帆大小与船舵指示器的大小 |
| 风向指示器位置<br>`WindIndicatorPosition` | `(-350, -170)` | 二维坐标 | 本机 | 风向指示器（船只朝向与风向）的位置 |
| 风向指示器大小<br>`WindIndicatorScale` | `1.1` | 数值 | 本机 | 调整船只风向罗盘大小。倍率 1 对应原版大小的 85%。 |

<a id="g10-36"></a>

### 我的小界面 · 信息 · 物品栏

`[Display.Interface.Info.Inventory]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 显示当前负重<br>`ShowCurrentWeight` | 开启 | 开关 | 本机 | 启用负重显示（当前 / 上限）。 |
| 显示当前槽位<br>`ShowCurrentSlots` | 开启 | 开关 | 本机 | 启用槽位显示（已用 / 上限）。 |
| 负重背景<br>`WeightBackground` | `#00000080` | 颜色 RGBA | 本机 | 负重区块背景的颜色 |
| 槽位背景<br>`SlotsBackground` | `#00000080` | 颜色 RGBA | 本机 | 槽位区块背景的颜色 |
| 显示距离超重的剩余负重<br>`ShowWeightLeftUntilEncumbered` | 关闭 | 开关 | 本机 | 反转负重数值：显示在超重之前还能携带多少重量。 |
| 显示已占用的槽位<br>`ShowSlotsSpaceTaken` | 关闭 | 开关 | 本机 | 反转槽位数值：显示已占用的空间。 |
| 负重位置锚点<br>`WeightPositionAnchor` | 左下 `BottomLeft` | 左上 `TopLeft`<br>顶部 `Top`<br>右上 `TopRight`<br>右侧 `Right`<br>右下 `BottomRight`<br>底部 `Bottom`<br>左下 `BottomLeft`<br>左侧 `Left`<br>居中 `Middle` | 本机 | 元素的锚点 |
| 槽位位置锚点<br>`SlotsPositionAnchor` | 左下 `BottomLeft` | 左上 `TopLeft`<br>顶部 `Top`<br>右上 `TopRight`<br>右侧 `Right`<br>右下 `BottomRight`<br>底部 `Bottom`<br>左下 `BottomLeft`<br>左侧 `Left`<br>居中 `Middle` | 本机 | 元素的锚点 |
| 负重位置<br>`WeightPosition` | `(62, 332)` | 二维坐标 | 本机 | 相对锚点的 anchoredPosition |
| 槽位位置<br>`SlotsPosition` | `(62, 265)` | 二维坐标 | 本机 | 相对锚点的 anchoredPosition |
| 负重字体颜色<br>`WeightFontColor` | `#FFD800FF` | 颜色 RGBA | 本机 | 字体颜色。 |
| 槽位字体颜色<br>`SlotsFontColor` | `#FFD800FF` | 颜色 RGBA | 本机 | 字体颜色。 |

<a id="g10-37"></a>

### 我的小界面 · 信息 · 物品栏 · 颜色

`[Display.Interface.Info.Inventory.Colors]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 1 - 完好<br>`Fine` | `#1EBA09FF` | 颜色 RGBA | 本机 | 数量 &lt; 50% 时的颜色。 |
| 2 - 一半<br>`Half` | `#BABA09FF` | 颜色 RGBA | 本机 | 数量 &gt; 50% 时的颜色。 |
| 3 - 较多<br>`ALot` | `#BA5909FF` | 颜色 RGBA | 本机 | 数量 &gt; 75% 时的颜色。 |
| 4 - 满<br>`Full` | `#BA0909FF` | 颜色 RGBA | 本机 | 数量 ≥ 100% 时的颜色。 |

<a id="g10-38"></a>

### 我的小界面 · 聊天 · 物品链接

`[Display.Interface.Chat.ItemLinks]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 开启 | 开关 | 服务器 | 在聊天中启用已汉化的物品链接。 |
| 物品链接修饰键<br>`LinkItemModifier` | `LeftAlt` | 快捷键 | 本机 | 按住此快捷键并点击物品栏中的物品，即可将其作为已汉化的物品链接发送到普通聊天。设为「无」可禁用该快捷键。 |
| 查看聊天修饰键<br>`HoldToInspectChatModifier` | `LeftAlt + LeftControl` | 快捷键 | 本机 | 按住此快捷键可保持聊天可见、解锁鼠标光标并禁止镜头转动，以便查看物品链接的提示框。设为「无」可禁用聊天查看。 |
| 链接颜色<br>`LinkColor` | `#FFBF00FF` | 颜色 RGBA | 本机 | 聊天链接中已汉化物品名称的颜色。 |
| 括号颜色<br>`BracketsColor` | `#FFBF00FF` | 颜色 RGBA | 本机 | 物品链接两侧方括号的颜色。 |
| 文字样式<br>`TextStyle` | 下划线 `Underline` | 无 `None`<br>粗体 `Bold`<br>斜体 `Italic`<br>下划线 `Underline` | 本机 | 物品链接的文字样式。粗体、斜体与下划线可以叠加。 |

<a id="g10-39"></a>

### 我的小界面 · 聊天 · 世界内文字

`[Display.Interface.Chat.InworldText]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用<br>`Enabled` | 关闭 | 开关 | 本机 | 启用对世界内浮动文字的修改。 |
| 默认字体颜色<br>`DefaultFontColor` | `#FFFFFFFF` | 颜色 RGBA | 本机 | 字体颜色。 |
| 密语字体颜色<br>`WhisperFontColor` | `#FFFFFFBF` | 颜色 RGBA | 本机 | 字体颜色。 |
| 呼喊字体颜色<br>`ShoutFontColor` | `#FFEB04FF` | 颜色 RGBA | 本机 | 字体颜色。 |
| 标记字体颜色<br>`PingFontColor` | `#99B2FFFF` | 颜色 RGBA | 本机 | 字体颜色。 |
| 标记文字<br>`PingText` | `标记` | 文本 | 本机 | 标记文字。 |
| 添加更深的衬底<br>`AddADarkerBackking` | 开启 | 开关 | 本机 | 为呼喊与标记添加更深的衬底，让文字更清晰。 |
| 衬底加深程度<br>`DarkerBackkingIntensity` | `0.8` | 数值 | 本机 | 加深元素的不透明度。 |

<a id="t11"></a>

## 11 成就

共 9 项　[返回分类目录](#index)

[启用与进度统计](#g11-01) · [作弊标记](#g11-02) · [成就面板](#g11-03)

<a id="g11-01"></a>

### 启用与进度统计

`[Achievements.General]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 启用成就支持<br>`Enabled` | 开启 | 开关 | 服务器 | 允许记录模组游戏的成就进度。关闭不会撤销已写入的进度和标记修改。 |

`[Achievements.Achievements]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 补录成就统计<br>`BackfillAchievementStats` | 开启 | 开关 | 服务器 | 加载角色时依据已有记录补齐可恢复的成就进度，不会直接解锁所有成就。 |
| 保留最佳纪录<br>`KeepBestStats` | 开启 | 开关 | 服务器 | 防止最高生存天数等历史最佳值被较低的当前数值覆盖。 |
| 仅统计原版条件<br>`VanillaOnlyRequirements` | 关闭 | 开关 | 服务器 | 计算成就需求时排除模组额外添加的内容。 |

<a id="g11-02"></a>

### 作弊标记

`[Achievements.CheatFlags]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 清除角色作弊标记<br>`ClearCharacterCheatFlag` | 开启 | 开关 | 服务器 | 加载角色时清除已有标记，会改变角色存档。退服不会撤销已保存的修改。 |
| 忽略世界作弊标记<br>`IgnoreWorldCheatFlag` | 开启 | 开关 | 服务器 | 判断成就资格时不因世界标记而阻止进度，不会删除世界设置。 |
| 清除物品作弊标记<br>`ClearItemCheatFlagOnLoad` | 开启 | 开关 | 服务器 | 加载物品时清除已有标记，后续存档会保留修改。 |

<a id="g11-03"></a>

### 成就面板

`[Achievements.AchievementsPanel]`

| 配置名称与键名 | 默认值 | 取值 | 联机 | 说明 |
| --- | --- | --- | --- | --- |
| 显示全部达成条件<br>`ShowAllRequirements` | 关闭 | 开关 | 本机 | 在成就面板中展开未隐藏的成就条件与进度，只改变显示。 |
| 显示隐藏成就<br>`ShowSecretAchievements` | 关闭 | 开关 | 本机 | 在面板中显示隐藏成就的真实名称与说明，可能提前透露游戏内容。 |

<a id="files"></a>

## 外部规则文件

以下路径相对于 `BepInEx/config/`。传送相关 YAML 与 F1 互通，同一选项只在主表统计一次。单机玩家和房主在本机维护服务器文件，专服由服主管理。

| 文件 | 联机归属 | 用途与修改方式 |
| --- | --- | --- |
| `Anonymous.AllInOne.defaults.cfg` | 各端安装预设 | 首次载入的默认值，已有设置优先。见[预设差异](#presets)。 |
| `Anonymous.AllInOne.cfg` | 按主表区分 | 主配置文件。专服定期检查文件变动，需重启的项目按说明生效。 |
| `Anonymous.AllInOne.transport.server.yml` | 服务器 | 友方、坐骑、敌对生物的范围、名单、门规则和落点。见[生物传送](Features/Taming/Transport/README.md)。 |
| `Anonymous.AllInOne.transport.player.yml` | 本机 | 选择随行的友方和坐骑，个人筛选只能缩小服务器允许的范围。 |
| `Anonymous.AllInOne.carts.server.yml`、`Anonymous.AllInOne.carts.player.yml` | 前者服务器，后者本机 | 板车的出入口、搜索、落点和个人随行选择。 |
| `Anonymous.AllInOne.boats.server.yml`、`Anonymous.AllInOne.boats.player.yml` | 前者服务器，后者本机 | 船只传送限制、停靠位置及个人选择。 |
| `Anonymous.AllInOne.{transport,carts,boats}.draft.yml` | 本机草稿 | 花括号内三选一。在 F1 导出对应模块的规则后编辑，提交后由服务器校验权限和版本。 |
| `Azumatt.AzuAutoStore.yml` | 服务器 | 按容器预制体设置地面物品收集范围和排除规则。见[收集规则](Features/Storage/Logistics/GroundRules.cs)。 |
| `Anonymous.AllInOne.Reclaim.yml` | 服务器 | 按物品组、背包、工作台和容器设置回收规则。见[文件示例](Features/Crafting/Recycling/Resources/Example.yml)。 |
| `AllInOne/Flora/ExtraResources.json` | 服务器 | 启用扩展资源后生成示例。多个 JSON 对象用半角分号分隔，预制体名称不可重复。 |
| `Anonymous.AllInOne.Encyclopedia.blacklist.txt` | 服务器 | 物品图鉴黑名单。 |
| `Anonymous.AllInOne.Encyclopedia.favourites.txt` | 本机 | 个人图鉴收藏。 |
| `AllInOne/Languages/zh.json`、`AllInOne/Languages/en.json` | 本机 | 可选的译文覆盖，保留原词条的格式符和游戏占位符。 |
| `AllInOne/MapPins.txt` | 本机 | 可选的地图标记导入文件。 |

旧版独立模组的配置导入条件见[迁移说明](Modules.md)。蓝图、角色进度和收藏等数据路径另见[配置与数据](README.md#配置与数据)。

<a id="fields"></a>

## 结构化配置字段

本节展开主表中的 JSON 配置与外部规则文件。字段使用原始拼写，尖括号标出需要替换的预制体名或编号。

### 回收、自动收集与扩展种植

| 文件 | 字段 | 含义 |
| --- | --- | --- |
| 回收、自动收集 | `groups` | 定义物品组名与预制体列表，供筛选规则引用。 |
| 回收 | `inventory`、`reclaiming`、`containers.<容器>` | 分别指定背包、工作台、特定容器的回收规则。 |
| 回收 | `exclude`、`includeOverride` | 在对应规则中列出排除项与例外。例外优先，可用物品或组名。 |
| 回收 | `reclaiming.recycleRates` | 按物品或物品组覆盖回收比例。 |
| 自动收集 | `<容器>.range` | 容器的收集半径，0～50 米。 |
| 自动收集 | `<容器>.exclude`、`<容器>.includeOverride` | 排除指定物品或组。例外列表按单个物品预制体填写。 |
| 扩展种植 | `prefabName`、`groundOnly` | 要放置的预制体及是否只能种在地上。以 `PE_Fake` 开头的示例会被跳过。 |
| 扩展种植 | `resourceName`、`resourceCost` | 消耗的材料及其数量，数量须大于 0。 |
| 扩展种植 | `pieceName`、`pieceDescription` | 建造菜单中的名称与说明。省略时使用预制体名和空说明。 |

### 生物驯养

`[Taming.General]` 的 `CreatureOverrides` 使用预制体 ID 作键。可用半角逗号组合多个 ID，用 `*` 设置通用值。按[每种生物的内置规则](Features/Taming/Domestication/TameDefaults.cs)应用通用值，再应用指定生物的覆盖值。修改后重启游戏或专服。

| 字段 | 含义 |
| --- | --- |
| `commandable`、`hostileToSelf`、`removeTameable` | 是否可下令、是否对同类敌对、是否移除可驯服属性。 |
| `tamingTime`、`fedDuration` | 驯服所需时间与饱食时长，单位为秒。 |
| `consumeItems`、`consumeRange` | 食物预制体列表和进食距离。 |
| `consumeSearchInterval`、`consumeSearchRange` | 寻找食物的间隔和距离。 |
| `procreation`、`maxCreatures` | 是否允许繁殖及附近生物数量上限。 |
| `pregnancyChance`、`pregnancyDuration`、`growTime` | 怀孕概率、孕期和幼体成长时间。 |
| `offspringOverwrite`、`offspringName`、`offspringPrefab` | 是否覆盖后代设置、幼体名称和预制体。 |
| `size`、`followDistMulti`、`specialGroup` | 尺寸、跟随距离倍率和特殊分组。 |
| `egg`、`requiredWorldKeys`、`trade` | 蛋与孵化参数、要求的世界标记、招募消耗。招募条目使用 `物品ID:数量`。 |

### 建造部件、传送门与制作配方

| 配置位置 | 字段 | 含义 |
| --- | --- | --- |
| [逐件设置](Features/Building/Pieces/PieceRules.cs) · `Overrides` | `Enabled`、`CreativeMode`、`AllowedInDungeons` | 是否启用部件、是否受创造模式限制、能否在地牢放置。建议用 F1 的逐件编辑器保存完整规则。 |
| 逐件设置 | `PieceTable`、`Category`、`CraftingStation`、`Requirements` | 建造表、分类、制作站和材料。材料条目使用 `物品ID,数量`，各条之间用半角分号分隔。 |
| 逐件设置 | `ClipEverything`、`ClipGround`、`PlacementPatch`、`OffsetPatch`、`X`、`Y`、`Z` | 穿插、与地面重叠、放置修正、偏移修正及三个方向的偏移量。 |
| 生物传送 · `TeleportPortalsRules` | `Id`、`Priority`、`Source.Tags`、`Source.Prefabs` | JSON 数组中的规则名、优先级和出发门匹配条件。数字小的优先，同级按数组顺序。 |
| 生物传送 | `Allow`、`Deny` | 允许和拒绝的生物列表。拒绝优先。 |
| [箭袋与箭矢配方](Features/Combat/Archery/Assets/BetterArcheryRecipes.json) · `Rules` | `recipes`、`name`、`enabled`、`item`、`amount` | 配方数组中每条记录的唯一名称、开关、产物和数量。 |
| 箭袋与箭矢配方 | `craftingStation`、`repairStation`、`minStationLevel`、`resources` | 制作站、维修站、最低等级与材料列表。每种材料填 `item` 和 `amount`。 |

### 世界生物生成

`[World.Spawning]` 的 `Rules` 以 `WorldSpawner.<编号>` 为键。已有编号在原规则上覆盖字段，新编号追加规则。参见[内置示例](Features/World/WorldSpawns.json)和[字段定义](Features/World/WorldSpawns.cs)。

| 字段 | 含义 |
| --- | --- |
| `TemplateEnabled`、`Enabled`、`Name`、`PrefabName` | 是否应用该模板、是否启用生成、规则名称与生物预制体。 |
| `Biomes`、`BiomeArea`、`RequiredGlobalKey`、`RequiredEnvironments` | 生物群系、区域类型、世界标记和环境限制。 |
| `SpawnDuringDay`、`SpawnDuringNight`、`SpawnInForest`、`SpawnOutsideForest` | 允许白天、夜间、林内和林外生成。 |
| `SpawnChance`、`SpawnInterval`、`MaxSpawned`、`HuntPlayer` | 生成概率（%）、间隔（秒）、数量上限和是否追踪玩家。 |
| `GroupSizeMin`、`GroupSizeMax`、`GroupRadius` | 每组数量的上下限与组内分布半径。 |
| `LevelMin`、`LevelMax`、`LevelUpChance`、`LevelUpMinCenterDistance` | 等级上下限、升级概率和允许升级所需的最小离世界中心距离。 |
| `ConditionAltitudeMin`、`ConditionAltitudeMax`、`ConditionTiltMin`、`ConditionTiltMax` | 海拔及坡度范围。 |
| `OceanDepthMin`、`OceanDepthMax`、`GroundOffset` | 水深范围及相对地面的生成高度。 |
| `SpawnRadiusMin`、`SpawnRadiusMax`、`SpawnDistance` | 生成半径范围及生成距离。 |
| `ConditionDistanceToCenterMin`、`ConditionDistanceToCenterMax` | 离世界中心的最小和最大距离。 |

<a id="values"></a>

## 较长的默认值

以下为插件的原始字符串。JSON 规则在配置文件中使用单行格式。

<a id="value1"></a>

### 禁止采集物品

`[Skills.Farming]` `GatheringDisallowedItems`　[返回配置表](#g05-21)

```text
SurtlingCore,Flint,Wood,Branch,Stone,Amber,AmberPearl,Coins,Ruby,CryptRemains,Obsidian,Crystal,Pot_Shard,DragonEgg,DvergrMineTreasure,SulfurRock,VoltureEgg,Swordpiece,MoltenCore,Hairstrands,Tar,BlackCore,GoblinTotem,Tankard_dvergr,Lantern,AncientCoin,AncientGemstoneGreen,AncientGemstoneOrange,AncientGemstoneBlack,AncientGemstonePurple,GemstoneRed,GemstoneGreen,GemstoneBlue,DyrnwynBladeFragment,DyrnwynHiltFragment,DyrnwynTipFragment,FishingRod,FrostCore,RoyalJelly
```

<a id="value2"></a>

### 锻造不给经验的物品

`[Skills.Forging]` `ForgingNoXPItems`　[返回配置表](#g05-33)

```text
SwordWood,THSwordWood,AxeWood,BattleaxeWood,MaceWood,SledgeWood,SpearWood,AtgeirWood,KnifeWood,Club,AxeStone,AxeFlint,KnifeFlint,SpearFlint,Bow,PickaxeAntler,Hammer,Hoe,Torch,ShieldWood,ShieldWoodTower,ArmorRagsChest,ArmorRagsLegs,ArmorLeatherChest,ArmorLeatherLegs,HelmetLeather,CapeDeerHide,ArrowWood,ArrowFlint,ArrowFire
```

<a id="value3"></a>

### 锻造用金属材料

`[Skills.Forging]` `ForgingMetalIngredients`　[返回配置表](#g05-33)

```text
Copper,CopperOre,CopperScrap,Tin,TinOre,Bronze,BronzeScrap,BronzeNails,Iron,IronOre,IronScrap,IronNails,Chain,Silver,SilverOre,BlackMetal,BlackMetalScrap,MechanicalSpring,Flametal,FlametalOre,FlametalNew,FlametalOreNew,Gold,GoldOre,AxeHead1,AxeHead2,Mold*
```

<a id="value4"></a>

### 可回收弹药列表

`[Combat.Bows.RetrievableArrows]` `ArrowRetrieveList`　[返回配置表](#g06-08)

```text
ArrowWood=0.2;ArrowFlint=0.3;ArrowBronze=0.5;ArrowIron=0.7;ArrowObsidian=0.7;ArrowNeedle=0.1;ArrowFire=0;ArrowPoison=0.7>ArrowObsidian;ArrowSilver=0.5;ArrowFrost=0.7>ArrowObsidian;ArrowCarapace=0.7;ArrowCharred=0.7;ArrowBloodGold=0;BoltBone=0.3;BoltIron=0.5;BoltBlackmetal=0.7;BoltCarapace=0.7;BoltCharred=0.7
```

<a id="value5"></a>

### 配方规则

`[Combat.Bows.Recipes]` `Rules`　[返回配置表](#g06-09)

```json
{"recipes":[{"name":"Recipe_LeatherQuiver","item":"LeatherQuiver","craftingStation":"piece_workbench","resources":[{"item":"LeatherScraps","amount":20},{"item":"DeerHide","amount":10},{"item":"TrollHide","amount":10}]},{"name":"Recipe_ArrowWoodAnywhere","item":"ArrowWood","amount":20,"craftingStation":"","resources":[{"item":"Wood","amount":8}]},{"name":"Recipe_FireArrowTransform","item":"ArrowFire","amount":20,"craftingStation":"","resources":[{"item":"ArrowWood","amount":20},{"item":"Resin","amount":8},{"item":"Feathers","amount":2}]},{"name":"Recipe_PoisonArrowTransform","item":"ArrowPoison","amount":20,"craftingStation":"","resources":[{"item":"ArrowObsidian","amount":20},{"item":"Ooze","amount":2}]},{"name":"Recipe_SilverArrowTransform","item":"ArrowSilver","amount":20,"craftingStation":"","resources":[{"item":"ArrowWood","amount":20},{"item":"Silver","amount":1},{"item":"Feathers","amount":2}]},{"name":"Recipe_FrostArrowTransform","item":"ArrowFrost","amount":20,"craftingStation":"","resources":[{"item":"ArrowObsidian","amount":20},{"item":"FreezeGland","amount":1}]}]}
```

<a id="value6"></a>

### 传送门筛选规则

`[Teleport.Transport.ServerAllies]` `TeleportPortalsRules`　[返回配置表](#g08-10)

```json
[{"Id":"wood-portals","Priority":null,"Source":{"Tags":null,"Prefabs":["portal_wood"]},"Allow":["all"],"Deny":[]},{"Id":"stone-portals","Priority":null,"Source":{"Tags":null,"Prefabs":["portal_stone"]},"Allow":["all"],"Deny":[]}]
```

<a id="value7"></a>

### 传送门筛选规则

`[Teleport.Transport.ServerEnemies]` `TeleportPortalsRules`　[返回配置表](#g08-13)

```json
[{"Id":"wood-enemy-portals","Priority":null,"Source":{"Tags":null,"Prefabs":["portal_wood"]},"Allow":["all"],"Deny":[]},{"Id":"stone-enemy-portals","Priority":null,"Source":{"Tags":null,"Prefabs":["portal_stone"]},"Allow":["all"],"Deny":[]}]
```

<a id="value8"></a>

### 世界生物生成规则（JSON）

`[World.Spawning]` `Rules`　[返回配置表](#g09-30)

```json
{"WorldSpawner.40001":{"Name":"Forest Spider","PrefabName":"ForestSpider","Biomes":"BlackForest","SpawnChance":12,"SpawnInterval":600,"GroupSizeMin":1,"GroupSizeMax":1,"MaxSpawned":2,"SpawnDuringDay":true,"SpawnDuringNight":false,"SpawnInForest":true,"SpawnOutsideForest":false},"WorldSpawner.40002":{"Name":"Frost Spider","PrefabName":"FrostSpider","Biomes":"Mountain","SpawnChance":10,"SpawnInterval":720,"GroupSizeMin":1,"GroupSizeMax":1,"MaxSpawned":1,"SpawnDuringDay":true,"SpawnDuringNight":false},"WorldSpawner.40003":{"Name":"Passive Blue Mistile","PrefabName":"ML_BlueMistile_Passive","Biomes":"Mistlands","SpawnChance":18,"SpawnInterval":600,"GroupSizeMin":1,"GroupSizeMax":1,"MaxSpawned":2,"SpawnDuringDay":true,"SpawnDuringNight":true},"WorldSpawner.40004":{"Name":"Frigid Spider","PrefabName":"FrigidSpider","Biomes":"DeepNorth","SpawnChance":10,"SpawnInterval":900,"GroupSizeMin":1,"GroupSizeMax":1,"MaxSpawned":1,"SpawnDuringDay":true,"SpawnDuringNight":false}}
```

[返回分类目录](#index)
