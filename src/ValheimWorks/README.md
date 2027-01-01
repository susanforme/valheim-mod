# ValheimWorks 开发

[安装与玩法](package/README.md) · [物品 ID 与生成命令](ItemIDs.md) · [English](package/README.md#english)

简易修理台的代码和资产由英灵工坊维护。`Devices/RepairBench` 复用设备的交互授权、守护石检查和所有权移交。服务器通过 `[RepairBench] Enabled` 控制建造和使用。角色在收到授权后修理随身物品，`ConnectRepairV1` 允许 AllInOne 提供当前装备的背包。修理台无投料、库存和自动化流程。成功修理时，附近客户端在铁砧上播放一次原版敲击音和一束短暂火花。

运行 `python3 scripts/ValheimWorks/repair_model.py` 生成修理台网格和独立图标，末尾可加预览 PNG 路径。此脚本与其他工坊设备共用低分辨率贴图。近景 2232 个三角形，远景 232 个，各用一个静态网格和一种共享材质。

- `Devices/BronzeFoundry` 管理铸造炉资产、解锁、投料、计时和近远景。每台设备挂一个持久化 ZNetView。料槽、剩余成品、来源标记和起始时间共用一个 ZDO 长整数。中央料口复用 ManualInputs 整组取料，旧档单独投入的铜锡按下一组的缺口补齐。
- `Core/DeviceFootprint.cs` 统一底座碰撞、周边每米一个原版吸附点和内缩 12 厘米的支撑采样范围。炉、锅和和面机均为 3×2 米，食品台为 2×1 米，鱼肉台为 2×2 米。
- `Core/DevicePlacement.cs` 在锤子预览和确认建造时按最终朝向检查九处支撑、承重和穿模。主体碰撞放在子节点，保留原版角色阻挡检测。青铜炉和酿酒锅按石材承重，四个木制设备参考工作台。预览至少需要一个独立承重点，不依赖墙面或两个支点的组合加成。原版判定失撑时，只有设备所有者会在持续失撑 3 秒后复核底座。真实失撑仍按原版规则处理。AllInOne 通过可选的 `ConnectGroundV1` 传入当前服务器的地面支撑开关，并读取六台设备的精确底座参数。开启时由 AllInOne 统一判断放置和失撑。
- `Devices/Workshop` 共用完整批次的队列与交互，设备定义在 `WorkshopAssets.cs`。配方表在原版 ObjectDB 注册时读取，按世界绑定物品。每个设备只占一个持久化 ZNetView，使用 `VW_WorkQueue_v1` 保存稳定配方 ID、各批数量、品质、起始时间和待入箱成品。
- `Core/WardRules.cs` 校验玩家是否有权操作。手动投料先由服务器核对连接、角色、距离和守护石，设备移交完成且所有权版本一致才在持有者处扣料。自动化走 AllInOne 的 ResourceTurn 和容器权限检查。
- 与 AllInOne 48.3.0 联动时，`ProductsV3` 列出成品，`ReceiveV3` 按服务器记录试算或接收原料。青铜炉复用原料槽。其余设备在 `VW_WorkQueue_v1` 中兼容 v1，只有暂存原料时写入 v2。自动和手动补料都只扣缺口，切换配方时退回未加工散料，拆除时另返还已付款批次。鱼肉台不接收缺少鱼种品质信息的直送。
- `Plugin.ConnectV1` 与 `ServiceV1` 是青铜炉联动接口，参数不引用 AllInOne 类型。`ConnectV2` 与 `ServiceV2` 传入整批原料、产量、品质及候选配方，返回实际取料的配方下标。两种接口的签名分别维护。
- `Localization/Translations/en.json` 与 `zh.json` 共用稳定键。对游戏暴露的 `$vw_*` 写为 `token.vw_*`，其余用 `Loc.T` 或 `Loc.Describe`。简繁中文共用 zh，其他语言回退 en。协议、存档和配置节使用稳定 ID。
- 客户端共享网格和材质，32 米外切换为单网格静态远景。仅近景工作时更新机械动画。酿酒锅近景启用最多 4 个蒸汽粒子，其他设备无常驻粒子。设备不创建动态灯光。专服跳过网格和音效加载。
- 用装有 NumPy 和 Pillow 的 Python 运行 `python3 scripts/ValheimWorks/model.py` 生成石炉、贴图和锤子图标，再运行 `python3 scripts/ValheimWorks/workshop_models.py` 生成四种设备及图标。可追加 PNG 路径输出预览。预览展示自制贴图，实际木石材质由游戏提供。`package/icon.png` 是独立维护的工坊徽记。

## 离线检查

```sh
python3 scripts/check-valheimworks.py
python3 scripts/check-allinone-localization.py
dotnet build src/ValheimWorks -c Release
dotnet build src/AllInOne -c Release
dotnet run --project scripts/WorksTests -c Release
dotnet run --project scripts/WorksRecipeTests -c Release
dotnet run --project scripts/WorksInputTests -c Release
dotnet run --project scripts/ProductionTests -c Release
dotnet run --project scripts/CraftingTests -c Release
```

## 游戏验收

1. 在平地、普通木地板和石地板上旋转放置五种设备，离开再返回。独立安装和关闭联动时，石材设备在承重不足的木板上应提前标红。开启地面支撑后在承重偏低的完整木板上也应允许建造。检查悬空角、薄墙、斜面、角色占位和网格吸附后的冲突。每次建成后等待至少 60 秒，存档重进后再等待 60 秒。分别检查弱地板、拆掉所有承重件、短暂失撑后恢复和所有权移交。在工作台升级页关闭后立即按 Tab，检查普通背包和再次使用工作台时的配方、升级页及动作。
2. 单机只装设备和依赖，测试认识两种锭才解锁、长按投料、浇铸、存取档、跨区结算和拆除。核对石炉和发酵桶的原料清单，检查首次互动、对准设备按 G 或长按手柄轮盘键、轮盘翻页、确认和切方后的队列。移开视线后应打开原版轮盘，聊天、背包和流水线窗口中不得触发。联动时 Shift + E 只改名。另测指定高品质鱼和长按保护。装入联动后检查留一、库存上限、入箱失败及手动优先。
3. 房主设置 10 秒、5 米，加入者本机设置 1 秒、30 米。确认双方均按房主设置，关闭自动化后仍能手动操作。
4. 专服和两名玩家测试晚加入、同时投料、跨玩家箱子移交、守护石、断线和拆除。统计铜锡及成品总数，检查无界面日志。
5. 修改服务端配置，重连、换服、返回单机。测试中英文混合客户端、语言切换、缺失依赖和版本不一致时的拒绝提示。
