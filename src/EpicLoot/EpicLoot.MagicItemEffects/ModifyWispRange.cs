using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class ModifyWispRange
{
	public const string DEMISTER_ZDO = "el-demist";

	public static void SetDemister(ref Demister demister, float magicEffectValue)
	{
		if (!(demister == null) && !(magicEffectValue <= 0f))
		{
			ParticleSystemForceField component = demister.GetComponent<ParticleSystemForceField>();
			if (!(component == null))
			{
				component.endRange *= 1f + magicEffectValue;
			}
		}
	}
}
