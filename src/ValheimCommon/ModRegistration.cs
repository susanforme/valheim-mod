using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using ServerSync;

namespace ValheimCommon;

// Registration runs synchronously in plugin Awake. Each item retains its owner
// after the scope closes, including when the server later changes its rules.
public sealed class ModRegistration : IDisposable
{
    [ThreadStatic] private static ModRegistration current;
    private readonly ModRegistration previous;
    private readonly ConfigSync sync;
    private readonly ConfigFile generated;
    private readonly bool save;
    private readonly bool persistent;
    internal readonly Assembly Assembly;
    internal readonly Func<string, int, (string itemName, int amount)> Resolve;

    internal static ModRegistration Current => current ??
        throw new InvalidOperationException("Register items and pieces inside a ModRegistration scope.");

    public ModRegistration(BaseUnityPlugin owner, ConfigSync sync, bool generateConfigs = false,
        Func<string, int, (string itemName, int amount)> resolve = null)
    {
        Assembly = owner.GetType().Assembly;
        Resolve = resolve;
        this.sync = sync;
        // Always register the same keys on both ends. A client with generation
        // disabled can receive server overrides without creating a local file.
        persistent = generateConfigs;
        generated = persistent ? owner.Config :
            new ConfigFile(Path.Combine(Paths.ConfigPath, Guid.NewGuid().ToString("N") + ".cfg"), false)
            { SaveOnConfigSet = false };
        save = generated.SaveOnConfigSet;
        generated.SaveOnConfigSet = false;
        previous = current;
        current = this;
    }

    public void Dispose()
    {
        current = previous;
        generated.SaveOnConfigSet = save;
        if (save) generated.Save();
    }

    internal ConfigEntry<T> Bind<T>(string token, string group, string name, T value, ConfigDescription description)
    {
        bool autoSave = generated.SaveOnConfigSet;
        generated.SaveOnConfigSet = false;
        try
        {
            var entry = generated.Bind(group, name, value, description);
            sync.AddConfigEntry(entry).SynchronizedConfig = true;
            if (persistent) ConfigLabels.RegisterGenerated(entry, token, typeof(ModRegistration).Assembly);
            return entry;
        }
        finally { generated.SaveOnConfigSet = autoSave; }
    }

    internal void Save()
    {
        if (persistent && generated.SaveOnConfigSet && sync.IsSourceOfTruth) generated.Save();
    }

    public void RefreshRequirements()
    {
        if (!ObjectDB.instance || !ObjectDB.instance.GetItemPrefab("YmirRemains")) return;
        ItemManager.Item.RefreshRequirements(this);
        PieceManager.BuildPiece.RefreshRequirements(this);
    }
}
