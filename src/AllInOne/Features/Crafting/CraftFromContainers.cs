// Adapted from UnderHeiz-CraftFromContainers 4.1.0 for AllInOne.
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace AllInOne;

internal static partial class CraftFromContainers
{
	private static readonly Dictionary<CraftingStation, GameObject> Connections = new();
	private static readonly List<CraftingStation> Expired = new();
	private static ZNetScene searchedScene;

	internal static bool HandlesFuel => Enabled && pullFuel.Value && AllowByKey();
	internal static bool HandlesCooking => Enabled && pullCooking.Value && AllowByKey();
	internal static bool HandlesOre => Enabled && pullOre.Value && AllowByKey();

	[HarmonyPatch(typeof(InventoryGui), "Update")]
	public static class InventoryGui_Update_Patch
	{
		public static void Prefix(InventoryGui __instance, Animator ___m_animator)
		{
			if ((bool)Player.m_localPlayer && wasAllowed != AllowByKey() && ___m_animator.GetBool("visible"))
			{
				__instance.UpdateCraftingPanel(false);
			}
		}
	}

	// RPC_AddFuel and RPC_AddOre can arrive after this interaction returns.
	// Debit a local capacity budget rather than rereading stale replicated values.
	private static bool FeedFuel(Humanoid user, ZNetView view, ItemDrop fuel, int capacity, bool fill)
	{
		if (!view || !view.IsValid() || !fuel || capacity <= 0) return false;
		var inventory = user.GetInventory();
		var name = fuel.m_itemData.m_shared.m_name;
		if (inventory == null || !fill && inventory.HaveItem(name)) return false;
		int limit = fill ? capacity : 1;
		int sent = Math.Min(inventory.CountItems(name), limit);
		if (sent > 0) inventory.RemoveItem(name, sent);
		if (sent < limit)
		{
			var center = user.transform.position;
			var blocked = fuelDisallowTypes.Value.Split(',');
			foreach (var box in GetNearbyContainers(center, ordered: true))
			{
				var item = box.GetInventory().GetItem(name);
				if (item?.m_dropPrefab == null || StationFeed.IsRareWoodPrefab(item.m_dropPrefab.name) ||
					Array.IndexOf(blocked, item.m_dropPrefab.name) >= 0) continue;
				int amount = GetPullAmount(box.GetInventory(), name, limit - sent);
				if (!Take(box, center, name, amount)) continue;
				sent += amount;
				if (sent == limit) break;
			}
		}
		if (sent == 0) return false;
		for (int i = 0; i < sent; ++i) view.InvokeRPC("RPC_AddFuel");
		user.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$msg_fireadding", name));
		return true;
	}

	[HarmonyPatch(typeof(Fireplace), "Interact")]
	public static class Fireplace_Interact_Patch
	{
		public static bool Prefix(Fireplace __instance, Humanoid user, bool hold, ref bool __result, ZNetView ___m_nview)
		{
			if (!HandlesFuel || user != Player.m_localPlayer || hold || !__instance.m_canRefill ||
				__instance.m_infiniteFuel || !___m_nview || !___m_nview.IsValid()) return true;
			if (!___m_nview.HasOwner()) ___m_nview.ClaimOwnership();
			int room = Mathf.FloorToInt(__instance.m_maxFuel - ___m_nview.GetZDO().GetFloat("fuel"));
			if (!FeedFuel(user, ___m_nview, __instance.m_fuelItem, room, CheckKeyHeld(fillAllModKey.Value))) return true;
			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(CookingStation), "OnAddFuelSwitch")]
	public static class CookingStation_OnAddFuelSwitch_Patch
	{
		public static bool Prefix(CookingStation __instance, ref bool __result, Humanoid user, ItemDrop.ItemData item, ZNetView ___m_nview)
		{
			if (!HandlesFuel || user != Player.m_localPlayer || item != null ||
				!FeedFuel(user, ___m_nview, __instance.m_fuelItem, Mathf.FloorToInt(__instance.m_maxFuel - __instance.GetFuel()), false)) return true;
			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(CookingStation), "FindCookableItem")]
	public static class CookingStation_FindCookableItem_Patch
	{
		public static void Postfix(CookingStation __instance, ref ItemDrop.ItemData __result)
		{
			Dbgl("looking for cookable");
			if (!HandlesCooking || !Player.m_localPlayer || !Patch_CookingStation_OnInteract.Active || __result != null ||
				(__instance.m_requireFire && !__instance.IsFireLit()) || __instance.GetFreeSlot() < 0)
			{
				return;
			}
			Dbgl("missing cookable in player inventory");
			List<Container> nearbyContainers = GetNearbyContainers(Player.m_localPlayer.transform.position, ordered: true);
			foreach (CookingStation.ItemConversion item2 in __instance.m_conversion)
			{
				foreach (Container item3 in nearbyContainers)
				{
					ItemDrop.ItemData item = item3.GetInventory().GetItem(item2.m_from.m_itemData.m_shared.m_name);
					if (item != null)
					{
						if (__instance.IsItemAllowed(item) && !Enumerable.Contains(oreDisallowTypes.Value.Split(','), item.m_dropPrefab.name))
						{
							Dbgl($"container at {item3.transform.position} has {item.m_stack} {item.m_dropPrefab.name}, taking one");
							if (!Take(item3, Player.m_localPlayer.transform.position, item2.m_from.m_itemData.m_shared.m_name, 1)) continue;
							__result = item;
							return;
						}
						Dbgl($"container at {item3.transform.position} has {item.m_stack} {item.m_dropPrefab.name} but it's forbidden by config");
					}
				}
			}
		}
	}

	[HarmonyPatch(typeof(Smelter), "OnHoverAddFuel")]
	public static class Smelter_OnHoverAddFuel_Patch
	{
		public static void Postfix(Smelter __instance, ref string __result)
		{
			if (Enabled && pullFuel.Value)
			{
				string value = fillAllModKey.Value;
				if (value != null && value.Length > 0)
				{
					__result += Localization.instance.Localize("\n[<color=yellow><b>" + fillAllModKey.Value + Loc.T("CraftFromContainers.KEY_Use_piece_smelter_add_max"));
				}
			}
		}
	}

	[HarmonyPatch(typeof(Smelter), "OnHoverAddOre")]
	public static class Smelter_OnHoverAddOre_Patch
	{
		public static void Postfix(Smelter __instance, ref string __result)
		{
			if (Enabled && pullOre.Value)
			{
				string value = fillAllModKey.Value;
				if (value != null && value.Length > 0)
				{
					__result += Localization.instance.Localize("\n[<color=yellow><b>" + fillAllModKey.Value + "+$KEY_Use</b></color>] " + __instance.m_addOreTooltip + Loc.T("CraftFromContainers.max"));
				}
			}
		}
	}

	[HarmonyPatch(typeof(Smelter), "OnAddOre")]
	public static class Smelter_OnAddOre_Patch
	{
		public static bool Prefix(Smelter __instance, Humanoid user, ItemDrop.ItemData item, ZNetView ___m_nview, ref bool __result)
		{
			if (!HandlesOre || user != Player.m_localPlayer || item != null || !___m_nview || !___m_nview.IsValid()) return true;
			int capacity = __instance.m_maxOre - __instance.GetQueueSize();
			if (capacity <= 0) return true;
			bool fill = CheckKeyHeld(fillAllModKey.Value);
			var inventory = user.GetInventory();
			if (!fill)
				foreach (var conversion in __instance.m_conversion)
					if (conversion.m_from && inventory.HaveItem(conversion.m_from.m_itemData.m_shared.m_name)) return true;
			int limit = fill ? capacity : 1;
			int sent = 0;
			var center = user.transform.position;
			var blocked = oreDisallowTypes.Value.Split(',');
			List<Container> boxes = null;
			foreach (var conversion in __instance.m_conversion)
			{
				if (!conversion.m_from) continue;
				string name = conversion.m_from.m_itemData.m_shared.m_name;
				var carried = inventory.GetItem(name);
				if (fill && carried?.m_dropPrefab != null && __instance.IsItemAllowed(carried.m_dropPrefab.name) && Array.IndexOf(blocked, carried.m_dropPrefab.name) < 0)
				{
					int take = Math.Min(limit - sent, inventory.CountItems(name));
					inventory.RemoveItem(name, take);
					for (int i = 0; i < take; ++i) ___m_nview.InvokeRPC("RPC_AddOre", carried.m_dropPrefab.name, carried.m_cheated);
					sent += take;
					if (sent >= limit) break;
				}
				foreach (var box in boxes ??= GetNearbyContainers(center, ordered: true))
				{
					var ore = box.GetInventory().GetItem(name);
					if (ore?.m_dropPrefab == null || !__instance.IsItemAllowed(ore.m_dropPrefab.name) || StationFeed.IsRareWoodPrefab(ore.m_dropPrefab.name) ||
						Array.IndexOf(blocked, ore.m_dropPrefab.name) >= 0) continue;
					int take = GetPullAmount(box.GetInventory(), name, limit - sent);
					if (!Take(box, center, name, take)) continue;
					for (int i = 0; i < take; ++i) ___m_nview.InvokeRPC("RPC_AddOre", ore.m_dropPrefab.name, ore.m_cheated);
					sent += take;
					if (sent >= limit) break;
				}
				if (sent >= limit) break;
			}
			if (sent == 0) return true;
			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(Smelter), "OnAddFuel")]
	public static class Smelter_OnAddFuel_Patch
	{
		public static bool Prefix(Smelter __instance, ref bool __result, ZNetView ___m_nview, Humanoid user, ItemDrop.ItemData item)
		{
			if (!HandlesFuel || user != Player.m_localPlayer || item != null ||
				!FeedFuel(user, ___m_nview, __instance.m_fuelItem, Mathf.FloorToInt(__instance.m_maxFuel - __instance.GetFuel()),
					CheckKeyHeld(fillAllModKey.Value))) return true;
			__result = true;
			return false;
		}
	}

	// A requirement panel redraw can query every ingredient individually. Keep
	// its filtered list only for this call. Allocation always does a fresh query.
	[HarmonyPatch]
	private static class RequirementPanel
	{
		internal static bool Drawing;
		internal static List<Container> Boxes;

		[HarmonyTargetMethods]
		private static IEnumerable<System.Reflection.MethodBase> Targets()
		{
			yield return AccessTools.Method(typeof(InventoryGui), nameof(InventoryGui.SetupRequirementList));
			yield return AccessTools.Method(typeof(Hud), nameof(Hud.SetupPieceInfo));
		}

		private static void Prefix(out (bool, List<Container>) __state)
		{
			__state = (Drawing, Boxes);
			Drawing = true;
			Boxes = null;
		}

		private static void Finalizer((bool, List<Container>) __state) => (Drawing, Boxes) = __state;
	}

	[HarmonyPatch(typeof(InventoryGui), "SetupRequirement")]
	public static class InventoryGui_SetupRequirement_Patch
	{
		public static void Postfix(Transform elementRoot, Piece.Requirement req, Player player, bool craft, int quality, int craftMultiplier, bool __result)
		{
			if (!__result || !UsesContainers(player) || req == null || !req.m_resItem)
			{
				return;
			}
			int num = player.GetInventory().CountItems(req.m_resItem.m_itemData.m_shared.m_name);
			int num2 = req.GetAmount(quality) * craftMultiplier;
			if (num2 <= 0)
			{
				return;
			}
			TMP_Text component = elementRoot.transform.Find("res_amount").GetComponent<TMP_Text>();
			bool compact = AllInOnePlugin.ShowHaveCount.Value;
			bool showCount = compact || !string.IsNullOrWhiteSpace(resourceString.Value);
			if (num < num2 || showCount)
			{
				int needed = showCount ? int.MaxValue - num : num2 - num;
				bool fromBoxes = num < num2;
				var boxes = RequirementPanel.Drawing ? RequirementPanel.Boxes ??= GetNearbyContainers(player.transform.position)
					: GetNearbyContainers(player.transform.position);
				num += Stored(boxes, req.m_resItem.m_itemData.m_shared.m_name, needed);
				if (fromBoxes && num >= num2)
					component.color = Mathf.Sin(Time.time * 10f) > 0f ? flashColor.Value : unFlashColor.Value;
			}
			if (compact)
			{
				Patch_InventoryGui_SetupRequirement_Count.Show(component, num2, num);
			}
			else if (showCount)
			{
				component.text = string.Format(resourceString.Value, num, num2);
			}
			else
			{
				component.text = num2.ToString();
			}
		}
	}

	[HarmonyPatch(typeof(Player), "HaveRequirementItems")]
	public static class HaveRequirementItems_Patch
	{
		public static void Postfix(Player __instance, ref bool __result, Recipe piece, bool discover, int qualityLevel, int amount)
		{
			if (__result || discover || !UsesContainers(__instance)) return;
			var inventory = __instance.GetInventory();
			if (piece.m_requireOnlyOneIngredient)
			{
				if (singleDebitPatched)
					__result = __instance.GetFirstRequiredItem(inventory, piece, qualityLevel, out _, out _, amount) != null;
				return;
			}
			var station = __instance.GetCurrentCraftingStation();
			List<Container> boxes = null;
			foreach (var req in piece.m_resources)
			{
				if (!ImpactfulSkills.IngredientQuality.IsSpentAt(req, station)) continue;
				var item = req.m_resItem.m_itemData.m_shared;
				int cost = req.GetAmount(qualityLevel) * amount;
				if (cost <= 0) continue;
				bool enough = false;
				for (int tier = 1; tier <= item.m_maxQuality; tier++)
				{
					int missing = cost - inventory.CountItems(item.m_name, tier);
					if (missing <= 0 || Stored(boxes ??= GetNearbyContainers(__instance.transform.position),
						item.m_name, missing, tier) >= missing)
					{
						enough = true;
						break;
					}
				}
				if (!enough) return;
			}
			__result = true;
		}
	}

	[HarmonyPatch(typeof(Player), "UpdateKnownRecipesList")]
	public static class UpdateKnownRecipesList_Patch
	{
		public static void Prefix()
		{
			skip = true;
		}

		public static void Postfix()
		{
			skip = false;
		}
	}

	[HarmonyPatch(typeof(Player), "HaveRequirements", new Type[]
	{
		typeof(Piece),
		typeof(Player.RequirementMode)
	})]
	public static class HaveRequirements_Patch
	{
		public static void Postfix(Player __instance, ref bool __result, Piece piece, Player.RequirementMode mode, HashSet<string> ___m_knownMaterial, Dictionary<string, int> ___m_knownStations)
		{
			if (__result || skip || !UsesContainers(__instance) || mode == Player.RequirementMode.IsKnown) return;
			if (piece.m_craftingStation)
			{
				if (mode == Player.RequirementMode.CanAlmostBuild)
				{
					if (!___m_knownStations.ContainsKey(piece.m_craftingStation.m_name)) return;
				}
				else if (!CraftingStation.HaveBuildStationInRange(piece.m_craftingStation.m_name, __instance.transform.position) &&
					!ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoWorkbench)) return;
			}
			if (piece.m_dlc.Length > 0 && !DLCMan.instance.IsDLCInstalled(piece.m_dlc)) return;
			List<Container> boxes = null;
			foreach (var requirement in piece.m_resources)
			{
				if (!requirement.m_resItem || requirement.m_amount <= 0) continue;
				string name = requirement.m_resItem.m_itemData.m_shared.m_name;
				int need = mode == Player.RequirementMode.CanAlmostBuild ? 1 : requirement.m_amount;
				int missing = need - __instance.GetInventory().CountItems(name);
				if (missing > 0 && Stored(boxes ??= GetNearbyContainers(__instance.transform.position), name, missing) < missing)
					return;
			}
			__result = true;
		}
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
	public static class UpdatePlacementGhost_Patch
	{
		public static void Postfix(Player __instance, bool flashGuardStone)
		{
			if (!Enabled || !showGhostConnections.Value)
			{
				return;
			}
			var ghost = __instance.m_placementGhost;
			if (!ghost || !ghost.GetComponent<Container>() || CraftingStation.m_allStations == null) return;
			if (!connectionVfxPrefab && ZNetScene.instance && searchedScene != ZNetScene.instance)
			{
				searchedScene = ZNetScene.instance;
				connectionVfxPrefab = searchedScene.GetPrefab("vfx_ExtensionConnection");
				if (!connectionVfxPrefab)
					foreach (var prefab in Resources.FindObjectsOfTypeAll<GameObject>())
						if (prefab.name == "vfx_ExtensionConnection") { connectionVfxPrefab = prefab; break; }
			}
			if (!connectionVfxPrefab) return;
			Vector3 position = ghost.transform.position;
			Vector3 end = position + Vector3.up * ghostConnectionStartOffset.Value;
			float range = Mathf.Max(ResourceRules.CraftRange, 0);
			float squared = range * range;
			Expired.Clear();
			foreach (var pair in Connections)
				if (!pair.Key || !pair.Key.isActiveAndEnabled || !pair.Value ||
					(pair.Key.transform.position - position).sqrMagnitude >= squared) Expired.Add(pair.Key);
			foreach (var station in Expired)
			{
				UnityEngine.Object.Destroy(Connections[station]);
				Connections.Remove(station);
			}
			foreach (var station in CraftingStation.m_allStations)
			{
				if (!station || (station.transform.position - position).sqrMagnitude >= squared) continue;
				Vector3 start = station.GetConnectionEffectPoint();
				if (!Connections.TryGetValue(station, out var line))
					Connections[station] = line = UnityEngine.Object.Instantiate(connectionVfxPrefab, start, Quaternion.identity);
				Vector3 delta = end - start;
				var rotation = delta == Vector3.zero ? Quaternion.identity : Quaternion.LookRotation(delta);
				line.transform.SetPositionAndRotation(start, rotation);
				line.transform.localScale = new Vector3(1f, 1f, delta.magnitude);
			}
			if (Connections.Count > 0 && context != null)
			{
				context.CancelInvoke("StopConnectionEffects");
				context.Invoke("StopConnectionEffects", ghostConnectionRemovalDelay.Value);
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnCraftPressed")]
	public static class DoCrafting_Patch
	{
		public static bool Prefix(InventoryGui __instance)
		{
			var selected = __instance.m_selectedRecipe;
			if (!Enabled || !AllowByKey() || !CheckKeyHeld(pullItemsKey.Value) || !selected.Recipe) return true;
			int level = (selected.ItemData?.m_quality ?? 0) + 1;
			if (level > selected.Recipe.m_item.m_itemData.m_shared.m_maxQuality) return true;
			int multiple = __instance.m_multiCrafting ? __instance.m_multiCraftAmount : 1;
			PullResources(Player.m_localPlayer, selected.Recipe.m_resources, level, multiple);
			return false;
		}
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacement")]
	public static class UpdatePlacement_Patch
	{
		public static bool Prefix(Player __instance, bool takeInput, float dt, PieceTable ___m_buildPieces, GameObject ___m_placementGhost)
		{
			if (!UsesContainers(__instance) || !CheckKeyHeld(pullItemsKey.Value) || !__instance.InPlaceMode() || !takeInput || Hud.IsPieceSelectionVisible())
			{
				return true;
			}
			if (ZInput.GetButtonDown("Attack") || ZInput.GetButtonDown("JoyPlace"))
			{
				Piece selectedPiece = ___m_buildPieces.GetSelectedPiece();
				if (selectedPiece != null)
				{
					if (selectedPiece.m_repairPiece)
					{
						return true;
					}
					if (___m_placementGhost != null && (int)__instance.m_placementStatus == 0)
					{
						Dbgl("pulling resources to player inventory for piece " + selectedPiece.name);
						PullResources(__instance, selectedPiece.m_resources, 0, 1);
					}
				}
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Turret), "UseItem")]
	public static class Turret_UseItem_Patch
	{
		public static void Prefix(Turret __instance, Humanoid user, ref ItemDrop.ItemData item)
		{
			if (!Enabled || !AllowByKey() || item != null || !(user is Player))
			{
				Dbgl($"Not allowed {AllowByKey()} {item == null} {user is Player}");
				return;
			}
			item = user.GetInventory().GetAmmoItem(__instance.m_ammoType, (__instance.GetAmmo() > 0) ? __instance.GetAmmoType() : null);
			if (item == null)
			{
				Dbgl("No item found in inventory, checking containers for " + __instance.GetAmmoType());
				GameObject prefab = ZNetScene.instance.GetPrefab(__instance.GetAmmoType());
				if (!prefab)
				{
					Dbgl("No prefab found for " + __instance.GetAmmoType());
					ZLog.LogWarning("Turret '" + __instance.name + "' is trying to fire but has no ammo or default ammo!");
					return;
				}
				PullResources(user as Player, new Piece.Requirement[1]
				{
					new Piece.Requirement
					{
						m_amount = 1,
						m_resItem = prefab.GetComponent<ItemDrop>()
					}
				}, prefab.GetComponent<ItemDrop>().m_itemData.m_quality, 1);
			}
		}
	}

	[HarmonyPatch(typeof(Terminal), "InputText")]
	public static class InputText_Patch
	{
		public static bool Prefix(Terminal __instance)
		{
			if (!Enabled)
			{
				return true;
			}
			string text = __instance.m_input.text;
			if (text.ToLower().Equals("craftfromcontainers reset"))
			{
				if (Settings.Remote) return false;
				context.Config.Reload();
				context.Config.Save();
				__instance.AddString(text);
				__instance.AddString(Loc.T("CraftFromContainers.Craft_From_Containers_config_reloaded"));
				return false;
			}
			return true;
		}
	}

	public static bool wasAllowed;

	public static GameObject connectionVfxPrefab = null;

	public static ConfigEntry<bool> showGhostConnections;

	public static ConfigEntry<float> ghostConnectionStartOffset;

	public static ConfigEntry<float> ghostConnectionRemovalDelay;


	public static ConfigEntry<Color> flashColor;

	public static ConfigEntry<Color> unFlashColor;

	public static ConfigEntry<string> resourceString;

	public static ConfigEntry<string> pulledMessage;

	public static ConfigEntry<string> fuelDisallowTypes;

	public static ConfigEntry<string> oreDisallowTypes;

	internal static ConfigEntry<ReserveMode> leaveOne;

	public static ConfigEntry<bool> pullByDistance;

	public static ConfigEntry<string> pullItemsKey;

	public static ConfigEntry<string> preventModKey;

	public static ConfigEntry<string> fillAllModKey;

	public static ConfigEntry<bool> switchPrevent;

	public static ConfigEntry<bool> ignoreShipContainers;

	public static ConfigEntry<bool> ignoreWagonContainers;

	public static ConfigEntry<bool> ignoreWoodChests;

	public static ConfigEntry<bool> ignorePrivateChests;

	public static ConfigEntry<bool> ignoreBlackMetalChests;

	public static ConfigEntry<bool> ignoreReinforcedChests;

	private static ConfigEntry<bool> modEnabled;

	internal static bool Enabled => Settings.Ready && modEnabled.Value;

	public static ConfigEntry<bool> pullFuel;

	public static ConfigEntry<bool> pullOre;

	public static ConfigEntry<bool> pullCooking;

	public static ConfigEntry<bool> isDebug;

	private static AllInOnePlugin context;

	public static bool skip;

	public static void Dbgl(string str = "", bool pref = true)
	{
		if (isDebug.Value)
		{
			AllInOnePlugin.Log.Log(LogLevel.Debug, (pref ? (typeof(CraftFromContainers).Namespace + " ") : "") + str);
		}
	}

	internal static void Initialize(AllInOnePlugin plugin)
	{
		context = plugin;
		modEnabled = AllInOnePlugin.CraftFromContainers;
		isDebug = Settings.Bind("Containers - General", "IsDebug", true, Loc.T("CraftFromContainers.Debug_Output"), Loc.T("config.CraftFromContainers.IsDebug.help"));

		resourceString = Settings.Bind("Containers - General", "ResourceCostString", "{0}/{1}", Loc.T("CraftFromContainers.Resource_Cost_String"), Loc.T("config.CraftFromContainers.ResourceCostString.help"));
		flashColor = Settings.Bind("Containers - General", "FlashColor", Color.yellow, Loc.T("CraftFromContainers.Flash_Color"), Loc.T("config.CraftFromContainers.FlashColor.help"));
		unFlashColor = Settings.Bind("Containers - General", "UnFlashColor", Color.white, Loc.T("CraftFromContainers.Un_Flash_Color"), Loc.T("config.CraftFromContainers.UnFlashColor.help"));
		pulledMessage = Settings.Bind("Containers - General", "PulledMessage", Loc.T("CraftFromContainers.Pulled_items_to_inventory"), Loc.T("CraftFromContainers.Pulled_Message"), Loc.T("config.CraftFromContainers.PulledMessage.help"));
		fuelDisallowTypes = Settings.Bind("Containers - General", "FuelDisallowTypes", "RoundLog,FineWood", Loc.T("CraftFromContainers.Fuel_Disallow_Types"), Loc.T("config.CraftFromContainers.FuelDisallowTypes.help"));
		oreDisallowTypes = Settings.Bind("Containers - General", "OreDisallowTypes", "RoundLog,FineWood", Loc.T("CraftFromContainers.Ore_Disallow_Types"), Loc.T("config.CraftFromContainers.OreDisallowTypes.help"));
		leaveOne = Settings.Bind("Containers - General", "LeaveOne", ReserveMode.Inherit, Loc.T("CraftFromContainers.Leave_One"), Loc.T("config.CraftFromContainers.LeaveOne.help"));
		pullByDistance = Settings.Bind("Containers - General", "PullByDistance", false, Loc.T("CraftFromContainers.Pull_By_Distance"), Loc.T("config.CraftFromContainers.PullByDistance.help"));
		showGhostConnections = Settings.Bind("Containers - Station Connections", "ShowConnections", false, Loc.T("CraftFromContainers.Show_Connections"), Loc.T("config.CraftFromContainers.ShowConnections.help"));
		ghostConnectionStartOffset = Settings.Bind("Containers - Station Connections", "ConnectionStartOffset", 1.25f, Loc.T("CraftFromContainers.Connection_Start_Offset"), Loc.T("config.CraftFromContainers.ConnectionStartOffset.help"));
		ghostConnectionRemovalDelay = Settings.Bind("Containers - Station Connections", "ConnectionRemoveDelay", 0.05f, Loc.T("CraftFromContainers.Connection_Remove_Delay"), Loc.T("config.CraftFromContainers.ConnectionRemoveDelay.help"));
		switchPrevent = Settings.Bind("Containers - Hot Keys", "SwitchPrevent", false, Loc.T("CraftFromContainers.Switch_Prevent"), Loc.T("config.CraftFromContainers.SwitchPrevent.help"));
		preventModKey = Settings.Bind("Containers - Hot Keys", "PreventModKey", "left alt", Loc.T("CraftFromContainers.Prevent_Mod_Key"), Loc.T("config.CraftFromContainers.PreventModKey.help"));
		pullItemsKey = Settings.Bind("Containers - Hot Keys", "PullItemsKey", "left ctrl", Loc.T("CraftFromContainers.Pull_Items_Key"), Loc.T("config.CraftFromContainers.PullItemsKey.help"));
		fillAllModKey = Settings.Bind("Containers - Hot Keys", "FillAllModKey", "left shift", Loc.T("CraftFromContainers.Fill_All_Mod_Key"), Loc.T("config.CraftFromContainers.FillAllModKey.help"));
		pullFuel = Settings.Bind("Containers - Container Types", "EnablePullFuel", true, Loc.T("CraftFromContainers.Enable_Pull_Fuel"), Loc.T("config.CraftFromContainers.EnablePullFuel.help"));
		pullOre = Settings.Bind("Containers - Container Types", "EnablePullOre", true, Loc.T("CraftFromContainers.Enable_Pull_Ore"), Loc.T("config.CraftFromContainers.EnablePullOre.help"));
		pullCooking = Settings.Bind("Containers - Container Types", "EnablePullCooking", true, Loc.T("CraftFromContainers.Enable_Pull_Cooking"), Loc.T("config.CraftFromContainers.EnablePullCooking.help"));
		ignoreShipContainers = Settings.Bind("Containers - Container Types", "IgnoreShipContainers", false, Loc.T("CraftFromContainers.Ignore_Ship_Containers"), Loc.T("config.CraftFromContainers.IgnoreShipContainers.help"));
		ignoreWagonContainers = Settings.Bind("Containers - Container Types", "IgnoreWagonContainers", false, Loc.T("CraftFromContainers.Ignore_Wagon_Containers"), Loc.T("config.CraftFromContainers.IgnoreWagonContainers.help"));
		ignoreWoodChests = Settings.Bind("Containers - Container Types", "IgnoreWoodChests", false, Loc.T("CraftFromContainers.Ignore_Wood_Chests"), Loc.T("config.CraftFromContainers.IgnoreWoodChests.help"));
		ignorePrivateChests = Settings.Bind("Containers - Container Types", "IgnorePrivateChests", false, Loc.T("CraftFromContainers.Ignore_Private_Chests"), Loc.T("config.CraftFromContainers.IgnorePrivateChests.help"));
		ignoreBlackMetalChests = Settings.Bind("Containers - Container Types", "IgnoreBlackMetalChests", false, Loc.T("CraftFromContainers.Ignore_Black_Metal_Chests"), Loc.T("config.CraftFromContainers.IgnoreBlackMetalChests.help"));
		ignoreReinforcedChests = Settings.Bind("Containers - Container Types", "IgnoreReinforcedChests", false, Loc.T("CraftFromContainers.Ignore_Reinforced_Chests"), Loc.T("config.CraftFromContainers.IgnoreReinforcedChests.help"));
		wasAllowed = !switchPrevent.Value;

		Dbgl("Mod awake");
	}

	internal static void LateUpdate()
	{
		wasAllowed = AllowByKey();
		skip = false;
	}

	public static bool AllowByKey()
	{
		if (CheckKeyHeld(preventModKey.Value))
		{
			return switchPrevent.Value;
		}
		return !switchPrevent.Value;
	}

	internal static void Shutdown()
	{
		ClearScene();
	}

	public static bool CheckKeyHeld(string value, bool req = true)
	{
		try
		{
			return Input.GetKey(value.ToLower());
		}
		catch
		{
			return !req;
		}
	}

	public static bool AllowContainerType(Container __instance)
	{
		if (ignoreShipContainers.Value && __instance.GetComponentInParent<Ship>() ||
			ignoreWagonContainers.Value && (__instance.m_wagon || __instance.GetComponentInParent<Vagon>())) return false;
		return Utils.GetPrefabName(__instance.gameObject) switch
		{
			"piece_chest_wood" => !ignoreWoodChests.Value,
			"piece_chest_private" => !ignorePrivateChests.Value,
			"piece_chest_blackmetal" => !ignoreBlackMetalChests.Value,
			"piece_chest" => !ignoreReinforcedChests.Value,
			_ => true
		};
	}

	internal static void StopConnectionEffects()
	{
		foreach (var line in Connections.Values)
			if (line) UnityEngine.Object.Destroy(line);
		Connections.Clear();
		Expired.Clear();
	}

	internal static void ClearScene()
	{
		ResetAuthority();
		StopConnectionEffects();
		connectionVfxPrefab = null;
		searchedScene = null;
	}

	public static void PullResources(Player player, Piece.Requirement[] resources, int qualityLevel, int multiple)
	{
		if (!UsesContainers(player)) return;
		var inventory = player.GetInventory();
		var boxes = GetNearbyContainers(player.transform.position, ordered: true);
		bool moved = false;
		foreach (var requirement in resources)
		{
			if (!ImpactfulSkills.IngredientQuality.IsSpentAt(requirement, player.GetCurrentCraftingStation())) continue;
			int remaining = requirement.GetAmount(qualityLevel) * multiple;
			string name = requirement.m_resItem.m_itemData.m_shared.m_name;
			foreach (var box in boxes)
			{
				if (remaining <= 0) break;
				if (GetPullAmount(box.GetInventory(), name, remaining) <= 0 || !TryAcquire(box, player.transform.position)) continue;
				var from = box.GetInventory();
				int available = GetPullAmount(from, name, remaining);
				for (int i = from.m_inventory.Count - 1; i >= 0 && available > 0; i--)
				{
					var item = from.m_inventory[i];
					if (item.m_shared.m_name != name || item.m_worldLevel < Game.m_worldLevel) continue;
					int requested = Math.Min(available, item.m_stack);
					var copy = item.Clone();
					copy.m_stack = requested;
					// AddItem may merge a partial stack before returning false.
					int accepted = inventory.AddItem(copy) ? requested : requested - copy.m_stack;
					if (accepted <= 0) continue;
					from.RemoveItem(item, accepted);
					box.Save();
					remaining -= accepted;
					available -= accepted;
					moved = true;
				}
			}
		}
		if (moved && !string.IsNullOrEmpty(pulledMessage.Value))
			player.Message(MessageHud.MessageType.Center, pulledMessage.Value);
	}
}
