using System;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using DistantOrigins;

namespace Warrior_Glory;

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
            string weaponType = bridge.RegisterType(PoVLocalization.Scythes, "scythes", Attributes: 4, Grip: 2, Fight: 1, Style: 0, SkillsFrom: 4, BonusesFrom: 4);
            bridge.RegisterBase(weaponType, "ScytheHeavyBronze_DO", "BlackForest");
            bridge.RegisterBase(weaponType, "ScytheHeavyIron_DO", "Swamp");
            bridge.RegisterBase(weaponType, "ScytheHeavyBlackmetal_DO", "Plains");
            bridge.RegisterBase(weaponType, "ScytheHeavyFlametal_DO", "Ashlands");
            string weaponType2 = bridge.RegisterType(PoVLocalization.Chakrams, "chakrams", Attributes: 2, Grip: 1, Fight: 1, Style: 3, SkillsFrom: 2, BonusesFrom: 2);
            bridge.RegisterBase(weaponType2, "ChakramBronze_DO", "BlackForest");
            bridge.RegisterBase(weaponType2, "ChakramIron_DO", "Swamp");
            bridge.RegisterBase(weaponType2, "ChakramBlackmetal_DO", "Plains");
            bridge.RegisterBase(weaponType2, "ChakramFlametal_DO", "Ashlands");
            string weaponType3 = bridge.RegisterType(PoVLocalization.ThrowingKnives, "throwing-knives", Attributes: 2, Grip: 1, Fight: 2, Style: 3, BonusesFrom: 2);
            bridge.RegisterBase(weaponType3, "OffhandThrowingKnifeFlint_DO", "Meadows");
            bridge.RegisterBase(weaponType3, "OffhandThrowingKnifeBronze_DO", "BlackForest");
            bridge.RegisterBase(weaponType3, "OffhandThrowingKnifeSilver_DO", "Mountain");
            string weaponType4 = bridge.RegisterType(PoVLocalization.Shurikens, "shurikens", Attributes: 2, Grip: 1, Fight: 2, Style: 3, BonusesFrom: 2);
            bridge.RegisterBase(weaponType4, "OffhandThrowingShurikenIron_DO", "Swamp");
            bridge.RegisterBase(weaponType4, "OffhandThrowingShurikenBlackmetal_DO", "Plains");
            bridge.RegisterBase(weaponType4, "OffhandThrowingShurikenFlametal_DO", "Ashlands");
            string weaponType5 = bridge.RegisterType(PoVLocalization.Javelins, "javelins", Attributes: 4, Grip: 1, Fight: 2, Style: 3, BonusesFrom: 5);
            bridge.RegisterBase(weaponType5, "OffhandThrowingJavelinWood_DO", "Meadows");
            bridge.RegisterBase(weaponType5, "OffhandThrowingJavelinIron_DO", "Swamp");
            bridge.RegisterBase(weaponType5, "OffhandThrowingJavelinSilver_DO", "Mountain");
            bridge.RegisterBase(weaponType5, "OffhandThrowingJavelinBlackmetal_DO", "Plains");
            bridge.RegisterBase(weaponType5, "OffhandThrowingJavelinFlametal_DO", "Ashlands");
            bridge.RegisterBase(weaponType5, "OffhandThrowingJavelinBloodgold_DO", "DeepNorth");
        }
        catch (Exception ex)
        {
            logger.LogWarning($"[PoV] Failed to register optional item integration: {ex.Message}");
        }
    }
}
