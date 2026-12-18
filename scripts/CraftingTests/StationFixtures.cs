using System;

namespace HarmonyLib
{
    sealed class HarmonyPatch : Attribute { public HarmonyPatch(Type type, string method) {} }
    sealed class HarmonyPriority : Attribute { public HarmonyPriority(int value) {} }
    sealed class HarmonyPrefix : Attribute {}
    static class Priority { public const int First = 800; }
}

class InventoryGui { public void Show() {} }
class SceneObject { public static implicit operator bool(SceneObject value) => value != null; }
class CraftingStation : SceneObject
{
    public bool isActiveAndEnabled = true, Near = true;
    public bool InUseDistance(Player player) => Near;
}
class AnimationState : SceneObject
{
    public int Crafting = 1;
    public void SetInt(string name, int value)
    {
        if (name != "crafting") throw new InvalidOperationException(name);
        Crafting = value;
    }
}
class Player : SceneObject
{
    public static Player m_localPlayer = new();
    public CraftingStation m_currentStation;
    public CraftingStation GetCurrentCraftingStation() => m_currentStation;
    public bool m_inCraftingStation;
    public AnimationState m_zanim = new();
}
