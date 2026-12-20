using System;
using System.Collections.Generic;
using EpicLoot.MagicItemEffects;
using Newtonsoft.Json;
using UnityEngine;

namespace EpicLoot;

public static class ItemTooltip
{
	private sealed class CacheEntry
	{
		public int Quality;

		public bool IncludeDetails;

		public int Stack;

		public float Durability;

		public bool Equipped;

		public ItemTooltipData Data;

		public string Json;

		public string LocalizedJson;
	}

	private sealed class TooltipEditor
	{
		public string Id;

		public Func<ItemDrop.ItemData, string, string> Edit;
	}

	private sealed class EditorRun
	{
		public string Input;

		public ItemTooltipData Output;

		public string OutputJson;

		public int Frame;
	}

	internal static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
	{
		NullValueHandling = NullValueHandling.Ignore,
		ObjectCreationHandling = ObjectCreationHandling.Replace
	};

	internal static bool Disabled;

	private static readonly HashSet<string> LoggedFailures = new HashSet<string>();

	private const float CacheSeconds = 0.25f;

	private static readonly Dictionary<ItemDrop.ItemData, CacheEntry> Cache = new Dictionary<ItemDrop.ItemData, CacheEntry>();

	private static float _cacheExpiry = -1f;

	private static int _withoutEpicLootDepth;

	private static ItemDrop.ItemData _inventoryTextItem;

	private static int _inventoryTextQuality;

	private static int _inventoryTextStack;

	private static float _inventoryTextDurability;

	private static bool _inventoryTextEquipped;

	private static bool _inventoryTextDetails;

	private static float _inventoryTextExpiry;

	private static string _inventoryText;

	private static string _inventoryTitle;

	private static readonly List<string> OverrideOwners = new List<string>();

	private static readonly List<TooltipEditor> Editors = new List<TooltipEditor>();

	private static readonly Dictionary<ItemDrop.ItemData, EditorRun> EditorRuns = new Dictionary<ItemDrop.ItemData, EditorRun>();

	private static readonly List<ItemDrop.ItemData> StaleRuns = new List<ItemDrop.ItemData>();

	private static int _editorRunsFrame = -1;

	internal static bool DrawsText => _withoutEpicLootDepth == 0;

	public static bool IsOverridden => OverrideOwners.Count > 0;

	public static ItemTooltipData GetData(ItemDrop.ItemData item, int qualityLevel, bool includeDetails)
	{
		return GetEntry(item, qualityLevel, includeDetails)?.Data;
	}

	internal static string GetJson(ItemDrop.ItemData item, int qualityLevel, bool includeDetails, bool localize)
	{
		CacheEntry entry = GetEntry(item, qualityLevel, includeDetails);
		if (entry?.Data == null)
		{
			return "";
		}
		if (entry.Json == null)
		{
			entry.Json = JsonConvert.SerializeObject(entry.Data, JsonSettings);
		}
		if (!localize)
		{
			return entry.Json;
		}
		if (entry.LocalizedJson == null)
		{
			ItemTooltipData itemTooltipData = JsonConvert.DeserializeObject<ItemTooltipData>(entry.Json, JsonSettings);
			itemTooltipData.Localize((string text) => Localization.instance.Localize(text));
			entry.LocalizedJson = JsonConvert.SerializeObject(itemTooltipData, JsonSettings);
		}
		return entry.LocalizedJson;
	}

	private static CacheEntry GetEntry(ItemDrop.ItemData item, int qualityLevel, bool includeDetails)
	{
		if (item == null)
		{
			return null;
		}
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime >= _cacheExpiry || unscaledTime < _cacheExpiry - 0.25f)
		{
			Cache.Clear();
			_cacheExpiry = unscaledTime + 0.25f;
		}
		if (Cache.TryGetValue(item, out var value) && value.Quality == qualityLevel && value.IncludeDetails == includeDetails && value.Stack == item.m_stack && value.Durability == item.m_durability && value.Equipped == item.m_equipped)
		{
			return value;
		}
		value = new CacheEntry
		{
			Quality = qualityLevel,
			IncludeDetails = includeDetails,
			Stack = item.m_stack,
			Durability = item.m_durability,
			Equipped = item.m_equipped
		};
		try
		{
			bool entered = ElementalArchery.EnterTooltipScope(item);
			try
			{
				value.Data = TooltipGatherer.Gather(item, qualityLevel, includeDetails);
			}
			finally
			{
				ElementalArchery.ExitTooltipScope(entered);
			}
			if (value.Data != null && Editors.Count > 0)
			{
				value.Data = ApplyEditors(item, value.Data, out var outputJson);
				value.Json = outputJson;
			}
		}
		catch (Exception e)
		{
			LogFailure(item, e);
			value.Data = null;
			value.Json = null;
		}
		Cache[item] = value;
		return value;
	}

	internal static void InvalidateCache()
	{
		Cache.Clear();
		EditorRuns.Clear();
		_inventoryTextItem = null;
	}

	internal static void LogFailure(ItemDrop.ItemData item, Exception e)
	{
		if (LoggedFailures.Add(item.m_shared?.m_name + "|" + e.Message))
		{
			EpicLoot.LogErrorForce($"Tooltip for {item.m_shared?.m_name} failed, showing vanilla's (logged once): {e}");
		}
	}

	internal static void EnterWithoutEpicLoot()
	{
		_withoutEpicLootDepth++;
	}

	internal static void ExitWithoutEpicLoot()
	{
		_withoutEpicLootDepth--;
	}

	public static string GetTextWithoutEpicLoot(ItemDrop.ItemData item, int qualityLevel, bool crafting, float worldLevel, int stackOverride)
	{
		if (item == null)
		{
			return "";
		}
		EnterWithoutEpicLoot();
		try
		{
			return ItemDrop.ItemData.GetTooltip(item, qualityLevel, crafting, worldLevel, stackOverride);
		}
		finally
		{
			ExitWithoutEpicLoot();
		}
	}

	internal static string GetInventoryText(ItemDrop.ItemData item, out string title)
	{
		bool showEffectDetails = MagicItem.ShowEffectDetails;
		float unscaledTime = Time.unscaledTime;
		if (item == _inventoryTextItem && unscaledTime < _inventoryTextExpiry && unscaledTime >= _inventoryTextExpiry - 0.25f && item.m_quality == _inventoryTextQuality && item.m_stack == _inventoryTextStack && item.m_durability == _inventoryTextDurability && item.m_equipped == _inventoryTextEquipped && showEffectDetails == _inventoryTextDetails)
		{
			title = _inventoryTitle;
			return _inventoryText;
		}
		string tooltip = item.GetTooltip();
		ItemTooltipData data = GetData(item, item.m_quality, showEffectDetails);
		title = data?.Title ?? item.GetDecoratedName();
		string text = tooltip + TooltipRenderer.RenderHints(data);
		_inventoryTextItem = item;
		_inventoryTextQuality = item.m_quality;
		_inventoryTextStack = item.m_stack;
		_inventoryTextDurability = item.m_durability;
		_inventoryTextEquipped = item.m_equipped;
		_inventoryTextDetails = showEffectDetails;
		_inventoryTextExpiry = unscaledTime + 0.25f;
		_inventoryTitle = title;
		_inventoryText = text;
		return text;
	}

	internal static List<string> GetOverrideOwners()
	{
		return new List<string>(OverrideOwners);
	}

	internal static void SetOverride(string ownerId, bool overriding)
	{
		if (OverrideOwners.Contains(ownerId) != overriding)
		{
			if (overriding)
			{
				OverrideOwners.Add(ownerId);
				EpicLoot.LogForce("[EpicLoot.API] '" + ownerId + "' is overriding Epic Loot's item tooltip; Epic Loot will not draw inventory item tooltips while it does.");
			}
			else
			{
				OverrideOwners.Remove(ownerId);
				EpicLoot.LogForce("[EpicLoot.API] '" + ownerId + "' released its override of Epic Loot's item tooltip" + (IsOverridden ? ("; still overridden by " + string.Join(", ", OverrideOwners) + ".") : "."));
			}
			TooltipBoxPatches.OnOverrideChanged();
		}
	}

	internal static bool HasEditor(string id)
	{
		return Editors.Exists((TooltipEditor x) => x.Id == id);
	}

	internal static void AddEditor(string id, Func<ItemDrop.ItemData, string, string> editor)
	{
		Editors.Add(new TooltipEditor
		{
			Id = id,
			Edit = editor
		});
		InvalidateCache();
	}

	internal static bool RemoveEditor(string id)
	{
		bool result = Editors.RemoveAll((TooltipEditor x) => x.Id == id) > 0;
		InvalidateCache();
		return result;
	}

	internal static List<string> GetEditorIds()
	{
		return Editors.ConvertAll((TooltipEditor x) => x.Id);
	}

	private static ItemTooltipData ApplyEditors(ItemDrop.ItemData item, ItemTooltipData data, out string outputJson)
	{
		PruneEditorRuns();
		string text = JsonConvert.SerializeObject(data, JsonSettings);
		if (EditorRuns.TryGetValue(item, out var value) && value.Input == text)
		{
			value.Frame = Time.frameCount;
			outputJson = value.OutputJson;
			return value.Output;
		}
		ItemTooltipData itemTooltipData = RunEditors(item, data, text, out var edited);
		outputJson = (edited ? null : text);
		EditorRuns[item] = new EditorRun
		{
			Input = text,
			Output = itemTooltipData,
			OutputJson = outputJson,
			Frame = Time.frameCount
		};
		return itemTooltipData;
	}

	private static void PruneEditorRuns()
	{
		int frameCount = Time.frameCount;
		if (frameCount == _editorRunsFrame)
		{
			return;
		}
		_editorRunsFrame = frameCount;
		foreach (KeyValuePair<ItemDrop.ItemData, EditorRun> editorRun in EditorRuns)
		{
			if (editorRun.Value.Frame < frameCount - 1)
			{
				StaleRuns.Add(editorRun.Key);
			}
		}
		foreach (ItemDrop.ItemData staleRun in StaleRuns)
		{
			EditorRuns.Remove(staleRun);
		}
		StaleRuns.Clear();
	}

	private static ItemTooltipData RunEditors(ItemDrop.ItemData item, ItemTooltipData data, string json, out bool edited)
	{
		edited = false;
		ItemTooltipData result = data;
		TooltipEditor[] array = Editors.ToArray();
		foreach (TooltipEditor tooltipEditor in array)
		{
			try
			{
				string text = tooltipEditor.Edit(item, json);
				if (!string.IsNullOrEmpty(text) && !(text == json))
				{
					ItemTooltipData? itemTooltipData = JsonConvert.DeserializeObject<ItemTooltipData>(text, JsonSettings) ?? throw new JsonException("the editor returned no tooltip data");
					itemTooltipData.Normalize();
					result = itemTooltipData;
					json = text;
					edited = true;
				}
			}
			catch (Exception arg)
			{
				Editors.Remove(tooltipEditor);
				EpicLoot.LogErrorForce("[EpicLoot.API] Tooltip editor '" + tooltipEditor.Id + "' threw and was removed from the " + $"chain; register it again to retry: {arg}");
			}
		}
		return result;
	}
}
