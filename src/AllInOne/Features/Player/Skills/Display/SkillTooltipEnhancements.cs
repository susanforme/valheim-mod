using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.SkillFeatures;

internal static class SkillTooltipEnhancements
{
	private sealed class RectSnapshot
	{
		internal RectTransform Rect;

		internal Vector2 SizeDelta;
	}

	private sealed class LayoutSnapshot
	{
		internal UITooltip Source;

		internal GameObject Root;

		internal string BodyText;

		internal readonly List<RectSnapshot> Rects = new List<RectSnapshot>();
	}

	[HarmonyPatch(typeof(SkillsDialog), "Setup")]
	private static class SkillsDialog_Setup_Patch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(SkillsDialog __instance)
		{
			BindSkillTooltips(__instance);
		}
	}

	[HarmonyPatch(typeof(UITooltip), "UpdateTextElements")]
	private static class UITooltip_UpdateTextElements_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(800)]
		private static void Prefix()
		{
			RestoreActiveLayout();
		}

		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(UITooltip __instance)
		{
			TryApplyDynamicHeight(__instance);
		}
	}

	[HarmonyPatch(typeof(UITooltip), "HideTooltip")]
	private static class UITooltip_HideTooltip_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(800)]
		private static void Prefix()
		{
			RestoreActiveLayout();
		}
	}

	[HarmonyPatch(typeof(UITooltip), "OnDisable")]
	private static class UITooltip_OnDisable_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(UITooltip __instance)
		{
			if (s_activeLayout != null && s_activeLayout.Source == __instance)
			{
				RestoreActiveLayout();
			}
		}
	}

	private static readonly HashSet<int> ManagedTooltips = new HashSet<int>();

	private static LayoutSnapshot s_activeLayout;

	private static void BindSkillTooltips(SkillsDialog dialog)
	{
		RestoreActiveLayout();
		ManagedTooltips.Clear();
		if (dialog == null || dialog.m_elements == null)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		Skills skills = ((localPlayer != null) ? localPlayer.GetSkills() : null);
		List<Skills.Skill> list = ((skills != null) ? skills.GetSkillList() : null);
		if (list == null)
		{
			return;
		}
		int num = Mathf.Min(list.Count, dialog.m_elements.Count);
		for (int i = 0; i < num; i++)
		{
			Skills.Skill skill = list[i];
			GameObject gameObject = dialog.m_elements[i];
			if (skill == null || skill.m_info == null || gameObject == null)
			{
				continue;
			}
			UITooltip componentInChildren = gameObject.GetComponentInChildren<UITooltip>(includeInactive: true);
			if (!(componentInChildren == null))
			{
				Skills.SkillType skill2 = skill.m_info.m_skill;
				BaseSkill skill3;
				bool flag = SkillRegistry.TryGetCustomSkill(skill2, out skill3) && skill3 != null;
				string vanillaBonusToken = GetVanillaBonusToken(skill2);
				if (flag)
				{
					componentInChildren.m_text = skill3.LocalizedDescription;
				}
				if (!string.IsNullOrEmpty(vanillaBonusToken))
				{
					componentInChildren.m_text = AppendTokenOnce(componentInChildren.m_text, SkillLocalization.Text(vanillaBonusToken));
				}
				if (flag || !string.IsNullOrEmpty(vanillaBonusToken))
				{
					ManagedTooltips.Add(componentInChildren.GetInstanceID());
				}
			}
		}
	}

	private static string AppendTokenOnce(string source, string token)
	{
		if (string.IsNullOrEmpty(token))
		{
			return source ?? string.Empty;
		}
		if (!string.IsNullOrEmpty(source) && source.IndexOf(token, StringComparison.Ordinal) >= 0)
		{
			return source;
		}
		if (string.IsNullOrWhiteSpace(source))
		{
			return token;
		}
		return source.TrimEnd(Array.Empty<char>()) + "\n" + token;
	}

	private static string GetVanillaBonusToken(Skills.SkillType type)
	{
		ExtraSkillsConfig settings = SkillServices.Settings;
		if (settings == null)
		{
			return null;
		}
		if (settings.CombatIdentitiesEnabled.Value)
		{
			switch (type)
			{
			case Skills.SkillType.Swords:
				return "$tag_bes_skill_bonus_swords";
			case Skills.SkillType.Clubs:
				return "$tag_bes_skill_bonus_clubs";
			case Skills.SkillType.Axes:
				return "$tag_bes_skill_bonus_axes";
			case Skills.SkillType.Knives:
				return "$tag_bes_skill_bonus_knives";
			case Skills.SkillType.Polearms:
				return "$tag_bes_skill_bonus_polearms";
			}
			if (type == VanillaSkillTypes.Fists)
			{
				return "$tag_bes_skill_bonus_fists";
			}
			switch (type)
			{
			case Skills.SkillType.Spears:
				return "$tag_bes_skill_bonus_spears";
			case Skills.SkillType.Blocking:
				return "$tag_bes_skill_bonus_blocking";
			case Skills.SkillType.Crossbows:
				return "$tag_bes_skill_bonus_crossbows";
			case Skills.SkillType.Bows:
				return "$tag_bes_skill_bonus_bows";
			}
		}
		if (type == Skills.SkillType.Pickaxes && (settings.MiningBonusEnabled.Value || settings.PickaxeStaminaReductionEnabled.Value || settings.ImprovisedMiningEnabled.Value))
		{
			return "$tag_bes_skill_bonus_pickaxes";
		}
		if (type == Skills.SkillType.Sneak && settings.SneakSpeedBonusEnabled.Value)
		{
			return "$tag_bes_skill_bonus_sneak";
		}
		if (type == Skills.SkillType.WoodCutting && (settings.WoodcuttingBonusEnabled.Value || settings.WoodcuttingVirtualChopEnabled.Value || settings.WoodcuttingSeedReturnEnabled.Value))
		{
			return "$tag_bes_skill_bonus_woodcutting";
		}
		if (type == Skills.SkillType.Farming && settings.FarmingEnhancementsEnabled.Value)
		{
			return "$tag_bes_skill_bonus_farming";
		}
		if (type == Skills.SkillType.Crafting && (settings.CraftingExtraYieldEligibilityFix.Value || settings.MaterialMasteryEnabled.Value))
		{
			return "$tag_bes_skill_bonus_crafting";
		}
		if (type == Skills.SkillType.Cooking && settings.KitchenMasteryEnabled.Value)
		{
			return "$tag_bes_skill_bonus_cooking";
		}
		return null;
	}

	private static void TryApplyDynamicHeight(UITooltip source)
	{
		if (source == null || UITooltip.m_current != source || !ManagedTooltips.Contains(source.GetInstanceID()))
		{
			return;
		}
		GameObject tooltip = UITooltip.m_tooltip;
		if (tooltip == null || !tooltip.activeSelf)
		{
			return;
		}
		Transform transform = Utils.FindChild(tooltip.transform, "Text");
		TMP_Text tMP_Text = ((transform != null) ? transform.GetComponent<TMP_Text>() : null);
		if (tMP_Text == null || tMP_Text.rectTransform == null || string.IsNullOrEmpty(tMP_Text.text))
		{
			return;
		}
		RectTransform rectTransform = tMP_Text.rectTransform;
		float num = rectTransform.rect.width;
		if (num <= 1f)
		{
			num = rectTransform.sizeDelta.x;
		}
		if (num <= 1f)
		{
			num = 250f;
		}
		float num2 = rectTransform.rect.height;
		if (num2 <= 1f)
		{
			num2 = Mathf.Max(1f, rectTransform.sizeDelta.y);
		}
		float num3 = Mathf.Ceil(tMP_Text.GetPreferredValues(tMP_Text.text, num, 10000f).y);
		float num4 = num3 - num2;
		if (num4 <= 1f)
		{
			return;
		}
		num4 += 6f;
		LayoutSnapshot layoutSnapshot = new LayoutSnapshot
		{
			Source = source,
			Root = tooltip,
			BodyText = tMP_Text.text
		};
		HashSet<int> captured = new HashSet<int>();
		Transform transform2 = rectTransform.transform;
		while (transform2 != null)
		{
			RectTransform rectTransform2 = transform2 as RectTransform;
			if (rectTransform2 != null)
			{
				CaptureAndGrow(layoutSnapshot, captured, rectTransform2, num4);
			}
			if (transform2 == tooltip.transform)
			{
				break;
			}
			transform2 = transform2.parent;
		}
		RectTransform rectTransform3 = FindLargestBackgroundRect(tooltip, rectTransform);
		if (rectTransform3 != null)
		{
			CaptureAndGrow(layoutSnapshot, captured, rectTransform3, num4);
		}
		if (layoutSnapshot.Rects.Count > 0)
		{
			s_activeLayout = layoutSnapshot;
		}
	}

	private static RectTransform FindLargestBackgroundRect(GameObject root, RectTransform bodyRect)
	{
		Image[] componentsInChildren = root.GetComponentsInChildren<Image>(includeInactive: true);
		RectTransform result = null;
		float num = 0f;
		float num2 = Mathf.Max(1f, bodyRect.rect.width);
		foreach (Image image in componentsInChildren)
		{
			if (image == null || image.rectTransform == null)
			{
				continue;
			}
			RectTransform rectTransform = image.rectTransform;
			float num3 = Mathf.Abs(rectTransform.rect.width);
			float b = Mathf.Abs(rectTransform.rect.height);
			if (!(num3 < num2 * 0.75f))
			{
				float num4 = num3 * Mathf.Max(1f, b);
				if (num4 > num)
				{
					num = num4;
					result = rectTransform;
				}
			}
		}
		return result;
	}

	private static void CaptureAndGrow(LayoutSnapshot snapshot, HashSet<int> captured, RectTransform rect, float extra)
	{
		if (snapshot != null && !(rect == null))
		{
			int instanceID = rect.GetInstanceID();
			if (captured.Add(instanceID))
			{
				snapshot.Rects.Add(new RectSnapshot
				{
					Rect = rect,
					SizeDelta = rect.sizeDelta
				});
				Vector2 sizeDelta = rect.sizeDelta;
				sizeDelta.y += extra;
				rect.sizeDelta = sizeDelta;
			}
		}
	}

	private static void RestoreActiveLayout()
	{
		LayoutSnapshot layoutSnapshot = s_activeLayout;
		s_activeLayout = null;
		if (layoutSnapshot == null)
		{
			return;
		}
		for (int num = layoutSnapshot.Rects.Count - 1; num >= 0; num--)
		{
			RectSnapshot rectSnapshot = layoutSnapshot.Rects[num];
			if (rectSnapshot != null && !(rectSnapshot.Rect == null))
			{
				try
				{
					rectSnapshot.Rect.sizeDelta = rectSnapshot.SizeDelta;
				}
				catch
				{
				}
			}
		}
	}
}
