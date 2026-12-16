using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HypnoCode;
using ImmersiveTrader.Quests;
using UnityEngine;

namespace ImmersiveTrader;

internal static class OrderStash
{
	private enum Kind
	{
		Task,
		Cargo,
		Sea,
		Quest
	}

	private sealed class Kept
	{
		internal string Tag = "";

		internal string Token = "";

		internal string Prefab = "";

		internal string CrafterName = "";

		internal Kind Kind;

		internal int Stack = 1;

		internal int Quality = 1;

		internal int Variant;

		internal int WorldLevel;

		internal int X = -1;

		internal int Y = -1;

		internal float Durability;

		internal long CrafterId;

		internal bool PickedUp;

		internal Dictionary<string, string> Data = new Dictionary<string, string>();

		internal bool Contract => Kind == Kind.Task;

		internal string Word
		{
			get
			{
				if (Kind != Kind.Task)
				{
					if (Kind != Kind.Cargo)
					{
						if (Kind != Kind.Sea)
						{
							return "Quest item";
						}
						return "Contract cargo";
					}
					return "Shipment";
				}
				return "Task scroll";
			}
		}
	}

	private sealed class Bag
	{
		internal ItemDrop.ItemData Item;

		internal Inventory Rows;

		internal string Key = "";
	}

	private const string StashKey = "IT_order_stash";

	private const string ItemTagKey = "ImmersiveTrader.OrderWorld";

	private const string SeaKey = "it_sea";

	private const string QuestStamp = "it_qs";

	private const string QuestPrefix = "q-";

	private const int Version = 2;

	private static readonly KeyValuePair<string, string>[] BagMods = new KeyValuePair<string, string>[2]
	{
		new KeyValuePair<string, string>("AdvancedBackpacks.Backpacks", "adv_bp"),
		new KeyValuePair<string, string>("ChildrenOfTheAncientHeart.CoahBackpacks", "coah_bp")
	};

	private static readonly Dictionary<string, MethodInfo?> BagPairOf = new Dictionary<string, MethodInfo>();

	private static ZNet? _shownFor;

	private static int _shownTasks = -1;

	private static int _shownCargo = -1;

	private static int _shownSea = -1;

	private static int _shownQuest = -1;

	private static string HereQ
	{
		get
		{
			try
			{
				if (ZNet.instance != null && ZNet.World != null)
				{
					return "q-" + QuestProgress.Tag;
				}
			}
			catch (Exception)
			{
			}
			return string.Empty;
		}
	}

	private static List<Bag> Bags(Inventory inventory)
	{
		List<Bag> list = new List<Bag>();
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			if (allItem?.m_customData == null)
			{
				continue;
			}
			KeyValuePair<string, string>[] bagMods = BagMods;
			for (int i = 0; i < bagMods.Length; i++)
			{
				KeyValuePair<string, string> keyValuePair = bagMods[i];
				if (!allItem.m_customData.TryGetValue(keyValuePair.Value, out var value) || string.IsNullOrEmpty(value))
				{
					continue;
				}
				try
				{
					if (!BagPairOf.TryGetValue(keyValuePair.Key, out MethodInfo value2))
					{
						Type type = null;
						Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
						for (int j = 0; j < assemblies.Length; j++)
						{
							type = assemblies[j].GetType(keyValuePair.Key, throwOnError: false);
							if (type != null)
							{
								break;
							}
						}
						value2 = type?.GetMethod("PairOf", BindingFlags.Static | BindingFlags.NonPublic);
						BagPairOf[keyValuePair.Key] = value2;
					}
					object obj = value2?.Invoke(null, new object[1] { allItem });
					if (obj?.GetType().GetField("Rows")?.GetValue(obj) is Inventory inventory2 && inventory2.GetAllItems().Count > 0)
					{
						list.Add(new Bag
						{
							Item = allItem,
							Rows = inventory2,
							Key = keyValuePair.Value
						});
					}
				}
				catch (Exception ex)
				{
					LogLimit.Warn(Plugin.Log, "stash.bag", "A backpack's rows could not be looked into (" + ex.Message + ").");
				}
			}
		}
		return list;
	}

	private static List<KeyValuePair<ItemDrop.ItemData, Bag?>> Carried(Inventory inventory)
	{
		List<KeyValuePair<ItemDrop.ItemData, Bag>> list = (from i in inventory.GetAllItems()
			select new KeyValuePair<ItemDrop.ItemData, Bag>(i, null)).ToList();
		foreach (Bag item in Bags(inventory))
		{
			foreach (ItemDrop.ItemData allItem in item.Rows.GetAllItems())
			{
				list.Add(new KeyValuePair<ItemDrop.ItemData, Bag>(allItem, item));
			}
		}
		return list;
	}

	private static void TakeOut(Player player, Inventory inventory, ItemDrop.ItemData item, Bag? bag)
	{
		if (bag == null)
		{
			if (item.m_equipped)
			{
				player.UnequipItem(item, triggerEquipEffects: false);
			}
			inventory.RemoveItem(item);
		}
		else
		{
			bag.Rows.RemoveItem(item);
			ZPackage zPackage = new ZPackage();
			bag.Rows.Save(zPackage);
			bag.Item.m_customData[bag.Key] = zPackage.GetBase64();
		}
	}

	internal static string ItemTag(ItemDrop.ItemData item)
	{
		if (item?.m_customData == null || !item.m_customData.TryGetValue("ImmersiveTrader.OrderWorld", out var value))
		{
			return string.Empty;
		}
		return value;
	}

	internal static void StampNew(ItemDrop.ItemData item)
	{
		string current = WorldTag.Current;
		if (item != null && WorldTag.IsTag(current))
		{
			item.m_customData["ImmersiveTrader.OrderWorld"] = current;
		}
	}

	internal static bool OldRulesApply(ItemDrop.ItemData item)
	{
		return OrderWorld.Carried(ItemTag(item), WorldTag.Current, listed: false, listKnown: true) == OrderWorld.Fate.Dead;
	}

	private static bool Classify(ItemDrop.ItemData item, Player player, out Kind kind, out string token)
	{
		kind = Kind.Task;
		token = string.Empty;
		if (item?.m_customData == null)
		{
			return false;
		}
		bool flag = ContractMetadata.TryRead(item, out string _, out string traderId, out int _);
		bool flag2 = !flag && InventoryTreasureService.TryGetTreasureId(item, out traderId);
		if (flag | flag2)
		{
			string text = ((!ItemOwnership.IsContractOwner(item, player)) ? string.Empty : ((flag ? ContractMetadata.GetAuthorityToken(item) : TreasureMetadata.GetAuthorityToken(item)) ?? string.Empty));
			if (text.Length > 0 || WorldTag.IsTag(ItemTag(item)))
			{
				kind = ((!flag) ? Kind.Cargo : Kind.Task);
				token = text;
				return true;
			}
		}
		if (item.m_customData.TryGetValue("it_sea", out var value) && !string.IsNullOrEmpty(value))
		{
			kind = Kind.Sea;
			token = value;
			return true;
		}
		if (item.m_customData.ContainsKey("it_qs"))
		{
			kind = Kind.Quest;
			return true;
		}
		return false;
	}

	private static string WorldOf(ItemDrop.ItemData item, Player player, Kind kind, string token, string hereQ)
	{
		if (kind == Kind.Task || kind == Kind.Cargo)
		{
			return ItemTag(item);
		}
		if (item.m_customData.TryGetValue("it_w", out var value) && !string.IsNullOrEmpty(value))
		{
			return "q-" + value;
		}
		if (hereQ.Length == 0)
		{
			return string.Empty;
		}
		if (kind == Kind.Sea)
		{
			string text = SeaContracts.WorldOf(player, token);
			if (!string.IsNullOrEmpty(text))
			{
				return "q-" + text;
			}
			return string.Empty;
		}
		return "q-" + QuestItemPurge.WorldOf(player, (item.m_dropPrefab != null) ? item.m_dropPrefab.name : string.Empty);
	}

	internal static bool SeaCargoOfAnotherWorld(Player player, ItemDrop.ItemData item)
	{
		string hereQ = HereQ;
		if (player == null || hereQ.Length == 0 || item?.m_customData == null || !item.m_customData.TryGetValue("it_sea", out var value) || string.IsNullOrEmpty(value))
		{
			return false;
		}
		string text = WorldOf(item, player, Kind.Sea, value, hereQ);
		if (text.Length > 0)
		{
			return text != hereQ;
		}
		return false;
	}

	private static List<Kept> Load(Player player)
	{
		List<Kept> list = new List<Kept>();
		if (!player.m_customData.TryGetValue("IT_order_stash", out var value) || string.IsNullOrEmpty(value))
		{
			return list;
		}
		try
		{
			ZPackage zPackage = new ZPackage(value);
			int num = zPackage.ReadInt();
			if (num != 1 && num != 2)
			{
				LogLimit.Warn(Plugin.Log, "stash.version", $"Orders kept with the character are of version {num}, this build reads {2}: left as they are.");
				return list;
			}
			int num2 = zPackage.ReadInt();
			for (int i = 0; i < num2; i++)
			{
				Kept kept = new Kept
				{
					Tag = zPackage.ReadString(),
					Token = zPackage.ReadString()
				};
				kept.Kind = ((!zPackage.ReadBool()) ? Kind.Cargo : Kind.Task);
				kept.Prefab = zPackage.ReadString();
				kept.Stack = zPackage.ReadInt();
				kept.Durability = zPackage.ReadSingle();
				kept.Quality = zPackage.ReadInt();
				kept.Variant = zPackage.ReadInt();
				kept.CrafterId = zPackage.ReadLong();
				kept.CrafterName = zPackage.ReadString();
				kept.WorldLevel = zPackage.ReadInt();
				kept.PickedUp = zPackage.ReadBool();
				int num3 = zPackage.ReadInt();
				for (int j = 0; j < num3; j++)
				{
					string key = zPackage.ReadString();
					kept.Data[key] = zPackage.ReadString();
				}
				if (num >= 2)
				{
					kept.Kind = (Kind)zPackage.ReadInt();
					kept.X = zPackage.ReadInt();
					kept.Y = zPackage.ReadInt();
				}
				list.Add(kept);
			}
			return list;
		}
		catch (Exception ex)
		{
			LogLimit.Warn(Plugin.Log, "stash.read", "Orders kept with the character could not be read (" + ex.Message + "): left as they are.");
			return new List<Kept>();
		}
	}

	private static bool Readable(Player player)
	{
		if (!player.m_customData.TryGetValue("IT_order_stash", out var value) || string.IsNullOrEmpty(value))
		{
			return true;
		}
		try
		{
			int num = new ZPackage(value).ReadInt();
			return num == 1 || num == 2;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static void Save(Player player, List<Kept> list)
	{
		if (list.Count == 0)
		{
			player.m_customData.Remove("IT_order_stash");
			return;
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write(2);
		zPackage.Write(list.Count);
		foreach (Kept item in list)
		{
			zPackage.Write(item.Tag);
			zPackage.Write(item.Token);
			zPackage.Write(item.Contract);
			zPackage.Write(item.Prefab);
			zPackage.Write(item.Stack);
			zPackage.Write(item.Durability);
			zPackage.Write(item.Quality);
			zPackage.Write(item.Variant);
			zPackage.Write(item.CrafterId);
			zPackage.Write(item.CrafterName);
			zPackage.Write(item.WorldLevel);
			zPackage.Write(item.PickedUp);
			zPackage.Write(item.Data.Count);
			foreach (KeyValuePair<string, string> datum in item.Data)
			{
				zPackage.Write(datum.Key);
				zPackage.Write(datum.Value);
			}
			zPackage.Write((int)item.Kind);
			zPackage.Write(item.X);
			zPackage.Write(item.Y);
		}
		player.m_customData["IT_order_stash"] = zPackage.GetBase64();
	}

	private static Kept From(ItemDrop.ItemData item, string tag, string token, Kind kind, bool inBag = false)
	{
		return new Kept
		{
			Tag = tag,
			Token = token,
			Kind = kind,
			Prefab = ((item.m_dropPrefab != null) ? item.m_dropPrefab.name.Replace("(Clone)", string.Empty) : string.Empty),
			Stack = item.m_stack,
			Durability = item.m_durability,
			Quality = item.m_quality,
			Variant = item.m_variant,
			CrafterId = item.m_crafterID,
			CrafterName = (item.m_crafterName ?? string.Empty),
			WorldLevel = item.m_worldLevel,
			PickedUp = item.m_pickedUp,
			X = (inBag ? (-1) : item.m_gridPos.x),
			Y = (inBag ? (-1) : item.m_gridPos.y),
			Data = new Dictionary<string, string>(item.m_customData)
		};
	}

	private static ItemDrop.ItemData? Make(Kept k)
	{
		GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(k.Prefab) : null);
		ItemDrop itemDrop = ((gameObject != null) ? gameObject.GetComponent<ItemDrop>() : null);
		if (itemDrop == null)
		{
			return null;
		}
		ItemDrop.ItemData itemData = itemDrop.m_itemData.Clone();
		itemData.m_dropPrefab = gameObject;
		itemData.m_stack = k.Stack;
		itemData.m_durability = k.Durability;
		itemData.m_quality = k.Quality;
		itemData.m_variant = k.Variant;
		itemData.m_crafterID = k.CrafterId;
		itemData.m_crafterName = k.CrafterName;
		itemData.m_worldLevel = k.WorldLevel;
		itemData.m_pickedUp = k.PickedUp;
		itemData.m_customData = new Dictionary<string, string>(k.Data);
		return itemData;
	}

	private static bool Place(Inventory inventory, ItemDrop.ItemData item, Kept k)
	{
		if (k.X >= 0 && k.Y >= 0 && k.X < inventory.GetWidth() && k.Y < inventory.GetHeight() && inventory.GetItemAt(k.X, k.Y) == null)
		{
			return inventory.AddItem(item, new Vector2i(k.X, k.Y));
		}
		if (inventory.CanAddItem(item, item.m_stack))
		{
			return inventory.AddItem(item);
		}
		return false;
	}

	internal static IEnumerable<string> WaitingContractTokens(Player? player)
	{
		if (player == null)
		{
			return Array.Empty<string>();
		}
		string here = WorldTag.Current;
		if (!WorldTag.IsTag(here) || !player.m_customData.ContainsKey("IT_order_stash"))
		{
			return Array.Empty<string>();
		}
		return (from k in Load(player)
			where k.Contract && k.Tag == here && !string.IsNullOrEmpty(k.Token)
			select k.Token).ToArray();
	}

	internal static List<string> Describe(Player player)
	{
		return (from k in Load(player)
			select string.Format("{0} {1} world={2} token={3} slot={4},{5}", (k.Kind == Kind.Task) ? "task" : ((k.Kind == Kind.Cargo) ? "shipment" : ((k.Kind == Kind.Sea) ? "contract cargo" : "quest item")), k.Prefab, k.Tag, k.Token, k.X, k.Y)).ToList();
	}

	internal static void Leave(Player player)
	{
		if (!Readable(player))
		{
			return;
		}
		string current = WorldTag.Current;
		string hereQ = HereQ;
		Inventory inventory = player.GetInventory();
		List<Kept> list = Load(player);
		List<KeyValuePair<ItemDrop.ItemData, Bag>> list2 = new List<KeyValuePair<ItemDrop.ItemData, Bag>>();
		foreach (KeyValuePair<ItemDrop.ItemData, Bag> item in Carried(inventory))
		{
			ItemDrop.ItemData key = item.Key;
			if (!Classify(key, player, out Kind kind, out string token))
			{
				continue;
			}
			string text = WorldOf(key, player, kind, token, hereQ);
			if (kind == Kind.Task || kind == Kind.Cargo)
			{
				if (!WorldTag.IsTag(text))
				{
					if (token.Length == 0 || !WorldTag.IsTag(current) || !OrderBook.Fresh || !OrderBook.TryGet(token, out MultiplayerIssuedLedger.Order _))
					{
						continue;
					}
					text = current;
					key.m_customData["ImmersiveTrader.OrderWorld"] = text;
				}
			}
			else
			{
				if (text.Length == 0)
				{
					continue;
				}
				key.m_customData["it_w"] = text.Substring("q-".Length);
			}
			list.Add(From(key, text, token, kind, item.Value != null));
			list2.Add(item);
		}
		if (list2.Count == 0)
		{
			return;
		}
		Save(player, list);
		foreach (KeyValuePair<ItemDrop.ItemData, Bag> item2 in list2)
		{
			TakeOut(player, inventory, item2.Key, item2.Value);
		}
		Plugin.Log.LogInfo($"Leaving the world: {list2.Count} item(s) of this world (task scrolls, shipments, contract cargo, quest items) suspended with the character.");
	}

	internal static void Enter(Player player)
	{
		ContractExpiry.Soon();
		OrderBook.AskSoon();
		Pass(player, entering: true);
	}

	internal static void Tick(Player player)
	{
		Pass(player, entering: false);
	}

	private static void Pass(Player player, bool entering)
	{
		if (!Readable(player))
		{
			return;
		}
		bool fresh = OrderBook.Fresh;
		string current = WorldTag.Current;
		string hereQ = HereQ;
		Inventory inventory = player.GetInventory();
		List<Kept> list = Load(player);
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		int num5 = 0;
		MultiplayerIssuedLedger.Order order;
		foreach (KeyValuePair<ItemDrop.ItemData, Bag> item in Carried(inventory))
		{
			ItemDrop.ItemData key = item.Key;
			if (!Classify(key, player, out Kind kind, out string token))
			{
				continue;
			}
			string text = WorldOf(key, player, kind, token, hereQ);
			if (kind == Kind.Task || kind == Kind.Cargo)
			{
				if (((token.Length > 0) & fresh) && OrderBook.TryGet(token, out order))
				{
					if (WorldTag.IsTag(current) && text != current)
					{
						key.m_customData["ImmersiveTrader.OrderWorld"] = current;
					}
					continue;
				}
				if (!WorldTag.IsTag(text) || (WorldTag.IsTag(current) ? (text == current) : (!entering)))
				{
					continue;
				}
			}
			else
			{
				if (hereQ.Length == 0 || text.Length == 0)
				{
					continue;
				}
				if (text == hereQ)
				{
					if (!key.m_customData.ContainsKey("it_w"))
					{
						key.m_customData["it_w"] = text.Substring("q-".Length);
					}
					continue;
				}
			}
			Kept kept = From(key, text, token, kind, item.Value != null);
			list.Add(kept);
			Save(player, list);
			TakeOut(player, inventory, key, item.Value);
			Plugin.Log.LogInfo(kept.Word + " of another world (" + text + ") put away with the character; this world is " + ((kind == Kind.Task || kind == Kind.Cargo) ? current : hereQ) + ".");
		}
		Kept[] array = list.ToArray();
		foreach (Kept kept2 in array)
		{
			switch (kept2.Kind switch
			{
				Kind.Sea => (hereQ.Length != 0) ? (SeaContracts.Holds(player, kept2.Token) ? OrderWorld.Waiting.Return : ((kept2.Tag == hereQ) ? OrderWorld.Waiting.Gone : OrderWorld.Waiting.Stay)) : OrderWorld.Waiting.Stay,
				Kind.Quest => (hereQ.Length > 0 && kept2.Tag == hereQ) ? OrderWorld.Waiting.Return : OrderWorld.Waiting.Stay,
				_ => (kept2.Token.Length != 0) ? OrderWorld.Stashed(kept2.Tag, current, fresh && OrderBook.TryGet(kept2.Token, out order), fresh) : ((WorldTag.IsTag(current) && kept2.Tag == current) ? OrderWorld.Waiting.Return : OrderWorld.Waiting.Stay),
			})
			{
			case OrderWorld.Waiting.Gone:
				list.Remove(kept2);
				Save(player, list);
				if (kept2.Kind == Kind.Task)
				{
					player.Message(MessageHud.MessageType.Center, Tr.T("A task scroll that waited for you here is no longer valid (it ran out or was cancelled)."));
				}
				else if (kept2.Kind == Kind.Cargo)
				{
					player.Message(MessageHud.MessageType.Center, Tr.T("A shipment that waited for you here is no longer valid (it ran out, or was cancelled or cleared)."));
				}
				Plugin.Log.LogInfo(kept2.Word + " " + kept2.Prefab + " kept with the character: its world no longer has it, removed.");
				continue;
			case OrderWorld.Waiting.Stay:
				continue;
			}
			ItemDrop.ItemData itemData = Make(kept2);
			if (itemData == null)
			{
				LogLimit.Warn(Plugin.Log, "stash.prefab", "An item kept with the character cannot be returned: " + kept2.Prefab + " is not in this game. It stays kept.");
				continue;
			}
			if (!Place(inventory, itemData, kept2))
			{
				if (kept2.Kind == Kind.Task)
				{
					num2++;
				}
				else if (kept2.Kind == Kind.Cargo)
				{
					num3++;
				}
				else if (kept2.Kind == Kind.Sea)
				{
					num4++;
				}
				else
				{
					num5++;
				}
				continue;
			}
			list.Remove(kept2);
			Save(player, list);
			if (kept2.Kind == Kind.Task)
			{
				num++;
			}
			Plugin.Log.LogInfo(kept2.Word + " " + kept2.Prefab + " returned to the backpack (its world: " + kept2.Tag + ").");
		}
		if (num > 0)
		{
			MultiplayerNetwork.RequestContractProgress(player);
		}
		if (entering)
		{
			return;
		}
		if (_shownFor != ZNet.instance)
		{
			_shownFor = ZNet.instance;
			_shownTasks = -1;
			_shownCargo = -1;
			_shownSea = -1;
			_shownQuest = -1;
		}
		if (num2 != _shownTasks || num3 != _shownCargo || num4 != _shownSea || num5 != _shownQuest)
		{
			_shownTasks = num2;
			_shownCargo = num3;
			_shownSea = num4;
			_shownQuest = num5;
			List<string> list2 = new List<string>();
			if (num2 > 0)
			{
				list2.Add(Tr.F("Task scrolls waiting: {0}. Free {0} slots.", num2));
			}
			if (num3 > 0)
			{
				list2.Add(Tr.F("Shipments waiting: {0}. Free {0} slots.", num3));
			}
			if (num4 > 0)
			{
				list2.Add(Tr.F("Contract cargo waiting: {0}. Free {0} slots.", num4));
			}
			if (num5 > 0)
			{
				list2.Add(Tr.F("Quest items waiting: {0}. Free {0} slots.", num5));
			}
			if (list2.Count > 0)
			{
				player.Message(MessageHud.MessageType.Center, string.Join("\n", list2));
			}
		}
	}
}
