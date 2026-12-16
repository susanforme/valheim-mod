// PetPantry 1.0.7 (Azumatt). Hunger-driven feeding with an owner-side commit.
using System;
using System.Collections.Generic;
using AllInOne.Domestication;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Pantry;

[HarmonyPatch]
internal static class PantryModule
{
	private static readonly string Section = "Pantry - Feeding", Group = Loc.T("PantryModule.Automatic_feeding");
	internal static ConfigEntry<float> Radius, Cooldown;
	private static ConfigEntry<bool> disabled, onlyFood, wild;
	private static ConfigEntry<int> reserve;
	private static ConfigEntry<string> exclusions;
	private static HashSet<string> excluded;
	private static ZNetScene scene;
	private static float tickAt, pruneAt;
	private static int serial;
	private static readonly Dictionary<ZDOID, float> NextCheck = new();
	private static readonly Dictionary<ZDOID, Meal> Pending = new();
	private static readonly List<ZDOID> Work = new();
	private static readonly Queue<(ZDOID Id, int Token)> Approved = new();

	private static class Access
	{
		internal static readonly AccessTools.FieldRef<MonsterAI, ItemDrop> Target =
			AccessTools.FieldRefAccess<MonsterAI, ItemDrop>("m_consumeTarget");
	}

	private sealed class Meal
	{
		internal Tameable Animal;
		internal Container Chest;
		internal int Food;
		internal ContainerPermit Permit;
		internal float Deadline;
	}

	internal static bool Ready => scene && scene == ZNetScene.instance && ZNet.instance &&
		ZDOMan.instance != null && TameModule.Active && !disabled.Value;

	internal static void Initialize()
	{
		disabled = Settings.Module(Section, "Disable Feeding", false, Group, Loc.T("PantryModule.Disable_Feeding"),
			Loc.T("config.PantryModule.Disable_Feeding.help"));
		wild = Settings.Module(Section, "Feed Wild", true, Group, Loc.T("PantryModule.Feed_Wild"),
			Loc.T("config.PantryModule.Feed_Wild.help"));
		Radius = Settings.Module(Section, "ContainerRange", 15f, Group, Loc.T("Bindings.Production_Chest_Range"),
			Loc.T("config.PantryModule.ContainerRange.help"),
			range: new AcceptableValueRange<float>(1f, 50f));
		Cooldown = Settings.Module(Section, "FeedCheckCooldown", 10f, Group, Loc.T("PantryModule.Feed_Check_Cooldown"),
			Loc.T("config.PantryModule.FeedCheckCooldown.help"),
			range: new AcceptableValueRange<float>(1f, 600f));
		onlyFood = Settings.Module(Section, "Require Only Food", false, Group, Loc.T("PantryModule.Require_Only_Food"),
			Loc.T("config.PantryModule.Require_Only_Food.help"));
		reserve = Settings.Module(Section, "Reserve", 1, Group, Loc.T("PantryModule.Reserve"),
			Loc.T("config.PantryModule.Reserve.help"),
			range: new AcceptableValueRange<int>(0, 999));
		exclusions = Settings.Module(Section, "Excluded Containers", "", Group, Loc.T("PantryModule.Excluded_Containers"),
			Loc.T("config.PantryModule.Excluded_Containers.help"));
		excluded = FeaturePolicy.ReadSet(exclusions.Value);
		Settings.File.SettingChanged += (_, e) =>
		{
			if (e.ChangedSetting.Definition.Section != Radius.Definition.Section) return;
			excluded = FeaturePolicy.ReadSet(exclusions.Value);
			NextCheck.Clear();
			Pending.Clear();
			Approved.Clear();
		};
	}

	internal static bool Allowed(ZDO animal) =>
		(wild.Value || animal.GetBool(ZDOVars.s_tamed)) && TameModule.CanEat(animal);

	internal static bool ChestType(Container box) => ChestSizes.IsChest(box) &&
		!box.name.StartsWith("Treasure", StringComparison.Ordinal) && !excluded.Contains(ChestSizes.Key(box.gameObject));

	internal static ItemDrop.ItemData SelectFood(MonsterAI ai, Inventory items)
	{
		if (!ai || ai.m_consumeItems == null || ai.m_consumeItems.Count == 0) return null;
		ItemDrop.ItemData first = null;
		foreach (var item in items.GetAllItems())
		{
			if (item?.m_shared == null || item.m_stack <= 0 || !item.m_dropPrefab) return null;
			bool edible = false;
			foreach (var food in ai.m_consumeItems)
				if (food && food.m_itemData.m_shared.m_name == item.m_shared.m_name) { edible = true; break; }
			if (!edible && onlyFood.Value) return null;
			if (edible && first == null && (reserve.Value == 0 ||
				items.CountItems(item.m_shared.m_name) > reserve.Value)) first = item;
		}
		return first;
	}

	// IsHungry is also called by hover text and OnConsumedItem. Never mutate inside it.
	[HarmonyPostfix, HarmonyPatch(typeof(Tameable), nameof(Tameable.IsHungry))]
	private static void Hungry(Tameable __instance, bool __result)
	{
		if (!__result || !Ready || !__instance.TryGetComponent(out ZNetView view) ||
			!view.IsValid() || !view.IsOwner()) return;
		var id = view.GetZDO().m_uid;
		if (Pending.ContainsKey(id) || NextCheck.TryGetValue(id, out float next) && Time.time < next) return;
		NextCheck[id] = Time.time + Cooldown.Value;
		Pending[id] = new Meal { Animal = __instance, Deadline = Time.unscaledTime + 5f };
	}

	internal static void Tick()
	{
		if (!ReferenceEquals(scene, ZNetScene.instance))
		{
			Shutdown();
			scene = ZNetScene.instance;
		}
		if (!scene || !ZNet.instance || Time.unscaledTime < tickAt) return;
		tickAt = Time.unscaledTime + 0.15f;
		PantryAuthority.Tick();
		if (!Ready) { Pending.Clear(); return; }
		if (Time.unscaledTime >= pruneAt)
		{
			pruneAt = Time.unscaledTime + 30f;
			Work.Clear();
			foreach (var entry in NextCheck) if (entry.Value <= Time.time) Work.Add(entry.Key);
			foreach (var id in Work) NextCheck.Remove(id);
		}
		if (Pending.Count == 0) return;
		Work.Clear();
		Work.AddRange(Pending.Keys);
		foreach (var id in Work)
		{
			if (!Pending.TryGetValue(id, out var meal)) continue;
			try
			{
				if (Time.unscaledTime < meal.Deadline && (meal.Permit.Token != 0 || TryPrepareMeal(id, meal))) continue;
			}
			catch (Exception e) { AllInOnePlugin.Log.LogWarning(Loc.T("PantryModule.Automatic_feeding_check_failed") + e.Message); }
			Pending.Remove(id);
		}
	}

	private static bool HungryOwner(ZDOID id, Tameable animal, out MonsterAI ai, out long player)
	{
		ai = null;
		player = 0;
		if (!Settings.Dedicated)
		{
			var local = Player.m_localPlayer;
			if (!local || local.IsDead() || local.IsTeleporting()) return false;
			player = local.GetPlayerID();
		}
		return animal && animal.TryGetComponent(out Character creature) && !creature.IsDead() &&
			animal.TryGetComponent(out ZNetView view) && view.IsValid() && view.IsOwner() &&
			view.GetZDO().m_uid == id && ResourceTurn.CanAutomate(view.GetZDO()) && Allowed(view.GetZDO()) &&
			animal.TryGetComponent(out ai) && animal.IsHungry();
	}

	private static bool Usable(Container box, long player, Vector3 origin)
	{
		if (!box || !(Vector3.Distance(origin, box.transform.position) <= Radius.Value) ||
			box.GetInventory() == null || !ChestType(box) || ContainerScanner.IsOpen(box)) return false;
		var view = ContainerScanner.GetNView(box);
		return view && view.IsValid() && view.GetZDO().GetLong(ZDOVars.s_creator) != 0 &&
			ResourceTurn.CanAutomate(view.GetZDO()) &&
			!view.GetZDO().GetBool(SaveKeys.ChestIgnore) && string.IsNullOrEmpty(view.GetZDO().GetString(SaveKeys.ChestReceipts)) &&
			ContainerAccess.AllowsLive(box, player, serverAI: Settings.Dedicated) && (Settings.Dedicated || WardAccess.Allows(box.transform.position, player));
	}

	private static Container FindChest(MonsterAI ai, long player)
	{
		Container best = null;
		float distance = float.PositiveInfinity;
		bool owned = false;
		Vector3 origin = ai.transform.position;
		foreach (var box in ContainerScanner.Candidates(origin, Radius.Value))
		{
			if (!Usable(box, player, origin)) continue;
			bool mine = box.IsOwner();
			if (!mine && (Settings.Dedicated || owned)) continue;
			float d = (origin - box.transform.position).sqrMagnitude;
			if (mine == owned && d >= distance) continue;
			ContainerScanner.Refresh(box);
			if (SelectFood(ai, box.GetInventory()) == null) continue;
			best = box;
			owned = mine;
			distance = d;
		}
		return best;
	}

	// The owner of the animal requests an idle chest using the animal as the origin.
	// A grant on its own is insufficient (MultiUserChest can grant without switching owner).
	// HarmonyX treats a method named Prepare as a patch initialization hook.
	private static bool TryPrepareMeal(ZDOID id, Meal meal)
	{
		if (!HungryOwner(id, meal.Animal, out var ai, out long player)) return false;
		bool selected = !meal.Chest;
		if (selected)
		{
			meal.Chest = FindChest(ai, player);
			// Refresh can invoke other mods. Recheck both ends before asking
			// the current owner to hand over a container for this animal.
			if (!meal.Chest || !HungryOwner(id, meal.Animal, out ai, out player)) return false;
		}
		var chest = meal.Chest;
		if (!Usable(chest, player, ai.transform.position)) return false;
		if (!chest.IsOwner())
		{
			if (selected) ChestHandoff.Prefetch(chest, meal.Animal.GetComponent<ZNetView>());
			return true;
		}
		if (!ChestHandoff.Acquire(chest)) return true;
		var item = SelectFood(ai, chest.GetInventory());
		if (item == null) return false;
		meal.Food = item.m_dropPrefab.name.GetStableHashCode();
		var actor = ZDOMan.instance.GetZDO(id);
		if (actor == null || !actor.IsValid() || !actor.IsOwner()) return false;
		var record = chest.m_nview.GetZDO();
		meal.Deadline = Time.unscaledTime + 4f;
		meal.Permit = new ContainerPermit(++serial, record.OwnerRevision, actor.OwnerRevision, meal.Deadline);
		// The host receives a synchronous reply even when Request returns false.
		return PantryAuthority.Request(id, record.m_uid, meal.Food, meal.Permit.Token) || meal.Permit.Granted;
	}

	internal static void Reply(ZDOID id, int token, bool granted)
	{
		if (!Pending.TryGetValue(id, out var meal) || token == 0 || meal.Permit.Token != token) return;
		if (!granted || !Ready || Time.unscaledTime >= meal.Deadline) { Pending.Remove(id); return; }
		if (meal.Permit.Approve(token)) Approved.Enqueue((id, token));
	}

	internal static void LateTick()
	{
		// Keep a grant inert until manual requests for this frame are known.
		int count = Approved.Count;
		while (count-- > 0 && Approved.Count > 0)
		{
			var (id, token) = Approved.Dequeue();
			if (!Pending.TryGetValue(id, out var meal) || meal.Permit.Token != token) continue;
			Pending.Remove(id);
			try { Commit(id, meal); }
			catch (Exception e) { AllInOnePlugin.Log.LogWarning(Loc.T("PantryModule.Automatic_feeding_check_failed") + e.Message); }
		}
	}

	private static void Commit(ZDOID id, Meal meal)
	{
		if (!Ready || Time.unscaledTime >= meal.Deadline ||
			!HungryOwner(id, meal.Animal, out var ai, out long player) ||
			!Usable(meal.Chest, player, ai.transform.position) || !meal.Chest.IsOwner()) return;

		ContainerScanner.Refresh(meal.Chest);
		var inventory = meal.Chest.GetInventory();
		var item = SelectFood(ai, inventory);
		if (item == null || item.m_dropPrefab.name.GetStableHashCode() != meal.Food) return;
		var animal = ZDOMan.instance.GetZDO(id);
		if (animal == null || !animal.IsValid() || !animal.IsOwner() || !meal.Chest.IsOwner() ||
			!Usable(meal.Chest, player, ai.transform.position)) return;
		var chest = meal.Chest.m_nview.GetZDO();
		if (!meal.Permit.Valid(chest.OwnerRevision, animal.OwnerRevision, Time.unscaledTime) ||
			!WorldAccess.CanChange(chest, player) ||
			!WorldAccess.CanChange(animal, player)) return;
		var last = animal.GetLong(ZDOVars.s_tameLastFeeding);
		// RemoveOneItem notifies Container.OnContainerChanged, which saves the owner's ZDO.
		var target = Access.Target;
		if (!inventory.RemoveOneItem(item)) return;
		try
		{
			target(ai) = null;
			// No loose ItemDrop exists for food in a chest. Never hand plugins a live prefab.
			ai.m_onConsumedItem?.Invoke(null);
		}
		finally
		{
			// Custom animals may not have subscribed Tameable.OnConsumedItem.
			if (animal.GetLong(ZDOVars.s_tameLastFeeding) == last)
				animal.Set(ZDOVars.s_tameLastFeeding, ZNet.instance.GetTime().Ticks);
		}
		if (ai.TryGetComponent(out Humanoid humanoid))
			humanoid.m_consumeItemEffects?.Create(ai.transform.position, Quaternion.identity);
		if (ai.TryGetComponent(out ZSyncAnimation animator)) animator.SetTrigger("consume");
	}

	[HarmonyPrefix, HarmonyPatch(typeof(ZNetScene), "Shutdown")]
	internal static void Shutdown()
	{
		Pending.Clear();
		Approved.Clear();
		NextCheck.Clear();
		Work.Clear();
		PantryAuthority.Clear();
		scene = null;
		tickAt = pruneAt = 0f;
	}
}
