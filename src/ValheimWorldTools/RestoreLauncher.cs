using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace ValheimWorldTools;

internal static class RestoreLauncher
{
    private const string WorkerResource = "ValheimWorldTools.RestoreWorker.exe";
    private const string PendingStatus = "等待 Valheim 完全退出后恢复。";
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
    private static string ModpackDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Valheim-Modpack");
    private static string WorkDirectory => Path.Combine(ModpackDirectory, "SaveRestore");
    private static string StatusPath => Path.Combine(WorkDirectory, "restore-status.txt");
    private static string RequestPath => Path.Combine(WorkDirectory, "restore-request.txt");

    internal static string Queue(SaveEntry entry)
    {
        if (Environment.OSVersion.Platform != PlatformID.Win32NT)
            throw new PlatformNotSupportedException("退出后恢复目前支持 Windows。");
        if (entry == null || string.IsNullOrEmpty(entry.Id))
            throw new ArgumentException("请选择要恢复的备份。", nameof(entry));

        using (AcquireGate(TimeSpan.Zero))
        {
            RequireRestoreIdle();

            string executable = Path.Combine(WorkDirectory, WorkerResource);
            using (Stream resource = typeof(RestoreLauncher).Assembly.GetManifestResourceStream(WorkerResource))
            {
                if (resource == null)
                    throw new InvalidDataException("找不到内置的存档恢复程序。");
                WriteAtomically(executable, output => resource.CopyTo(output));
            }

            using (Process game = Process.GetCurrentProcess())
            {
                string token = Guid.NewGuid().ToString("N");
                var start = new ProcessStartInfo(executable, token)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = WorkDirectory
                };
                int gameId = game.Id;
                long gameStarted = StartIdentity(game);
                using (Process worker = Process.Start(start))
                {
                    if (worker == null)
                        throw new InvalidOperationException("未能启动存档恢复程序。");

                    long workerStarted = StartIdentity(worker);
                    string request = string.Join("\n", token,
                        gameId.ToString(CultureInfo.InvariantCulture),
                        gameStarted.ToString(CultureInfo.InvariantCulture),
                        worker.Id.ToString(CultureInfo.InvariantCulture),
                        workerStarted.ToString(CultureInfo.InvariantCulture),
                        Convert.ToBase64String(Utf8.GetBytes(entry.Id)));
                    WriteText(RequestPath, request);
                    WriteStatus(PendingStatus);
                }
            }

            return StatusPath;
        }
    }

    internal static string DeleteSnapshot(SaveEntry entry)
    {
        using var gate = AcquireGate(TimeSpan.Zero);
        RequireRestoreIdle();
        return BackupStore.DeleteSnapshot(entry);
    }

    private static void RequireRestoreIdle()
    {
        RestoreRequest previous = ReadRequest();
        if (previous != null && IsProcessRunning(previous.WorkerId, previous.WorkerStarted))
            throw new InvalidOperationException("已有恢复任务正在等待或执行。");
    }

    internal static string Status()
    {
        try
        {
            string status = ReadText(StatusPath);
            if (status == null)
                return string.Empty;
            RestoreRequest request = ReadRequest();
            if (request != null)
            {
                if (!IsProcessRunning(request.WorkerId, request.WorkerStarted))
                    return "上次恢复任务已中断，请核对当前存档和备份。";
            }
            else if (status.Contains(PendingStatus))
                return "上次恢复任务已中断，请核对当前存档和备份。";
            return status;
        }
        catch (IOException)
        {
            return "暂时无法读取恢复状态。";
        }
        catch (UnauthorizedAccessException)
        {
            return "无法访问恢复记录。";
        }
        catch (DecoderFallbackException)
        {
            return "恢复记录无法识别。";
        }
    }

    internal static FileStream AcquireGate(TimeSpan timeout)
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrEmpty(appData))
            throw new InvalidOperationException("无法定位当前用户的数据目录。");
        RejectReparsePoint(ModpackDirectory);
        RejectReparsePoint(WorkDirectory);
        Directory.CreateDirectory(WorkDirectory);
        string path = Path.Combine(WorkDirectory, "restore.lock");
        var elapsed = Stopwatch.StartNew();
        while (true)
        {
            RejectReparsePoint(path);
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException ex) when ((ex.HResult & 0xffff) == 32 || (ex.HResult & 0xffff) == 33)
            {
                if (elapsed.Elapsed >= timeout)
                    throw new InvalidOperationException("已有恢复任务正在等待或执行。", ex);
                Thread.Sleep(50);
            }
        }
    }

    internal static RestoreRequest ReadRequest()
    {
        string text = ReadText(RequestPath);
        if (text == null)
            return null;

        string[] fields = text.Split('\n');
        if (fields.Length != 6 || !Guid.TryParseExact(fields[0], "N", out _) ||
            !int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out int gameId) || gameId <= 0 ||
            !long.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out long gameStarted) || gameStarted <= 0 ||
            !int.TryParse(fields[3], NumberStyles.None, CultureInfo.InvariantCulture, out int workerId) || workerId <= 0 ||
            !long.TryParse(fields[4], NumberStyles.None, CultureInfo.InvariantCulture, out long workerStarted) || workerStarted <= 0)
            throw new InvalidDataException("恢复请求记录无效。");

        try
        {
            string backupId = Utf8.GetString(Convert.FromBase64String(fields[5]));
            if (!string.IsNullOrEmpty(backupId))
                return new RestoreRequest(fields[0], gameId, gameStarted, workerId, workerStarted, backupId);
        }
        catch (FormatException)
        {
            throw new InvalidDataException("恢复请求中的备份标识无效。");
        }
        throw new InvalidDataException("恢复请求中的备份标识无效。");
    }

    internal static long StartIdentity(Process process)
    {
        // Keep a handle to this process so a recycled PID cannot redirect the wait.
        _ = process.Handle;
        return process.StartTime.ToUniversalTime().Ticks;
    }

    private static bool IsProcessRunning(int id, long started)
    {
        try
        {
            using (Process process = Process.GetProcessById(id))
                return !process.HasExited && StartIdentity(process) == started;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    internal static void WriteStatus(string message) =>
        WriteText(StatusPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + message);

    internal static void CompleteRequest()
    {
        RejectReparsePoint(RequestPath);
        File.Delete(RequestPath);
    }

    private static string ReadText(string path)
    {
        RejectReparsePoint(ModpackDirectory);
        RejectReparsePoint(WorkDirectory);
        RejectReparsePoint(path);
        try
        {
            using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(input, Utf8);
            return reader.ReadToEnd();
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
    }

    private static void WriteText(string path, string value) => WriteAtomically(path, output =>
    {
        byte[] data = Utf8.GetBytes(value);
        output.Write(data, 0, data.Length);
    });

    private static void WriteAtomically(string path, Action<Stream> write)
    {
        RejectReparsePoint(path);
        string temp = path + ".tmp";
        RejectReparsePoint(temp);
        try
        {
            using (var output = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                write(output);
                output.Flush(true);
            }

            if (File.Exists(path))
                File.Replace(temp, path, null);
            else
                File.Move(temp, path);
        }
        finally
        {
            File.Delete(temp);
        }
    }

    private static void RejectReparsePoint(string path)
    {
        try
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("恢复记录路径不能是链接：" + path);
        }
        catch (FileNotFoundException)
        {
        }
        catch (DirectoryNotFoundException)
        {
        }
    }

    internal sealed class RestoreRequest
    {
        internal RestoreRequest(string token, int gameId, long gameStarted, int workerId, long workerStarted, string backupId)
        {
            Token = token;
            GameId = gameId;
            GameStarted = gameStarted;
            WorkerId = workerId;
            WorkerStarted = workerStarted;
            BackupId = backupId;
        }

        internal string Token { get; }
        internal int GameId { get; }
        internal long GameStarted { get; }
        internal int WorkerId { get; }
        internal long WorkerStarted { get; }
        internal string BackupId { get; }
    }
}
