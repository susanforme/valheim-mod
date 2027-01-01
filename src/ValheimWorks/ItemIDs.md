# 英灵工坊（ValheimWorks）物品 ID 与生成命令

## 设备

复制最后一列的命令可在世界中生成一台设备。设备不会进入背包。请先找一块平整、有足够支撑的空地，避免设备重叠或倒塌。

| 设备 | 占地 | 预制件 ID | 生成一台 |
| --- | --- | --- | --- |
| 青铜铸造炉 | 3 × 2 米 | `VW_BronzeFoundry` | `spawn VW_BronzeFoundry 1` |
| 酿酒锅 | 3 × 2 米 | `VW_MeadKettle` | `spawn VW_MeadKettle 1` |
| 和面机 | 3 × 2 米 | `VW_DoughKneader` | `spawn VW_DoughKneader 1` |
| 食品预加工台 | 2 × 1 米 | `VW_FoodPrep` | `spawn VW_FoodPrep 1` |
| 鱼肉加工台 | 2 × 2 米 | `VW_FishTable` | `spawn VW_FishTable 1` |
| 简易修理台 | 2 × 1 米 | `VW_RepairBench` | `spawn VW_RepairBench 1` |

## 怎么使用

1. 确认已安装并加载 ValheimWorks。单机玩家可在 Steam 的游戏启动选项中加入 `-console`，再启动游戏。
2. 进入世界后按 **F5** 打开控制台，输入 `devcommands` 并回车。已开启时跳过这一步。
3. 粘贴一条命令并回车。保留 ID 的大小写和下划线。联机时需服务器允许且你有相应权限。

## 建造材料

想用锤子调整朝向或吸附位置时，可以先生成材料。逐条执行同一行的全部命令，材料刚好够建造一台设备。解锁条件见[设备与操作](package/README.md#设备与操作)。

| 设备 | 原版材料 ID 与数量 | 生成命令 |
| --- | --- | --- |
| 青铜铸造炉 | 石头 `Stone` × 40、青铜锭 `Bronze` × 2 | `spawn Stone 40`<br>`spawn Bronze 2` |
| 酿酒锅 | 木材 `Wood` × 10、铜锭 `Copper` × 6、锡锭 `Tin` × 5、石头 `Stone` × 6 | `spawn Wood 10`<br>`spawn Copper 6`<br>`spawn Tin 5`<br>`spawn Stone 6` |
| 和面机 | 木材 `Wood` × 10、细木 `FineWood` × 5、铁 `Iron` × 4 | `spawn Wood 10`<br>`spawn FineWood 5`<br>`spawn Iron 4` |
| 食品预加工台 | 细木 `FineWood` × 10、铁 `Iron` × 5、碎皮 `LeatherScraps` × 4、燧石 `Flint` × 2 | `spawn FineWood 10`<br>`spawn Iron 5`<br>`spawn LeatherScraps 4`<br>`spawn Flint 2` |
| 鱼肉加工台 | 木材 `Wood` × 10、燧石 `Flint` × 4、碎皮 `LeatherScraps` × 4 | `spawn Wood 10`<br>`spawn Flint 4`<br>`spawn LeatherScraps 4` |

更多用法见 [Valheim Wiki 的生成命令说明](https://valheim-wiki.mave.me/Spawn_names)。
