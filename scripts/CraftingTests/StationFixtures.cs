using System;

namespace HarmonyLib
{
    sealed class HarmonyPatch : Attribute { public HarmonyPatch(Type type, string method) {} public HarmonyPatch(Type type) {} public HarmonyPatch(string method) {} }
    sealed class HarmonyPriority : Attribute { public HarmonyPriority(int value) {} }
    sealed class HarmonyPrefix : Attribute {}
    sealed class HarmonyPostfix : Attribute {}
    sealed class HarmonyFinalizer : Attribute {}
    static class Priority { public const int Last = 0, First = 800; }
}

class InventoryGui
{
    public static InventoryGui instance = new();
    public void Show() {}
    public void OnCraftPressed() {}
    public void UpdateRecipe() {}
    public void OnCraftCancelPressed() {}
    public bool InCraftTab() => true;
    public (Recipe Recipe, object ItemData) m_selectedRecipe = (new Recipe(), null);
    public bool m_touchMultiCrafting, m_multiCrafting;
    public int m_multiCraftAmount = 5;
    public float m_craftTimer = -1, m_multiCraftDuration = 10, m_craftDuration = 2;
}
class Recipe : SceneObject { public bool m_requireOnlyOneIngredient; }
static class Settings { public static bool Ready => true; }
static class ZInput { public static bool GetButton(string key) => false; }
enum GlobalKeys { NoCraftCost }
class ZoneSystem
{
    public static ZoneSystem instance = new();
    public bool GetGlobalKey(GlobalKeys key) => false;
}
class MessageHud { public enum MessageType { Center } }
static class CraftQueue
{
    public static int SelectedAmount;
    public static void Cancel() => SelectedAmount = 1;
}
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
    public bool IsDead() => false;
    public bool NoCostCheat() => false;
    public int Available = 7;
    public bool HaveRequirements(Recipe recipe, bool discover, int quality, int count) => count <= Available;
    private readonly Inventory inventory = new();
    public Inventory GetInventory() => inventory;
    public (int position, int rotation) transform => default;
    public object GetFirstRequiredItem(object bag, Recipe recipe, int quality, out int need, out int amount, int count)
    { need = amount = count; return null; }
    public void Message(MessageHud.MessageType type, string text) {}
    public CraftingStation m_currentStation;
    public CraftingStation GetCurrentCraftingStation() => m_currentStation;
    public bool m_inCraftingStation;
    public AnimationState m_zanim = new();
}
