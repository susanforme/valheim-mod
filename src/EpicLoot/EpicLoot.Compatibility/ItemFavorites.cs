using System;
using System.Collections.Generic;
using BepInEx.Bootstrap;
using EpicLoot.Config;
using ItemFavoriteFrameworkAPI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Compatibility;

public static class ItemFavorites
{
	private const string StarName = "EL_FavoriteStar";

	private static bool _reportedFailure;

	public static bool IsLoaded => ItemFavoriteFrameworkAPI.ItemFavorites.IsLoaded();

	public static bool IsProtected(ItemDrop.ItemData item)
	{
		if (item == null || !ELConfig.RespectItemFavorites.Value)
		{
			return false;
		}
		try
		{
			return ItemFavoriteFrameworkAPI.ItemFavorites.IsProtected(item);
		}
		catch (Exception e)
		{
			ReportFailure(e);
			return true;
		}
	}

	public static void UpdateStar(Image icon, ItemDrop.ItemData item)
	{
		if (icon == null)
		{
			return;
		}
		Transform transform = icon.transform.Find("EL_FavoriteStar");
		int num = ((item != null && ELConfig.ShowFavoriteStars.Value) ? GetMarks(item) : 0);
		if ((num & 3) == 0)
		{
			if (transform != null)
			{
				transform.gameObject.SetActive(value: false);
			}
			return;
		}
		Image image = ((transform != null) ? transform.GetComponent<Image>() : CreateStar(icon));
		if (!(image == null))
		{
			image.color = (((num & 1) != 0) ? ItemFavoriteFrameworkAPI.ItemFavorites.GetFavoriteColor() : ItemFavoriteFrameworkAPI.ItemFavorites.GetFavoritedSlotColor());
			image.gameObject.SetActive(value: true);
		}
	}

	private static int GetMarks(ItemDrop.ItemData item)
	{
		try
		{
			return ItemFavoriteFrameworkAPI.ItemFavorites.GetMarks(item);
		}
		catch (Exception e)
		{
			ReportFailure(e);
			return 0;
		}
	}

	private static Image CreateStar(Image icon)
	{
		Sprite favoriteIcon = ItemFavoriteFrameworkAPI.ItemFavorites.GetFavoriteIcon();
		if (favoriteIcon == null)
		{
			return null;
		}
		GameObject gameObject = new GameObject("EL_FavoriteStar", typeof(RectTransform), typeof(Image));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.SetParent(icon.transform, worldPositionStays: false);
		rectTransform.anchorMin = new Vector2(0f, 0.55f);
		rectTransform.anchorMax = new Vector2(0.45f, 1f);
		rectTransform.offsetMin = Vector2.zero;
		rectTransform.offsetMax = Vector2.zero;
		Image component = gameObject.GetComponent<Image>();
		component.sprite = favoriteIcon;
		component.preserveAspect = true;
		component.raycastTarget = false;
		return component;
	}

	public static void RegisterLootIntegration()
	{
		if (!ItemFavoriteFrameworkAPI.ItemFavorites.IsLoaded())
		{
			if (Chainloader.PluginInfos.ContainsKey("MidnightsFX.ItemFavoriteFramework"))
			{
				EpicLoot.LogWarningForce("Item Favorite Framework is installed but its API was not found; favorites are ignored.");
			}
			return;
		}
		EpicLoot.Log($"Item Favorite Framework {ItemFavoriteFrameworkAPI.ItemFavorites.GetPluginVersion()} found (API {ItemFavoriteFrameworkAPI.ItemFavorites.GetApiVersion()}); " + "favorited items are kept out of destructive enchanting lists.");
		try
		{
			if (ItemFavoriteFrameworkAPI.ItemFavorites.RegisterWishlistProvider("epicloot", ItemFavoritesWishlist.GetSchema, ItemFavoritesWishlist.Matches, ItemFavoritesWishlist.Describe, ItemFavoritesWishlist.Suggest))
			{
				EpicLoot.Log("Registered Epic Loot's wishlist conditions with Item Favorite Framework.");
			}
			ItemFavoriteFrameworkAPI.ItemFavorites.AddItemNameProvider(ItemFavoritesWishlist.DisplayName);
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarningForce("Could not register Epic Loot's wishlist conditions with Item Favorite Framework: " + ex.Message);
		}
	}

	public static void RequestLootRolls(List<GameObject> loot, string characterName, Vector3 dropPoint)
	{
		if (loot == null || loot.Count == 0 || !ELConfig.RequestLootRolls.Value)
		{
			return;
		}
		try
		{
			if (!ItemFavoriteFrameworkAPI.ItemFavorites.IsRollingAvailable())
			{
				return;
			}
			GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(characterName) : null);
			Character character = ((gameObject != null) ? gameObject.GetComponent<Character>() : null);
			if (ELConfig.LootRollBossesOnly.Value && (character == null || !character.IsBoss()))
			{
				return;
			}
			string playerIdsNearJson = ItemFavoriteFrameworkAPI.ItemFavorites.GetPlayerIdsNearJson(dropPoint, ELConfig.LootRollPlayerRange.Value);
			if (JArray.Parse(playerIdsNearJson).Count < ELConfig.LootRollMinimumPlayers.Value)
			{
				return;
			}
			string text = ((character != null) ? Localization.instance.Localize(character.m_name) : characterName);
			string optionsJson = new JObject
			{
				["label"] = text,
				["source"] = "epicloot",
				["groupId"] = $"epicloot-{characterName}-{DateTime.UtcNow.Ticks}"
			}.ToString(Formatting.None);
			foreach (GameObject item in loot)
			{
				ItemDrop itemDrop = ((item != null) ? item.GetComponent<ItemDrop>() : null);
				if (!(itemDrop == null) && itemDrop.m_itemData.IsMagic(out var magicItem) && magicItem.Rarity >= ELConfig.LootRollMinimumRarity.Value && !ItemFavoriteFrameworkAPI.ItemFavorites.StartRoll(itemDrop, playerIdsNearJson, optionsJson, out var _, out var error))
				{
					EpicLoot.Log("No loot roll for " + itemDrop.m_itemData.m_shared.m_name + ": " + error + ".");
				}
			}
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarningForce("Starting loot rolls failed: " + ex.Message);
		}
	}

	private static void ReportFailure(Exception e)
	{
		if (!_reportedFailure)
		{
			_reportedFailure = true;
			EpicLoot.LogErrorForce($"Item Favorite Framework threw while checking an item; items it cannot check are treated as favorited: {e}");
		}
	}
}
