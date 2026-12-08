# Valheim 一键整合包

在 GitHub 仓库的 **Actions → 构建 Valheim 中文安装包 → Run workflow** 中选择分支，再在 `profile` 填写以下任一内容。工作流首次使用前需出现在默认分支。

- 仓库内的 `.r2z` 或 `.json` 路径，例如 `profiles/valheim.json`。
- 可直接下载文件的 HTTPS 链接。链接可以带查询参数或跳转，GitHub runner 需要能无需登录地读取文件。
- r2modman 或 Gale 导出的分享码，可带连字符或使用 32 位十六进制写法。Workflow 会先查 Thunderstore，再查 Hexium。

构建通过安装和卸载验证后，会按版本自动创建 **Releases**，例如 `v1.0.1`，并附上 `Valheim-Modpack-Setup.exe` 和 `manifest.json`。可直接在 Workflow 的 `version` 填新版本，省去为每次发布修改仓库文件的步骤。留空时使用输入 JSON 的版本或仓库的 `version.json`。

## MOD 清单

- `.r2z` 读取 `export.r2x` 中的固定版本、来源、启用状态和包内的 BepInEx 配置。没有来源的条目默认来自 Thunderstore。安装包版本读仓库根目录的 `version.json`。需要附加本地 MOD 时，在同目录放 `local-mods.json`，内容为一个包含 `mods` 数组的 JSON。
- 项目 JSON 使用 `version` 和 `mods`。每个条目包含 `name`、`version`、`source`，可选 `enabled`。Thunderstore 整合包的 `manifest.json` 也可直接作为输入，使用它的 `version_number` 和 `dependencies`。
- Thunderstore 和 Hexium 条目的 `name` 使用 `团队-包名`。Local 条目还需 `path`，指向同一分支中的 MOD 包目录或 ZIP。目录里放已编译的 DLL、配置和资源，布局与 Thunderstore 包一致。
- 清单需列全希望安装的固定版本，包括依赖和 `denikson-BepInExPack_Valheim`。仓库里的示例只包含加载器。工作流按列出的版本构建，禁用条目只保留在输出清单中。

```json
{
  "mods": [
    {
      "name": "MyMod",
      "version": "0.1.0",
      "source": "Local",
      "path": "mods/local/MyMod"
    }
  ]
}
```

这是 `local-mods.json` 的示例。使用下载链接或分享码时，从仓库里的 `local-mods.json` 加入 Local MOD。使用仓库里的项目 JSON 时，可以直接把同一条目加到该 JSON 的 `mods` 数组。构建产物的 manifest 用来对比发布版本，包含 MOD 来源、版本、文件 SHA-256 和构建的 Git 提交。对下载链接或分享码，manifest 记录下载文件的 SHA-256，原始链接和分享码留在 Workflow 输入中。

## 安装与卸载

关闭 Valheim，双击安装包。向导会扫描 Steam 的库目录，也可手动选择包含 `valheim.exe` 的目录。安装、更新和卸载之前，脚本会备份存档和原有 BepInEx 文件。现有的同名玩家文件如果内容不同，安装会指出冲突路径并停止。内容相同的玩家文件会直接复用。

覆盖更新和卸载都按已安装的文件清单清理。通过 Windows「已安装的应用」卸载。备份在 `%LOCALAPPDATA%\Valheim-Modpack\Backups`，维护日志在同级的 `install.log`，向导本身的日志也会记录在系统临时目录。安装完可从 Steam 正常启动。

本机也可以使用 Windows 上的 PowerShell 7 和 Inno Setup 6.5+ 构建。

```powershell
pwsh -File scripts/build.ps1 -Profile profiles/valheim.json
```

正式构建产物位于 `dist/`。使用 `-StageOnly` 验证打包内容时，检查用的 ZIP 和清单位于 `dist-stage/`。
