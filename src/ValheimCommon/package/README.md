# ValheimCommon

ValheimCommon 1.0.5 是本地 MOD 共用的运行库。包含 ServerSync、物品和建造管理、内容分组、双语本地化、内嵌资源读取、XML 编解码和带镜像的存档读写。相关实现源自 Dreanegade 系列及 Ketanol 的 DreadRifts。每个 MOD 自行维护玩法、资源和译文。

## 安装

单机、房主、专服及加入者都需要 BepInExPack Valheim 5.4.2360、YamlDotNet 16.3.1 和一份 ValheimCommon 1.0.5。当前使用方为 Magic_Supremacy 3.1.10、Hunter_Legacy 1.1.19、Warrior_Glory 1.1.3、Epic Loot 0.16.101、ValheimWorks 1.2.1 和 DreadRifts 0.1.25。相同 MOD 在各端使用相同版本。

简繁中文下，魔法、猎人和战士系列共用的建造分类和用途标签显示为「远古起源」。配置中的分类名仍为 `Distant Origins`，升级时无需改动。

## 其他项目接入

项目引用 ValheimCommon.csproj，并将 Private 设为 false。也可以导入 Shared.targets，同时复用游戏程序集引用和 Resources 资源嵌入规则。插件入口声明以下依赖。

```csharp
[BepInDependency(ValheimCommon.CommonPlugin.Guid, ValheimCommon.CommonPlugin.Version)]
```

包清单添加 `Anonymous-ValheimCommon-1.0.5`。使用物品或建造管理器时，在插件 Awake 内创建 `using var registration = new ValheimCommon.ModRegistration(this, sync);`，在该作用域内注册物品与建筑。每个插件用自己的 GUID 创建 ServerSync.ConfigSync 并设置必需版本。客户端只在当前会话使用服务端规则。主配置中的详细配置开关控制是否持久化生成项，修改后需重启。

## Languages

Simplified and Traditional Chinese share one translation. All other languages use English. Each plugin owns its translation resources and gameplay data. Install one copy of this library on the server and every client.
