using System;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class LuckyCraft
{
	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	private static class InventoryGui_DoCrafting_Patch
	{
		[UsedImplicitly]
		private static void Prefix()
		{
			_isCrafting = true;
		}

		[UsedImplicitly]
		private static Exception Finalizer(Exception __exception)
		{
			_isCrafting = false;
			return __exception;
		}
	}

	[HarmonyPatch(typeof(Player), "ConsumeResources")]
	private static class Player_ConsumeResources_Patch
	{
		[UsedImplicitly]
		private static void Prefix(Player __instance, ref Piece.Requirement[] requirements)
		{
			if (!_isCrafting || requirements == null || __instance != Player.m_localPlayer)
			{
				return;
			}
			float totalActiveMagicEffectValue = __instance.GetTotalActiveMagicEffectValue(MagicEffectType.LuckyCraft, 0.01f);
			if (totalActiveMagicEffectValue <= 0f)
			{
				return;
			}
			Piece.Requirement[] array = new Piece.Requirement[requirements.Length];
			for (int i = 0; i < requirements.Length; i++)
			{
				Piece.Requirement requirement = requirements[i];
				if (requirement?.m_resItem != null && !IsIdol(requirement) && UnityEngine.Random.value < totalActiveMagicEffectValue)
				{
					array[i] = new Piece.Requirement
					{
						m_resItem = requirement.m_resItem,
						m_amount = 0,
						m_amountPerLevel = 0,
						m_recover = requirement.m_recover
					};
				}
				else
				{
					array[i] = requirement;
				}
			}
			requirements = array;
		}
	}

	private static bool _isCrafting;

	private const string IdolNameToken = "$item_upgrader_name";

	private static bool IsIdol(Piece.Requirement req)
	{
		if (!req.m_upgraderResource)
		{
			ItemDrop.ItemData itemData = req.m_resItem.m_itemData;
			if (itemData == null)
			{
				return false;
			}
			return itemData.m_shared?.m_name?.Contains("$item_upgrader_name") == true;
		}
		return true;
	}
}
