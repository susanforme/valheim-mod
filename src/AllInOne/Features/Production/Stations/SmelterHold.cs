// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class SmelterHold
{
	private static ZDO Zdo(Smelter s)
	{
		var view = s ? s.m_nview : null;
		return view && view.IsValid() && view.IsOwner() ? view.GetZDO() : null;
	}

	internal static bool Add(Smelter s, string prefab, int count, bool kiln = false, bool cheated = false)
	{
		ZDO zDO = Zdo(s);
		if (zDO == null || count <= 0)
		{
			return false;
		}
		WorldSave.ImportHold(zDO);
		string text = zDO.GetString(SaveKeys.SmelterPrefab);
		if (text != "" && text != prefab)
		{
			return false;
		}
		int held = zDO.GetInt(SaveKeys.SmelterCount);
		if (held < 0 || held > int.MaxValue - count) return false;
		if (held > 0 && (zDO.GetBool(SaveKeys.SmelterCheated) != cheated ||
			(zDO.GetLong(SaveKeys.KilnRetryUntil) != 0) != kiln)) return false;
		// A new batch must not extend the deadline of an older one. World time
		// travels with the ZDO across ownership changes and world reloads.
		if (held == 0 && kiln)
		{
			if (!ZNet.instance) return false;
			zDO.Set(SaveKeys.KilnRetryUntil, ZNet.instance.GetTime().AddSeconds(10).Ticks);
		}
		if (held == 0) zDO.Set(SaveKeys.SmelterCheated, cheated);
		zDO.Set(SaveKeys.SmelterPrefab, prefab);
		zDO.Set(SaveKeys.SmelterCount, held + count);
		return true;
	}

	internal static void Flush(Smelter s, ZDO zdo)
	{
		if (!Settings.Ready || zdo == null || Zdo(s) != zdo) return;
		WorldSave.ImportHold(zdo);
		string text = zdo.GetString(SaveKeys.SmelterPrefab);
		if (text == "")
		{
			return;
		}
		int num = zdo.GetInt(SaveKeys.SmelterCount);
		GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(text) : null);
		// A modded prefab may not have been registered yet. Preserve the held item.
		if (gameObject == null || num <= 0) return;
		bool waiting = false;
		long until = zdo.GetLong(SaveKeys.KilnRetryUntil);
		bool cheated = zdo.GetBool(SaveKeys.SmelterCheated);
		if (until != 0)
		{
			if (CoalAutomation.TryStoreOutput(s, gameObject.GetComponent<ItemDrop>(), num, cheated, out waiting)) num = 0;
			waiting = waiting && ZNet.instance && ZNet.instance.GetTime().Ticks < until;
		}
		else if (Production.AutoDeposit && AutomationRules.Allows(s, AutomationAction.Output))
		{
			num -= Production.Deposit(gameObject, num, s, out waiting, cheated: cheated);
		}
		if (num <= 0 || !waiting)
		{
			Clear(zdo);
			if (num > 0) DropAtOutput(s, gameObject, num, cheated);
			s.m_produceEffects.Create(s.transform.position, s.transform.rotation);
		}
		else if (num != zdo.GetInt(SaveKeys.SmelterCount))
		{
			zdo.Set(SaveKeys.SmelterCount, num);
		}
	}

	internal static void Release(Smelter s)
	{
		ZDO zDO = Zdo(s);
		if (zDO == null)
		{
			return;
		}
		WorldSave.ImportHold(zDO);
		string text = zDO.GetString(SaveKeys.SmelterPrefab);
		if (!(text == ""))
		{
			int count = zDO.GetInt(SaveKeys.SmelterCount);
			GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(text) : null);
			if (!(gameObject == null))
			{
				bool cheated = zDO.GetBool(SaveKeys.SmelterCheated);
				Clear(zDO);
				DropAtOutput(s, gameObject, count, cheated);
			}
		}
	}

	private static void Clear(ZDO state)
	{
		state.Set(SaveKeys.SmelterPrefab, "");
		state.Set(SaveKeys.SmelterCount, 0);
		if (state.GetLong(SaveKeys.KilnRetryUntil) != 0) state.Set(SaveKeys.KilnRetryUntil, 0L);
		state.Set(SaveKeys.SmelterCheated, false);
	}

	private static void DropAtOutput(Smelter s, GameObject item, int count, bool cheated)
	{
		var transform = s.m_outputPoint ? s.m_outputPoint : s.transform;
		for (int i = 0; i < count; i++)
		{
			var drop = UnityEngine.Object.Instantiate(item, transform.position + Vector3.up * 0.3f, transform.rotation);
			ItemDrop.OnCreateNew(drop.GetComponent<ItemDrop>(), cheated);
		}
	}
}

[HarmonyPatch(typeof(Smelter), "DropAllItems")]
internal static class Patch_Smelter_DropAllItems_Hold
{
	private static void Postfix(Smelter __instance)
	{
		SmelterHold.Release(__instance);
	}
}

[HarmonyPatch(typeof(Smelter), "Spawn")]
internal static class Patch_Smelter_Spawn_Deposit
{
	private static bool Prefix(Smelter __instance, string ore, ref int stack, bool __runOriginal)
	{
		if (!__runOriginal) return false;
		if (!Production.AutoDeposit || !__instance.m_nview || !__instance.m_nview.IsValid() ||
			!__instance.m_nview.IsOwner() || StationState.Paused(__instance.m_nview.GetZDO()) ||
			!AutomationRules.Allows(__instance, AutomationAction.Output) || stack <= 0)
		{
			return true;
		}
		GameObject gameObject = null;
		foreach (Smelter.ItemConversion item in __instance.m_conversion)
		{
			if (item.m_from == null || item.m_from.gameObject.name == ore)
			{
				if (item.m_to != null)
				{
					gameObject = item.m_to.gameObject;
				}
				break;
			}
		}
		if (gameObject == null)
		{
			return true;
		}
		bool waiting;
		var state = __instance.m_nview.GetZDO();
		bool cheated = ProductionContainers.OutputCheated(state, state.GetBool(ZDOVars.s_cheatedQueued));
		int num = Production.Deposit(gameObject, stack, __instance, out waiting, cheated: cheated);
		stack -= num;
		if (stack > 0 && waiting && SmelterHold.Add(__instance, gameObject.name, stack, cheated: cheated))
		{
			stack = 0;
		}
		if (stack > 0)
		{
			return true;
		}
		__instance.m_produceEffects.Create(__instance.transform.position, __instance.transform.rotation);
		return false;
	}
}
