using System.Runtime.CompilerServices;

namespace AllInOne;

static class Settings { internal static bool Ready; }
static class AllInOnePlugin
{
    internal class Entry<T>(T value) { public T Value = value; }
    internal static readonly Entry<bool> CustomCarryWeightEnabled = new(true), UnlimitedCarryWeight = new(false);
    internal static readonly Entry<float> MaxCarryWeight = new(600);
}

static class CarryChecks
{
    static T Blank<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

    internal static void Run(Func<Player, float> capacity)
    {
        var p = Blank<Player>();
        p.m_maxCarryWeight = 300;
        p.m_seman = Blank<SEMan>();
        typeof(SEMan).GetField("m_statusEffects").SetValue(p.m_seman, new List<StatusEffect>());
        var belt = Blank<SE_Stats>();
        belt.m_addMaxCarryWeight = 150;
        float originalRate = Game.m_carryWeightRate;
        Game.m_carryWeightRate = 1;
        void Limit(float expected)
        {
            float actual = capacity(p);
            if (actual != expected || p.m_maxCarryWeight != 300)
                throw new Exception($"Carry limit {actual}, expected {expected} with unchanged player base");
        }
        Limit(300);
        Settings.Ready = true;
        Limit(600);
        p.m_seman.m_statusEffects.Add(belt);
        Limit(750);
        Game.m_carryWeightRate = 2;
        Limit(1500);
        AllInOnePlugin.MaxCarryWeight.Value = 700;
        Limit(1700);
        AllInOnePlugin.CustomCarryWeightEnabled.Value = false;
        Limit(900);
        bool encumbered = true;
        if (!CarryWeight.CheckWeight(ref encumbered)) throw new Exception("Unexpected unlimited carrying");
        AllInOnePlugin.UnlimitedCarryWeight.Value = true;
        Limit(900);
        if (CarryWeight.CheckWeight(ref encumbered) || encumbered || !float.IsPositiveInfinity(CarryWeight.PickupLimit(p)))
            throw new Exception("Unlimited carry did not release both weight checks");
        Settings.Ready = false;
        if (!CarryWeight.CheckWeight(ref encumbered) || CarryWeight.Unlimited)
            throw new Exception("Unlimited carry used before sync");
        Game.m_carryWeightRate = originalRate;
        System.Console.WriteLine("Carry limit, equipment, world modifier, unlimited mode and sync gating passed.");
    }
}
