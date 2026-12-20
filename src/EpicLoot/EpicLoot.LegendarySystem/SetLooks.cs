using System;
using HarmonyLib;

namespace EpicLoot.LegendarySystem;

public static class SetLooks
{
	[HarmonyPatch(typeof(Humanoid), "HideHandItems")]
	private static class Humanoid_HideHandItems_Patch
	{
		private static void Prefix(Humanoid __instance)
		{
			Hold(__instance);
		}

		private static void Finalizer(Humanoid __instance)
		{
			Release(__instance);
		}
	}

	[HarmonyPatch(typeof(Humanoid), "ShowHandItems")]
	private static class Humanoid_ShowHandItems_Patch
	{
		private static void Prefix(Humanoid __instance)
		{
			Hold(__instance);
		}

		private static void Finalizer(Humanoid __instance)
		{
			Release(__instance);
		}
	}

	private static int _held;

	public static void Publish(Player player)
	{
		if (_held <= 0)
		{
			SetAura.Publish(player);
			SetArmorTint.Publish(player);
		}
	}

	internal static bool PublishFullSet(Player player, int zdoHash, Func<LegendarySetInfo, bool> shows)
	{
		if (!(player == null) && !(player != Player.m_localPlayer) && !(((Character)player).m_nview == null))
		{
			ZDO zDO = ((Character)player).m_nview.GetZDO();
			if (zDO != null)
			{
				string text = "";
				foreach (LegendarySetProgress item in SetBonusEvaluator.GetVisibleSetProgress(player))
				{
					if (item.IsFull && shows(item.Set))
					{
						text = item.Set.ID;
						break;
					}
				}
				if (zDO.GetString(zdoHash) != text)
				{
					zDO.Set(zdoHash, text);
				}
				return true;
			}
		}
		return false;
	}

	private static void Hold(Humanoid humanoid)
	{
		if (humanoid != null && humanoid == Player.m_localPlayer)
		{
			_held++;
		}
	}

	private static void Release(Humanoid humanoid)
	{
		if (humanoid != null && humanoid == Player.m_localPlayer && _held > 0 && --_held == 0)
		{
			Publish((Player)humanoid);
		}
	}
}
