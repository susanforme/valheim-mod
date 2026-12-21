using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AllInOne;
using AllInOne.MultiUser;
using AllInOne.Storage;
using Prefab = UnityEngine.GameObject;
using Item = ItemDrop.ItemData;

static class SelectionChecks
{
	internal static void Run(Action<bool, string> check)
	{
		string ticket = 42L.ToString("X16") + Guid.NewGuid().ToString("N");
		check(ChestResult.ValidTicket(ticket, 42) && !ChestResult.ValidTicket(ticket, 43) &&
			!ChestResult.ValidTicket(ticket.Substring(1), 42) && !ChestResult.ValidTicket(ticket[..47] + "!", 42),
			"An unrecoverable transfer could block every warehouse action after reconnect.");
		var held = new Item { m_stack = 12 };
		var refreshed = held.Clone();
		check(ChestOrder.DragAmount(refreshed, held, 12) == 12, "Reload invalidated an unchanged drag.");
		refreshed.m_stack = 5;
		check(ChestOrder.DragAmount(refreshed, held, 12) == 5 && ChestOrder.DragAmount(refreshed, held, 2) == 2,
			"Concurrent withdrawal lost the remaining stack or changed the split.");
		refreshed.m_stack = 30;
		check(ChestOrder.DragAmount(refreshed, held, 12) == 12, "Another deposit enlarged the drag.");
		refreshed.m_variant++;
		check(ChestOrder.DragAmount(refreshed, held, 2) == 0 && ChestOrder.DragAmount(null, held, 2) == 0,
			"Drag followed a replacement or missing item.");
		refreshed = held.Clone();
		refreshed.m_customData = new() { ["other"] = "1" };
		check(ChestOrder.DragAmount(refreshed, held, 1) == 0, "Drag followed different custom data.");
		foreach (var reason in Enum.GetValues<NetworkProtocol.ChestFailure>())
		{
			var reply = new ZPackage();
			ChestResult.Write(reply, false, reason);
			check(ChestResult.Read(reply) == (false, reason), "Lost the rejection reason.");
		}
		var old = new ZPackage();
		old.Write(false);
		check(ChestResult.Read(old) == (false, NetworkProtocol.ChestFailure.Changed), "Legacy failure became a grant.");
		var success = new ZPackage();
		ChestResult.Write(success, true, default);
		check(success.Size() == 1 && ChestResult.Read(success).Success, "Changed positive receipt format.");
		Console.WriteLine("Shared drag revalidation and chest reply compatibility passed.");
		var record = new ZDO();
		var live = new Container { m_nview = new(record) };
		record.Set(SaveKeys.ChestReceipts, "ticket1ticket2ticket3");
		live.m_lastRevision = record.DataRevision;
		ChestResult.Forget(record, live, "ticket1");
		check(live.m_lastRevision == record.DataRevision && record.GetString(SaveKeys.ChestReceipts) == "ticket2ticket3",
			"A receipt-only revision forced the owner to reload or erased another receipt.");
		++record.DataRevision;
		ChestResult.Forget(record, live, "ticket2");
		check(live.m_lastRevision != record.DataRevision, "Receipt cleanup marked a stale inventory current.");
		record.Owner = false;
		ChestResult.Forget(record, live, "ticket3");
		check(record.GetString(SaveKeys.ChestReceipts) == "ticket3", "A former owner erased a receipt.");
		Console.WriteLine("Receipt revisions preserve current inventory, stale detection and owner checks.");
		var firstBox = new Container(2);
		var otherBox = new Container();
		var occupied = new Container();
		var emptyBox = new Container();
		var spare = new Item { m_stack = 1, m_shared = new() { m_maxStackSize = 1, Equipable = true } };
		var ammo = new Item { m_stack = 12, m_shared = new() { Equipable = true } };
		var supply = new Item { m_stack = 1, m_shared = new() { m_maxStackSize = 1 } };
		check(!WarehouseDeposit.CanBulkStore(spare) && !WarehouseDeposit.CanBulkStore(ammo) &&
			!WarehouseDeposit.CanBulkStore(new Item { m_equipped = true }) &&
			!WarehouseDeposit.CanBulkStore(new Item { m_shared = new() { m_questItem = true } }) &&
			WarehouseDeposit.CanBulkStore(supply), "Warehouse bulk deposit confused gear with non-stackable supplies.");
		check(WarehouseDeposit.Plan([emptyBox], spare, 1).Single() == (emptyBox, 1),
			"Manual dragging of spare equipment was blocked.");
		var chosen = new ChestOrder { Kind = ActionKind.Put, Warehouse = true, Parts = [
			new() { Kind = ActionKind.Put, Warehouse = true, PlayerSlot = new(1, 1), Slot = new(0, 0),
				Destination = new(0, 0), Offer = spare, Amount = 1 },
			new() { Kind = ActionKind.Put, Warehouse = true, PlayerSlot = new(2, 1), Slot = new(1, 0),
				Destination = new(1, 0), Offer = supply, Amount = 1 }
		] };
		var chosenBox = new Inventory("chosen", null, 2, 1);
		check(chosen.ValidWarehouse() && chosen.Apply(chosenBox) &&
			chosenBox.GetItemAt(0, 0).IsEquipable() && !chosenBox.GetItemAt(1, 0).IsEquipable(),
			"Explicit mixed selection did not preserve gear and supplies.");
		spare.m_equipped = true;
		check(!chosen.ValidWarehouse(), "Selection bypassed worn gear protection.");
		Console.WriteLine("Warehouse bulk equipment protection, manual drag and mixed selection passed.");
		Item dropped = new() { m_stack = 23 };
		firstBox.GetInventory().m_inventory.Add(new Item { m_stack = 48 });
		otherBox.GetInventory().m_inventory.Add(new Item { m_stack = 46 });
		occupied.GetInventory().m_inventory.Add(new Item { m_stack = 7, m_variant = 1 });
		var boxes = new[] { occupied, firstBox, otherBox };
		var small = WarehouseDeposit.Plan(boxes, dropped, 5);
		check(small.SequenceEqual(new[] { (firstBox, 2), (otherBox, 3) }),
			"A split drop used an empty cell before a partial stack in another box.");
		var full = WarehouseDeposit.Plan(boxes, dropped, 23);
		check(full.SequenceEqual(new[] { (firstBox, 19), (otherBox, 4) }),
			"Overflow must use the first available cell without a second receipt for that box.");
		check(WarehouseDeposit.Plan([occupied, otherBox], dropped, 23).Single() == (otherBox, 4) &&
			WarehouseDeposit.Plan([occupied], dropped, 23).Count == 0 &&
			WarehouseDeposit.Plan([occupied, emptyBox], dropped, 23).Single() == (emptyBox, 23) &&
			WarehouseDeposit.Plan(boxes, dropped, 24).Count == 0, "Full, unrelated or stale stacks were used.");
		foreach (var part in full)
		{
			var transfer = new ChestOrder { Kind = ActionKind.Put, Warehouse = true, Slot = ChestOrder.Any,
				Destination = ChestOrder.Any, PlayerSlot = new(1, 1), Amount = part.Amount,
				Offer = ChestOrder.Portion(dropped, part.Amount) };
			check(transfer.ValidWarehouse() && transfer.Apply(part.Box.GetInventory()) && transfer.ReturnItem == null,
				"Planned deposit swapped or failed owner validation.");
		}
		check(firstBox.GetInventory().GetItemAt(0, 0).m_stack == 50 &&
			firstBox.GetInventory().GetItemAt(1, 0).m_stack == 17 &&
			otherBox.GetInventory().GetItemAt(0, 0).m_stack == 50 &&
			occupied.GetInventory().GetItemAt(0, 0).m_stack == 7, "Deposit changed item totals.");
		Console.WriteLine("Warehouse deposits, cross-box merges, overflow, partial capacity and no swaps passed.");
		const string seedBag = "$OH_Seedbag";
		var seeds = new Item { m_stack = 1, m_dropPrefab = new Prefab { name = "CarrotSeeds" } };
		var stone = new Item { m_stack = 1, m_dropPrefab = new Prefab { name = "Stone" } };
		var barrel = new Inventory(seedBag, null, 1, 1);
		check(ChestOrder.Capacity(barrel, stone, ChestOrder.Any) > 0, "Absent food barrel plugin restricted a chest.");
		FoodBarrelRules.Shutdown();
		var plugin = new BepInEx.Bootstrap.Chainloader.Plugin();
		BepInEx.Bootstrap.Chainloader.PluginInfos["gravebear.odinsfoodbarrels"] = plugin;
		FoodBarrelRules.Initialize();
		int columns = 1, rows = 1;
		FoodBarrelRules.ApplySize("OH_Meat_Freezer", ref columns, ref rows);
		check(columns == 5 && rows == 10, "Warehouse used prefab dimensions for a resized food barrel.");
		OdinsFoodBarrels.ContainerSizeMan.Rows.Value = 3;
		FoodBarrelRules.ApplySize("OH_Meat_Freezer", ref columns, ref rows);
		check(rows == 3, "Warehouse retained stale food barrel dimensions.");
		check(ChestOrder.Capacity(barrel, stone, ChestOrder.Any) == 0 &&
			ChestOrder.Insert(barrel, seeds, new(0, 0)), "Food barrel allowlist not applied to deposits.");
		var swap = new ChestOrder { Kind = ActionKind.Put, Slot = new(0, 0), Offer = stone, Expected = seeds, Amount = 1 };
		check(!swap.AllowsOffers(seedBag) && !swap.Apply(barrel) && barrel.GetItemAt(0, 0).m_dropPrefab == seeds.m_dropPrefab,
			"An incompatible swap replaced the contents of a food barrel.");
		var multi = new ChestOrder { Kind = ActionKind.Put, Parts = [new() { Offer = seeds }, swap] };
		check(!multi.AllowsOffers(seedBag) && multi.AllowsOffers("chest"), "Batch barrel restrictions leaked or skipped an item.");
		var ordinary = new Container();
		var plan = WarehouseDeposit.Plan([new Container { m_name = seedBag }, ordinary], stone, 1);
		check(plan.Count == 1 && plan[0].Box == ordinary, "Warehouse selected a restricted barrel ahead of a valid chest.");
		plugin.Config.Seeds.Value = " Stone, ,Stone ";
		check(OdinsFoodBarrels.RestrictContainers.Allowed.SetEquals(["Stone"]),
			"Server configuration did not update the native food barrel allowlist.");
		check(swap.AllowsOffers(seedBag) && swap.Apply(barrel), "Snapshot retained an outdated barrel list.");
		plugin.Config.Seeds.Value = "CarrotSeeds";
		var withdraw = new ChestOrder { Kind = ActionKind.Take, Slot = new(0, 0), Expected = stone, Amount = 1 };
		check(!swap.AllowsOffers(seedBag) && withdraw.AllowsOffers(seedBag) && withdraw.Apply(barrel) &&
			barrel.m_inventory.Count == 0, "Restored rules prevented withdrawal of old stock.");
		FoodBarrelRules.Shutdown();
		plugin.Config.Seeds.Value = "Stone";
		check(OdinsFoodBarrels.RestrictContainers.Allowed.SetEquals(["CarrotSeeds"]), "Stale barrel event handler.");
		Console.WriteLine("Food barrel allowlist sync, batch, swap, old stock and inventory selection checks passed.");
		var target = new Inventory("bag", null, 3, 2);
		target.m_inventory.Add(new Item { m_gridPos = new(1, 1), m_stack = 47 });
		var slots = new DropSlots(target, new(2, 1), false, (pos, _) => pos.y == 0 || pos.x == 0);
		var incoming = new Item { m_stack = 12 };
		check(slots.Reserve(incoming, out var slot, out int amount) && slot == new Vector2i(2, 1) && amount == 12,
			"First stack missed the drop target.");
		check(slots.Reserve(incoming, out slot, out amount) && slot == new Vector2i(1, 1) && amount == 3,
			"Partial stack overflowed or a protected slot was used.");
		check(!slots.Reserve(incoming, out _, out _), "Two pending transfers reserved the same slot.");
		var rearrange = new DropSlots(target, new(1, 1), true);
		check(rearrange.Reserve(incoming, out slot, out _) && slot == new Vector2i(2, 1),
			"Rearranging a selection must not overwrite an occupant.");
		check(rearrange.Reserve(incoming, out slot, out _) && slot == new Vector2i(0, 0),
			"Drop did not wrap to the beginning of the grid.");
		var chest = new Inventory("single", null, 1, 1);
		var put = new ChestOrder { Kind = ActionKind.Put, Amount = 1, Offer = new Item { m_stack = 1 },
			Warehouse = true, Slot = new(0, 0), Destination = new(0, 0), PlayerSlot = new(1, 1) };
		check(put.ValidWarehouse() && put.Apply(chest) && !put.Apply(chest), "Single drop into an empty slot or stale drop failed.");
		put.Slot = put.Destination = ChestOrder.Any;
		check(put.ValidWarehouse() && put.Apply(chest) && chest.GetItemAt(0, 0).m_stack == 2,
			"Dropping onto the target name did not merge into the full grid.");
		var take = new ChestOrder { Kind = ActionKind.Take, Amount = 1, Expected = chest.GetItemAt(0, 0).Clone(),
			Warehouse = true, Slot = new(0, 0), Destination = new(1, 1), PlayerSlot = new(1, 1) };
		check(take.ValidWarehouse() && take.Apply(chest) && take.ReturnItem.m_stack == 1 &&
			chest.GetItemAt(0, 0).m_stack == 1 && !take.Apply(chest), "Partial drag out changed the total.");
		take.Nearby = true;
		take.Expected = chest.GetItemAt(0, 0).Clone();
		check(take.ValidWarehouse(), "Exact refill rejected.");
		take.Offer = put.Offer;
		check(!take.ValidWarehouse(), "Refill cannot swap a bag item.");
		take.Offer = null;
		take.PlayerSlot = take.Destination = ChestOrder.Any;
		check(!take.ValidWarehouse(), "Refill requires an exact bag cell.");
		Console.WriteLine("Single warehouse drops, full grid merge, split withdrawal and refill validation passed.");
		foreach (bool marked in new[] { false, true })
		{
			var zdo = new ZDO { DataRevision = 3 };
			var container = new Container { m_nview = new(zdo), m_lastRevision = 2 };
			var box = container.GetInventory();
			var stack = new Item { m_gridPos = new(0, 0), m_stack = 9, m_cheated = marked };
			box.m_inventory.Add(stack);
			var drag = new ChestOrder { Kind = ActionKind.Take, Amount = 4, Expected = stack.Clone(),
				Warehouse = true, Slot = stack.m_gridPos, Destination = new(2, 1), PlayerSlot = new(2, 1) };
			for (int hop = 0; hop < 2; ++hop)
			{
				var request = new ZPackage();
				drag.Write(request);
				drag = ChestOrder.Read(request);
				check(drag.ValidWarehouse() && ChestOrder.Equal(stack, drag.Expected),
					"Warehouse withdrawal changed the item flag in transit.");
			}
			var snapshot = ChestOrder.Copy(box);
			var saved = snapshot.m_inventory[0];
			saved.m_cheated = false;
			saved.m_durability -= 0.009f;
			saved.m_shared = new() { m_maxStackSize = 9 };
			var ownerCopy = ChestOrder.OwnerCopy(snapshot, container, zdo);
			var current = ownerCopy.m_inventory[0];
			check(current.m_cheated == marked && current.m_durability == stack.m_durability &&
				drag.Apply(ownerCopy) && current.m_stack == 5 && stack.m_stack == 9, "Reload changed the owner's stack.");
			var deposit = new ChestOrder { Kind = ActionKind.Put, Warehouse = true, Nearby = true,
				Slot = ChestOrder.Any, Destination = ChestOrder.Any, PlayerSlot = new(1, 1), Amount = 1,
				Offer = ChestOrder.Portion(stack, 1) };
			var projected = ChestOrder.OwnerCopy(snapshot, container, zdo);
			check(deposit.ValidWarehouse() && !deposit.Apply(snapshot) && deposit.Apply(projected) &&
				projected.m_inventory[0].m_stack == 10, "A metadata revision broke a full-grid deposit.");
			drag.Nearby = true;
			drag.Expected = projected.m_inventory[0].Clone();
			check(drag.ValidWarehouse() && drag.Apply(projected) && projected.m_inventory[0].m_stack == 6 && stack.m_stack == 9,
				"Refill after deposit failed or modified live items before commit.");
			drag.Expected = stack.Clone();
			zdo.Owner = false;
			check(ChestOrder.OwnerCopy(snapshot, container, zdo) == null, "Former owner supplied a live inventory.");
			zdo.Owner = true;
			saved.m_stack--;
			check(ChestOrder.OwnerCopy(snapshot, container, zdo) == null && ChestOrder.OwnerCopy(null, container, zdo) == null,
				"Missing data or changed stack accepted.");
			snapshot.m_inventory.Clear();
			check(ChestOrder.OwnerCopy(snapshot, container, zdo) == null, "An empty record replaced a non-empty live box.");
			stack.m_cheated = !marked;
			check(!drag.Apply(box) && stack.m_stack == 9, "Withdrawal accepted a replacement with a different flag.");
			stack.m_cheated = marked;
			check(drag.Apply(box) && stack.m_stack == 5 && drag.ReturnItem.m_stack == 4 &&
				drag.ReturnItem.m_cheated == marked && !drag.Apply(box), "Withdrawal lost the flag or applied twice.");
		}
		Console.WriteLine("Warehouse withdrawal preserved item flags across server and owner reads.");
		var truncated = new ZPackage();
		truncated.Write(true);
		try { ChestOrder.ReadItem(truncated); throw new Exception("Incomplete item accepted."); }
		catch (EndOfStreamException) { check(!ChestOrder.ReadingTransfer(truncated), "Transfer scope leaked."); }
		var source = new Inventory("chest", null, 8, 4);
		var parts = new List<ChestOrder>();
		for (int i = 0; i < 32; i++)
		{
			var position = new Vector2i(i % 8, i / 8);
			var item = new Item { m_gridPos = position, m_stack = i + 1 };
			source.m_inventory.Add(item);
			parts.Add(new ChestOrder { Kind = ActionKind.Take, Amount = i + 1, Expected = item.Clone(),
				Warehouse = true, Slot = position, Destination = new(position.x, position.y + 1),
				PlayerSlot = new(position.x, position.y + 1) });
		}
		var order = new ChestOrder { Kind = ActionKind.Take, Parts = parts.ToArray(), Warehouse = true };
		check(order.ValidWarehouse(), "Valid warehouse selection rejected.");
		var packet = new ZPackage();
		order.Write(packet);
		var restored = ChestOrder.Read(packet);
		var copy = ChestOrder.Copy(source);
		check(restored.Apply(copy) && copy.m_inventory.Count == 0 &&
			restored.Parts.Sum(part => part.ReturnItem.m_stack) == 528, "Round-trip lost stack contents.");
		check(!restored.Apply(copy), "Duplicate withdrawal succeeded.");
		copy = ChestOrder.Copy(source);
		copy.m_inventory[31].m_stack--;
		check(!restored.Apply(copy) && source.m_inventory.Sum(item => item.m_stack) == 528,
			"Stale last slot was accepted or affected the live source.");
		var last = parts.Last();
		last.Slot = parts[0].Slot;
		check(!order.ValidSelection(), "Repeated physical slot accepted.");
		last.Slot = new(7, 3);
		last.PlayerSlot = last.Destination = parts[0].PlayerSlot;
		check(!order.ValidSelection(), "Overlapping bag reservations accepted.");
		last.PlayerSlot = last.Destination = new(7, 4);
		last.Offer = new Item { m_stack = 1 };
		check(!order.ValidSelection(), "Swap disguised as a batch withdrawal.");
		last.Offer = null;
		foreach (var part in parts)
		{
			part.Kind = ActionKind.Put;
			part.Destination = part.Slot;
			part.Offer = part.Expected;
			part.Expected = null;
		}
		order.Kind = ActionKind.Put;
		copy = new Inventory("target", null, 8, 4);
		check(order.ValidSelection() && order.Apply(copy) && !order.Apply(copy) &&
			copy.m_inventory.Sum(item => item.m_stack) == 528, "Repeated deposit changed total.");
		var first = parts[0];
		first.Expected = copy.GetItemAt(0, 0).Clone();
		first.Expected.m_variant++;
		check(!order.ValidSelection(), "Unrelated items would swap.");
		first.Expected = null;
		packet = new ZPackage();
		first.Write(packet);
		check(ChestOrder.Read(packet) is { Parts: null, Warehouse: true }, "Single-stack receipt no longer loads.");
		Console.WriteLine("Batch order encoding, legacy receipts, stale contents, disjoint slots and item totals passed.");
	}
}

// Stand-ins for the game types used by ChestOrder. This checks the order
// format and snapshot operations, not Valheim networking or item serialization.
readonly record struct Vector2i(int x, int y);
partial class ZDO
{
	public uint DataRevision;
	public bool Owner = true;
	private string receipts = "";
	public bool IsOwner() => Owner;
	public string GetString(string key) => key == SaveKeys.ChestReceipts ? receipts : throw new ArgumentException();
	public void Set(string key, string value)
	{
		if (value == GetString(key)) return;
		receipts = value;
		++DataRevision;
	}
}
class ZNetView(ZDO record)
{
	public bool IsValid() => record != null;
	public ZDO GetZDO() => record;
	public static implicit operator bool(ZNetView view) => view != null;
}
class Container(int width = 1)
{
	public uint m_lastRevision;
	public bool m_loading { get; set; }
	public ZNetView m_nview;
	private readonly Inventory inventory = new("warehouse", null, width, 1);
	public Inventory GetInventory() => inventory;
	public string m_name = "chest";
	public static implicit operator bool(Container c) => c != null;
}
static class DrawerRules { public static bool Accepts(Container box, Item item) => true; }
partial class Inventory(string name, object background, int width, int height)
{
	public readonly List<Item> m_inventory = new();
	public readonly object Background = background;
	public string GetName() => name;
	public int GetWidth() => width;
	public int GetHeight() => height;
	public List<Item> GetAllItems() => m_inventory;
	public Item GetItemAt(int x, int y) => m_inventory.Find(item => item.m_gridPos == new Vector2i(x, y));
	public bool TopFirst(Item item) => true;
	public Vector2i FindEmptySlot(bool top)
	{
		for (int i = 0; i < width * height; ++i)
			if (GetItemAt(i % width, i / width) == null) return new(i % width, i / width);
		return ChestOrder.Any;
	}
}
namespace UnityEngine { partial class GameObject
{
	public string name = "item";
	public static readonly Prefab Instance = new();
	public static implicit operator bool(Prefab p) => p != null;
	public bool TryGetComponent(out ItemDrop drop) { drop = new(); return true; }
} }
namespace BepInEx.Bootstrap
{
	static class Chainloader
	{
		internal class Plugin
		{
			internal Plugin Instance => this;
			internal readonly Configuration.ConfigFile Config = new();
		}
		internal static readonly Dictionary<string, Plugin> PluginInfos = new();
	}
}
namespace BepInEx.Configuration
{
	class ConfigEntry<T>
	{
		private T value;
		public T Value { get => value; set { this.value = value; SettingChanged?.Invoke(this, EventArgs.Empty); } }
		public event EventHandler SettingChanged;
	}
	class ConfigFile
	{
		internal readonly ConfigEntry<string> Seeds = new() { Value = "CarrotSeeds,TurnipSeeds" };
		internal bool TryGetEntry(string section, string key, out ConfigEntry<string> entry)
		{
			entry = Seeds;
			return section == "OdinsSeedBag" && key == "Allowed Items";
		}
	}
}
namespace OdinsFoodBarrels
{
	using BepInEx.Configuration;
	static class ContainerSizeMan
	{
		internal static readonly ConfigEntry<int> Rows = new() { Value = 10 };
		private static readonly Dictionary<string, (ConfigEntry<int>, ConfigEntry<int>)> _sizedContainers =
			new() { ["OH_Meat_Freezer"] = (new() { Value = 5 }, Rows) };
	}
	static class RestrictContainers
	{
		internal static HashSet<string> Allowed = ["CarrotSeeds", "TurnipSeeds"];
		public static bool IsRestrictedContainer(string name, out HashSet<string> allowed)
		{
			allowed = Allowed;
			return name == "$OH_Seedbag";
		}
	}
}
partial class ObjectDB
{
	public static ObjectDB instance = new();
	public Prefab GetItemPrefab(int id) => Prefab.Instance;
}
static class Version { public enum Item { ChunksNCheats = 109, NewCheats = 110 } }
namespace AllInOne.InventoryFeatures
{
	static class InventorySerialization { internal static int CurrentVersion => (int)Version.Item.NewCheats; }
}
class ItemDrop
{
	public static implicit operator bool(ItemDrop drop) => drop != null;
	public readonly Item m_itemData = new();
	internal class ItemData
	{
		internal enum ItemType { Consumable }
		internal class Shared
		{
			public int m_maxStackSize = 50, m_maxQuality = 1;
			public string m_name = "DeerHide";
			public bool Equipable;
			public bool m_questItem { get; set; }
			public ItemType m_itemType => ItemType.Consumable;
			public int[] m_icons => [0, 1];
		}
		public Shared m_shared = new();
		public bool IsEquipable() => m_shared.Equipable;
		public int m_stack, m_variant, m_quality = 1;
		public int m_worldLevel => 0;
		public long m_crafterID => 0;
		public string m_crafterName => "";
		public bool m_equipped, m_cheated;
		public bool m_pickedUp => true;
		public float m_durability = 1;
		public Dictionary<string, string> m_customData = new();
		public Prefab m_dropPrefab = Prefab.Instance;
		public Vector2i m_gridPos;
		public Item Clone() => (Item)MemberwiseClone();
		public bool IsSameType(Item item) => item.m_dropPrefab == m_dropPrefab;
		public void Save(ZPackage p) { p.Write(m_stack); p.Write(m_cheated); }
		public static (int, Item) Load(ZPackage p, Version.Item version)
		{
			// Valheim 1.0.32 consumes the flag byte for 109 but only restores it for 110.
			var item = new Item { m_stack = p.ReadInt() };
			item.m_cheated = p.ReadBool() && version >= Version.Item.NewCheats;
			if (!ChestOrder.ReadingTransfer(p)) item.m_cheated = false;
			return (1, item);
		}
	}
}
partial class ZPackage
{
	private readonly MemoryStream bytes = new();
	private int read;
	public int Size() => (int)bytes.Length;
	public int GetPos() => read;
	private BinaryWriter Writer => new(bytes);
	private BinaryReader Reader { get { bytes.Position = read; return new(bytes); } }
	public void Write(bool value) => Writer.Write(value);
	public void Write(byte value) => Writer.Write(value);
	public void Write(int value) => Writer.Write(value);
	public void Write(float value) => Writer.Write(value);
	public void Write(Vector2i value) { Write(value.x); Write(value.y); }
	public byte ReadByte() { var value = Reader.ReadByte(); read++; return value; }
	public bool ReadBool() => ReadByte() != 0;
	public int ReadInt() { var value = Reader.ReadInt32(); read += 4; return value; }
	public float ReadSingle() { var value = Reader.ReadSingle(); read += 4; return value; }
	public Vector2i ReadVector2i() => new(ReadInt(), ReadInt());
}
