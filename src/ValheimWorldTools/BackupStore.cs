using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace ValheimWorldTools;

internal sealed class SaveEntry
{
    private static readonly string SteamPrefix = Path.Combine("saves", "steam") + Path.DirectorySeparatorChar;

    internal SaveEntry(string id, string name, bool world, string source, string relativeFolder, DateTime timestamp)
    {
        Id = id;
        Name = name;
        IsWorld = world;
        Source = source;
        RelativeFolder = relativeFolder;
        Timestamp = timestamp;
    }

    internal string Id { get; }
    internal string Name { get; }
    internal bool IsWorld { get; }
    internal string Kind => IsWorld ? "世界" : "角色";
    internal string Source { get; }
    internal string RelativeFolder { get; }
    internal bool IsSteamCloud => RelativeFolder.StartsWith(SteamPrefix, StringComparison.OrdinalIgnoreCase);
    internal DateTime Timestamp { get; }
}

internal static class BackupStore
{
    private const int AutomaticLimit = 3;
    private const string AutomaticMarker = ".valheim-save-backup-automatic";
    private const string AutomaticSignature = "ValheimSaveBackup.Automatic/v1";
    private const string RetiredPrefix = ".retired-";
    private static readonly Regex CommitMarker = new Regex(@"^_main\.(\d+)\.ok$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex NativeBackupName = new Regex(@"_backup_[a-z_]+-\d{8}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex AutomaticFolder = new Regex(@"^\d{8}-\d{6}-[0-9a-f]{8}-automatic$", RegexOptions.CultureInvariant);
    private static readonly StringComparer Paths = StringComparer.OrdinalIgnoreCase;
    private static readonly string[] SaveFolders = { "worlds_local", "characters_local", "worlds", "characters" };

    private static string LocalAppData
    {
        get
        {
            string path = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.IsPathRooted(path) ? path : throw new IOException("无法找到当前 Windows 用户的数据目录。");
        }
    }
    internal static string Root => Path.Combine(LocalAppData, "Valheim-Modpack", "Backups");
    private static string LocalSaves => Path.GetFullPath(Path.Combine(LocalAppData, "..", "LocalLow", "IronGate", "Valheim"));

    internal static IReadOnlyList<SaveEntry> ListLive()
    {
        var entries = new List<SaveEntry>();
        ReadSaves(entries, LocalSaves, "本地", Path.Combine("saves", "local"), null);
        var steam = ActiveSteamSaves();
        if (steam != null)
            ReadSaves(entries, steam.Item1, "Steam 云存档（本机）", Path.Combine("saves", "steam", steam.Item2), null);
        return entries.OrderBy(entry => entry.Kind).ThenBy(entry => entry.Name).ToArray();
    }

    internal static IReadOnlyList<SaveEntry> ListBackups()
    {
        var entries = new List<SaveEntry>();
        foreach (var snapshot in Folders(Root))
        {
            string name = Path.GetFileName(snapshot);
            if (name.StartsWith(".", StringComparison.Ordinal))
                continue;

            DateTime time = Directory.GetLastWriteTime(snapshot);
            if (name.Length >= 15 && DateTime.TryParseExact(name.Substring(0, 15), "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
                time = parsed;

            string label = IsAutomaticSnapshot(snapshot) ? "（定时）" : "";
            string saves = Path.Combine(snapshot, "saves");
            ReadSaves(entries, Path.Combine(saves, "local"), "本地备份" + label, Path.Combine("saves", "local"), time);
            foreach (string account in Folders(Path.Combine(saves, "steam")))
            {
                string accountId = Path.GetFileName(account);
                if (uint.TryParse(accountId, NumberStyles.None, CultureInfo.InvariantCulture, out _))
                    ReadSaves(entries, account, "Steam 云存档备份 " + accountId + label, Path.Combine("saves", "steam", accountId), time);
            }
        }
        return entries.OrderByDescending(entry => entry.Timestamp).ThenBy(entry => entry.Name).ToArray();
    }

    internal static string CreateBackup(SaveEntry entry)
    {
        using var guard = AcquireMaintenance();
        var selected = ListLive().FirstOrDefault(item => Paths.Equals(item.Id, entry.Id))
            ?? throw new IOException("找不到选中的存档，请刷新列表。");
        return CreateSnapshot(SaveItems(selected), selected.RelativeFolder, "", selected);
    }

    internal static string SnapshotName(SaveEntry entry)
    {
        string prefix = Path.GetFullPath(Root) + Path.DirectorySeparatorChar;
        string path = Path.GetFullPath(entry.Id);
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            throw new IOException("无法识别选中的备份目录。");
        int separator = path.IndexOf(Path.DirectorySeparatorChar, prefix.Length);
        if (separator <= prefix.Length || path[prefix.Length] == '.')
            throw new IOException("无法识别选中的备份目录。");
        return path.Substring(prefix.Length, separator - prefix.Length);
    }

    internal static string DeleteSnapshot(SaveEntry entry)
    {
        using var guard = AcquireMaintenance();
        var selected = ListBackups().FirstOrDefault(item => Paths.Equals(item.Id, entry.Id))
            ?? throw new IOException("备份已不存在，请重新选择。");
        string name = SnapshotName(selected);
        string snapshot = Path.Combine(Root, name);
        ReadSafeTree(snapshot, out _, out _);

        string deleting = Path.Combine(Root, ".deleting-" + name + "-" + Guid.NewGuid().ToString("N"));
        Directory.Move(snapshot, deleting);
        try
        {
            ReadSafeTree(deleting, out var directories, out var files);
            foreach (string file in files)
            {
                RequireSafePath(file);
                File.Delete(file);
            }
            for (int i = directories.Count - 1; i >= 0; i--)
            {
                RequireSafePath(directories[i]);
                Directory.Delete(directories[i]);
            }
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            throw new IOException("备份已移出列表，仍有文件未删除：" + deleting, ex);
        }
        return name;
    }

    internal static string CreateSessionBackup(string characterFileName, bool? characterCloud,
        string worldFileName, bool? worldCloud, bool automatic,
        DateTime? characterWrittenUtc = null, DateTime? worldWrittenUtc = null)
    {
        using var guard = AcquireMaintenance();
        var wait = Stopwatch.StartNew();
        SaveEntry character;
        SaveEntry world;
        while (true)
        {
            var live = ListLive();
            character = FindLiveSave(live, characterFileName, false, characterCloud);
            world = worldFileName == null ? null : FindLiveSave(live, worldFileName, true, worldCloud);
            bool characterReady = character != null && IsCurrentSave(character, characterWrittenUtc);
            bool worldReady = worldFileName == null || world != null && IsCurrentSave(world, worldWrittenUtc);
            if (characterReady && worldReady)
                break;

            if (!characterReady && (characterCloud != true || wait.Elapsed.TotalSeconds >= 10))
                throw new IOException($"当前角色存档「{characterFileName}」尚未在本机更新或文件不完整。");
            if (!worldReady && (worldCloud != true || wait.Elapsed.TotalSeconds >= 10))
                throw new IOException($"当前世界存档「{worldFileName}」尚未在本机更新或文件不完整。");
            Thread.Sleep(250);
        }

        if (automatic)
            CleanRetiredBackups();
        string snapshot = PublishSnapshot(automatic ? "-automatic" : "", staging =>
        {
            CopySnapshotItems(staging, SaveItems(character), character.RelativeFolder, character, characterWrittenUtc);
            if (world != null)
                CopySnapshotItems(staging, SaveItems(world), world.RelativeFolder, world, worldWrittenUtc);
            if (automatic)
                File.WriteAllText(Path.Combine(staging, AutomaticMarker), AutomaticSignature);
        });
        if (automatic)
            RotateAutomaticBackups(snapshot);
        return snapshot;
    }

    private static SaveEntry FindLiveSave(IReadOnlyList<SaveEntry> live, string fileName, bool world, bool? cloud)
    {
        string kind = world ? "世界" : "角色";
        if (string.IsNullOrWhiteSpace(fileName) || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            fileName.IndexOfAny(new[] { '/', '\\', ':' }) >= 0 || fileName == "." || fileName == "..")
            throw new IOException("无法识别当前" + kind + "存档名称。");

        string extension = Path.GetExtension(fileName);
        bool hasSaveExtension = world ? Paths.Equals(extension, ".db") || Paths.Equals(extension, ".fwl") : Paths.Equals(extension, ".fch");
        string stem = hasSaveExtension ? Path.GetFileNameWithoutExtension(fileName) : fileName;
        var candidates = live.Where(entry => entry.IsWorld == world &&
            (cloud == null || entry.IsSteamCloud == cloud.Value));
        var matches = candidates.Where(entry => Paths.Equals(entry.Name, fileName)).Take(2).ToArray();
        if (matches.Length == 0 && fileName != stem)
            matches = candidates.Where(entry => Paths.Equals(entry.Name, stem)).Take(2).ToArray();
        if (matches.Length > 1)
            throw new IOException($"本机有多份同名{kind}存档「{fileName}」，无法确认当前存档。");
        return matches.FirstOrDefault();
    }

    private static bool IsCurrentSave(SaveEntry entry, DateTime? writtenUtc, string id = null)
    {
        if (!writtenUtc.HasValue)
            return true;
        id = id ?? entry.Id;
        string savedFile = entry.IsWorld && Directory.Exists(id) ? FindWorldCommit(id, entry.Name) : id;
        RequireSafePath(savedFile);
        return File.GetLastWriteTimeUtc(savedFile) > writtenUtc.Value.AddSeconds(-1);
    }

    private static bool IsAutomaticSnapshot(string path, bool retired = false)
    {
        string name = Path.GetFileName(path);
        if (retired)
        {
            if (!name.StartsWith(RetiredPrefix, StringComparison.Ordinal))
                return false;
            name = name.Substring(RetiredPrefix.Length);
        }
        if (!AutomaticFolder.IsMatch(name))
            return false;
        string marker = Path.Combine(path, AutomaticMarker);
        if (!HasSafePath(marker))
            return false;
        var info = new FileInfo(marker);
        return info.Exists && info.Length == AutomaticSignature.Length && File.ReadAllText(marker) == AutomaticSignature;
    }

    private static void RotateAutomaticBackups(string current)
    {
        try
        {
            foreach (string previous in Folders(Root).Where(path => !Paths.Equals(path, current) && IsAutomaticSnapshot(path))
                .OrderByDescending(path => File.GetLastWriteTimeUtc(Path.Combine(path, AutomaticMarker)))
                .ThenByDescending(path => path, Paths).Skip(AutomaticLimit - 1))
                RetireAutomaticSnapshot(previous);
        }
        catch (Exception failure) when (failure is IOException || failure is UnauthorizedAccessException)
        {
            try
            {
                RetireAutomaticSnapshot(current);
                CleanRetiredBackups();
            }
            catch (Exception cleanup) when (cleanup is IOException || cleanup is UnauthorizedAccessException)
            {
                throw new IOException("定时备份轮换失败，请检查备份目录：" + Root,
                    new AggregateException(failure, cleanup));
            }
            throw new IOException("无法清理旧的定时备份，本次定时备份未保留。", failure);
        }
        CleanRetiredBackups();
    }

    private static void RetireAutomaticSnapshot(string path)
    {
        if (!IsAutomaticSnapshot(path))
            throw new IOException("无法确认要轮换的定时备份：" + path);
        ReadSafeTree(path, out _, out _);
        Directory.Move(path, Path.Combine(Root, RetiredPrefix + Path.GetFileName(path)));
    }

    private static void CleanRetiredBackups()
    {
        foreach (string path in Folders(Root).Where(path => IsAutomaticSnapshot(path, retired: true)))
        {
            try
            {
                DeleteRetiredSnapshot(path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new IOException("无法清理已轮换的定时备份，稍后将重试：" + path, ex);
            }
        }
    }

    private static void ReadSafeTree(string path, out List<string> directories, out List<string> files)
    {
        // Enumerate before deleting anything and never recurse through a junction.
        directories = new List<string> { path };
        files = new List<string>();
        for (int i = 0; i < directories.Count; i++)
        {
            RequireSafePath(directories[i]);
            foreach (string item in Directory.EnumerateFileSystemEntries(directories[i]))
            {
                RequireSafePath(item);
                if (Directory.Exists(item))
                    directories.Add(item);
                else
                    files.Add(item);
            }
        }
    }

    private static void DeleteRetiredSnapshot(string path)
    {
        if (!IsAutomaticSnapshot(path, retired: true))
            throw new IOException("无法确认已轮换的定时备份：" + path);
        ReadSafeTree(path, out var directories, out var files);
        string marker = Path.Combine(path, AutomaticMarker);
        foreach (string file in files.Where(file => !Paths.Equals(file, marker)))
        {
            RequireSafePath(file);
            File.Delete(file);
        }
        for (int i = directories.Count - 1; i > 0; i--)
        {
            RequireSafePath(directories[i]);
            Directory.Delete(directories[i]);
        }
        RequireSafePath(marker);
        File.Delete(marker);
        Directory.Delete(path);
    }

    internal static string Restore(string backupId)
    {
        using var guard = AcquireMaintenance();
        RequireGameClosed();
        var selected = ListBackups().FirstOrDefault(item => Paths.Equals(item.Id, backupId))
            ?? throw new IOException("备份不存在或存档文件不完整，请刷新列表。");

        string targetFolder = selected.IsWorld ? "worlds_local" : "characters_local";
        var destination = Path.Combine(LocalSaves, targetFolder);
        CreateSafeDirectory(destination);
        string name = selected.Name;
        string[] candidates = selected.IsWorld
            ? new[] { name, name + ".db", name + ".fwl" }
            : new[] { name + ".fch" };
        var previous = candidates.Select(item => Path.Combine(destination, item)).Where(Exists).ToArray();
        string staging = Path.Combine(destination, ".restore-" + Guid.NewGuid().ToString("N"));
        string incoming = Path.Combine(staging, "incoming");
        string displaced = Path.Combine(staging, "previous");
        var movedPrevious = new List<string>();
        var movedIncoming = new List<string>();
        bool keepStaging = false;
        string safety = "";

        try
        {
            CreateSafeDirectory(incoming);
            CreateSafeDirectory(displaced);
            CopyItems(SaveItems(selected), incoming);
            SaveItems(selected, Path.Combine(incoming, Path.GetFileName(selected.Id)));
            // Commit the safety copy before touching the live save.
            if (previous.Length != 0)
                safety = CreateSnapshot(previous, Path.Combine("saves", "local", targetFolder), "-before-restore");

            RequireGameClosed();
            foreach (var item in previous)
            {
                MoveItem(item, Path.Combine(displaced, Path.GetFileName(item)));
                movedPrevious.Add(item);
            }
            foreach (var item in Directory.GetFileSystemEntries(incoming))
            {
                string target = Path.Combine(destination, Path.GetFileName(item));
                MoveItem(item, target);
                movedIncoming.Add(target);
            }
            return safety;
        }
        catch (Exception failure)
        {
            try
            {
                foreach (var item in movedIncoming)
                    MoveItem(item, Path.Combine(incoming, Path.GetFileName(item)));
                foreach (var item in movedPrevious)
                    MoveItem(Path.Combine(displaced, Path.GetFileName(item)), item);
            }
            catch (Exception rollbackFailure)
            {
                keepStaging = true;
                throw new IOException("恢复未完成，原文件保留在：" + staging + "。恢复前备份：" + safety,
                    new AggregateException(failure, rollbackFailure));
            }
            throw;
        }
        finally
        {
            if (!keepStaging)
                CleanStaging(staging);
        }
    }

    private static void ReadSaves(List<SaveEntry> entries, string root, string source, string prefix, DateTime? time)
    {
        foreach (string folder in SaveFolders)
        {
            string directory = Path.Combine(root, folder);
            if (!Directory.Exists(directory) || !HasSafePath(directory))
                continue;
            bool world = folder.StartsWith("worlds", StringComparison.Ordinal);
            string extension = world ? ".db" : ".fch";
            var candidates = Directory.EnumerateFiles(directory)
                .Where(file => Paths.Equals(Path.GetExtension(file), extension));
            if (world)
                candidates = candidates.Concat(Folders(directory));
            foreach (var path in candidates)
            {
                if (!HasSafePath(path))
                    continue;
                string name = Directory.Exists(path) ? Path.GetFileName(path) : Path.GetFileNameWithoutExtension(path);
                if (NativeBackupName.IsMatch(name))
                    continue;
                var entry = new SaveEntry(path, name, world, source, Path.Combine(prefix, folder),
                    time ?? File.GetLastWriteTime(path));
                try
                {
                    SaveItems(entry);
                    entries.Add(entry);
                }
                catch (IOException)
                {
                    // A partial or interrupted save cannot be offered for restoration.
                }
            }
        }
    }

    private static string[] SaveItems(SaveEntry entry, string id = null)
    {
        id = id ?? entry.Id;
        if (!entry.IsWorld)
        {
            RequireFile(id);
            return new[] { id };
        }
        if (!Directory.Exists(id))
        {
            string meta = Path.ChangeExtension(id, ".fwl");
            RequireFile(id);
            RequireFile(meta);
            return new[] { id, meta };
        }

        string lastMarker = FindWorldCommit(id, entry.Name);
        foreach (string extension in new[] { ".db2", ".fwl2", ".chunks" })
            RequireFile(Path.ChangeExtension(lastMarker, extension));
        return new[] { id };
    }

    private static string FindWorldCommit(string id, string name)
    {
        RequireSafePath(id);
        string lastMarker = null;
        long lastGeneration = -1;
        foreach (string file in Directory.EnumerateFiles(id, "_main.*.ok"))
        {
            var match = CommitMarker.Match(Path.GetFileName(file));
            if (match.Success && long.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out long generation) && generation > lastGeneration)
            {
                lastMarker = file;
                lastGeneration = generation;
            }
        }
        if (lastMarker == null)
            throw new IOException("世界存档缺少保存完成标记：" + name);

        RequireSafePath(lastMarker);
        return lastMarker;
    }

    private static string CreateSnapshot(string[] items, string folder, string suffix, SaveEntry selected = null) =>
        PublishSnapshot(suffix, staging => CopySnapshotItems(staging, items, folder, selected));

    private static void CopySnapshotItems(string staging, string[] items, string folder, SaveEntry selected, DateTime? writtenUtc = null)
    {
        string destination = Path.Combine(staging, folder);
        CopyItems(items, destination);
        if (selected != null)
        {
            string copiedId = Path.Combine(destination, Path.GetFileName(selected.Id));
            SaveItems(selected, copiedId);
            if (!IsCurrentSave(selected, writtenUtc, copiedId))
                throw new IOException($"{selected.Kind}存档「{selected.Name}」在备份时退回至旧版本，请重试。");
        }
    }

    private static string PublishSnapshot(string suffix, Action<string> populate)
    {
        CreateSafeDirectory(Root);
        string id = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + suffix;
        string ready = Path.Combine(Root, id);
        string staging = Path.Combine(Root, ".pending-" + id);
        try
        {
            populate(staging);
            Directory.Move(staging, ready);
            return ready;
        }
        finally
        {
            CleanStaging(staging);
        }
    }

    private static void CopyItems(string[] items, string directory)
    {
        CreateSafeDirectory(directory);
        var looseFiles = items.Where(item => !Directory.Exists(item)).ToArray();
        var looseFileStamps = looseFiles.Select(Stamp).ToArray();
        foreach (var item in items)
        {
            RequireSafePath(item);
            var destination = Path.Combine(directory, Path.GetFileName(item));
            if (!Directory.Exists(item))
            {
                CopyFile(item, destination);
                continue;
            }

            CreateSafeDirectory(destination);
            string[] files = TreeFiles(item).OrderBy(path => path, Paths).ToArray();
            var stamps = files.Select(Stamp).ToArray();
            for (int i = 0; i < files.Length; i++)
            {
                string to = Path.Combine(destination, files[i].Substring(item.Length + 1));
                CreateSafeDirectory(Path.GetDirectoryName(to));
                CopyFile(files[i], to);
            }
            if (!files.SequenceEqual(TreeFiles(item).OrderBy(path => path, Paths), Paths) ||
                !stamps.SequenceEqual(files.Select(Stamp)))
                throw new IOException("复制期间世界存档发生变化，请等保存完成后重试。");
        }
        // Legacy world metadata and database are separate files. Verify both across the full copy.
        if (!looseFileStamps.SequenceEqual(looseFiles.Select(Stamp)))
            throw new IOException("复制期间存档发生变化，请等保存完成后重试。");
    }

    private static Tuple<long, DateTime> Stamp(string path)
    {
        var info = new FileInfo(path);
        return Tuple.Create(info.Length, info.LastWriteTimeUtc);
    }

    private static void CopyFile(string source, string destination)
    {
        RequireSafePath(source);
        var before = Stamp(source);
        using (var input = File.Open(source, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (var output = File.Open(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            input.CopyTo(output);
        if (!before.Equals(Stamp(source)))
            throw new IOException("复制期间存档发生变化，请等保存完成后重试。");
        File.SetLastWriteTimeUtc(destination, before.Item2);
    }

    private static IEnumerable<string> TreeFiles(string directory)
    {
        RequireSafePath(directory);
        foreach (string file in Directory.EnumerateFiles(directory))
        {
            RequireSafePath(file);
            yield return file;
        }
        foreach (string child in Directory.EnumerateDirectories(directory))
            foreach (string file in TreeFiles(child))
                yield return file;
    }

    private static IEnumerable<string> Folders(string root) =>
        Directory.Exists(root) && HasSafePath(root)
            ? Directory.EnumerateDirectories(root).Where(HasSafePath)
            : Enumerable.Empty<string>();

    private static bool Exists(string path)
    {
        RequireSafePath(path);
        return File.Exists(path) || Directory.Exists(path);
    }

    private static void RequireFile(string path)
    {
        RequireSafePath(path);
        if (!File.Exists(path) || new FileInfo(path).Length == 0)
            throw new IOException("存档文件缺失或为空：" + Path.GetFileName(path));
    }

    private static void CreateSafeDirectory(string path)
    {
        RequireSafePath(path);
        Directory.CreateDirectory(path);
    }

    private static void RequireSafePath(string path)
    {
        if (!HasSafePath(path))
            throw new IOException("备份或存档路径含符号链接，无法安全处理：" + path);
    }

    private static bool HasSafePath(string path)
    {
        for (string current = Path.GetFullPath(path); !string.IsNullOrEmpty(current); current = Path.GetDirectoryName(current))
        {
            try
            {
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    return false;
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }
        return true;
    }

    private static void MoveItem(string source, string target)
    {
        RequireSafePath(source);
        if (Exists(target))
            throw new IOException("存档目标已存在：" + Path.GetFileName(target));
        if (Directory.Exists(source))
            Directory.Move(source, target);
        else
            File.Move(source, target);
    }

    private static void CleanStaging(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, true);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static Tuple<string, string> ActiveSteamSaves()
    {
        if (Environment.OSVersion.Platform != PlatformID.Win32NT)
            return null;
        try
        {
            if (!(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\ActiveProcess", "ActiveUser", null) is int active) || active == 0)
                return null;
            string account = unchecked((uint)active).ToString(CultureInfo.InvariantCulture);
            var steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
            if (!Path.IsPathRooted(steam))
                return null;
            return Tuple.Create(Path.Combine(steam, "userdata", account, "892970", "remote"), account);
        }
        catch (SecurityException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (IOException) { return null; }
    }

    private static void RequireGameClosed()
    {
        foreach (string name in new[] { "valheim", "valheim_server" })
        {
            var running = Process.GetProcessesByName(name);
            foreach (var process in running)
                process.Dispose();
            if (running.Length != 0)
                throw new IOException("请先完全退出 Valheim，再恢复存档。");
        }
    }

    private static IDisposable AcquireMaintenance()
    {
        var mutex = new Mutex(false, "ValheimSaveBackup.Maintenance");
        try
        {
            if (mutex.WaitOne(0))
                return new MaintenanceLock(mutex);
        }
        catch (AbandonedMutexException)
        {
            return new MaintenanceLock(mutex);
        }
        mutex.Dispose();
        throw new IOException("已有存档备份或恢复任务正在执行。");
    }

    private sealed class MaintenanceLock : IDisposable
    {
        private readonly Mutex mutex;

        internal MaintenanceLock(Mutex mutex) => this.mutex = mutex;

        public void Dispose()
        {
            mutex.ReleaseMutex();
            mutex.Dispose();
        }
    }
}
