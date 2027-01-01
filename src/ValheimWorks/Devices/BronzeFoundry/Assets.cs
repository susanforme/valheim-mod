using System.IO;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;
using ValheimCommon;

namespace ValheimWorks;

internal static class Assets
{
    internal static ItemDrop Copper, Tin, Bronze;
    private static WorkRecipe charge;
    private static (int Copper, int Tin) amounts;

    internal static WorkRecipe Charge((int Copper, int Tin) need)
    {
        if (charge != null && amounts == need) return charge;
        amounts = need;
        var inputs = need.Copper == 0 ? new[] { (Tin, need.Tin) } :
            need.Tin == 0 ? new[] { (Copper, need.Copper) } :
            new[] { (Copper, need.Copper), (Tin, need.Tin) };
        return charge = new WorkRecipe("Bronze", Bronze, 1, inputs, 0);
    }

    private static bool registered;
    private static ObjectDB database;

    internal static void ResolveItems()
    {
        if (!ObjectDB.instance || database == ObjectDB.instance) return;
        Copper = ObjectDB.instance.GetItemPrefab("Copper").GetComponent<ItemDrop>();
        Tin = ObjectDB.instance.GetItemPrefab("Tin").GetComponent<ItemDrop>();
        Bronze = ObjectDB.instance.GetItemPrefab("Bronze").GetComponent<ItemDrop>();
        charge = null;
        database = ObjectDB.instance;
    }

    internal static void LeaveWorld()
    {
        charge = null;
        database = null;
    }

    internal static void Register()
    {
        if (registered) return;
        var manager = PrefabManager.Instance;
        Copper = manager.GetPrefab("Copper").GetComponent<ItemDrop>();
        Tin = manager.GetPrefab("Tin").GetComponent<ItemDrop>();
        Bronze = manager.GetPrefab("Bronze").GetComponent<ItemDrop>();
        var reference = manager.GetPrefab("smelter");
        var root = CreatePiece(Plugin.Prefab, reference);
        root.AddComponent<Foundry>();
        root.AddComponent<FoundryLabel>();
        var body = Body(root, DeviceFootprint.Foundry, .36f);
        Box(body, new Vector3(0, 1.11f, .08f), new Vector3(2.52f, 1.5f, 1.56f));
        Box(body, new Vector3(0, 2.08f, .04f), new Vector3(2.16f, .44f, 1.62f));
        Box(body, new Vector3(0, 2.49f, 0), new Vector3(1.36f, .38f, 1.7f));
        for (int side = -1; side <= 1; side += 2)
            Box(body, new Vector3(side * 1.12f, .62f, 0), new Vector3(.56f, .52f, 1.82f));
        Hopper(root);
        AddPiece(root, reference, "$vw_foundry", "$vw_description", "foundry.png",
            () => FoundryVisuals.Build(root, reference.GetComponent<Smelter>()),
            new RequirementConfig("Stone", 40, 0, true), new RequirementConfig("Bronze", 2, 0, true));
        WorkshopAssets.Register();
        RepairBench.Register();
        registered = true;
    }

    internal static GameObject CreatePiece(string prefab, GameObject reference)
    {
        var root = PrefabManager.Instance.CreateEmptyPrefab(prefab, true);
        // Jötunn starts with a cube. Each station provides its own mesh and interaction volumes.
        Object.DestroyImmediate(root.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(root.GetComponent<MeshFilter>());
        Object.DestroyImmediate(root.GetComponent<BoxCollider>());
        root.layer = LayerMask.NameToLayer("piece");
        root.GetComponent<ZNetView>().m_persistent = true;
        var piece = root.AddComponent<Piece>();
        piece.m_placeEffect = reference.GetComponent<Piece>().m_placeEffect;
        piece.m_noInWater = true;
        piece.m_notOnTiltingSurface = true;
        piece.m_noClipping = true;
        var wear = root.AddComponent<WearNTear>();
        var source = reference.GetComponent<WearNTear>();
        wear.m_health = source.m_health;
        // The hearths have masonry bases. Wooden stations use the workbench template.
        bool masonry = reference.GetComponent<Smelter>();
        wear.m_materialType = masonry ? WearNTear.MaterialType.Stone : source.m_materialType;
        wear.m_forceCorrectCOMCalculation = source.m_forceCorrectCOMCalculation;
        wear.m_comOffset = source.m_comOffset;
        wear.m_burnable = !masonry;
        wear.m_noSupportWear = true;
        wear.m_noRoofWear = false;
        wear.m_autoCreateFragments = false;
        wear.m_destroyedEffect = source.m_destroyedEffect;
        wear.m_hitEffect = source.m_hitEffect;
        return root;
    }

    internal static void AddPiece(GameObject root, GameObject reference, string token, string description,
        string iconFile, System.Action buildVisuals, params RequirementConfig[] requirements)
    {
        root.GetComponent<WorkDevice>().Volumes = root.GetComponentsInChildren<BoxCollider>(true);
        // CustomPiece validates the icon on a headless server too.
        Sprite icon = reference.GetComponent<Piece>().m_icon;
        if (!GUIManager.IsHeadless())
        {
            buildVisuals();
            var texture = Load(iconFile);
            icon = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
        }
        var config = new PieceConfig
        {
            Name = token, Description = description, Icon = icon,
            PieceTable = "Hammer", Category = "Crafting", Usage = new[] { PieceUsages.Crafting },
            Requirements = requirements
        };
        if (!PieceManager.Instance.AddPiece(new CustomPiece(root, fixReference: true, config)))
            throw new System.InvalidOperationException("Failed to register workshop piece " + root.name);
    }

    internal static Texture2D Load(string name)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = name, filterMode = FilterMode.Point };
        if (!AssetUtils.LoadImage(tex, EmbeddedFiles.ReadBytes(typeof(Plugin).Assembly, name)))
            throw new InvalidDataException(name);
        return tex;
    }

    // CheckPlacementGhostVSPlayers skips colliders on the ghost root. Hover/Use resolve parents.
    internal static GameObject Body(GameObject root, DeviceFootprint footprint, float baseHeight)
    {
        var body = new GameObject("Body") { layer = root.layer };
        body.transform.SetParent(root.transform, false);
        Box(body, Vector3.up * (baseHeight * .5f), footprint.Size(baseHeight));
        root.GetComponent<WorkDevice>().Feet = footprint.Feet;
        int index = 0;
        foreach (var point in footprint.Perimeter())
        {
            var snap = new GameObject("$hud_snappoint_bottom " + ++index) { tag = "snappoint" };
            snap.transform.SetParent(root.transform, false);
            snap.transform.localPosition = point;
            snap.SetActive(false);
        }
        return body;
    }

    private static void Hopper(GameObject root)
    {
        var port = new GameObject("Charge") { layer = root.layer };
        port.transform.SetParent(root.transform, false);
        port.transform.localPosition = new Vector3(0, 1.02f, -.79f);
        Box(port, Vector3.zero, new Vector3(1.44f, 1.32f, .42f));
        var lever = port.AddComponent<Switch>();
        lever.m_name = "$vw_foundry";
        lever.m_holdRepeatInterval = .25f;
    }

    internal static void Box(GameObject obj, Vector3 center, Vector3 size)
    {
        var box = obj.AddComponent<BoxCollider>();
        box.center = center;
        box.size = size;
    }
}
