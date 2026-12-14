# 生物传送

基于 [OdinPlus TeleportCreatures 0.4.0](https://valheim.hexium.gg/mods/OdinPlus/TeleportCreatures)。服务器和客户端应安装相同版本的 AllInOne 及整合包中的 YamlDotNet 和 JsonDotNET。移除原 TeleportCreatures 独立 DLL，船和车仍由各自的插件负责。

在 **F1 → AllInOne → 08 地图与传送** 设置。默认携带附近已驯服的友方生物和自己的坐骑。左 Shift 加左右方向键可切换全部、仅跟随、仅已命名、仅未命名或不带友方。其他玩家骑乘或命令跟随的动物留在原地。个人范围默认水平 10 米、垂直 3 米，服务器上限默认 20 米和 8 米。敌人参与默认关闭。服务器可让符合条件的敌人同行，也可设置附近有敌人时阻止玩家使用传送门。

## 维护配置

- 各项规则在 F1 中分组。传送门规则数组使用 JSON，按来源门标签或预制体名匹配。数字小的优先，相同优先级按顺序选择第一条。拒绝优先，个人选择只能收窄服务器的范围。
- 单机、房主和专服使用 `BepInEx/config/Anonymous.AllInOne.transport.server.yml`，个人选择使用同目录的 `Anonymous.AllInOne.transport.player.yml`。首次没有新文件时读取原 `odinplus.TeleportCreatures.server.yml` 和 `odinplus.TeleportCreatures.yml`。启动时以现有 YAML 为准，运行中每两秒检测变动。F1 改动会重新生成相应 YAML，可能移除注释。编辑失败时检查日志，修正后会重新读取。
- 已连接服务器的管理员可在 F1「生物传送」中选择「远程管理服务器规则 → 导出草稿」，编辑同目录下的 `Anonymous.AllInOne.transport.draft.yml` 后选择「提交草稿」。第一行 `# Enabled: True` 控制总开关。草稿最大 64 KiB，限此次连接提交。服务器核验连接身份、权限和原规则版本，写入并同步。遇到他人修改后需重新导出。原插件的独立 YAML 编辑窗口和 TeleportEverything 中的生物配置页由这个流程接管。

传送门规则示例，仅允许白名单内的生物，额外阻止野猪进入标签以「农场」开头的传送门。

```json
[{"Id":"farm","Priority":10,"Source":{"Tags":["农场*"]},"Deny":["Boar"]}]
```
