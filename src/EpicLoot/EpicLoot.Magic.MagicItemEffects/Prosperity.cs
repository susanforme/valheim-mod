using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot.Magic.MagicItemEffects;

public static class Prosperity
{
	public const int DefaultBonusRollsMax = 3;

	private const string BonusRollsMaxKey = "BonusRollsMax";

	private const float PlayerScanRange = 100f;

	public const string ZdoValueKey = "el-prs";

	public static float GetFactor(Vector3 position)
	{
		List<Player> list = new List<Player>();
		Player.GetPlayersInRange(position, 100f, list);
		float num = 0f;
		foreach (Player item in list)
		{
			ZDO zDO = ((Character)item)?.m_nview?.GetZDO();
			if (zDO != null)
			{
				num += zDO.GetFloat("el-prs");
			}
		}
		return num * 0.01f;
	}

	public static int RollBonusRolls(Vector3 position)
	{
		float factor = GetFactor(position);
		if (factor <= 0f)
		{
			return 0;
		}
		int num = Mathf.FloorToInt(factor);
		return Mathf.Clamp(num + ((Random.value < factor - (float)num) ? 1 : 0), 0, GetBonusRollsMax());
	}

	private static int GetBonusRollsMax()
	{
		Dictionary<string, float> effectConfig = MagicItemEffectDefinitions.GetEffectConfig(MagicEffectType.Prosperity);
		if (effectConfig != null && effectConfig.TryGetValue("BonusRollsMax", out var value))
		{
			return Mathf.Max(0, Mathf.RoundToInt(value));
		}
		return 3;
	}
}
