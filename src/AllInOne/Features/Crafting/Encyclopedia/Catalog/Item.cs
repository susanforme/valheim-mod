using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using Jotunn.Managers;
using UnityEngine;
using VNEI.Logic.Compatibility;

namespace VNEI.Logic;

public class Item
{
	public readonly string internalName;

	public readonly string preLocalizeName;

	public string localizedName;

	public readonly string description;

	public string localizedDescription;

	public readonly GameObject prefab;

	public readonly bool isOnBlacklist;

	public readonly ItemType itemType;

	public ItemDrop.ItemData.ItemType itemDropType;

	public readonly BepInPlugin mod;

	public bool isActive = true;

	public int maxQuality;

	public bool isFavorite;

	private bool isKnown;

	private readonly Dictionary<int, string> tooltipsCache = new Dictionary<int, string>();

	public readonly HashSet<RecipeInfo> result = new HashSet<RecipeInfo>();

	public readonly HashSet<RecipeInfo> ingredient = new HashSet<RecipeInfo>();

	public readonly ComponentEvent onFavoriteChanged = new ComponentEvent();

	public readonly ComponentEvent onKnownChanged = new ComponentEvent();

	private Sprite icon;

	private bool triedRender;

	public bool IsKnown => isKnown || !Plugin.ShowOnlyKnown;

	public bool IsSelfKnown { get; private set; }

	public static event Action OnAnyFavoriteChanged;

	public Item(string name, string preLocalizeName, string description, Sprite icon, ItemType itemType, GameObject prefab, int maxQuality = 1)
	{
		internalName = name;
		this.preLocalizeName = DisplayName(name, preLocalizeName, prefab);
		this.description = (description ?? "").Replace("\n\n@@IT_LEVEL@@\n\n", "\n\n");
		this.prefab = prefab;
		this.itemType = itemType;
		this.maxQuality = maxQuality;
		isOnBlacklist = Plugin.IsItemBlacklisted(this);
		UpdateLocalizedName();
		if ((bool)prefab)
		{
			mod = ModNames.GetModByPrefabName(prefab.name);
		}
		if ((bool)icon)
		{
			SetIcon(icon);
		}
	}

	public string GetNameContext()
	{
		return internalName + Environment.NewLine + GetModName();
	}

	public string GetDescription()
	{
		return description;
	}

	public string GetTooltip(int quality)
	{
		if (tooltipsCache.TryGetValue(quality, out var value))
		{
			return value;
		}
		value = GenerateTooltip(quality);
		tooltipsCache.Add(quality, value);
		return value;
	}

	// Keep the original prefab ID for searches and clipboard operations.
	private static string DisplayName(string id, string name, GameObject prefab)
	{
		if (id == "ML_RedCrystal_Mineable" && name == "crystal") return "$item_crystal";
		if (name == "spawn") return id switch
		{
			"ML_LightningStorm_Start" => "$aio_vnei_summon_lightning_storm",
			"ML_MeteorShower_Start" => "$aio_vnei_summon_meteor_shower",
			_ => "$aio_vnei_summon"
		};
		if (!string.IsNullOrWhiteSpace(name) && name != id && name != "$" + id && name != "[" + id + "]")
			return name;
		if (id is "chest_hildir1" or "chest_hildir2" or "chest_hildir3") return "$item_" + id;
		if (prefab && prefab.TryGetComponent<Piece>(out var piece) && !string.IsNullOrEmpty(piece.m_name))
			return piece.m_name;
		return string.IsNullOrEmpty(name) ? id : name;
	}

	private void UpdateLocalizedName()
	{
		localizedName = Localization.instance.Localize(preLocalizeName);
		localizedDescription = Localization.instance.Localize(description);
	}

	private void ClearTooltipCache(object sender, EventArgs e)
	{
		tooltipsCache.Clear();
	}

	private string GenerateTooltip(int quality)
	{
		if ((bool)prefab && prefab.TryGetComponent<ItemDrop>(out var component))
		{
			if (!component.m_itemData.m_dropPrefab)
			{
				component.m_itemData.m_dropPrefab = prefab;
			}
			try
			{
				return ItemDrop.ItemData.GetTooltip(component.m_itemData, quality, crafting: true, Game.m_worldLevel);
			}
			catch (Exception arg)
			{
				Log.LogWarning($"Failed to generate tooltip for '{internalName}': {arg}");
				return string.Empty;
			}
		}
		if (WhichModAddedThis.IsLoaded)
		{
			return description.TrimEnd(Array.Empty<char>()) + WhichModAddedThis.GetTooltipModName(GetModName());
		}
		return description;
	}

	public void SetIcon(Sprite sprite)
	{
		if (!icon)
		{
			icon = sprite;
		}
	}

	public Sprite GetIcon()
	{
		// Most catalogue entries are never displayed. Render missing icons once
		// on demand, including for explicit icon exports.
		if (!icon && !triedRender && prefab)
		{
			triedRender = true;
			try
			{
				SetIcon(RenderManager.Instance.Render(new RenderManager.RenderRequest(prefab)
				{
					Rotation = RenderManager.IsometricRotation,
					TargetPlugin = mod,
					UseCache = true
				}));
			}
			catch (Exception error)
			{
				Log.LogError(internalName + Environment.NewLine + error);
			}
		}
		return icon ? icon : Plugin.Instance.noIconSprite;
	}

	public string GetPrimaryName()
	{
		return (localizedName.Length > 0) ? localizedName : internalName;
	}

	public string GetModName()
	{
		return (mod != null) ? mod.Name : "Valheim";
	}

	public string PrintItem()
	{
		if (string.IsNullOrEmpty(internalName))
		{
			return Loc.T("Item.invalid_item");
		}
		string text = GetDescription().Replace('\n', ' ');
		string text2 = itemType.ToString();
		string text3 = Loc.T("Item.Internal_Name") + internalName + Loc.T("Item.Localized_Name") + GetPrimaryName() + Loc.T("Item.Item_Type") + text2;
		if (!string.IsNullOrEmpty(text))
		{
			text3 = text3 + Loc.T("Item.Description") + text;
		}
		if (!string.IsNullOrEmpty(GetModName()))
		{
			text3 = text3 + Loc.T("Item.Source_Mod") + GetModName();
		}
		return text3;
	}

	public string PrintItemCSV(string separator)
	{
		if (string.IsNullOrEmpty(internalName))
		{
			return Loc.T("Item.invalid_item");
		}
		string text = GetDescription().Replace('\n', ' ');
		return internalName + separator + GetPrimaryName() + separator + $"{itemType}{separator}" + text + separator + GetModName();
	}

	public static string PrintCSVHeader(string separator)
	{
		return Loc.T("Item.Internal_Name_2") + separator + Loc.T("Item.Localized_Name_2") + separator + Loc.T("Item.Item_Type_2") + separator + Loc.T("Item.Description_2") + separator + Loc.T("Item.Source_Mod_2");
	}

	public void UpdateFavorite(bool favorite)
	{
		isFavorite = favorite;
		onFavoriteChanged.Invoke();
		Item.OnAnyFavoriteChanged?.Invoke();
	}

	public void UpdateSelfKnown()
	{
		isKnown = false;
		if (!Plugin.ShowOnlyKnown)
		{
			IsSelfKnown = true;
		}
		else
		{
			IsSelfKnown = Player.m_localPlayer.m_knownMaterial.Contains(preLocalizeName) || Player.m_localPlayer.m_knownStations.ContainsKey(preLocalizeName);
		}
	}

	public void UpdateKnown()
	{
		if (IsSelfKnown)
		{
			isKnown = true;
			onKnownChanged.Invoke();
		}
		else if (result.Any((RecipeInfo recipe) => recipe.IsSelfKnown) || ingredient.Any((RecipeInfo recipe) => recipe.IsSelfKnown))
		{
			isKnown = true;
			onKnownChanged.Invoke();
		}
		else
		{
			isKnown = false;
			onKnownChanged.Invoke();
		}
	}

	public IEnumerable<Item> GetStations()
	{
		List<Item> list = new List<Item>();
		list.AddRange(ingredient.SelectMany((RecipeInfo r) => r.GetStationItems()));
		list.AddRange(result.SelectMany((RecipeInfo r) => r.GetStationItems()));
		return list.Distinct().ToList();
	}
}
