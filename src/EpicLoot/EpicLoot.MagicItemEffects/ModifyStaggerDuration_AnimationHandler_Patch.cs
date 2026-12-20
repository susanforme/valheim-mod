using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Game), "Awake")]
public static class ModifyStaggerDuration_AnimationHandler_Patch
{
	private static bool _registered;

	public static double ModifyStaggerSpeed(Character character, double speed)
	{
		if (character == null || character.m_nview == null || !character.IsStaggering())
		{
			return speed;
		}
		ZDO zDO = character.m_nview.GetZDO();
		if (zDO == null)
		{
			return speed;
		}
		float num = zDO.GetFloat("el-sd");
		if (!(num > 1f))
		{
			return speed;
		}
		return speed / (double)num;
	}

	[UsedImplicitly]
	private static void Postfix()
	{
		if (!_registered)
		{
			_registered = true;
			AnimationSpeedManager.Add(ModifyStaggerSpeed);
		}
	}
}
