using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using EpicLoot.Config;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot;

[HarmonyPatch(typeof(CharacterDrop), "GenerateDropList")]
public static class CharacterDrop_GenerateDropList_Patch
{
	private enum Growth
	{
		None,
		OneExtraEach,
		Multiply
	}

	public static void Prefix(CharacterDrop __instance, out List<CharacterDrop.Drop> __state)
	{
		__state = null;
		if (!IsBoss(__instance) || __instance.m_drops == null || CreatureLootGate.IsCancelled(__instance))
		{
			return;
		}
		foreach (CharacterDrop.Drop drop in __instance.m_drops)
		{
			if (drop != null && drop.m_onePerPlayer && drop.m_prefab != null && GetGrowth(drop.m_prefab, out var _, out var _) != Growth.None)
			{
				drop.m_onePerPlayer = false;
				(__state ?? (__state = new List<CharacterDrop.Drop>())).Add(drop);
			}
		}
	}

	public static void Postfix(CharacterDrop __instance, ref List<KeyValuePair<GameObject, int>> __result, List<CharacterDrop.Drop> __state)
	{
		RestoreOnePerPlayer(__state);
		if (__result == null || !IsBoss(__instance) || CreatureLootGate.IsCancelled(__instance))
		{
			return;
		}
		Vector3 position = __instance.m_character.transform.position;
		HashSet<GameObject> hashSet = new HashSet<GameObject>();
		for (int i = 0; i < __result.Count; i++)
		{
			GameObject key = __result[i].Key;
			int value = __result[i].Value;
			if (key == null || value <= 0 || hashSet.Contains(key))
			{
				continue;
			}
			Growth growth = GetGrowth(key, out var wholeServer, out var range);
			if (growth != Growth.None)
			{
				hashSet.Add(key);
				int num = CountPlayers(wholeServer, position, range);
				if (num > 1)
				{
					int num2 = ((growth == Growth.Multiply) ? (value * num) : (value + num - 1));
					EpicLoot.Log($"Boss drop {key.name}: {value} -> {num2} for {num} players ({growth})");
					__result[i] = new KeyValuePair<GameObject, int>(key, num2);
				}
			}
		}
	}

	public static void Finalizer(List<CharacterDrop.Drop> __state)
	{
		RestoreOnePerPlayer(__state);
	}

	private static void RestoreOnePerPlayer(List<CharacterDrop.Drop> suspended)
	{
		if (suspended == null)
		{
			return;
		}
		foreach (CharacterDrop.Drop item in suspended)
		{
			item.m_onePerPlayer = true;
		}
		suspended.Clear();
	}

	private static bool IsBoss(CharacterDrop characterDrop)
	{
		if (characterDrop != null && characterDrop.m_character != null)
		{
			return characterDrop.m_character.IsBoss();
		}
		return false;
	}

	private static Growth GetGrowth(GameObject prefab, out bool wholeServer, out float range)
	{
		switch (prefab.name)
		{
		case "Wishbone":
			return FromMode(EpicLoot.GetBossWishboneDropMode(), EpicLoot.GetBossWishboneDropPlayerRange(), out wholeServer, out range);
		case "CryptKey":
			return FromMode(EpicLoot.GetBossCryptKeyDropMode(), EpicLoot.GetBossCryptKeyPlayerRange(), out wholeServer, out range);
		case "DragonTear":
			return FromMode(ELConfig.ModerDropMode, ELConfig.ModerDropPlayerRange, out wholeServer, out range);
		case "YagluthDrop":
			return FromMode(ELConfig.YagluthDropMode, ELConfig.YagluthDropPlayerRange, out wholeServer, out range);
		case "QueenDrop":
			return FromMode(ELConfig.QueenDropMode, ELConfig.QueenDropPlayerRange, out wholeServer, out range);
		case "FaderDrop":
			return FromMode(ELConfig.FaderDropMode, ELConfig.FaderDropPlayerRange, out wholeServer, out range);
		case "FrozenKingDrop":
			return FromMode(ELConfig.FrozenKingDropMode, ELConfig.FrozenKingDropPlayerRange, out wholeServer, out range);
		default:
		{
			ItemDrop component = prefab.GetComponent<ItemDrop>();
			if (component?.m_itemData?.m_shared != null && component.m_itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy)
			{
				return FromMode(EpicLoot.GetBossTrophyDropMode(), EpicLoot.GetBossTrophyDropPlayerRange(), out wholeServer, out range);
			}
			wholeServer = false;
			range = 0f;
			return Growth.None;
		}
		}
	}

	private static Growth FromMode(BossDropMode mode, float playerRange, out bool wholeServer, out float range)
	{
		wholeServer = mode == BossDropMode.OnePerPlayerOnServer;
		range = playerRange;
		if (mode != BossDropMode.Default)
		{
			return Growth.OneExtraEach;
		}
		return Growth.None;
	}

	private static Growth FromMode(ConfigEntry<BossExtraDropMode> mode, ConfigEntry<float> playerRange, out bool wholeServer, out float range)
	{
		wholeServer = false;
		range = playerRange?.Value ?? 0f;
		return (mode?.Value ?? BossExtraDropMode.Default) switch
		{
			BossExtraDropMode.OneExtraPerNearbyPlayer => Growth.OneExtraEach,
			BossExtraDropMode.MultiplyByNearbyPlayers => Growth.Multiply,
			_ => Growth.None,
		};
	}

	private static int CountPlayers(bool wholeServer, Vector3 position, float range)
	{
		List<ZNet.PlayerInfo> playerList = ZNet.instance.GetPlayerList();
		if (wholeServer)
		{
			return playerList.Count;
		}
		return Math.Max(Player.GetPlayersInRangeXZ(position, range), Enumerable.Count(playerList, (ZNet.PlayerInfo x) => x.m_publicPosition && Vector3.Distance(x.m_position, position) <= range));
	}
}
