using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class UseAdrenalineAsStamina
{
	private const float Epsilon = 0.01f;

	private static float ClampEfficiency(float efficiency)
	{
		return Mathf.Clamp(efficiency, 0f, 1f);
	}

	public static float GetCoverable(Player player, float efficiency)
	{
		efficiency = ClampEfficiency(efficiency);
		if (efficiency <= 0f)
		{
			return 0f;
		}
		float num = player.GetAdrenaline() * efficiency;
		if (!(num > 0.01f))
		{
			return 0f;
		}
		return num;
	}

	public static float Pay(Player player, float shortfall, float efficiency)
	{
		efficiency = ClampEfficiency(efficiency);
		if (efficiency <= 0f)
		{
			return 0f;
		}
		float num = Mathf.Min(shortfall, player.GetAdrenaline() * efficiency);
		if (num <= 0.01f)
		{
			return 0f;
		}
		player.AddAdrenaline(0f - num / efficiency);
		return num;
	}
}
