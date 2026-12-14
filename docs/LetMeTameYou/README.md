# AllInOne 生物驯养

本模块移植自 [Meldurson 的 LetMeTameYou 0.1.1](https://thunderstore.io/c/valheim/p/Meldurson/LetMeTameYou/)。客户端、房主和专服均安装相同版本的 AllInOne 及其依赖，移除独立的 LetMeTameYou.dll。保留驯养杖、幼崽和蛋的原有预制体 ID。升级前请备份世界、角色与配置目录。

[内置的 86 种生物规则](../../src/AllInOne/Features/Taming/Domestication/TameDefaults.cs)已包含狼。通过喂食驯服需要 **3 分钟（180 秒）**。野生时一餐饱食 **10 分钟**，驯服后按 4 倍计算为 **40 分钟**。调整 AllInOne 的驯服时间倍率会影响最终所需时间。持驯养杖看向生物可查看可投喂物品、招募报价、驯服时间和繁殖状态。手动喂食或招募时对生物使用相应物品。

## 从独立版升级

首次启动前，保留 `BepInEx/config/` 中的 `meldurson.LetMeTameYou.cfg` 和 `LetMeTameYou_*.yml`，包括 `LetMeTameYou_DefaultTameList.yml`。房主和专服需要保留各自的文件。加入者本机的文件只影响本机设置和自己开设的世界。

- AllInOne 从独立版的 `[1:General]` 和 `[2: Recipes]` 导入有效选项。已保存的新配置优先，其次是独立版的设置，最后使用整合包预设。原文件保持不变。
- 旧清单按 `group_Default`、`groups` 从左到右、单个生物设置的顺序合并，后者覆盖前者。转换结果写入 `[Taming.General]` 的 `CreatureOverrides`。同一行可用英文逗号分隔多个生物 ID。未列出的生物沿用内置规则。
- 启动后查看 BepInEx 日志中的导入结果。清单中出现重复生物、缺失分组或无效参数时，整批清单会跳过。请在进入旧世界前核对规则。首次导入失败时，退出游戏或停服，修复原清单，删除新配置中自动生成的 `CreatureOverrides = {}` 行，再重启尝试导入。
- 成功导入后请直接修改 AllInOne 配置。导入记录保存在 `[AllInOne.Migrations]`，后续启动不会重复读取已导入的源文件。

## 设置位置及生效时间

打开 F1，在 AllInOne 中搜索「生物驯养」，或编辑 `BepInEx/config/Anonymous.AllInOne.cfg`。单机读本机设置，玩家开房读房主设置，专服读专服设置。加入者使用本次会话下发的规则，退服后恢复本机设置。仅调试日志、提示框加宽及宽度倍率由本机控制。

- `[Taming.General]` 中的「生物规则覆盖」「允许龙蛋孵化」「龙蛋孵化时间」在单机或房主重启游戏、专服重启服务后生效。保存后至重启前，晚加入者继续使用服务器本次启动时的规则。
- 其余设置在游戏内修改或专服重新加载配置后生效。修改配方后重新打开制作菜单。关闭驯养杖时已有物品保留。
- `[Taming.Recipes]` 包含驯养杖配方和制作台，其余选项均在 `[Taming.General]`。

进入世界时，AllInOne 会等服务器配置和驯养预制体就绪后再生成世界对象，避免误删尚未注册的幼崽和蛋。进入场景并建立连接后，等待配置或基础预制体超过 60 秒会停止加载并记录原因。客户端会退出世界。专服遇到此类错误时，请检查 BepInEx 日志，修正后重启。

## 规则覆盖

「生物规则覆盖」的键为 `CreatureOverrides`，默认 `{}`。填写单行 JSON 对象。先应用 `*` 的通用覆盖，再应用匹配的生物预制体 ID。多个 ID 可用英文逗号分隔。未指定的字段沿用内置值。也可添加其他模组的生物 ID，但需要其 AI 支持驯养，且各端安装同一扩展。无效的字段类型、招募数量或孵化参数会阻止世界对象和角色生成，避免未注册的幼崽、蛋等从存档中消失。请在运行规则的一端检查日志，修正配置后重启。

下面的示例将所有生物的野生饱食时间设为 600 秒，狼在击败赤血灵鹿后可用鹿肉驯服，耗时 20 分钟且不能繁殖。

```ini
[Taming.General]
CreatureOverrides = {"*":{"fedDuration":600},"Wolf":{"requiredWorldKeys":"defeated_eikthyr","consumeItems":"DeerMeat","tamingTime":1200,"commandable":true,"procreation":false}}
```

## 全局设置

| 中文名称 | 配置键 | 发布版默认值 | 用途 |
| --- | --- | --- | --- |
| 调试日志 | `DebugOutput` | `false` | 将调试信息写入 BepInEx 日志。 |
| 允许龙蛋孵化 | `HatchlingEgg` | `true` | 允许龙蛋孵出幼龙。 |
| 龙蛋孵化时间 | `HatchingTime` | `1800` | 龙蛋在满足孵化条件后需要的时间，单位为秒。 |
| 启用驯养杖 | `UseTamingTool` | `true` | 启用驯养杖及其配方。持杖看向生物时显示驯养详情。 |
| 可驯服的最高等级 | `MaxTamingLevel` | `-1` | 允许驯服的野生生物最高等级。-1 表示不限。 |
| 持杖交互距离 | `IncreasedInteractDistance` | `20` | 手持驯养杖时与生物交互的最大距离。 |
| 加宽悬停提示 | `IncreasedHoverWidth` | `true` | 加宽生物悬停提示框，减少文字换行。 |
| 提示框宽度倍率 | `HoverWidthMultiplier` | `2` | 开启加宽提示后，提示框宽度乘以此值。 |
| 跟随距离倍率 | `FollowDistanceMultiplier` | `1` | 所有驯养生物的跟随距离乘以此值。 |
| 驯服后饱食时长倍率 | `TamedFedMultiplier` | `4` | 驯服后每次进食维持饱食的时间乘以此值。 |
| 允许手动喂食 | `CanHandFeed` | `true` | 允许用手给饥饿的已驯服生物喂食。 |
| 驯养杖配方 | `TamingToolRecipe` | `RawMeat:1,Carrot:1,Mushroom:1,Resin:5` | 每种材料按「物品 ID:数量」填写，各种材料用英文逗号隔开。 |
| 驯养杖制作台 | `TamingToolStation` | `piece_workbench:1` | 格式为「制作台 ID:等级」。例如 piece_workbench:3 表示 3 级工作台。 |

## 每种生物的设置

以下基础值用于新增生物。已内置生物的各项实际值请参考上方的规则表。

| 字段 | 基础值 | 用途 |
| --- | --- | --- |
| `tamingTime` | 180 秒 | 满足驯养条件时需要累计的时间。整合包统一为 180 秒。 |
| `requiredWorldKeys` | 空 | 世界必须已取得的全部进度标记，例如 `defeated_eikthyr`。多个标记用英文逗号隔开。 |
| `removeTameable` | false | 设为 true 可移除该生物的驯服能力。 |
| `consumeItems` | RawMeat | 接受的物品 ID，用英文逗号分隔，可以包含矿石等材料。 |
| `fedDuration` | 600 秒 | 进食后的饱食时间。整合包设为 600 秒，驯服后还受全局饱食倍率影响。 |
| `consumeSearchInterval` | 10 秒 | 饥饿时两次寻找食物之间的间隔。 |
| `consumeSearchRange` | 10 米 | 能发现食物的距离。不同生物的预设值可不同。 |
| `consumeRange` | 2 米 | 靠近食物后，最远可在多远的位置吃到它。 |
| `trade` | 空 | 每项写成「物品 ID:数量」，不同报价用英文逗号分开，满足其中一项即可招募。例如 `BlackCore:10,FishAndBread:5`。 |
| `commandable` | true | 驯服后能否接受跟随、停留指令。 |
| `followDistMulti` | 1 | 该生物的跟随距离倍率。全局跟随倍率另见上表。 |
| `hostileToSelf` | false | 允许已驯服的生物与野生同类交战。 |
| `specialGroup` | 空 | 同一阵营组内的生物互不攻击，适合把同阵营的不同变种放在一起。 |
| `procreation` | true | 该生物能否繁殖。 |
| `size` | 1 | 繁殖检测距离倍率。配偶检测半径为 4 米乘以此值，附近数量检测半径为 10 米乘以此值。 |
| `maxCreatures` | 5 只 | 附近计数达到上限时停止繁殖。 |
| `pregnancyChance` | 0.5 | 每轮获得求偶进度的判定阈值，建议写 0 到 1，数值越低越容易成功。 |
| `pregnancyDuration` | 60 秒 | 怀孕后到生产的时间。 |
| `growTime` | 3000 秒 | 幼崽长到成体所需的时间。 |
| `offspringOverwrite` | false | 设为 true 可替换原有繁殖组件指定的后代。 |
| `offspringPrefab` | 空 | 指定已有幼崽的预制体 ID，例如 `Seal_Pup`。 |
| `offspringName` | 空 | 自定义幼崽显示名，下划线显示为空格。留空时由模组命名。 |
| `egg` | 空 | 改为产蛋。格式为 `类型(孵化秒数:#颜色:大小倍率)`，例如 `drake(1200:#00FF00:0.3)`。类型可用 drake、chicken、asksvin。 |
