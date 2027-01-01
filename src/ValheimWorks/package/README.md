# ValheimWorks · 英灵工坊

英灵工坊提供一台简易修理台和五台可手动投料的生产设备。AllInOne 提供可选的装备背包和箱子联动。

## 安装

本版为 ValheimWorks 1.3.0。使用旧版整合包时请替换原 DLL，避免重复安装。独立使用时，先安装 BepInExPack Valheim 5.4.2360、Jötunn 2.30.3、YamlDotNet 16.3.1 和 ValheimCommon 1.0.6，把 ValheimWorks.dll 放入 `BepInEx/plugins/Anonymous-ValheimWorks/` 并重启。开房时房主与所有加入者、专服与所有客户端都需要同版设备模组及依赖。使用联动时各端同步升级 AllInOne 主插件和预加载器至 48.3.13。

先备份世界和角色。移除模组前，在仍装有设备模组时拆除全部工坊设备、收好物品并保存世界，再让各端一起卸载。缺少设备模组时保存原世界可能丢失建筑。

## 设备与操作

**简易修理台**　红布上有金锤标记。用锤子在制作分类建造，按一次交互键即可修好随身和装备栏内所有可修物品，无需对应工坊或等级。修好时砧面会迸出火花并响起金属敲击声。安装 AllInOne 48.3.13 后还会修理已装备背包里的物品，不会搜索附近箱子。普通工作台自动修理的开关不影响此设备。

单机或服务器可在 `Anonymous.ValheimWorks.cfg` 的 `[RepairBench]` 将 `Enabled` 设为 `false`，关闭建造和使用，保留已放置的修理台。默认开启。

在锤子的制作分类建造。每小格为 1×1 米。青铜铸造炉、酿酒锅和和面机各占 3×2 格，食品预加工台和简易修理台各占 2×1 格，鱼肉加工台含滑槽占 2×2 格。底座四边每米都有吸附点。升级前请备份世界，给原有设备周围留足空间。旧设备保留原位置和朝向，紧贴墙壁或并排摆放时可能需要重新摆放。

独立安装时，青铜铸造炉和酿酒锅按石材承重，建议放在平地或稳固石基上。其余四台按工作台承重。整合包默认开启 AllInOne 的「优化建筑放置」，此时六台设备都能放在稳固的木地板、外挑平台或二楼上。关闭前请先加固石质设备的地基。底座悬空、承重不足、与其他建筑穿插或叠放设备时，预览会标红。拆掉下方支撑仍可能导致设备倒塌。认识解锁所需的原料即可发现设备，实际建造按下表扣料。

| 设备 | 解锁 | 建造 | 容量 | 默认每批 |
| --- | --- | --- | --- | --- |
| 青铜铸造炉 | 铜锭和锡锭 | 石头 40、青铜锭 2 | 铜锭 40、锡锭 20 | 10 秒 |
| 酿酒锅 | 任一种蜜酒基底的全部原料 | 木材 10、铜 6、锡 5、石头 6 | 10 组 | 15 秒 |
| 和面机 | 大麦面粉 | 木材 10、细木 5、铁 4 | 大麦面粉 100 | 10 秒 |
| 食品预加工台 | 任一种可加工食品的全部原料 | 细木 10、铁 5、碎皮 4、燧石 2 | 20 组 | 8 秒 |
| 鱼肉加工台 | 任一种可加工鱼类 | 木材 10、燧石 4、碎皮 4 | 20 条鱼 | 5 秒 |
| 简易修理台 | 木材和石头 | 木材 10、石头 5 | 无需投料 | 立即修理 |

- **青铜铸造炉**的吊锅和转轴需要 2 块青铜锭，可先在原版锻造台制作。底座占地 3×2 米。对准正面中央料口，按一次互动键同时投入 2 铜锭和 1 锡锭，长按连续投料。缺料时整组都不扣。旧存档有散料时先补足下一组。每组铸成 1 青铜，无需木炭。
- **酿酒锅、食品预加工台**首次互动打开配方轮盘，只展示已发现材料的配方。选好后按互动键投入一整组，长按连续投入，缺任何材料都不扣。对准设备按原版轮盘键（默认 G，手柄长按轮盘键）切换配方。先前投入的批次照原配方完成。酿酒锅制作发酵前的基底，仍需发酵桶。食品台按原版石炉对应的半成品配方制作，面包面团由和面机负责。
- **和面机**每次投入 10 份大麦面粉，产出 2 份面包面团。
- **鱼肉加工台**点击或长按只使用品质 1 的鱼。加工更高品质时，将鱼放在快捷栏，对准加工台按相应快捷键。每次加工一条，生鱼肉数量取决于原版鱼种和品质。

在 `BepInEx/config/Anonymous.ValheimWorks.cfg` 中调整加工秒数，范围为 1～600。青铜炉使用 `[Foundry]` 的 `SecondsPerBar`，其他设备在 `MeadKettle`、`DoughKneader`、`FoodPrep`、`FishTable` 下使用 `SecondsPerBatch`。修改后对当前批次生效。联机由房主或专服提供规则，界面语言跟随每位玩家。

未加载区域只按世界时间结算已投入的原料，重新加载后处理出料。拆除时返还还在排队的材料和未送出的成品。

## AllInOne 联动

以下自动化功能仅适用于五种生产设备。修理台只提供手动修理。对准生产设备按 Shift + E 快速改名，左 Alt + U 设置名称和下游，左 Ctrl + U 查看基地流水线。设备直送默认限同一基地内 10 米。原料可分次送达，手动或自动投料只补缺口。更换配方时退回暂存原料。可连接风车、和面机和石炉，或把蜂箱接到已选配方的酿酒锅，再接发酵桶。鱼肉台只向下游送出成品。

F1 的生产自动化中可搜索设备名。按设备模式默认搜索 5 米内有权限的玩家箱子，支持仅进料、仅出料或两者。共享模式沿用共享设置。默认对准设备按 U 暂停或恢复自动化，启用范围预览后按 F9 查看。手动投料优先。没有可用的入箱位置时，成品从正面掉出。

每种设备在 `Production.Foundry`、`Production.MeadKettle`、`Production.DoughKneader`、`Production.FoodPrep`、`Production.FishTable` 分别配置。全部 `ProductThreshold` 默认 0，**不限量**。设为正数后，附近可用箱子的现有成品加一整批产量超过上限时暂停自动进料。消耗后可恢复。手动投料和已入炉的批次照常完成。多台设备同时加工时，在制品不计入箱内库存，最终数量可能超过设定值。

整合包默认每箱留一件。例如，原材料全在一个箱里，和面机至少要有 11 份面粉才会自动取走 10 份。鱼肉加工台的 `AllowedFish` 默认 `*`，也可用逗号分隔原版鱼类预制件名，如 `Fish1,Fish2`。`MaxFishQuality` 默认 1，设为 0 禁止自动取鱼。提高上限会允许消耗相应品质的收藏鱼。

## English

The 2 × 1 m repair bench costs 10 wood and 5 stone. Press Use once to repair eligible carried gear. A successful repair produces a hammer strike and sparks. AllInOne 48.3.13 also includes the equipped backpack. Set `Enabled = false` in `[RepairBench]` on the server to disable construction and use while preserving existing benches.

For ValheimWorks 1.3.0, install BepInExPack Valheim 5.4.2360, Jötunn 2.30.3, YamlDotNet 16.3.1 and ValheimCommon 1.0.6. Place ValheimWorks.dll in `BepInEx/plugins/Anonymous-ValheimWorks/` and restart. All peers and the server need matching versions. Back up the world and dismantle all devices before uninstalling.

Use the hammer's Crafting tab on level ground or a stable wooden or stone floor. The foundry, kettle and kneader each occupy 3 × 2 m. The prep table uses 2 × 1 m and the fish table including its chute uses 2 × 2 m. Bases snap at one-metre intervals along the edges. Existing machines keep their position and rotation. Check clearance near walls and other machines before updating.

 The foundry and kettle require stone-grade support by default. The pack enables AllInOne’s ground-only setting, allowing all six stations on level wooden floors. Reinforce stone stations before switching it off. Removing support can still cause collapse. Do not stack workshop stations. The stone foundry costs 40 stone and 2 bronze. Craft the first two bars at the forge. Aim at the central feed slot of the 3 × 2 m foundry. Press Use to load two copper and one tin together, or hold to repeat. Missing ingredients cancel the whole charge. Old saves use any loose ingots in the hoppers first. Each batch makes one bronze. At the mead kettle and food prep table, choose a known recipe on the wheel. Use loads a complete batch. Aim at the station and press the radial menu key (G by default, hold on controller) to change recipes. Previous orders retain their recipes. Ferment the bases or bake the food as usual. The kneader makes two bread dough from ten barley flour. Regular fish table interaction accepts quality 1 only. Aim at it and use a hotbar slot to process a specific higher-quality fish.

With AllInOne 48.3.13, press Shift + E to rename a machine or Left Alt + U to edit its name and destination. Left Ctrl + U lists loaded machines in your base. Outputs go to compatible machines in the same base within 10 m by default, then to permitted chests and finally to the ground. Deliveries can accumulate until a recipe is complete. Changing recipes returns unused ingredients. The fish table only sends products.

Optional AllInOne 48.3.13 automation uses nearby permitted chests. Press U to pause an individual device. Product thresholds default to zero for unlimited production. A positive threshold checks the current chest stock plus one full batch. Other batches in progress can still finish. The fish table defaults to all species and a maximum quality of 1. Server settings prevail in multiplayer.
