# Valheim 一键整合包

在 GitHub 仓库的 **Actions → 构建 Valheim 中文安装包 → Run workflow** 中选择分支，再在 `profile` 填写以下任一内容。工作流首次使用前需出现在默认分支。

- 仓库内的 `.r2z` 或 `.json` 路径，例如 `profiles/valheim.json`。
- 可直接下载文件的 HTTPS 链接。链接可以带查询参数或跳转，GitHub runner 需要能无需登录地读取文件。
- r2modman 或 Gale 导出的分享码，可带连字符或使用 32 位十六进制写法。Workflow 会先查 Thunderstore，再查 Hexium。

构建通过安装和卸载验证后，会按版本自动创建 **Releases**，例如 `v1.0.1`，并附上 `Valheim-Modpack-Setup.exe` 和 `manifest.json`。可直接在 Workflow 的 `version` 填新版本，省去为每次发布修改仓库文件的步骤。留空时使用输入 JSON 的版本或仓库的 `version.json`。

同一版本已有发布时，新构建使用 `v1.0.1+<清单哈希>` 标签。清单相同且附件齐全时，工作流复用现有发布。

## 目录结构和 MOD 清单

```text
src/          本地 C# MOD 项目，随项目保存 assets/ 打包资源
mods/         已编译的 MOD 包
profiles/     整合包构建配置
scripts/      构建和安装脚本
dist/         生成的安装包和版本清单
dist-mod/     独立 MOD ZIP
```

- `.r2z` 读取 `export.r2x` 中的固定版本、来源、启用状态和包内的 BepInEx 配置。没有来源的条目默认来自 Thunderstore。安装包版本读仓库根目录的 `version.json`。需要附加本地 MOD 时，在同目录放 `local-mods.json`，内容为一个包含 `mods` 数组的 JSON。
- 项目 JSON 使用 `version` 和 `mods`。每个条目包含 `name`、`version`、`source`，可选 `enabled`。Thunderstore 整合包的 `manifest.json` 也可直接作为输入，使用它的 `version_number` 和 `dependencies`。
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

ValheimCN 的 `assets/` 会嵌入插件 DLL，插件启动时会把缺失的词库和配置补到 BepInEx 的配置目录。项目需要 .NET 10 SDK，编译引用由 NuGet 恢复。本地构建 ZIP 的命令如下。

```powershell
pwsh -File scripts/build.ps1 -Mode BuildMod -Project ValheimCN
```

## 安装与卸载

关闭 Valheim，双击安装包。向导会扫描 Steam 的库目录，也可手动选择包含 `valheim.exe` 的目录。安装、更新和卸载之前，脚本会备份存档和原有 BepInEx 文件。现有的同名玩家文件如果内容不同，安装会指出冲突路径并停止。内容相同的玩家文件会直接复用。

覆盖更新和卸载都按已安装的文件清单清理。通过 Windows「已安装的应用」卸载。备份在 `%LOCALAPPDATA%\Valheim-Modpack\Backups`，维护日志在同级的 `install.log`，向导本身的日志也会记录在系统临时目录。安装完可从 Steam 正常启动。

本机也可以使用 Windows 上的 PowerShell 7 和 Inno Setup 6.5+ 构建。

```powershell
pwsh -File scripts/build.ps1 -Profile profiles/valheim.json
```

正式构建产物位于 `dist/`。使用 `-StageOnly` 验证打包内容时，检查用的 ZIP 和清单位于 `dist-stage/`。
