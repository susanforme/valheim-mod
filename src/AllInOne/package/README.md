# AllInOne

集成建造、仓储、生产、种植、传送和队友救援等功能。独立包使用插件默认设置，不含整合包预设。

## 安装与更新

1. 备份角色、世界和配置。对照[模块迁移清单](https://github.com/susanforme/valheim-mod/blob/main/src/AllInOne/Modules.md)移走冲突的独立插件和旧预加载器，保留原配置。
2. 安装 `manifest.json` 中列出的依赖。使用 MOD 管理器时导入整个 ZIP。手动安装时将 `plugins/AllInOne.dll` 放入 `BepInEx/plugins/`，将 `patchers/AllInOne.Preloader.dll` 放入 `BepInEx/patchers/`。
3. 更新时同时替换两个 DLL，确保每个只保留一份，然后重启游戏或专服。联机时房主、所有加入者和专服都需要同版本的主插件、预加载器和依赖。

## 配置

进入游戏按 F1 打开 AllInOne 设置，或编辑 `BepInEx/config/Anonymous.AllInOne.cfg`。单机使用本机配置，联机玩法以房主或专服配置为准。

[中文配置表](https://github.com/susanforme/valheim-mod/blob/main/src/AllInOne/Configuration.md) · [功能与更新说明](https://github.com/susanforme/valheim-mod/tree/main/src/AllInOne)
