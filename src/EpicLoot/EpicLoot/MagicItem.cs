using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using EpicLoot.LegendarySystem;
using EpicLoot.MagicItemEffects;
using EpicLoot.ShardStones;
using UnityEngine;

namespace EpicLoot;

[Serializable]
public class MagicItem
{
	public int Version = 3;

	public ItemRarity Rarity;

	public List<MagicItemEffect> Effects = new List<MagicItemEffect>();

	public string TypeNameOverride;

	public int AugmentedEffectIndex = -1;

	public List<int> AugmentedEffectIndices = new List<int>();

	public List<int> TemperedEffectIndices = new List<int>();

	public string DisplayName;

	public string LegendaryID;

	public string SetID;

	public bool IsUnidentified;

	public int SocketCount;

	public List<SocketedEffect> Sockets = new List<SocketedEffect>();

	internal static bool ForceEffectDetails;

	private static readonly Dictionary<string, Func<float, object[]>> DisplayValueProviders = new Dictionary<string, Func<float, object[]>>();

	private static readonly Dictionary<string, (string DisplayText, Func<float, object[]> Args)> LiveReadouts = new Dictionary<string, (string, Func<float, object[]>)>();

	public static bool ShowEffectDetails
	{
		get
		{
			if (!ForceEffectDetails && !ZInput.GetKey(KeyCode.LeftShift) && !ZInput.GetKey(KeyCode.RightShift))
			{
				return ZInput.GetButton("JoyLTrigger");
			}
			return true;
		}
	}

	public string GetItemTypeName(ItemDrop.ItemData baseItem)
	{
		if (!string.IsNullOrEmpty(TypeNameOverride))
		{
			return TypeNameOverride;
		}
		return Localization.instance.Localize(baseItem.m_shared.m_name).ToLowerInvariant();
	}

	public string GetMagicEffectPip(int effectIndex)
	{
		return GetMagicEffectPip(GetEffectMarker(effectIndex));
	}

	public static string GetMagicEffectPip(string marker)
	{
		if (!(marker == "Augmented"))
		{
			if (marker == "Tempered")
			{
				return "▲";
			}
			if (!EpicLoot.HasAuga)
			{
				return "◆";
			}
			return "♦";
		}
		if (!EpicLoot.HasAuga)
		{
			return "▼";
		}
		return "▾";
	}

	public string GetEffectMarker(int index)
	{
		if (IsEffectAugmented(index))
		{
			return "Augmented";
		}
		if (!HasBeenTempered(index))
		{
			return "Plain";
		}
		return "Tempered";
	}

	public bool HasBeenTempered(int index)
	{
		return TemperedEffectIndices.Contains(index);
	}

	public Color GetColor()
	{
		if (ColorUtility.TryParseHtmlString(GetColorString(), out var color))
		{
			return color;
		}
		return Color.white;
	}

	public string GetColorString()
	{
		return EpicLoot.GetRarityColor(Rarity);
	}

	public int GetUsedSocketCount()
	{
		return Sockets.Count;
	}

	public int GetOpenSocketCount()
	{
		return Mathf.Max(0, SocketCount - Sockets.Count);
	}

	public bool HasSockets()
	{
		return SocketCount > 0;
	}

	public bool HasOpenSocket()
	{
		return GetOpenSocketCount() > 0;
	}

	public IEnumerable<MagicItemEffect> GetSocketedEffects()
	{
		for (int i = 0; i < Sockets.Count; i++)
		{
			if (Sockets[i] != null && Sockets[i].IsActive())
			{
				yield return GetSocketEffect(i);
			}
		}
	}

	public MagicItemEffect GetSocketEffect(int index)
	{
		MagicItemEffect magicItemEffect = Sockets[index]?.Effect;
		if (magicItemEffect == null)
		{
			return null;
		}
		float runeStackMultiplier = ShardSocketManager.GetRuneStackMultiplier(this, index);
		if (!(runeStackMultiplier < 1f))
		{
			return magicItemEffect;
		}
		return new MagicItemEffect(magicItemEffect.EffectType, DecayedSocketValue(magicItemEffect.EffectValue, runeStackMultiplier));
	}

	private float GetSocketEffectValue(int index)
	{
		float effectValue = Sockets[index].Effect.EffectValue;
		float runeStackMultiplier = ShardSocketManager.GetRuneStackMultiplier(this, index);
		if (!(runeStackMultiplier < 1f))
		{
			return effectValue;
		}
		return DecayedSocketValue(effectValue, runeStackMultiplier);
	}

	public float GetSocketStackMultiplier(int index)
	{
		SocketedEffect socketedEffect = Sockets[index];
		if (socketedEffect.ShardType == ShardType.None)
		{
			return ShardSocketManager.GetRuneStackMultiplier(this, index);
		}
		return socketedEffect.StackMultiplier;
	}

	private static float DecayedSocketValue(float value, float multiplier)
	{
		return (float)Math.Round(value * multiplier, 2);
	}

	public List<MagicItemEffect> GetEffects(string effectType = null, bool includeSocketed = false)
	{
		IEnumerable<MagicItemEffect> enumerable = Effects;
		if (includeSocketed && Sockets.Count > 0)
		{
			enumerable = enumerable.Concat(GetSocketedEffects());
		}
		if (effectType != null)
		{
			return enumerable.Where((MagicItemEffect x) => x.EffectType == effectType).ToList();
		}
		return enumerable.ToList();
	}

	public float GetTotalEffectValue(string effectType, float scale = 1f, bool includeSocketed = true)
	{
		return SumEffectValue(effectType, scale, includeSocketed);
	}

	public float SumEffectValue(string effectType, float scale = 1f, bool includeSocketed = true)
	{
		float num = 0f;
		for (int i = 0; i < Effects.Count; i++)
		{
			if (Effects[i].EffectType == effectType)
			{
				num += Effects[i].EffectValue;
			}
		}
		if (includeSocketed)
		{
			for (int j = 0; j < Sockets.Count; j++)
			{
				SocketedEffect socketedEffect = Sockets[j];
				if (socketedEffect != null && socketedEffect.IsActive() && socketedEffect.Effect.EffectType == effectType)
				{
					num += GetSocketEffectValue(j);
				}
			}
		}
		return num * scale;
	}

	public bool HasEffect(string effectType, bool checkHealthCritical = false, bool includeSocketed = false)
	{
		if (Effects.Exists((MagicItemEffect x) => x.EffectType == effectType))
		{
			return true;
		}
		if (includeSocketed && Sockets.Exists((SocketedEffect x) => x != null && x.IsActive() && x.Effect.EffectType == effectType))
		{
			return true;
		}
		if (checkHealthCritical)
		{
			return HasEffect(ModifyWithLowHealth.EffectNameWithLowHealth(effectType), checkHealthCritical: false, includeSocketed);
		}
		return false;
	}

	public bool HasAnyEffect(IEnumerable<string> effectTypes)
	{
		return Effects.Any((MagicItemEffect x) => effectTypes.Contains(x.EffectType));
	}

	public bool CanBeDisenchanted()
	{
		return Effects.All((MagicItemEffect x) => !MagicItemEffectDefinitions.TryGet(x.EffectType, out var effectDef) || effectDef.CanBeDisenchanted);
	}

	public static void RegisterDisplayValues(string effectType, Func<float, object[]> provider)
	{
		if (!string.IsNullOrEmpty(effectType) && provider != null)
		{
			DisplayValueProviders[effectType] = provider;
		}
	}

	private static object[] GetDisplayArgs(string effectType, float value)
	{
		if (!string.IsNullOrEmpty(effectType) && DisplayValueProviders.TryGetValue(effectType, out var value2))
		{
			object[] array = value2(value);
			if (array != null && array.Length != 0)
			{
				return array;
			}
		}
		if (!ModifyWithLowHealth.IsHealthCriticalEffect(effectType))
		{
			return new object[1] { value };
		}
		return new object[2]
		{
			value,
			ModifyWithLowHealth.GetLowHealthDisplayPercent(Player.m_localPlayer)
		};
	}

	private static string FormatDisplayText(string displayText, object[] args)
	{
		string text = Localization.instance.Localize(displayText);
		try
		{
			return string.Format(text, args);
		}
		catch (FormatException ex)
		{
			EpicLoot.LogWarning("DisplayText format error for '" + text + "': " + ex.Message);
			return text;
		}
	}

	public static void RegisterLiveReadout(string effectType, string displayText, Func<float, object[]> args)
	{
		if (!string.IsNullOrEmpty(effectType) && !string.IsNullOrEmpty(displayText) && args != null)
		{
			LiveReadouts[effectType] = (displayText, args);
		}
	}

	public static string GetEffectText(MagicItemEffectDefinition effectDef, float value)
	{
		string text = FormatDisplayText(effectDef.DisplayText, GetDisplayArgs(effectDef.Type, value));
		if (string.IsNullOrEmpty(effectDef.Type) || !LiveReadouts.TryGetValue(effectDef.Type, out (string, Func<float, object[]>) value2))
		{
			return text;
		}
		object[] array = value2.Item2(value);
		if (array != null)
		{
			return text + " (" + FormatDisplayText(value2.Item1, array) + ")";
		}
		return text;
	}

	private static object[] GetRangeArgs(string effectType, MagicItemEffectDefinition.ValueDef values)
	{
		if (values == null)
		{
			return GetGenericArgs(effectType, string.Empty);
		}
		object[] displayArgs = GetDisplayArgs(effectType, values.MinValue);
		object[] displayArgs2 = GetDisplayArgs(effectType, values.MaxValue);
		object[] array = new object[displayArgs.Length];
		for (int i = 0; i < displayArgs.Length; i++)
		{
			object obj = displayArgs[i];
			object obj2 = ((i < displayArgs2.Length) ? displayArgs2[i] : displayArgs[i]);
			array[i] = ((obj is float a && obj2 is float b && !Mathf.Approximately(a, b)) ? $"({obj}-{obj2})" : $"{obj}");
		}
		return array;
	}

	public static string GetEffectTextRange(MagicItemEffectDefinition effectDef, MagicItemEffectDefinition.ValueDef values)
	{
		return FormatDisplayText(effectDef.DisplayText, GetRangeArgs(effectDef.Type, values));
	}

	public static string GetEffectDescriptionRange(MagicItemEffectDefinition effectDef, MagicItemEffectDefinition.ValueDef values)
	{
		object[] rangeArgs = GetRangeArgs(effectDef.Type, values);
		string text = FormatDisplayText(effectDef.Description, rangeArgs);
		if (rangeArgs.Length == 0)
		{
			return text;
		}
		return text.Replace("<b><color=yellow>X</color></b>", $"<b><color=yellow>{rangeArgs[0]}</color></b>");
	}

	private static object[] GetGenericArgs(string effectType, string valueToken)
	{
		object[] displayArgs = GetDisplayArgs(effectType, 1f);
		object[] displayArgs2 = GetDisplayArgs(effectType, 2f);
		object[] array = new object[displayArgs.Length];
		for (int i = 0; i < displayArgs.Length; i++)
		{
			bool flag = i < displayArgs2.Length && object.Equals(displayArgs[i], displayArgs2[i]);
			array[i] = (flag ? displayArgs[i] : valueToken);
		}
		return array;
	}

	public static string GetEffectTextGeneric(MagicItemEffectDefinition effectDef, string valueToken)
	{
		return FormatDisplayText(effectDef.DisplayText, GetGenericArgs(effectDef.Type, valueToken));
	}

	public static string GetEffectText(MagicItemEffect effect, ItemRarity rarity, bool showRange, string legendaryID, MagicItemEffectDefinition.ValueDef valuesOverride)
	{
		MagicItemEffectDefinition magicItemEffectDefinition = MagicItemEffectDefinitions.Get(effect.EffectType);
		string text = GetEffectText(magicItemEffectDefinition, effect.EffectValue);
		MagicItemEffectDefinition.ValueDef rollRange = MagicItemEffectDefinitions.GetRollRange(magicItemEffectDefinition, rarity, legendaryID, valuesOverride);
		if (showRange && rollRange != null && !Mathf.Approximately(rollRange.MinValue, rollRange.MaxValue))
		{
			text += $" [{rollRange.MinValue}-{rollRange.MaxValue}]";
		}
		return text;
	}

	public static string GetEffectText(MagicItemEffect effect, ItemRarity rarity, bool showRange, string legendaryID = null)
	{
		return GetEffectText(effect, rarity, showRange, legendaryID, null);
	}

	public static string GetEffectText(MagicItemEffect effect, MagicItemEffectDefinition.ValueDef valuesOverride)
	{
		return GetEffectText(effect, ItemRarity.Legendary, showRange: false, null, valuesOverride);
	}

	public static string GetEffectDetailBlock(MagicItemEffect effect, ItemRarity rarity, string legendaryID, MagicItemEffectDefinition.ValueDef valuesOverride, string indent)
	{
		if (!MagicItemEffectDefinitions.TryGet(effect.EffectType, out var effectDef))
		{
			return string.Empty;
		}
		MagicItemEffectDefinition.ValueDef rollRange = MagicItemEffectDefinitions.GetRollRange(effectDef, rarity, legendaryID, valuesOverride);
		StringBuilder stringBuilder = new StringBuilder();
		if (!string.IsNullOrEmpty(effectDef.Description))
		{
			stringBuilder.Append(indent + GetEffectDescription(effectDef, effect.EffectValue) + "\n");
		}
		if (rollRange != null && !Mathf.Approximately(rollRange.MinValue, rollRange.MaxValue))
		{
			stringBuilder.Append($"{indent}$mod_epicloot_detail_range: [{rollRange.MinValue}-{rollRange.MaxValue}]\n");
		}
		if (effectDef.Config != null && effectDef.Config.Count > 0)
		{
			foreach (KeyValuePair<string, float> item in effectDef.Config)
			{
				stringBuilder.Append($"{indent}{effectDef.GetConfigLabel(item.Key)}: {item.Value:0.###}\n");
			}
		}
		return stringBuilder.ToString();
	}

	public static string GetEffectDescription(MagicItemEffectDefinition effectDef, float value)
	{
		return ApplyValueToDescription(FormatDisplayText(effectDef.Description, GetDisplayArgs(effectDef.Type, value)), value);
	}

	public static string GetEffectDescriptionGeneric(MagicItemEffectDefinition effectDef, string valueToken)
	{
		return FormatDisplayText(effectDef.Description, GetGenericArgs(effectDef.Type, valueToken));
	}

	private static string ApplyValueToDescription(string localizedDescription, float value)
	{
		return localizedDescription.Replace("<b><color=yellow>X</color></b>", $"<b><color=yellow>{value:0.#}</color></b>");
	}

	public void ReplaceEffect(int index, MagicItemEffect newEffect)
	{
		if (index < 0 || index >= Effects.Count)
		{
			EpicLoot.LogError("Tried to replace effect on magic item outside of the range of the effects list!");
			return;
		}
		SetEffectAsAugmented(index);
		MagicItemEffect magicItemEffect = Effects[index];
		if (magicItemEffect != newEffect && (magicItemEffect == null || newEffect == null || !(magicItemEffect.EffectType == newEffect.EffectType) || !Mathf.Approximately(magicItemEffect.EffectValue, newEffect.EffectValue)))
		{
			TemperedEffectIndices.Remove(index);
		}
		Effects[index] = newEffect;
	}

	public void RemoveEffectAt(int index)
	{
		if (index < 0 || index >= Effects.Count)
		{
			EpicLoot.LogError("Tried to remove effect on magic item outside of the range of the effects list!");
			return;
		}
		Effects.RemoveAt(index);
		if (AugmentedEffectIndex == index)
		{
			AugmentedEffectIndex = -1;
		}
		else if (AugmentedEffectIndex > index)
		{
			AugmentedEffectIndex--;
		}
		RemoveHistoryIndex(AugmentedEffectIndices, index);
		RemoveHistoryIndex(TemperedEffectIndices, index);
	}

	private static void RemoveHistoryIndex(List<int> indices, int removedIndex)
	{
		if (indices == null)
		{
			return;
		}
		indices.RemoveAll((int x) => x == removedIndex);
		for (int num = 0; num < indices.Count; num++)
		{
			if (indices[num] > removedIndex)
			{
				indices[num]--;
			}
		}
	}

	public bool IsEffectAugmented(int index)
	{
		if (AugmentedEffectIndex != index)
		{
			return AugmentedEffectIndices.Contains(index);
		}
		return true;
	}

	public void SetEffectAsAugmented(int index)
	{
		if (AugmentedEffectIndex != index && !IsEffectAugmented(index))
		{
			AugmentedEffectIndices.Add(index);
		}
	}

	public int GetAugmentCount()
	{
		return ((AugmentedEffectIndex >= 0) ? 1 : 0) + AugmentedEffectIndices.Count;
	}

	public bool IsUniqueLegendary()
	{
		return !string.IsNullOrEmpty(LegendaryID);
	}

	public LegendaryInfo GetLegendaryInfo()
	{
		if (IsUniqueLegendary())
		{
			UniqueLegendaryHelper.TryGetLegendaryInfo(LegendaryID, out var legendaryInfo);
			return legendaryInfo;
		}
		return null;
	}

	public string GetFirstEquipEffect(out FxAttachMode mode)
	{
		foreach (MagicItemEffect effect in Effects)
		{
			if (MagicItemEffectDefinitions.TryGet(effect.EffectType, out var effectDef) && !string.IsNullOrEmpty(effectDef.EquipFx))
			{
				mode = effectDef.EquipFxMode;
				return effectDef.EquipFx;
			}
		}
		mode = FxAttachMode.None;
		return null;
	}

	public bool IsLegendarySetItem()
	{
		return !string.IsNullOrEmpty(SetID);
	}
}
