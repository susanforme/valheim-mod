# Valheim Save Backup

适用于 Windows 上的 Valheim。

- **游戏内立即备份**　按 ESC，选择「立即备份」。等待保存完成后，单人或房主的一份备份包含当前世界和角色，联机访客的一份备份包含自己的角色。
- **定时备份**　默认关闭。在 `BepInEx/config/Anonymous.ValheimSaveBackup.cfg` 中将「自动备份间隔（分钟）」填为 60，即可在游玩时每小时备份一次。最多保留最近 3 份自动备份。
- **主菜单存档备份**　查看整合包或本 MOD 的备份，也可以选择一个已有存档立即备份。选择历史版本并确认后，正常退出游戏。恢复程序会先备份将被覆盖的当前存档，再恢复选中的版本。

备份目录为 `%LOCALAPPDATA%\Valheim-Modpack\Backups`。支持本地存档与当前 Steam 账号在本机的云存档副本。Steam 云存档的备份会恢复到本地，之后可使用游戏的「管理存档」迁回 Steam Cloud。
