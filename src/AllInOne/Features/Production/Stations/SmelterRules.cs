// Device-specific processing adapted from LazyVikings. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Stations;

[HarmonyPatch]
public class SmelterPatch
{
	private static readonly MethodInfo _methodInfo = AccessTools.Method(typeof(SmelterPatch), "DontProcessAllWoods");

	[HarmonyTranspiler]
	[HarmonyPatch(typeof(Smelter), "FindCookableItem")]
	public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		int num = -1;
		List<CodeInstruction> list = instructions.ToList();
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i].opcode == OpCodes.Stloc_1)
			{
				list.Insert(++i, new CodeInstruction(OpCodes.Ldarg_0));
				list.Insert(++i, new CodeInstruction(OpCodes.Ldloc_1));
				list.Insert(++i, new CodeInstruction(OpCodes.Call, _methodInfo));
				num = i;
			}
			else if (num != -1 && list[i].opcode == OpCodes.Brfalse)
			{
				list.Insert(++num, new CodeInstruction(OpCodes.Brtrue, list[i].operand));
				return list.AsEnumerable();
			}
		}
		return instructions;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(Smelter), "Awake")]
	private static void Awake_Prefix(ref Smelter __instance)
	{
		if (!AllInOne.Settings.StationRules) return;
		if (!(__instance.m_name != "$piece_blastfurnace") && DeviceRules._enableBlastFurnace.Value == Toggle.On && DeviceRules._blastfurnaceAllowAllOres.Value == Toggle.On)
		{
			__instance.m_conversion.AddRange(new List<Smelter.ItemConversion>
			{
				new Smelter.ItemConversion
				{
					m_from = ObjectDB.instance.GetItemPrefab("CopperOre").GetComponent<ItemDrop>(),
					m_to = ObjectDB.instance.GetItemPrefab("Copper").GetComponent<ItemDrop>()
				},
				new Smelter.ItemConversion
				{
					m_from = ObjectDB.instance.GetItemPrefab("IronScrap").GetComponent<ItemDrop>(),
					m_to = ObjectDB.instance.GetItemPrefab("Iron").GetComponent<ItemDrop>()
				},
				new Smelter.ItemConversion
				{
					m_from = ObjectDB.instance.GetItemPrefab("SilverOre").GetComponent<ItemDrop>(),
					m_to = ObjectDB.instance.GetItemPrefab("Silver").GetComponent<ItemDrop>()
				},
				new Smelter.ItemConversion
				{
					m_from = ObjectDB.instance.GetItemPrefab("TinOre").GetComponent<ItemDrop>(),
					m_to = ObjectDB.instance.GetItemPrefab("Tin").GetComponent<ItemDrop>()
				},
				new Smelter.ItemConversion
				{
					m_from = ObjectDB.instance.GetItemPrefab("CopperScrap").GetComponent<ItemDrop>(),
					m_to = ObjectDB.instance.GetItemPrefab("Copper").GetComponent<ItemDrop>()
				},
				new Smelter.ItemConversion
				{
					m_from = ObjectDB.instance.GetItemPrefab("IronOre").GetComponent<ItemDrop>(),
					m_to = ObjectDB.instance.GetItemPrefab("Iron").GetComponent<ItemDrop>()
				}
			});
		}
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(Smelter), "Spawn")]
	private static bool AllInOne_Spawn(string ore, int stack, ref Smelter __instance, bool __runOriginal)
	{
		if (!__runOriginal) return false;
		if (!AllInOne.Settings.StationRules) return true;
		if (__instance == null)
		{
			return false;
		}
		Smelter smelter = __instance;
		if (!DeviceSupply.CanRun(smelter.m_nview))
		{
			return true;
		}
		var state = smelter.m_nview.GetZDO();
		bool cheated = ProductionContainers.OutputCheated(state, state.GetBool(ZDOVars.s_cheatedQueued));
		if (LineDispatch.Enqueue(state, smelter.GetItemConversion(ore)?.m_to, stack, cheated))
		{
			smelter.m_produceEffects.Create(smelter.transform.position, smelter.transform.rotation);
			return false;
		}
		if (CoalAutomation.IsKiln(smelter))
		{
			var output = smelter.GetItemConversion(ore)?.m_to;
			return !CoalAutomation.HandleOutput(smelter, output, stack, cheated);
		}
		switch (__instance.m_name)
		{
		case "$piece_smelter":
			if (DeviceRules._enableSmelter.Value == Toggle.On && (DeviceRules._smelterAutomation.Value == Automation.Deposit || DeviceRules._smelterAutomation.Value == Automation.Both))
			{
				return Spawn(DeviceRules._smelterRadius.Value, DeviceRules._smelterIgnorePrivateAreaCheck.Value == Toggle.On);
			}
			break;
		case "$piece_blastfurnace":
			if (DeviceRules._enableBlastFurnace.Value == Toggle.On && (DeviceRules._blastfurnaceAutomation.Value == Automation.Deposit || DeviceRules._blastfurnaceAutomation.Value == Automation.Both))
			{
				return Spawn(DeviceRules._blastfurnaceRadius.Value, DeviceRules._blastfurnaceIgnorePrivateAreaCheck.Value == Toggle.On);
			}
			break;
		case "$piece_spinningwheel":
			if (DeviceRules._enableSpinningWheel.Value == Toggle.On && (DeviceRules._spinningwheelAutomation.Value == Automation.Deposit || DeviceRules._spinningwheelAutomation.Value == Automation.Both))
			{
				return Spawn(DeviceRules._spinningwheelRadius.Value, DeviceRules._spinningwheelIgnorePrivateAreaCheck.Value == Toggle.On);
			}
			break;
		case "$piece_windmill":
			if (DeviceRules._enableWindmill.Value == Toggle.On && (DeviceRules._windmillAutomation.Value == Automation.Deposit || DeviceRules._windmillAutomation.Value == Automation.Both))
			{
				return Spawn(DeviceRules._windmillRadius.Value, DeviceRules._windmillIgnorePrivateAreaCheck.Value == Toggle.On);
			}
			break;
		case "$piece_eitrrefinery":
			if (DeviceRules._enableEitrRefinery.Value == Toggle.On && (DeviceRules._eitrrefineryAutomation.Value == Automation.Deposit || DeviceRules._eitrrefineryAutomation.Value == Automation.Both))
			{
				return Spawn(DeviceRules._eitrrefineryRadius.Value, DeviceRules._eitrrefineryIgnorePrivateAreaCheck.Value == Toggle.On);
			}
			break;
		case "$cws_stone_kiln":
			if (DeviceRules._hasOdinSteelWorks && DeviceRules._enableSteelKiln.Value == Toggle.On && (DeviceRules._steelKilnAutomation.Value == Automation.Deposit || DeviceRules._steelKilnAutomation.Value == Automation.Both))
			{
				return Spawn(DeviceRules._steelKilnRadius.Value, DeviceRules._steelKilnIgnorePrivateAreaCheck.Value == Toggle.On);
			}
			break;
		case "$cws_slack_tub":
			if (DeviceRules._hasOdinSteelWorks && DeviceRules._enableSteelSlackTub.Value == Toggle.On && (DeviceRules._steelSlackTubAutomation.Value == Automation.Deposit || DeviceRules._steelSlackTubAutomation.Value == Automation.Both))
			{
				return Spawn(DeviceRules._steelSlackTubRadius.Value, DeviceRules._steelSlackTubIgnorePrivateAreaCheck.Value == Toggle.On);
			}
			break;
		}
		return true;
		bool Spawn(float depositRadius, bool ignorePrivateAreaCheck)
		{
			var boxes = DeviceSupply.GetNearbyContainers(smelter.gameObject, depositRadius, !ignorePrivateAreaCheck);
			var output = smelter.GetItemConversion(ore)?.m_to;
			if (!boxes.TryStore(output, stack, DeviceRules._mustHave.Value == Toggle.On, cheated)) return true;
			smelter.m_produceEffects.Create(smelter.transform.position, smelter.transform.rotation);
			return false;
		}
	}

	internal static void Supply(Smelter __instance)
	{
		if (!__instance || !DeviceSupply.Owns(__instance.m_nview)) return;
		// Held output must be released before checking the supply cooldown.
		SmelterHold.Flush(__instance, __instance.m_nview.GetZDO());
		if (!__instance || !DeviceSupply.CanRun(__instance.m_nview)) return;
		DeviceSupply.SupplyWhenDue(__instance, Scan);
	}

	private static void Scan(Smelter __instance)
	{
		float val = 0f;
		bool flag = false;
		bool flag2 = false;
		bool furnace = false;
		switch (__instance.m_name)
		{
		case "$piece_charcoalkiln":
			if (DeviceRules._enableKiln.Value == Toggle.Off || DeviceRules._kilnAutomation.Value == Automation.Deposit)
			{
				return;
			}
			val = DeviceRules._kilnRadius.Value;
			flag = DeviceRules._kilnIgnorePrivateAreaCheck.Value == Toggle.On;
			flag2 = true;
			break;
		case "$piece_spinningwheel":
			if (DeviceRules._enableSpinningWheel.Value == Toggle.Off || DeviceRules._spinningwheelAutomation.Value == Automation.Deposit)
			{
				return;
			}
			val = DeviceRules._spinningwheelRadius.Value;
			flag = DeviceRules._spinningwheelIgnorePrivateAreaCheck.Value == Toggle.On;
			break;
		case "$piece_windmill":
			if (DeviceRules._enableWindmill.Value == Toggle.Off || DeviceRules._windmillAutomation.Value == Automation.Deposit)
			{
				return;
			}
			val = DeviceRules._windmillRadius.Value;
			flag = DeviceRules._windmillIgnorePrivateAreaCheck.Value == Toggle.On;
			break;
		case "$piece_eitrrefinery":
			if (DeviceRules._enableEitrRefinery.Value == Toggle.Off || DeviceRules._eitrrefineryAutomation.Value == Automation.Deposit)
			{
				return;
			}
			val = DeviceRules._eitrrefineryRadius.Value;
			flag = DeviceRules._eitrrefineryIgnorePrivateAreaCheck.Value == Toggle.On;
			break;
		case "$piece_bathtub":
			if (DeviceRules._enableHotTub.Value == Toggle.Off)
			{
				return;
			}
			val = DeviceRules._hotTubRadius.Value;
			flag = DeviceRules._hotTubIgnorePrivateAreaCheck.Value == Toggle.On;
			break;
		case "$cws_slack_tub":
			if (!DeviceRules._hasOdinSteelWorks || DeviceRules._enableSteelSlackTub.Value == Toggle.Off || DeviceRules._steelSlackTubAutomation.Value == Automation.Deposit)
			{
				return;
			}
			val = DeviceRules._steelSlackTubRadius.Value;
			flag = DeviceRules._steelSlackTubIgnorePrivateAreaCheck.Value == Toggle.On;
			break;
		case "$piece_smelter":
		case "$piece_blastfurnace":
		case "$cws_stone_kiln":
			furnace = true;
			break;
		default:
			return;
		}
		int room = __instance.m_maxOre - __instance.GetQueueSize();
		bool needsFuel = __instance.m_fuelItem && __instance.GetFuel() + 1 <= __instance.m_maxFuel;
		if (!needsFuel && room <= 0) return;
		var sources = furnace ? CoalAutomation.SupplyFurnace(__instance, needsFuel)
			: DeviceSupply.GetNearbyContainers(__instance.gameObject, val, !flag);
		if (sources == null) return;
		if (!furnace && needsFuel && DeviceSupply.TakeFuel(sources, __instance.m_fuelItem))
			__instance.m_nview.InvokeRPC("RPC_AddFuel");
		if (room <= 0 || __instance.m_conversion == null) return;

		// All vanilla wood recipes produce coal. Check its threshold once per update,
		// not by materializing all stacks for each chest and conversion pair.
		if (flag2 && DeviceRules._kilnProductThreshold.Value > 0)
		{
			foreach (var recipe in __instance.m_conversion)
			{
				if (recipe == null || !recipe.m_to) continue;
				if (sources.HasAtLeast(recipe.m_to.m_itemData.m_shared.m_name, DeviceRules._kilnProductThreshold.Value)) return;
				break;
			}
		}

		var selected = __instance.m_nview.GetZDO().GetString(SaveKeys.StationInput);
		bool supplied = false;
		foreach (var box in sources.Boxes)
		{
			if (!box || !box.m_nview || !box.m_nview.IsValid()) continue;
			bool upstream = sources.Upstream(box);
			if (supplied && !upstream) break;
			foreach (var recipe in __instance.m_conversion)
			{
				if (recipe == null || !recipe.m_from || !StationState.MatchesInput(selected, recipe.m_from.gameObject.name) ||
					DontProcessAllWoods(__instance, recipe)) continue;
				// One handoff budget per scan, shared with the independent fuel pass.
				if (!sources.TryTake(box, recipe.m_from.m_itemData.m_shared.m_name, DeviceSupply.Reserve, out var cheated)) continue;
				__instance.m_nview.InvokeRPC("RPC_AddOre", recipe.m_from.gameObject.name, cheated);
				supplied |= upstream;
				if (--room <= 0) return;
			}
		}
	}

	private static bool DontProcessAllWoods(Smelter smelter, Smelter.ItemConversion itemConversion)
	{
		if (!AllInOne.Settings.StationRules || DeviceRules._enableKiln.Value == Toggle.Off) return false;
		bool flag = smelter.m_name == "$piece_charcoalkiln" && DeviceRules._kilnProcessAllWoods.Value == Toggle.Off;
		if (flag)
		{
			string name = itemConversion.m_from.m_itemData.m_shared.m_name;
			bool flag2 = ((name == "$item_finewood" || name == "$item_roundlog") ? true : false);
			flag = flag2;
		}
		return flag;
	}
}
