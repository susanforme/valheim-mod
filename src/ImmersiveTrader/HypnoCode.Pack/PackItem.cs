using System;
using System.Collections.Generic;
using System.Globalization;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Pack;

internal static class PackItem
{
	private const string OutKey = "td_juki_out";

	private const string WorldKey = "td_juki_world";

	private const string HpKey = "td_juki_hp";

	private const string LifeKey = "td_juki_life";

	private const string ReadyKey = "td_juki_ready";

	private const string ExpireKey = "td_juki_expire";

	private static string Get(ItemDrop.ItemData item, string key)
	{
		if (item.m_customData == null || !item.m_customData.TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}

	private static double Number(ItemDrop.ItemData item, string key, double fallback)
	{
		if (!double.TryParse(Get(item, key), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return fallback;
		}
		return result;
	}

	private static void Set(ItemDrop.ItemData item, string key, string value)
	{
		if (item.m_customData == null)
		{
			item.m_customData = new Dictionary<string, string>();
		}
		if (value == null)
		{
			item.m_customData.Remove(key);
		}
		else
		{
			item.m_customData[key] = value;
		}
	}

	internal static long Out(ItemDrop.ItemData item)
	{
		if (item == null || !long.TryParse(Get(item, "td_juki_out"), out var result))
		{
			return 0L;
		}
		return result;
	}

	internal static bool Locked(ItemDrop.ItemData item)
	{
		if (PackKind.Of(item) != null)
		{
			if (Out(item) == 0L)
			{
				return PackSummon.Pending(item);
			}
			return true;
		}
		return false;
	}

	internal static long World(ItemDrop.ItemData item)
	{
		if (!long.TryParse(Get(item, "td_juki_world"), out var result))
		{
			return 0L;
		}
		return result;
	}

	internal static float Health(ItemDrop.ItemData item, PackKind kind)
	{
		return (float)Number(item, "td_juki_hp", kind.Health);
	}

	internal static double Life(ItemDrop.ItemData item, double fresh)
	{
		return Number(item, "td_juki_life", fresh);
	}

	internal static double Ready(ItemDrop.ItemData item)
	{
		return Number(item, "td_juki_ready", 0.0);
	}

	internal static double LifeNow(ItemDrop.ItemData item)
	{
		if (Out(item) != 0L && ZNet.instance != null && World(item) == ZNet.instance.GetWorldUID() && long.TryParse(Get(item, "td_juki_expire"), out var result))
		{
			return Math.Max(0.0, (new DateTime(result) - ZNet.instance.GetTime()).TotalSeconds);
		}
		return Life(item, PackBeast.Day() * 7.0);
	}

	internal static void Note(ItemDrop.ItemData item, long expires)
	{
		if (expires != 0L)
		{
			Set(item, "td_juki_expire", expires.ToString(CultureInfo.InvariantCulture));
		}
	}

	internal static void SetOut(ItemDrop.ItemData item, long id, long world)
	{
		Set(item, "td_juki_out", id.ToString(CultureInfo.InvariantCulture));
		Set(item, "td_juki_world", world.ToString(CultureInfo.InvariantCulture));
		item.m_variant = 1;
	}

	internal static void SetBack(ItemDrop.ItemData item, float health, double life, double ready)
	{
		Set(item, "td_juki_out", null);
		Set(item, "td_juki_world", null);
		Set(item, "td_juki_expire", null);
		Set(item, "td_juki_hp", health.ToString("R", CultureInfo.InvariantCulture));
		Set(item, "td_juki_life", life.ToString("R", CultureInfo.InvariantCulture));
		Set(item, "td_juki_ready", ready.ToString("R", CultureInfo.InvariantCulture));
		item.m_variant = 0;
	}

	internal static ItemDrop.ItemData Active(Player player)
	{
		if (player == null || ZNet.instance == null)
		{
			return null;
		}
		long worldUID = ZNet.instance.GetWorldUID();
		foreach (ItemDrop.ItemData allItem in player.GetInventory().GetAllItems())
		{
			if (PackKind.Of(allItem) != null && Out(allItem) != 0L && World(allItem) == worldUID)
			{
				return allItem;
			}
		}
		return null;
	}

	internal static bool Deploy(Player player, ItemDrop.ItemData item, Vector3 at, Quaternion facing)
	{
		PackKind packKind = PackKind.Of(item);
		if (packKind == null || ZNetScene.instance == null)
		{
			return false;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab(packKind.Prefab);
		if (prefab == null)
		{
			Host.Log.LogError("[juki] no prefab " + packKind.Prefab);
			return false;
		}
		double num = PackBeast.Day();
		double num2 = Life(item, num * 7.0);
		float health = Mathf.Clamp(Health(item, packKind), 1f, packKind.Health);
		long num3 = ((long)Guid.NewGuid().GetHashCode() << 32) | (uint)Guid.NewGuid().GetHashCode();
		if (num3 == 0L)
		{
			num3 = 1L;
		}
		UnityEngine.Object.Instantiate(prefab, at, Quaternion.Euler(0f, facing.eulerAngles.y, 0f)).GetComponent<PackBeast>().Born(num3, player, num2, health);
		SetOut(item, num3, ZNet.instance.GetWorldUID());
		Note(item, ZNet.instance.GetTime().AddSeconds(num2).Ticks);
		Host.Log.LogInfo("[juki] " + packKind.Prefab + " " + (num3 & 0xFFFF).ToString("x4") + " summoned by " + player.GetPlayerName() + ", " + health.ToString("0") + " hp, " + (num2 / num).ToString("0.00") + " days");
		return true;
	}
}
