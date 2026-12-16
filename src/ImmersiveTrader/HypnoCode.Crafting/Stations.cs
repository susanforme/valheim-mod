using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Crafting;

internal static class Stations
{
	[HarmonyPatch(typeof(Player), "AddKnownRecipe", new Type[] { typeof(Recipe) })]
	internal static class SilentKnownPatch
	{
		private static bool Prefix(Player __instance, Recipe recipe)
		{
			if (recipe == null || recipe.m_item == null || (!KnownAlways.Contains(recipe) && !SilentRecipes.Contains(recipe)) || KnownRecipes == null)
			{
				return true;
			}
			if (!(KnownRecipes.GetValue(__instance) is HashSet<string> hashSet))
			{
				return true;
			}
			hashSet.Add(recipe.m_item.m_itemData.m_shared.m_name);
			return false;
		}
	}

	[HarmonyPatch(typeof(Piece.Requirement), "GetAmount")]
	internal static class RequirementPatch
	{
		private static bool Prefix(Piece.Requirement __instance, int qualityLevel, ref int __result)
		{
			if (ByQuality.Count == 0 || !ByQuality.TryGetValue(__instance, out var value))
			{
				return true;
			}
			__result = value[Mathf.Clamp(qualityLevel, 1, value.Length) - 1];
			return false;
		}
	}

	[HarmonyPatch(typeof(CraftingStation), "GetLevel")]
	internal static class LevelPatch
	{
		private static void Postfix(CraftingStation __instance, ref int __result)
		{
			if (!Defs.TryGetValue(__instance.m_name, out var value))
			{
				return;
			}
			if (value.LevelOf != null)
			{
				try
				{
					__result = Math.Max(1, value.LevelOf(__instance));
					return;
				}
				catch (Exception)
				{
					return;
				}
			}
			if (value.Level > __result)
			{
				__result = value.Level;
			}
		}
	}

	[HarmonyPatch(typeof(ObjectDB), "Awake")]
	internal static class ObjectDbAwakePatch
	{
		[HarmonyPriority(0)]
		private static void Postfix(ObjectDB __instance)
		{
			try
			{
				Rebuild(__instance);
			}
			catch (Exception ex)
			{
				if (Log != null)
				{
					Log.LogError("Station recipes failed: " + ex);
				}
			}
		}
	}

	[HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
	internal static class ObjectDbCopyPatch
	{
		[HarmonyPriority(0)]
		private static void Postfix(ObjectDB __instance)
		{
			try
			{
				Rebuild(__instance);
			}
			catch (Exception ex)
			{
				if (Log != null)
				{
					Log.LogError("Station recipes failed: " + ex);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "OnSpawned", new Type[] { typeof(bool) })]
	internal static class SpawnedPatch
	{
		private static void Postfix(Player __instance)
		{
			if (__instance != Player.m_localPlayer || ObjectDB.instance == null)
			{
				return;
			}
			try
			{
				Rebuild(ObjectDB.instance);
			}
			catch (Exception ex)
			{
				if (Log != null)
				{
					Log.LogError("Station recipes failed: " + ex);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "AddKnownItem")]
	internal static class KnownItemPatch
	{
		private static void Postfix(Player __instance, ItemDrop.ItemData item)
		{
			try
			{
				Learn(__instance, item);
			}
			catch (Exception ex)
			{
				LogLimit.Warn(Log, "station.learn", "Station recipes: " + ex.Message);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "GetAvailableRecipes")]
	internal static class AvailablePatch
	{
		private static void Prefix(Player __instance)
		{
			if (KnownAlways.Count == 0 || KnownRecipes == null || !(KnownRecipes.GetValue(__instance) is HashSet<string> hashSet))
			{
				return;
			}
			foreach (Recipe knownAlway in KnownAlways)
			{
				if (knownAlway != null && knownAlway.m_item != null)
				{
					hashSet.Add(knownAlway.m_item.m_itemData.m_shared.m_name);
				}
			}
		}

		private static void Postfix(Player __instance, ref List<Recipe> available)
		{
			if (Ingredient.Count > 0 && !__instance.NoCostCheat())
			{
				available.RemoveAll((Recipe r) => r != null && Ingredient.TryGetValue(r, out var value) && !__instance.IsMaterialKnown(value));
			}
			if (Ours(__instance, out var def) && def.Pages.Length != 0)
			{
				if (InventoryGui.instance != null && InventoryGui.instance.InUpradeTab())
				{
					string name = def.Name;
					available.RemoveAll((Recipe r) => r == null || r.m_craftingStation == null || r.m_craftingStation.m_name != name);
				}
				else
				{
					available.RemoveAll((Recipe r) => !Tabs.Shows(def, r));
				}
			}
			if (Gates.Count > 0 && Ours(__instance, out def) && !__instance.NoCostCheat())
			{
				available.RemoveAll((Recipe r) => r != null && Gates.TryGetValue(r, out var value) && !value(__instance));
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	internal static class DoCraftingPatch
	{
		private static readonly MethodInfo GetZdo = AccessTools.Method(typeof(ZNetView), "GetZDO");

		private static readonly MethodInfo GetBool = AccessTools.Method(typeof(ZDO), "GetBool", new Type[2]
		{
			typeof(int),
			typeof(bool)
		});

		private static readonly Type CheatUtils = AccessTools.TypeByName("CheatUtils");

		private static readonly MethodInfo IsCheated = ((CheatUtils != null) ? AccessTools.Method(CheatUtils, "IsCheated", new Type[1] { typeof(ZDO) }) : null);

		private static readonly Func<ZDO, bool> RealIsCheated = ((IsCheated != null) ? ((Func<ZDO, bool>)Delegate.CreateDelegate(typeof(Func<ZDO, bool>), IsCheated)) : null);

		private static readonly MethodInfo SafeZdo = AccessTools.Method(typeof(DoCraftingPatch), "ZdoOf");

		private static readonly MethodInfo SafeBool = AccessTools.Method(typeof(DoCraftingPatch), "BoolOf");

		private static readonly MethodInfo SafeCheated = AccessTools.Method(typeof(DoCraftingPatch), "CheatedOf");

		internal static ZDO ZdoOf(ZNetView view)
		{
			if (!(view != null))
			{
				return null;
			}
			return view.GetZDO();
		}

		internal static bool BoolOf(ZDO zdo, int hash, bool fallback)
		{
			return zdo?.GetBool(hash, fallback) ?? fallback;
		}

		internal static bool CheatedOf(ZDO zdo)
		{
			if (zdo != null && RealIsCheated != null)
			{
				return RealIsCheated(zdo);
			}
			return false;
		}

		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
		{
			int changed = 0;
			foreach (CodeInstruction item in code)
			{
				if (item.Calls(GetZdo))
				{
					item.opcode = OpCodes.Call;
					item.operand = SafeZdo;
					changed++;
				}
				else if (item.Calls(GetBool))
				{
					item.opcode = OpCodes.Call;
					item.operand = SafeBool;
					changed++;
				}
				else if (IsCheated != null && item.Calls(IsCheated))
				{
					item.opcode = OpCodes.Call;
					item.operand = SafeCheated;
					changed++;
				}
				yield return item;
			}
			if (Log != null)
			{
				((changed == 2) ? new Action<string>(Log.LogDebug) : new Action<string>(Log.LogWarning))("Station crafting: " + changed + " calls of DoCrafting made safe for a station without a network object (expected 2).");
			}
		}
	}

	[HarmonyPatch(typeof(CraftingStation), "CheckUsable")]
	internal static class UsablePatch
	{
		private static void Postfix(CraftingStation __instance, Player player, bool showMessage, ref bool __result)
		{
			if (!__result || !Defs.TryGetValue(__instance.m_name, out var value) || value.Refusal == null || player.NoCostCheat())
			{
				return;
			}
			string text = value.Refusal(__instance, player);
			if (text != null)
			{
				__result = false;
				if (showMessage && text.Length > 0)
				{
					player.Message(MessageHud.MessageType.Center, text);
				}
			}
		}
	}

	[HarmonyPatch(typeof(CraftingStation), "GetHoverText")]
	internal static class HoverPatch
	{
		private static void Postfix(CraftingStation __instance, ref string __result)
		{
			if (Defs.TryGetValue(__instance.m_name, out var value) && value.HoverNote != null && !(Player.m_localPlayer == null))
			{
				string text = value.HoverNote(__instance);
				if (!string.IsNullOrEmpty(text))
				{
					__result = __result + "\n<color=#888888>" + text + "</color>";
				}
			}
		}
	}

	internal static ManualLogSource Log;

	private static readonly Dictionary<string, StationDef> Defs = new Dictionary<string, StationDef>();

	private static readonly Dictionary<Recipe, string> Ingredient = new Dictionary<Recipe, string>();

	private static readonly List<Recipe> KnownAlways = new List<Recipe>();

	private static readonly HashSet<Recipe> SilentRecipes = new HashSet<Recipe>();

	private static readonly FieldInfo KnownRecipes = AccessTools.Field(typeof(Player), "m_knownRecipes");

	private static readonly Dictionary<Recipe, Func<Player, bool>> Gates = new Dictionary<Recipe, Func<Player, bool>>();

	private static readonly Dictionary<Piece.Requirement, int[]> ByQuality = new Dictionary<Piece.Requirement, int[]>();

	private static readonly Dictionary<string, CraftingStation> Holders = new Dictionary<string, CraftingStation>();

	private static readonly MethodInfo AddKnownRecipe = AccessTools.Method(typeof(Player), "AddKnownRecipe", new Type[1] { typeof(Recipe) });

	internal static IEnumerable<StationDef> All => Defs.Values;

	internal static void Register(StationDef def)
	{
		Defs[def.Name] = def;
	}

	internal static bool Find(string name, out StationDef def)
	{
		return Defs.TryGetValue(name ?? "", out def);
	}

	internal static bool Ours(Player player, out StationDef def)
	{
		def = null;
		CraftingStation craftingStation = ((player != null) ? player.GetCurrentCraftingStation() : null);
		if (craftingStation != null)
		{
			return Defs.TryGetValue(craftingStation.m_name, out def);
		}
		return false;
	}

	private static CraftingStation Configure(CraftingStation station, StationDef def)
	{
		station.m_name = def.Name;
		station.m_icon = ((def.Icon != null) ? def.Icon() : null);
		station.m_craftRequireRoof = false;
		station.m_craftRequireFire = false;
		station.m_showBasicRecipies = false;
		station.m_canRepair = false;
		station.m_hasCraftTab = true;
		station.m_upgrader = false;
		station.m_rangeBuild = 0f;
		station.m_discoverRange = def.DiscoverRange;
		station.m_useDistance = def.UseDistance;
		return station;
	}

	internal static void Attach(GameObject copy, string name)
	{
		if (Defs.TryGetValue(name, out var value))
		{
			Configure(copy.GetComponent<CraftingStation>() ?? copy.AddComponent<CraftingStation>(), value);
		}
	}

	private static CraftingStation Holder(StationDef def)
	{
		if (Holders.TryGetValue(def.Name, out var value) && value != null)
		{
			return value;
		}
		GameObject gameObject = new GameObject("HC_Station_" + def.Name);
		gameObject.SetActive(value: false);
		UnityEngine.Object.DontDestroyOnLoad(gameObject);
		value = Configure(gameObject.AddComponent<CraftingStation>(), def);
		Holders[def.Name] = value;
		return value;
	}

	internal static void Rebuild(ObjectDB db)
	{
		if (db == null || db.m_recipes == null)
		{
			return;
		}
		ByQuality.Clear();
		foreach (StationDef value in Defs.Values)
		{
			string prefix = value.RecipePrefix;
			db.m_recipes.RemoveAll((Recipe r) => r != null && r.name.StartsWith(prefix, StringComparison.Ordinal));
			foreach (Recipe item in Ingredient.Keys.Where((Recipe r) => r == null || r.name.StartsWith(prefix, StringComparison.Ordinal)).ToList())
			{
				Ingredient.Remove(item);
				SilentRecipes.Remove(item);
				if (item != null)
				{
					Gates.Remove(item);
					UnityEngine.Object.Destroy(item);
				}
			}
			foreach (Recipe item2 in KnownAlways.Where((Recipe r) => r == null || r.name.StartsWith(prefix, StringComparison.Ordinal)).ToList())
			{
				KnownAlways.Remove(item2);
				if (item2 != null)
				{
					Gates.Remove(item2);
					UnityEngine.Object.Destroy(item2);
				}
			}
			if (value.Recipes == null)
			{
				continue;
			}
			int num = 0;
			foreach (RecipeDef d in value.Recipes(db))
			{
				ItemDrop[] array;
				if (d != null && d.CostsByQuality != null && d.CostsByQuality.Length != 0)
				{
					array = (from c in d.CostsByQuality
						select c.Key into i
						where i != null
						select i).ToArray();
				}
				else if (d != null && d.Costs != null && d.Costs.Length != 0)
				{
					array = (from c in d.Costs
						select c.Key into i
						where i != null
						select i).ToArray();
				}
				else if (d == null)
				{
					array = new ItemDrop[0];
				}
				else if (d.Ingredients != null && d.Ingredients.Length != 0)
				{
					array = d.Ingredients.Where((ItemDrop i) => i != null).ToArray();
				}
				else
				{
					array = ((!(d.Ingredient != null)) ? new ItemDrop[0] : new ItemDrop[1] { d.Ingredient });
				}
				bool flag = d != null && d.Costs != null && d.Costs.Length != 0 && d.Costs.All((KeyValuePair<ItemDrop, int> c) => c.Key != null);
				bool flag2 = d != null && d.CostsByQuality != null && d.CostsByQuality.Length != 0 && d.CostsByQuality.All((KeyValuePair<ItemDrop, int[]> c) => c.Key != null);
				if (d == null || d.Result == null || array.Length == 0)
				{
					continue;
				}
				Recipe recipe = ScriptableObject.CreateInstance<Recipe>();
				recipe.name = prefix + d.Key;
				recipe.m_item = d.Result;
				recipe.m_amount = Math.Max(1, d.ResultAmount);
				recipe.m_enabled = true;
				recipe.m_craftingStation = Holder(value);
				recipe.m_minStationLevel = Math.Max(1, d.MinLevel);
				ref Piece.Requirement[] resources = ref recipe.m_resources;
				Piece.Requirement[] array2;
				if (flag2)
				{
					array2 = d.CostsByQuality.Select((KeyValuePair<ItemDrop, int[]> c) =>
					{
						Piece.Requirement requirement = new Piece.Requirement
						{
							m_resItem = c.Key,
							m_amount = c.Value[0],
							m_amountPerLevel = 0,
							m_recover = false
						};
						ByQuality[requirement] = c.Value;
						return requirement;
					}).ToArray();
				}
				else
				{
					array2 = (flag ? d.Costs.Select((KeyValuePair<ItemDrop, int> c) => new Piece.Requirement
					{
						m_resItem = c.Key,
						m_amount = c.Value,
						m_recover = false
					}).ToArray() : array.Select((ItemDrop i) => new Piece.Requirement
					{
						m_resItem = i,
						m_amount = d.Amount,
						m_recover = false
					}).ToArray());
				}
				resources = array2;
				recipe.m_requireOnlyOneIngredient = d.OnlyOne && array.Length > 1;
				db.m_recipes.Add(recipe);
				if (d.Known)
				{
					KnownAlways.Add(recipe);
				}
				else
				{
					Ingredient[recipe] = array[0].m_itemData.m_shared.m_name;
				}
				if (d.Silent)
				{
					SilentRecipes.Add(recipe);
				}
				if (d.Allowed != null)
				{
					Gates[recipe] = d.Allowed;
				}
				num++;
			}
			if (Log != null)
			{
				Log.LogDebug(value.Name + ": " + num + " recipes in the object database.");
			}
		}
	}

	internal static void Learn(Player player, ItemDrop.ItemData item)
	{
		if (Ingredient.Count == 0 || item == null || item.m_shared == null || player != Player.m_localPlayer || AddKnownRecipe == null)
		{
			return;
		}
		string name = item.m_shared.m_name;
		foreach (KeyValuePair<Recipe, string> item2 in Ingredient.ToList())
		{
			if (item2.Key != null && item2.Value == name)
			{
				AddKnownRecipe.Invoke(player, new object[1] { item2.Key });
			}
		}
	}
}
