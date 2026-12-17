using System;
using System.IO;
using BepInEx.Bootstrap;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.Sailing;

[HarmonyPatch]
internal static class Oars
{
	private const string Standard = "VikingOarsmen_Oar";
	private const string Long = "VikingOarsmen_DrakkarOar";
	private const string AshlandsShip = "VikingShip_Ashlands";
	internal const string RaftSeat = "VikingOarsmen_sit_box";
	private static readonly Vector3 RaftSeatPosition = new(-1.1f, .48f, 1.9f);
	private static readonly int StandardHash = Standard.GetStableHashCode();
	private static readonly int LongHash = Long.GetStableHashCode();
	private static readonly int AshlandsHash = AshlandsShip.GetStableHashCode();
	private static AssetBundle bundle;
	private static AnimationClip stroke, mirroredStroke;
	private static bool registered;
	private static ObjectDB recipeDatabase;
	private static int recipeCount = -1;
	private static bool recipesAllowed;

	internal static void Initialize()
	{
		ShipyardHull.Initialize(Chainloader.PluginInfos.TryGetValue(ShipyardHull.PluginGuid, out var plugin) && plugin.Instance);
		PrefabManager.OnVanillaPrefabsAvailable += Register;
	}

	internal static void Shutdown()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= Register;
		ShipyardHull.Initialize(false);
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
		if (!bundle) AllInOnePlugin.Log.LogWarning("The oar models and rowing animations could not be loaded.");
		else if (!Settings.Dedicated)
		{
			stroke = bundle.LoadAsset<AnimationClip>("row_stroke");
			mirroredStroke = bundle.LoadAsset<AnimationClip>("row_stroke_mirror");
		}
		Create(Standard, "oar_icon", "$aio_sailing_oar", "$aio_sailing_oar_description", 1, 4f,
			new RequirementConfig { Item = "FineWood", Amount = 6 });
		Create(Long, "drakkar_oar_icon", "$aio_sailing_long_oar", "$aio_sailing_long_oar_description", 2, 8f,
			new RequirementConfig { Item = "YggdrasilWood", Amount = 16 }, new RequirementConfig { Item = "Resin", Amount = 8 });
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
		if (!item.ItemPrefab) { AllInOnePlugin.Log.LogWarning(string.Format("Could not register rowing item {0}.", prefab)); return; }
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
		if (!ItemManager.Instance.AddItem(item)) AllInOnePlugin.Log.LogWarning(string.Format("Could not register rowing item {0}.", prefab));
	}

	private static void ApplyModel(string name, GameObject item)
	{
		// Load the mesh and albedo directly. The original prefab pulled in a
		// platform-specific Standard shader even if we replaced it afterwards.
		if (!bundle) return;
		var model = item.transform.Find("attach/model");
		if (!model || !model.TryGetComponent(out MeshFilter targetMesh) ||
			!model.TryGetComponent(out MeshRenderer renderer)) return;
		var mesh = bundle.LoadAsset<Mesh>(name == Long ? "drakkaroar" : "oar");
		if (!mesh) return;
		targetMesh.sharedMesh = mesh;
		if (!Settings.Dedicated && renderer.sharedMaterial)
		{
			var texture = bundle.LoadAsset<Texture2D>(name == Long ? "drakkar_oar_d" : "oar_d");
			if (texture) renderer.sharedMaterial = new Material(renderer.sharedMaterial) { mainTexture = texture };
		}
		model.localPosition = new Vector3(0, 0, -.4f);
		var marker = new GameObject("AllInOne.OarTip").transform;
		marker.SetParent(model, false);
		marker.localPosition = new Vector3(0, 0, name == Long ? 4.6666665f : 2.8f);
		if (model.parent.GetComponentInChildren<BoxCollider>(true) is BoxCollider collider)
		{
			collider.center = mesh.bounds.center + model.localPosition;
			collider.size = mesh.bounds.size;
		}
	}

	private static Transform SeatSource() =>
		ZNetScene.instance?.GetPrefab("VikingShip")?.transform.Find("interactive/sit_box (1)");

	// Unity cannot parent a scene object to the persistent Raft asset.
	[HarmonyPostfix, HarmonyPatch(typeof(Ship), nameof(Ship.Awake))]
	private static void AddRaftSeat(Ship __instance)
	{
		if (!__instance.m_nview || !__instance.m_nview.IsValid() || Utils.GetPrefabName(__instance.gameObject) != "Raft") return;
		var parent = __instance.transform.Find("interactive");
		if (!parent || parent.Find(RaftSeat)) return;
		var source = SeatSource();
		if (!source) return;
		var newSeat = UnityEngine.Object.Instantiate(source.gameObject, parent, false);
		newSeat.name = RaftSeat;
		newSeat.transform.localPosition = RaftSeatPosition;
		newSeat.transform.localRotation = Quaternion.identity;
	}

	internal static bool TrySeatPose(Ship live, Ship prefab, int prefabId, int index, out Chair chair, out Vector3 position)
	{
		chair = null;
		position = default;
		var root = live ? live : prefab;
		if (index == NetworkProtocol.RaftRowingSeat)
		{
			if (Utils.GetPrefabName(prefab.gameObject) != "Raft") return false;
			var parent = root.transform.Find("interactive");
			if (!parent) return false;
			// A server outside the raft's active zone only has the prefab. Rebuild
			// the same local attach point without spawning or modifying anything.
			var seat = live ? parent.Find(RaftSeat) : SeatSource();
			if (!seat || !seat.TryGetComponent(out chair) || !IsBench(chair)) return false;
			if (!live)
			{
				var offset = Vector3.Scale(seat.localScale, seat.InverseTransformPoint(chair.m_attachPoint.position));
				position = root.transform.InverseTransformPoint(parent.TransformPoint(RaftSeatPosition + offset));
				return true;
			}
		}
		else
		{
			var chairs = Chairs(root);
			if (index < 0 || index >= chairs.Length) return false;
			chair = chairs[index];
			if (!IsBench(chair) || chair.name == RaftSeat) return false;
			if (ShipyardHull.Find(prefabId) is { } hull && !Allows(hull, chair)) return false;
		}
		position = root.transform.InverseTransformPoint(chair.m_attachPoint.position);
		return true;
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
	internal static bool IsStandard(int hash) => hash == StandardHash;

	internal static bool IsOar(ItemDrop.ItemData item) => item?.m_dropPrefab && IsOarPrefab(item.m_dropPrefab.name);

	internal static bool Matches(int heldHash, int shipHash) =>
		heldHash == LongHash || heldHash == StandardHash && shipHash != AshlandsHash;

	internal static Chair[] Chairs(Ship ship) => ship.GetComponentsInChildren<Chair>(true);

	internal static bool IsBench(Chair chair) => chair && chair.m_attachPoint && chair.m_name != "$ship_holdfast";

	private static bool Allows(ShipyardHull hull, Chair chair) =>
		hull.Allows(chair.m_inShip, chair.gameObject.activeSelf, chair.name, chair.m_attachAnimation);

	internal static bool TryGetSeat(Player player, out Ship ship, out int seat)
	{
		seat = -1;
		if (!TryGetBench(player, out ship, out var chair) || !HasMatchingOar(player, ship)) return false;
		if (chair.name == RaftSeat) { seat = NetworkProtocol.RaftRowingSeat; return true; }
		seat = Array.IndexOf(Chairs(ship), chair);
		return seat >= 0;
	}

	internal static bool TryGetBench(Player player, out Ship ship, out Chair chair)
	{
		ship = null;
		chair = null;
		if (!player) return false;
		bool onShip = player.IsAttachedToShip();
		if (!onShip && (!ShipyardHull.Enabled || !player.IsAttached())) return false;
		if (player.GetDoodadController() != null) return false;
		var point = player.GetAttachPoint();
		chair = point ? point.GetComponentInParent<Chair>() : null;
		if (!IsBench(chair)) return false;
		ship = chair.GetComponentInParent<Ship>();
		if (!ship || !ship.m_nview || !ship.m_nview.IsValid()) return false;
		if (!ShipyardHull.Enabled || ShipyardHull.Find(ship.m_nview.GetZDO().GetPrefab()) is not { } hull) return onShip;
		return point == chair.m_attachPoint && onShip == chair.m_inShip && Allows(hull, chair);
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
