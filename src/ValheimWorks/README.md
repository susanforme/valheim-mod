# ValheimWorks 开发

[安装与玩法](package/README.md) · [English](package/README.md#english)

- `Devices/BronzeFoundry` 管理铸造炉资产、解锁、投料、计时和近远景。每台设备挂一个持久化 ZNetView。料槽、剩余成品、来源标记和起始时间共用一个 ZDO 长整数。原料只存数量。
- `Devices/Workshop` 共用完整批次的队列与交互，设备定义在 `WorkshopAssets.cs`。配方表在原版 ObjectDB 注册时读取，按世界绑定物品。每个设备只占一个持久化 ZNetView，使用 `VW_WorkQueue_v1` 保存稳定配方 ID、各批数量、品质、起始时间和待入箱成品。
- `Core/WardRules.cs` 校验玩家是否有权操作。手动投料先由服务器核对连接、角色、距离和守护石，设备移交完成且所有权版本一致才在持有者处扣料。自动化走 AllInOne 的 ResourceTurn 和容器权限检查。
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
```

## 游戏验收

1. 单机只装设备和依赖，测试认识两种锭才解锁、长按投料、浇铸、存取档、跨区结算和拆除。核对石炉和发酵桶的原料清单，检查轮盘翻页、手柄确认、切方后的队列、指定高品质鱼和长按保护。装入联动后检查留一、库存上限、入箱失败及手动优先。
2. 房主设置 10 秒、5 米，加入者本机设置 1 秒、30 米。确认双方均按房主设置，关闭自动化后仍能手动操作。
3. 专服和两名玩家测试晚加入、同时投料、跨玩家箱子移交、守护石、断线和拆除。统计铜锡及成品总数，检查无界面日志。
4. 修改服务端配置，重连、换服、返回单机。测试中英文混合客户端、语言切换、缺失依赖和版本不一致时的拒绝提示。
