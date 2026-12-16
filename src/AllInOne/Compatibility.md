# 整合包 v1.0.55 兼容检查

本次按[整合包预设](../../profiles/valheim.json)核对 Valheim 1.0.32、AllInOne 48.1.8 和其余 31 个组件。检查覆盖 8 个本地项目的源码和构建产物、24 个外部包的程序集，反编译了其中 31 个托管 DLL。未将第三方反编译源码打包。

## 日志确认的问题

48.1.7 的客户端日志显示，顶点颜色、区域查询和 AI 感知检查通过。唯一一条 AllInOne 冲突警告指向 `Heightmap.RebuildCollisionMesh`。Seasons 1.11.0 在 `TargetMethods()` 中动态注册该方法，旧检查未识别这个后置回调，碰撞烘焙退回原有处理。[地形兼容检查](Performance.md#地形采样与网格兼容性)现保留积雪刷新，并对其他未知改写继续保护。客户端跳过专服入口、移除沉浸式商人后显示商人房间适配关闭，均符合当前安装方式。

## 检查范围和处理

静态声明中，AllInOne 与其他组件都有指令改写的同名目标共 14 组。核对时还需区分重载、执行顺序、动态目标、直接注册和配置条件。以下其他修复来自代码检查，日志没有逐项记录这些问题。

| 组件 | 检查结果 |
| --- | --- |
| AllInOne、BepInExPack_Valheim、ConditionalConfigSync、Jotunn、ConfigurationManager、JsonDotNET、YamlDotNet、ValheimCommon | 核对加载、补丁顺序和配置入口。HarmonyX 在某个前置补丁拦截操作后仍可能调用其他前置补丁，相关交互现在检查操作是否已被接管。 |
| Seasons、Server_devcommands | 除碰撞烘焙外，清雪使用维修入口，已避免同时执行范围维修。保留隐身与飞行权限判定。 |
| OdinsFoodBarrels、OdinArchitect | 仓库快照写入会绕开原有物品检查。存入、交换、批量操作和自动物流现遵守食材桶限制，旧库存仍可取出。种子袋、冷柜和香料架随同步配置刷新。远端计算容量时读取 1.4.2 的 `ContainerSizeMan._sizedContainers`，升级需复核该内部字段。 |
| EpicLoot、OdinHorse、Armory | 骑乘与附魔加成仅在单次拾取中叠加。灵兽、鞍包处理过的操作不再触发额外驯养、手喂或命令。返料按实际扣料要求计算，排除幸运制作免耗项和容器扣料失败。保留品质筛选。 |
| ValheimCN、Magic_Supremacy、Hunter_Legacy、Warrior_Glory、Warfare、Wizardry | 核对界面、装备外观和技能相关改写。物品栏、快捷栏、容器标题的三组指令改写分别按两种顺序组合检查。EpicLoot 镶嵌面板打开时会暂时隐藏非箱主容器，关闭面板可恢复，保留其原行为。 |
| CreatureLevelAndLootControl、Monstrum、MonsterLabZ、SeaAnimals、AirAnimals | 核对生成与掉落入口。CLLC 5.0.7 的可选物品配置改写查找 8 参数的 AddItem，当前制作方法四处均为 10 参数。预设未启用该选项，未更改产量或掉落倍率。 |
| More_World_Locations_AIO、DreadRifts、OreMines、Upgrade_World、ValheimWorldTools | 核对地点注册、区域查询和世界变更。保留裂隙的区域排除判定。 |
| balrond_shipyard | 核对船只更新与四季、AllInOne 的改写位置，未发现需要覆盖的同一段指令。 |

## 验收范围

离线检查使用游戏程序集和测试用例。界面、制作的组合指令检查仅在临时副本中跳过 HarmonyX 与 .NET 10 不兼容的异常初始化，发布包沿用原依赖。未进行单机、开房、专服和会话切换实测。

所有端同时更新主插件和预加载器后重启。实机复核时，重点检查雪地跨区与清雪、连续骑乘拾取、幸运制作免耗、远端扩展格存取，以及两端食材桶白名单不同的情况下加入、重连和退回单机后的规则。
