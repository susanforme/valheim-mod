using UnityEngine;
using BepInEx.Configuration;

static class PlayerProfile { public static bool s_bypassCheatChecks; }
static class CheatUtils { public static bool IsCheated(ZDO state) => state.GetInt("source") == 2; }
static class Utils { public static string GetPrefabName(GameObject go) => go.name; }
class ObjectDB
{
    public static ObjectDB instance = new();
    public GameObject Coal = new() { name = "Coal" };
    public GameObject GetItemPrefab(string name) => name == Coal.name ? Coal : null;
}
partial class Smelter
{
    public string m_name = "";
    public GameObject gameObject = new();
    public GameObject transform => gameObject;
    public GameObject m_outputPoint = new() { position = new Vector3(2) };
    public Effects m_produceEffects = new();
    public class ItemConversion { public ItemDrop m_from = new(), m_to = new(); }
    public List<ItemConversion> m_conversion = new();
}

namespace AllInOne
{
    static partial class Production
    {
        public static List<bool> SharedOutput;
        public static int Deposit(GameObject prefab, int amount, Smelter station, out bool waiting, bool cheated)
        {
            if (SharedOutput == null) throw new Exception("Device output used shared automation");
            waiting = false;
            SharedOutput.Add(cheated);
            return amount;
        }
    }
    namespace Stations
    {
        enum Toggle { On, Off }
        enum Automation { Deposit, Both, Fuel }
        static class DeviceSupply { public static int Reserve = 1; }
        static class DeviceRules
        {
            public static bool _hasOdinSteelWorks;
            public static ConfigEntry<Toggle> _enableSmelter = new(Toggle.On), _enableBlastFurnace = new(Toggle.On), _enableSteelKiln = new(Toggle.On);
            public static ConfigEntry<Toggle> _smelterIgnorePrivateAreaCheck = new(Toggle.On), _blastfurnaceIgnorePrivateAreaCheck = new(Toggle.On), _steelKilnIgnorePrivateAreaCheck = new(Toggle.On);
            public static ConfigEntry<float> _smelterRadius = new(5), _blastfurnaceRadius = new(5), _steelKilnRadius = new(5);
            public static ConfigEntry<Automation> _smelterAutomation = new(Automation.Both), _blastfurnaceAutomation = new(Automation.Both), _steelKilnAutomation = new(Automation.Both);
            public static ConfigEntry<Toggle> _enableKiln = new(Toggle.On), _kilnIgnorePrivateAreaCheck = new(Toggle.On), _mustHave = new(Toggle.Off);
            public static ConfigEntry<float> _kilnRadius = new(2);
            public static ConfigEntry<Automation> _kilnAutomation = new(Automation.Both);
        }
    }
}
