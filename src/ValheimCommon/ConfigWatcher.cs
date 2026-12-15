using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace ValheimCommon;

public sealed class ConfigWatcher : IDisposable
{
    private readonly ConfigFile file;
    private readonly FileSystemWatcher watcher;

    public ConfigWatcher(ConfigFile file)
    {
        this.file = file;
        string path = file.ConfigFilePath;
        watcher = new FileSystemWatcher(Path.GetDirectoryName(path), Path.GetFileName(path))
        {
            SynchronizingObject = ThreadingHelper.SynchronizingObject
        };
        watcher.Changed += Reload;
        watcher.Created += Reload;
        watcher.Renamed += Reload;
        watcher.EnableRaisingEvents = true;
    }

    private void Reload(object sender, FileSystemEventArgs args)
    {
        if (!File.Exists(file.ConfigFilePath)) return;
        try { file.Reload(); }
        catch (Exception ex) { Debug.LogError($"[{file.ConfigFilePath}] {ex.Message}"); }
    }

    public void Dispose() => watcher.Dispose();
}
