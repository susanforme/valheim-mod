using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DreadRifts.Core;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace DreadRifts.Runtime;

internal sealed class NativeWarehouse
{
	[HarmonyPatch(typeof(Container), "Awake")]
	private static class AwakePatch
	{
		private static bool Prefix(Container __instance)
		{
			return !Proxy(__instance);
		}
	}

	[HarmonyPatch(typeof(Container), "IsOwner")]
	private static class OwnerPatch
	{
		private static bool Prefix(Container __instance, ref bool __result)
		{
			if (!Proxy(__instance))
			{
				return true;
			}
			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(Container), "SetInUse")]
	private static class InUsePatch
	{
		private static bool Prefix(Container __instance)
		{
			return !Proxy(__instance);
		}
	}

	[HarmonyPatch(typeof(Container), "CheckAccess")]
	private static class AccessPatch
	{
		private static bool Prefix(Container __instance, ref bool __result)
		{
			if (!Proxy(__instance))
			{
				return true;
			}
			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnSelectedItem")]
	private static class SelectPatch
	{
		private static bool Prefix(InventoryGui __instance, InventoryGrid __0, ItemDrop.ItemData __1, Vector2i __2, InventoryGrid.Modifier __3)
		{
			NativeWarehouse active = NativeWarehouse.active;
			if (active == null || !active.CurrentOpen)
			{
				return true;
			}
			Inventory inventory = DragInventory.GetValue(__instance) as Inventory;
			ItemDrop.ItemData itemData = Drag.GetValue(__instance) as ItemDrop.ItemData;
			Inventory inventory2 = __0.GetInventory();
			if (!active.hasSnapshot && inventory2 == active.inventory)
			{
				active.Say("⟦dr_text_232⟧");
				return false;
			}
			if (itemData != null && (inventory == active.inventory || inventory2 == active.inventory))
			{
				if (active.Move(inventory, inventory2, itemData, (int)DragAmount.GetValue(__instance), __2))
				{
					SetupDrag.Invoke(__instance, new object[3] { null, null, 1 });
				}
				return false;
			}
			if (__1 == null)
			{
				return true;
			}
			if (__3 == InventoryGrid.Modifier.Move)
			{
				active.Move(inventory2, (inventory2 == active.inventory) ? Player.m_localPlayer.GetInventory() : active.inventory, __1, __1.m_stack, null);
				return false;
			}
			if (inventory2 == active.inventory && __3 == InventoryGrid.Modifier.Drop)
			{
				active.Say("⟦dr_text_233⟧");
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnRightClickItem")]
	private static class RightPatch
	{
		private static bool Prefix(InventoryGrid __0, ItemDrop.ItemData __1)
		{
			if (active == null || __0.GetInventory() != active.inventory)
			{
				return true;
			}
			if (__1 != null)
			{
				active.Move(active.inventory, Player.m_localPlayer.GetInventory(), __1, __1.m_stack, null);
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "DropItem")]
	private static class DropPatch
	{
		private static bool Prefix(Inventory __0, ref bool __result)
		{
			if (active == null || __0 != active.inventory)
			{
				return true;
			}
			active.Say("⟦dr_text_233⟧");
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(InventoryGrid), "DropItem")]
	private static class GridDropPatch
	{
		private static bool Prefix(InventoryGrid __instance, Inventory __0, ItemDrop.ItemData __1, int __2, Vector2i __3, ref bool __result)
		{
			if (active == null || (__0 != active.inventory && __instance.GetInventory() != active.inventory))
			{
				return true;
			}
			__result = active.Move(__0, __instance.GetInventory(), __1, __2, __3);
			return false;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnTakeAll")]
	private static class TakePatch
	{
		private static bool Prefix()
		{
			if (active == null || !active.CurrentOpen)
			{
				return true;
			}
			active.TakeAll();
			return false;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnStackAll")]
	private static class StackPatch
	{
		private static bool Prefix()
		{
			if (active == null || !active.CurrentOpen)
			{
				return true;
			}
			active.StackAll();
			return false;
		}
	}

	[HarmonyPatch(typeof(Container), "TakeAll")]
	private static class ContainerTakePatch
	{
		private static bool Prefix(Container __instance, ref bool __result)
		{
			if (!Proxy(__instance))
			{
				return true;
			}
			active?.TakeAll();
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Container), "StackAll")]
	private static class ContainerStackPatch
	{
		private static bool Prefix(Container __instance)
		{
			if (!Proxy(__instance))
			{
				return true;
			}
			active?.StackAll();
			return false;
		}
	}

	private static NativeWarehouse active;
	private readonly RiftClient client;
	private readonly bool rewards;
	private readonly string runId;
	private readonly string worldId;
	private Container container;
	private Inventory inventory;
	private string request = "";
	private int page;
	private int total;
	private int visiblePage;
	private bool decoding;
	private GameObject paging;
	private Text pageLabel;
	private Button previousPage;
	private Button nextPage;
	private string listingRevision;
	private string cachedStamp = "";
	private float nextPoll;
	private float sentAt;
	private bool loading;
	private bool dirty;
	private bool closed;
	private bool hasSnapshot;
	private string contents = "";
	private readonly List<BankRow> received = new List<BankRow>();
	private readonly Dictionary<ItemDrop.ItemData, BankRow> rows = new Dictionary<ItemDrop.ItemData, BankRow>();
	private readonly Dictionary<string, ItemDrop.ItemData> decoded = new Dictionary<string, ItemDrop.ItemData>();
	private readonly Queue<BankRow> decodeQueue = new Queue<BankRow>();
	private readonly List<KeyValuePair<ItemDrop.ItemData, BankRow>> prepared = new List<KeyValuePair<ItemDrop.ItemData, BankRow>>();
	private readonly Queue<BankRow> takeQueue = new Queue<BankRow>();
	private string bulkMode = "";
	private string bulkRequest = "";
	private int bulkPage;
	private int bulkTotal;
	private float bulkSentAt;
	private bool bulkPageChanged;
	private bool bulkNeedsPage;
	private readonly HashSet<string> bulkVisited = new HashSet<string>();
	private readonly Dictionary<string, BankRow> bulkStackTargets = new Dictionary<string, BankRow>();
	private readonly HashSet<string> previewed = new HashSet<string>();
	private static readonly FieldInfo Current = AccessTools.Field(typeof(InventoryGui), "m_currentContainer");
	private static readonly FieldInfo Drag = AccessTools.Field(typeof(InventoryGui), "m_dragItem");
	private static readonly FieldInfo DragInventory = AccessTools.Field(typeof(InventoryGui), "m_dragInventory");
	private static readonly FieldInfo DragAmount = AccessTools.Field(typeof(InventoryGui), "m_dragAmount");
	private static readonly MethodInfo SetupDrag = AccessTools.Method(typeof(InventoryGui), "SetupDragItem");
	private static readonly MethodInfo CloseContainer = AccessTools.Method(typeof(InventoryGui), "CloseContainer");
	private bool Dragging
	{
		get
		{
			if ((bool)InventoryGui.instance)
			{
				if (Drag.GetValue(InventoryGui.instance) == null)
				{
					return AccessTools.Field(typeof(InventoryGui), "m_splitItem").GetValue(InventoryGui.instance) != null;
				}
				return true;
			}
			return false;
		}
	}

	private bool CurrentOpen
	{
		get
		{
			if ((bool)InventoryGui.instance)
			{
				return Current.GetValue(InventoryGui.instance) as Container == container;
			}
			return false;
		}
	}

	internal NativeWarehouse(RiftClient client, bool rewards)
	{
		this.client = client;
		this.rewards = rewards;
		runId = client.Run.Id;
		worldId = client.WorldId;
	}

	internal void Open()
	{
		active?.Close();
		active = this;
		GameObject gameObject = new GameObject("DreadRifts native warehouse");
		gameObject.transform.position = Player.m_localPlayer.transform.position;
		gameObject.AddComponent<WarehouseContainerMarker>();
		container = gameObject.AddComponent<Container>();
		container.enabled = false;
		inventory = new Inventory(rewards ? "⟦dr_text_225⟧" : "⟦dr_text_226⟧", Player.m_localPlayer.GetInventory().GetBkg(), 8, 6);
		AccessTools.Field(typeof(Container), "m_inventory").SetValue(container, inventory);
		AccessTools.Field(typeof(Container), "m_name").SetValue(container, inventory.GetName());
		AccessTools.Method(typeof(InventoryGui), "Show", new Type[2]
		{
			typeof(Container),
			typeof(int)
		}).Invoke(InventoryGui.instance, new object[2] { container, 1 });
		CreatePaging();
		dirty = true;
		Refresh();
	}

	private void CreatePaging()
	{
		paging = new GameObject("DreadRifts warehouse pages", typeof(RectTransform));
		paging.transform.SetParent(InventoryGui.instance.m_container, worldPositionStays: false);
		RectTransform rectTransform = (RectTransform)paging.transform;
		Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0.5f, 0f));
		rectTransform.anchorMin = anchorMin;
		rectTransform.anchoredPosition = new Vector2(0f, -62f);
		rectTransform.sizeDelta = new Vector2(300f, 34f);
		Vector2 vector2 = Vector2.one * 0.5f;
		previousPage = GUIManager.Instance.CreateButton("◀", rectTransform, vector2, vector2, new Vector2(-115f, 0f), 50f, 32f).GetComponent<Button>();
		nextPage = GUIManager.Instance.CreateButton("▶", rectTransform, vector2, vector2, new Vector2(115f, 0f), 50f, 32f).GetComponent<Button>();
		pageLabel = GUIManager.Instance.CreateText("", rectTransform, vector2, vector2, Vector2.zero, GUIManager.Instance.AveriaSerifBold, 18, Color.white, outline: true, Color.black, 170f, 32f, addContentSizeFitter: false).GetComponent<Text>();
		pageLabel.alignment = TextAnchor.MiddleCenter;
		pageLabel.raycastTarget = false;
		previousPage.onClick.AddListener(() =>
		{
			ChangePage(-1);
		});
		nextPage.onClick.AddListener(() =>
		{
			ChangePage(1);
		});
	}

	private void UpdatePaging()
	{
		if ((bool)paging)
		{
			int num = Math.Max(1, (total + 48 - 1) / 48);
			pageLabel.text = visiblePage + 1 + " / " + num;
			bool flag = hasSnapshot && !loading && !client.TransferBusy && !Dragging && bulkMode.Length == 0;
			previousPage.interactable = flag && visiblePage > 0;
			nextPage.interactable = flag && visiblePage + 1 < num;
		}
	}

	private void ChangePage(int direction)
	{
		if (!loading && !client.TransferBusy && !Dragging && bulkMode.Length <= 0)
		{
			page = Math.Max(0, Math.Min(visiblePage + direction, Math.Max(0, (total - 1) / 48)));
			if (page != visiblePage)
			{
				hasSnapshot = false;
				contents = "";
				Refresh();
			}
		}
	}

	internal void Refresh()
	{
		dirty = true;
		cachedStamp = "";
	}

	private void StartRefresh()
	{
		loading = true;
		decoding = false;
		dirty = false;
		received.Clear();
		prepared.Clear();
		decodeQueue.Clear();
		RequestPage();
	}

	private void RequestPage()
	{
		request = Guid.NewGuid().ToString("N");
		sentAt = Time.unscaledTime;
		client.RequestChestPage(request, page, rewards, cachedStamp);
	}

	internal void Receive(RiftReply reply)
	{
		if (closed || reply.Run?.Id != runId || reply.WorldId != worldId)
		{
			return;
		}
		if (bulkRequest.Length > 0 && reply.Id == bulkRequest)
		{
			bulkRequest = "";
			bulkTotal = reply.TotalRows;
			bulkPage = reply.Page;
			foreach (BankRow row in reply.Rows)
			{
				if (!row.Reserved && bulkVisited.Add(row.Id))
				{
					takeQueue.Enqueue(row);
				}
			}
			bulkPageChanged = false;
			if (takeQueue.Count == 0)
			{
				AdvanceBulkPage();
			}
		}
		else
		{
			if (reply.Id != request)
			{
				return;
			}
			request = "";
			if (reply.BankUnchanged && hasSnapshot)
			{
				loading = false;
				nextPoll = Time.unscaledTime + 2f;
				return;
			}
			listingRevision = reply.BankStamp;
			total = reply.TotalRows;
			page = (visiblePage = reply.Page);
			received.AddRange(reply.Rows);
			string text = string.Join("|", received.Select((BankRow r) => r.Id + ":" + r.Item.Fingerprint + ":" + r.Reserved));
			if (text == contents && rows.Count == received.Count)
			{
				cachedStamp = listingRevision;
				loading = false;
				hasSnapshot = true;
				nextPoll = Time.unscaledTime + 2f;
				return;
			}
			contents = text;
			foreach (BankRow item in from r in received
				group r by r.Id into g
				select g.Last())
			{
				decodeQueue.Enqueue(item);
			}
			decoding = true;
		}
	}

	internal void Error(RiftReply reply)
	{
		if (!closed)
		{
			Say(reply.Error);
			takeQueue.Clear();
			bulkMode = (bulkRequest = "");
			bulkVisited.Clear();
			bulkStackTargets.Clear();
			if (reply.Id == request)
			{
				request = "";
				loading = false;
				dirty = false;
				nextPoll = Time.unscaledTime + 3f;
			}
		}
	}

	internal void ApplyTransfer(RiftReply reply)
	{
		if (closed || reply.Transfer.Kind >= TransferKind.Ballista || reply.Transfer.Kind == TransferKind.PersonalReward != rewards)
		{
			return;
		}
		if (reply.Transfer.Phase != TransferPhase.Prepared)
		{
			previewed.Remove(reply.Transfer.Id);
		}
		loading = false;
		request = "";
		decodeQueue.Clear();
		prepared.Clear();
		received.Clear();
		HashSet<string> changed = new HashSet<string>(reply.RemovedRows.Concat(reply.Rows.Select((BankRow x) => x.Id)));
		Dictionary<string, Vector2i> dictionary = new Dictionary<string, Vector2i>();
		KeyValuePair<ItemDrop.ItemData, BankRow>[] array = rows.Where((KeyValuePair<ItemDrop.ItemData, BankRow> x) => changed.Contains(x.Value.Id)).ToArray();
		for (int num = 0; num < array.Length; num++)
		{
			KeyValuePair<ItemDrop.ItemData, BankRow> keyValuePair = array[num];
			dictionary[keyValuePair.Value.Id] = keyValuePair.Key.m_gridPos;
			decoded.Remove(keyValuePair.Value.Id + ":" + keyValuePair.Value.Item.Fingerprint);
			inventory.GetAllItems().Remove(keyValuePair.Key);
			rows.Remove(keyValuePair.Key);
		}
		foreach (BankRow row in reply.Rows)
		{
			if (!dictionary.ContainsKey(row.Id) && (bulkMode.Length > 0 || rows.Count >= 48))
			{
				dirty = true;
				continue;
			}
			ItemDrop.ItemData itemData = DecodeRow(row);
			if (!dictionary.TryGetValue(row.Id, out var value))
			{
				int num2;
				for (num2 = 0; inventory.GetItemAt(num2 % 8, num2 / 8) != null; num2++)
				{
				}
				value = new Vector2i(num2 % 8, num2 / 8);
			}
			if (value.y >= 6)
			{
				dirty = true;
				continue;
			}
			inventory.SetHeight(6);
			itemData.m_gridPos = value;
			inventory.GetAllItems().Add(itemData);
			rows[itemData] = row;
			if (!itemData.m_customData.ContainsKey("dreadrifts.unavailable"))
			{
				decoded[row.Id + ":" + row.Item.Fingerprint] = itemData;
			}
		}
		cachedStamp = "";
		contents = "";
		dirty = true;
		hasSnapshot = true;
		nextPoll = Time.unscaledTime + 2f;
		NativeItems.NotifyChanged(inventory);
	}

	internal void PreviewTransfer(Transfer transfer)
	{
		if (closed || transfer.Kind >= TransferKind.Ballista || transfer.Kind == TransferKind.PersonalReward != rewards || !previewed.Add(transfer.Id))
		{
			return;
		}
		RiftReply riftReply = new RiftReply
		{
			Transfer = transfer
		};
		if (transfer.Kind == TransferKind.Deposit)
		{
			riftReply.Rows.Add(new BankRow
			{
				Id = transfer.EntryId,
				Item = transfer.Item,
				Name = transfer.Item.DisplayName,
				Prefab = transfer.Item.Prefab,
				Quantity = transfer.Item.Quantity,
				Reserved = true
			});
		}
		else
		{
			KeyValuePair<ItemDrop.ItemData, BankRow> keyValuePair = rows.FirstOrDefault((KeyValuePair<ItemDrop.ItemData, BankRow> x) => x.Value.Id == transfer.EntryId);
			if (keyValuePair.Key == null)
			{
				return;
			}
			int num = keyValuePair.Value.Quantity - transfer.Item.Quantity;
			if (num <= 0)
			{
				riftReply.RemovedRows.Add(transfer.EntryId);
			}
			else
			{
				riftReply.Rows.Add(new BankRow
				{
					Id = transfer.EntryId,
					Item = NativeItems.EncodeAmount(keyValuePair.Key, num),
					Name = keyValuePair.Value.Name,
					Prefab = keyValuePair.Value.Prefab,
					Quantity = num,
					Reserved = true,
					RewardId = keyValuePair.Value.RewardId
				});
			}
		}
		ApplyTransfer(riftReply);
	}

	private ItemDrop.ItemData DecodeRow(BankRow row)
	{
		try
		{
			return NativeItems.Decode(row.Item);
		}
		catch (Exception ex)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab("Stone");
			ItemDrop.ItemData itemData = itemPrefab.GetComponent<ItemDrop>().m_itemData.Clone();
			itemData.m_dropPrefab = itemPrefab;
			itemData.m_customData["dreadrifts.unavailable"] = ex.Message;
			itemData.m_shared = (ItemDrop.ItemData.SharedData)AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(itemData.m_shared, null);
			itemData.m_shared.m_name = row.Name + "⟦dr_text_227⟧";
			itemData.m_shared.m_description = ex.Message;
			return itemData;
		}
	}

	private void Say(string message)
	{
		client.Notice = message;
		if ((bool)Player.m_localPlayer)
		{
			RiftLocalization.Message(Player.m_localPlayer, MessageHud.MessageType.Center, message);
		}
	}

	internal void Tick()
	{
		if (closed)
		{
			return;
		}
		if (!Player.m_localPlayer || Player.m_localPlayer.IsDead() || client.Run?.Id != runId || client.WorldId != worldId || !client.BetweenLevels || !CurrentOpen)
		{
			Close();
			return;
		}
		UpdatePaging();
		if (loading)
		{
			if (request.Length > 0)
			{
				if (Time.unscaledTime - sentAt > 5f)
				{
					sentAt = Time.unscaledTime;
					client.RequestChestPage(request, page, rewards, cachedStamp);
				}
				return;
			}
			if (!decoding)
			{
				RequestPage();
				return;
			}
			int num = 0;
			while (decodeQueue.Count > 0)
			{
				BankRow bankRow = decodeQueue.Peek();
				if (!decoded.TryGetValue(bankRow.Id + ":" + bankRow.Item.Fingerprint, out var value))
				{
					if (num >= 8)
					{
						break;
					}
					num++;
					value = DecodeRow(bankRow);
				}
				decodeQueue.Dequeue();
				prepared.Add(new KeyValuePair<ItemDrop.ItemData, BankRow>(value, bankRow));
			}
			if (decodeQueue.Count > 0 || client.TransferBusy || Dragging)
			{
				return;
			}
			rows.Clear();
			decoded.Clear();
			inventory.GetAllItems().Clear();
			inventory.SetHeight(6);
			for (int i = 0; i < prepared.Count; i++)
			{
				KeyValuePair<ItemDrop.ItemData, BankRow> keyValuePair = prepared[i];
				keyValuePair.Key.m_gridPos = new Vector2i(i % 8, i / 8);
				inventory.GetAllItems().Add(keyValuePair.Key);
				rows[keyValuePair.Key] = keyValuePair.Value;
				if (!keyValuePair.Key.m_customData.ContainsKey("dreadrifts.unavailable"))
				{
					decoded[keyValuePair.Value.Id + ":" + keyValuePair.Value.Item.Fingerprint] = keyValuePair.Key;
				}
			}
			NativeItems.NotifyChanged(inventory);
			cachedStamp = listingRevision;
			loading = false;
			hasSnapshot = true;
			nextPoll = Time.unscaledTime + 2f;
		}
		else if (bulkMode.Length > 0)
		{
			TickBulk();
		}
		else if (!client.WarehouseInputBusy && !Dragging && !client.TransferBusy && (dirty || Time.unscaledTime >= nextPoll))
		{
			StartRefresh();
		}
	}

	internal void Close()
	{
		if (!closed)
		{
			closed = true;
			if (CurrentOpen)
			{
				SetupDrag.Invoke(InventoryGui.instance, new object[3] { null, null, 1 });
				CloseContainer.Invoke(InventoryGui.instance, null);
			}
			if ((bool)paging)
			{
				UnityEngine.Object.Destroy(paging);
			}
			if ((bool)container)
			{
				UnityEngine.Object.Destroy(container.gameObject);
			}
			if (active == this)
			{
				active = null;
			}
			client.ChestClosed(this);
		}
	}

	private bool Move(Inventory from, Inventory to, ItemDrop.ItemData item, int amount, Vector2i? position)
	{
		if (!hasSnapshot || client.WarehouseInputBusy || bulkMode.Length > 0)
		{
			Say("⟦dr_text_228⟧");
			return false;
		}
		if (from == inventory && to == inventory)
		{
			if (position.HasValue)
			{
				ItemDrop.ItemData itemAt = inventory.GetItemAt(position.Value.x, position.Value.y);
				if (itemAt != null)
				{
					itemAt.m_gridPos = item.m_gridPos;
				}
				item.m_gridPos = position.Value;
				NativeItems.NotifyChanged(inventory);
			}
			return true;
		}
		if (from == inventory)
		{
			if (!rewards && client.Run.WarehouseLocked)
			{
				Say(Expedition.WarehouseLockMessage(client.Run));
				return false;
			}
			if (!rows.TryGetValue(item, out var value))
			{
				return false;
			}
			if (item.m_customData.TryGetValue("dreadrifts.unavailable", out var value2))
			{
				Say(Localization.instance.Localize(value.Name) + ": " + value2);
				return false;
			}
			if (value.Reserved)
			{
				Say("⟦dr_text_229⟧");
				return false;
			}
			int val;
			if (position.HasValue)
			{
				ItemDrop.ItemData itemAt2 = to.GetItemAt(position.Value.x, position.Value.y);
				val = ((itemAt2 == null) ? item.m_shared.m_maxStackSize : (NativeItems.SameStack(itemAt2, item) ? Math.Max(0, itemAt2.m_shared.m_maxStackSize - itemAt2.m_stack) : 0));
			}
			else
			{
				val = NativeItems.Capacity(to, item);
			}
			amount = Math.Min(Math.Min(amount, value.Quantity), val);
			if (amount <= 0)
			{
				Say("⟦dr_text_230⟧");
				return false;
			}
			client.Withdraw(value, amount, to, position);
		}
		else
		{
			if (rewards)
			{
				Say("⟦dr_text_231⟧");
				return false;
			}
			ItemDrop.ItemData itemData = (position.HasValue ? inventory.GetItemAt(position.Value.x, position.Value.y) : rows.Keys.FirstOrDefault((ItemDrop.ItemData stored) => stored.m_stack < stored.m_shared.m_maxStackSize && NativeItems.SameStack(stored, item)));
			string targetId = ((itemData != null && rows.TryGetValue(itemData, out var value3)) ? value3.Id : "");
			client.Deposit(from, item, Math.Min(amount, item.m_stack), targetId);
			if (!client.TransferBusy)
			{
				Say(client.Notice);
				return false;
			}
		}
		return true;
	}

	private void TakeAll()
	{
		if (!rewards && client.Run.WarehouseLocked)
		{
			Say(Expedition.WarehouseLockMessage(client.Run));
		}
		else
		{
			BeginBulk("take");
		}
	}

	private void StackAll()
	{
		if (!rewards)
		{
			BeginBulk("stack");
		}
	}

	private void BeginBulk(string mode)
	{
		if (hasSnapshot && !loading && !client.TransferBusy && bulkMode.Length <= 0 && !Dragging)
		{
			bulkMode = mode;
			bulkPage = 0;
			bulkTotal = total;
			bulkVisited.Clear();
			bulkStackTargets.Clear();
			takeQueue.Clear();
			RequestBulkPage();
		}
	}

	private void RequestBulkPage()
	{
		bulkNeedsPage = true;
	}

	private void AdvanceBulkPage()
	{
		if (bulkMode == "take" && bulkPageChanged)
		{
			RequestBulkPage();
			return;
		}
		if ((bulkPage + 1) * 48 < bulkTotal)
		{
			bulkPage++;
			RequestBulkPage();
			return;
		}
		string text = bulkMode;
		bulkMode = "";
		if (text == "stack")
		{
			List<LootStack> list = new List<LootStack>();
			Inventory inventory = Player.m_localPlayer.GetInventory();
			foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
			{
				if (!allItem.m_equipped && !allItem.m_shared.m_questItem && !RiftAssets.IsGateKey(allItem) && bulkStackTargets.TryGetValue(NativeItems.StackFingerprint(allItem), out var value))
				{
					list.Add(new LootStack
					{
						Inventory = inventory,
						Item = allItem,
						TargetId = value.Id
					});
				}
			}
			client.DepositMatchingStacks(list.ToArray());
		}
		bulkStackTargets.Clear();
		bulkVisited.Clear();
		Refresh();
	}

	private void TickBulk()
	{
		if (bulkNeedsPage)
		{
			bulkNeedsPage = false;
			bulkRequest = Guid.NewGuid().ToString("N");
			bulkSentAt = Time.unscaledTime;
			client.RequestChestPage(bulkRequest, bulkPage, rewards);
		}
		else if (bulkRequest.Length > 0)
		{
			if (Time.unscaledTime - bulkSentAt > 5f)
			{
				bulkSentAt = Time.unscaledTime;
				client.RequestChestPage(bulkRequest, bulkPage, rewards);
			}
		}
		else
		{
			if (client.WarehouseInputBusy || Dragging)
			{
				return;
			}
			if (takeQueue.Count != 0)
			{
				BankRow bankRow = takeQueue.Dequeue();
				try
				{
					ItemDrop.ItemData item = NativeItems.Decode(bankRow.Item);
					if (bulkMode == "stack")
					{
						bulkStackTargets[NativeItems.StackFingerprint(item)] = bankRow;
						return;
					}
					int num = Math.Min(bankRow.Quantity, NativeItems.Capacity(Player.m_localPlayer.GetInventory(), item));
					if (num > 0)
					{
						bulkPageChanged = true;
						client.Withdraw(bankRow, num);
					}
					return;
				}
				catch (Exception ex)
				{
					Say(ex.Message);
					return;
				}
			}
			if (!client.TransferBusy)
			{
				AdvanceBulkPage();
			}
		}
	}

	private static bool Proxy(Container value)
	{
		if ((bool)value)
		{
			return value.GetComponent<WarehouseContainerMarker>();
		}
		return false;
	}
}
