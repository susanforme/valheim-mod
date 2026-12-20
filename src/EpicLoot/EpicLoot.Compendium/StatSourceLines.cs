using System;
using System.Collections.Generic;
using EpicLoot.LegendarySystem;
using EpicLoot.MagicItemEffects;

namespace EpicLoot.Compendium;

public static class StatSourceLines
{
	public const string SourceColor = "#c0c0c0ff";

	public const string DormantColor = "#6f6f6fff";

	private static readonly HashSet<string> _shown = new HashSet<string>();

	public static IReadOnlyCollection<string> Shown => _shown;

	public static string Grey(string text)
	{
		return "<color=#c0c0c0ff>" + text + "</color>";
	}

	public static void BeginBuild()
	{
		_shown.Clear();
	}

	public static void MarkShown(string effectType)
	{
		if (!string.IsNullOrEmpty(effectType))
		{
			_shown.Add(effectType);
		}
	}

	public static bool IsDormant(string effectType)
	{
		if (ModifyWithLowHealth.IsHealthCriticalEffect(effectType))
		{
			return !ModifyWithLowHealth.PlayerHasLowHealth(Player.m_localPlayer);
		}
		return false;
	}

	public static string Source(string effectType, string text)
	{
		if (!IsDormant(effectType))
		{
			return Grey(text);
		}
		return "<color=#6f6f6fff><i>" + text + "</i></color>";
	}

	public static IEnumerable<string> GetMagicSources(Player player, string effectType, Func<ItemDrop.ItemData, bool> include = null)
	{
		if (string.IsNullOrEmpty(effectType))
		{
			yield break;
		}
		MarkShown(effectType);
		foreach (ItemDrop.ItemData item in player.GetMagicEquipment())
		{
			if (include != null && !include(item))
			{
				continue;
			}
			foreach (MagicItemEffect effect in item.GetMagicItem().GetEffects(effectType, includeSocketed: true))
			{
				yield return Source(effectType, MagicItem.GetEffectText(effect, item.GetRarity(), showRange: false) + " (" + item.GetDecoratedName() + ")");
			}
		}
		MagicItemEffectDefinition definition = MagicItemEffectDefinitions.Get(effectType);
		foreach (LegendarySetProgress progress in SetBonusEvaluator.GetEquippedSetProgress(player))
		{
			foreach (SetBonusInfo setBonuse in progress.Set.SetBonuses)
			{
				if (setBonuse.Effect != null && !(setBonuse.Effect.Type != effectType))
				{
					ItemRarity? tier = progress.GetTier(setBonuse);
					if (tier.HasValue)
					{
						float bonusValue = SetBonusEvaluator.GetBonusValue(setBonuse, tier.Value);
						yield return Source(effectType, MagicItem.GetEffectText(definition, bonusValue) + " (" + progress.Set.Name + ")");
					}
				}
			}
		}
	}
}
