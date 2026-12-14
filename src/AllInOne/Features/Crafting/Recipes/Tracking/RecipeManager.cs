// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.RecipePins;

internal class RecipeManager
{
	public Dictionary<string, int> PinnedRecipes = new Dictionary<string, int>();

	public List<string> PinnedRecipeOrder = new List<string>();

	public List<PinnedRecipeData> CachedPins = new List<PinnedRecipeData>();

	public Dictionary<string, PinGroupData> PinGroups = new Dictionary<string, PinGroupData>();

	private readonly Dictionary<string, Recipe> _fakeRecipeCache = new Dictionary<string, Recipe>();

	public void Cleanup()
	{
		DebugLogger.Log("RecipeManager cleanup");
		int count = _fakeRecipeCache.Count;
		foreach (Recipe value in _fakeRecipeCache.Values)
		{
			if (value != null)
			{
				UnityEngine.Object.Destroy(value);
			}
		}
		_fakeRecipeCache.Clear();
		DebugLogger.Log($"Cleaned {count} fake recipes");
		PinGroups.Clear();

	}

	public void RefreshRecipeCache()
	{
		BuildMenu.MenuModule.Refresh();
		CachedPins.Clear();
		if (ObjectDB.instance == null)
		{
			DebugLogger.Warning("ObjectDB null, can't refresh");
			return;
		}
		int num = 0;
		int num2 = 0;
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		foreach (PinGroupData value9 in PinGroups.Values)
		{
			foreach (string memberRecipeKey in value9.MemberRecipeKeys)
			{
				int value;
				int num3 = ((!value9.MemberCounts.TryGetValue(memberRecipeKey, out value)) ? 1 : value);
				if (dictionary.ContainsKey(memberRecipeKey))
				{
					dictionary[memberRecipeKey] += num3;
				}
				else
				{
					dictionary[memberRecipeKey] = num3;
				}
			}
		}
		Dictionary<string, PinnedRecipeData> dictionary2 = new Dictionary<string, PinnedRecipeData>();
		int num4 = 0;
		foreach (KeyValuePair<string, PinGroupData> pinGroup in PinGroups)
		{
			PinGroupData value2 = pinGroup.Value;
			value2.MemberPins.Clear();
			value2.MergedResources.Clear();
			value2.MemberIcons.Clear();
			Dictionary<string, PinnedResData> dictionary3 = new Dictionary<string, PinnedResData>();
			foreach (string memberRecipeKey2 in value2.MemberRecipeKeys)
			{
				int value3;
				int count = ((!value2.MemberCounts.TryGetValue(memberRecipeKey2, out value3)) ? 1 : value3);
				Recipe recipeByName = GetRecipeByName(memberRecipeKey2);
				if (recipeByName == null)
				{
					DebugLogger.Warning("Group '" + value2.GroupName + "' member not found: " + memberRecipeKey2);
					continue;
				}
				PinnedRecipeData pinnedRecipeData = BuildPinnedRecipeData(recipeByName, memberRecipeKey2, count);
				if (pinnedRecipeData == null)
				{
					continue;
				}
				value2.MemberPins.Add(pinnedRecipeData);
				if (pinnedRecipeData.Icon != null && value2.MemberIcons.Count < 4)
				{
					value2.MemberIcons.Add(pinnedRecipeData.Icon);
				}
				foreach (PinnedResData item in (pinnedRecipeData.AnyOneRow != null) ? new List<PinnedResData> { pinnedRecipeData.AnyOneRow } : pinnedRecipeData.Resources)
				{
					if (dictionary3.TryGetValue(item.ItemName, out var value4))
					{
						value4.RequiredAmount += item.RequiredAmount;
						continue;
					}
					dictionary3[item.ItemName] = new PinnedResData
					{
						ItemName = item.ItemName,
						CachedName = item.CachedName,
						Icon = item.Icon,
						RequiredAmount = item.RequiredAmount,
						LastKnownAmount = -1,
						LastKnownInvAmount = -1,
						Alternatives = item.Alternatives
					};
				}
			}
			foreach (PinnedResData value10 in dictionary3.Values)
			{
				value2.MergedResources.Add(value10);
			}
			PinnedRecipeData value5 = new PinnedRecipeData
			{
				IsDirty = true,
				RecipeRef = null,
				RawName = value2.GroupName,
				CachedHeader = value2.GroupName,
				Icon = ((value2.MemberIcons.Count > 0) ? value2.MemberIcons[0] : null),
				Resources = value2.MergedResources,
				IsGroup = true,
				GroupRef = value2
			};
			dictionary2[pinGroup.Key] = value5;
			num4++;
			DebugLogger.Verbose($"Group pin built: {value2.GroupName} ({value2.MemberPins.Count} members, {value2.MergedResources.Count} resources)");
		}
		foreach (string item2 in GetDisplayPinOrder())
		{
			if (item2.StartsWith("GROUP:"))
			{
				string key = item2.Substring(6);
				if (dictionary2.TryGetValue(key, out var value6))
				{
					CachedPins.Add(value6);
				}
			}
			else
			{
				if (!PinnedRecipes.TryGetValue(item2, out var value7))
				{
					continue;
				}
				if (dictionary.TryGetValue(item2, out var value8))
				{
					int num5 = value7 - value8;
					if (num5 <= 0)
					{
						DebugLogger.Verbose($"Skipping grouped recipe (no excess): {item2} (claims={value8})");
						continue;
					}
					value7 = num5;
					DebugLogger.Verbose($"Grouped recipe excess for overlay: {item2} x{num5} (claims={value8})");
				}
				Recipe recipeByName2 = GetRecipeByName(item2);
				if (recipeByName2 != null)
				{
					PinnedRecipeData pinnedRecipeData2 = BuildPinnedRecipeData(recipeByName2, item2, value7);
					if (pinnedRecipeData2 != null)
					{
						CachedPins.Add(pinnedRecipeData2);
						num++;
					}
					else
					{
						num2++;
					}
				}
				else
				{
					DebugLogger.Warning("Recipe not found: " + item2);
					num2++;
				}
			}
		}
		DebugLogger.Log($"Cache refreshed: {num} pins, {num4} groups, {num2} failed");
		if (Player.m_localPlayer != null && PinModule.Instance != null)
		{
			PinModule.Instance.UIMgr.UpdateUI(PinModule.IsUiVisible);
			PinModule.Instance.UIMgr.RefreshMyPinsList();
		}
	}

	public List<string> GetDisplayPinOrder()
	{
		return GroupClaims.DisplayPinOrder(PinnedRecipes, PinnedRecipeOrder, PinGroups);
	}

	public string BuildRecipeKey(Recipe r)
	{
		if (r == null)
		{
			return null;
		}
		ObjectDB instance = ObjectDB.instance;
		if (instance == null || instance.m_recipes == null)
		{
			return r.name;
		}
		int num = 0;
		int num2 = -1;
		foreach (Recipe recipe in CommunityPatch.RecipeIndex.Named(instance, r.name))
		{
			if (!(recipe == null) && !(recipe.name != r.name))
			{
				if (recipe == r)
				{
					num2 = num;
				}
				num++;
			}
		}
		if (num <= 1 || num2 < 0)
		{
			return r.name;
		}
		return PinKey.BuildOrdinalKey(r.name, num2);
	}

	public Recipe GetRecipeByName(string name)
	{
		if (ObjectDB.instance == null)
		{
			return null;
		}
		if (_fakeRecipeCache.TryGetValue(name, out var value))
		{
			DebugLogger.Verbose("Found cached fake recipe: " + name);
			return value;
		}
		if (PinKey.TrySplitOrdinal(name, out var baseName, out var ordinal))
		{
			Recipe recipe = null;
			int num = 0;
			foreach (Recipe recipe6 in CommunityPatch.RecipeIndex.Named(ObjectDB.instance, baseName))
			{
				if (!(recipe6 == null) && !(recipe6.name != baseName))
				{
					if (recipe == null)
					{
						recipe = recipe6;
					}
					if (num == ordinal)
					{
						DebugLogger.Verbose("Resolved colliding recipe key: " + name);
						return recipe6;
					}
					num++;
				}
			}
			if (recipe != null)
			{
				DebugLogger.Warning($"Recipe key '{name}' is out of range - only {num} recipe(s) named '{baseName}'. Falling back to the first.");
				return recipe;
			}
		}
		if (PinKey.TrySplitUpgrade(name, out var baseName2, out var levelText))
		{
			if (!int.TryParse(levelText, out var result))
			{
				DebugLogger.Warning("Invalid upgrade level in recipe key: " + name);
				return null;
			}
			Recipe recipeByName = GetRecipeByName(baseName2);
			if (recipeByName != null)
			{
				if (!IsValidUpgradeTarget(recipeByName, result, name))
				{
					return null;
				}
				Recipe recipe2 = CreateFakeUpgradeRecipe(recipeByName, result, name);
				if (recipe2 != null)
				{
					return recipe2;
				}
			}
		}
		ItemDrop itemDrop = ObjectDB.instance.GetItemPrefab(name)?.GetComponent<ItemDrop>();
		if (itemDrop != null)
		{
			Recipe recipe3 = ObjectDB.instance.GetRecipe(itemDrop.m_itemData);
			if (recipe3 != null)
			{
				DebugLogger.Verbose("Found standard recipe: " + name);
				return recipe3;
			}
		}
		Recipe recipe4 = null;
		foreach (Recipe recipe7 in CommunityPatch.RecipeIndex.Named(ObjectDB.instance, name))
		{
			if (recipe7 && recipe7.name == name)
			{
				recipe4 = recipe7;
				break;
			}
		}
		if (recipe4 != null)
		{
			DebugLogger.Verbose("Found recipe in ObjectDB: " + name);
			return recipe4;
		}
		GameObject gameObject = ZNetScene.instance?.GetPrefab(name);
		if (gameObject != null)
		{
			Piece component = gameObject.GetComponent<Piece>();
			if (component != null && component.m_resources != null && component.m_resources.Length != 0)
			{
				Recipe recipe5 = ScriptableObject.CreateInstance<Recipe>();
				recipe5.hideFlags = HideFlags.HideAndDontSave;
				recipe5.name = name;
				recipe5.m_item = gameObject.GetComponent<ItemDrop>();
				recipe5.m_resources = (Piece.Requirement[])component.m_resources.Clone();
				_fakeRecipeCache[name] = recipe5;
				DebugLogger.Verbose("Created fake recipe for piece: " + name);
				return recipe5;
			}
		}
		DebugLogger.Warning("Recipe not found anywhere: " + name);
		return null;
	}

	public static string BuildUpgradeRouteSuffix(string recipeKey)
	{
		if (!PinKey.IsForgeUpgradeKey(recipeKey))
		{
			return string.Empty;
		}
		string text = null;
		if (Localization.instance != null)
		{
			string text2 = Localization.instance.Localize("$item_upgrader_name");
			if (!string.IsNullOrEmpty(text2) && !text2.Contains("MISSING KEY"))
			{
				text = text2;
			}
		}
		if (string.IsNullOrEmpty(text))
		{
			PinModule instance = PinModule.Instance;
			text = ((instance == null) ? null : instance.LocalizationMgr)?.GetText("forge_route");
		}
		if (string.IsNullOrEmpty(text))
		{
			return string.Empty;
		}
		return " (" + text + ")";
	}

	private Recipe CreateFakeUpgradeRecipe(Recipe baseRecipe, int targetLevel, string customName)
	{
		if (baseRecipe == null)
		{
			return null;
		}
		if (!IsValidUpgradeTarget(baseRecipe, targetLevel, customName))
		{
			return null;
		}
		Recipe recipe = ScriptableObject.CreateInstance<Recipe>();
		recipe.hideFlags = HideFlags.HideAndDontSave;
		recipe.name = customName;
		recipe.m_item = baseRecipe.m_item;
		recipe.m_amount = 1;
		List<Piece.Requirement> list = new List<Piece.Requirement>();
		Piece.Requirement[] resources = baseRecipe.m_resources;
		foreach (Piece.Requirement requirement in resources)
		{
			if (requirement != null)
			{
				int amount = requirement.GetAmount(targetLevel);
				if (amount > 0)
				{
					Piece.Requirement item = new Piece.Requirement
					{
						m_resItem = requirement.m_resItem,
						m_amount = amount,
						m_amountPerLevel = 0,
						m_recover = requirement.m_recover,
						m_upgraderResource = requirement.m_upgraderResource
					};
					list.Add(item);
				}
			}
		}
		if (list.Count == 0)
		{
			UnityEngine.Object.Destroy(recipe);
			return null;
		}
		recipe.m_resources = list.ToArray();
		_fakeRecipeCache[customName] = recipe;
		DebugLogger.Verbose("Created fake upgrade recipe: " + customName);
		return recipe;
	}

	private bool IsValidUpgradeTarget(Recipe baseRecipe, int targetLevel, string customName)
	{
		if (targetLevel < 2)
		{
			DebugLogger.Warning("Invalid upgrade level for '" + customName + "': target level must be at least 2");
			return false;
		}
		ItemDrop.ItemData.SharedData sharedData = (baseRecipe.m_item?.m_itemData)?.m_shared;
		if (sharedData == null)
		{
			DebugLogger.Warning("Cannot validate upgrade level for '" + customName + "' - item data is missing");
			return false;
		}
		int maxQuality = sharedData.m_maxQuality;
		bool flag = PinKey.IsForgeUpgradeKey(customName);
		if (maxQuality < 2 || (targetLevel > maxQuality && !flag))
		{
			DebugLogger.Warning($"Invalid upgrade level for '{customName}': target={targetLevel}, max={maxQuality}");
			return false;
		}
		return true;
	}

	// Resolve the exact visible grid/list entry. Display names can collide or be hidden by BatchCraft.
	public void TryPinHoveredRecipe(InventoryGui gui, Action<string> onKey = null)
	{
		if (!gui.m_recipeListRoot || !gui.m_recipeListRoot.gameObject.activeInHierarchy) return;
		var scroll = gui.m_recipeListRoot.GetComponentInParent<ScrollRect>();
		if (scroll && scroll.viewport && !InputHelper.IsMouseOverRect(scroll.viewport, false)) return;
		foreach (var pair in gui.m_availableRecipes)
		{
			if (!pair.InterfaceElement || !pair.InterfaceElement.activeInHierarchy ||
				pair.InterfaceElement.transform is not RectTransform rect || !InputHelper.IsMouseOverRect(rect, false))
				continue;
			var key = KeyFor(pair);
			if (key != null && (!IsUnpinHotkeyHeld() || PinnedRecipes.ContainsKey(key)))
				PinOrHandOver(key, onKey);
			return;
		}
	}

	internal string KeyFor(InventoryGui.RecipeDataPair pair)
	{
		var recipe = pair.Recipe;
		if (!recipe || !recipe.m_item) return null;
		var item = pair.ItemData;
		if (item == null) return BuildRecipeKey(recipe);
		var station = Player.m_localPlayer.GetCurrentCraftingStation();
		bool forge = station && station.m_upgrader;
		var key = PinKey.BuildUpgradeKey(recipe.m_item.name, item.m_quality + 1, forge);
		if (!forge && item.m_quality >= item.m_shared.m_maxQuality)
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, PinModule.Instance.LocalizationMgr.GetText("max_level"));
		else if (GetRecipeByName(key) == null)
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, PinModule.Instance.LocalizationMgr.GetText("no_upgrade_cost"));
		else return key;
		return null;
	}

	public void TryPinHoveredPiece(Action<string> onKey = null)
	{
		var piece = BuildMenu.MenuModule.HoveredPiece;
		if (!piece && Hud.instance && Hud.IsPieceSelectionVisible()) piece = Hud.instance.m_hoveredPiece;
		if (!piece || piece.m_resources == null || piece.m_resources.Length == 0) return;
		var key = Utils.GetPrefabName(piece.gameObject);
		if (!IsUnpinHotkeyHeld() || PinnedRecipes.ContainsKey(key)) PinOrHandOver(key, onKey);
	}

	private void PinOrHandOver(string key, Action<string> onKey)
	{
		if (onKey != null)
		{
			onKey(key);
		}
		else
		{
			TogglePin(key);
		}
	}

	public bool IsUnpinHotkeyHeld()
	{
		KeyCode keyCode = PinModule.HotkeyUnpin?.Value ?? KeyCode.LeftShift;
		if (keyCode != KeyCode.None)
		{
			return Input.GetKey(keyCode);
		}
		return false;
	}

	internal void TogglePin(string key, bool? forceUnpin = null)
	{
		bool remove = forceUnpin ?? IsUnpinHotkeyHeld();
		int current = GetIndividualPinCount(key);
		if (remove && current <= 0)
		{
			var group = GetGroupContainingRecipe(key);
			if (group != null) Notify("remove_in_group", group);
			return;
		}
		SetPinCount(key, remove ? current - 1 : current + 1);
	}

	private static void Notify(string key, params object[] args) =>
		Player.m_localPlayer?.Message(MessageHud.MessageType.Center,
			string.Format(PinModule.Instance.LocalizationMgr.GetText(key), args));

	// Group quantities and the individual row share a total. Apply a batch with a single save and HUD refresh.
	public void SetPinCount(string key, int target)
	{
		if (!PinModule.Enabled) return;
		target = Mathf.Clamp(target, 0, PinCountPanel.TypedMax);
		int claims = GetGroupClaimCount(key);
		PinnedRecipes.TryGetValue(key, out int total);
		int current = total - claims;
		if (current == target) return;
		if (current == 0 && target > 0 && GetEffectivePinCount() >= PinModule.MaximumPins.Value)
		{
			Notify("list_full");
			return;
		}
		if (target == 0 && claims == 0)
		{
			PinnedRecipes.Remove(key);
			PinnedRecipeOrder.Remove(key);
		}
		else
		{
			PinnedRecipes[key] = target + claims;
			if (!PinnedRecipeOrder.Contains(key)) PinnedRecipeOrder.Add(key);
		}
		if (target == 0) Notify("unpinned");
		else if (current == 0 && target == 1) Notify("pinned");
		else Notify(target > current ? "added_more" : "decreased", target);
		RefreshRecipeCache();
		PinModule.Instance.DataMgr.SavePins();
	}

	public string GetPinTitle(string key)
	{
		Recipe recipeByName = GetRecipeByName(key);
		if (recipeByName == null)
		{
			return key;
		}
		string text = GetRawRecipeName(recipeByName);
		if (string.IsNullOrEmpty(text))
		{
			text = recipeByName.name;
		}
		return (((Localization.instance != null) ? Localization.instance.Localize(text) : text) + PinKey.BuildUpgradeLevelSuffix(key)).Replace("\r", "").Replace("\n", "");
	}

	public int GetIndividualPinCount(string key)
	{
		int value;
		return (PinnedRecipes.TryGetValue(key, out value) ? value : 0) - GetGroupClaimCount(key);
	}

	public void RemoveIndividualPins(string key) => SetPinCount(key, 0);

	private string GetRawRecipeName(Recipe r)
	{
		if (r.m_item != null && r.m_item.m_itemData != null)
		{
			return r.m_item.m_itemData.m_shared.m_name;
		}
		GameObject gameObject = ZNetScene.instance?.GetPrefab(r.name);
		if (gameObject != null)
		{
			ItemDrop component = gameObject.GetComponent<ItemDrop>();
			if (component != null)
			{
				return component.m_itemData.m_shared.m_name;
			}
			Piece component2 = gameObject.GetComponent<Piece>();
			if (component2 != null)
			{
				return component2.m_name;
			}
		}
		return null;
	}

	private PinnedRecipeData BuildPinnedRecipeData(Recipe r, string recipeName, int count)
	{
		if (r == null)
		{
			return null;
		}
		PinnedRecipeData pinnedRecipeData = new PinnedRecipeData
		{
			IsDirty = true,
			RecipeRef = r,
			PinKey = recipeName
		};
		if (r.m_item != null && r.m_item.m_itemData != null)
		{
			pinnedRecipeData.Icon = r.m_item.m_itemData.GetIcon();
			pinnedRecipeData.RawName = r.m_item.m_itemData.m_shared?.m_name;
		}
		else if (r.m_item != null)
		{
			DebugLogger.Warning("BuildPinnedRecipeData: recipe '" + recipeName + "' has item without itemData, using fallback name");
		}
		else
		{
			GameObject gameObject = ZNetScene.instance?.GetPrefab(r.name);
			if (gameObject != null)
			{
				Piece component = gameObject.GetComponent<Piece>();
				if (component != null)
				{
					pinnedRecipeData.Icon = component.m_icon;
					pinnedRecipeData.RawName = component.m_name;
				}
			}
		}
		if (string.IsNullOrEmpty(pinnedRecipeData.RawName))
		{
			pinnedRecipeData.RawName = r.name;
		}
		string text = pinnedRecipeData.RawName;
		if (Localization.instance != null)
		{
			text = Localization.instance.Localize(pinnedRecipeData.RawName) + PinKey.BuildUpgradeLevelSuffix(recipeName);
		}
		text = text.Replace("\r", "").Replace("\n", "");
		if (r.m_amount > 1)
		{
			text += $" (x{r.m_amount})";
		}
		if (count > 1)
		{
			text = $"{count}x {text}";
		}
		pinnedRecipeData.CachedHeader = text;
		if (r.m_resources == null)
		{
			DebugLogger.Warning("BuildPinnedRecipeData: recipe '" + recipeName + "' has null resources, skipping");
			return null;
		}
		bool flag = PinKey.IsForgeUpgradeKey(recipeName);
		Piece.Requirement[] resources = r.m_resources;
		foreach (Piece.Requirement requirement in resources)
		{
			if (requirement == null || requirement.m_amount <= 0 || requirement.m_upgraderResource != flag)
			{
				continue;
			}
			if (requirement.m_resItem == null || requirement.m_resItem.m_itemData == null)
			{
				DebugLogger.Warning("BuildPinnedRecipeData: skipping invalid resource in '" + recipeName + "'");
				continue;
			}
			PinnedResData pinnedResData = new PinnedResData
			{
				ItemName = requirement.m_resItem.m_itemData.m_shared?.m_name,
				Icon = requirement.m_resItem.m_itemData.GetIcon(),
				RequiredAmount = requirement.m_amount * count,
				SingleAmount = requirement.m_amount,
				LastKnownAmount = -1,
				LastKnownInvAmount = -1
			};
			if (string.IsNullOrEmpty(pinnedResData.ItemName))
			{
				DebugLogger.Warning("BuildPinnedRecipeData: skipping resource with empty item name in '" + recipeName + "'");
				continue;
			}
			string text2 = pinnedResData.ItemName;
			if (Localization.instance != null)
			{
				text2 = Localization.instance.Localize(pinnedResData.ItemName);
			}
			text2 = text2.Replace("\r", "").Replace("\n", "");
			pinnedResData.CachedName = text2;
			pinnedRecipeData.Resources.Add(pinnedResData);
		}
		if (r.m_requireOnlyOneIngredient && pinnedRecipeData.Resources.Count > 0)
		{
			string text3 = PinModule.Instance.LocalizationMgr.GetText("any_one_of");
			pinnedRecipeData.AnyOneRow = new PinnedResData
			{
				CachedName = string.Format(text3, pinnedRecipeData.Resources.Count),
				ItemName = "ANYONE:" + recipeName,
				Alternatives = pinnedRecipeData.Resources,
				Icon = pinnedRecipeData.Resources[0].Icon,
				RequiredAmount = count,
				SingleAmount = 0,
				LastKnownAmount = -1,
				LastKnownInvAmount = -1
			};
		}
		StationBadge.Resolve(pinnedRecipeData, r, recipeName, this);
		return pinnedRecipeData;
	}

	public bool CreateGroup(string groupName, List<string> selectedKeys)
	{
		if (string.IsNullOrWhiteSpace(groupName))
		{
			DebugLogger.Warning("CreateGroup: group name is empty");
			return false;
		}
		if (selectedKeys == null || selectedKeys.Count < 2)
		{
			DebugLogger.Warning($"CreateGroup: need at least 2 pins, got {selectedKeys?.Count ?? 0}");
			return false;
		}
		if (PinGroups.ContainsKey(groupName))
		{
			DebugLogger.Warning("CreateGroup: group '" + groupName + "' already exists");
			return false;
		}
		PinGroupData pinGroupData = new PinGroupData
		{
			GroupName = groupName
		};
		foreach (string selectedKey in selectedKeys)
		{
			if (PinnedRecipes.TryGetValue(selectedKey, out var value))
			{
				int groupClaimCount = GetGroupClaimCount(selectedKey);
				int num = value - groupClaimCount;
				if (num <= 0)
				{
					DebugLogger.Warning($"CreateGroup: recipe key '{selectedKey}' has no ungrouped excess to claim (total={value}, claims={groupClaimCount}), skipping");
					continue;
				}
				pinGroupData.MemberRecipeKeys.Add(selectedKey);
				pinGroupData.MemberCounts[selectedKey] = num;
				DebugLogger.Verbose(string.Format("CreateGroup: added member '{0}' to group '{1}' (claim={2}, total={3}, previousClaims={4})", new object[5] { selectedKey, groupName, num, value, groupClaimCount }));
			}
			else
			{
				DebugLogger.Warning("CreateGroup: recipe key '" + selectedKey + "' not found in PinnedRecipes, skipping");
			}
		}
		if (pinGroupData.MemberRecipeKeys.Count < 2)
		{
			DebugLogger.Warning($"CreateGroup: only {pinGroupData.MemberRecipeKeys.Count} valid members, need at least 2");
			return false;
		}
		PinGroups[groupName] = pinGroupData;
		string item = "GROUP:" + groupName;
		PinnedRecipeOrder.Add(item);
		DebugLogger.Log($"Group created: '{groupName}' with {pinGroupData.MemberRecipeKeys.Count} members (added to end)");
		RefreshRecipeCache();
		PinModule.Instance?.DataMgr.SavePins();
		return true;
	}

	public bool DisbandGroup(string groupName)
	{
		if (!PinGroups.TryGetValue(groupName, out var value))
		{
			DebugLogger.Warning("DisbandGroup: group '" + groupName + "' not found");
			return false;
		}
		int value2 = PinModule.MaximumPins.Value;
		int effectivePinCountAfterDisband = GetEffectivePinCountAfterDisband(groupName);
		if (effectivePinCountAfterDisband > value2)
		{
			DebugLogger.Warning($"DisbandGroup: '{groupName}' not disbanded - it would leave {effectivePinCountAfterDisband} pins, max is {value2}");
			return false;
		}
		PinGroups.Remove(groupName);
		PinnedRecipeOrder.Remove("GROUP:" + groupName);
		DebugLogger.Log($"Group disbanded: '{groupName}' ({value.MemberRecipeKeys.Count} members restored)");
		RefreshRecipeCache();
		PinModule.Instance?.DataMgr.SavePins();
		return true;
	}

	public void DecrementGroupMemberCounts(string recipeKey)
	{
		string text = null;
		foreach (string item in PinnedRecipeOrder)
		{
			if (item.StartsWith("GROUP:"))
			{
				string text2 = item.Substring(6);
				if (PinGroups.TryGetValue(text2, out var value) && value.MemberCounts.ContainsKey(recipeKey))
				{
					text = text2;
				}
			}
		}
		if (text == null)
		{
			return;
		}
		string text3 = text;
		if (!PinGroups.TryGetValue(text3, out var value2))
		{
			return;
		}
		int num = value2.MemberCounts[recipeKey];
		int num2 = num - 1;
		if (num2 <= 0)
		{
			value2.MemberCounts.Remove(recipeKey);
			value2.MemberRecipeKeys.Remove(recipeKey);
			DebugLogger.Log($"AutoUnpin: '{recipeKey}' claim reached 0, removed from group '{text3}' ({value2.MemberRecipeKeys.Count} remaining)");
			if (value2.MemberRecipeKeys.Count < 2)
			{
				DebugLogger.Log($"AutoUnpin: Group '{text3}' auto-disbanded ({value2.MemberRecipeKeys.Count} members)");
				PinGroups.Remove(text3);
				PinnedRecipeOrder.Remove("GROUP:" + text3);
			}
		}
		else
		{
			value2.MemberCounts[recipeKey] = num2;
			DebugLogger.Log(string.Format("AutoUnpin: '{0}' claim decremented in group '{1}': {2}->{3}", new object[4] { recipeKey, text3, num, num2 }));
		}
	}

	public void RemoveMemberFromGroup(string groupName, string recipeKey)
	{
		if (!PinGroups.TryGetValue(groupName, out var value))
		{
			DebugLogger.Warning("RemoveMemberFromGroup: group '" + groupName + "' not found");
			return;
		}
		if (!value.MemberRecipeKeys.Remove(recipeKey))
		{
			DebugLogger.Warning("RemoveMemberFromGroup: '" + recipeKey + "' not in group '" + groupName + "'");
			return;
		}
		int value2;
		int num = ((!value.MemberCounts.TryGetValue(recipeKey, out value2)) ? 1 : value2);
		value.MemberCounts.Remove(recipeKey);
		DebugLogger.Log(string.Format("Removed '{0}' from group '{1}' (claim={2}, {3} remaining)", new object[4]
		{
			recipeKey,
			groupName,
			num,
			value.MemberRecipeKeys.Count
		}));
		if (PinnedRecipes.TryGetValue(recipeKey, out var value3))
		{
			int num2 = value3 - num;
			if (num2 <= 0)
			{
				PinnedRecipes.Remove(recipeKey);
				PinnedRecipeOrder.Remove(recipeKey);
			}
			else
			{
				PinnedRecipes[recipeKey] = num2;
			}
		}
		if (value.MemberRecipeKeys.Count < 2)
		{
			DebugLogger.Log($"Group '{groupName}' has {value.MemberRecipeKeys.Count} member(s), auto-disbanding");
			PinGroups.Remove(groupName);
			PinnedRecipeOrder.Remove("GROUP:" + groupName);
		}
		RefreshRecipeCache();
		PinModule.Instance?.DataMgr.SavePins();
	}

	public void RemovePinFromMyPinsPanel(string key, bool isGroup)
	{
		if (isGroup)
		{
			if (!PinGroups.TryGetValue(key, out var value))
			{
				DebugLogger.Warning("RemovePinFromMyPinsPanel: group '" + key + "' not found");
				return;
			}
			foreach (string memberRecipeKey in value.MemberRecipeKeys)
			{
				if (PinnedRecipes.TryGetValue(memberRecipeKey, out var value2))
				{
					int value3;
					int num = ((!value.MemberCounts.TryGetValue(memberRecipeKey, out value3)) ? 1 : value3);
					int num2 = value2 - num;
					if (num2 <= 0)
					{
						PinnedRecipes.Remove(memberRecipeKey);
						PinnedRecipeOrder.Remove(memberRecipeKey);
						DebugLogger.Verbose("Removed group member pin entirely: " + memberRecipeKey);
					}
					else
					{
						PinnedRecipes[memberRecipeKey] = num2;
						DebugLogger.Verbose($"Group member pin kept as individual: {memberRecipeKey} x{num2}");
					}
				}
			}
			PinGroups.Remove(key);
			PinnedRecipeOrder.Remove("GROUP:" + key);
			DebugLogger.Log("Removed group: " + key + " (member excess pins preserved)");
		}
		else
		{
			int groupClaimCount = GetGroupClaimCount(key);
			if (groupClaimCount > 0)
			{
				if (PinnedRecipes.TryGetValue(key, out var value4) && value4 > groupClaimCount)
				{
					PinnedRecipes[key] = groupClaimCount;
					DebugLogger.Log($"Removed individual excess for grouped pin: {key} (kept {groupClaimCount} for groups)");
				}
				else
				{
					DebugLogger.Log($"No individual excess to remove for: {key} (claims={groupClaimCount})");
				}
			}
			else
			{
				PinnedRecipes.Remove(key);
				PinnedRecipeOrder.Remove(key);
				DebugLogger.Log("Removed pin: " + key);
			}
		}
		RefreshRecipeCache();
		PinModule.Instance?.DataMgr.SavePins();
	}

	public void AdjustPinCount(string key, int delta, bool showMessage = true)
	{
		if (!PinnedRecipes.TryGetValue(key, out var value))
		{
			DebugLogger.Warning("AdjustPinCount: recipe '" + key + "' not found");
			return;
		}
		int groupClaimCount = GetGroupClaimCount(key);
		int num = ((groupClaimCount <= 0) ? 1 : (groupClaimCount + 1));
		value += delta;
		DebugLogger.Log(string.Format("AdjustPinCount: {0} -> {1} (min={2}, claims={3})", new object[4] { key, value, num, groupClaimCount }));
		if (value < num)
		{
			value = num;
			DebugLogger.Log($"AdjustPinCount: clamped to minimum {num} for '{key}'");
			return;
		}
		PinnedRecipes[key] = value;
		if (showMessage)
		{
			LocalizationManager localizationManager = PinModule.Instance?.LocalizationMgr;
			if (localizationManager != null)
			{
				int num2 = value - groupClaimCount;
				if (delta > 0)
				{
					string msg = string.Format(localizationManager.GetText("added_more"), num2);
					Player.m_localPlayer?.Message(MessageHud.MessageType.Center, msg);
				}
				else
				{
					string msg2 = string.Format(localizationManager.GetText("decreased"), num2);
					Player.m_localPlayer?.Message(MessageHud.MessageType.Center, msg2);
				}
			}
		}
		RefreshRecipeCache();
		PinModule.Instance?.DataMgr.SavePins();
	}

	public string GetGroupContainingRecipe(string recipeKey)
	{
		foreach (KeyValuePair<string, PinGroupData> pinGroup in PinGroups)
		{
			if (pinGroup.Value.MemberRecipeKeys.Contains(recipeKey))
			{
				return pinGroup.Key;
			}
		}
		return null;
	}

	public int GetGroupClaimCount(string recipeKey)
	{
		return GroupClaims.ClaimCount(PinGroups, recipeKey);
	}

	public int GetEffectivePinCountAfterDisband(string groupName)
	{
		return GroupClaims.EffectivePinCountAfterDisband(PinnedRecipes, PinGroups, groupName);
	}

	public int GetEffectivePinCount()
	{
		return GroupClaims.EffectivePinCount(PinnedRecipes, PinGroups);
	}
}
