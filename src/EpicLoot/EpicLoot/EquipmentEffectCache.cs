using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot;

public static class EquipmentEffectCache
{
	[HarmonyPatch(typeof(Humanoid), "UnequipItem")]
	public static class EquipmentEffectCache_Humanoid_UnequipItem_Patch
	{
		[UsedImplicitly]
		public static void Prefix(Humanoid __instance)
		{
			if (__instance is Player player)
			{
				Reset(player);
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "EquipItem")]
	public static class EquipmentEffectCache_Humanoid_EquipItem_Patch
	{
		[UsedImplicitly]
		public static void Prefix(Humanoid __instance)
		{
			if (__instance is Player player)
			{
				Reset(player);
			}
		}
	}

	public static ConditionalWeakTable<Player, Dictionary<string, float?>> EquippedValues = new ConditionalWeakTable<Player, Dictionary<string, float?>>();

	private static Player _lastPlayer;

	private static Dictionary<string, float?> _lastValues;

	public static void Reset(Player player)
	{
		if (!(player == null))
		{
			EquippedValues.Remove(player);
			if ((object)player == _lastPlayer)
			{
				_lastPlayer = null;
				_lastValues = null;
			}
		}
	}

	public static void ResetAll()
	{
		EquippedValues = new ConditionalWeakTable<Player, Dictionary<string, float?>>();
		_lastPlayer = null;
		_lastValues = null;
	}

	private static Dictionary<string, float?> ValuesFor(Player player)
	{
		if ((object)player == _lastPlayer)
		{
			return _lastValues;
		}
		Dictionary<string, float?> orCreateValue = EquippedValues.GetOrCreateValue(player);
		_lastPlayer = player;
		_lastValues = orCreateValue;
		return orCreateValue;
	}

	public static bool TryGetValue(Player player, string effect, out float? value)
	{
		if (effect == null || player == null)
		{
			value = 0f;
			return true;
		}
		return ValuesFor(player).TryGetValue(effect, out value);
	}

	public static void Store(Player player, string effect, float? value)
	{
		if (effect != null && !(player == null))
		{
			ValuesFor(player)[effect] = value;
		}
	}
}
