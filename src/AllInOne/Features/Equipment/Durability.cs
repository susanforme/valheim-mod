// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class Durability
{
	private const float TopUpInterval = 2f;

	private static float _appliedRate;

	private static float _vanillaRate = 1f;

	private static bool _rateCaptured;

	private static bool _overriding;

	private static float _nextTopUp;

	internal static float LossRate
	{
		get
		{
			if (AllInOnePlugin.DurabilityLossRate == null)
			{
				return 0f;
			}
			return Mathf.Clamp01(AllInOnePlugin.DurabilityLossRate.Value / 100f);
		}
	}

	internal static void Reset()
	{
		RestoreRate();
		_nextTopUp = 0;
	}

	internal static void RestoreRate()
	{
		if (_overriding && Mathf.Approximately(Game.m_durabilityRate, _appliedRate))
			Game.m_durabilityRate = _vanillaRate;
		_rateCaptured = false;
		_overriding = false;
	}

	internal static void CaptureVanillaRate()
	{
		_vanillaRate = Game.m_durabilityRate;
		_rateCaptured = true;
	}

	internal static void Enforce()
	{
		if (!Settings.Ready) return;
		if (AllInOnePlugin.InfiniteDurability.Value)
		{
			if (!_rateCaptured)
			{
				CaptureVanillaRate();
			}
			float num = _appliedRate = _vanillaRate * LossRate;
			if (!Mathf.Approximately(Game.m_durabilityRate, num))
			{
				Game.m_durabilityRate = num;
			}
			_overriding = true;
		}
		else if (_overriding)
		{
			RestoreRate();
		}
	}

	internal static void TopUp()
	{
		if (!Settings.Ready || !AllInOnePlugin.InfiniteDurability.Value || LossRate > 0f || Time.time < _nextTopUp)
		{
			return;
		}
		_nextTopUp = Time.time + 2f;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		Inventory inventory = localPlayer.GetInventory();
		if (inventory == null)
		{
			return;
		}
		List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
		for (int i = 0; i < allItems.Count; i++)
		{
			ItemDrop.ItemData itemData = allItems[i];
			if (itemData != null && itemData.m_shared != null && itemData.m_shared.m_useDurability)
			{
				float maxDurability = itemData.GetMaxDurability();
				if (maxDurability > 0f && itemData.m_durability < maxDurability)
				{
					itemData.m_durability = maxDurability;
				}
			}
		}
	}
}

[HarmonyPatch(typeof(Player), "DamageArmorDurability")]
internal static class Patch_Player_DamageArmorDurability
{
	private static bool Prefix()
	{
		if (!Settings.Ready || !AllInOnePlugin.InfiniteDurability.Value)
		{
			return true;
		}
		float lossRate = Durability.LossRate;
		if (lossRate <= 0f)
		{
			return false;
		}
		if (lossRate >= 1f)
		{
			return true;
		}
		return UnityEngine.Random.value < lossRate;
	}
}
