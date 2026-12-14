using System;
using System.IO;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.Sailing;

internal static class Oars
{
	private const string Standard = "VikingOarsmen_Oar";
	private const string Long = "VikingOarsmen_DrakkarOar";
	private const string AshlandsShip = "VikingShip_Ashlands";
	internal const string RaftSeat = "VikingOarsmen_sit_box";
	private static readonly int StandardHash = Standard.GetStableHashCode();
	private static readonly int LongHash = Long.GetStableHashCode();
	private static readonly int AshlandsHash = AshlandsShip.GetStableHashCode();
	private static AssetBundle bundle;
	private static AnimationClip stroke, mirroredStroke;
	private static bool registered;
	private static ObjectDB recipeDatabase;
	private static int recipeCount = -1;
	private static bool recipesAllowed;

	internal static void Initialize() => PrefabManager.OnVanillaPrefabsAvailable += Register;

	internal static void Shutdown()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= Register;
		recipeDatabase = null;
		recipeCount = -1;
	}

	internal static void RefreshRecipes()
	{
		var database = ObjectDB.instance;
		if (!database || database.m_recipes == null) return;
		bool allowed = Settings.Ready && SailingModule.RowEnabled.Value;
		if (database == recipeDatabase && recipeCount == database.m_recipes.Count && recipesAllowed == allowed) return;
		recipeDatabase = database;
		recipeCount = database.m_recipes.Count;
		recipesAllowed = allowed;
		bool changed = false;
		foreach (var recipe in database.m_recipes)
		{
			if (!recipe || !recipe.m_item || !IsOarPrefab(recipe.m_item.name) || recipe.m_enabled == allowed) continue;
			recipe.m_enabled = allowed;
			changed = true;
		}
		if (changed) CommunityPatch.RecipeIndex.ResourcesChanged();
	}

	private static void Register()
	{
		if (registered) return;
		registered = true;
		PrefabManager.OnVanillaPrefabsAvailable -= Register;
		using (var resource = typeof(Oars).Assembly.GetManifestResourceStream("AllInOne.Sailing.VikingOarsmen"))
		{
			if (resource != null)
			{
				using var buffer = new MemoryStream();
				resource.CopyTo(buffer);
				bundle = AssetBundle.LoadFromMemory(buffer.ToArray());
			}
		}
		if (!bundle) AllInOnePlugin.Log.LogWarning(Loc.T("sailing.assetFailed"));
		else if (!Settings.Dedicated)
		{
			stroke = bundle.LoadAsset<AnimationClip>("row_stroke");
			mirroredStroke = bundle.LoadAsset<AnimationClip>("row_stroke_mirror");
		}
		Create(Standard, "oar_icon", "$aio_sailing_oar", "$aio_sailing_oar_description", 1, 4f,
			new RequirementConfig { Item = "FineWood", Amount = 6 });
		Create(Long, "drakkar_oar_icon", "$aio_sailing_long_oar", "$aio_sailing_long_oar_description", 2, 8f,
			new RequirementConfig { Item = "YggdrasilWood", Amount = 16 }, new RequirementConfig { Item = "Resin", Amount = 8 });
		AddRaftSeat();
	}

	private static void Create(string prefab, string icon, string name, string description, int station, float weight,
		params RequirementConfig[] requirements)
	{
		var sprite = bundle ? bundle.LoadAsset<Sprite>(icon) : null;
		var config = new ItemConfig
		{
			Name = name,
			Description = description,
			CraftingStation = CraftingStations.Workbench,
			MinStationLevel = station,
			Weight = weight,
			Requirements = requirements
		};
		if (sprite) config.Icons = new[] { sprite };
		var item = new CustomItem(prefab, "Club", config);
		if (!item.ItemPrefab) { AllInOnePlugin.Log.LogWarning(Loc.T("sailing.itemFailed", prefab)); return; }
		var shared = item.ItemDrop.m_itemData.m_shared;
		shared.m_maxQuality = 1;
		shared.m_useDurability = false;
		shared.m_damages = default;
		shared.m_damagesPerLevel = default;
		shared.m_attackForce = 0;
		shared.m_attackStatusEffect = null;
		shared.m_blockPower = shared.m_blockPowerPerLevel = 0;
		shared.m_deflectionForce = shared.m_deflectionForcePerLevel = 0;
		ApplyModel(prefab, item.ItemPrefab);
		if (!ItemManager.Instance.AddItem(item)) AllInOnePlugin.Log.LogWarning(Loc.T("sailing.itemFailed", prefab));
	}

	private static void ApplyModel(string name, GameObject item)
	{
		var source = bundle ? bundle.LoadAsset<GameObject>(name) : null;
		var model = item.transform.Find("attach/model");
		var asset = source ? source.transform.Find("attach") : null;
		if (!model || !asset || !asset.TryGetComponent(out MeshFilter mesh) || !asset.TryGetComponent(out MeshRenderer renderer) ||
			!model.TryGetComponent(out MeshFilter targetMesh) || !model.TryGetComponent(out MeshRenderer targetRenderer)) return;
		targetMesh.sharedMesh = mesh.sharedMesh;
		var material = new Material(renderer.sharedMaterial) { shader = targetRenderer.sharedMaterial.shader };
		targetRenderer.sharedMaterial = material;
		model.localPosition = new Vector3(0, 0, -.4f);
		var blade = asset.Find("blade_tip");
		if (blade)
		{
			var marker = new GameObject("AllInOne.OarTip").transform;
			marker.SetParent(model, false);
			marker.localPosition = blade.localPosition;
		}
		if (model.parent.GetComponentInChildren<BoxCollider>(true) is BoxCollider collider)
		{
			collider.center = mesh.sharedMesh.bounds.center + model.localPosition;
			collider.size = mesh.sharedMesh.bounds.size;
		}
	}

	private static void AddRaftSeat()
	{
		var raft = PrefabManager.Instance.GetPrefab("Raft");
		var longship = PrefabManager.Instance.GetPrefab("VikingShip");
		var parent = raft ? raft.transform.Find("interactive") : null;
		var source = longship ? longship.transform.Find("interactive/sit_box (1)") : null;
		if (!parent || !source || parent.Find(RaftSeat)) return;
		var newSeat = UnityEngine.Object.Instantiate(source.gameObject, parent, false);
		newSeat.name = RaftSeat;
		newSeat.transform.localPosition = new Vector3(-1.1f, .48f, 1.9f);
		newSeat.transform.localRotation = Quaternion.identity;
	}

	internal static AnimationClip RowClip(bool mirrored) => mirrored ? mirroredStroke : stroke;

	internal static void Splash(Transform model, ZDOID shipId)
	{
		var scene = ZNetScene.instance;
		if (!model || !scene) return;
		var ship = scene.FindInstance(shipId)?.GetComponent<Ship>();
		var source = scene.GetPrefab("bow_projectile")?.GetComponent<Projectile>();
		if (!ship || !source || source.m_hitWaterEffects?.m_effectPrefabs == null) return;
		var marker = model.Find("AllInOne.OarTip");
		var tip = marker ? marker.position : model.TransformPoint(0, 0, 2.8f);
		float level = Floating.GetLiquidLevel(tip, 1f, LiquidType.Water);
		if (!(Mathf.Abs(tip.y - level) < 1.4f)) return;
		tip.y = level;
		foreach (var effect in source.m_hitWaterEffects.m_effectPrefabs)
			if (effect.m_enabled && effect.m_prefab && !effect.m_prefab.GetComponent<ZNetView>())
				UnityEngine.Object.Instantiate(effect.m_prefab, tip, Quaternion.identity);
	}

	internal static bool IsOarPrefab(string name) => name == Standard || name == Long;

	internal static bool IsOar(ItemDrop.ItemData item) => item?.m_dropPrefab && IsOarPrefab(item.m_dropPrefab.name);

	internal static bool Matches(int heldHash, int shipHash) =>
		heldHash == LongHash || heldHash == StandardHash && shipHash != AshlandsHash;

	internal static Chair[] Chairs(Ship ship) => ship.GetComponentsInChildren<Chair>(true);

	internal static bool IsBench(Chair chair) => chair && chair.m_attachPoint && chair.m_name != "$ship_holdfast";

	internal static bool TryGetSeat(Player player, out Ship ship, out int seat)
	{
		seat = -1;
		if (!TryGetBench(player, out ship, out var chair) || !HasMatchingOar(player, ship)) return false;
		seat = Array.IndexOf(Chairs(ship), chair);
		return seat >= 0;
	}

	internal static bool TryGetBench(Player player, out Ship ship, out Chair chair)
	{
		ship = null;
		chair = null;
		if (!player || !player.IsAttachedToShip() || player.GetDoodadController() != null) return false;
		var point = player.GetAttachPoint();
		chair = point ? point.GetComponentInParent<Chair>() : null;
		if (!IsBench(chair)) return false;
		ship = chair.GetComponentInParent<Ship>();
		return ship && ship.m_nview && ship.m_nview.IsValid();
	}

	internal static bool HasMatchingOar(Player player, Ship ship)
	{
		var held = player.GetRightItem();
		return held?.m_dropPrefab != null &&
			Matches(held.m_dropPrefab.name.GetStableHashCode(), ship.m_nview.GetZDO().GetPrefab());
	}
}

[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.StartAttack))]
internal static class OarNoAttack
{
	private static bool Prefix(Humanoid __instance) => !Oars.IsOar(__instance.GetCurrentWeapon());
}

[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.DoCrafting))]
internal static class OarCraftingRules
{
	[HarmonyPriority(Priority.First)]
	private static bool Prefix(InventoryGui __instance) =>
		!__instance.m_craftRecipe || !__instance.m_craftRecipe.m_item ||
		!Oars.IsOarPrefab(__instance.m_craftRecipe.m_item.name) || Settings.Ready && SailingModule.RowEnabled.Value;
}

[HarmonyPatch]
internal static class OarRaftSeatRules
{
	private static bool Disabled(Chair chair) => chair.name == Oars.RaftSeat && (!Settings.Ready || !SailingModule.RowEnabled.Value);

	[HarmonyPrefix, HarmonyPatch(typeof(Chair), nameof(Chair.Interact))]
	private static bool Interact(Chair __instance) => !Disabled(__instance);

	[HarmonyPostfix, HarmonyPatch(typeof(Chair), nameof(Chair.GetHoverText))]
	private static void Hover(Chair __instance, ref string __result)
	{
		if (Disabled(__instance)) __result = "";
	}
}
