// Run the plugin's actual scan and renderer lifecycle against a small offline scene.
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BepInEx.Configuration
{
    class ConfigEntry<T>(T value) { public T Value = value; }
    record AcceptableValueRange<T>(T Min, T Max);
}
static class Settings
{
    public static bool Ready = true;
    public static ConfigEntry<bool> Enabled;
    public static ConfigEntry<float> Range;
    public static ConfigEntry<T> Bind<T>(string section, string key, T value, string label, string help, object range = null)
    {
        var entry = new ConfigEntry<T>(value);
        if (entry is ConfigEntry<bool> flag) Enabled = flag;
        if (entry is ConfigEntry<float> radius) Range = radius;
        return entry;
    }
}
static class Loc { public static string T(string key) => key; }
static class PeerSession { public static bool Current => true; }
static class ZInput
{
    public static KeyCode Key;
    public static bool Down;
    public static bool VirtualKeyboardOpen => false;
    public static bool GetKeyDown(KeyCode key, bool logWarning) => Down && Key == key;
    public static bool TryKeyCodeToKey(KeyCode code, out Key result) { result = (Key)code; return true; }
    public static bool MouseHeld;
    public static bool GetKey(KeyCode key, bool logWarning) => key == Key || key == KeyCode.Mouse0 && MouseHeld;
}
static class Hud
{
    public static bool instance => true;
    public static bool InRadial() => false;
    public static bool IsPieceSelectionVisible() => false;
}
static class GameplayWindows { public static bool AnyOpen; }
static class EffectArea
{
    public enum Type { PlayerBase }
    public static bool IsPointInsideArea(Vector3 point, Type type) => point.X == -5;
}
static class CraftingStation { public static bool HaveBuildStationInRange(string name, Vector3 point) => point.X == -6; }
static class ZDOVars { public const int s_creator = 1; }
class ZNetView : UnityEngine.Object
{
    public long Creator;
    public bool IsValid() => true;
    public ZNetView GetZDO() => this;
    public long GetLong(int key) => Creator;
}
interface Interactable {}
class Player : Behaviour
{
    public static readonly Player m_localPlayer = new();
    public int m_interactMask => 1;
    public bool InputAllowed = true;
    public bool TakeInput() => InputAllowed;
    public bool InPlaceMode() => false;
    public long GetPlayerID() => 5;
}
class ItemDrop : Behaviour
{
    public bool IsPiece() => false;
    public class ItemData { public int m_stack => 1; public int Rarity = -1; }
    public readonly ItemData m_itemData = new();
    public UnityEngine.Object Beam;
    public UnityEngine.Object GetComponent(Type type) => Beam as UnityEngine.Object;
}
class Pickable : Behaviour
{
    public bool m_picked, m_pickedLocal;
    public GameObject m_hideWhenPicked { get; set; }
    public int m_enabled => 1;
    public bool CanBePicked() => true;
}
class PickableItem : Behaviour { public ItemDrop m_itemPrefab { get; } = new(); public bool m_picked => false; }
class Container : Behaviour { public bool Access = true, Open; }
class TombStone : UnityEngine.Object {}
class Ship : UnityEngine.Object {}
class Vagon : UnityEngine.Object {}
class Incinerator : UnityEngine.Object {}
static class ContainerScanner
{
    public static bool CanAccess(Container box, long user) => box.Access && user == 5;
    public static bool IsOpen(Container box) => box.Open;
}
static class ShaderProps { public const int _Color = 1, _EmissionColor = 2; }

namespace UnityEngine
{
    enum KeyCode { None, LeftAlt, RightAlt, Mouse0, Mouse1, Mouse2, Mouse3, Mouse4 }
    static class Cursor { public static bool visible => false; }
    static class Application { public static bool isFocused => true; }
    static class Time { public static float unscaledTime; }
    class Object { public bool Destroyed; public static void Destroy(Object obj) => obj.Destroyed = true; public static implicit operator bool(Object value) => value != null && !value.Destroyed; }
    class Component : Object
    {
        public Component transform => this;
        public Vector3 position;
        public readonly MeshRenderer Part = new();
        public Color Glow => Graphics.Calls.Find(c => c.Mesh == Part.Filter.sharedMesh).Color;
        public bool Lit => Glow != default;
        public void GetComponentsInChildren(bool inactive, List<Renderer> parts) { parts.Clear(); parts.Add(Part); }
    }
    class Behaviour : Component, Interactable
    {
        public ZNetView m_nview = new();
        public Object Parent;
        public bool isActiveAndEnabled => true;
        public T GetComponentInParent<T>() where T : class => Parent as T;
    }
    class Collider(Behaviour target) : Object
    {
        public T GetComponentInParent<T>() where T : class => target as T;
    }
    enum QueryTriggerInteraction { Collide }
    static class Physics
    {
        public static Behaviour[] Targets;
        public static int Scans;
        public static int OverlapSphereNonAlloc(Vector3 point, float radius, Collider[] buffer, int mask, QueryTriggerInteraction triggers)
        {
            Scans++;
            int size = Math.Min(buffer.Length, Targets.Length);
            for (int i = 0; i < size; i++) buffer[i] = new(Targets[i]);
            return size;
        }
    }
}

namespace ExtraSlots.HotBars { static class HotbarRows { public static bool HoldingRow; } }
static class Menu { public static bool IsActive() => false; }
static class BuildCamera { public static bool IsActive => false; }
static class ZCursor { public static bool IsRequested { get; set; } }
static class Game { public static bool IsPaused() => false; }
static class UnifiedPopup { public static bool IsVisible() => false; }
namespace UnityEngine.InputSystem
{
    enum Key { None, LeftAlt, RightAlt, W, A, S, D, U, Digit1, F9, LeftControl }
    record Button(Key keyCode, bool isPressed = true, bool wasPressedThisFrame = false);
    class Keyboard
    {
        public static readonly Keyboard current = new();
        public List<Button> allKeys = [];
    }
    class Mouse
    {
        public static readonly Mouse current = new();
        public Mouse scroll => this;
        public float Wheel;
        public Vector3 ReadValue() => new(Wheel);
    }
}
