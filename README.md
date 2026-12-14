# Valheim 一键整合包

在 GitHub 仓库的 **Actions → 构建 Valheim 中文安装包 → Run workflow** 中选择分支，再在 `profile` 填写以下任一内容。工作流首次使用前需出现在默认分支。

- 仓库内的 `.r2z` 或 `.json` 路径，例如 `profiles/valheim.json`。
- 可直接下载文件的 HTTPS 链接。链接可以带查询参数或跳转，GitHub runner 需要能无需登录地读取文件。
- r2modman 或 Gale 导出的分享码，可带连字符或使用 32 位十六进制写法。Workflow 会先查 Thunderstore，再查 Hexium。

构建通过安装和卸载验证后，会按版本自动创建 **Releases**，例如 `v1.0.1`，并附上 `Valheim-Modpack-Setup.exe`、`Valheim-Modpack-Manual.zip` 和 `manifest.json`。可直接在 Workflow 的 `version` 填新版本，省去为每次发布修改仓库文件的步骤。留空时使用输入 JSON 的版本或仓库的 `version.json`。

同一版本已有发布时，新构建使用 `v1.0.1+<清单哈希>` 标签。清单相同且附件齐全时，工作流复用现有发布。

## 目录结构和 MOD 清单

```text
src/          本地 C# MOD 项目，随项目保存 assets/ 打包资源
mods/         已编译的 MOD 包
profiles/     整合包构建配置
scripts/      构建和安装脚本
dist/         EXE 安装包、手动安装 ZIP 和版本清单
dist-mod/     独立 MOD ZIP
```

- `.r2z` 读取 `export.r2x` 中的固定版本、来源、启用状态和包内的 BepInEx 配置。没有来源的条目默认来自 Thunderstore。安装包版本读仓库根目录的 `version.json`。需要附加本地 MOD 时，在同目录放 `local-mods.json`，内容为一个包含 `mods` 数组的 JSON。
- 项目 JSON 使用 `version` 和 `mods`。每个条目包含 `name`、`version`、`source`，可选 `enabled`。`defaultInstall: false` 将已启用的 MOD 放进安装器供选装，`installLabel` 可指定选装列表里的显示名称。Thunderstore 整合包的 `manifest.json` 也可直接作为输入，使用它的 `version_number` 和 `dependencies`。
- Thunderstore 和 Hexium 条目的 `name` 使用 `团队-包名`，构建时按 `version` 下载。
- `Local` 可以用 `path` 读取仓库里的 MOD 包目录或 ZIP，也可以用 `project` 指定单目标的 SDK 风格 `.csproj`。有 `project` 时，Workflow 会构建 Release 版 DLL，额外的翻译、配置等资源由仓库内的 `path` 提供。资源包里若有同名 DLL，构建时用新 DLL 替换打包暂存区里的那份。
- `Url` 通过 `url` 下载可直接访问的 HTTPS ZIP，目录布局与 Thunderstore 包一致。可以加 `sha256` 锁定 ZIP 内容。输出清单记录来源域名和实际 ZIP 的 SHA-256。
- 清单需列全希望安装的固定版本，包括依赖和 `denikson-BepInExPack_Valheim`。仓库里的示例只包含加载器。工作流按列出的版本构建，禁用条目只保留在输出清单中。

```json
{
  "mods": [
    {
      "name": "MyMod",
      "version": "0.1.0",
      "source": "Local",
      "project": "src/MyMod/MyMod.csproj",
      "path": "src/MyMod/assets"
    },
    {
      "name": "ExternalMod",
      "version": "1.2.0",
      "source": "Url",
      "url": "https://github.com/example/external-mod/releases/download/v1.2.0/ExternalMod.zip"
    }
  ]
}
```

这是 `local-mods.json` 的示例。使用分享码或远程配置时，将需要附加的 `Local` 和 `Url` 项放在仓库根目录的 `local-mods.json`。仓库内的项目 JSON 也可直接在 `mods` 数组中声明这些项。MOD 可以由独立 Workflow 编译并发布 ZIP，再由整合包 Workflow 通过 `Url` 下载。

构建产物的 manifest 记录 MOD 来源、版本、文件 SHA-256 和构建的 Git 提交。对下载链接或分享码，manifest 记录下载文件的 SHA-256，原始链接和分享码留在 Workflow 输入中。编译源码项目时只加入主 DLL 和显式提供的资源包，项目的游戏引用由其 `.csproj` 管理。

## 发布独立 MOD

在 **Actions → 编译并发布独立 MOD → Run workflow** 的 `project` 填 `ValheimCN`、`src/ValheimCN` 或 `src/ValheimCN/ValheimCN.csproj`。Workflow 编译项目并用 `package/manifest.json` 的版本创建独立 Release，例如 `ValheimCN-v1.3.5`。发布新版本前更新该清单的 `version_number`。

ZIP 根目录包含 `manifest.json`、`README.md`、`icon.png` 和 `plugins/`。包里只有项目自身的 DLL。BepInEx 和 ConfigurationManager 的版本写在 `dependencies` 中，由支持 Thunderstore 的 MOD 管理器处理。用整合包 Workflow 的 `Url` 来源导入这个 ZIP 时，依赖版本仍由整合包清单指定。

ValheimCN 的 `assets/` 嵌入插件 DLL，汉化词典直接从 DLL 加载。对于需要从 BepInEx 配置目录读取语言文件的 MOD，插件会同步随包分发的语言文件。其他配置只在缺失时补齐。项目需要 .NET 10 SDK，编译引用由 NuGet 恢复。本地构建 ZIP 的命令如下。

```powershell
pwsh -File scripts/build.ps1 -Mode BuildMod -Project ValheimCN
```

## 生物驯养

AllInOne 已内置 LetMeTameYou 的驯养规则。默认驯服时间为 3 分钟，野生时一餐维持 10 分钟，驯服后为 40 分钟。驯养规则和配方在 F1 的 AllInOne 中设置，联机时以服务器为准。原驯养 YAML 不再读取或分发。详见[中文设置手册](docs/LetMeTameYou/README.md)。

## 随整合包分发配置

在 `profiles/valheim.json` 的 `configs` 中，`.cfg` 按文件名、分组和键填写。字符串、数字和布尔值都可以直接写，其他选项由 MOD 在加载时补齐。`.json` 和 `.txt` 使用相对于 `BepInEx/config/` 的路径。`.json` 写完整的 JSON 内容，例如 Epic Loot 的掉落补丁。`.txt` 用字符串数组写，每个元素生成一行，例如 ImmersiveTrader 的库存和价格表。安装器对这些文件使用相同的备份和覆盖规则。

仓库内的项目 JSON 还可以把 `.yml` 配置的值写成相对于 profile 所在目录的 YAML 文件路径。

可在 `configOwners` 中用同一个配置路径关联对应的 `mods[].name`。只有安装对应 MOD 时，才会分发这些预设。

```json
{
  "configs": {
    "Anonymous.ValheimWorldTools.cfg": {
      "备份": {
        "自动备份间隔（分钟）": 60
      }
    }
  }
}
```

## 手动解压安装

关闭 Valheim，从 Release 下载 `Valheim-Modpack-Manual.zip`。在 Steam 库中右键 Valheim，选择「管理 → 浏览本地文件」。将 ZIP 内的内容直接解压到打开的目录，让 `BepInEx/`、`winhttp.dll` 和 `valheim.exe` 位于同一层，然后从 Steam 启动游戏。

手动解压会按解压工具的提示处理同名文件。已有 MOD 或配置时，请先备份，再由自己决定是否覆盖同名配置、清理旧版 MOD。

手动 ZIP 只包含默认安装的 MOD。AllInOne 47.4.0 增加[航海、仓储与装备外观](src/AllInOne/Modules.md#4740-航海仓储与装备外观)。房主、加入者及专服须同时更新。若另装过 Smoothbrain Network，请移走独立插件并保留旧配置，见[网络优化迁移说明](src/AllInOne/Modules.md#4720-多人网络优化)。

从 47.1.0 以前的版本升级时，还需清理已内置的社区修复和性能插件。升级前请备份角色、世界和 BepInEx，按[47.1.0 升级说明](src/AllInOne/Modules.md#4710-社区修复与性能优化)移走两个独立插件和旧预加载器，保留旧配置。先用副本测试。

从 46.0.0 以前升级还需留意该版新增的弓术、钓鱼、世界生成、技能、长船和冒险背包。请先备份角色、世界和配置，对照[升级清单](src/AllInOne/Modules.md#4600-弓术钓鱼生态技能长船与背包)移走七个旧插件 DLL，保留旧配置用于首次导入。

AllInOne 45.0.0 内置了物品配方图鉴（VNEI），默认关闭。在 F1 → AllInOne → 03 背包与制作中搜索「启用物品配方图鉴」。联机时由房主或专服开启。从 45.0.0 之前升级时另请查看[上批七个独立插件的迁移清单](src/AllInOne/Modules.md#4500-背包建造与界面整合)。

## 使用安装包安装与卸载

关闭 Valheim，双击安装包。向导会扫描 Steam 的库目录，也可手动选择包含 `valheim.exe` 的目录。没有 MOD 或配置需要更改时，向导显示「已是当前版本」并跳过备份。修复缺失文件、更新和卸载时，默认先备份存档和原有 BepInEx 文件。

选好游戏目录后，向导会进入「选择 MOD」。默认清单中的项目已勾选。勾选需要的 MOD 后点击「下一步」。安装器会补齐所选 MOD 在包内声明的依赖。重新安装或升级时，安装器会应用本次选择，移除此前由整合包安装且本次未选的插件。静默安装使用默认清单。

安装会补齐 `BepInEx/config` 中缺少的配置，更新时可以替换安装器写入且内容未修改的配置。勾选「用整合包配置覆盖已有同名配置」，可在本次安装中用包里的版本替换已有同名配置。勾选「跳过本次安装的存档和旧 MOD 备份」后，只暂存回滚所需的文件。两个选项默认都不勾选。

通过 Windows「已安装的应用」卸载。窗口会显示检查、备份和删除进度。卸载会移除整合包管理的 MOD、未修改的整合包配置和清理后变空的目录。改过的配置、自装 MOD 和游戏存档予以保留。安装器备份在 `%LOCALAPPDATA%\Valheim-Modpack\Backups`，最多保留最近 3 份。游戏内创建的备份按各自的规则保留。维护日志在同级的 `install.log`，向导本身的日志也会记录在系统临时目录。安装完可从 Steam 正常启动。

本机也可以使用 Windows 上的 PowerShell 7 和 Inno Setup 6.5+ 构建。

```powershell
pwsh -File scripts/build.ps1 -Profile profiles/valheim.json
```

正式构建产物位于 `dist/`。使用 `-StageOnly` 验证打包内容时，检查用的 ZIP 和清单位于 `dist-stage/`。
