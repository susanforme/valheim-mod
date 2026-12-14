using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.SkillFeatures
{
    static class HaulingTests
    {
        internal static void Run()
        {
            var player = new Player();
            var cart = new Vagon();
            Vagon.m_instances.Add(cart);
            void Sample(float time, float position, bool load, int calls, float expected)
            {
                Time.unscaledTime = time;
                player.transform.position = new Vector3(position);
                HaulingXPTracker.Sample(player, load);
                if (SkillXpRouter.Calls != calls || Math.Abs(SkillXpRouter.Total - expected) > .0001f)
                    throw new Exception($"Hauling at {time} made {SkillXpRouter.Calls} calls, total {SkillXpRouter.Total}");
            }
            // 100 units in the cart yield .6 XP, a full inventory adds .3.
            Sample(0, 0, true, 0, 0);
            Sample(2, 4, true, 0, 0);
            Sample(3, 5, true, 1, .9f);
            Sample(3, 7, true, 1, .9f);
            Sample(6, 10, false, 2, 1.5f);
            Vagon.m_instances.Clear();
            Sample(9, 15, false, 2, 1.5f);
            Sample(12, 9000, true, 2, 1.5f);
            HaulingXPTracker.Reset();
            Sample(15, 9010, true, 2, 1.5f);
            Sample(18, 9015, true, 3, 1.8f);
            Console.WriteLine("Cart/load routing, teleport cutoff and world reset passed.");
        }
    }

    static class SkillXpRouter
    {
        internal static int Calls;
        internal static float Total;
        internal static void Raise(Player player, int skill, float amount, string source)
        {
            if (skill != 15006) throw new Exception("Legacy skill received XP");
            Calls++;
            Total += amount;
        }
    }

    static class Hauling { internal const int HaulingSkill = 15006; }
    class Setting<T>(T value) { public T Value = value; }
    static class PerkConfig
    {
        internal static Setting<int> HaulingXPCheckInterval = new(3);
        internal static Setting<bool> EnableHaulingCarryWeightXP = new(true);
        internal static Setting<float> HaulingXPMinDistance = new(1), HaulingXPRate = new(.2f),
            HaulingCarryWeightXPMinWeight = new(275), HaulingCarryWeightXPRate = new(3), HaulingMaxLoadRatio = new(1.5f);
    }
    class Player
    {
        public Player transform => this;
        public Vector3 position;
        public bool IsTeleporting() => false;
        public bool IsDead() => false;
        public bool InIntro() => false;
        public bool IsAttachedToShip() => false;
        public bool GetStandingOnShip() => false;
        public Player GetInventory() => this;
        public float GetTotalWeight() => 300;
        public float GetMaxCarryWeight() => 300;
    }
    class Vagon
    {
        public static List<Vagon> m_instances = new();
        public static implicit operator bool(Vagon obj) => obj != null;
        public bool IsAttached(Player p) => true;
        public Vagon[] m_bodies => [this];
        public float mass => 100;
    }
}
namespace UnityEngine
{
    readonly record struct Vector3(float X)
    {
        public static float Distance(Vector3 a, Vector3 b) => Math.Abs(a.X-b.X);
    }
    static class Time { public static float unscaledTime; }
    static class Mathf { public static float Min(float a,float b) => Math.Min(a,b); }
}
