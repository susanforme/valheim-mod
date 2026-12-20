using UnityEngine;

namespace HarmonyLib
{
    class HarmonyPatch : Attribute { public HarmonyPatch(Type type, string method) {} }
    class HarmonyPrefix : Attribute {}
    class HarmonyPostfix : Attribute {}
}

namespace UnityEngine
{
    static class Object
    {
        public static GameObject Instantiate(GameObject original)
        {
            if (!ZNetView.m_forceDisableInit) throw new InvalidOperationException("Networked preview clone");
            return original == null ? throw new ArgumentNullException(nameof(original)) : new();
        }
    }

    record struct Color(float R, float G, float B)
    {
        public static Color operator *(Color c, float factor) => new(c.R * factor, c.G * factor, c.B * factor);
    }

    class GameObject
    {
        public Color Tint, Emission;
        public int Writes;
        public T GetComponent<T>() where T : class => new Piece { Ghost = this } as T;
    }
}

enum Status { Healthy, Invalid, LackResources }
static class PlacementController { public static bool CanPlant(Status status) => status == Status.Healthy; }
static class ModContext { public static Config config = new(); }
class Config
{
    public bool HighlightRootPlacementGhost = true, ResourcesSpawnEmpty = true, PreventInvalidPlanting = true;
    public Color RootGhostHighlightColor = new(0, 1, 0);
    public bool PlaceAnywhere => false;
}
static class ShaderProps { public const int _Color = 0, _EmissionColor = 1; }
class MaterialMan
{
    public static MaterialMan instance = new();
    public void SetValue(GameObject ghost, int key, Color color)
    {
        ++ghost.Writes;
        if (key == ShaderProps._Color) ghost.Tint = color;
        else ghost.Emission = color;
    }
}
class Piece
{
    public GameObject Ghost;
    public string m_name = "BlueberryBush";
    public ZNetView m_nview = new();
    public Pickable Crop = new();
    public Plant Seedling;
    public long Creator;
    public long GetCreator() => Creator;
    public bool IsPlacedByPlayer() => Creator != 0;
    public T GetComponent<T>() where T : class => Seedling as T;
    public bool TryGetComponent<T>(out T component) where T : class => (component = Crop as T) != null;
    public void SetInvalidPlacementHeightlight(bool invalid)
    {
        Ghost.Tint = invalid ? new(1, 0, 0) : default;
        Ghost.Emission = Ghost.Tint * .7f;
    }
}
class Pickable { public float m_respawnTimeMinutes = 30; public long m_pickedTime; }
class Plant { public static implicit operator bool(Plant p) => p != null; }
class StaticPhysics { public bool m_fall = true; }
static class Settings { public static bool Ready => true; }
static class StaticMembers { public static Config config = new(); public const int PlaceAnywhereHash = 0; }
static class FarmingModule { public static bool IsPlantedZdo(ZDO zdo) => zdo.Registered; }
static class PluginUtils
{
    public static string GetPrefabName(Piece piece) => piece.m_name;
    public static bool IsModdedPrefabOrSapling(string name) => true;
}
static class ZDOVars { public const int s_pickedTime = 1; }
class ZDO
{
    public bool Registered = true;
    public long PickedTime;
    public long GetLong(int key, long fallback) => key == ZDOVars.s_pickedTime ? PickedTime : fallback;
    public void Set(int key, bool value) {}
}
class ZNetView
{
    public static bool m_forceDisableInit;
    public const int Everybody = -1;
    public const long Now = 999999;
    public ZDO Record = new();
    public bool Owner = true;
    public int Messages;
    public static implicit operator bool(ZNetView view) => view != null;
    public bool IsValid() => true;
    public bool IsOwner() => Owner;
    public ZDO GetZDO() => Record;
    public void InvokeRPC(int recipient, string rpc, bool picked)
    {
        if (recipient != Everybody || rpc != "RPC_SetPicked" || !picked) throw new InvalidOperationException();
        Record.PickedTime = Now;
        Messages++;
    }
}
