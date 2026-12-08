using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using FileSource = FileHelpers.FileSource;

namespace ValheimWorldTools;

internal static class SessionBackup
{
    private const float SaveTimeoutSeconds = 120f;
    private static bool running;

    internal static bool CanBackup()
    {
        Game game = Game.instance;
        ZNet network = ZNet.instance;
        return game != null && !game.IsShuttingDown() && network != null &&
            Player.m_localPlayer != null && (network.IsServer()
                ? ZNet.GetWorldIfIsHost() != null
                : ZNet.GetConnectionStatus() == ZNet.ConnectionStatus.Connected);
    }

    internal static IEnumerator Run(bool automatic, Action<string, bool> completed)
    {
        if (running)
        {
            completed("已有存档备份正在执行。", false);
            yield break;
        }

        running = true;
        string message = "备份已取消。";
        bool success = false;
        try
        {
            using var routine = SaveAndBackup(automatic, result => { message = result; success = true; });
            while (true)
            {
                bool moved;
                try
                {
                    moved = routine.MoveNext();
                }
                catch (Exception ex)
                {
                    message = "备份失败：" + ex.Message;
                    break;
                }

                if (!moved)
                    break;
                yield return routine.Current;
            }
        }
        finally
        {
            running = false;
            completed(message, success);
        }
    }

    private static IEnumerator<object> SaveAndBackup(bool automatic, Action<string> succeeded)
    {
        if (!CanBackup())
            throw new InvalidOperationException("请先进入游戏世界。");

        Game game = Game.instance;
        ZNet network = ZNet.instance;
        Player player = Player.m_localPlayer;
        PlayerProfile profile = game.GetPlayerProfile();
        World world = network.IsServer() ? ZNet.GetWorldIfIsHost() : null;
        string characterName = CheckName(profile?.GetFilename());
        string worldName = world == null ? null : CheckName(world.m_fileName);
        float deadline = Time.realtimeSinceStartup + SaveTimeoutSeconds;

        void CheckSession()
        {
            if (!CanBackup() || game != Game.instance || network != ZNet.instance ||
                player != Player.m_localPlayer || !ReferenceEquals(profile, game.GetPlayerProfile()) ||
                !ReferenceEquals(world, network.IsServer() ? ZNet.GetWorldIfIsHost() : null))
                throw new InvalidOperationException("游戏会话已经结束或切换。");
        }

        void CheckDeadline()
        {
            CheckSession();
            if (Time.realtimeSinceStartup >= deadline)
                throw new TimeoutException("未能在规定时间内确认存档写入完成。");
        }

        while (world != null && network.IsSaving())
        {
            CheckDeadline();
            yield return null;
        }

        DateTime oldCharacter;
        DateTime oldWorld;
        FileSource oldCharacterSource;
        FileSource oldWorldSource;
        while (true)
        {
            CheckDeadline();
            oldCharacterSource = profile.m_fileSource;
            oldWorldSource = world?.m_fileSource ?? FileSource.Local;
            oldCharacter = CharacterStamp(characterName, oldCharacterSource);
            oldWorld = world == null ? DateTime.MinValue : WorldStamp(worldName, oldWorldSource);
            // Steam's file timestamps have second-level precision.
            if (!InCurrentCloudSecond(oldCharacterSource, oldCharacter) &&
                !InCurrentCloudSecond(oldWorldSource, oldWorld))
                break;
            yield return new WaitForSecondsRealtime(0.2f);
        }

        if (!network.EnoughDiskSpaceAvailable(out _))
            throw new IOException("游戏报告当前存档空间不足。");
        CheckSession();
        float previousWorldStart = network.SaveThreadStartTime;
        float previousWorldDone = network.SaveDoneTime;

        game.SavePlayerProfile(setLogoutPoint: false);
        if (world != null)
        {
            // This direct host call does not instruct connected clients to save.
            network.Save(sync: false, saveOtherPlayerProfiles: false, waitForNextFrame: false);
            if (!network.IsSaving() || network.SaveThreadStartTime <= previousWorldStart)
                throw new IOException("游戏未开始保存当前世界。");
            while (network.IsSaving() || network.SaveDoneTime <= previousWorldDone)
            {
                CheckDeadline();
                yield return null;
            }
        }

        CheckDeadline();
        FileSource characterSource = profile.m_fileSource;
        FileSource worldSource = world?.m_fileSource ?? FileSource.Local;
        DateTime characterWritten = CharacterStamp(characterName, characterSource);
        DateTime worldWritten = world == null ? DateTime.MinValue : WorldStamp(worldName, worldSource);
        if (characterWritten <= oldCharacter || (world != null && worldWritten <= oldWorld))
            throw new IOException("游戏未确认写入新的存档，已保留原有备份。");

        bool characterCloud = IsCloud(characterSource);
        bool? worldCloud = world == null ? null : IsCloud(worldSource);
        var backup = Task.Run(() => BackupStore.CreateSessionBackup(
            characterName, characterCloud, worldName, worldCloud, automatic,
            characterWritten, worldName == null ? null : worldWritten));
        while (!backup.IsCompleted)
            yield return null;

        string path = backup.GetAwaiter().GetResult();
        string target = worldName == null ? "角色" : "世界与角色";
        succeeded(target + "备份完成：" + Path.GetFileName(path));
    }

    private static bool InCurrentCloudSecond(FileSource source, DateTime stamp) =>
        source == FileSource.Cloud && DateTime.UtcNow.Subtract(stamp) < TimeSpan.FromSeconds(1);

    private static string CheckName(string name)
    {
        if (string.IsNullOrEmpty(name) || name == "." || name == ".." || name.IndexOfAny(new[] { '/', '\\', ':' }) >= 0)
            throw new IOException("无法识别当前存档文件名。");
        return name;
    }

    private static bool IsCloud(FileSource source) => source switch
    {
        FileSource.Cloud => true,
        FileSource.Local or FileSource.Legacy => false,
        _ => throw new IOException("无法确认当前存档使用本地还是 Steam Cloud。")
    };

    private static DateTime CharacterStamp(string name, FileSource source)
    {
        IsCloud(source);
        return FileStamp(PlayerProfile.GetPath(source, name), source);
    }

    private static DateTime WorldStamp(string name, FileSource source)
    {
        bool cloud = IsCloud(source);
        string root = World.GetWorldSavePath(source).TrimEnd('/', '\\') + "/" + name + "/";
        if (cloud || Directory.Exists(root))
        {
            string[] files = FileHelpers.GetFiles(source, root, "*.ok");
            if (files == null)
                throw new IOException("无法读取当前世界的保存状态。");
            string latest = null;
            long generation = -1;
            foreach (string file in files)
            {
                string filename = Path.GetFileName(file);
                if (!filename.StartsWith("_main.", StringComparison.OrdinalIgnoreCase) ||
                    !filename.EndsWith(".ok", StringComparison.OrdinalIgnoreCase) ||
                    filename.Length <= 9 || !long.TryParse(filename.Substring(6, filename.Length - 9), out long current) ||
                    current <= generation)
                    continue;
                generation = current;
                latest = file;
            }
            if (latest != null)
                return FileStamp(latest, source);
        }
        return FileStamp(World.GetDBPath(name, source), source);
    }

    private static DateTime FileStamp(string path, FileSource source) =>
        FileHelpers.Exists(path, source) ? FileHelpers.GetLastWriteTime(path, source).ToUniversalTime() : DateTime.MinValue;
}
