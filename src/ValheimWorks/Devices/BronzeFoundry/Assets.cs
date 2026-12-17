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
    private static bool registered;
    private static ObjectDB database;

    internal static void ResolveItems()
    {
        if (!ObjectDB.instance || database == ObjectDB.instance) return;
        Copper = ObjectDB.instance.GetItemPrefab("Copper").GetComponent<ItemDrop>();
        Tin = ObjectDB.instance.GetItemPrefab("Tin").GetComponent<ItemDrop>();
        Bronze = ObjectDB.instance.GetItemPrefab("Bronze").GetComponent<ItemDrop>();
        database = ObjectDB.instance;
    }

    internal static void LeaveWorld() => database = null;

    internal static void Register()
    {
        if (registered) return;
        var manager = PrefabManager.Instance;
        Copper = manager.GetPrefab("Copper").GetComponent<ItemDrop>();
        Tin = manager.GetPrefab("Tin").GetComponent<ItemDrop>();
        Bronze = manager.GetPrefab("Bronze").GetComponent<ItemDrop>();
        var reference = manager.GetPrefab("smelter");
        var root = CreatePiece(Plugin.Prefab, reference);
        var masonry = root.GetComponent<WearNTear>();
        masonry.m_materialType = WearNTear.MaterialType.Stone;
        masonry.m_burnable = false;
        root.AddComponent<Foundry>();
        root.AddComponent<FoundryLabel>();
        Box(root, new Vector3(0, .21f, 0), new Vector3(3f, .42f, 1.9f));
        Box(root, new Vector3(0, 1.12f, .18f), new Vector3(2.48f, 1.45f, 1.02f));
        Box(root, new Vector3(0, 2.24f, 0), new Vector3(2.93f, .72f, 1.85f));
        Hopper(root, "Copper", -.91f);
        Hopper(root, "Tin", .91f);
        AddPiece(root, reference, "$vw_foundry", "$vw_description", "foundry.png",
            () => FoundryVisuals.Build(root, reference.GetComponent<Smelter>()),
            new RequirementConfig("Stone", 40, 0, true), new RequirementConfig("Bronze", 2, 0, true));
        WorkshopAssets.Register();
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
        var wear = root.AddComponent<WearNTear>();
        var source = reference.GetComponent<WearNTear>();
        wear.m_health = source.m_health;
        wear.m_materialType = source.m_materialType;
        wear.m_noRoofWear = false;
        wear.m_autoCreateFragments = false;
        wear.m_destroyedEffect = source.m_destroyedEffect;
        wear.m_hitEffect = source.m_hitEffect;
        return root;
    }

    internal static void AddPiece(GameObject root, GameObject reference, string token, string description,
        string iconFile, System.Action buildVisuals, params RequirementConfig[] requirements)
    {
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

    private static void Hopper(GameObject root, string name, float x)
    {
        var port = new GameObject(name) { layer = root.layer };
        port.transform.SetParent(root.transform, false);
        port.transform.localPosition = new Vector3(x, .76f, -.72f);
        Box(port, Vector3.zero, new Vector3(.83f, .88f, .8f));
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
