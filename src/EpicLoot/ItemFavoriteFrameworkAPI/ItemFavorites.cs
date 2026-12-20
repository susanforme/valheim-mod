using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace ItemFavoriteFrameworkAPI;

public static class ItemFavorites
{
	private delegate bool StartRollFn(ItemDrop drop, string playerIdsJson, string optionsJson, ref string rollId, ref string error);

	private delegate bool StartRollForItemFn(ItemDrop.ItemData item, Vector3 position, string playerIdsJson, string optionsJson, ref string rollId, ref string error);

	public const string PluginGuid = "MidnightsFX.ItemFavoriteFramework";

	public const int MarkItemFavorite = 1;

	public const int MarkSlotFavorite = 2;

	public const int MarkTrash = 4;

	public const string MarkIdFavorite = "favorite";

	public const string MarkIdTrash = "trash";

	public const int ButtonLeft = 0;

	public const int ButtonRight = 1;

	public const int RollPass = 1;

	public const int RollGreed = 2;

	public const int RollNeed = 3;

	private const string ApiTypeName = "ItemFavoriteFramework.API, ItemFavoriteFramework";

	private static bool bound;

	private static Type apiType;

	private static Func<int> getApiVersion;

	private static Func<string> getPluginVersion;

	private static Func<string, bool> hasEndpoint;

	private static Func<bool> isReady;

	private static Func<ItemDrop.ItemData, bool> isItemFavorited;

	private static Func<ItemDrop.ItemData, bool> isItemTrashFlagged;

	private static Func<int, int, bool> isSlotFavorited;

	private static Func<ItemDrop.ItemData, bool> isItemInFavoritedSlot;

	private static Func<ItemDrop.ItemData, bool> isProtected;

	private static Func<ItemDrop.ItemData, int> getMarks;

	private static Func<Inventory, List<ItemDrop.ItemData>> getFavoritedItems;

	private static Func<Inventory, List<ItemDrop.ItemData>> getTrashFlaggedItems;

	private static Func<Inventory, List<ItemDrop.ItemData>> getProtectedItems;

	private static Func<List<Vector2i>> getFavoritedSlots;

	private static Func<ItemDrop.ItemData, bool, bool> setItemFavorited;

	private static Func<ItemDrop.ItemData, bool, bool> setItemTrashFlagged;

	private static Func<int, int, bool, bool> setSlotFavorited;

	private static Action<Action> addChangedListener;

	private static Action<Action> removeChangedListener;

	private static Func<Sprite> getFavoriteIcon;

	private static Func<Sprite> getTrashIcon;

	private static Func<Color> getFavoriteColor;

	private static Func<Color> getFavoritedSlotColor;

	private static Func<Color> getTrashColor;

	private static Func<string, string, Color, Sprite, string, bool> registerMarkType;

	private static Func<string, bool> isMarkTypeRegistered;

	private static Func<ItemDrop.ItemData, string, bool> hasCustomMark;

	private static Func<ItemDrop.ItemData, List<string>> getCustomMarks;

	private static Func<ItemDrop.ItemData, string, bool, bool> setCustomMark;

	private static Action<Action<ItemDrop.ItemData, string, bool>> addMarkListener;

	private static Action<Action<ItemDrop.ItemData, string, bool>> removeMarkListener;

	private static Action<Func<Inventory, ItemDrop.ItemData, int, bool>> addItemClickHandler;

	private static Action<Func<Inventory, ItemDrop.ItemData, int, bool>> removeItemClickHandler;

	private static Func<ItemDrop.ItemData, bool> isItemWishlisted;

	private static Func<string> getWishlistJson;

	private static Func<string, string, bool> addWishlistEntry;

	private static Func<ItemDrop.ItemData, bool> addWishlistEntryFromItem;

	private static Func<string, int> removeWishlistEntries;

	private static Action<Action> addWishlistChangedListener;

	private static Action<Action> removeWishlistChangedListener;

	private static Action openWishlistEditor;

	private static Func<string, Func<string, string>, Func<ItemDrop.ItemData, string, bool>, Func<string, string>, Func<ItemDrop.ItemData, string>, bool> registerWishlistProvider;

	private static Func<string, bool> unregisterWishlistProvider;

	private static Func<Sprite> getWishlistIcon;

	private static Func<Color> getWishlistColor;

	private static Action<Func<ItemDrop.ItemData, string>> addItemNameProvider;

	private static Action<Func<ItemDrop.ItemData, string>> removeItemNameProvider;

	private static Func<string> getServerFeaturesJson;

	private static Func<string> getConnectedPlayersJson;

	private static Func<long, string> getPlayerWishlistJson;

	private static Func<ItemDrop.ItemData, string> getWantedByJson;

	private static Func<bool> isRollingAvailable;

	private static StartRollFn startRoll;

	private static StartRollForItemFn startRollForItem;

	private static Func<ItemDrop, string> getRollStateJson;

	private static Func<ItemDrop, bool> isDropLocked;

	private static Func<ItemDrop, long, bool> canPlayerPickUp;

	private static Func<string, int, bool> submitRollVote;

	private static Action<Action<string>> addRollListener;

	private static Action<Action<string>> removeRollListener;

	private static Func<Vector3, float, string> getPlayerIdsNearJson;

	private static Func<Character, string> getDamagerPlayerIdsJson;

	public static bool IsLoaded()
	{
		Bind();
		return apiType != null;
	}

	public static int GetApiVersion()
	{
		Bind();
		if (getApiVersion == null)
		{
			return 0;
		}
		return getApiVersion();
	}

	public static string GetPluginVersion()
	{
		Bind();
		if (getPluginVersion == null)
		{
			return "";
		}
		return getPluginVersion();
	}

	public static bool HasEndpoint(string name)
	{
		Bind();
		if (hasEndpoint != null)
		{
			return hasEndpoint(name);
		}
		return false;
	}

	public static bool IsReady()
	{
		Bind();
		if (isReady != null)
		{
			return isReady();
		}
		return false;
	}

	public static bool IsItemFavorited(ItemDrop.ItemData item)
	{
		Bind();
		if (isItemFavorited != null)
		{
			return isItemFavorited(item);
		}
		return false;
	}

	public static bool IsItemTrashFlagged(ItemDrop.ItemData item)
	{
		Bind();
		if (isItemTrashFlagged != null)
		{
			return isItemTrashFlagged(item);
		}
		return false;
	}

	public static bool IsSlotFavorited(int x, int y)
	{
		Bind();
		if (isSlotFavorited != null)
		{
			return isSlotFavorited(x, y);
		}
		return false;
	}

	public static bool IsItemInFavoritedSlot(ItemDrop.ItemData item)
	{
		Bind();
		if (isItemInFavoritedSlot != null)
		{
			return isItemInFavoritedSlot(item);
		}
		return false;
	}

	public static bool IsProtected(ItemDrop.ItemData item)
	{
		Bind();
		if (isProtected != null)
		{
			return isProtected(item);
		}
		return false;
	}

	public static int GetMarks(ItemDrop.ItemData item)
	{
		Bind();
		if (getMarks == null)
		{
			return 0;
		}
		return getMarks(item);
	}

	public static List<ItemDrop.ItemData> GetFavoritedItems(Inventory inventory)
	{
		Bind();
		if (getFavoritedItems == null)
		{
			return new List<ItemDrop.ItemData>();
		}
		return getFavoritedItems(inventory);
	}

	public static List<ItemDrop.ItemData> GetTrashFlaggedItems(Inventory inventory)
	{
		Bind();
		if (getTrashFlaggedItems == null)
		{
			return new List<ItemDrop.ItemData>();
		}
		return getTrashFlaggedItems(inventory);
	}

	public static List<ItemDrop.ItemData> GetProtectedItems(Inventory inventory)
	{
		Bind();
		if (getProtectedItems == null)
		{
			return new List<ItemDrop.ItemData>();
		}
		return getProtectedItems(inventory);
	}

	public static List<Vector2i> GetFavoritedSlots()
	{
		Bind();
		if (getFavoritedSlots == null)
		{
			return new List<Vector2i>();
		}
		return getFavoritedSlots();
	}

	public static bool SetItemFavorited(ItemDrop.ItemData item, bool favorited)
	{
		Bind();
		if (setItemFavorited != null)
		{
			return setItemFavorited(item, favorited);
		}
		return false;
	}

	public static bool SetItemTrashFlagged(ItemDrop.ItemData item, bool trashFlagged)
	{
		Bind();
		if (setItemTrashFlagged != null)
		{
			return setItemTrashFlagged(item, trashFlagged);
		}
		return false;
	}

	public static bool SetSlotFavorited(int x, int y, bool favorited)
	{
		Bind();
		if (setSlotFavorited != null)
		{
			return setSlotFavorited(x, y, favorited);
		}
		return false;
	}

	public static void AddChangedListener(Action listener)
	{
		Bind();
		addChangedListener?.Invoke(listener);
	}

	public static void RemoveChangedListener(Action listener)
	{
		Bind();
		removeChangedListener?.Invoke(listener);
	}

	public static Sprite GetFavoriteIcon()
	{
		Bind();
		if (getFavoriteIcon == null)
		{
			return null;
		}
		return getFavoriteIcon();
	}

	public static Sprite GetTrashIcon()
	{
		Bind();
		if (getTrashIcon == null)
		{
			return null;
		}
		return getTrashIcon();
	}

	public static Color GetFavoriteColor()
	{
		Bind();
		if (getFavoriteColor == null)
		{
			return new Color(1f, 0.85f, 0f);
		}
		return getFavoriteColor();
	}

	public static Color GetFavoritedSlotColor()
	{
		Bind();
		if (getFavoritedSlotColor == null)
		{
			return new Color(0f, 0.5f, 1f);
		}
		return getFavoritedSlotColor();
	}

	public static Color GetTrashColor()
	{
		Bind();
		if (getTrashColor == null)
		{
			return new Color(0.5f, 0f, 0f);
		}
		return getTrashColor();
	}

	public static bool RegisterMarkType(string id, string group, Color color, Sprite icon, string tooltipToken)
	{
		Bind();
		if (registerMarkType != null)
		{
			return registerMarkType(id, group, color, icon, tooltipToken);
		}
		return false;
	}

	public static bool IsMarkTypeRegistered(string id)
	{
		Bind();
		if (isMarkTypeRegistered != null)
		{
			return isMarkTypeRegistered(id);
		}
		return false;
	}

	public static bool HasCustomMark(ItemDrop.ItemData item, string id)
	{
		Bind();
		if (hasCustomMark != null)
		{
			return hasCustomMark(item, id);
		}
		return false;
	}

	public static List<string> GetCustomMarks(ItemDrop.ItemData item)
	{
		Bind();
		if (getCustomMarks == null)
		{
			return new List<string>();
		}
		return getCustomMarks(item);
	}

	public static bool SetCustomMark(ItemDrop.ItemData item, string id, bool marked)
	{
		Bind();
		if (setCustomMark != null)
		{
			return setCustomMark(item, id, marked);
		}
		return false;
	}

	public static void AddMarkListener(Action<ItemDrop.ItemData, string, bool> listener)
	{
		Bind();
		addMarkListener?.Invoke(listener);
	}

	public static void RemoveMarkListener(Action<ItemDrop.ItemData, string, bool> listener)
	{
		Bind();
		removeMarkListener?.Invoke(listener);
	}

	public static void AddItemClickHandler(Func<Inventory, ItemDrop.ItemData, int, bool> handler)
	{
		Bind();
		addItemClickHandler?.Invoke(handler);
	}

	public static void RemoveItemClickHandler(Func<Inventory, ItemDrop.ItemData, int, bool> handler)
	{
		Bind();
		removeItemClickHandler?.Invoke(handler);
	}

	public static bool IsItemWishlisted(ItemDrop.ItemData item)
	{
		Bind();
		if (isItemWishlisted != null)
		{
			return isItemWishlisted(item);
		}
		return false;
	}

	public static string GetWishlistJson()
	{
		Bind();
		if (getWishlistJson == null)
		{
			return "[]";
		}
		return getWishlistJson();
	}

	public static bool AddWishlistEntry(string prefabName, string criteriaJson)
	{
		Bind();
		if (addWishlistEntry != null)
		{
			return addWishlistEntry(prefabName, criteriaJson);
		}
		return false;
	}

	public static bool AddWishlistEntryFromItem(ItemDrop.ItemData item)
	{
		Bind();
		if (addWishlistEntryFromItem != null)
		{
			return addWishlistEntryFromItem(item);
		}
		return false;
	}

	public static int RemoveWishlistEntries(string prefabName)
	{
		Bind();
		if (removeWishlistEntries == null)
		{
			return 0;
		}
		return removeWishlistEntries(prefabName);
	}

	public static void AddWishlistChangedListener(Action listener)
	{
		Bind();
		addWishlistChangedListener?.Invoke(listener);
	}

	public static void RemoveWishlistChangedListener(Action listener)
	{
		Bind();
		removeWishlistChangedListener?.Invoke(listener);
	}

	public static void OpenWishlistEditor()
	{
		Bind();
		openWishlistEditor?.Invoke();
	}

	public static bool RegisterWishlistProvider(string providerId, Func<string, string> getSchemaJson, Func<ItemDrop.ItemData, string, bool> matches, Func<string, string> describe, Func<ItemDrop.ItemData, string> suggest)
	{
		Bind();
		if (registerWishlistProvider != null)
		{
			return registerWishlistProvider(providerId, getSchemaJson, matches, describe, suggest);
		}
		return false;
	}

	public static bool UnregisterWishlistProvider(string providerId)
	{
		Bind();
		if (unregisterWishlistProvider != null)
		{
			return unregisterWishlistProvider(providerId);
		}
		return false;
	}

	public static Sprite GetWishlistIcon()
	{
		Bind();
		if (getWishlistIcon == null)
		{
			return null;
		}
		return getWishlistIcon();
	}

	public static Color GetWishlistColor()
	{
		Bind();
		if (getWishlistColor == null)
		{
			return new Color(0.95f, 0.36f, 0.55f);
		}
		return getWishlistColor();
	}

	public static void AddItemNameProvider(Func<ItemDrop.ItemData, string> provider)
	{
		Bind();
		addItemNameProvider?.Invoke(provider);
	}

	public static void RemoveItemNameProvider(Func<ItemDrop.ItemData, string> provider)
	{
		Bind();
		removeItemNameProvider?.Invoke(provider);
	}

	public static string GetServerFeaturesJson()
	{
		Bind();
		if (getServerFeaturesJson == null)
		{
			return "{\"iff\":false}";
		}
		return getServerFeaturesJson();
	}

	public static string GetConnectedPlayersJson()
	{
		Bind();
		if (getConnectedPlayersJson == null)
		{
			return "[]";
		}
		return getConnectedPlayersJson();
	}

	public static string GetPlayerWishlistJson(long playerId)
	{
		Bind();
		if (getPlayerWishlistJson == null)
		{
			return "[]";
		}
		return getPlayerWishlistJson(playerId);
	}

	public static string GetWantedByJson(ItemDrop.ItemData item)
	{
		Bind();
		if (getWantedByJson == null)
		{
			return "[]";
		}
		return getWantedByJson(item);
	}

	public static bool IsRollingAvailable()
	{
		Bind();
		if (isRollingAvailable != null)
		{
			return isRollingAvailable();
		}
		return false;
	}

	public static bool StartRoll(ItemDrop drop, string playerIdsJson, string optionsJson, out string rollId, out string error)
	{
		Bind();
		rollId = "";
		error = "notInstalled";
		if (startRoll == null)
		{
			return false;
		}
		string rollId2 = "";
		string error2 = "";
		bool result = startRoll(drop, playerIdsJson, optionsJson, ref rollId2, ref error2);
		rollId = rollId2;
		error = error2;
		return result;
	}

	public static bool StartRollForItem(ItemDrop.ItemData item, Vector3 position, string playerIdsJson, string optionsJson, out string rollId, out string error)
	{
		Bind();
		rollId = "";
		error = "notInstalled";
		if (startRollForItem == null)
		{
			return false;
		}
		string rollId2 = "";
		string error2 = "";
		bool result = startRollForItem(item, position, playerIdsJson, optionsJson, ref rollId2, ref error2);
		rollId = rollId2;
		error = error2;
		return result;
	}

	public static string GetRollStateJson(ItemDrop drop)
	{
		Bind();
		if (getRollStateJson == null)
		{
			return "{\"phase\":\"free\"}";
		}
		return getRollStateJson(drop);
	}

	public static bool IsDropLocked(ItemDrop drop)
	{
		Bind();
		if (isDropLocked != null)
		{
			return isDropLocked(drop);
		}
		return false;
	}

	public static bool CanPlayerPickUp(ItemDrop drop, long playerId)
	{
		Bind();
		if (canPlayerPickUp != null)
		{
			return canPlayerPickUp(drop, playerId);
		}
		return true;
	}

	public static bool SubmitRollVote(string rollId, int choice)
	{
		Bind();
		if (submitRollVote != null)
		{
			return submitRollVote(rollId, choice);
		}
		return false;
	}

	public static void AddRollListener(Action<string> listener)
	{
		Bind();
		addRollListener?.Invoke(listener);
	}

	public static void RemoveRollListener(Action<string> listener)
	{
		Bind();
		removeRollListener?.Invoke(listener);
	}

	public static string GetPlayerIdsNearJson(Vector3 point, float radius)
	{
		Bind();
		if (getPlayerIdsNearJson == null)
		{
			return "[]";
		}
		return getPlayerIdsNearJson(point, radius);
	}

	public static string GetDamagerPlayerIdsJson(Character character)
	{
		Bind();
		if (getDamagerPlayerIdsJson == null)
		{
			return "[]";
		}
		return getDamagerPlayerIdsJson(character);
	}

	public static string PlayerIdsToJson(IEnumerable<long> playerIds)
	{
		return "[" + string.Join(",", playerIds.Select((long id) => "\"" + id.ToString(CultureInfo.InvariantCulture) + "\"").ToArray()) + "]";
	}

	private static void Bind()
	{
		if (!bound)
		{
			bound = true;
			apiType = Type.GetType("ItemFavoriteFramework.API, ItemFavoriteFramework", throwOnError: false);
			if (!(apiType == null))
			{
				getApiVersion = Get<Func<int>>("GetApiVersion");
				getPluginVersion = Get<Func<string>>("GetPluginVersion");
				hasEndpoint = Get<Func<string, bool>>("HasEndpoint");
				isReady = Get<Func<bool>>("IsReady");
				isItemFavorited = Get<Func<ItemDrop.ItemData, bool>>("IsItemFavorited");
				isItemTrashFlagged = Get<Func<ItemDrop.ItemData, bool>>("IsItemTrashFlagged");
				isSlotFavorited = Get<Func<int, int, bool>>("IsSlotFavorited");
				isItemInFavoritedSlot = Get<Func<ItemDrop.ItemData, bool>>("IsItemInFavoritedSlot");
				isProtected = Get<Func<ItemDrop.ItemData, bool>>("IsProtected");
				getMarks = Get<Func<ItemDrop.ItemData, int>>("GetMarks");
				getFavoritedItems = Get<Func<Inventory, List<ItemDrop.ItemData>>>("GetFavoritedItems");
				getTrashFlaggedItems = Get<Func<Inventory, List<ItemDrop.ItemData>>>("GetTrashFlaggedItems");
				getProtectedItems = Get<Func<Inventory, List<ItemDrop.ItemData>>>("GetProtectedItems");
				getFavoritedSlots = Get<Func<List<Vector2i>>>("GetFavoritedSlots");
				setItemFavorited = Get<Func<ItemDrop.ItemData, bool, bool>>("SetItemFavorited");
				setItemTrashFlagged = Get<Func<ItemDrop.ItemData, bool, bool>>("SetItemTrashFlagged");
				setSlotFavorited = Get<Func<int, int, bool, bool>>("SetSlotFavorited");
				addChangedListener = Get<Action<Action>>("AddChangedListener");
				removeChangedListener = Get<Action<Action>>("RemoveChangedListener");
				getFavoriteIcon = Get<Func<Sprite>>("GetFavoriteIcon");
				getTrashIcon = Get<Func<Sprite>>("GetTrashIcon");
				getFavoriteColor = Get<Func<Color>>("GetFavoriteColor");
				getFavoritedSlotColor = Get<Func<Color>>("GetFavoritedSlotColor");
				getTrashColor = Get<Func<Color>>("GetTrashColor");
				registerMarkType = Get<Func<string, string, Color, Sprite, string, bool>>("RegisterMarkType");
				isMarkTypeRegistered = Get<Func<string, bool>>("IsMarkTypeRegistered");
				hasCustomMark = Get<Func<ItemDrop.ItemData, string, bool>>("HasCustomMark");
				getCustomMarks = Get<Func<ItemDrop.ItemData, List<string>>>("GetCustomMarks");
				setCustomMark = Get<Func<ItemDrop.ItemData, string, bool, bool>>("SetCustomMark");
				addMarkListener = Get<Action<Action<ItemDrop.ItemData, string, bool>>>("AddMarkListener");
				removeMarkListener = Get<Action<Action<ItemDrop.ItemData, string, bool>>>("RemoveMarkListener");
				addItemClickHandler = Get<Action<Func<Inventory, ItemDrop.ItemData, int, bool>>>("AddItemClickHandler");
				removeItemClickHandler = Get<Action<Func<Inventory, ItemDrop.ItemData, int, bool>>>("RemoveItemClickHandler");
				isItemWishlisted = Get<Func<ItemDrop.ItemData, bool>>("IsItemWishlisted");
				getWishlistJson = Get<Func<string>>("GetWishlistJson");
				addWishlistEntry = Get<Func<string, string, bool>>("AddWishlistEntry");
				addWishlistEntryFromItem = Get<Func<ItemDrop.ItemData, bool>>("AddWishlistEntryFromItem");
				removeWishlistEntries = Get<Func<string, int>>("RemoveWishlistEntries");
				addWishlistChangedListener = Get<Action<Action>>("AddWishlistChangedListener");
				removeWishlistChangedListener = Get<Action<Action>>("RemoveWishlistChangedListener");
				openWishlistEditor = Get<Action>("OpenWishlistEditor");
				registerWishlistProvider = Get<Func<string, Func<string, string>, Func<ItemDrop.ItemData, string, bool>, Func<string, string>, Func<ItemDrop.ItemData, string>, bool>>("RegisterWishlistProvider");
				unregisterWishlistProvider = Get<Func<string, bool>>("UnregisterWishlistProvider");
				getWishlistIcon = Get<Func<Sprite>>("GetWishlistIcon");
				getWishlistColor = Get<Func<Color>>("GetWishlistColor");
				addItemNameProvider = Get<Action<Func<ItemDrop.ItemData, string>>>("AddItemNameProvider");
				removeItemNameProvider = Get<Action<Func<ItemDrop.ItemData, string>>>("RemoveItemNameProvider");
				getServerFeaturesJson = Get<Func<string>>("GetServerFeaturesJson");
				getConnectedPlayersJson = Get<Func<string>>("GetConnectedPlayersJson");
				getPlayerWishlistJson = Get<Func<long, string>>("GetPlayerWishlistJson");
				getWantedByJson = Get<Func<ItemDrop.ItemData, string>>("GetWantedByJson");
				isRollingAvailable = Get<Func<bool>>("IsRollingAvailable");
				startRoll = Get<StartRollFn>("StartRoll");
				startRollForItem = Get<StartRollForItemFn>("StartRollForItem");
				getRollStateJson = Get<Func<ItemDrop, string>>("GetRollStateJson");
				isDropLocked = Get<Func<ItemDrop, bool>>("IsDropLocked");
				canPlayerPickUp = Get<Func<ItemDrop, long, bool>>("CanPlayerPickUp");
				submitRollVote = Get<Func<string, int, bool>>("SubmitRollVote");
				addRollListener = Get<Action<Action<string>>>("AddRollListener");
				removeRollListener = Get<Action<Action<string>>>("RemoveRollListener");
				getPlayerIdsNearJson = Get<Func<Vector3, float, string>>("GetPlayerIdsNearJson");
				getDamagerPlayerIdsJson = Get<Func<Character, string>>("GetDamagerPlayerIdsJson");
			}
		}
	}

	private static TDelegate Get<TDelegate>(string name) where TDelegate : class
	{
		MethodInfo method = typeof(TDelegate).GetMethod("Invoke");
		Type[] types = (from p in method.GetParameters()
			select p.ParameterType).ToArray();
		MethodInfo method2 = apiType.GetMethod(name, BindingFlags.Static | BindingFlags.Public, null, types, null);
		if (method2 == null || method2.ReturnType != method.ReturnType)
		{
			return null;
		}
		return Delegate.CreateDelegate(typeof(TDelegate), method2, throwOnBindFailure: false) as TDelegate;
	}
}
