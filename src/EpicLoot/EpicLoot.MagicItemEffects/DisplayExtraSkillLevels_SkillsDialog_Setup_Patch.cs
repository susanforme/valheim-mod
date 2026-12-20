using System.Collections.Generic;
using HarmonyLib;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(SkillsDialog), "Setup")]
public static class DisplayExtraSkillLevels_SkillsDialog_Setup_Patch
{
	[UsedImplicitly]
	private static void Postfix(SkillsDialog __instance, Player player)
	{
		List<Skills.Skill> skillList = player.m_skills.GetSkillList();
		List<GameObject> list = new List<GameObject>();
		if (EpicLoot.HasAuga)
		{
			InventoryGui componentInParent = __instance.gameObject.GetComponentInParent<InventoryGui>();
			if (componentInParent == null)
			{
				return;
			}
			Transform transform = Utils.FindChild(componentInParent.transform, "SkillElementsContainer");
			if (transform == null)
			{
				return;
			}
			for (int i = 0; i < transform.childCount; i++)
			{
				list.Add(transform.GetChild(i).gameObject);
			}
		}
		else
		{
			list = __instance.m_elements;
		}
		foreach (GameObject item in list)
		{
			UITooltip tooltipComponent = item.GetComponentInChildren<UITooltip>();
			if (tooltipComponent == null)
			{
				continue;
			}
			if (EpicLoot.HasAuga)
			{
				tooltipComponent.m_topic = string.Empty;
			}
			Skills.Skill skill = skillList.Find((Skills.Skill s) => s.m_info.m_description == tooltipComponent.m_text);
			if (skill == null)
			{
				continue;
			}
			int num = AddSkillLevel_Skills_GetSkillFactor_Patch.SkillIncrease(player, skill.m_info.m_skill);
			if (num > 0)
			{
				Transform transform2 = Utils.FindChild(item.transform, "bar");
				if (EpicLoot.HasAuga)
				{
					transform2 = Utils.FindChild(item.transform, "ProgressBarLevel");
				}
				if (transform2 == null)
				{
					continue;
				}
				GameObject gameObject = Utils.FindChild(item.transform, "extrabar")?.gameObject;
				if (gameObject == null)
				{
					gameObject = Object.Instantiate(transform2.gameObject, transform2.parent);
					gameObject.transform.SetSiblingIndex(transform2.GetSiblingIndex());
					gameObject.name = "extrabar";
				}
				gameObject.SetActive(value: true);
				if (EpicLoot.HasAuga)
				{
					Image component = gameObject.GetComponent<Image>();
					component.color = EpicLoot.GetRarityColorARGB(ItemRarity.Magic);
					component.fillAmount = Mathf.Lerp(0f, 0.75f, (skill.m_level + (float)num) / 100f);
				}
				else
				{
					RectTransform component2 = gameObject.GetComponent<RectTransform>();
					component2.sizeDelta = new Vector2((skill.m_level + (float)num) * 1.6f, component2.sizeDelta.y);
					gameObject.GetComponent<Image>().color = EpicLoot.GetRarityColorARGB(ItemRarity.Magic);
				}
				Transform transform3 = Utils.FindChild(item.transform, "leveltext");
				if (EpicLoot.HasAuga)
				{
					transform3 = Utils.FindChild(item.transform, "SkillLevel");
					tooltipComponent.m_topic = $" <color={EpicLoot.GetRarityColor(ItemRarity.Magic)}>+{num}</color>";
					TMP_Text tMP_Text = ((transform3 != null) ? transform3.GetComponent<TMP_Text>() : null);
					if (tMP_Text != null)
					{
						tMP_Text.text += tooltipComponent.m_topic;
					}
				}
				else
				{
					transform3.GetComponent<TMP_Text>().text += $" <color={EpicLoot.GetRarityColor(ItemRarity.Magic)}>+{num}</color>";
				}
			}
			else
			{
				Transform transform4 = Utils.FindChild(item.transform, "extrabar");
				if (transform4 != null)
				{
					transform4.gameObject.SetActive(value: false);
				}
			}
		}
	}
}
