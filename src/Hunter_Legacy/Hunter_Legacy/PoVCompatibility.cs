using System;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using DistantOrigins;

namespace Hunter_Legacy;

internal static class PoVCompatibility
{
    internal static void Initialize(ManualLogSource logger)
    {
        if (!Chainloader.PluginInfos.TryGetValue("treextr.pathofvalheiman", out var plugin) || plugin.Instance == null)
            return;
        try
        {
            var bridge = new PoVBridge(plugin.Instance.GetType().Assembly, logger);
            if (!bridge.Supported)
                return;
            string weaponType = bridge.RegisterType(PoVLocalization.Slingshots, "slingshots", Attributes: 2, Grip: 2, Fight: 2, Style: 1, SkillsFrom: 7, BonusesFrom: 7);
            bridge.RegisterBase(weaponType, "SlingshotWood_DO", "Meadows");
            bridge.RegisterBase(weaponType, "SlingshotCorewood_DO", "BlackForest");
            bridge.RegisterBase(weaponType, "SlingshotElderbark_DO", "Swamp");
            bridge.RegisterBase(weaponType, "SlingshotBlackmetal_DO", "Plains");
            bridge.RegisterBase(weaponType, "SlingshotFlametal_DO", "Ashlands");
            string weaponType2 = bridge.RegisterType(PoVLocalization.WristCrossbows, "wrist-crossbows", Attributes: 2, Grip: 1, Fight: 2, Style: 1, SkillsFrom: 8, BonusesFrom: 8);
            bridge.RegisterBase(weaponType2, "OffhandCrossbowBronze_DO", "BlackForest");
            bridge.RegisterBase(weaponType2, "OffhandCrossbowSilver_DO", "Mountain");
            bridge.RegisterBase(weaponType2, "OffhandCrossbowRepeating_DO", "Mistlands");
            bridge.RegisterBase(weaponType2, "OffhandCrossbowDualshot_DO", "Ashlands");
        }
        catch (Exception ex)
        {
            logger.LogWarning($"[PoV] Failed to register optional item integration: {ex.Message}");
        }
    }
}
