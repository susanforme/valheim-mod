using System;
using System.Collections.Generic;
using System.Linq;
using Common;
using Newtonsoft.Json.Linq;

namespace EpicLoot.LegendarySystem;

public static class UniqueLegendaryHelper
{
	internal static LegendaryItemConfig Config;

	public static readonly Dictionary<string, LegendaryInfo> AllUniques = new Dictionary<string, LegendaryInfo>();

	public static readonly Dictionary<string, LegendarySetInfo> AllSets = new Dictionary<string, LegendarySetInfo>();

	public static readonly Dictionary<string, LegendarySetInfo> ItemsToSetMap = new Dictionary<string, LegendarySetInfo>();

	public static readonly LegendaryInfo GenericLegendaryInfo = new LegendaryInfo
	{
		ID = "GenericLegendaryInfo"
	};

	private static readonly List<ItemRarity> DefaultRarities = new List<ItemRarity> { ItemRarity.Legendary };

	private const string RaritiesField = "Rarities";

	private static readonly List<string> _buildIssues = new List<string>();

	private static readonly HashSet<string> _reportedIssues = new HashSet<string>();

	private static bool _validationEnabled;

	private static readonly HashSet<List<ItemRarity>> _inheritedPieceRarities = new HashSet<List<ItemRarity>>();

	public static event Action OnSetupLegendaryItemConfig;

	public static void Initialize(LegendaryItemConfig config)
	{
		if (config == null)
		{
			EpicLoot.LogWarning("UniqueLegendaryHelper.Initialize called with a null config; keeping the currently loaded legendaries.");
			return;
		}
		Config = config;
		_reportedIssues.Clear();
		_inheritedPieceRarities.Clear();
		OnSetupLegendaryItemConfig?.Invoke();
		RefreshDerived();
	}

	public static LegendaryItemConfig GetCFG()
	{
		return Config;
	}

	internal static void EnableValidation()
	{
		_validationEnabled = true;
		Validate();
	}

	internal static void RefreshDerived()
	{
		if (Config == null)
		{
			Config = new LegendaryItemConfig();
		}
		AllSets.Clear();
		ItemsToSetMap.Clear();
		AllUniques.Clear();
		_buildIssues.Clear();
		Dictionary<string, List<ItemRarity>> blockRarities = GetBlockRarities();
		AddSets(Config.MythicSets, ItemRarity.Mythic, blockRarities);
		AddSets(Config.LegendarySets, ItemRarity.Legendary, blockRarities);
		AddUniques(Config.MythicItems, ItemRarity.Mythic);
		AddUniques(Config.LegendaryItems, ItemRarity.Legendary);
		foreach (KeyValuePair<string, LegendarySetInfo> item in ItemsToSetMap)
		{
			if (AllUniques.TryGetValue(item.Key, out var value))
			{
				ApplySetRarities(value, item.Value);
			}
		}
		EquipmentEffectCache.ResetAll();
		if (_validationEnabled)
		{
			Validate();
		}
	}

	private static Dictionary<string, List<ItemRarity>> GetBlockRarities()
	{
		Dictionary<string, List<ItemRarity>> result = new Dictionary<string, List<ItemRarity>>();
		Collect(Config.MythicItems, ItemRarity.Mythic);
		Collect(Config.LegendaryItems, ItemRarity.Legendary);
		return result;
		void Collect(List<LegendaryInfo> uniques, ItemRarity rarity)
		{
			if (uniques == null)
			{
				return;
			}
			foreach (LegendaryInfo unique in uniques)
			{
				if (unique != null && !string.IsNullOrEmpty(unique.ID))
				{
					if (!result.TryGetValue(unique.ID, out var value))
					{
						value = new List<ItemRarity>();
						result.Add(unique.ID, value);
					}
					if (!value.Contains(rarity))
					{
						value.Add(rarity);
					}
				}
			}
		}
	}

	private static List<ItemRarity> GetDefaultSetRarities(LegendarySetInfo set, ItemRarity setBlockRarity, Dictionary<string, List<ItemRarity>> pieceBlocks)
	{
		List<ItemRarity> list = new List<ItemRarity>();
		foreach (string legendaryID in set.LegendaryIDs)
		{
			if (string.IsNullOrEmpty(legendaryID) || !pieceBlocks.TryGetValue(legendaryID, out var value))
			{
				continue;
			}
			foreach (ItemRarity item in value)
			{
				if (!list.Contains(item))
				{
					list.Add(item);
				}
			}
		}
		if (list.Count == 0)
		{
			list.Add(setBlockRarity);
		}
		return list;
	}

	private static void AddSets(List<LegendarySetInfo> sets, ItemRarity defaultRarity, Dictionary<string, List<ItemRarity>> pieceBlocks)
	{
		if (sets == null)
		{
			return;
		}
		foreach (LegendarySetInfo set in sets)
		{
			if (set == null || string.IsNullOrEmpty(set.ID))
			{
				_buildIssues.Add("A set in legendaries.json has no ID and was skipped.");
				continue;
			}
			LegendarySetInfo legendarySetInfo = set;
			if (legendarySetInfo.LegendaryIDs == null)
			{
				legendarySetInfo.LegendaryIDs = new List<string>();
			}
			legendarySetInfo = set;
			if (legendarySetInfo.SetBonuses == null)
			{
				legendarySetInfo.SetBonuses = new List<SetBonusInfo>();
			}
			set.SetBonuses.RemoveAll((SetBonusInfo x) => x == null);
			set.Rarities = NormalizeRarities(set.Rarities, GetDefaultSetRarities(set, defaultRarity, pieceBlocks), "set '" + set.ID + "'");
			if (AllSets.TryGetValue(set.ID, out var value))
			{
				if (value != set)
				{
					MergeDuplicate(set.ID, value, set, value.Rarities, set.Rarities, "set");
				}
				continue;
			}
			AllSets.Add(set.ID, set);
			foreach (string legendaryID in set.LegendaryIDs)
			{
				if (string.IsNullOrEmpty(legendaryID))
				{
					continue;
				}
				if (ItemsToSetMap.TryGetValue(legendaryID, out var value2))
				{
					if (value2 != set)
					{
						_buildIssues.Add("'" + legendaryID + "' is listed by both set '" + value2.ID + "' and set '" + set.ID + "'; it belongs to '" + value2.ID + "'. A piece can only be in one set.");
					}
				}
				else
				{
					ItemsToSetMap.Add(legendaryID, set);
				}
			}
		}
	}

	private static void AddUniques(List<LegendaryInfo> uniques, ItemRarity defaultRarity)
	{
		if (uniques == null)
		{
			return;
		}
		foreach (LegendaryInfo unique in uniques)
		{
			if (unique == null || string.IsNullOrEmpty(unique.ID))
			{
				_buildIssues.Add("A unique in legendaries.json has no ID and was skipped.");
				continue;
			}
			LegendaryInfo legendaryInfo = unique;
			if (legendaryInfo.Requirements == null)
			{
				legendaryInfo.Requirements = new MagicItemEffectRequirements();
			}
			legendaryInfo = unique;
			if (legendaryInfo.GuaranteedMagicEffects == null)
			{
				legendaryInfo.GuaranteedMagicEffects = new List<GuaranteedMagicEffect>();
			}
			if (!ItemsToSetMap.ContainsKey(unique.ID))
			{
				unique.Rarities = NormalizeRarities(unique.Rarities, new List<ItemRarity> { defaultRarity }, "unique '" + unique.ID + "'");
			}
			if (AllUniques.TryGetValue(unique.ID, out var value))
			{
				if (value != unique)
				{
					MergeDuplicate(unique.ID, value, unique, value.Rarities, unique.Rarities, "unique");
				}
			}
			else
			{
				AllUniques.Add(unique.ID, unique);
			}
		}
	}

	private static void MergeDuplicate(string id, object kept, object duplicate, List<ItemRarity> keptRarities, List<ItemRarity> duplicateRarities, string kind)
	{
		if (keptRarities != null && duplicateRarities != null)
		{
			foreach (ItemRarity duplicateRarity in duplicateRarities)
			{
				if (!keptRarities.Contains(duplicateRarity))
				{
					keptRarities.Add(duplicateRarity);
				}
			}
			keptRarities.Sort();
		}
		if (!DefinitionsMatch(kept, duplicate))
		{
			_buildIssues.Add("The " + kind + " '" + id + "' is defined more than once with different contents; the first definition (MythicItems/MythicSets before LegendaryItems/LegendarySets) is used at every rarity. Define it once and list its rarities in \"Rarities\".");
		}
	}

	private static bool DefinitionsMatch(object a, object b)
	{
		try
		{
			JObject jObject = JObject.FromObject(a);
			JObject jObject2 = JObject.FromObject(b);
			jObject.Remove("Rarities");
			jObject2.Remove("Rarities");
			return JToken.DeepEquals(jObject, jObject2);
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static void ApplySetRarities(LegendaryInfo piece, LegendarySetInfo set)
	{
		List<ItemRarity> rarities = piece.Rarities;
		if (rarities != null && rarities.Count > 0 && !_inheritedPieceRarities.Contains(rarities) && !rarities.SequenceEqual(set.Rarities))
		{
			_buildIssues.Add("Set piece '" + piece.ID + "' lists its own Rarities; set pieces roll at their set's (" + string.Join(", ", set.Rarities) + ", from '" + set.ID + "'). Narrow a single piece with Requirements.AllowedRarities instead.");
		}
		if (rarities != null)
		{
			_inheritedPieceRarities.Remove(rarities);
		}
		piece.Rarities = new List<ItemRarity>(set.Rarities);
		_inheritedPieceRarities.Add(piece.Rarities);
	}

	private static List<ItemRarity> NormalizeRarities(List<ItemRarity> rarities, List<ItemRarity> defaults, string owner)
	{
		List<ItemRarity> list = new List<ItemRarity>();
		if (rarities != null)
		{
			foreach (ItemRarity rarity in rarities)
			{
				if (!Enum.IsDefined(typeof(ItemRarity), rarity))
				{
					_buildIssues.Add($"The {owner} lists an unknown rarity ({(int)rarity}); it was ignored.");
				}
				else if (!list.Contains(rarity))
				{
					list.Add(rarity);
				}
			}
		}
		if (list.Count == 0)
		{
			list.AddRange(defaults);
		}
		list.Sort();
		return list;
	}

	private static void Validate()
	{
		List<string> list = new List<string>(_buildIssues);
		foreach (LegendarySetInfo value in AllSets.Values)
		{
			int num = value.LegendaryIDs.Where((string id) => !string.IsNullOrEmpty(id)).Distinct().Count();
			List<string> list2 = value.LegendaryIDs.Where((string id) => !string.IsNullOrEmpty(id) && !AllUniques.ContainsKey(id)).Distinct().ToList();
			if (list2.Count > 0)
			{
				list.Add("Set '" + value.ID + "' lists " + string.Join(", ", list2.Select((string id) => "'" + id + "'")) + ", which " + ((list2.Count == 1) ? "is" : "are") + " not defined in LegendaryItems and can never drop.");
			}
			foreach (SetBonusInfo setBonuse in value.SetBonuses)
			{
				if (setBonuse?.Effect == null || string.IsNullOrEmpty(setBonuse.Effect.Type))
				{
					list.Add("Set '" + value.ID + "' has a bonus with no effect type; it is ignored.");
				}
				else if (setBonuse.Count <= 0)
				{
					list.Add($"Set '{value.ID}' bonus {setBonuse.Effect.Type} needs {setBonuse.Count} pieces; " + "a bonus needs at least 1.");
				}
				else if (setBonuse.Count > num)
				{
					list.Add($"Set '{value.ID}' bonus {setBonuse.Effect.Type} needs {setBonuse.Count} pieces but the " + $"set only has {num}; it can never activate.");
				}
			}
		}
		foreach (LegendaryInfo value2 in AllUniques.Values)
		{
			bool flag = ItemsToSetMap.ContainsKey(value2.ID);
			if (value2.IsSetItem && !flag)
			{
				list.Add("'" + value2.ID + "' has IsSetItem but no set lists it; it rolls as a regular unique.");
			}
			else if (!value2.IsSetItem & flag)
			{
				list.Add("'" + value2.ID + "' is listed by set '" + ItemsToSetMap[value2.ID].ID + "' but does not have IsSetItem; it is treated as a set piece.");
			}
		}
		foreach (string item in list)
		{
			if (_reportedIssues.Add(item))
			{
				EpicLoot.LogWarning("[legendaries.json] " + item);
			}
		}
	}

	internal static void RegisterUnique(LegendaryInfo info, ItemRarity defaultRarity)
	{
		if (Config == null)
		{
			Config = new LegendaryItemConfig();
		}
		if (info.Rarities == null || info.Rarities.Count == 0)
		{
			info.Rarities = new List<ItemRarity> { defaultRarity };
		}
		Config.LegendaryItems.Add(info);
		RefreshDerived();
	}

	internal static void RegisterSet(LegendarySetInfo set, ItemRarity defaultRarity)
	{
		if (Config == null)
		{
			Config = new LegendaryItemConfig();
		}
		if (set.Rarities == null || set.Rarities.Count == 0)
		{
			set.Rarities = new List<ItemRarity> { defaultRarity };
		}
		Config.LegendarySets.Add(set);
		RefreshDerived();
	}

	public static bool TryGetLegendaryInfo(string legendaryID, out LegendaryInfo legendaryInfo)
	{
		if (string.IsNullOrEmpty(legendaryID))
		{
			legendaryInfo = null;
			return false;
		}
		return AllUniques.TryGetValue(legendaryID, out legendaryInfo);
	}

	public static bool IsGenericLegendary(LegendaryInfo legendaryInfo)
	{
		return legendaryInfo == GenericLegendaryInfo;
	}

	public static bool IsSetPiece(LegendaryInfo legendaryInfo)
	{
		if (legendaryInfo != null && !string.IsNullOrEmpty(legendaryInfo.ID))
		{
			return ItemsToSetMap.ContainsKey(legendaryInfo.ID);
		}
		return false;
	}

	public static List<ItemRarity> GetRarities(LegendaryInfo legendaryInfo)
	{
		if (legendaryInfo == null)
		{
			return new List<ItemRarity>();
		}
		if (!string.IsNullOrEmpty(legendaryInfo.ID) && ItemsToSetMap.TryGetValue(legendaryInfo.ID, out var value))
		{
			return GetRarities(value);
		}
		List<ItemRarity> rarities = legendaryInfo.Rarities;
		if (rarities == null || rarities.Count <= 0)
		{
			return DefaultRarities;
		}
		return legendaryInfo.Rarities;
	}

	public static List<ItemRarity> GetRarities(LegendarySetInfo setInfo)
	{
		if (setInfo == null)
		{
			return new List<ItemRarity>();
		}
		List<ItemRarity> rarities = setInfo.Rarities;
		if (rarities == null || rarities.Count <= 0)
		{
			return DefaultRarities;
		}
		return setInfo.Rarities;
	}

	public static bool IsEnabledAt(LegendaryInfo legendaryInfo, ItemRarity rarity)
	{
		return GetRarities(legendaryInfo).Contains(rarity);
	}

	public static bool IsEnabledAt(LegendarySetInfo setInfo, ItemRarity rarity)
	{
		return GetRarities(setInfo).Contains(rarity);
	}

	public static bool AnyUniqueEnabledAt(ItemRarity rarity)
	{
		foreach (LegendaryInfo value in AllUniques.Values)
		{
			if (!IsSetPiece(value) && IsEnabledAt(value, rarity))
			{
				return true;
			}
		}
		return false;
	}

	public static bool AnySetEnabledAt(ItemRarity rarity)
	{
		foreach (LegendarySetInfo value in AllSets.Values)
		{
			if (IsEnabledAt(value, rarity))
			{
				return true;
			}
		}
		return false;
	}

	public static List<string> GetUniquesEnabledAt(ItemRarity rarity)
	{
		return (from x in AllUniques.Values
			where IsEnabledAt(x, rarity)
			select x.ID).ToList();
	}

	public static List<LegendaryInfo> GetAvailableUniques(ItemDrop.ItemData baseItem, MagicItem magicItem, ItemRarity rarity)
	{
		return AllUniques.Values.Where((LegendaryInfo x) => !IsSetPiece(x) && IsEnabledAt(x, rarity) && (x.Requirements == null || x.Requirements.CheckRequirements(baseItem, magicItem))).ToList();
	}

	public static List<LegendaryInfo> GetAvailableSetPieces(ItemDrop.ItemData baseItem, MagicItem magicItem, ItemRarity rarity)
	{
		List<LegendaryInfo> list = new List<LegendaryInfo>();
		foreach (KeyValuePair<string, LegendarySetInfo> item in ItemsToSetMap)
		{
			if (IsEnabledAt(item.Value, rarity) && AllUniques.TryGetValue(item.Key, out var value) && (value.Requirements == null || value.Requirements.CheckRequirements(baseItem, magicItem)))
			{
				list.Add(value);
			}
		}
		return list;
	}

	public static IEnumerable<LegendaryInfo> GetDefinedSetPieces(LegendarySetInfo set)
	{
		if (set?.LegendaryIDs == null)
		{
			yield break;
		}
		foreach (string item in set.LegendaryIDs.Where((string id) => !string.IsNullOrEmpty(id)).Distinct())
		{
			if (AllUniques.TryGetValue(item, out var value))
			{
				yield return value;
			}
		}
	}

	public static bool TryGetSetPieceForItem(LegendarySetInfo set, ItemDrop.ItemData item, ItemRarity rarity, string preferredID, out LegendaryInfo piece)
	{
		piece = null;
		if (set == null || item == null || !IsEnabledAt(set, rarity))
		{
			return false;
		}
		MagicItem probe = new MagicItem
		{
			Rarity = rarity
		};
		List<LegendaryInfo> list = GetDefinedSetPieces(set).ToList();
		LegendaryInfo legendaryInfo = (string.IsNullOrEmpty(preferredID) ? null : list.Find((LegendaryInfo x) => x.ID == preferredID));
		if (legendaryInfo != null && PieceFits(legendaryInfo, item, probe))
		{
			piece = legendaryInfo;
			return true;
		}
		foreach (LegendaryInfo item2 in list)
		{
			if (item2 != legendaryInfo && PieceFits(item2, item, probe))
			{
				piece = item2;
				return true;
			}
		}
		return false;
	}

	private static bool PieceFits(LegendaryInfo piece, ItemDrop.ItemData item, MagicItem probe)
	{
		if (piece.Requirements != null)
		{
			return piece.Requirements.CheckRequirements(item, probe);
		}
		return true;
	}

	public static MagicItemEffectDefinition.ValueDef ResolveValues(GuaranteedMagicEffect effect, ItemRarity rarity)
	{
		if (effect == null)
		{
			return null;
		}
		return effect.ValuesPerRarity?.GetValueDefForRarity(rarity) ?? effect.Values;
	}

	public static MagicItemEffectDefinition.ValueDef GetLegendaryEffectValues(string legendaryID, string effectType, ItemRarity rarity)
	{
		if (TryGetLegendaryInfo(legendaryID, out var legendaryInfo) && legendaryInfo.GuaranteedMagicEffects.TryFind((GuaranteedMagicEffect x) => x.Type == effectType, out var result))
		{
			return ResolveValues(result, rarity);
		}
		return null;
	}

	public static bool TryGetLegendarySetInfo(string setID, out LegendarySetInfo legendarySetInfo)
	{
		if (string.IsNullOrEmpty(setID))
		{
			legendarySetInfo = null;
			return false;
		}
		return AllSets.TryGetValue(setID, out legendarySetInfo);
	}

	public static string GetSetForLegendaryItem(LegendaryInfo legendary)
	{
		if (legendary != null && !string.IsNullOrEmpty(legendary.ID) && ItemsToSetMap.TryGetValue(legendary.ID, out var value))
		{
			return value.ID;
		}
		return null;
	}

	public static int GetFullSetCount(LegendarySetInfo setInfo)
	{
		if (setInfo == null)
		{
			return 0;
		}
		int num = setInfo.LegendaryIDs?.Where((string id) => !string.IsNullOrEmpty(id)).Distinct().Count() ?? 0;
		int num2 = setInfo.SetBonuses?.Where((SetBonusInfo x) => x != null).Select((SetBonusInfo x) => x.Count).DefaultIfEmpty(0)
			.Max() ?? 0;
		if (num2 <= 0)
		{
			return num;
		}
		if (num <= 0)
		{
			return num2;
		}
		return Math.Min(num2, num);
	}

	public static string GetSetLabelToken(ItemRarity rarity)
	{
		return "$mod_epicloot_" + rarity.ToString().ToLowerInvariant() + "setlabel";
	}

	public static string GetUniqueLabelToken(ItemRarity rarity)
	{
		return "$mod_epicloot_" + rarity.ToString().ToLowerInvariant() + "uniquelabel";
	}
}
