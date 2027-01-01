global using Random = UnityEngine.Random;
using UnityEngine;
namespace UnityEngine
{
    static class Random { public static float Range(float a, float b) => a; }
    class Renderer : UnityObject { public bool enabled = true; }
    static class Color { public const int gray = 1; }
}
class MaterialMan
{
    public static MaterialMan instance = new();
    public void SetValue(GameObject obj, int prop, int value) {}
    public void ResetValue(GameObject obj, int prop) {}
}
static class ShaderProps { public const int _Color = 0, _EmissionColor = 1; }
static class PlantSurface { public static bool Project(Piece piece, ref Vector3 point) => true; }
static partial class ModUtils { public static bool HoldingCultivator => true; }
static class Location { public static bool Forbidden; public static float MaxX = float.MaxValue; public static bool IsInsideNoBuildLocation(Vector3 position) => Forbidden || position.x > MaxX; }
static class ModContext { public static Config config = new(); }
partial class Config
{
    public bool ModActive => true;
    public bool ShowGhostsDuringPlacement => false;
    public bool PreventInvalidPlanting = true, PreventPartialPlanting;
    public bool UseStamina => true;
    public bool RandomizeRotation => false;
    public bool UseDurability => false;
    public int BulkPlantingBatchSize => 100;
    public bool ReplantOnHarvest => true;
    public float HarvestRadius => 10;
    public bool TryGetScatterAngle(out float n) { n = 0; return false; }
    public bool TryGetScatterRadius(out float n) { n = 0; return false; }
}
static class GhostGrid
{
    public static List<GameObject> ExtraGhosts = new(), ValidExtraGhosts = new();
    public static bool Rebuilding => false;
    public static int MaxActiveGhosts => ExtraGhosts.Count;
}
enum Status { Healthy, Invalid, LackResources, NoSpace }
static class GhostStatus
{
    public static Func<GameObject, Status> Check = _ => Status.Healthy;
    public static Status EvaluateStatus(GameObject go) => Check(go);
}
class ZoneSystem : UnityObject
{
    public static ZoneSystem instance = new();
    public bool GetGlobalKey(int key) => false;
}
static class Stamina { public static bool Infinite => CostRate < 1; public static float CostRate = 1; }
static class PlayerProfile { public const bool s_bypassCheatChecks = false; }
enum PlayerStatType { Builds }
class Game
{
    public const float m_durabilityRate = 1, m_staminaRate = 1;
    public static Game instance = new();
    public void IncrementPlayerStat(PlayerStatType type, float count, bool cheated) {}
}
static class Skills { public enum SkillType { Farming, Crafting } }
class ItemDrop : Component, Interactable
{
    public class ItemData
    {
        public float m_durability = 5;
        public ItemData m_shared => this;
        public bool m_useDurability;
        public bool m_canBeReparied = true;
        public bool stationAllows;
        public float GetMaxDurability() => 10;
    }
}
partial class Piece
{
    public int m_extraPlacementDistance = 0;
    public int FreeBuildKey() => 0;
    public object m_resources => null;
}
partial class Player
{
    public enum RequirementMode { CanBuild }
    public int m_placeRotation;
    public bool m_noPlacementCost;
    public float Energy;
    public string Log = "";

    public bool IsDead() => false;
    public bool IsTeleporting() => false;
    public bool NoCostCheat() => false;
    public void RaiseSkill(Skills.SkillType skill){}
    public void SetupPlacementGhost(){}
    public readonly Transform m_eye = new(), transform = new();
    public float m_maxPlaceDistance = 5, m_maxInteractDistance = 3;
    public ItemDrop.ItemData Tool = new();
    public Piece Selected;
    public Piece GetSelectedPiece() => Selected;
    public void StartCoroutine(System.Collections.IEnumerator iterator)
    {
        while (iterator.MoveNext())
            if (iterator.Current is System.Collections.IEnumerator nested) StartCoroutine(nested);
    }
    public ItemDrop.ItemData GetRightItem() => Tool;
    public float GetBuildStamina() => 10;
    public float GetStamina() => Energy;
    public float GetPlaceDurability(ItemDrop.ItemData tool) => 1;
    public bool HaveRequirements(Piece p, RequirementMode mode) => true;
    public void UseStamina(float amount) => Energy -= amount * Stamina.CostRate;
    public void PlacePiece(Piece piece, Vector3 pos, Quaternion rot, bool doAttack, bool cheated) => Log += "plant";
    public void ConsumeResources(object requirements, int level) => Log += "consume";
}
static class CraftFromContainers
{
    public static bool Allowed;
    public static Action WhileWaiting;
    public static bool PlantingBusy, Batch;
    public static void BeginPlantBatch(Player actor) { if (Batch) throw new Exception("Nested batch"); Batch = true; }
    public static void EndPlantBatch() => Batch = false;
    public static readonly List<int> Requests = new();
    public static System.Collections.IEnumerator AuthorizePlanting(Player player, Piece piece, int count)
    {
        if (PlantingBusy) throw new Exception("Overlapping permits");
        PlantingBusy = true;
        Requests.Add(count);
        yield return null;
        WhileWaiting?.Invoke();
    }
    public static void CancelPlanting(Player player, Piece piece) => PlantingBusy = false;
    public static bool TryPayPlacement(Player player, Piece piece)
    {
        if (Allowed) player.Log += "pay";
        return Allowed;
    }
}

static class PlacementState { public static GameObject PlacementGhost = new(); }
static class Settings { public const bool Remote = true; }
