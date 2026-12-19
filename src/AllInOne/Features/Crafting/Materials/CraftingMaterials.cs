using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using AllInOne.InventoryFeatures.Recipes;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static partial class CraftFromContainers
{
	private static MaterialUse PlacementUse(Piece piece) =>
		piece && Planting.ModUtils.IsPlantOrPickable(piece.gameObject) ? MaterialUse.Plant : MaterialUse.Build;

	// A search never asks for ownership. The caller may preview a remote box,
	// but may only spend from it after the actual owner has completed handoff.
	private static bool Usable(Container box, MaterialSearch search, long actor)
	{
		if (!box || !box.m_nview || !box.m_nview.IsValid() || box.m_loading ||
			!search.Contains(box.transform.position) ||
			ContainerScanner.IsOpen(box) || box.GetInventory() == null || !AllowContainerType(box)) return false;
		if (!box.name.StartsWith("piece_", StringComparison.Ordinal) && !box.name.StartsWith("Container", StringComparison.Ordinal) &&
			box.m_nview.GetZDO().GetLong(ZDOVars.s_creator) == 0) return false;
		return box.GetComponentInParent<Piece>() && !box.GetComponentInParent<TombStone>() &&
			!box.GetComponentInParent<Incinerator>() && !box.GetComponentInParent<PlanBuild.Plans.PlanPiece>() &&
			ContainerScanner.CanAccess(box, actor);
	}

	internal static List<Container> GetNearbyContainers(Vector3 center, bool ordered = false, MaterialUse use = MaterialUse.Craft)
	{
		var boxes = new List<Container>();
		var player = Player.m_localPlayer;
		if (!Enabled || !player) return boxes;
		var search = new MaterialSearch(center, use);
		if (!(search.Reach > 0)) return boxes;
		long actor = player.GetPlayerID();
		foreach (var box in ContainerScanner.Candidates(center, search.Reach))
			if (Usable(box, search, actor)) boxes.Add(box);
		if (ordered && pullByDistance.Value)
			boxes.Sort((a, b) => (center - a.transform.position).sqrMagnitude.CompareTo((center - b.transform.position).sqrMagnitude));
		return boxes;
	}

	internal static bool TryAcquire(Container box, Vector3 center, MaterialUse use = MaterialUse.Craft)
	{
		var player = Player.m_localPlayer;
		if (!player || !Enabled || !AllowByKey() || !Usable(box, new MaterialSearch(center, use), player.GetPlayerID())) return false;
		ResourceTurn.Manual(box);
		return ChestHandoff.Acquire(box, use == MaterialUse.Feed ? HandoffUse.Feed : HandoffUse.Craft) &&
			box && box.IsOwner() && Usable(box, new MaterialSearch(player.transform.position, use), player.GetPlayerID());
	}

	private static bool Take(Container box, Vector3 center, string name, int count)
	{
		if (count <= 0 || !TryAcquire(box, center, MaterialUse.Feed)) return false;
		var inventory = box.GetInventory();
		if (GetPullAmount(inventory, name, count) != count) return false;
		inventory.RemoveItem(name, count);
		box.Save();
		return true;
	}

	internal static bool Reserve(bool building) => building && buildingReserve.Value != ReserveMode.Inherit
		? buildingReserve.Value == ReserveMode.On : ResourceRules.CraftLeaveOne;

	internal static int GetPullAmount(Inventory inventory, string name, int wanted, int quality = -1, bool building = false)
	{
		int matching = inventory.CountItems(name, quality);
		bool reserve = Reserve(building);
		int total = reserve && quality >= 0 && matching > 0 ? inventory.CountItems(name) : matching;
		return Math.Min(Math.Max(0, wanted), MaterialBudget.Available(total, matching, reserve));
	}

	internal static int Stored(List<Container> boxes, string name, int wanted, int quality = -1, bool building = false)
	{
		int remaining = wanted;
		foreach (var box in boxes)
		{
			remaining -= GetPullAmount(box.GetInventory(), name, remaining, quality, building);
			if (remaining <= 0) break;
		}
		return wanted - remaining;
	}

	private readonly struct Source(Player player, Inventory inventory, Container box, MaterialUse use = MaterialUse.Craft) : IMaterialSource
	{
		internal Container Box => box;
		public object Identity => inventory;

		private bool Personal => ReferenceEquals(box, null);

		public int Count(string name, int quality) => Personal ? inventory.CountItems(name, quality)
			: GetPullAmount(inventory, name, int.MaxValue, quality, use != MaterialUse.Craft);

		public bool Acquire() => Personal || TryAcquire(box, player.transform.position, use);

		public bool CanWrite => Settings.Ready && player && player == Player.m_localPlayer &&
			(Personal ? player.GetInventory() == inventory : Enabled && AllowByKey() && Usable(box, new MaterialSearch(player.transform.position, use), player.GetPlayerID()) &&
				box.IsOwner() && box.GetInventory() == inventory);

		public void Spend(string name, int quality, int amount)
		{
			inventory.RemoveItem(name, amount, quality);
			if (!Personal) box.Save();
		}
	}

	private static List<Source> Sources(Player player, bool ordered, MaterialUse use = MaterialUse.Craft)
	{
		var boxes = GetNearbyContainers(player.transform.position, ordered, use);
		var sources = new List<Source>(boxes.Count + 1) { new(player, player.GetInventory(), null) };
		foreach (var box in boxes) sources.Add(new Source(player, box.GetInventory(), box, use));
		return sources;
	}

	internal static int SelectTier(Player player, string name, int maxQuality, int needed)
	{
		using var context = CraftingContext.Enter();
		if (player.GetInventory().CountItems(name, 1) >= needed) return 1;
		return MaterialPlan<Source>.Tier(Sources(player, false), name, maxQuality, needed);
	}

	// Preview only. The placement path still validates and pays for each live position.
	internal static int PlantingLimit(Player player, Piece.Requirement[] requirements, int limit)
	{
		using var context = CraftingContext.Enter();
		var costs = new MaterialCosts();
		foreach (var req in requirements)
			if (req?.m_resItem && !req.m_upgraderResource)
				costs.Add(req.m_resItem.m_itemData.m_shared.m_name, req.GetAmount(0), 1);
		if (costs.Invalid) return 0;
		List<Container> boxes = null;
		foreach (var pair in costs.Items)
		{
			int amount = pair.Value.Amount;
			int have = player.GetInventory().CountItems(pair.Key);
			int want = (int)Math.Min(int.MaxValue, (long)amount * limit);
			if (have < want && UsesContainers(player))
				have += Stored(boxes ??= GetNearbyContainers(player.transform.position, use: MaterialUse.Plant), pair.Key, want - have, building: true);
			limit = Math.Min(limit, have / amount);
			if (limit == 0) break;
		}
		return limit;
	}

	private static bool UsesContainers(Player player) =>
		player && player == Player.m_localPlayer && Enabled && AllowByKey();

	private static bool PreparePayment(Player player, Piece.Requirement[] requirements, int level, int quality, int multiplier,
		out MaterialPlan<Source> plan, Piece piece = null)
	{
		plan = new MaterialPlan<Source>();
		var station = player.GetCurrentCraftingStation();
		bool upgrade = level > 0 && station && station.m_upgrader;
		foreach (var req in requirements)
		{
			if (req == null || !req.m_resItem || req.m_upgraderResource != upgrade) continue;
			long cost = (long)req.GetAmount(level) * multiplier;
			if (cost <= 0) continue;
			if (cost > int.MaxValue) return false;
			var item = req.m_resItem.m_itemData.m_shared;
			plan.Require(item.m_name, (int)cost, level > 0 ? item.m_maxQuality : 1);
		}
		return plan.Prepare(Sources(player, true, level == 0 ? PlacementUse(piece) : MaterialUse.Craft), quality);
	}

	// Direct grid placements must never borrow the root placement's authorized debit.
	internal static bool TryPayPlacement(Player player, Piece piece)
	{
		if (!Settings.Ready || !player || player != Player.m_localPlayer || !piece || !player.IsOwner()) return false;
		using var context = CraftingContext.Enter();
		if (!Settings.Remote && UsesContainers(player))
			return PreparePayment(player, piece.m_resources, 0, -1, 1, out var shared, piece) && shared.Commit();
		var plan = new MaterialPlan<Source>();
		foreach (var req in piece.m_resources)
			if (req?.m_resItem && !req.m_upgraderResource)
				plan.Require(req.m_resItem.m_itemData.m_shared.m_name, req.GetAmount(0), 1);
		return plan.PayPersonal(new Source(player, player.GetInventory(), null)) || SpendPlants(planting, player, piece, plan);
	}

	// Valheim places the object before calling ConsumeResources. A pending
	// handoff must stop placement here, not after the piece has spawned.
	[HarmonyPatch(typeof(Player), nameof(Player.TryPlacePiece))]
	private static class PreparePlacement
	{
		[HarmonyPriority(Priority.First + 50)]
		[HarmonyPrefix]
		private static bool AllInOne_PreparePlacement(Player __instance, Piece piece, bool __runOriginal)
		{
			if (!__runOriginal || !UsesContainers(__instance) || !piece || __instance.m_noPlacementCost ||
				ZoneSystem.instance.GetGlobalKey(piece.FreeBuildKey())) return true;
			using var context = CraftingContext.Enter();
			if (PreparePayment(__instance, piece.m_resources, 0, -1, 1, out var plan, piece))
			{
				handoff = null;
				if (Authorize(__instance, plan, null, piece, 0, 1))
				{
					placement = plan;
					placementRequirements = piece.m_resources;
					return true;
				}
				if (placing != null) return false;
			}
			else if (plan.AwaitingHandoff && __instance.m_placementGhost)
			{
				if (handoff == null || !handoff.SameGhost)
					handoff = new Order(0, __instance, piece, null);
				if (handoff.Permit.Waiting(Time.unscaledTime))
				{
					nextAttempt = Time.unscaledTime + .15f;
					return false;
				}
			}
			__instance.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
			return false;
		}
	}

	// Vanilla directly debits the player's inventory for alternative ingredients.
	// Only extend GetFirstRequiredItem when that debit can be redirected as well.
	private static bool singleDebitPatched;
	private static MaterialPlan<Source> pending;
	private static Piece.Requirement[] pendingRequirements;
	private static MaterialPlan<Source> placement;
	private static Piece.Requirement[] placementRequirements;

	internal static bool PlacementPaid(Piece.Requirement[] requirements) =>
		placement?.Paid == true && ReferenceEquals(placementRequirements, requirements);

	[HarmonyPatch(typeof(Player), nameof(Player.UpdatePlacement))]
	private static class PlacementScope
	{
		private static void Finalizer()
		{
			placement = null;
			placementRequirements = null;
		}
	}

	[HarmonyPatch(typeof(Player), nameof(Player.GetFirstRequiredItem))]
	private static class AlternativeIngredient
	{
		[HarmonyPriority(Priority.Last)]
		private static void Postfix(Player __instance, Recipe recipe, int qualityLevel, int craftMultiplier,
			ref int amount, ref int extraAmount, ref ItemDrop.ItemData __result)
		{
			if (__result != null || !singleDebitPatched || !UsesContainers(__instance) || !recipe || !recipe.m_requireOnlyOneIngredient) return;
			using var context = CraftingContext.Enter();
			var station = __instance.GetCurrentCraftingStation();
			var boxes = GetNearbyContainers(__instance.transform.position);
			foreach (var req in recipe.m_resources)
			{
				if (!AllInOne.SkillFeatures.IngredientQuality.IsSpentAt(req, station)) continue;
				var item = req.m_resItem.m_itemData.m_shared;
				int need = req.GetAmount(qualityLevel) * craftMultiplier;
				if (need <= 0) continue;
				for (int tier = 1; tier <= item.m_maxQuality; tier++)
				{
					int missing = need - __instance.GetInventory().CountItems(item.m_name, tier);
					if (missing <= 0 || Stored(boxes, item.m_name, missing, tier) < missing) continue;
					foreach (var box in boxes)
					{
						if (GetPullAmount(box.GetInventory(), item.m_name, 1, tier) == 0) continue;
						__result = box.GetInventory().GetItem(item.m_name, tier);
						if (__result == null) continue;
						amount = need;
						extraAmount = req.m_extraAmountOnlyOneIngredient;
						return;
					}
				}
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.DoCrafting))]
	private static class PrepareCraft
	{
		[HarmonyPriority(Priority.First + 100)]
		private static bool Prefix(InventoryGui __instance, Player player, bool __runOriginal,
			out (MaterialPlan<Source>, Piece.Requirement[]) __state)
		{
			__state = (pending, pendingRequirements);
			pending = null;
			pendingRequirements = null;
			var recipe = __instance.m_craftRecipe;
			if (!__runOriginal || !recipe || !UsesContainers(player) || player.NoCostCheat() ||
				ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost)) return true;
			using var context = CraftingContext.Enter();
			int level = (__instance.m_craftUpgradeItem?.m_quality ?? 0) + 1;
			int multiple = __instance.m_multiCrafting ? __instance.m_multiCraftAmount : 1;
			if (Time.unscaledTime < retryTransfer || crafting != null && crafting.Permit.Waiting(Time.unscaledTime))
			{
				holdTimer = true;
				return false;
			}
			MaterialPlan<Source> plan;
			if (recipe.m_requireOnlyOneIngredient)
			{
				if (!singleDebitPatched) return true;
				var chosen = player.GetFirstRequiredItem(player.GetInventory(), recipe, level, out var amount, out _, multiple);
				if (chosen == null) return false;
				plan = new MaterialPlan<Source>();
				plan.Require(chosen.m_shared.m_name, amount, chosen.m_shared.m_maxQuality);
				if (plan.Prepare(Sources(player, true), chosen.m_quality)) pending = plan;
			}
			else if (PreparePayment(player, recipe.m_resources, level, -1, multiple, out plan))
			{
				pendingRequirements = recipe.m_resources;
				pending = plan;
			}
			if (plan.AwaitingHandoff)
			{
				if (transferDeadline == 0) transferDeadline = Time.unscaledTime + 3f;
				if (Time.unscaledTime < transferDeadline)
				{
					retryTransfer = Time.unscaledTime + .15f;
					holdTimer = true;
					return false;
				}
			}
			if (pending != null)
			{
				if (Authorize(player, pending, recipe, null, level, multiple)) return true;
				if (crafting != null)
				{
					holdTimer = true;
					return false;
				}
			}
			player.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
			return false;
		}

		private static void Finalizer((MaterialPlan<Source>, Piece.Requirement[]) __state)
		{
			(pending, pendingRequirements) = __state;
		}

		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			var code = new List<CodeInstruction>(instructions);
			var remove = AccessTools.Method(typeof(Inventory), nameof(Inventory.RemoveItem),
				new[] { typeof(string), typeof(int), typeof(int), typeof(bool) });
			var calls = code.FindAll(i => i.Calls(remove));
			singleDebitPatched = calls.Count == 1;
			if (singleDebitPatched)
			{
				calls[0].opcode = OpCodes.Call;
				calls[0].operand = AccessTools.Method(typeof(PrepareCraft), nameof(ConsumeAlternative));
			}
			return code;
		}

		private static void ConsumeAlternative(Inventory inventory, string name, int amount, int quality, bool worldLevelBased)
		{
			if (pending == null || pendingRequirements != null)
				inventory.RemoveItem(name, amount, quality, worldLevelBased);
			else if (!pending.Commit()) Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
		}
	}

	[HarmonyPatch(typeof(Player), nameof(Player.ConsumeResources))]
	private static class ConsumeResourcesPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Last)]
		private static bool AllInOne_ConsumeResources(Player __instance, Piece.Requirement[] requirements, int qualityLevel, int itemQuality, int multiplier, bool __runOriginal, out bool __state)
		{
			__state = false;
			if (!__runOriginal || !UsesContainers(__instance)) return true;
			using var context = CraftingContext.Enter();
			var plan = requirements == pendingRequirements ? pending : requirements == placementRequirements ? placement : null;
			bool ready = plan != null || PreparePayment(__instance, requirements, qualityLevel, itemQuality, multiplier,
				out plan, qualityLevel == 0 ? __instance.GetSelectedPiece() : null);
			__state = ready && plan.Commit();
			if (!__state) __instance.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
			return false;
		}

		[HarmonyPostfix]
		private static void AllInOne_RecordCraftPayment(Player __instance, Piece.Requirement[] requirements, int qualityLevel,
			bool __runOriginal, bool __state)
		{
			if (__instance == Player.m_localPlayer && qualityLevel > 0)
				SkillFeatures.Crafting.Payment.Record(requirements, __runOriginal, __state);
		}
	}
}
