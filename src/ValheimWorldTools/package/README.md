# Valheim World Tools

适用于 Windows 上的 Valheim。

- **游戏内立即备份**　单人或房主按 ESC，进入「世界维护」后点「立即备份」，会在游戏保存完成后备份当前世界与角色。联机访客可用 ESC 菜单的「立即备份」备份自己的角色。
- **旧世界补内容**　单人或房主在「世界维护」中选择世界地点、小 Boss 祭坛、魔法蘑菇、商人营地或矿洞，点「备份并执行」。只有成功备份当前世界后才会提交。商人营地使用 ImmersiveTrader，其余项目使用 Upgrade World。矿洞操作会添加缺失的 OreMines 地点，并保留基地保护。面板会显示命令输出。
- **定时备份**　默认关闭。在 `BepInEx/config/Anonymous.ValheimWorldTools.cfg` 中将「自动备份间隔（分钟）」填为 60，即可在游玩时每小时备份一次。最多保留最近 3 份自动备份。
- **主菜单存档备份**　查看整合包或本 MOD 的备份，也可以选择一个已有存档立即备份。选择历史版本并确认后，正常退出游戏。恢复程序会先备份将被覆盖的当前存档，再恢复选中的版本。

备份目录为 `%LOCALAPPDATA%\Valheim-Modpack\Backups`。支持本地存档与当前 Steam 账号在本机的云存档副本。Steam 云存档的备份会恢复到本地，之后可使用游戏的「管理存档」迁回 Steam Cloud。

从 Valheim Save Backup 手动升级时，先移除旧插件再安装 Valheim World Tools。历史备份可从主菜单继续查看。自动备份间隔在新的配置文件里设置，默认关闭。
