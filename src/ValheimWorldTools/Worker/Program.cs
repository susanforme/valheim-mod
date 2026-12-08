using System;
using System.Diagnostics;
using System.IO;

namespace ValheimWorldTools;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length != 1 || !Guid.TryParseExact(args[0], "N", out _))
            return 1;

        try
        {
            using (RestoreLauncher.AcquireGate(TimeSpan.FromSeconds(15)))
            using (Process current = Process.GetCurrentProcess())
            {
                RestoreLauncher.RestoreRequest request = RestoreLauncher.ReadRequest();
                if (request == null || request.Token != args[0] || request.WorkerId != current.Id ||
                    request.WorkerStarted != RestoreLauncher.StartIdentity(current))
                    return 1;

                try
                {
                    WaitForGame(request.GameId, request.GameStarted);
                    RestoreLauncher.WriteStatus("正在备份当前存档并恢复。");
                    string safetyBackup = BackupStore.Restore(request.BackupId);
                    RestoreLauncher.WriteStatus(string.IsNullOrEmpty(safetyBackup)
                        ? "恢复完成。"
                        : "恢复完成。恢复前的存档已备份至：" + safetyBackup);
                    return 0;
                }
                catch (Exception ex)
                {
                    RestoreLauncher.WriteStatus("恢复失败：" + ex.Message);
                    return 1;
                }
                finally
                {
                    RestoreLauncher.CompleteRequest();
                }
            }
        }
        catch (Exception)
        {
            // A worker which could not validate or lock its request must leave other requests alone.
            return 1;
        }
    }

    private static void WaitForGame(int id, long started)
    {
        Process game;
        try
        {
            game = Process.GetProcessById(id);
        }
        catch (ArgumentException)
        {
            return;
        }

        using (game)
        {
            try
            {
                if (RestoreLauncher.StartIdentity(game) != started ||
                    !string.Equals(game.ProcessName, "valheim", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("无法验证原游戏进程，恢复已停止。");
            }
            catch (InvalidOperationException) when (game.HasExited)
            {
                return;
            }

            if (!game.WaitForExit((int)TimeSpan.FromHours(24).TotalMilliseconds))
                throw new TimeoutException("等待游戏退出超时，请重新选择备份。");
        }
    }

}
