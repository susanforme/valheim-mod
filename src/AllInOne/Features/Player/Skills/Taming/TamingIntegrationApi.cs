using UnityEngine;

namespace AllInOne.SkillFeatures;

public static class TamingIntegrationApi
{
	public const int IntegrationApiVersion = 1;

	public const int SkillId = 15008;

	public static bool IsEnabled()
	{
		return SkillRegistry.IsSkillEnabled(TamingSkill.Instance.SkillType);
	}

	public static float GetLevel(Player player)
	{
		return SkillRuntime.GetLevel(player, TamingSkill.Instance.SkillType, signed: false);
	}

	public static float GetSignedFactor(Player player)
	{
		ExtraSkillsConfig settings = SkillServices.Settings;
		float num = ((settings != null) ? Mathf.Max(0f, settings.TamingEffectMultiplier.Value) : 1f);
		return Mathf.Clamp(SkillRuntime.SignedFactor(player, TamingSkill.Instance.SkillType) * num, -1f, 1f);
	}

	public static float GetTamingTimeMultiplier(Player player)
	{
		ExtraSkillsConfig settings = SkillServices.Settings;
		if (player == null || settings == null || !settings.TamingEnabled.Value)
		{
			return 1f;
		}
		float signedFactor = GetSignedFactor(player);
		float num = Mathf.Clamp(settings.TamingTimeReductionAt100.Value, 0f, 0.9f);
		return Mathf.Clamp(1f - signedFactor * num, 0.1f, 3f);
	}

	public static void ReportProgress(Player player, float normalizedProgressDelta)
	{
		ExtraSkillsConfig settings = SkillServices.Settings;
		if (settings != null && settings.TamingEnabled.Value)
		{
			float num = Mathf.Clamp01(normalizedProgressDelta);
			if (!(num <= 0f))
			{
				SkillXpRouter.Raise(player, TamingSkill.Instance.SkillType, num * Mathf.Max(0f, settings.TamingProgressXpPerFullTame.Value), "Taming progress");
			}
		}
	}

	public static void ReportCompletion(Player player)
	{
		ExtraSkillsConfig settings = SkillServices.Settings;
		if (settings != null && settings.TamingEnabled.Value)
		{
			SkillXpRouter.Raise(player, TamingSkill.Instance.SkillType, Mathf.Max(0f, settings.TamingCompletionXp.Value), "Taming completion");
		}
	}

	public static void ReportBreeding(Player player)
	{
		ExtraSkillsConfig settings = SkillServices.Settings;
		if (settings != null && settings.TamingEnabled.Value)
		{
			SkillXpRouter.Raise(player, TamingSkill.Instance.SkillType, Mathf.Max(0f, settings.TamingBreedingXp.Value), "Taming breeding");
		}
	}
}
