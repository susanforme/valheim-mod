using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class NineSteps
{
	[HarmonyPatch(typeof(DamageText), "Awake")]
	private static class DamageText_Awake_Patch
	{
		[UsedImplicitly]
		private static void Postfix(DamageText __instance)
		{
			if (__instance.m_worldTextBase != null && __instance.m_worldTextBase.TryGetComponent<TMP_Text>(out var component))
			{
				component.richText = true;
			}
		}
	}

	public const int DefaultSteps = 9;

	public const float DefaultStepInterval = 0.5f;

	public const float DefaultSlow = 40f;

	private const string StepsKey = "Steps";

	private const string StepIntervalKey = "StepInterval";

	private const string SlowKey = "Slow";

	private const float MinThreshold = 10f;

	private const float MaxThreshold = 1000f;

	private const string DoomedToken = "$mod_epicloot_ninesteps_doomed";

	private const string TextColor = "#9BE22D";

	internal const string DoomFx = "sfx_Poison_Start";

	internal const string StepFx = "vfx_poisonarrow_hit";

	private static bool _missingFxLogged;

	internal static int Steps => EffectConfig.GetIntAtLeast(MagicEffectType.NineSteps, "Steps", 9, 1);

	internal static float StepInterval => Mathf.Max(0.1f, EffectConfig.Get(MagicEffectType.NineSteps, "StepInterval", 0.5f));

	internal static float SlowMultiplier => 1f - EffectConfig.GetClamped(MagicEffectType.NineSteps, "Slow", 40f, 0f, 90f) / 100f;

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.NineSteps, (float value) => new object[3]
		{
			value,
			Steps,
			(float)Steps * StepInterval
		});
	}

	internal static float ClampThreshold(float threshold)
	{
		if (!(threshold > 0f))
		{
			return 0f;
		}
		return Mathf.Clamp(threshold, 10f, 1000f);
	}

	internal static void Evaluate(Character victim, CoiledVenom venom, bool resisted)
	{
		if (!venom.Doomed && !victim.IsDead())
		{
			float num = ((victim.GetSEMan().GetStatusEffect(SEMan.s_statusEffectPoison) is SE_Poison sE_Poison) ? Mathf.Max(0f, sE_Poison.m_damageLeft) : 0f) * Game.m_playerDamageRate * Game.instance.GetDifficultyDamageScaleEnemy(victim.transform.position);
			float health = victim.GetHealth();
			float num2 = health * venom.DoomThreshold / 100f;
			if (EpicLoot.IsLogEnabled(LogLevel.Info))
			{
				string arg = (resisted ? "poison fully resisted" : $"+{venom.Added:0.##} venom on {venom.Carried:0.##} carried");
				string arg2 = ((venom.DoomThreshold > 0f) ? $"dooms at {num2:0.#} ({venom.DoomThreshold:0.#}% of health)" : "Nine Steps not active");
				EpicLoot.Log($"[NineSteps] {Utils.GetPrefabName(victim.gameObject)}: {arg}, venom {num:0.##} " + $"vs health {health:0.#}/{victim.GetMaxHealth():0.#}, {arg2}");
			}
			if (!(venom.DoomThreshold <= 0f) && !(num <= 0f) && !(health <= 0f) && !(num < num2))
			{
				EpicLoot.Log($"[NineSteps] {Utils.GetPrefabName(victim.gameObject)} doomed: {Steps} steps, {StepInterval:0.##}s apart");
				venom.Doom = victim.gameObject.AddComponent<NineStepsDoom>();
				venom.Doom.Begin(victim, venom.Attacker);
			}
		}
	}

	internal static void ShowText(Character character, DamageText.TextType type, string text)
	{
		if (DamageText.instance != null)
		{
			DamageText.instance.ShowText(type, character.GetTopPoint(), "<color=#9BE22D>" + text + "</color>");
		}
	}

	internal static void ShowDoomed(Character character)
	{
		ShowText(character, DamageText.TextType.Bonus, "$mod_epicloot_ninesteps_doomed");
	}

	internal static void PlayFx(string name, Character character)
	{
		GameObject gameObject = ZNetScene.instance?.GetPrefab(name);
		if (gameObject == null)
		{
			if (!_missingFxLogged)
			{
				_missingFxLogged = true;
				EpicLoot.LogWarning("[NineSteps] could not find the '" + name + "' prefab; the doom plays without it.");
			}
		}
		else
		{
			Object.Instantiate(gameObject, character.GetCenterPoint(), Quaternion.identity);
		}
	}
}
