// Adapted from UnderHeiz-CraftFromContainers 4.1.0 for AllInOne.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace AllInOne;

internal static class CraftFromContainers
{
	public class ConnectionParams
	{
		public GameObject connection = null;

		public Vector3 stationPos;
	}

	[HarmonyPatch(typeof(FejdStartup), "Awake")]
	public static class FejdStartup_Awake_Patch
	{
		public static void Postfix(FejdStartup __instance)
		{
			if (Enabled)
			{
				CheckOdinsQOLConfig();
			}
		}
	}

	[HarmonyPatch(typeof(Container), "Awake")]
	public static class Container_Awake_Patch
	{
		public static void Postfix(Container __instance, ZNetView ___m_nview)
		{
			context.StartCoroutine(AddContainer(__instance, ___m_nview));
		}
	}

	[HarmonyPatch(typeof(Container), "OnDestroyed")]
	public static class Container_OnDestroyed_Patch
	{
		public static void Prefix(Container __instance)
		{
			containerList.Remove(__instance);
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Update")]
	public static class InventoryGui_Update_Patch
	{
		public static void Prefix(InventoryGui __instance, Animator ___m_animator)
		{
			if ((bool)Player.m_localPlayer && wasAllowed != AllowByKey() && ___m_animator.GetBool("visible"))
			{
				AccessTools.Method(typeof(InventoryGui), "UpdateCraftingPanel", (Type[])null, (Type[])null).Invoke(__instance, new object[1] { false });
			}
		}
	}

	[HarmonyPatch(typeof(Fireplace), "Interact")]
	public static class Fireplace_Interact_Patch
	{
		public static bool Prefix(Fireplace __instance, Humanoid user, bool hold, ref bool __result, ZNetView ___m_nview)
		{
			__result = true;
			bool flag = CheckKeyHeld(fillAllModKey.Value);
			Inventory inventory = user.GetInventory();
			if (!AllowByKey() || !pullFuel.Value || hold || inventory == null || (inventory.HaveItem(__instance.m_fuelItem.m_itemData.m_shared.m_name) && !flag))
			{
				return true;
			}
			if (!___m_nview.HasOwner())
			{
				___m_nview.ClaimOwnership();
			}
			if (flag && inventory.HaveItem(__instance.m_fuelItem.m_itemData.m_shared.m_name))
			{
				int num = (int)Mathf.Min(__instance.m_maxFuel - (float)Mathf.CeilToInt(___m_nview.GetZDO().GetFloat("fuel")), inventory.CountItems(__instance.m_fuelItem.m_itemData.m_shared.m_name));
				inventory.RemoveItem(__instance.m_fuelItem.m_itemData.m_shared.m_name, num);
				typeof(Inventory).GetMethod("Changed", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(inventory, new object[2] { false, false });
				for (int i = 0; i < num; i++)
				{
					___m_nview.InvokeRPC("RPC_AddFuel");
				}
				user.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$msg_fireadding", __instance.m_fuelItem.m_itemData.m_shared.m_name));
				__result = false;
			}
			if (!inventory.HaveItem(__instance.m_fuelItem.m_itemData.m_shared.m_name) && (float)Mathf.CeilToInt(___m_nview.GetZDO().GetFloat("fuel")) < __instance.m_maxFuel)
			{
				List<Container> nearbyContainers = GetNearbyContainers(__instance.transform.position);
				foreach (Container item2 in nearbyContainers)
				{
					ItemDrop.ItemData item = item2.GetInventory().GetItem(__instance.m_fuelItem.m_itemData.m_shared.m_name);
					if (item == null || !((float)Mathf.CeilToInt(___m_nview.GetZDO().GetFloat("fuel")) < __instance.m_maxFuel))
					{
						continue;
					}
					if (Enumerable.Contains(fuelDisallowTypes.Value.Split(','), item.m_dropPrefab.name))
					{
						Dbgl($"container at {item2.transform.position} has {item.m_stack} {item.m_dropPrefab.name} but it's forbidden by config");
						continue;
					}
					int pullAmount = GetPullAmount(item2.GetInventory(), __instance.m_fuelItem.m_itemData.m_shared.m_name, (!flag) ? 1 : ((int)(__instance.m_maxFuel - (float)Mathf.CeilToInt(___m_nview.GetZDO().GetFloat("fuel")))));
					if (pullAmount != 0)
					{
						Dbgl(string.Format("container at {0} has {1} {2}, taking {3}", new object[4]
						{
							item2.transform.position,
							item.m_stack,
							item.m_dropPrefab.name,
							pullAmount
						}));
						ClaimContainer(item2);
						item2.GetInventory().RemoveItem(__instance.m_fuelItem.m_itemData.m_shared.m_name, pullAmount);
						typeof(Container).GetMethod("Save", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(item2, new object[0]);
						if (__result)
						{
							user.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$msg_fireadding", __instance.m_fuelItem.m_itemData.m_shared.m_name));
						}
						for (int j = 0; j < pullAmount; j++)
						{
							___m_nview.InvokeRPC("RPC_AddFuel");
						}
						__result = false;
						if (!flag || (float)Mathf.CeilToInt(___m_nview.GetZDO().GetFloat("fuel")) >= __instance.m_maxFuel)
						{
							return false;
						}
					}
				}
			}
			return __result;
		}
	}

	[HarmonyPatch(typeof(CookingStation), "OnAddFuelSwitch")]
	public static class CookingStation_OnAddFuelSwitch_Patch
	{
		public static bool Prefix(CookingStation __instance, ref bool __result, Humanoid user, ItemDrop.ItemData item, ZNetView ___m_nview)
		{
			Dbgl("looking for fuel");
			if (!Enabled || !pullFuel.Value || !AllowByKey() || item != null || (float)__instance.GetType().GetMethod("GetFuel", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(__instance, new object[0]) > (float)(__instance.m_maxFuel - 1) || user.GetInventory().HaveItem(__instance.m_fuelItem.m_itemData.m_shared.m_name))
			{
				return true;
			}
			Dbgl("missing fuel in player inventory");
			List<Container> nearbyContainers = GetNearbyContainers(__instance.transform.position);
			foreach (Container item3 in nearbyContainers)
			{
				ItemDrop.ItemData item2 = item3.GetInventory().GetItem(__instance.m_fuelItem.m_itemData.m_shared.m_name);
				if (item2 != null && (!leaveOne.Value || item2.m_stack > 1))
				{
					if (!Enumerable.Contains(fuelDisallowTypes.Value.Split(','), item2.m_dropPrefab.name))
					{
						Dbgl($"container at {item3.transform.position} has {item2.m_stack} {item2.m_dropPrefab.name}, taking one");
						ClaimContainer(item3);
						item3.GetInventory().RemoveItem(__instance.m_fuelItem.m_itemData.m_shared.m_name, 1);
						typeof(Container).GetMethod("Save", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(item3, new object[0]);
						user.Message(MessageHud.MessageType.Center, "$msg_added " + __instance.m_fuelItem.m_itemData.m_shared.m_name);
						___m_nview.InvokeRPC("RPC_AddFuel");
						__result = true;
						return false;
					}
					Dbgl($"container at {item3.transform.position} has {item2.m_stack} {item2.m_dropPrefab.name} but it's forbidden by config");
				}
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(CookingStation), "FindCookableItem")]
	public static class CookingStation_FindCookableItem_Patch
	{
		public static void Postfix(CookingStation __instance, ref ItemDrop.ItemData __result)
		{
			Dbgl("looking for cookable");
			if (!Enabled || !pullCooking.Value || !AllowByKey() || __result != null || (__instance.m_requireFire && !(bool)typeof(CookingStation).GetMethod("IsFireLit", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(__instance, new object[0])) || (int)typeof(CookingStation).GetMethod("GetFreeSlot", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(__instance, new object[0]) == -1)
			{
				return;
			}
			Dbgl("missing cookable in player inventory");
			List<Container> nearbyContainers = GetNearbyContainers(__instance.transform.position);
			foreach (CookingStation.ItemConversion item2 in __instance.m_conversion)
			{
				foreach (Container item3 in nearbyContainers)
				{
					ItemDrop.ItemData item = item3.GetInventory().GetItem(item2.m_from.m_itemData.m_shared.m_name);
					if (item != null && (!leaveOne.Value || item.m_stack > 1))
					{
						if (!Enumerable.Contains(oreDisallowTypes.Value.Split(','), item.m_dropPrefab.name))
						{
							Dbgl($"container at {item3.transform.position} has {item.m_stack} {item.m_dropPrefab.name}, taking one");
							__result = item;
							ClaimContainer(item3);
							item3.GetInventory().RemoveItem(item2.m_from.m_itemData.m_shared.m_name, 1);
							typeof(Container).GetMethod("Save", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(item3, new object[0]);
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
		public static bool Prefix(Smelter __instance, Humanoid user, ItemDrop.ItemData item, ZNetView ___m_nview)
		{
			bool flag = CheckKeyHeld(fillAllModKey.Value);
			if (!Enabled || !pullOre.Value || (!AllowByKey() && !flag) || item != null || (int)AccessTools.Method(typeof(Smelter), "GetQueueSize", (Type[])null, (Type[])null).Invoke(__instance, Array.Empty<object>()) >= __instance.m_maxOre)
			{
				return true;
			}
			Inventory inventory = user.GetInventory();
			foreach (Smelter.ItemConversion item5 in __instance.m_conversion)
			{
				if (!(item5.m_from == null))
				{
					ItemDrop.ItemData item2 = inventory.GetItem(item5.m_from.m_itemData.m_shared.m_name);
					if (item2 != null)
					{
						return true;
					}
				}
			}
			Dictionary<string, int> dictionary = new Dictionary<string, int>();
			List<Container> nearbyContainers = GetNearbyContainers(__instance.transform.position);
			foreach (Smelter.ItemConversion item6 in __instance.m_conversion)
			{
				if ((int)AccessTools.Method(typeof(Smelter), "GetQueueSize", (Type[])null, (Type[])null).Invoke(__instance, Array.Empty<object>()) >= __instance.m_maxOre || (dictionary.Any() && !flag))
				{
					break;
				}
				string name = item6.m_from.m_itemData.m_shared.m_name;
				if (flag && inventory.HaveItem(name))
				{
					ItemDrop.ItemData item3 = inventory.GetItem(name);
					if (Enumerable.Contains(oreDisallowTypes.Value.Split(','), item3.m_dropPrefab.name))
					{
						Dbgl($"player has {item3.m_stack} {item3.m_dropPrefab.name} but it's forbidden by config");
						continue;
					}
					int num = ((!flag) ? 1 : Mathf.Min(__instance.m_maxOre - (int)AccessTools.Method(typeof(Smelter), "GetQueueSize", (Type[])null, (Type[])null).Invoke(__instance, Array.Empty<object>()), inventory.CountItems(name)));
					if (!dictionary.ContainsKey(name))
					{
						dictionary[name] = 0;
					}
					dictionary[name] += num;
					inventory.RemoveItem(item6.m_from.m_itemData.m_shared.m_name, num);
					for (int i = 0; i < num; i++)
					{
						___m_nview.InvokeRPC("RPC_AddOre", item3.m_dropPrefab.name, item3.m_cheated);
					}
					user.Message(MessageHud.MessageType.TopLeft, $"$msg_added {num} {name}");
					if ((int)AccessTools.Method(typeof(Smelter), "GetQueueSize", (Type[])null, (Type[])null).Invoke(__instance, Array.Empty<object>()) >= __instance.m_maxOre)
					{
						break;
					}
				}
				foreach (Container item7 in nearbyContainers)
				{
					ItemDrop.ItemData item4 = item7.GetInventory().GetItem(name);
					if (item4 == null)
					{
						continue;
					}
					if (Enumerable.Contains(oreDisallowTypes.Value.Split(','), item4.m_dropPrefab.name))
					{
						Dbgl($"container at {item7.transform.position} has {item4.m_stack} {item4.m_dropPrefab.name} but it's forbidden by config");
						continue;
					}
					int pullAmount = GetPullAmount(item7.GetInventory(), name, (!flag) ? 1 : (__instance.m_maxOre - (int)AccessTools.Method(typeof(Smelter), "GetQueueSize", (Type[])null, (Type[])null).Invoke(__instance, Array.Empty<object>())));
					if (pullAmount != 0)
					{
						if (!dictionary.ContainsKey(name))
						{
							dictionary[name] = 0;
						}
						dictionary[name] += pullAmount;
						Dbgl(string.Format("container at {0} has {1} {2}, taking {3}", new object[4]
						{
							item7.transform.position,
							item4.m_stack,
							item4.m_dropPrefab.name,
							pullAmount
						}));
						ClaimContainer(item7);
						item7.GetInventory().RemoveItem(name, pullAmount);
						typeof(Container).GetMethod("Save", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(item7, new object[0]);
						for (int j = 0; j < pullAmount; j++)
						{
							___m_nview.InvokeRPC("RPC_AddOre", item4.m_dropPrefab.name, item4.m_cheated);
						}
						user.Message(MessageHud.MessageType.TopLeft, $"$msg_added {pullAmount} {name}");
						if ((int)AccessTools.Method(typeof(Smelter), "GetQueueSize", (Type[])null, (Type[])null).Invoke(__instance, Array.Empty<object>()) >= __instance.m_maxOre || !flag)
						{
							break;
						}
					}
				}
			}
			if (!dictionary.Any())
			{
				user.Message(MessageHud.MessageType.Center, "$msg_noprocessableitems");
			}
			else
			{
				List<string> list = new List<string>();
				foreach (KeyValuePair<string, int> item8 in dictionary)
				{
					list.Add($"$msg_added {item8.Value} {item8.Key}");
				}
				user.Message(MessageHud.MessageType.Center, string.Join("\n", list));
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(Smelter), "OnAddFuel")]
	public static class Smelter_OnAddFuel_Patch
	{
		public static bool Prefix(Smelter __instance, ref bool __result, ZNetView ___m_nview, Humanoid user, ItemDrop.ItemData item)
		{
			bool flag = CheckKeyHeld(fillAllModKey.Value);
			Inventory inventory = user.GetInventory();
			if (!Enabled || !pullFuel.Value || (!AllowByKey() && !flag) || item != null || inventory == null || (inventory.HaveItem(__instance.m_fuelItem.m_itemData.m_shared.m_name) && !flag))
			{
				return true;
			}
			__result = true;
			int num = 0;
			if ((float)typeof(Smelter).GetMethod("GetFuel", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(__instance, new object[0]) > (float)(__instance.m_maxFuel - 1))
			{
				user.Message(MessageHud.MessageType.Center, "$msg_itsfull");
				__result = false;
				return false;
			}
			if (flag && inventory.HaveItem(__instance.m_fuelItem.m_itemData.m_shared.m_name))
			{
				int num2 = (int)Mathf.Min((float)__instance.m_maxFuel - (float)typeof(Smelter).GetMethod("GetFuel", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(__instance, new object[0]), inventory.CountItems(__instance.m_fuelItem.m_itemData.m_shared.m_name));
				inventory.RemoveItem(__instance.m_fuelItem.m_itemData.m_shared.m_name, num2);
				for (int i = 0; i < num2; i++)
				{
					___m_nview.InvokeRPC("RPC_AddFuel");
				}
				num += num2;
				user.Message(MessageHud.MessageType.TopLeft, Localization.instance.Localize("$msg_fireadding", __instance.m_fuelItem.m_itemData.m_shared.m_name));
				__result = false;
			}
			List<Container> nearbyContainers = GetNearbyContainers(__instance.transform.position);
			foreach (Container item3 in nearbyContainers)
			{
				ItemDrop.ItemData item2 = item3.GetInventory().GetItem(__instance.m_fuelItem.m_itemData.m_shared.m_name);
				if (item2 == null)
				{
					continue;
				}
				if (Enumerable.Contains(fuelDisallowTypes.Value.Split(','), item2.m_dropPrefab.name))
				{
					Dbgl($"container at {item3.transform.position} has {item2.m_stack} {item2.m_dropPrefab.name} but it's forbidden by config");
					continue;
				}
				int pullAmount = GetPullAmount(item3.GetInventory(), __instance.m_fuelItem.m_itemData.m_shared.m_name, (!flag) ? 1 : ((int)((float)__instance.m_maxFuel - (float)typeof(Smelter).GetMethod("GetFuel", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(__instance, new object[0]))));
				if (pullAmount != 0)
				{
					Dbgl(string.Format("container at {0} has {1} {2}, taking {3}", new object[4]
					{
						item3.transform.position,
						item2.m_stack,
						item2.m_dropPrefab.name,
						pullAmount
					}));
					ClaimContainer(item3);
					item3.GetInventory().RemoveItem(__instance.m_fuelItem.m_itemData.m_shared.m_name, pullAmount);
					typeof(Container).GetMethod("Save", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(item3, new object[0]);
					typeof(Inventory).GetMethod("Changed", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(item3.GetInventory(), new object[2] { false, false });
					for (int j = 0; j < pullAmount; j++)
					{
						___m_nview.InvokeRPC("RPC_AddFuel");
					}
					num += pullAmount;
					user.Message(MessageHud.MessageType.TopLeft, "$msg_added " + __instance.m_fuelItem.m_itemData.m_shared.m_name);
					__result = false;
					if (!flag || Mathf.CeilToInt(___m_nview.GetZDO().GetFloat("fuel")) >= __instance.m_maxFuel)
					{
						return false;
					}
				}
			}
			if (num == 0)
			{
				user.Message(MessageHud.MessageType.Center, "$msg_noprocessableitems");
			}
			else
			{
				user.Message(MessageHud.MessageType.Center, $"$msg_added {num} {__instance.m_fuelItem.m_itemData.m_shared.m_name}");
			}
			return __result;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "SetupRequirement")]
	public static class InventoryGui_SetupRequirement_Patch
	{
		public static void Postfix(InventoryGui __instance, Transform elementRoot, Piece.Requirement req, Player player, bool craft, int quality, int craftMultiplier)
		{
			if (!Enabled || !AllowByKey() || !(req.m_resItem != null))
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
			if (num < num2)
			{
				foreach (Container nearbyContainer in GetNearbyContainers(Player.m_localPlayer.transform.position))
				{
					num += nearbyContainer.GetInventory().CountItems(req.m_resItem.m_itemData.m_shared.m_name);
				}
				if (num >= num2)
				{
					component.color = ((Mathf.Sin(Time.time * 10f) > 0f) ? flashColor.Value : unFlashColor.Value);
				}
			}
			if (resourceString.Value.Trim().Length > 0)
			{
				component.text = string.Format(resourceString.Value, num, num2);
			}
			else
			{
				component.text = num2.ToString();
			}
		}
	}

	public static class InventoryGui_UpdateRecipeList_Patch
	{
		public static void Postfix(InventoryGui __instance, List<GameObject> ___m_recipeList)
		{
			if (!Enabled || !AllowByKey() || ___m_recipeList.Count == 0)
			{
				return;
			}
			foreach (GameObject ___m_recipe in ___m_recipeList)
			{
			}
		}
	}

	[HarmonyPatch(typeof(Player), "HaveRequirementItems")]
	public static class HaveRequirementItems_Patch
	{
		public static void Postfix(Player __instance, ref bool __result, Recipe piece, bool discover, int qualityLevel, HashSet<string> ___m_knownMaterial, int amount)
		{
			if ((!Enabled | __result) || discover || !AllowByKey())
			{
				return;
			}
			int num = (leaveOne.Value ? 1 : 0);
			List<Container> nearbyContainers = GetNearbyContainers(__instance.transform.position);
			CraftingStation currentCraftingStation = __instance.GetCurrentCraftingStation();
			Piece.Requirement[] resources = piece.m_resources;
			foreach (Piece.Requirement requirement in resources)
			{
				if ((currentCraftingStation != null && currentCraftingStation.m_upgrader != requirement.m_upgraderResource) || (currentCraftingStation == null && requirement.m_upgraderResource) || !requirement.m_resItem)
				{
					continue;
				}
				int num2 = requirement.GetAmount(qualityLevel) * amount;
				int num3 = __instance.GetInventory().CountItems(requirement.m_resItem.m_itemData.m_shared.m_name);
				if (num3 >= num2)
				{
					continue;
				}
				foreach (Container item in nearbyContainers)
				{
					num3 += Math.Max(0, item.GetInventory().CountItems(requirement.m_resItem.m_itemData.m_shared.m_name) - num);
				}
				if (num3 < num2)
				{
					return;
				}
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
			if ((!Enabled | __result) || skip || (object)__instance == null || !(__instance.transform?.position).HasValue || !AllowByKey())
			{
				return;
			}
			if ((bool)piece.m_craftingStation)
			{
				if (mode == Player.RequirementMode.IsKnown || mode == Player.RequirementMode.CanAlmostBuild)
				{
					if (!___m_knownStations.ContainsKey(piece.m_craftingStation.m_name))
					{
						return;
					}
				}
				else if (!CraftingStation.HaveBuildStationInRange(piece.m_craftingStation.m_name, __instance.transform.position))
				{
					return;
				}
			}
			if (piece.m_dlc.Length > 0 && !DLCMan.instance.IsDLCInstalled(piece.m_dlc))
			{
				return;
			}
			List<Container> nearbyContainers = GetNearbyContainers(__instance.transform.position);
			int num = (leaveOne.Value ? 1 : 0);
			Piece.Requirement[] resources = piece.m_resources;
			foreach (Piece.Requirement requirement in resources)
			{
				if (!requirement.m_resItem || requirement.m_amount <= 0)
				{
					continue;
				}
				switch (mode)
				{
				case Player.RequirementMode.IsKnown:
					if (!___m_knownMaterial.Contains(requirement.m_resItem.m_itemData.m_shared.m_name))
					{
						return;
					}
					break;
				case Player.RequirementMode.CanAlmostBuild:
				{
					if (__instance.GetInventory().HaveItem(requirement.m_resItem.m_itemData.m_shared.m_name))
					{
						break;
					}
					bool flag = false;
					foreach (Container item in nearbyContainers)
					{
						if (item.GetInventory().HaveItem(requirement.m_resItem.m_itemData.m_shared.m_name))
						{
							flag = true;
							break;
						}
					}
					if (!flag)
					{
						return;
					}
					break;
				}
				case Player.RequirementMode.CanBuild:
				{
					if (__instance.GetInventory().CountItems(requirement.m_resItem.m_itemData.m_shared.m_name) >= requirement.m_amount)
					{
						break;
					}
					int num2 = __instance.GetInventory().CountItems(requirement.m_resItem.m_itemData.m_shared.m_name);
					foreach (Container item2 in nearbyContainers)
					{
						try
						{
							num2 += Math.Max(0, item2.GetInventory().CountItems(requirement.m_resItem.m_itemData.m_shared.m_name) - num);
							if (num2 >= requirement.m_amount)
							{
								break;
							}
						}
						catch
						{
						}
					}
					if (num2 < requirement.m_amount)
					{
						return;
					}
					break;
				}
				}
			}
			__result = true;
		}
	}

	[HarmonyPatch(typeof(Player), "ConsumeResources")]
	public static class ConsumeResources_Patch
	{
		public static bool Prefix(Player __instance, Piece.Requirement[] requirements, int qualityLevel, int itemQuality, int multiplier)
		{
			if (!Enabled || !AllowByKey() || (object)__instance.transform == null)
			{
				return true;
			}
			Inventory inventory = __instance.GetInventory();
			CraftingStation currentCraftingStation = __instance.GetCurrentCraftingStation();
			List<Container> nearbyContainers = GetNearbyContainers(__instance.transform.position);
			foreach (Piece.Requirement requirement in requirements)
			{
				if (!requirement.m_resItem)
				{
					continue;
				}
				if (requirement.m_upgraderResource && (currentCraftingStation == null || !currentCraftingStation.m_upgrader))
				{
					Dbgl("skipping upgrader resource " + requirement.m_resItem.m_itemData.m_shared.m_name);
					continue;
				}
				int num = requirement.GetAmount(qualityLevel) * multiplier;
				if (num <= 0)
				{
					continue;
				}
				string name = requirement.m_resItem.m_itemData.m_shared.m_name;
				int num2 = inventory.CountItems(name);
				Dbgl($"have {num2}/{num} {name} in player inventory");
				inventory.RemoveItem(name, Math.Min(num2, num), itemQuality);
				if (num2 >= num)
				{
					continue;
				}
				foreach (Container item2 in nearbyContainers)
				{
					Inventory inventory2 = item2?.GetInventory();
					if (inventory2 == null || (object)item2.transform == null)
					{
						continue;
					}
					int num3 = Mathf.Min(inventory2.CountItems(name), num - num2);
					Dbgl($"Container at {item2.transform.position} has {inventory2.CountItems(name)}");
					for (int j = 0; j < inventory2.GetAllItems().Count; j++)
					{
						ItemDrop.ItemData item = inventory2.GetItem(j);
						if (!(item?.m_shared?.m_name == name))
						{
							continue;
						}
						Dbgl($"Container has a total items count of {inventory2.GetAllItems().Count}");
						Dbgl($"Got stack of {item.m_stack} {name}");
						int num4 = Mathf.Min(item.m_stack, num - num2);
						if (num4 == item.m_stack)
						{
							if (leaveOne.Value && inventory2.CountItems(name) == item.m_stack)
							{
								num4--;
								item.m_stack -= num4;
							}
							else
							{
								inventory2.RemoveItem(j);
								j--;
							}
						}
						else
						{
							item.m_stack -= num4;
						}
						num2 += num4;
						Dbgl($"total amount is now {num2}/{num} {name}");
						if (num2 >= num)
						{
							Dbgl("Got enough, breaking");
							break;
						}
					}
					Dbgl("Saving container");
					typeof(Container).GetMethod("Save", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(item2, new object[0]);
					Dbgl("Setting inventory changed");
					typeof(Inventory).GetMethod("Changed", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(inventory2, new object[2] { false, false });
					if (num2 < num)
					{
						continue;
					}
					Dbgl("consumed enough " + name);
					break;
				}
			}
			return false;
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
			FieldInfo field = typeof(Player).GetField("m_placementGhost", BindingFlags.Instance | BindingFlags.NonPublic);
			GameObject gameObject = ((field != null) ? ((GameObject)field.GetValue(__instance)) : null);
			if (gameObject == null)
			{
				return;
			}
			Container component = gameObject.GetComponent<Container>();
			if (component == null)
			{
				return;
			}
			FieldInfo field2 = typeof(CraftingStation).GetField("m_allStations", BindingFlags.Static | BindingFlags.NonPublic);
			List<CraftingStation> list = ((field2 != null) ? ((List<CraftingStation>)field2.GetValue(null)) : null);
			if (connectionVfxPrefab == null)
			{
				GameObject[] array = Resources.FindObjectsOfTypeAll(typeof(GameObject)) as GameObject[];
				foreach (GameObject gameObject2 in array)
				{
					if (gameObject2.name == "vfx_ExtensionConnection")
					{
						connectionVfxPrefab = gameObject2;
						break;
					}
				}
			}
			if (connectionVfxPrefab == null || list == null)
			{
				return;
			}
			bool flag = false;
			foreach (CraftingStation item in list)
			{
				int num = ConnectionExists(item);
				bool flag2 = num != -1;
				if (Vector3.Distance(item.transform.position, gameObject.transform.position) < maxRange.Value)
				{
					flag = true;
					Vector3 connectionEffectPoint = item.GetConnectionEffectPoint();
					Vector3 vector = gameObject.transform.position + Vector3.up * ghostConnectionStartOffset.Value;
					ConnectionParams connectionParams = null;
					if (!flag2)
					{
						connectionParams = new ConnectionParams();
						connectionParams.stationPos = item.GetConnectionEffectPoint();
						connectionParams.connection = UnityEngine.Object.Instantiate(connectionVfxPrefab, connectionEffectPoint, Quaternion.identity);
					}
					else
					{
						connectionParams = containerConnections[num];
					}
					if (connectionParams.connection != null)
					{
						Vector3 vector2 = vector - connectionEffectPoint;
						Quaternion rotation = Quaternion.LookRotation(vector2.normalized);
						connectionParams.connection.transform.position = connectionEffectPoint;
						connectionParams.connection.transform.rotation = rotation;
						connectionParams.connection.transform.localScale = new Vector3(1f, 1f, vector2.magnitude);
					}
					if (!flag2)
					{
						containerConnections.Add(connectionParams);
					}
				}
				else if (flag2)
				{
					UnityEngine.Object.Destroy(containerConnections[num].connection);
					containerConnections.RemoveAt(num);
				}
			}
			if (flag && context != null)
			{
				context.CancelInvoke("StopConnectionEffects");
				context.Invoke("StopConnectionEffects", ghostConnectionRemovalDelay.Value);
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnCraftPressed")]
	public static class DoCrafting_Patch
	{
		public static bool Prefix(InventoryGui __instance, KeyValuePair<Recipe, ItemDrop.ItemData> ___m_selectedRecipe, ItemDrop.ItemData ___m_craftUpgradeItem, bool ___m_multiCrafting, int ___m_multiCraftAmount)
		{
			if (!Enabled || !AllowByKey() || !CheckKeyHeld(pullItemsKey.Value) || ___m_selectedRecipe.Key == null)
			{
				return true;
			}
			int num = ((___m_craftUpgradeItem == null) ? 1 : (___m_craftUpgradeItem.m_quality + 1));
			if (num > ___m_selectedRecipe.Key.m_item.m_itemData.m_shared.m_maxQuality)
			{
				return true;
			}
			Dbgl("pulling resources to player inventory for crafting item " + ___m_selectedRecipe.Key.m_item.m_itemData.m_shared.m_name);
			int multiple = ((!___m_multiCrafting) ? 1 : ___m_multiCraftAmount);
			PullResources(Player.m_localPlayer, ___m_selectedRecipe.Key.m_resources, num, multiple);
			return false;
		}
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacement")]
	public static class UpdatePlacement_Patch
	{
		public static bool Prefix(Player __instance, bool takeInput, float dt, PieceTable ___m_buildPieces, GameObject ___m_placementGhost)
		{
			if (!Enabled || !AllowByKey() || !CheckKeyHeld(pullItemsKey.Value) || !__instance.InPlaceMode() || !takeInput || Hud.IsPieceSelectionVisible())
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
					if (___m_placementGhost != null && (int)typeof(Player).GetField("m_placementStatus", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(__instance) == 0)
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

	public static class HaveRequirements_Patch2_broken
	{
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
		{
			//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d7: Expected O, but got Unknown
			//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fa: Expected O, but got Unknown
			//IL_0102: Unknown result type (might be due to invalid IL or missing references)
			//IL_010c: Expected O, but got Unknown
			//IL_0114: Unknown result type (might be due to invalid IL or missing references)
			//IL_011e: Expected O, but got Unknown
			//IL_0139: Unknown result type (might be due to invalid IL or missing references)
			//IL_0143: Expected O, but got Unknown
			//IL_014b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0155: Expected O, but got Unknown
			//IL_0170: Unknown result type (might be due to invalid IL or missing references)
			//IL_017a: Expected O, but got Unknown
			//IL_0197: Unknown result type (might be due to invalid IL or missing references)
			//IL_01a1: Expected O, but got Unknown
			//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
			//IL_01b3: Expected O, but got Unknown
			List<CodeInstruction> list = new List<CodeInstruction>(instructions);
			for (int i = 0; i < list.Count; i++)
			{
				CodeInstruction val = list[i];
				if (!(val.opcode == OpCodes.Callvirt))
				{
					continue;
				}
				string text = ((object)val).ToString();
				if (!text.Contains("IsDLCInstalled"))
				{
					continue;
				}
				int num = -1;
				for (int j = i + 1; j < i + 5; j++)
				{
					if (list[j].opcode == OpCodes.Ret)
					{
						num = j;
						break;
					}
				}
				if (num != -1)
				{
					int num2 = num + 1;
					List<Label> labels = list[num2].labels;
					list.RemoveRange(num2, list.Count - num2);
					CodeInstruction val2 = new CodeInstruction(OpCodes.Ldarg_0, (object)null);
					val2.labels = labels;
					list.Add(val2);
					list.Add(new CodeInstruction(OpCodes.Ldarg_1, (object)null));
					list.Add(new CodeInstruction(OpCodes.Ldarg_2, (object)null));
					list.Add(new CodeInstruction(OpCodes.Ldarg_0, (object)null));
					list.Add(new CodeInstruction(OpCodes.Ldfld, (object)AccessTools.Field(typeof(Humanoid), "m_inventory")));
					list.Add(new CodeInstruction(OpCodes.Ldarg_0, (object)null));
					list.Add(new CodeInstruction(OpCodes.Ldfld, (object)AccessTools.Field(typeof(Player), "m_knownMaterial")));
					list.Add(new CodeInstruction(OpCodes.Call, (object)AccessTools.Method(typeof(CraftFromContainers), "HaveRequiredItemCount", (Type[])null, (Type[])null)));
					list.Add(new CodeInstruction(OpCodes.Ret, (object)null));
					break;
				}
				Dbgl(">>> FAILED to find targeted code for HaveRequirements transpiler patch!!! Mod will not work!");
			}
			return list;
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

	public static List<ConnectionParams> containerConnections = new List<ConnectionParams>();

	public static GameObject connectionVfxPrefab = null;

	public static ConfigEntry<bool> showGhostConnections;

	public static ConfigEntry<float> ghostConnectionStartOffset;

	public static ConfigEntry<float> ghostConnectionRemovalDelay;

	public static ConfigEntry<float> maxRange;

	public static ConfigEntry<Color> flashColor;

	public static ConfigEntry<Color> unFlashColor;

	public static ConfigEntry<string> resourceString;

	public static ConfigEntry<string> pulledMessage;

	public static ConfigEntry<string> fuelDisallowTypes;

	public static ConfigEntry<string> oreDisallowTypes;

	public static ConfigEntry<bool> leaveOne;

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

	public static List<Container> containerList = new List<Container>();

	public static bool odinsQolInstalled;

	public static float itemStackSizeMultiplier;

	public static float itemWeightReduction;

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

		maxRange = AllInOnePlugin.CraftRange;
		resourceString = Settings.Bind("Containers - General", "ResourceCostString", "{0}/{1}", Loc.T("CraftFromContainers.Resource_Cost_String"), Loc.T("config.CraftFromContainers.ResourceCostString.help"));
		flashColor = Settings.Bind("Containers - General", "FlashColor", Color.yellow, Loc.T("CraftFromContainers.Flash_Color"), Loc.T("config.CraftFromContainers.FlashColor.help"));
		unFlashColor = Settings.Bind("Containers - General", "UnFlashColor", Color.white, Loc.T("CraftFromContainers.Un_Flash_Color"), Loc.T("config.CraftFromContainers.UnFlashColor.help"));
		pulledMessage = Settings.Bind("Containers - General", "PulledMessage", Loc.T("CraftFromContainers.Pulled_items_to_inventory"), Loc.T("CraftFromContainers.Pulled_Message"), Loc.T("config.CraftFromContainers.PulledMessage.help"));
		fuelDisallowTypes = Settings.Bind("Containers - General", "FuelDisallowTypes", "RoundLog,FineWood", Loc.T("CraftFromContainers.Fuel_Disallow_Types"), Loc.T("config.CraftFromContainers.FuelDisallowTypes.help"));
		oreDisallowTypes = Settings.Bind("Containers - General", "OreDisallowTypes", "RoundLog,FineWood", Loc.T("CraftFromContainers.Ore_Disallow_Types"), Loc.T("config.CraftFromContainers.OreDisallowTypes.help"));
		leaveOne = Settings.Bind("Containers - General", "LeaveOne", false, Loc.T("CraftFromContainers.Leave_One"), Loc.T("config.CraftFromContainers.LeaveOne.help"));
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
		StopConnectionEffects();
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

	public static List<Container> GetNearbyContainers(Vector3 center)
	{
		List<Container> list = new List<Container>();
		if (!Settings.Ready || Player.m_localPlayer == null)
		{
			return list;
		}
		MethodInfo methodInfo = AccessTools.Method(typeof(Container), "CheckAccess", (Type[])null, (Type[])null);
		foreach (Container container in containerList)
		{
			if (container != null && container.transform != null && (maxRange.Value <= 0f || Vector3.Distance(center, container.transform.position) < maxRange.Value) && AllowContainerType(container) && (bool)methodInfo.Invoke(container, new object[1] { Player.m_localPlayer.GetPlayerID() }) && !container.IsInUse() && container.GetComponentInParent<Piece>() != null && container.GetInventory() != null && (!container.m_checkGuardStone || PrivateArea.CheckAccess(container.transform.position, 0f, flash: false)))
			{
				// Count and consume from the same set of writable containers. An occupied
				// shared chest remains under the current owner's control.
				if (MultiUser.ChestModule.Enabled && MultiUser.ChestModule.Shareable(container) &&
					!container.IsOwner() && !ChestHandoff.Acquire(container)) continue;
				list.Add(container);
			}
		}
		if (pullByDistance.Value)
		{
			list.Sort((Container a, Container b) => Vector3.Distance(center, a.transform.position).CompareTo(Vector3.Distance(center, b.transform.position)));
		}
		return list;
	}

	public static bool AllowContainerType(Container __instance)
	{
		Ship ship = __instance.gameObject.transform.parent?.GetComponent<Ship>();
		return (!ignoreShipContainers.Value || (object)ship == null) && (!ignoreWagonContainers.Value || (object)__instance.m_wagon == null) && (!ignoreWoodChests.Value || !__instance.name.StartsWith("piece_chest_wood(")) && (!ignorePrivateChests.Value || !__instance.name.StartsWith("piece_chest_private(")) && (!ignoreBlackMetalChests.Value || !__instance.name.StartsWith("piece_chest_blackmetal(")) && (!ignoreReinforcedChests.Value || !__instance.name.StartsWith("piece_chest("));
	}

	public static int GetPullAmount(Inventory inventory, string name, int wanted)
	{
		int b = inventory.CountItems(name) - (leaveOne.Value ? 1 : 0);
		return Mathf.Max(0, Mathf.Min(wanted, b));
	}

	public static void ClaimContainer(Container container)
	{
		ZNetView zNetView = (ZNetView)AccessTools.Field(typeof(Container), "m_nview").GetValue(container);
		if (zNetView != null && zNetView.IsValid() && !zNetView.IsOwner() && !MultiUser.ChestModule.Enabled)
		{
			zNetView.ClaimOwnership();
		}
	}

	public static IEnumerator AddContainer(Container container, ZNetView nview)
	{
		yield return null;
		try
		{
			if (container.GetInventory() != null && nview?.GetZDO() != null && (container.name.StartsWith("piece_") || container.name.StartsWith("Container") || nview.GetZDO().GetLong("creator".GetStableHashCode(), 0L) != 0))
			{
				Dbgl("Adding " + container.name);
				containerList.Add(container);
			}
		}
		catch
		{
		}
	}

	public static int ConnectionExists(CraftingStation station)
	{
		foreach (ConnectionParams containerConnection in containerConnections)
		{
			if (Vector3.Distance(containerConnection.stationPos, station.GetConnectionEffectPoint()) < 0.1f)
			{
				return containerConnections.IndexOf(containerConnection);
			}
		}
		return -1;
	}

	internal static void StopConnectionEffects()
	{
		if (containerConnections.Count > 0)
		{
			foreach (ConnectionParams containerConnection in containerConnections)
			{
				UnityEngine.Object.Destroy(containerConnection.connection);
			}
		}
		containerConnections.Clear();
	}

	public static void PullResources(Player player, Piece.Requirement[] resources, int qualityLevel, int multiple)
	{
		Inventory inventory = Player.m_localPlayer.GetInventory();
		List<Container> nearbyContainers = GetNearbyContainers(Player.m_localPlayer.transform.position);
		foreach (Piece.Requirement requirement in resources)
		{
			if ((bool)requirement.m_resItem)
			{
				if (requirement.m_upgraderResource && (Player.m_localPlayer.GetCurrentCraftingStation() == null || !Player.m_localPlayer.GetCurrentCraftingStation().m_upgrader))
				{
					Dbgl("skipping upgrader resource " + requirement.m_resItem.m_itemData.m_shared.m_name);
					continue;
				}
				int num = requirement.GetAmount(qualityLevel) * multiple;
				if (num <= 0)
				{
					continue;
				}
				string text = requirement.m_resItem.m_itemData.m_shared.m_name;
				int num2 = 0;
				foreach (Container item2 in nearbyContainers)
				{
					Inventory inventory2 = item2.GetInventory();
					int num3 = Mathf.Min(inventory2.CountItems(text), num - num2);
					Dbgl($"Container at {item2.transform.position} has {inventory2.CountItems(text)}");
					if (num3 == 0)
					{
						continue;
					}
					for (int j = 0; j < inventory2.GetAllItems().Count; j++)
					{
						ItemDrop.ItemData item = inventory2.GetItem(j);
						if (!(item.m_shared.m_name == text))
						{
							continue;
						}
						Dbgl($"Got stack of {item.m_stack} {text}");
						int num4 = Mathf.Min(item.m_stack, num - num2);
						if (!inventory.HaveEmptySlot())
						{
							num4 = Math.Min(Traverse.Create((object)inventory).Method("FindFreeStackSpace", new object[1] { item.m_shared.m_name }).GetValue<int>(), num4);
						}
						Dbgl($"Sending {num4} {text} to player");
						ItemDrop.ItemData itemData = item.Clone();
						itemData.m_stack = num4;
						if (odinsQolInstalled)
						{
							if (itemStackSizeMultiplier > 0f)
							{
								itemData.m_shared.m_weight = ApplyModifierValue(itemData.m_shared.m_weight, itemWeightReduction);
								if (itemData.m_shared.m_maxStackSize > 1 && itemStackSizeMultiplier >= 1f)
								{
									itemData.m_shared.m_maxStackSize = (int)ApplyModifierValue(requirement.m_resItem.m_itemData.m_shared.m_maxStackSize, itemStackSizeMultiplier);
								}
							}
						}
						else
						{
							itemData.m_shared.m_maxStackSize = requirement.m_resItem.m_itemData.m_shared.m_maxStackSize;
						}
						inventory.AddItem(itemData);
						if (num4 == item.m_stack)
						{
							if (leaveOne.Value && inventory2.CountItems(text) == item.m_stack)
							{
								num4--;
								item.m_stack -= num4;
							}
							else
							{
								inventory2.RemoveItem(j);
								j--;
							}
						}
						else
						{
							item.m_stack -= num4;
						}
						num2 += num4;
						Dbgl($"total amount is now {num2}/{num} {text}");
						if (num2 >= num)
						{
							break;
						}
					}
					item2.GetType().GetMethod("Save", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(item2, new object[0]);
					inventory2.GetType().GetMethod("Changed", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(inventory2, new object[2] { false, false });
					if (num2 < num)
					{
						continue;
					}
					Dbgl("pulled enough " + text);
					break;
				}
			}
			string value = pulledMessage.Value;
			if (value != null && value.Length > 0)
			{
				player.Message(MessageHud.MessageType.Center, pulledMessage.Value);
			}
		}
	}

	public static bool HaveRequiredItemCount(Player player, Piece piece, Player.RequirementMode mode, Inventory inventory, HashSet<string> knownMaterial)
	{
		List<Container> nearbyContainers = GetNearbyContainers(player.transform.position);
		Piece.Requirement[] resources = piece.m_resources;
		foreach (Piece.Requirement requirement in resources)
		{
			if (!requirement.m_resItem || requirement.m_amount <= 0)
			{
				continue;
			}
			switch (mode)
			{
			case Player.RequirementMode.CanBuild:
			{
				int num = inventory.CountItems(requirement.m_resItem.m_itemData.m_shared.m_name);
				int num2 = num;
				if (num2 >= requirement.m_amount)
				{
					break;
				}
				bool flag2 = false;
				foreach (Container item in nearbyContainers)
				{
					try
					{
						num2 += item.GetInventory().CountItems(requirement.m_resItem.m_itemData.m_shared.m_name);
						if (num2 >= requirement.m_amount)
						{
							flag2 = true;
							break;
						}
					}
					catch
					{
					}
				}
				if (!flag2)
				{
					return false;
				}
				break;
			}
			case Player.RequirementMode.IsKnown:
				if (!knownMaterial.Contains(requirement.m_resItem.m_itemData.m_shared.m_name))
				{
					return false;
				}
				break;
			case Player.RequirementMode.CanAlmostBuild:
			{
				if (inventory.HaveItem(requirement.m_resItem.m_itemData.m_shared.m_name))
				{
					break;
				}
				bool flag = false;
				foreach (Container item2 in nearbyContainers)
				{
					if (item2.GetInventory().HaveItem(requirement.m_resItem.m_itemData.m_shared.m_name))
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					return false;
				}
				break;
			}
			}
		}
		return true;
	}

	public static void CheckOdinsQOLConfig()
	{
		itemStackSizeMultiplier = 0f;
		itemWeightReduction = 0f;
		Dictionary<string, PluginInfo> pluginInfos = Chainloader.PluginInfos;
		foreach (PluginInfo value in pluginInfos.Values)
		{
			if (!(value?.Metadata.GUID == "com.odinplusqol.mod"))
			{
				continue;
			}
			odinsQolInstalled = Enabled;
			UnityEngine.Debug.Log("Found OdinPlusQoL");
			foreach (ConfigDefinition key in value.Instance.Config.Keys)
			{
				if (key.Key == "Item Stack Increase")
				{
					itemStackSizeMultiplier = (float)value.Instance.Config[key].BoxedValue;
				}
				if (key.Key == "Item Weight Increase")
				{
					itemWeightReduction = (float)value.Instance.Config[key].BoxedValue;
				}
			}
		}
	}

	public static float ApplyModifierValue(float targetValue, float value)
	{
		if (value <= -100f)
		{
			value = -100f;
		}
		if (value >= 0f)
		{
			return targetValue + targetValue / 100f * value;
		}
		return targetValue - targetValue / 100f * (value * -1f);
	}
}
public class DrawerInfo
{
}
