# Valheim 一键整合包

[英灵工坊物品 ID 与生成命令](src/ValheimWorks/ItemIDs.md) · [设备解锁与操作](src/ValheimWorks/package/README.md#设备与操作)

在 GitHub 仓库的 **Actions → 构建 Valheim 中文安装包 → Run workflow** 中选择分支，再在 `profile` 填写以下任一内容。工作流首次使用前需出现在默认分支。

- 仓库内的 `.r2z` 或 `.json` 路径，例如 `profiles/valheim.json`。
- 可直接下载文件的 HTTPS 链接。链接可以带查询参数或跳转，GitHub runner 需要能无需登录地读取文件。
- r2modman 或 Gale 导出的分享码，可带连字符或使用 32 位十六进制写法。Workflow 会先查 Thunderstore，再查 Hexium。

构建通过安装和卸载验证后，会按版本自动创建 **Releases**，例如 `v1.0.1`，并附上 `Valheim-Modpack-Setup-1.0.1.exe`、`Valheim-Modpack-Manual-1.0.1.zip` 和 `manifest.json`。可直接在 Workflow 的 `version` 填新版本，省去为每次发布修改仓库文件的步骤。留空时使用输入 JSON 的版本或仓库的 `version.json`。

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
- 大型 ZIP 按原文件的字节顺序切分，`path` 指向 `.zip.001`，`parts` 填分卷总数，`sha256` 填原始 ZIP 的 SHA-256。构建脚本在临时目录按序合并并校验，缺卷或校验失败会终止构建。Valheim Universal Upscaler 3.0.30 Normal 使用 6 卷，每卷不超过 48 MiB。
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

在 **Actions → 编译并发布独立 MOD → Run workflow** 的 `project` 填项目名（如 `AllInOne` 或 `ValheimCN`），也可以填 `src/AllInOne` 或 `src/AllInOne/AllInOne.csproj`。

- **只编译**　取消勾选 `publish`，运行结束后在该次运行的 **Artifacts** 下载独立 ZIP。可以重复编译同一版本。
- **编译并发布**　保持默认勾选 `publish`，上传 ZIP 后还会用 `package/manifest.json` 的版本创建独立 Release，例如 `AllInOne-v48.3.10`。发布新版本前更新该清单的 `version_number`。

ZIP 根目录包含 `manifest.json`、`README.md`、`icon.png` 和 `plugins/`。AllInOne 还包含 `patchers/AllInOne.Preloader.dll`，更新时请与主插件一起替换。外部依赖见清单的 `dependencies`。用整合包 Workflow 的 `Url` 来源导入这个 ZIP 时，依赖版本仍由整合包清单指定。

ValheimCN 的 `assets/` 嵌入插件 DLL，汉化词典直接从 DLL 加载。对于需要从 BepInEx 配置目录读取语言文件的 MOD，插件会同步随包分发的语言文件。其他配置只在缺失时补齐。项目需要 .NET 10 SDK，编译引用由 NuGet 恢复。本地构建 ZIP 的命令如下。

```powershell
pwsh -File scripts/build.ps1 -Mode BuildMod -Project AllInOne
pwsh -File scripts/build.ps1 -Mode BuildMod -Project ValheimCN
```

## 旧版沉浸式商人迁移

整合包从 v1.0.54 起移除了沉浸式商人，仓库已停止提供该 MOD 的独立构建。

从旧版升级时，安装器会移除清单内的商人 DLL。手动覆盖安装的玩家需要先移出 `BepInEx/plugins/Hypnogoogic-ImmersiveTrader/`，并检查其他目录有无 `ImmersiveTrader.dll` 副本。房主、加入者及专服需同步移除。请先备份角色、世界和 `BepInEx/data/ImmersiveTrader/`，商人专属地点和物品在缺少插件时可能无法加载。

## 生物驯养

AllInOne 已内置 LetMeTameYou 的驯养规则。默认驯服时间为 3 分钟，野生时一餐维持 10 分钟，驯服后为 40 分钟。驯养规则和配方在 F1 的 AllInOne 中设置，联机时以服务器为准。首次启动时可导入原独立 MOD 的 `LetMeTameYou_*.yml`，导入后请在 AllInOne 中修改规则。详见[中文设置手册](docs/LetMeTameYou/README.md)。

## 通用超分辨率与帧生成

从 v1.0.62 起，Windows 安装器默认勾选 [Valheim Universal Upscaler 3.0.30](https://www.nexusmods.com/valheim/mods/3432)（作者 kewb），可在「选择 MOD」页取消勾选。静默安装和手动 ZIP 也包含它。单机玩家、房主和加入者可各自选择画面设置，专服无需安装。已有旧版 Upscaler、OptiScaler 或其他接管 `dxgi.dll` 的插件时，请取消勾选，避免混装。

- **首次使用**　安装器按 Normal 版原有目录部署插件和图形运行库。支持 Windows 10/11 x64，可沿用 DirectX 11。需要 DirectX 12 时才添加 Steam 启动参数 `-force-d3d12`。
- **画面设置**　进入世界后按 F3 选择超分辨率技术和画质模式，按 F7 对比开关前后的画面。启用帧生成或 HDR、更换帧生成后端后需重启。F3 和 F7 也用于 AllInOne 的手动吸附和蓝图复制，可在 F1 中改绑 AllInOne 的快捷键。
- **卸载**　重新运行安装器并取消勾选，会移除整合包安装的插件和未改动的图形运行库。已有同名文件内容不同时，安装器会提示先处理冲突。请检查文件来源并备份，避免覆盖其他插件的运行库。

## 随整合包分发配置

在 `profiles/valheim.json` 的 `configs` 中，`.cfg` 按文件名、分组和键填写。字符串、数字和布尔值都可以直接写，其他选项由 MOD 在加载时补齐。`.json` 和 `.txt` 使用相对于 `BepInEx/config/` 的路径。`.json` 写完整的 JSON 内容，例如 Epic Loot 的掉落补丁。`.txt` 用字符串数组写，每个元素生成一行。安装器对这些文件使用相同的备份和覆盖规则。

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

关闭 Valheim，从 Release 下载 `Valheim-Modpack-Manual-<版本>.zip`。在 Steam 库中右键 Valheim，选择「管理 → 浏览本地文件」。将 ZIP 内的内容直接解压到打开的目录，让 `BepInEx/`、`winhttp.dll` 和 `valheim.exe` 位于同一层，然后从 Steam 启动游戏。

手动解压会按解压工具的提示处理同名文件。已有 MOD 或配置时，请先备份，再由自己决定是否覆盖同名配置、清理旧版 MOD。

手动 ZIP 只包含默认安装的 MOD。房主、加入者及专服须安装同一版本的 AllInOne 及其依赖。请在首次启动前对照[独立 MOD 迁移说明](src/AllInOne/Modules.md)，移走与内置功能冲突的插件 DLL 和旧预加载器，保留原配置。先用角色与世界副本验证导入结果。

## AllInOne 配置

整合包只分发 `BepInEx/config/Anonymous.AllInOne.defaults.cfg` 作为初始预设。首次启动时，AllInOne 从原独立 MOD 导入有对应功能的设置，已有的 AllInOne 用户值优先，缺少的值使用预设或插件默认值。启动后请通过 F1 或 `BepInEx/config/Anonymous.AllInOne.cfg` 调整。未发布的 AllInOne 开发版不提供迁移。

例如全新安装时，`[Resources]` 的 `RangeMeters` 为 25 米，`[Crafting.Containers]` 的 `RangeMeters` 为 0 表示继承公共范围，`[Production.Kiln]` 独立采用 5 米。若从独立 MOD 导入了自定义制作范围，该值将作为独立设置保留。联机时玩法配置以房主或专服为准。

物品配方图鉴默认关闭，已有本机配置保留原值。单机和联机都可在 F1 → AllInOne → 03 背包与制作中搜索「启用物品配方图鉴」，每位玩家独立开关。

箱子内容预览也默认关闭。在 F1 中搜索「启用箱子内容显示」即可单独开启。预览仍需通过守护石和箱子访问权限检查。其他偏好与玩法规则见[本机偏好与服务器规则](src/AllInOne/Modules.md#本机偏好与服务器规则)。

## 使用安装包安装与卸载

关闭 Valheim，双击安装包。向导会扫描 Steam 的库目录，也可手动选择包含 `valheim.exe` 的目录。普通安装没有 MOD 或配置需要更改时，向导显示「已是当前版本」并跳过备份。修复缺失文件、更新和卸载时，默认先备份存档和原有 BepInEx 文件。

选好游戏目录后，向导会进入「选择 MOD」。默认清单中的项目已勾选。勾选需要的 MOD 后点击「下一步」。安装器会补齐所选 MOD 在包内声明的依赖。重新安装或升级时，安装器会应用本次选择，移除此前由整合包安装且本次未选的插件。静默安装使用默认清单。

默认使用增量安装。安装器补齐 `BepInEx/config` 中缺少的配置，更新自己安装且未被修改的配置，保留自装 MOD 和个人修改。以下两个选项默认关闭。

- **破坏性安装** 在点击「安装」时弹出二次确认，显示具体路径和备份状态。确认后会清空游戏目录下整个 `BepInEx`，包括自装 MOD、配置、缓存和日志，再按本次选择重新安装。即使版本相同也会重装。选择「否」会留在向导中。静默安装不能启用此选项。游戏本体、角色和世界存档不在清理范围内。
- **跳过本次安装的存档和旧 MOD 备份** 只保留安装期间回滚所需的临时文件。若同时选择破坏性安装，成功后不保留旧目录副本。需要恢复个人配置时请勿勾选。

通过 Windows「已安装的应用」卸载。窗口会显示检查、备份和删除进度。卸载会移除整合包管理的 MOD、未修改的整合包配置和清理后变空的目录。改过的配置、自装 MOD 和游戏存档予以保留。安装器备份在 `%LOCALAPPDATA%\Valheim-Modpack\Backups`，最多保留最近 3 份。游戏内创建的备份按各自的规则保留。维护日志在同级的 `install.log`，向导本身的日志也会记录在系统临时目录。安装完可从 Steam 正常启动。

本机也可以使用 Windows 上的 PowerShell 7 和 Inno Setup 6.5+ 构建。

```powershell
pwsh -File scripts/build.ps1 -Profile profiles/valheim.json
```

正式构建产物位于 `dist/`。使用 `-StageOnly` 验证打包内容时，检查用的 ZIP 和清单位于 `dist-stage/`。
