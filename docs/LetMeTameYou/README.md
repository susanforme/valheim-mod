# LetMeTameYou 0.1.1 驯养设置

整合包将驯养清单内的喂食驯服时间统一设为 **3 分钟（180 秒）**，含狼。野生时一餐饱食 **10 分钟**，驯服后按 4 倍计算为 **40 分钟**。修改 `group_Default` 下的 `tamingTime` 和 `fedDuration` 可分别调整驯服和饱食时间。发布版的基础值和各分组出厂值保留在下表供对照。

## 从哪里改

| 要改的内容 | 位置 |
| --- | --- |
| 全局选项、驯养杖配方 | 游戏内配置管理器的「LetMeTameYou - 生物驯养」，或 `BepInEx/config/meldurson.LetMeTameYou.cfg` |
| 某种生物的食谱、驯养时间、繁殖规则 | `BepInEx/config/LetMeTameYou_DefaultTameList.yml` 或同目录的 `LetMeTameYou_*.yml` |
| 查看所有出厂分组和生物的实际取值 | [带中文注释的完整默认清单](LetMeTameYou_DefaultTameList.yml) |

首次启动时，模组在没有驯养清单的情况下生成默认 YAML。修改现有生物时直接编辑该条目；添加其他模组的生物时使用它的预制体 ID。联机时在服务端维护驯养清单。保存后重新进入世界，专用服务器可重启加载。布尔值写 `true` 或 `false`，字段使用原有大小写，缩进用两个空格。

## 全局设置

前 11 项位于 `[1:General]`，最后两项位于 `[2: Recipes]`。调试日志由本机控制，其余 12 项与服务器同步。

| 中文名称 | 配置键 | 发布版默认值 | 用途 |
| --- | --- | --- | --- |
| 调试日志 | `Debug Output` | `false` | 将调试信息写入 BepInEx 日志。 |
| 允许龙蛋孵化 | `Hatchling Egg` | `true` | 允许龙蛋孵出幼龙。 |
| 龙蛋孵化时间 | `Hatching Time` | `1800` | 龙蛋在满足孵化条件后需要的时间，单位为秒。 |
| 启用驯养杖 | `useTamingTool` | `true` | 启用驯养杖及其配方。持杖看向生物时显示驯养详情。 |
| 可驯服的最高等级 | `maxTamingLevel` | `-1` | 允许驯服的野生生物最高等级。-1 表示不限。 |
| 持杖交互距离 | `Increased Interact Distance` | `20` | 手持驯养杖时与生物交互的最大距离。 |
| 加宽悬停提示 | `Increased Hover Width` | `true` | 加宽生物悬停提示框，减少文字换行。 |
| 提示框宽度倍率 | `Hover Width Multiplier` | `2` | 开启加宽提示后，提示框宽度乘以此值。 |
| 跟随距离倍率 | `Follow Distance Multiplier` | `1` | 所有驯养生物的跟随距离乘以此值。 |
| 驯服后饱食时长倍率 | `TamedFedMultiplier` | `4` | 驯服后每次进食维持饱食的时间乘以此值。 |
| 允许手动喂食 | `Can Hand Feed` | `true` | 允许用手给饥饿的已驯服生物喂食。 |
| 驯养杖配方 | `TamingTool Recipe` | `RawMeat:1,Carrot:1,Mushroom:1,Resin:5` | 每种材料按「物品 ID:数量」填写，各种材料用英文逗号隔开。 |
| 驯养杖制作台 | `TamingTool Station` | `piece_workbench:1` | 格式为「制作台 ID:等级」。例如 piece_workbench:3 表示 3 级工作台。 |

## 每种生物的设置

下表的基础值来自 0.1.1 的驯养配置对象。实际值按顺序取自基础值、`group_Default`、生物引用的各分组（从左到右）、生物自己的字段。靠后的设置优先。例如整合包里的鹿驯服需要 180 秒。作者原始清单中的鹿引用 `Tier1,Vegetarian,SizeMedium`，出厂驯服时间为 **1500 秒**，野生时一餐维持 **300 秒**，搜食半径为 **15 米**。

| 字段 | 基础值 | 用途 |
| --- | --- | --- |
| `groups` | 无 | 填写分组名，以英文逗号分隔。定义时加 `group_` 前缀，引用时去掉前缀。 |
| `tamingTime` | 1800 秒 | 满足驯养条件时需要累计的时间。1800 秒为 30 分钟。 |
| `requiredWorldKeys` | 空 | 世界必须已取得的全部进度标记，例如 `defeated_eikthyr`。多个标记用英文逗号隔开。 |
| `removeTameable` | false | 设为 true 可移除该生物的驯服能力。 |
| `consumeItems` | RawMeat | 接受的物品 ID，用英文逗号分隔，可以包含矿石等材料。 |
| `fedDuration` | 600 秒 | 进食后的饱食时间。作者默认清单覆盖为 300 秒，整合包设为 600 秒，驯服后还受全局饱食倍率影响。 |
| `consumeSearchInterval` | 10 秒 | 饥饿时两次寻找食物之间的间隔。 |
| `consumeSearchRange` | 10 米 | 能发现食物的距离。体型分组常会覆盖此值。 |
| `consumeRange` | 2 米 | 靠近食物后，最远可在多远的位置吃到它。 |
| `trade` | 空 | 每项写成「物品 ID:数量」，不同报价用英文逗号分开，满足其中一项即可招募。例如 `BlackCore:10,FishAndBread:5`。 |
| `commandable` | true | 驯服后能否接受跟随、停留指令。 |
| `followDistMulti` | 1 | 该生物的跟随距离倍率。全局跟随倍率另见上表。 |
| `hostileToSelf` | false | 允许已驯服的生物与野生同类交战。 |
| `specialGroup` | 空 | 同一阵营组内的生物互不攻击，适合把同阵营的不同变种放在一起。 |
| `procreation` | true | 该生物能否繁殖。 |
| `size` | 1 | 繁殖检测距离倍率。配偶检测半径为 4 米乘以此值，附近数量检测半径为 10 米乘以此值。 |
| `maxCreatures` | 5 只 | 附近计数达到上限时停止繁殖。 |
| `pregnancyChance` | 0.33 | 每轮获得求偶进度的判定阈值，建议写 0 到 1，数值越低越容易成功。默认清单设为 0.5。 |
| `pregnancyDuration` | 60 秒 | 怀孕后到生产的时间。 |
| `growTime` | 3000 秒 | 幼崽长到成体所需的时间。 |
| `offspringOverwrite` | false | 设为 true 可替换原有繁殖组件指定的后代。 |
| `offspringPrefab` | 空 | 指定已有幼崽的预制体 ID，例如 `Seal_Pup`。 |
| `offspringName` | 空 | 自定义幼崽显示名，下划线显示为空格。留空时由模组命名。 |
| `egg` | 空 | 改为产蛋。格式为 `类型(孵化秒数:#颜色:大小倍率)`，例如 `drake(1200:#00FF00:0.3)`。类型可用 drake、chicken、asksvin。 |

清单顶层使用生物预制体 ID，例如 `Wolf:`。多个生物可以共用同一条目，例如 `Morgen,Morgen_NonSleeping:`。解析器从顶层名称取得内部字段 `PrefabName`。0.1.1 的 YAML 类型还声明了 `consumeHeal`，但运行时驯养配置没有对应属性，设置它不会产生进食治疗效果。

## 示例：赤血灵鹿之后开放驯狼

整合包已启用狼。若要给狼单独设置下列规则，可编辑已有的 `Wolf` 条目。它允许喂鹿肉，累计驯养 20 分钟，驯服后可以跟随，不能繁殖。

```yaml
Wolf:
  requiredWorldKeys: defeated_eikthyr
  consumeItems: DeerMeat
  tamingTime: 1200
  commandable: true
  procreation: false
```

以上清单从 0.1.1 发布包的内置资源和配置绑定核对。作者另有 Monstrum 生物示例，可按需选用。[模组发布页](https://thunderstore.io/c/valheim/p/Meldurson/LetMeTameYou/) · [作者的字段说明](https://github.com/meldurson/Let_Me_Tame_You/blob/main/Tamelist_YML_Wiki.md) · [Monstrum 示例](https://github.com/meldurson/Let_Me_Tame_You/blob/main/LetMeTameYou_Monstrum.yml)
