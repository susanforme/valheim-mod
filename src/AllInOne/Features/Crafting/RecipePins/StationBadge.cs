// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.RecipePins;

internal static class StationBadge
{
	public const int StateNeutral = 0;

	public const int StateGreen = 1;

	public const int StateRed = 2;

	private const float SearchRadius = 100f;

	private static CraftingStation _upgraderStation;

	private static readonly List<CraftingStation> _found = new List<CraftingStation>();

	private static readonly Dictionary<string, int> _levelInRange = new Dictionary<string, int>();

	private static int _levelFrame = -1;

	public static void Resolve(PinnedRecipeData data, Recipe r, string recipeKey, RecipeManager recipeMgr)
	{
		data.StationName = null;
		data.StationIcon = null;
		data.StationLevel = 0;
		data.StationState = 0;
		if (r == null || string.IsNullOrEmpty(recipeKey))
		{
			return;
		}
		CraftingStation craftingStation = null;
		int num = 0;
		if (PinKey.TrySplitUpgrade(recipeKey, out var baseName, out var levelText))
		{
			if (!int.TryParse(levelText, out var result))
			{
				return;
			}
			if (PinKey.IsForgeUpgradeKey(recipeKey))
			{
				craftingStation = FindUpgraderStation();
				num = 0;
			}
			else
			{
				Recipe recipeByName = recipeMgr.GetRecipeByName(baseName);
				if (recipeByName == null)
				{
					return;
				}
				craftingStation = recipeByName.GetRequiredStation(result);
				num = recipeByName.GetRequiredStationLevel(result);
			}
		}
		else if (r.m_item == null)
		{
			ZNetScene instance = ZNetScene.instance;
			GameObject gameObject = ((instance == null) ? null : instance.GetPrefab(r.name));
			Piece piece = ((gameObject == null) ? null : gameObject.GetComponent<Piece>());
			if (piece != null)
			{
				craftingStation = piece.m_craftingStation;
			}
			num = 0;
		}
		else
		{
			craftingStation = r.GetRequiredStation(1);
			num = r.GetRequiredStationLevel(1);
		}
		if (!(craftingStation == null))
		{
			data.StationName = craftingStation.m_name;
			data.StationIcon = craftingStation.m_icon;
			data.StationLevel = num;
		}
	}

	public static bool RefreshState(PinnedRecipeData data)
	{
		if (data == null || data.StationName == null || data.StationLevel <= 0)
		{
			return false;
		}
		int num = 0;
		int num2 = BestLevelInRange(data.StationName);
		if (num2 > 0)
		{
			num = ((num2 >= data.StationLevel) ? 1 : 2);
		}
		if (num == data.StationState)
		{
			return false;
		}
		data.StationState = num;
		return true;
	}

	public static Color ColorFor(int state)
	{
		return state switch
		{
			1 => PinModule.ColorEnoughInInventory.Value,
			2 => PinModule.ColorMissing.Value,
			_ => Color.white,
		};
	}

	private static int BestLevelInRange(string stationName)
	{
		if (_levelFrame != Time.frameCount)
		{
			_levelFrame = Time.frameCount;
			_levelInRange.Clear();
		}
		if (_levelInRange.TryGetValue(stationName, out var value))
		{
			return value;
		}
		int num = 0;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null)
		{
			Vector3 position = localPlayer.transform.position;
			_found.Clear();
			CraftingStation.FindStationsInRange(stationName, position, 100f, _found);
			foreach (CraftingStation item in _found)
			{
				if (item == null)
				{
					continue;
				}
				Vector3 position2 = item.transform.position;
				Vector3 b = position;
				b.y = position2.y;
				if (!(Vector3.Distance(position2, b) >= item.GetStationBuildRange()))
				{
					int level = item.GetLevel();
					if (level > num)
					{
						num = level;
					}
				}
			}
			_found.Clear();
		}
		_levelInRange[stationName] = num;
		return num;
	}

	private static CraftingStation FindUpgraderStation()
	{
		if (_upgraderStation != null)
		{
			return _upgraderStation;
		}
		ZNetScene instance = ZNetScene.instance;
		if (instance == null)
		{
			return null;
		}
		foreach (GameObject prefab in instance.m_prefabs)
		{
			if (!(prefab == null))
			{
				CraftingStation component = prefab.GetComponent<CraftingStation>();
				if (component != null && component.m_upgrader)
				{
					_upgraderStation = component;
					break;
				}
			}
		}
		return _upgraderStation;
	}
}
