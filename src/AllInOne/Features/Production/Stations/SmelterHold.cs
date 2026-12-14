// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class SmelterHold
{
	private static AccessTools.FieldRef<Smelter, ZNetView> _nview;

	private static ZDO Zdo(Smelter s)
	{
		if (_nview == null)
		{
			_nview = AccessTools.FieldRefAccess<Smelter, ZNetView>("m_nview");
		}
		ZNetView zNetView = _nview(s);
		if (!zNetView || !zNetView.IsValid() || !zNetView.IsOwner())
		{
			return null;
		}
		return zNetView.GetZDO();
	}

	internal static bool Add(Smelter s, string prefab, int count)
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
		zDO.Set(SaveKeys.SmelterPrefab, prefab);
		zDO.Set(SaveKeys.SmelterCount, held + count);
		return true;
	}

	internal static void Flush(Smelter s, ZDO zdo)
	{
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
		if (Production.AutoDeposit && AutomationRules.Allows(s, AutomationAction.Output))
		{
			num -= Production.Deposit(gameObject, num, s, out waiting);
		}
		if (num > 0 && !waiting)
		{
			DropAtOutput(s, gameObject, num);
			num = 0;
		}
		if (num <= 0)
		{
			zdo.Set(SaveKeys.SmelterPrefab, "");
			zdo.Set(SaveKeys.SmelterCount, 0);
			s.m_produceEffects.Create(s.transform.position, s.transform.rotation);
		}
		else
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
				zDO.Set(SaveKeys.SmelterPrefab, "");
				zDO.Set(SaveKeys.SmelterCount, 0);
				DropAtOutput(s, gameObject, count);
			}
		}
	}

	private static void DropAtOutput(Smelter s, GameObject item, int count)
	{
		Transform transform = ((s.m_outputPoint != null) ? s.m_outputPoint : s.transform);
		for (int i = 0; i < count; i++)
		{
			ItemDrop.OnCreateNew(UnityEngine.Object.Instantiate(item, transform.position + Vector3.up * 0.3f, transform.rotation));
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
			!__instance.m_nview.IsOwner() || !AutomationRules.Allows(__instance, AutomationAction.Output) || stack <= 0)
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
		int num = Production.Deposit(gameObject, stack, __instance, out waiting);
		stack -= num;
		if (stack > 0 && waiting && SmelterHold.Add(__instance, gameObject.name, stack))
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
