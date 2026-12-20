using System;
using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot_UnityLib;

public class EnchantingTableStash
{
	private class Request
	{
		public int Id;

		public Dictionary<string, int> Deltas;

		public Action<Dictionary<string, int>> OnApplied;

		public Action OnLost;

		public float SentAt;

		public float LastSentAt;

		public bool Confirmed;

		public uint ConfirmedRevision;
	}

	private class AppliedChange
	{
		public long Sender;

		public int RequestId;

		public double Time;

		public Dictionary<string, int> Applied;
	}

	private const string ZdoKey = "el.et.stash";

	private const string AppliedLogKey = "el.et.stash.applied";

	private const int SerializationVersion = 1;

	private const string ChangeRpc = "el.StashChange";

	private const string ChangeResultRpc = "el.StashChangeResult";

	private const float RetrySeconds = 2f;

	private const float RequestTimeoutSeconds = 30f;

	private const double AppliedLogSeconds = 60.0;

	private static int _lastRequestId;

	private readonly EnchantingTable _table;

	private readonly ZNetView _nview;

	private readonly Dictionary<string, int> _synced = new Dictionary<string, int>();

	private readonly Dictionary<string, int> _view = new Dictionary<string, int>();

	private readonly List<Request> _requests = new List<Request>();

	private readonly Dictionary<string, ItemDrop.ItemData> _snapshots = new Dictionary<string, ItemDrop.ItemData>();

	private readonly Dictionary<ItemDrop.ItemData, string> _snapshotPrefabs = new Dictionary<ItemDrop.ItemData, string>();

	private uint _syncedRevision;

	private bool _everSynced;

	private int _accessFrame = -1;

	private bool _accessCached;

	public bool IsAvailable
	{
		get
		{
			if (_table != null)
			{
				return _table.IsFeatureAvailable(EnchantingFeature.Storage);
			}
			return false;
		}
	}

	public bool CanDeposit
	{
		get
		{
			if (IsAvailable)
			{
				return _table.IsFeatureUnlocked(EnchantingFeature.Storage);
			}
			return false;
		}
	}

	public int Capacity
	{
		get
		{
			if (!CanDeposit)
			{
				return 0;
			}
			float item = _table.GetFeatureCurrentValue(EnchantingFeature.Storage).Item1;
			if (!(item > 0f))
			{
				return 0;
			}
			return Mathf.RoundToInt(item);
		}
	}

	public int TotalCount
	{
		get
		{
			int num = 0;
			foreach (int value in _view.Values)
			{
				num += value;
			}
			return num;
		}
	}

	public event Action OnChanged;

	public EnchantingTableStash(EnchantingTable table, ZNetView nview)
	{
		_table = table;
		_nview = nview;
		_nview.Register<ZPackage>("el.StashChange", RPC_StashChange);
		_nview.Register<ZPackage>("el.StashChangeResult", RPC_StashChangeResult);
		Sync();
	}

	public bool HasAccess(bool flash = false)
	{
		if (_table == null)
		{
			return false;
		}
		if (flash)
		{
			_accessFrame = -1;
			return PrivateArea.CheckAccess(_table.transform.position);
		}
		if (_accessFrame != Time.frameCount)
		{
			_accessCached = PrivateArea.CheckAccess(_table.transform.position, 0f, flash: false);
			_accessFrame = Time.frameCount;
		}
		return _accessCached;
	}

	public int GetCount(string prefabName)
	{
		if (!HasAccess() || prefabName == null || !_view.TryGetValue(prefabName, out var value))
		{
			return 0;
		}
		return value;
	}

	public int GetCountBySharedName(string sharedName)
	{
		if (!StashCatalog.TryGetBySharedName(sharedName, out var kind))
		{
			return 0;
		}
		return GetCount(kind.PrefabName);
	}

	public IEnumerable<ItemDrop.ItemData> GetSnapshotItems()
	{
		if (!HasAccess())
		{
			return Array.Empty<ItemDrop.ItemData>();
		}
		return _snapshots.Values;
	}

	public bool TryGetSnapshotPrefab(ItemDrop.ItemData item, out string prefabName)
	{
		prefabName = null;
		if (item != null && HasAccess())
		{
			return _snapshotPrefabs.TryGetValue(item, out prefabName);
		}
		return false;
	}

	public int GetRoom(string prefabName)
	{
		if (!CanDeposit)
		{
			return 0;
		}
		int capacity = Capacity;
		if (capacity <= 0)
		{
			return int.MaxValue;
		}
		return Mathf.Max(0, capacity - GetCount(prefabName));
	}

	public void Update()
	{
		if (_nview == null || !_nview.IsValid())
		{
			return;
		}
		if (!_everSynced || _nview.GetZDO().DataRevision != _syncedRevision)
		{
			Sync();
		}
		if (_requests.Count == 0)
		{
			return;
		}
		float time = Time.time;
		bool flag = false;
		for (int num = _requests.Count - 1; num >= 0; num--)
		{
			Request request = _requests[num];
			if (!request.Confirmed)
			{
				if (time - request.SentAt > 30f)
				{
					Debug.LogWarning("[EpicLoot] The enchanting table's storage never answered a change (" + DescribeDeltas(request.Deltas) + "); giving up on it.");
					_requests.RemoveAt(num);
					flag = true;
					request.OnLost?.Invoke();
				}
				else if (time - request.LastSentAt > 2f)
				{
					Transmit(request);
				}
			}
		}
		if (flag)
		{
			RebuildView();
		}
	}

	public void DepositAll()
	{
		Player localPlayer = Player.m_localPlayer;
		Inventory inventory = ((localPlayer != null) ? localPlayer.GetInventory() : null);
		if (inventory == null || !CanDeposit)
		{
			return;
		}
		if (!HasAccess(flash: true))
		{
			localPlayer.Message(MessageHud.MessageType.Center, "$mod_epicloot_storage_warded");
			return;
		}
		Dictionary<string, int> deltas = new Dictionary<string, int>();
		int num = 0;
		foreach (ItemDrop.ItemData item in new List<ItemDrop.ItemData>(inventory.GetAllItems()))
		{
			if (StashCatalog.IsStashable(item))
			{
				string prefabName = StashCatalog.GetPrefabName(item);
				deltas.TryGetValue(prefabName, out var value);
				int num2 = Mathf.Min(item.m_stack, GetRoom(prefabName) - value);
				if (num2 > 0)
				{
					inventory.RemoveItem(item, num2);
					deltas[prefabName] = value + num2;
					num += num2;
				}
			}
		}
		if (num == 0)
		{
			localPlayer.Message(MessageHud.MessageType.Center, "$mod_epicloot_storage_nothingtodeposit");
			return;
		}
		Send(deltas, (Dictionary<string, int> applied) =>
		{
			RefundUnapplied(deltas, applied);
		});
		localPlayer.Message(MessageHud.MessageType.TopLeft, Localization.instance.Localize("$mod_epicloot_storage_deposited", num.ToString()));
	}

	public void Withdraw(string prefabName, int amount)
	{
		Player localPlayer = Player.m_localPlayer;
		Inventory inventory = ((localPlayer != null) ? localPlayer.GetInventory() : null);
		if (inventory == null || !StashCatalog.TryGetByPrefab(prefabName, out var kind))
		{
			return;
		}
		if (!HasAccess(flash: true))
		{
			localPlayer.Message(MessageHud.MessageType.Center, "$mod_epicloot_storage_warded");
			return;
		}
		ItemDrop.ItemData itemData = kind.Prefab.GetComponent<ItemDrop>().m_itemData;
		amount = Mathf.Min(amount, GetCount(prefabName), itemData.m_shared.m_maxStackSize);
		if (amount <= 0)
		{
			return;
		}
		if (!inventory.CanAddItem(kind.CreateItem(amount)))
		{
			localPlayer.Message(MessageHud.MessageType.Center, "$msg_noroom");
			return;
		}
		Send(new Dictionary<string, int> {
		{
			prefabName,
			-amount
		} }, (Dictionary<string, int> applied) =>
		{
			int num = (applied.TryGetValue(prefabName, out var value) ? (-value) : 0);
			if (num > 0)
			{
				InventoryManagement.Instance.GiveItem(kind.CreateItem(num));
			}
		});
	}

	public void WithdrawAll(IEnumerable<StashItemKind> kinds)
	{
		Player localPlayer = Player.m_localPlayer;
		Inventory inventory = ((localPlayer != null) ? localPlayer.GetInventory() : null);
		if (inventory == null)
		{
			return;
		}
		if (!HasAccess(flash: true))
		{
			localPlayer.Message(MessageHud.MessageType.Center, "$mod_epicloot_storage_warded");
			return;
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		int num = inventory.GetEmptySlots();
		bool flag = false;
		foreach (StashItemKind kind2 in kinds)
		{
			int count = GetCount(kind2.PrefabName);
			if (count > 0)
			{
				ItemDrop.ItemData itemData = kind2.CreateItem(count);
				int num2 = Mathf.Max(1, itemData.m_shared.m_maxStackSize);
				int num3 = inventory.FindFreeStackSpace(itemData.m_shared.m_name, itemData.m_worldLevel);
				int num4 = Mathf.Min(count, num3 + num * num2);
				if (num4 <= 0)
				{
					flag = true;
					continue;
				}
				num -= (Mathf.Max(0, num4 - num3) + num2 - 1) / num2;
				dictionary[kind2.PrefabName] = -num4;
			}
		}
		if (dictionary.Count == 0)
		{
			if (flag)
			{
				localPlayer.Message(MessageHud.MessageType.Center, "$msg_noroom");
			}
			return;
		}
		Send(dictionary, (Dictionary<string, int> applied) =>
		{
			int num5 = 0;
			foreach (KeyValuePair<string, int> item in applied)
			{
				if (item.Value < 0 && StashCatalog.TryGetByPrefab(item.Key, out var kind))
				{
					InventoryManagement.Instance.GiveItem(kind.CreateItem(-item.Value), announce: false);
					num5 -= item.Value;
				}
			}
			if (num5 > 0)
			{
				Player.m_localPlayer?.Message(MessageHud.MessageType.TopLeft, Localization.instance.Localize("$mod_epicloot_storage_taken", num5.ToString()));
			}
		});
	}

	public void Spend(Dictionary<string, int> amounts, Action<Dictionary<string, int>> onTaken, Action onLost)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		foreach (KeyValuePair<string, int> amount in amounts)
		{
			if (amount.Value > 0)
			{
				dictionary[amount.Key] = -amount.Value;
			}
		}
		if (dictionary.Count == 0 || _nview == null || !_nview.IsValid())
		{
			onTaken(new Dictionary<string, int>());
			return;
		}
		Send(dictionary, (Dictionary<string, int> applied) =>
		{
			Dictionary<string, int> dictionary2 = new Dictionary<string, int>();
			foreach (KeyValuePair<string, int> item in applied)
			{
				if (item.Value < 0)
				{
					dictionary2[item.Key] = -item.Value;
				}
			}
			onTaken(dictionary2);
		}, onLost);
	}

	public void Return(Dictionary<string, int> amounts)
	{
		Dictionary<string, int> deltas = new Dictionary<string, int>();
		foreach (KeyValuePair<string, int> amount in amounts)
		{
			if (amount.Value > 0)
			{
				deltas[amount.Key] = amount.Value;
			}
		}
		if (deltas.Count == 0)
		{
			return;
		}
		if (_nview == null || !_nview.IsValid())
		{
			RefundUnapplied(deltas, new Dictionary<string, int>());
			return;
		}
		Send(deltas, (Dictionary<string, int> applied) =>
		{
			RefundUnapplied(deltas, applied);
		});
	}

	public static Dictionary<string, int> ReadCounts(ZDO zdo)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		string text = zdo?.GetString("el.et.stash", string.Empty);
		if (string.IsNullOrEmpty(text))
		{
			return dictionary;
		}
		try
		{
			ZPackage zPackage = new ZPackage(text);
			zPackage.ReadInt();
			ReadCounts(zPackage, dictionary);
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[EpicLoot] Could not read the enchanting table's storage: " + ex.Message);
		}
		return dictionary;
	}

	private static void ReadCounts(ZPackage package, Dictionary<string, int> into)
	{
		int num = package.ReadInt();
		for (int i = 0; i < num; i++)
		{
			string key = package.ReadString();
			int value = package.ReadInt();
			into[key] = value;
		}
	}

	private static void WriteCounts(ZPackage package, Dictionary<string, int> counts)
	{
		package.Write(counts.Count);
		foreach (KeyValuePair<string, int> count in counts)
		{
			package.Write(count.Key);
			package.Write(count.Value);
		}
	}

	private static void WriteCounts(ZDO zdo, Dictionary<string, int> counts)
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write(1);
		WriteCounts(zPackage, counts);
		zdo.Set("el.et.stash", zPackage.GetBase64());
	}

	private static List<AppliedChange> ReadAppliedLog(ZDO zdo, double now)
	{
		List<AppliedChange> list = new List<AppliedChange>();
		string text = zdo.GetString("el.et.stash.applied", string.Empty);
		if (string.IsNullOrEmpty(text))
		{
			return list;
		}
		try
		{
			ZPackage zPackage = new ZPackage(text);
			zPackage.ReadInt();
			int num = zPackage.ReadInt();
			for (int i = 0; i < num; i++)
			{
				AppliedChange appliedChange = new AppliedChange
				{
					Sender = zPackage.ReadLong(),
					RequestId = zPackage.ReadInt(),
					Time = zPackage.ReadDouble(),
					Applied = new Dictionary<string, int>()
				};
				ReadCounts(zPackage, appliedChange.Applied);
				if (now - appliedChange.Time <= 60.0)
				{
					list.Add(appliedChange);
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[EpicLoot] Could not read the enchanting table's storage log: " + ex.Message);
		}
		return list;
	}

	private static void WriteAppliedLog(ZDO zdo, List<AppliedChange> log)
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write(1);
		zPackage.Write(log.Count);
		foreach (AppliedChange item in log)
		{
			zPackage.Write(item.Sender);
			zPackage.Write(item.RequestId);
			zPackage.Write(item.Time);
			WriteCounts(zPackage, item.Applied);
		}
		zdo.Set("el.et.stash.applied", zPackage.GetBase64());
	}

	private static string DescribeDeltas(Dictionary<string, int> deltas)
	{
		List<string> list = new List<string>(deltas.Count);
		foreach (KeyValuePair<string, int> delta in deltas)
		{
			list.Add($"{delta.Key} {delta.Value:+0;-0}");
		}
		return string.Join(", ", list);
	}

	private void Send(Dictionary<string, int> deltas, Action<Dictionary<string, int>> onApplied, Action onLost = null)
	{
		if (deltas.Count != 0 && !(_nview == null) && _nview.IsValid())
		{
			Request request = new Request
			{
				Id = ++_lastRequestId,
				Deltas = new Dictionary<string, int>(deltas),
				OnApplied = onApplied,
				OnLost = onLost,
				SentAt = Time.time
			};
			_requests.Add(request);
			Transmit(request);
			RebuildView();
		}
	}

	private void Transmit(Request request)
	{
		if (!(_nview == null) && _nview.IsValid())
		{
			request.LastSentAt = Time.time;
			ZPackage zPackage = new ZPackage();
			zPackage.Write(request.Id);
			WriteCounts(zPackage, request.Deltas);
			_nview.InvokeRPC("el.StashChange", zPackage);
		}
	}

	private void RPC_StashChange(long sender, ZPackage package)
	{
		if (!(_nview == null) && _nview.IsValid() && _nview.IsOwner())
		{
			int requestId = package.ReadInt();
			Dictionary<string, int> dictionary = new Dictionary<string, int>();
			ReadCounts(package, dictionary);
			ZDO zDO = _nview.GetZDO();
			double num = ((ZNet.instance != null) ? ZNet.instance.GetTimeSeconds() : 0.0);
			List<AppliedChange> list = ReadAppliedLog(zDO, num);
			AppliedChange appliedChange = list.Find((AppliedChange x) => x.Sender == sender && x.RequestId == requestId);
			Dictionary<string, int> dictionary2 = appliedChange?.Applied ?? Apply(zDO, dictionary);
			if (appliedChange == null)
			{
				list.Add(new AppliedChange
				{
					Sender = sender,
					RequestId = requestId,
					Time = num,
					Applied = dictionary2
				});
				WriteAppliedLog(zDO, list);
			}
			ZPackage zPackage = new ZPackage();
			zPackage.Write(requestId);
			WriteCounts(zPackage, dictionary2);
			_nview.InvokeRPC(sender, "el.StashChangeResult", zPackage);
			if (appliedChange == null)
			{
				Sync();
			}
		}
	}

	private Dictionary<string, int> Apply(ZDO zdo, Dictionary<string, int> deltas)
	{
		Dictionary<string, int> dictionary = ReadCounts(zdo);
		Dictionary<string, int> dictionary2 = new Dictionary<string, int>();
		int capacity = Capacity;
		bool canDeposit = CanDeposit;
		foreach (KeyValuePair<string, int> delta in deltas)
		{
			dictionary.TryGetValue(delta.Key, out var value);
			int num = ((delta.Value <= 0) ? (-Mathf.Min(-delta.Value, value)) : (canDeposit ? ((capacity > 0) ? Mathf.Min(delta.Value, Mathf.Max(0, capacity - value)) : delta.Value) : 0));
			int num2 = value + num;
			if (num2 > 0)
			{
				dictionary[delta.Key] = num2;
			}
			else
			{
				dictionary.Remove(delta.Key);
			}
			dictionary2[delta.Key] = num;
		}
		WriteCounts(zdo, dictionary);
		return dictionary2;
	}

	private void RPC_StashChangeResult(long sender, ZPackage package)
	{
		int requestId = package.ReadInt();
		Request request = _requests.Find((Request x) => x.Id == requestId);
		if (request != null && !request.Confirmed)
		{
			Dictionary<string, int> dictionary = new Dictionary<string, int>();
			ReadCounts(package, dictionary);
			request.Deltas = dictionary;
			request.Confirmed = true;
			request.ConfirmedRevision = _nview.GetZDO().DataRevision;
			if (_nview.IsOwner())
			{
				_requests.Remove(request);
			}
			Sync();
			request.OnApplied?.Invoke(dictionary);
		}
	}

	private void Sync()
	{
		if (_nview == null || !_nview.IsValid())
		{
			return;
		}
		ZDO zDO = _nview.GetZDO();
		_syncedRevision = zDO.DataRevision;
		_everSynced = true;
		_synced.Clear();
		foreach (KeyValuePair<string, int> item in ReadCounts(zDO))
		{
			_synced[item.Key] = item.Value;
		}
		bool owner = _nview.IsOwner();
		_requests.RemoveAll((Request x) => x.Confirmed && (owner || x.ConfirmedRevision < _syncedRevision));
		RebuildView();
	}

	private void RebuildView()
	{
		_view.Clear();
		foreach (KeyValuePair<string, int> item in _synced)
		{
			_view[item.Key] = item.Value;
		}
		foreach (Request request in _requests)
		{
			foreach (KeyValuePair<string, int> delta in request.Deltas)
			{
				_view.TryGetValue(delta.Key, out var value);
				_view[delta.Key] = Mathf.Max(0, value + delta.Value);
			}
		}
		foreach (string item2 in new List<string>(_snapshots.Keys))
		{
			if (GetCount(item2) <= 0)
			{
				_snapshotPrefabs.Remove(_snapshots[item2]);
				_snapshots.Remove(item2);
			}
		}
		foreach (KeyValuePair<string, int> item3 in _view)
		{
			if (item3.Value > 0)
			{
				StashItemKind kind;
				if (_snapshots.TryGetValue(item3.Key, out var value2))
				{
					value2.m_stack = item3.Value;
				}
				else if (StashCatalog.TryGetByPrefab(item3.Key, out kind))
				{
					value2 = kind.CreateItem(item3.Value);
					_snapshots[item3.Key] = value2;
					_snapshotPrefabs[value2] = item3.Key;
				}
			}
		}
		OnChanged?.Invoke();
	}

	private static void RefundUnapplied(Dictionary<string, int> requested, Dictionary<string, int> applied)
	{
		foreach (KeyValuePair<string, int> item in requested)
		{
			applied.TryGetValue(item.Key, out var value);
			int num = item.Value - value;
			if (num > 0 && StashCatalog.TryGetByPrefab(item.Key, out var kind))
			{
				InventoryManagement.Instance.GiveItem(kind.CreateItem(num));
				Player.m_localPlayer?.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$mod_epicloot_storage_full", kind.SharedName));
			}
		}
	}
}
