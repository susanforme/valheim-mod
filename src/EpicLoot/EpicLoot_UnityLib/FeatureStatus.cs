using System.Text;
using EpicLoot.CraftingV2;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot_UnityLib;

public class FeatureStatus : MonoBehaviour
{
	public EnchantingFeature Feature;

	public Transform UnlockedContainer;

	public Transform LockedContainer;

	public GameObject UnlockedLabel;

	public Image[] Stars;

	public TMP_Text ManyStarsLabel;

	public UITooltip Tooltip;

	public void Awake()
	{
		if (Tooltip != null)
		{
			EnchantingUIController.MakeFeatureUnlockTooltip(Tooltip.gameObject);
		}
	}

	public void OnEnable()
	{
		if (EnchantingTableUI.instance != null && EnchantingTableUI.instance.SourceTable != null)
		{
			EnchantingTableUI.instance.SourceTable.OnFeatureLevelChanged -= OnFeatureLevelChanged;
			EnchantingTableUI.instance.SourceTable.OnFeatureLevelChanged += OnFeatureLevelChanged;
		}
		Refresh();
	}

	public void OnDisable()
	{
		if (EnchantingTableUI.instance != null && EnchantingTableUI.instance.SourceTable != null)
		{
			EnchantingTableUI.instance.SourceTable.OnFeatureLevelChanged -= OnFeatureLevelChanged;
		}
	}

	public void SetFeature(EnchantingFeature feature)
	{
		if (Feature != feature)
		{
			Feature = feature;
			Refresh();
		}
	}

	public void Refresh()
	{
		if (EnchantingTableUI.instance == null || EnchantingTableUI.instance.SourceTable == null)
		{
			return;
		}
		if (!EnchantingTableUI.instance.SourceTable.IsFeatureAvailable(Feature))
		{
			if (UnlockedContainer != null)
			{
				UnlockedContainer.gameObject.SetActive(value: false);
			}
			if (LockedContainer != null)
			{
				LockedContainer.gameObject.SetActive(value: false);
			}
			return;
		}
		bool featureActive;
		if (EnchantingTableUI.instance.SourceTable.IsFeatureLocked(Feature))
		{
			if (UnlockedContainer != null)
			{
				UnlockedContainer.gameObject.SetActive(value: false);
			}
			if (LockedContainer != null)
			{
				LockedContainer.gameObject.SetActive(value: true);
			}
		}
		else
		{
			if (UnlockedContainer != null)
			{
				UnlockedContainer.gameObject.SetActive(value: true);
			}
			if (LockedContainer != null)
			{
				LockedContainer.gameObject.SetActive(value: false);
			}
			int featureLevel = EnchantingTableUI.instance.SourceTable.GetFeatureLevel(Feature);
			if (featureLevel > Stars.Length)
			{
				for (int i = 0; i < Stars.Length; i++)
				{
					Stars[i].gameObject.SetActive(i == 0);
				}
				if (ManyStarsLabel != null)
				{
					ManyStarsLabel.gameObject.SetActive(value: true);
					ManyStarsLabel.text = $"×{featureLevel}";
				}
			}
			else
			{
				for (int j = 0; j < Stars.Length; j++)
				{
					bool active = featureLevel > j && EnchantingUIController.UpgradesActive(Feature, out featureActive);
					Stars[j].gameObject.SetActive(active);
				}
				ManyStarsLabel?.gameObject.SetActive(value: false);
			}
			UnlockedLabel?.SetActive(featureLevel == 0);
		}
		if (Tooltip != null && EnchantingUIController.UpgradesActive(Feature, out featureActive))
		{
			Tooltip.m_topic = Localization.instance.Localize(EnchantingTableUpgrades.GetFeatureName(Feature));
			StringBuilder stringBuilder = new StringBuilder();
			bool flag = EnchantingTableUI.instance.SourceTable.IsFeatureLocked(Feature);
			int featureLevel2 = EnchantingTableUI.instance.SourceTable.GetFeatureLevel(Feature);
			int featureMaxLevel = EnchantingTableUpgrades.GetFeatureMaxLevel(Feature);
			if (flag)
			{
				stringBuilder.AppendLine(Localization.instance.Localize("$mod_epicloot_currentlevel: <color=#AD1616><b>$mod_epicloot_featurelocked</b></color>"));
			}
			else if (featureLevel2 == 0)
			{
				stringBuilder.AppendLine(Localization.instance.Localize("$mod_epicloot_currentlevel: " + $"<color=#1AACEF><b>$mod_epicloot_featureunlocked</b></color> / {featureMaxLevel}"));
			}
			else
			{
				stringBuilder.AppendLine(Localization.instance.Localize("$mod_epicloot_currentlevel: " + $"<color=#EAA800><b>{featureLevel2}</b></color> / {featureMaxLevel}"));
			}
			if (!flag && featureLevel2 > 0)
			{
				string featureUpgradeLevelDescription = EnchantingTableUpgrades.GetFeatureUpgradeLevelDescription(EnchantingTableUI.instance.SourceTable, Feature, featureLevel2);
				stringBuilder.AppendLine("<color=#EAA800>" + featureUpgradeLevelDescription + "</color>");
			}
			stringBuilder.AppendLine();
			stringBuilder.AppendLine(Localization.instance.Localize(EnchantingTableUpgrades.GetFeatureDescription(Feature)));
			Tooltip.m_text = Localization.instance.Localize(stringBuilder.ToString());
		}
	}

	private void OnFeatureLevelChanged(EnchantingFeature feature, int _)
	{
		if (isActiveAndEnabled && feature == Feature)
		{
			Refresh();
		}
	}
}
