using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using EpicLoot.Config;
using Newtonsoft.Json;
using UnityEngine;

namespace EpicLoot;

public class TemperData
{
	private const string SUCCESS_GREEN = "#22bb33";

	public const string FAIL_RED = "#CC0000";

	private const string CRIT_SUCCESS_GOLD = "#FFD700";

	private readonly ItemDrop.ItemData itemData;

	private readonly MagicItem magicItem;

	private readonly MagicItemEffect selectedEffect;

	private MagicItemEffectDefinition selectedDefinition;

	public readonly MagicItemEffectDefinition.ValueDef selectedValues;

	private readonly string rarityColor;

	private readonly MagicItem _tempItem;

	private float _tempValue;

	private float _tempIncrement;

	private float _tempUpdatedValue;

	public readonly float probability;

	private bool critical;

	private readonly int indexOfEffect;

	private static float BASE_CHANCE => Mathf.Clamp01(ELConfig.TemperBaseChance.Value);

	private static float OVER_TEMPERED_DECREMENT => Mathf.Clamp01(ELConfig.TemperDecrement.Value);

	public static bool CAN_DOWNGRADE => ELConfig.TemperFailDowngrades.Value;

	public static bool CAN_DESTROY_ITEM => ELConfig.TemperDestroysItem.Value;

	public static float DESTROY_CHANCE => Mathf.Clamp01(ELConfig.TemperChanceToDestroy.Value);

	public bool success { get; private set; }

	private static MagicItemEffectDefinition.ValueDef ResolveValues(MagicItem magicItem, MagicItemEffectDefinition def)
	{
		return MagicItemEffectDefinitions.GetRollRange(def, magicItem.Rarity, magicItem.LegendaryID);
	}

	public static MagicItemEffectDefinition.ValueDef GetTemperRange(MagicItem magicItem, MagicItemEffect effect)
	{
		return MagicItemEffectDefinitions.GetRollRange(magicItem, effect.EffectType);
	}

	public static bool IsTemperable(MagicItem magicItem, MagicItemEffect effect)
	{
		MagicItemEffectDefinition.ValueDef temperRange = GetTemperRange(magicItem, effect);
		if (temperRange != null && temperRange.Increment > 0f)
		{
			return temperRange.MaxValue > 0f;
		}
		return false;
	}

	public TemperData(ItemDrop.ItemData itemData, string effectType)
	{
		this.itemData = itemData;
		magicItem = itemData.GetMagicItem();
		selectedEffect = magicItem.GetEffects(effectType)[0];
		selectedDefinition = MagicItemEffectDefinitions.Get(effectType);
		selectedValues = GetTemperRange(magicItem, selectedEffect);
		rarityColor = EpicLoot.GetRarityColor(magicItem.Rarity);
		if (selectedValues == null)
		{
			probability = 0f;
			return;
		}
		probability = CalculateProbability();
		_tempItem = new MagicItem
		{
			Version = magicItem.Version,
			Rarity = magicItem.Rarity,
			TypeNameOverride = magicItem.TypeNameOverride,
			AugmentedEffectIndex = magicItem.AugmentedEffectIndex,
			AugmentedEffectIndices = new List<int>(magicItem.AugmentedEffectIndices),
			TemperedEffectIndices = new List<int>(magicItem.TemperedEffectIndices),
			DisplayName = magicItem.DisplayName,
			LegendaryID = magicItem.LegendaryID,
			SetID = magicItem.SetID,
			IsUnidentified = magicItem.IsUnidentified,
			SocketCount = magicItem.SocketCount,
			Sockets = magicItem.Sockets.Select((SocketedEffect socket) => new SocketedEffect
			{
				Version = socket.Version,
				Effect = ((socket.Effect != null) ? new MagicItemEffect(socket.Effect.EffectType, socket.Effect.EffectValue) : null),
				SourcePrefab = socket.SourcePrefab,
				SourceRarity = socket.SourceRarity,
				ShardType = socket.ShardType,
				StackMultiplier = socket.StackMultiplier
			}).ToList()
		};
		for (int num = 0; num < magicItem.Effects.Count; num++)
		{
			MagicItemEffect magicItemEffect = magicItem.Effects[num];
			MagicItemEffect magicItemEffect2 = new MagicItemEffect(magicItemEffect.EffectType, magicItemEffect.EffectValue);
			if (magicItemEffect2.EffectType == effectType)
			{
				_tempValue = magicItemEffect2.EffectValue;
				_tempIncrement = selectedValues.Increment;
				magicItemEffect2.EffectValue += selectedValues.Increment;
				_tempUpdatedValue = magicItemEffect2.EffectValue;
				indexOfEffect = num;
			}
			_tempItem.Effects.Add(magicItemEffect2);
		}
	}

	public void RollOutcome()
	{
		if (selectedValues == null || _tempItem == null)
		{
			success = false;
			critical = false;
		}
		else
		{
			success = UnityEngine.Random.value <= probability;
			critical = UnityEngine.Random.value <= GetCriticalSuccessChance();
		}
	}

	public void OnSuccess()
	{
		float steps = (critical ? 2f : 1f);
		if (SaveToLiveItem((float value) => value + _tempIncrement * steps, markTempered: true))
		{
			UpdateLog(critical ? "#FFD700" : "#22bb33");
		}
	}

	public void OnFail()
	{
		if (_tempItem != null)
		{
			if (!CAN_DOWNGRADE)
			{
				_tempValue = selectedEffect.EffectValue;
				_tempUpdatedValue = _tempValue;
				UpdateLog("#CC0000");
			}
			else if (SaveToLiveItem((float value) => Mathf.Min(value, Mathf.Max(selectedValues.MinValue, value - selectedValues.Increment)), markTempered: false))
			{
				UpdateLog("#CC0000");
			}
		}
	}

	private bool SaveToLiveItem(Func<float, float> outcome, bool markTempered)
	{
		MagicItem magicItem = itemData.GetMagicItem();
		if (magicItem == null || indexOfEffect >= magicItem.Effects.Count || magicItem.Effects[indexOfEffect].EffectType != selectedEffect.EffectType)
		{
			EpicLoot.LogWarning("The tempered item changed its enchantments during the temper; it was left unchanged.");
			return false;
		}
		MagicItem result = JsonConvert.DeserializeObject<MagicItem>(JsonConvert.SerializeObject(magicItem));
		MagicItemEffect magicItemEffect = result.Effects[indexOfEffect];
		_tempValue = magicItemEffect.EffectValue;
		magicItemEffect.EffectValue = outcome(magicItemEffect.EffectValue);
		_tempUpdatedValue = magicItemEffect.EffectValue;
		if (markTempered && !result.TemperedEffectIndices.Contains(indexOfEffect))
		{
			result.TemperedEffectIndices.Add(indexOfEffect);
		}
		API.WithChangeReason("Temper", () =>
		{
			itemData.SaveMagicItem(result);
		});
		return true;
	}

	private void UpdateLog(string color)
	{
		string effectTextGeneric = MagicItem.GetEffectTextGeneric(selectedDefinition, $"{_tempValue} → {_tempUpdatedValue}");
		TemperPanel.Instance.UpdateLog("<color=" + color + ">" + effectTextGeneric + "</color>");
	}

	public string GetTooltip()
	{
		bool flag = ZInput.GetKey(KeyCode.LeftShift) || ZInput.GetKey(KeyCode.RightShift) || ZInput.GetButton("JoyLStick") || ZInput.GetButton("JoyRStick");
		StringBuilder stringBuilder = new StringBuilder();
		if (_tempItem == null)
		{
			return string.Empty;
		}
		stringBuilder.Append("<color=" + rarityColor + ">" + itemData.GetDisplayName() + "\n\n");
		for (int i = 0; i < _tempItem.Effects.Count; i++)
		{
			MagicItemEffect magicItemEffect = _tempItem.Effects[i];
			string magicEffectPip = _tempItem.GetMagicEffectPip(i);
			MagicItemEffectDefinition magicItemEffectDefinition = MagicItemEffectDefinitions.Get(magicItemEffect.EffectType);
			string text = ((!(magicItemEffect.EffectType == selectedEffect.EffectType)) ? MagicItem.GetEffectText(magicItemEffectDefinition, magicItemEffect.EffectValue) : MagicItem.GetEffectTextGeneric(magicItemEffectDefinition, string.Format("{0} <color={1}>→ {2}</color>", magicItemEffect.EffectValue - selectedValues.Increment, "#22bb33", magicItemEffect.EffectValue)));
			if (flag)
			{
				MagicItemEffectDefinition.ValueDef valueDef = ResolveValues(magicItem, magicItemEffectDefinition);
				if (valueDef != null && !Mathf.Approximately(valueDef.MinValue, valueDef.MaxValue))
				{
					text += $"\n[{valueDef.MinValue}-{valueDef.MaxValue}]";
				}
			}
			stringBuilder.AppendLine(magicEffectPip + " " + text);
		}
		stringBuilder.Append("</color>");
		return stringBuilder.ToString();
	}

	private float CalculateProbability()
	{
		float num = 0f;
		if (selectedEffect.EffectValue > selectedValues.MaxValue && selectedValues.Increment > 0f)
		{
			num = (selectedEffect.EffectValue - selectedValues.MaxValue) / selectedValues.Increment * OVER_TEMPERED_DECREMENT;
		}
		return 1f - Mathf.Clamp01(selectedEffect.EffectValue / selectedValues.MaxValue - (BASE_CHANCE - num));
	}

	public float GetCriticalSuccessChance()
	{
		return Mathf.Clamp01(1f - selectedEffect.EffectValue / selectedValues.MaxValue);
	}

	public float GetDestroyChance()
	{
		if (!CAN_DESTROY_ITEM)
		{
			return 0f;
		}
		return (1f - probability) * DESTROY_CHANCE;
	}

	public float GetDowngradeChance()
	{
		if (!CAN_DOWNGRADE || selectedValues == null || selectedEffect.EffectValue <= selectedValues.MinValue)
		{
			return 0f;
		}
		return (1f - probability) * (CAN_DESTROY_ITEM ? (1f - DESTROY_CHANCE) : 1f);
	}
}
