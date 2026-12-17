using DataCodec = ValheimCommon.Storage.DataCodec;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using BepInEx;
using DreadRifts.Core;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class RiftServer
{
	private sealed class RevivePulse
	{
		internal string Run;
		internal long Target;
		internal long Serial;
		internal long Started;
		internal long Last;
	}

	[HarmonyPatch(typeof(WearNTear), "UpdateWear")]
	private static class PreserveFurnitureDuringRecovery
	{
		private static bool Prefix(WearNTear __instance)
		{
			if ((bool)Plugin.Instance && (bool)ZNetScene.instance)
			{
				return !Plugin.Instance.Server.WaitingForFortressSupport(__instance.transform.position);
			}
			return true;
		}
	}

	private sealed class LootIndex
	{
		internal RunState Run;
		internal readonly Dictionary<string, ArenaLootEntry> Entries = new Dictionary<string, ArenaLootEntry>();
		internal readonly List<ArenaLootEntry> Pending = new List<ArenaLootEntry>();
	}

	private sealed class CirclePulse
	{
		public string Token;
		public long At;
		public bool Eligible;
	}

	private sealed class StackPass
	{
		internal RunState Run;
		internal Queue<BankEntry> Pending;
		internal readonly Dictionary<string, BankEntry> Targets = new Dictionary<string, BankEntry>();
		internal int Count;
	}

	private float nextBallistaTick;
	private readonly List<ZDO> ballistaObjects = new List<ZDO>();
	private readonly Dictionary<string, ShopQuote> shopQuotes = new Dictionary<string, ShopQuote>();
	private readonly Dictionary<long, RevivePulse> revivePulses = new Dictionary<long, RevivePulse>();
	private readonly Dictionary<string, long> battleHitReceipts = new Dictionary<string, long>();
	private float nextEquipmentReward;
	private readonly Dictionary<string, float> rewardRetryAt = new Dictionary<string, float>();
	private readonly Dictionary<string, long> healingCooldown = new Dictionary<string, long>();
	private float nextFortress;
	private int fortressTurn;
	private readonly Dictionary<string, int> fortressTerrainSteps = new Dictionary<string, int>();
	private readonly List<ZDO> fortressNearby = new List<ZDO>();
	private readonly Dictionary<string, float> fortressNotices = new Dictionary<string, float>();
	private readonly Dictionary<string, float> fortressErrors = new Dictionary<string, float>();
	private float nextLootTick;
	private readonly List<ZDO> nearbyLootObjects = new List<ZDO>();
	private readonly Dictionary<string, LootIndex> lootIndexes = new Dictionary<string, LootIndex>();
	private readonly Dictionary<string, CirclePulse> circlePulses = new Dictionary<string, CirclePulse>();
	private readonly Dictionary<string, PartyCircle> partyCircles = new Dictionary<string, PartyCircle>();
	private float nextCircleTick;
	private float lastPortalTick;
	private readonly Plugin plugin;
	private WorldState world;
	private AtomicStore<WorldState> store;
	private string fault = "";
	private float nextTick;
	private int arenaSearchTurn;
	private readonly Dictionary<long, long> sessions = new Dictionary<long, long>();
	private readonly Dictionary<long, Vector3> observedPositions = new Dictionary<long, Vector3>();
	private readonly Dictionary<string, long> altarHits = new Dictionary<string, long>();
	private readonly Dictionary<string, BiomeArenaSearch> arenaSearches = new Dictionary<string, BiomeArenaSearch>();
	private readonly Dictionary<string, int> arenaSearchRetries = new Dictionary<string, int>();
	private readonly HashSet<string> arenaMigrations = new HashSet<string>();
	private readonly Dictionary<string, StackPass> stackPasses = new Dictionary<string, StackPass>();
	private float nextStackPass;
	private Task warehouseSave;
	private WorldState savingWorld;
	private Action warehouseSaved;
	private readonly Queue<KeyValuePair<long, RiftRequest>> deferredRequests = new Queue<KeyValuePair<long, RiftRequest>>();
	private bool worldDirty;
	private int operationDepth;
	private readonly List<Action> durableActions = new List<Action>();
	private void TickBallistas()
	{
		if (Time.unscaledTime < nextBallistaTick || !ZNetScene.instance)
		{
			return;
		}
		nextBallistaTick = Time.unscaledTime + 0.5f;
		if (world.Runs.Count == 0 && ballistaObjects.Count == 0) return;
		RunState[] source = world.Runs.Where((RunState r) => r.HasCheckpoint && r.Members.Any((Member m) => m.Present && m.Connected)).ToArray();
		HashSet<string> hashSet = new HashSet<string>();
		for (int num = ballistaObjects.Count - 1; num >= 0; num--)
		{
			ZDO zdo = ballistaObjects[num];
			if (ZDOMan.instance.GetZDO(zdo.m_uid) != zdo || zdo.GetString("dr_ballista_run").Length == 0)
			{
				ballistaObjects.RemoveAt(num);
			}
			else
			{
				RunState runState = source.FirstOrDefault((RunState r) => r.Id == zdo.GetString("dr_ballista_run") && r.ArenaId == zdo.GetString("dr_ballista_arena"));
				int slot = zdo.GetInt("dr_ballista_slot", -1);
				string item = runState?.Id + ":" + slot;
				if (runState == null || !ArenaUpgrades.Installed(runState, slot) || !hashSet.Add(item))
				{
					RemoveNetworkObject(zdo);
					ballistaObjects.RemoveAt(num);
				}
				else
				{
					zdo.Set("dr_ballista_active", runState.Phase == RunPhase.Combat);
				}
			}
		}
		foreach (RunState item2 in source.Where((RunState r) => r.BallistaMask != 0))
		{
			ArenaRuntime arenaRuntime = ArenaRuntime.Find(item2.Id, RiftWire.Vec(item2.Checkpoint));
			if (arenaRuntime == null || arenaRuntime.Id != item2.ArenaId || !ArenaBallista.NativePrefab())
			{
				continue;
			}
			for (int num2 = 0; num2 < 6; num2++)
			{
				if (ArenaUpgrades.Installed(item2, num2) && !hashSet.Contains(item2.Id + ":" + num2))
				{
					ZDO zDO = CreateNetworkObject(ArenaBallista.NativePrefab().name, arenaRuntime.BallistaMounts.Points[num2]);
					zDO.SetRotation(arenaRuntime.BallistaMounts.Rotations[num2]);
					zDO.Set("dr_ballista_run", item2.Id);
					zDO.Set("dr_ballista_arena", item2.ArenaId);
					zDO.Set("dr_ballista_slot", num2);
					zDO.Set("dr_ballista_origin", arenaRuntime.Geometry.GroundOrigin);
					zDO.Set("dr_ballista_active", item2.Phase == RunPhase.Combat);
					zDO.SetOwner(0L);
					ballistaObjects.Add(zDO);
				}
			}
		}
	}

	private void QuoteShop(long sender, RunState run, Member own, RiftRequest request)
	{
		RequireArch(sender, run, own, "shop");
		int num = ArenaShop.Price(request.EntryId);
		int num2 = ArenaShop.Value(request.Encounter);
		Expedition.Require(num > 0 && num2 > 0, "⟦dr_shop_unavailable⟧");
		ShopQuote quote = new ShopQuote
		{
			Id = Guid.NewGuid().ToString("N"),
			Run = run.Id,
			Player = own.PlayerId,
			Product = request.EntryId,
			Currency = request.Encounter,
			Price = num,
			Quantity = (num + num2 - 1) / num2,
			Expires = RiftWire.Now + 60000,
			Stage = Enumerable.Range(0, StageCatalog.Stages.Length).Where(WorldBoss).DefaultIfEmpty(0)
				.Max()
		};
		quote.Change = quote.Quantity * num2 - num;
		if (quote.Currency != "Coins")
		{
			Expedition.Require(!run.WarehouseLocked, Expedition.WarehouseLockMessage(run));
			Expedition.Require(run.Warehouse.Where((BankEntry e) => e.ReservedBy.Length == 0 && e.Item.Prefab == quote.Currency).Sum((Func<BankEntry, long>)((BankEntry e) => e.Item.Quantity)) >= quote.Quantity, "⟦dr_shop_resources_missing⟧");
		}
		string[] array = (from p in shopQuotes
			where p.Value.Expires < RiftWire.Now || p.Value.Player == own.PlayerId
			select p.Key).ToArray();
		foreach (string key in array)
		{
			shopQuotes.Remove(key);
		}
		shopQuotes[quote.Id] = quote;
		RiftReply riftReply = View(run, own.PlayerId, "shop_quote");
		riftReply.Id = request.Id;
		riftReply.ShopQuote = quote;
		plugin.Wire.Reply(sender, riftReply);
	}

	private void BuyShop(long sender, RunState run, Member own, RiftRequest request)
	{
		Transfer transfer = run.Transfers.FirstOrDefault((Transfer t) => t.Id == request.Id);
		if (transfer != null)
		{
			Expedition.Require(transfer.PlayerId == own.PlayerId && transfer.Kind == TransferKind.Shop, "⟦dr_upgrade_invalid⟧");
			ReplyTransfer(sender, run, own.PlayerId, transfer);
			return;
		}
		if (run.ShopReceipts.Any((ShopReceipt r) => r.Id == request.Id && r.Player == own.PlayerId))
		{
			plugin.Wire.Reply(sender, View(run, own.PlayerId, "shop_bought"));
			return;
		}
		RequireArch(sender, run, own, "shop");
		Expedition.Require(shopQuotes.TryGetValue(request.Id, out var quote) && quote.Run == run.Id && quote.Player == own.PlayerId && quote.Expires >= RiftWire.Now, "⟦dr_shop_quote_expired⟧");
		Expedition.Require(!HasPending(run, own.PlayerId), "⟦dr_text_197⟧");
		if (quote.Currency != "Coins")
		{
			Expedition.Require(!run.WarehouseLocked, Expedition.WarehouseLockMessage(run));
		}
		List<KeyValuePair<BankEntry, ItemPayload>> list = new List<KeyValuePair<BankEntry, ItemPayload>>();
		if (quote.Currency != "Coins")
		{
			int num = quote.Quantity;
			foreach (BankEntry item in run.Warehouse.Where((BankEntry e) => e.ReservedBy.Length == 0 && e.Item.Prefab == quote.Currency))
			{
				int num2 = Math.Min(num, item.Item.Quantity);
				if (num2 == 0)
				{
					break;
				}
				ItemPayload value = ((num2 == item.Item.Quantity) ? null : NativeItems.EncodeAmount(NativeItems.Decode(item.Item), item.Item.Quantity - num2));
				list.Add(new KeyValuePair<BankEntry, ItemPayload>(item, value));
				num -= num2;
			}
			Expedition.Require(num == 0, "⟦dr_shop_resources_missing⟧");
		}
		ItemPayload itemPayload = ((quote.Product == "fortress") ? FortressAssets.Blueprint(own.PlayerId, run.Id, quote.Id) : EpicEquipmentRewards.ShopItem(quote.Stage, quote.Product));
		if (quote.Currency == "Coins")
		{
			Transfer transfer2 = new Transfer
			{
				Id = quote.Id,
				PlayerId = own.PlayerId,
				Kind = TransferKind.Shop,
				ShopProduct = quote.Product,
				PurchasedItem = itemPayload,
				CreatedAtMs = RiftWire.Now,
				Item = new ItemPayload
				{
					Prefab = "Coins",
					Quantity = quote.Price
				}
			};
			run.Transfers.Add(transfer2);
			SaveWarehouseTransfer(sender, run, own.PlayerId, transfer2);
			return;
		}
		ItemPayload itemPayload2 = null;
		if (quote.Change > 0)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab("Coins");
			ItemDrop.ItemData itemData = itemPrefab.GetComponent<ItemDrop>().m_itemData.Clone();
			itemData.m_dropPrefab = itemPrefab;
			itemData.m_stack = quote.Change;
			itemPayload2 = NativeItems.Encode(itemData);
		}
		foreach (KeyValuePair<BankEntry, ItemPayload> item2 in list)
		{
			if (item2.Value == null)
			{
				run.Warehouse.Remove(item2.Key);
			}
			else
			{
				item2.Key.Item = item2.Value;
			}
		}
		if (itemPayload2 != null)
		{
			run.Warehouse.Add(new BankEntry
			{
				Id = "change:" + quote.Id,
				DepositedBy = own.PlayerId,
				Item = itemPayload2
			});
		}
		ArenaShop.Credit(run, own.PlayerId, quote.Id, quote.Product, itemPayload);
		SaveWarehouseData(() =>
		{
			plugin.Wire.Reply(sender, View(run, own.PlayerId, "shop_bought"));
		});
	}

	private void ReceiveRevive(long sender, RunState run, Member own, RiftRequest request)
	{
		Member member = run.Members.FirstOrDefault((Member m) => m.PlayerId == request.TargetPlayer);
		if (!request.Flag || !CanRevive(sender, run, own, member) || member.DeathSerial != request.Serial)
		{
			revivePulses.Remove(own.PlayerId);
			return;
		}
		long now = RiftWire.Now;
		if (!revivePulses.TryGetValue(own.PlayerId, out var value) || value.Run != run.Id || value.Target != member.PlayerId || value.Serial != member.DeathSerial || now - value.Last > 700)
		{
			Dictionary<long, RevivePulse> dictionary = revivePulses;
			long playerId = own.PlayerId;
			RevivePulse revivePulse = new RevivePulse
			{
				Run = run.Id,
				Target = member.PlayerId,
				Serial = member.DeathSerial,
				Started = now
			};
			value = revivePulse;
			dictionary[playerId] = revivePulse;
		}
		value.Last = now;
	}

	private bool CanRevive(long sender, RunState run, Member own, Member target)
	{
		if (run.Phase != RunPhase.Combat || own == null || own.Dead || !own.Present || !own.Connected || target == null || target == own || !target.Dead || !target.Present || !target.Connected || target.DeathPosition == null || target.RespawnAtMs <= RiftWire.Now)
		{
			return false;
		}
		Vector3 vector = PlayerPosition(sender);
		Vector3 vector2 = RiftWire.Vec(target.DeathPosition);
		if (Vector3.Distance(vector, vector2) > 3.5f)
		{
			return false;
		}
		return !Physics.Linecast(vector + Vector3.up, vector2 + Vector3.up, LayerMask.GetMask("terrain", "piece", "static_solid"), QueryTriggerInteraction.Ignore);
	}

	private void TickRevives()
	{
		KeyValuePair<long, RevivePulse>[] array = revivePulses.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<long, RevivePulse> entry = array[i];
			RevivePulse pulse = entry.Value;
			RunState runState = FindRun(pulse.Run);
			Member own = runState?.Members.FirstOrDefault((Member m) => m.PlayerId == entry.Key);
			Member member = runState?.Members.FirstOrDefault((Member m) => m.PlayerId == pulse.Target);
			if (runState == null || RiftWire.Now - pulse.Last > 700 || !CanRevive(PeerFor(entry.Key), runState, own, member) || member.DeathSerial != pulse.Serial)
			{
				revivePulses.Remove(entry.Key);
			}
			else if (RiftWire.Now - pulse.Started >= 5000)
			{
				member.RespawnAtMs = 0L;
				BattleScore battleScore = ArenaProgress.Score(runState, entry.Key);
				if (battleScore != null)
				{
					battleScore.Rescues++;
				}
				revivePulses.Remove(entry.Key);
				Save();
				SendRunState(runState);
			}
		}
		if (battleHitReceipts.Count > 4096)
		{
			string[] array2 = (from p in battleHitReceipts
				where RiftWire.Now - p.Value > 30000
				select p.Key).ToArray();
			foreach (string key in array2)
			{
				battleHitReceipts.Remove(key);
			}
		}
	}

	private void ReceiveBattleHit(long sender, RunState run, RiftRequest request)
	{
		ZDO zDO = RiftWire.Find(request.NetworkId);
		EnemyRecord enemyRecord = run.Enemies.FirstOrDefault((EnemyRecord e) => e.Id == request.ActorId && e.NetworkId == request.NetworkId);
		if (enemyRecord == null)
		{
			return;
		}
		bool num;
		if (zDO == null)
		{
			if (!enemyRecord.Dead)
			{
				return;
			}
			num = enemyRecord.LastOwner != sender;
		}
		else
		{
			if (zDO.GetOwner() != sender)
			{
				return;
			}
			num = zDO.GetString("dr_run") != run.Id;
		}
		if (num || run.Report?.Encounter != request.Encounter || request.Amount <= 0f || float.IsNaN(request.Amount) || float.IsInfinity(request.Amount) || request.Amount > 1000000f || battleHitReceipts.ContainsKey(request.Id))
		{
			return;
		}
		BattleScore battleScore = ArenaProgress.Score(run, request.TargetPlayer);
		if (battleScore != null)
		{
			battleHitReceipts[request.Id] = RiftWire.Now;
			battleScore.Damage += request.Amount;
			if (enemyRecord.Dead && enemyRecord.LastAttacker == 0L)
			{
				battleScore.Kills++;
			}
			enemyRecord.LastAttacker = request.TargetPlayer;
		}
	}

	private void RequireArch(long sender, RunState run, Member own, string action)
	{
		RequirePresent(run, own, sender);
		Expedition.Require(!own.Dead && ArenaUpgrades.ServicesOpen(run), "⟦dr_services_closed⟧");
		Expedition.Require(Vector3.Distance(PlayerPosition(sender), ArenaRuntime.Ensure(run).ServicePoint(action)) <= 4.5f, "⟦dr_service_near⟧");
	}

	private void BuyBallista(long sender, RunState run, Member own, RiftRequest request)
	{
		if (!run.Transfers.Any((Transfer t) => t.Id == request.Id))
		{
			RequireArch(sender, run, own, "upgrades");
			Expedition.Require(ArenaBallista.NativePrefab() != null, "⟦dr_ballista_unavailable⟧");
		}
		Transfer transfer = ArenaUpgrades.Prepare(run, own.PlayerId, request.Id, request.Number, RiftWire.Now);
		if (transfer.Phase == TransferPhase.Prepared)
		{
			own.Ready = false;
			run.CircleEndsAtMs = 0L;
			partyCircles.Remove(run.Id);
		}
		SaveWarehouseData(() =>
		{
			ReplyTransfer(sender, run, own.PlayerId, transfer);
			SendRunState(run);
		});
	}

	private void RepairAtArch(long sender, RunState run, Member own, RiftRequest request)
	{
		RequireArch(sender, run, own, "repair");
		RiftReply riftReply = View(run, own.PlayerId, "repair");
		riftReply.Id = request.Id;
		riftReply.Message = NextLevelCircle.Encounter(run);
		plugin.Wire.Reply(sender, riftReply);
	}

	private void TickEquipmentRewards()
	{
		if (Time.unscaledTime < nextEquipmentReward || !EpicEquipmentRewards.Ready())
		{
			return;
		}
		nextEquipmentReward = Time.unscaledTime + 0.5f;
		foreach (RunState run in world.Runs)
		{
			foreach (PersonalReward item in run.Rewards.Where((PersonalReward r) => r.EquipmentRewardVersion < 1))
			{
				string key = run.Id + ":" + item.Id;
				if (rewardRetryAt.TryGetValue(key, out var value) && Time.unscaledTime < value)
				{
					continue;
				}
				List<ItemPayload> list;
				try
				{
					list = EpicEquipmentRewards.Generate(run, item);
				}
				catch (Exception error)
				{
					rewardRetryAt[key] = Time.unscaledTime + 30f;
					plugin.Fail(error);
					continue;
				}
				for (int num = 0; num < list.Count; num++)
				{
					string id = "equipment-v1:" + item.Id + ":" + num;
					Expedition.Require(!item.Items.Any((BankEntry e) => e.Id == id), "⟦dr_error_108⟧");
				}
				for (int num2 = 0; num2 < list.Count; num2++)
				{
					item.Items.Add(new BankEntry
					{
						Id = "equipment-v1:" + item.Id + ":" + num2,
						DepositedBy = item.PlayerId,
						Item = list[num2]
					});
				}
				item.EquipmentRewardVersion = 1;
				Save();
				SendRunState(run);
				return;
			}
		}
	}

	private void ChangeDifficulty(long sender, RunState run, Member own, RiftRequest request)
	{
		RequirePresent(run, own, sender);
		Expedition.Require(!own.Dead, "⟦dr_text_054⟧");
		ExpeditionTravel.ChangeDifficulty(run, (Difficulty)request.Number);
		partyCircles.Remove(run.Id);
		Save();
		SendRunState(run);
		RiftReply riftReply = View(run, own.PlayerId, "difficulty");
		riftReply.Message = (Expedition.IsCombat(run) ? "⟦dr_difficulty_waves⟧" : "⟦dr_difficulty_changed⟧");
		plugin.Wire.Reply(sender, riftReply);
	}

	private void SelectLevel(long sender, RunState run, Member own, RiftRequest request)
	{
		RequirePresent(run, own, sender);
		Expedition.Require(!own.Dead && run.Members.Where((Member x) => x.Present && x.Connected).All((Member x) => !x.Dead), "⟦dr_travel_wait_alive⟧");
		Expedition.Require(!HasPending(run, 0L), "⟦dr_text_090⟧");
		Expedition.Require(WorldBoss(request.Stage), "⟦dr_error_073⟧");
		ExpeditionTravel.Select(run, request.Stage, request.Level);
		partyCircles.Remove(run.Id);
		Save();
		RemoveActors(run);
		PrepareArena(run);
		SendRunState(run);
		RiftReply riftReply = View(run, own.PlayerId, "select_level");
		riftReply.Message = "⟦dr_travel_selected⟧";
		plugin.Wire.Reply(sender, riftReply);
	}

	private void HealAtArch(long sender, RunState run, Member own, RiftRequest request)
	{
		RequireArch(sender, run, own, "heal");
		string key = run.Id + ":" + own.PlayerId;
		if (!healingCooldown.TryGetValue(key, out var value) || RiftWire.Now >= value)
		{
			healingCooldown[key] = RiftWire.Now + 1500;
			RiftReply riftReply = View(run, own.PlayerId, "heal");
			riftReply.Id = request.Id;
			riftReply.Message = NextLevelCircle.Encounter(run);
			plugin.Wire.Reply(sender, riftReply);
		}
	}

	private static void NearbyCargoObjects(Vector3 point, List<ZDO> buffer)
	{
		buffer.Clear();
		ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(point), new SimulationDistance(2, 0, classic: true), buffer);
	}

	private static bool CargoCandidate(GameObject prefab)
	{
		if ((bool)prefab && ((bool)prefab.GetComponent<Piece>() || (bool)prefab.GetComponent<ItemDrop>()) && !prefab.GetComponent<Character>() && !prefab.GetComponent<TombStone>() && !prefab.GetComponent<Ship>())
		{
			return !prefab.GetComponent<Vagon>();
		}
		return false;
	}

	private static void RequireCargoAuthority(ZDO zdo)
	{
		Expedition.Require(zdo.GetPrefab() == "DreadRifts_PackedFurniture".GetStableHashCode() || zdo.GetOwner() == 0L || zdo.GetOwner() == ZNet.GetUID(), "⟦dr_fortress_cargo_network_busy⟧");
	}

	private static void RequireSupportedCargo(GameObject prefab)
	{
		Expedition.Require(CargoCandidate(prefab) && !prefab.GetComponent<PrivateArea>() && !prefab.GetComponent<TeleportWorld>(), "⟦dr_fortress_cargo_unsupported⟧");
		Expedition.Require(prefab.GetComponentsInChildren<MonoBehaviour>(includeInactive: true).All((MonoBehaviour c) => !c || c.GetType().Assembly == typeof(Piece).Assembly || c.GetType().Assembly == typeof(MonoBehaviour).Assembly), "⟦dr_fortress_cargo_unsupported⟧");
	}

	private void CaptureFortressCargo(FortressRecord fort, Vector3 origin, float rotation)
	{
		List<ZDO> list = new List<ZDO>();
		NearbyCargoObjects(origin, list);
		List<FortressCargo> list2 = new List<FortressCargo>();
		Quaternion quaternion = Quaternion.Inverse(Quaternion.Euler(0f, rotation, 0f));
		foreach (ZDO item in list)
		{
			if (InFootprint(item.GetPosition(), origin, FortressAssets.Radius) && !(item.GetString("dr_fortress_id") == fort.Id) && item.GetPrefab() != "DreadRifts_PackedFurniture".GetStableHashCode())
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(item.GetPrefab());
				if (CargoCandidate(prefab))
				{
					RequireSupportedCargo(prefab);
					RequireCargoAuthority(item);
					string text = ((item.GetString("dr_cargo_fort") == fort.Id) ? item.GetString("dr_cargo_key") : "");
					list2.Add(new FortressCargo
					{
						Key = ((text.Length == 0) ? Guid.NewGuid().ToString("N") : text),
						NetworkId = RiftWire.Identity(item),
						Prefab = item.GetPrefab(),
						Source = RiftWire.Pos(item.GetPosition()),
						Local = RiftWire.Pos(quaternion * (item.GetPosition() - origin)),
						Angles = RiftWire.Pos((quaternion * item.GetRotation()).eulerAngles)
					});
				}
			}
		}
		fort.Cargo = list2;
		fort.CargoOrigin = RiftWire.Pos(origin);
		fort.CargoRotation = rotation;
		fort.CargoReady = true;
		fort.CargoStored = false;
		fort.CargoSealed = false;
	}

	private List<ZDO> ResolveFortressCargo(FortressRecord fort)
	{
		List<ZDO> list = new List<ZDO>();
		NearbyCargoObjects(RiftWire.Vec(fort.CargoOrigin ?? fort.Position), list);
		List<ZDO> list2 = new List<ZDO>();
		NearbyCargoObjects(RiftWire.Vec(fort.Position), list2);
		list.AddRange(list2);
		ZDO[] source = list.Distinct().ToArray();
		List<ZDO> list3 = new List<ZDO>();
		foreach (FortressCargo item in fort.Cargo)
		{
			ZDO[] array = source.Where((ZDO z) => z.GetString("dr_cargo_fort") == fort.Id && z.GetString("dr_cargo_key") == item.Key).ToArray();
			Expedition.Require(array.Length <= 1, "⟦dr_fortress_cargo_missing⟧");
			ZDO zDO = array.FirstOrDefault();
			if (zDO == null)
			{
				ZDO[] array2 = source.Where((ZDO z) => z.GetPrefab() == item.Prefab && Vector3.Distance(z.GetPosition(), RiftWire.Vec(item.Source)) < 0.05f && (z.GetString("dr_cargo_fort").Length == 0 || z.GetString("dr_cargo_fort") == fort.Id)).ToArray();
				Expedition.Require(array2.Length == 1, "⟦dr_fortress_cargo_missing⟧");
				zDO = array2[0];
			}
			Expedition.Require(!list3.Contains(zDO), "⟦dr_fortress_cargo_missing⟧");
			list3.Add(zDO);
		}
		return list3;
	}

	private void StoreFortressCargo(FortressRecord fort)
	{
		List<ZDO> objects = ResolveFortressCargo(fort);
		foreach (ZDO item in objects)
		{
			RequireCargoAuthority(item);
		}
		List<ZDO> list = new List<ZDO>();
		Vector3 origin = RiftWire.Vec(fort.CargoOrigin ?? fort.Position);
		NearbyCargoObjects(origin, list);
		Expedition.Require(fort.Phase == FortressPhase.Packed || list.Where((ZDO z) => InFootprint(z.GetPosition(), origin, FortressAssets.Radius) && z.GetString("dr_fortress_id") != fort.Id && CargoCandidate(ZNetScene.instance.GetPrefab(z.GetPrefab()))).All((ZDO z) => objects.Contains(z)), "⟦dr_fortress_cargo_changed⟧");
		for (int num = 0; num < objects.Count; num++)
		{
			ZDO zDO = objects[num];
			FortressCargo fortressCargo = fort.Cargo[num];
			zDO.SetOwner(ZNet.GetUID());
			zDO.Set("dr_cargo_fort", fort.Id);
			zDO.Set("dr_cargo_key", fortressCargo.Key);
			zDO.Set("dr_cargo_prefab", fortressCargo.Prefab);
			zDO.SetPrefab("DreadRifts_PackedFurniture".GetStableHashCode());
			zDO.Persistent = true;
			zDO.Distant = false;
			FortressCargoRuntime.Changed(zDO);
		}
		fort.CargoStored = true;
	}

	private bool RefreshCargoJournal(FortressRecord fort, Vector3 origin, float rotation)
	{
		List<ZDO> list = new List<ZDO>();
		NearbyCargoObjects(origin, list);
		if (list.Any((ZDO z) => z.GetString("dr_cargo_fort") == fort.Id && z.GetPrefab() == "DreadRifts_PackedFurniture".GetStableHashCode()))
		{
			return false;
		}
		FortressRecord fortressRecord = new FortressRecord
		{
			Id = fort.Id
		};
		CaptureFortressCargo(fortressRecord, origin, rotation);
		if (fort.CargoReady && fortressRecord.Cargo.Count == fort.Cargo.Count && fortressRecord.Cargo.All((FortressCargo c) => fort.Cargo.Any((FortressCargo old) => old.NetworkId == c.NetworkId && old.Prefab == c.Prefab && Vector3.Distance(RiftWire.Vec(old.Source), RiftWire.Vec(c.Source)) < 0.05f && Quaternion.Angle(Quaternion.Euler(RiftWire.Vec(old.Angles)), Quaternion.Euler(RiftWire.Vec(c.Angles))) < 0.5f)))
		{
			return false;
		}
		fort.Cargo = fortressRecord.Cargo;
		fort.CargoOrigin = fortressRecord.CargoOrigin;
		fort.CargoRotation = rotation;
		fort.CargoReady = true;
		Save();
		return true;
	}

	private void RestoreFortressCargo(FortressRecord fort)
	{
		List<ZDO> list = ResolveFortressCargo(fort);
		foreach (ZDO item in list)
		{
			RequireCargoAuthority(item);
		}
		foreach (FortressCargo item2 in fort.Cargo)
		{
			Expedition.Require(ZNetScene.instance.GetPrefab(item2.Prefab), "⟦dr_fortress_cargo_unsupported⟧");
		}
		RestoreCargoObjects(fort, list, fort.Cargo);
		fort.CargoStored = false;
	}

	private static void RestoreCargoObjects(FortressRecord fort, List<ZDO> objects, List<FortressCargo> entries)
	{
		Quaternion quaternion = Quaternion.Euler(0f, fort.Rotation, 0f);
		Vector3 vector = RiftWire.Vec(fort.Position);
		for (int i = 0; i < objects.Count; i++)
		{
			ZDO zDO = objects[i];
			FortressCargo fortressCargo = entries[i];
			ZNetView component = ZNetScene.instance.GetPrefab(fortressCargo.Prefab).GetComponent<ZNetView>();
			zDO.Set("dr_cargo_fort", fort.Id);
			zDO.Set("dr_cargo_key", fortressCargo.Key);
			zDO.Set("dr_cargo_prefab", fortressCargo.Prefab);
			zDO.SetOwner(ZNet.GetUID());
			zDO.SetPosition(vector + quaternion * RiftWire.Vec(fortressCargo.Local));
			zDO.SetRotation(quaternion * Quaternion.Euler(RiftWire.Vec(fortressCargo.Angles)));
			zDO.SetPrefab(fortressCargo.Prefab);
			zDO.Distant = component.m_distant;
			zDO.Set("dr_cargo_revision", fort.Revision);
			FortressCargoRuntime.Changed(zDO);
		}
	}

	private static bool SiteFootprint(Vector3 point, Vector3 centre, float radius)
	{
		if (Mathf.Abs(point.y - centre.y) < 512f)
		{
			return new Vector2(point.x - centre.x, point.z - centre.z).sqrMagnitude <= radius * radius;
		}
		return false;
	}

	private List<ZDO> SiteObjects(Vector3 position, string id)
	{
		List<ZDO> list = new List<ZDO>();
		NearbyCargoObjects(position, list);
		HashSet<ZDO> hashSet = new HashSet<ZDO>(list.Where((ZDO z) => SiteFootprint(z.GetPosition(), position, FortressAssets.Radius)));
		Collider[] array = Physics.OverlapBox(position, new Vector3(FortressAssets.Radius, 512f, FortressAssets.Radius), Quaternion.identity, -1, QueryTriggerInteraction.Ignore);
		foreach (Collider collider in array)
		{
			if ((bool)collider && SiteFootprint(collider.bounds.ClosestPoint(position), position, FortressAssets.Radius))
			{
				ZNetView componentInParent = collider.GetComponentInParent<ZNetView>();
				if ((bool)componentInParent && componentInParent.IsValid())
				{
					hashSet.Add(componentInParent.GetZDO());
				}
			}
		}
		return hashSet.Where((ZDO z) => z.GetString("dr_fortress_id") != id && z.GetString("dr_cargo_fort") != id && z.GetPrefab() != "DreadRifts_PackedFurniture".GetStableHashCode()).ToList();
	}

	private static bool ClearAtSite(ZDO zdo, GameObject prefab)
	{
		if ((bool)prefab && zdo.GetLong(ZDOVars.s_creator, 0L) == 0L && zdo.GetString("dr_fortress_id").Length == 0 && zdo.GetString("dr_cargo_fort").Length == 0 && !prefab.GetComponent<Piece>() && !prefab.GetComponent<Plant>() && !prefab.GetComponent<Character>() && !prefab.GetComponent<ItemDrop>() && !prefab.GetComponent<Container>() && !prefab.GetComponent<TombStone>() && !prefab.GetComponent<Ship>() && !prefab.GetComponent<Vagon>() && !prefab.GetComponent<ItemStand>() && !prefab.GetComponent<ArmorStand>() && !prefab.GetComponent<TerrainComp>() && !prefab.GetComponent<TerrainModifier>())
		{
			if (!prefab.GetComponent<TreeBase>() && !prefab.GetComponent<TreeLog>() && !prefab.GetComponent<MineRock>() && !prefab.GetComponent<MineRock5>() && !prefab.GetComponent<Pickable>())
			{
				return prefab.GetComponent<PickableItem>();
			}
			return true;
		}
		return false;
	}

	private void RequireSiteProtection(Vector3 position, long owner, string id, List<ZDO> objects)
	{
		foreach (KeyValuePair<long, long> session in sessions)
		{
			if (session.Value != owner && SiteFootprint(PlayerPosition(session.Key), position, FortressAssets.Radius))
			{
				throw new InvalidOperationException("⟦dr_fortress_players_inside⟧");
			}
		}
		foreach (ZDO @object in objects)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(@object.GetPrefab());
			if ((bool)prefab)
			{
				if ((bool)prefab.GetComponent<Player>())
				{
					ZNetView zNetView = ZNetScene.instance.FindInstance(@object);
					Player player = (zNetView ? zNetView.GetComponent<Player>() : null);
					Expedition.Require((bool)player && player.GetPlayerID() == owner, "⟦dr_fortress_players_inside⟧");
				}
				else
				{
					Expedition.Require(!prefab.GetComponent<PrivateArea>(), "⟦dr_fortress_protected_site⟧");
					Expedition.Require(@object.GetLong(ZDOVars.s_creator, 0L) == 0L && !prefab.GetComponent<Piece>() && !prefab.GetComponent<Container>() && !prefab.GetComponent<Plant>() && !prefab.GetComponent<TombStone>() && !prefab.GetComponent<Ship>() && !prefab.GetComponent<Vagon>() && !prefab.GetComponent<ItemStand>() && !prefab.GetComponent<ArmorStand>(), "⟦dr_fortress_buildings_inside⟧");
				}
			}
		}
		List<ZDO> list = new List<ZDO>();
		NearbyCargoObjects(position, list);
		foreach (ZDO item in list)
		{
			GameObject prefab2 = ZNetScene.instance.GetPrefab(item.GetPrefab());
			PrivateArea privateArea = (prefab2 ? prefab2.GetComponent<PrivateArea>() : null);
			if ((bool)privateArea && SiteFootprint(item.GetPosition(), position, FortressAssets.Radius + privateArea.m_radius))
			{
				throw new InvalidOperationException("⟦dr_fortress_protected_site⟧");
			}
		}
	}

	private bool ClearFortressSite(FortressRecord fort)
	{
		Expedition.Require(fort.Phase == FortressPhase.Building && !fort.SitePrepared, "⟦dr_fortress_busy⟧");
		Vector3 position = RiftWire.Vec(fort.Position);
		List<ZDO> list = SiteObjects(position, fort.Id);
		RequireSiteProtection(position, fort.Owner, fort.Id, list);
		ZDO[] array = list.Where((ZDO z) => ClearAtSite(z, ZNetScene.instance.GetPrefab(z.GetPrefab()))).Take(24).ToArray();
		ZDO[] array2 = array;
		for (int num = 0; num < array2.Length; num++)
		{
			RemoveNetworkObject(array2[num]);
		}
		if (array.Length != 0)
		{
			FortressNotice(fort, "⟦dr_fortress_clearing⟧");
			return false;
		}
		return true;
	}

	internal bool WaitingForFortressSupport(Vector3 point)
	{
		if (world == null)
		{
			return false;
		}
		foreach (FortressRecord fortress in world.Fortresses)
		{
			if (fortress.Phase == FortressPhase.Recovering && InFootprint(point, RiftWire.Vec(fortress.Position), FortressAssets.Radius))
			{
				ZDO zDO = RiftWire.Find(fortress.NetworkId);
				ZNetView zNetView = ((zDO == null) ? null : ZNetScene.instance.FindInstance(zDO));
				FortressRuntime fortressRuntime = (zNetView ? zNetView.GetComponent<FortressRuntime>() : null);
				if (!fortressRuntime || !fortressRuntime.IsBuilt)
				{
					return true;
				}
			}
		}
		return false;
	}

	private bool EnsureFortressRoot(FortressRecord fort)
	{
		ZDO zDO = RiftWire.Find(fort.NetworkId);
		if (zDO != null)
		{
			Expedition.Require(zDO.GetPrefab() == "DreadRifts_Fortress".GetStableHashCode() && zDO.GetString("dr_fortress_id") == fort.Id && zDO.GetInt("dr_fortress_revision") == fort.Revision, "⟦dr_fortress_busy⟧");
		}
		else
		{
			zDO = CreateNetworkObject("DreadRifts_Fortress", RiftWire.Vec(fort.Position));
			zDO.SetRotation(Quaternion.Euler(0f, fort.Rotation, 0f));
			zDO.Set("dr_fortress_id", fort.Id);
			zDO.Set("dr_fortress_run", fort.Run);
			zDO.Set("dr_fortress_owner", fort.Owner);
			zDO.Set("dr_fortress_revision", fort.Revision);
			fort.NetworkId = RiftWire.Identity(zDO);
			Save();
		}
		ZNetView zNetView = ZNetScene.instance.FindInstance(zDO);
		if (!zNetView)
		{
			GameObject gameObject = (GameObject)AccessTools.Method(typeof(ZNetScene), "CreateObject").Invoke(ZNetScene.instance, new object[1] { zDO });
			zNetView = (gameObject ? gameObject.GetComponent<ZNetView>() : null);
		}
		FortressRuntime fortressRuntime = (zNetView ? zNetView.GetComponent<FortressRuntime>() : null);
		if ((bool)fortressRuntime)
		{
			return fortressRuntime.IsBuilt;
		}
		return false;
	}

	private void RecoverFortress(FortressRecord fort)
	{
		if (!EnsureFortressRoot(fort))
		{
			return;
		}
		ZDO[] source = (from z in RiftWire.NetworkObjects()
			where z.GetString("dr_cargo_fort") == fort.Id
			select z).ToArray();
		List<ZDO> objects = new List<ZDO>();
		List<FortressCargo> list = new List<FortressCargo>();
		foreach (ZDO item in source.Where((ZDO z) => z.GetPrefab() == "DreadRifts_PackedFurniture".GetStableHashCode()))
		{
			string key = item.GetString("dr_cargo_key");
			FortressCargo[] array = fort.Cargo.Where((FortressCargo c) => c.Key == key && key.Length > 0).ToArray();
			Expedition.Require(array.Length == 1 && source.Count((ZDO z) => z.GetString("dr_cargo_key") == key) == 1 && item.GetInt("dr_cargo_prefab") == array[0].Prefab, "⟦dr_fortress_cargo_missing⟧");
			RequireCargoAuthority(item);
			GameObject prefab = ZNetScene.instance.GetPrefab(array[0].Prefab);
			Expedition.Require((bool)prefab && (bool)prefab.GetComponent<ZNetView>(), "⟦dr_fortress_cargo_unsupported⟧");
			objects.Add(item);
			list.Add(array[0]);
		}
		RestoreCargoObjects(fort, objects, list);
		fort.CargoStored = false;
		fort.SitePrepared = true;
		fort.Phase = FortressPhase.Placed;
		fortressTerrainSteps.Remove(fort.Id);
		SaveWarehouseData(() =>
		{
			plugin.LogInfo("Fortress recovery completed without clearance or terrain edits; archived objects restored=" + objects.Count + " fortress=" + fort.Id);
			FortressNotice(fort, "⟦dr_fortress_done⟧", done: true);
		});
	}

	private void FortressNotice(FortressRecord fort, string message, bool done = false)
	{
		if (done || !fortressNotices.TryGetValue(fort.Id, out var value) || !(Time.unscaledTime < value))
		{
			fortressNotices[fort.Id] = Time.unscaledTime + 10f;
			long num = PeerFor(fort.Owner);
			if (num != 0L)
			{
				plugin.Wire.Reply(num, new RiftReply
				{
					Command = (done ? "fortress_done" : "fortress_wait"),
					Message = message,
					WorldId = world.WorldId,
					Revision = world.Revision
				});
			}
		}
	}

	private FortressRecord OwnedFortress(RunState run, Member own, string id)
	{
		FortressRecord fortressRecord = world.Fortresses.FirstOrDefault((FortressRecord f) => f.Id == id && f.Run == run.Id);
		Expedition.Require(fortressRecord != null && fortressRecord.Owner == own.PlayerId, "⟦dr_fortress_owner_only⟧");
		return fortressRecord;
	}

	private bool RepeatFortress(long sender, RunState run, Member own, RiftRequest request, TransferKind kind)
	{
		Transfer transfer = run.Transfers.FirstOrDefault((Transfer t) => t.Id == request.Id);
		if (transfer == null)
		{
			return false;
		}
		Expedition.Require(transfer.PlayerId == own.PlayerId && transfer.Kind == kind, "⟦dr_upgrade_invalid⟧");
		ReplyTransfer(sender, run, own.PlayerId, transfer);
		return true;
	}

	private void PrepareFortress(long sender, RunState run, Member own, RiftRequest request)
	{
		if (!RepeatFortress(sender, run, own, request, TransferKind.FortressPlace))
		{
			Expedition.Require(!HasPending(run, own.PlayerId) && !own.Present && !own.Dead, "⟦dr_fortress_outside⟧");
			ItemDrop.ItemData itemData = NativeItems.Decode(request.Item);
			string id = FortressAssets.Data(itemData, "dr_fortress_id");
			Expedition.Require(FortressAssets.IsBlueprint(itemData) && itemData.m_stack == 1 && FortressAssets.Data(itemData, "dr_fortress_run") == run.Id && FortressAssets.Data(itemData, "dr_fortress_owner") == own.PlayerId.ToString() && run.ShopReceipts.Any((ShopReceipt r) => r.Id == id && r.Player == own.PlayerId && r.Product == "fortress"), "⟦dr_fortress_invalid⟧");
			FortressAssets.EnsureTemplate();
			FortressRecord fortressRecord = world.Fortresses.FirstOrDefault((FortressRecord f) => f.Id == id);
			Expedition.Require(fortressRecord == null || (fortressRecord.Owner == own.PlayerId && fortressRecord.Run == run.Id && fortressRecord.Phase == FortressPhase.Packed && fortressRecord.PendingTransfer.Length == 0), "⟦dr_fortress_busy⟧");
			Vector3 value = ValidateFortressTarget(sender, own.PlayerId, request, id);
			if (fortressRecord == null)
			{
				fortressRecord = new FortressRecord
				{
					Id = id,
					Run = run.Id,
					Owner = own.PlayerId
				};
				world.Fortresses.Add(fortressRecord);
			}
			Transfer transfer = new Transfer
			{
				Id = request.Id,
				Kind = TransferKind.FortressPlace,
				PlayerId = own.PlayerId,
				FortressId = fortressRecord.Id,
				Item = request.Item.Copy(),
				Placement = RiftWire.Pos(value),
				Rotation = request.Amount,
				CreatedAtMs = RiftWire.Now
			};
			fortressRecord.PendingTransfer = transfer.Id;
			run.Transfers.Add(transfer);
			SaveWarehouseTransfer(sender, run, own.PlayerId, transfer);
		}
	}

	private void RequirePylon(long sender, FortressRecord fort, int revision)
	{
		Expedition.Require(fort.Phase == FortressPhase.Placed && fort.PendingTransfer.Length == 0 && fort.Revision == revision, "⟦dr_fortress_busy⟧");
		Expedition.Require(InFootprint(PlayerPosition(sender), RiftWire.Vec(fort.Position), 4f), "⟦dr_fortress_near_pylon⟧");
	}

	private void PackFortress(long sender, RunState run, Member own, RiftRequest request)
	{
		if (!RepeatFortress(sender, run, own, request, TransferKind.FortressPack))
		{
			FortressRecord fortressRecord = OwnedFortress(run, own, request.EntryId);
			RequirePylon(sender, fortressRecord, request.Number);
			Expedition.Require(!HasPending(run, own.PlayerId), "⟦dr_text_197⟧");
			FortressAssets.EnsureTemplate();
			RequireFortressEmpty(fortressRecord);
			fortressRecord.CargoReady = false;
			Transfer transfer = new Transfer
			{
				Id = request.Id,
				PlayerId = own.PlayerId,
				Kind = TransferKind.FortressPack,
				FortressId = fortressRecord.Id,
				Item = FortressAssets.Blueprint(fortressRecord.Owner, fortressRecord.Run, fortressRecord.Id),
				CreatedAtMs = RiftWire.Now
			};
			fortressRecord.PendingTransfer = transfer.Id;
			run.Transfers.Add(transfer);
			SaveWarehouseTransfer(sender, run, own.PlayerId, transfer);
		}
	}

	private void MoveFortress(long sender, RunState run, Member own, RiftRequest request)
	{
		FortressRecord fortressRecord = OwnedFortress(run, own, request.EntryId);
		if (fortressRecord.LastMove == request.Id)
		{
			ReplyFortress(sender, fortressRecord, request.Id);
			return;
		}
		if (!request.Flag)
		{
			RequirePylon(sender, fortressRecord, request.Number);
			RequireFortressEmpty(fortressRecord);
			fortressRecord.MovePermit = request.Id;
			fortressRecord.MovePermitUntil = RiftWire.Now + 1800000;
			Save();
			ReplyFortress(sender, fortressRecord, request.Id, "fortress_preview");
			return;
		}
		Expedition.Require(fortressRecord.MovePermit == request.Id && fortressRecord.MovePermitUntil >= RiftWire.Now && fortressRecord.Phase == FortressPhase.Placed && fortressRecord.PendingTransfer.Length == 0 && fortressRecord.Revision == request.Number, "⟦dr_fortress_busy⟧");
		RequireFortressEmpty(fortressRecord);
		Vector3 value = ValidateFortressTarget(sender, own.PlayerId, request, fortressRecord.Id);
		Expedition.Require(Vector2.Distance(new Vector2(value.x, value.z), new Vector2(fortressRecord.Position.X, fortressRecord.Position.Z)) > FortressAssets.Radius * 2f + 2f, "⟦dr_fortress_overlap⟧");
		CaptureFortressCargo(fortressRecord, RiftWire.Vec(fortressRecord.Position), fortressRecord.Rotation);
		fortressRecord.OldNetworkId = fortressRecord.NetworkId;
		fortressRecord.OldPosition = fortressRecord.Position.Copy();
		fortressRecord.NetworkId = "";
		fortressRecord.Position = RiftWire.Pos(value);
		fortressRecord.Rotation = request.Amount;
		fortressRecord.Revision++;
		fortressRecord.SitePrepared = false;
		fortressRecord.PlacementProtocol = 1;
		fortressRecord.Phase = FortressPhase.Building;
		fortressRecord.LastMove = request.Id;
		fortressRecord.MovePermit = "";
		Save();
		ReplyFortress(sender, fortressRecord, request.Id);
	}

	private void ReplyFortress(long sender, FortressRecord fort, string id, string command = "fortress_accepted")
	{
		plugin.Wire.Reply(sender, new RiftReply
		{
			Command = command,
			Id = id,
			WorldId = world.WorldId,
			Revision = world.Revision,
			Fortress = new FortressRecord
			{
				Id = fort.Id,
				Run = fort.Run,
				Owner = fort.Owner,
				Revision = fort.Revision,
				Phase = fort.Phase,
				Position = fort.Position.Copy(),
				Rotation = fort.Rotation
			}
		});
	}

	private void FortressDoor(long sender, RunState run, Member own, RiftRequest request)
	{
		FortressRecord fortressRecord = OwnedFortress(run, own, request.EntryId);
		Expedition.Require(fortressRecord.Phase == FortressPhase.Placed && fortressRecord.Revision == request.Number, "⟦dr_fortress_busy⟧");
		Expedition.Require(request.GateId == "0" || request.GateId == "1", "⟦dr_fortress_near_gate⟧");
		int index = ((!(request.GateId == "0")) ? 1 : 0);
		ZDO zDO = RiftWire.Find(fortressRecord.NetworkId);
		Vector3 player = PlayerPosition(sender);
		Vector3 origin = RiftWire.Vec(fortressRecord.Position);
		Quaternion rotation = Quaternion.Euler(0f, fortressRecord.Rotation, 0f);
		bool flag = new int[2] { -1, 1 }.Any((int side) => Vector3.Distance(origin + rotation * FortressAssets.GateControlPosition(index, side), player) < 5f);
		Expedition.Require((zDO != null) & flag, "⟦dr_fortress_near_gate⟧");
		zDO.SetOwner(ZNet.GetUID());
		zDO.Set(FortressAssets.GateStateKey(index), !FortressAssets.GateIsOpen(zDO, index));
	}

	private Vector3 ValidateFortressTarget(long sender, long owner, RiftRequest request, string id)
	{
		Expedition.Require(request.Position != null && BiomeTerrain.Finite(RiftWire.Vec(request.Position)) && !float.IsNaN(request.Amount) && !float.IsInfinity(request.Amount), "⟦dr_fortress_site⟧");
		Vector3 position = RiftWire.Vec(request.Position);
		Expedition.Require(Vector3.Distance(PlayerPosition(sender), position) <= 45f && position.y < 3000f && position.y > ZoneSystem.instance.m_waterLevel + 0.5f, "⟦dr_fortress_site⟧");
		Expedition.Require(BiomeTerrain.Prepare(position, FortressAssets.Radius + 20f), "⟦dr_fortress_loading⟧");
		Expedition.Require(world.Runs.SelectMany((RunState r) => r.ArenaSites).All((ArenaSite s) => Vector3.Distance(RiftWire.Vec(s.Origin), position) > FortressAssets.Radius + 45f), "⟦dr_fortress_site⟧");
		Expedition.Require(world.Fortresses.Where((FortressRecord f) => f.Id != id && f.Phase != FortressPhase.Packed).All((FortressRecord f) => Vector3.Distance(RiftWire.Vec(f.Position), position) > FortressAssets.Radius * 2f + 2f), "⟦dr_fortress_overlap⟧");
		RequireSiteProtection(position, owner, id, SiteObjects(position, id));
		return position;
	}

	private void RequireFortressEmpty(FortressRecord fort)
	{
		RequireClearFootprint(RiftWire.Vec(fort.Position), fort.Owner, fort.Id, placement: false);
	}

	private void RequireClearFootprint(Vector3 position, long owner, string id, bool placement)
	{
		FortressAssets.EnsureTemplate();
		float radius = FortressAssets.Radius;
		foreach (KeyValuePair<long, long> session in sessions)
		{
			if (session.Value != owner && InFootprint(PlayerPosition(session.Key), position, radius))
			{
				throw new InvalidOperationException("⟦dr_fortress_players_inside⟧");
			}
		}
		Collider[] array = Physics.OverlapBox(position + Vector3.up * 8f, new Vector3(radius, 16f, radius), Quaternion.identity, -1, QueryTriggerInteraction.Ignore);
		foreach (Collider collider in array)
		{
			if (!collider || !InFootprint(collider.bounds.ClosestPoint(position), position, radius))
			{
				continue;
			}
			FortressRuntime componentInParent = collider.GetComponentInParent<FortressRuntime>();
			if (((bool)componentInParent && (bool)componentInParent.View && componentInParent.View.IsValid() && componentInParent.View.GetZDO().GetString("dr_fortress_id") == id) || (bool)collider.GetComponentInParent<Heightmap>())
			{
				continue;
			}
			Player componentInParent2 = collider.GetComponentInParent<Player>();
			if ((bool)componentInParent2)
			{
				Expedition.Require(componentInParent2.GetPlayerID() == owner, "⟦dr_fortress_players_inside⟧");
				continue;
			}
			if (!placement && (bool)collider.GetComponentInParent<Character>())
			{
				throw new InvalidOperationException("⟦dr_fortress_creatures_inside⟧");
			}
			if (!placement && ((bool)collider.GetComponentInParent<Ship>() || (bool)collider.GetComponentInParent<Vagon>() || (bool)collider.GetComponentInParent<TombStone>()))
			{
				throw new InvalidOperationException("⟦dr_fortress_cargo_unsupported⟧");
			}
			if ((bool)collider.GetComponentInParent<ItemDrop>() || (bool)collider.GetComponentInParent<Piece>())
			{
				if (placement)
				{
					throw new InvalidOperationException("⟦dr_fortress_buildings_inside⟧");
				}
				ZNetView componentInParent3 = collider.GetComponentInParent<ZNetView>();
				Expedition.Require((bool)componentInParent3 && componentInParent3.IsValid(), "⟦dr_fortress_cargo_unsupported⟧");
				RequireSupportedCargo(ZNetScene.instance.GetPrefab(componentInParent3.GetZDO().GetPrefab()));
			}
			else if (placement && !collider.GetComponentInParent<Character>())
			{
				throw new InvalidOperationException("⟦dr_fortress_obstacle⟧");
			}
		}
		NearbyCargoObjects(position, fortressNearby);
		foreach (ZDO item in fortressNearby)
		{
			if (!InFootprint(item.GetPosition(), position, radius) || item.GetString("dr_fortress_id") == id)
			{
				continue;
			}
			GameObject prefab = ZNetScene.instance.GetPrefab(item.GetPrefab());
			Expedition.Require(prefab, "⟦dr_fortress_cargo_unsupported⟧");
			if (item.GetPrefab() == "DreadRifts_PackedFurniture".GetStableHashCode() || (bool)prefab.GetComponent<Player>())
			{
				continue;
			}
			if (!placement && ((bool)prefab.GetComponent<Ship>() || (bool)prefab.GetComponent<Vagon>() || (bool)prefab.GetComponent<TombStone>()))
			{
				throw new InvalidOperationException("⟦dr_fortress_cargo_unsupported⟧");
			}
			if (!placement && (bool)prefab.GetComponent<Character>())
			{
				throw new InvalidOperationException("⟦dr_fortress_creatures_inside⟧");
			}
			if ((bool)prefab.GetComponent<ItemDrop>() || (bool)prefab.GetComponent<Piece>())
			{
				if (placement)
				{
					throw new InvalidOperationException("⟦dr_fortress_buildings_inside⟧");
				}
				RequireSupportedCargo(prefab);
				RequireCargoAuthority(item);
				continue;
			}
			if (placement && ((bool)prefab.GetComponent<TreeBase>() || (bool)prefab.GetComponent<TreeLog>() || (bool)prefab.GetComponent<Destructible>()))
			{
				throw new InvalidOperationException("⟦dr_fortress_obstacle⟧");
			}
			if (!prefab.GetComponent<PrivateArea>())
			{
				continue;
			}
			throw new InvalidOperationException("⟦dr_fortress_obstacle⟧");
		}
	}

	private static bool InFootprint(Vector3 point, Vector3 origin, float radius)
	{
		if (Mathf.Abs(point.y - origin.y) < 35f)
		{
			return new Vector2(point.x - origin.x, point.z - origin.z).sqrMagnitude < radius * radius;
		}
		return false;
	}

	private void SettleFortressTransfer(RunState run, Transfer transfer, bool cancelled)
	{
		if (transfer.Kind != TransferKind.FortressPlace && transfer.Kind != TransferKind.FortressPack)
		{
			return;
		}
		FortressRecord fortressRecord = world.Fortresses.First((FortressRecord f) => f.Id == transfer.FortressId && f.Run == run.Id);
		if (fortressRecord.PendingTransfer != transfer.Id)
		{
			return;
		}
		fortressRecord.PendingTransfer = "";
		if (!cancelled)
		{
			if (transfer.Kind == TransferKind.FortressPlace)
			{
				fortressRecord.Position = transfer.Placement.Copy();
				fortressRecord.Rotation = transfer.Rotation;
				fortressRecord.Revision++;
				fortressRecord.SitePrepared = false;
				fortressRecord.PlacementProtocol = 1;
				fortressRecord.Phase = FortressPhase.Building;
			}
			else
			{
				fortressRecord.Phase = FortressPhase.Packing;
			}
		}
	}

	private void TickFortresses()
	{
		if (Time.unscaledTime < nextFortress)
		{
			return;
		}
		nextFortress = Time.unscaledTime + 0.25f;
		FortressRecord[] array = world.Fortresses.Where((FortressRecord f) => f.Phase == FortressPhase.Building || f.Phase == FortressPhase.Packing || f.Phase == FortressPhase.Recovering).ToArray();
		if (array.Length == 0)
		{
			return;
		}
		FortressRecord fort = array[(fortressTurn++ & 0x7FFFFFFF) % array.Length];
		try
		{
			FortressAssets.EnsureTemplate();
			Vector3 vector = RiftWire.Vec(fort.Position);
			if (!BiomeTerrain.Prepare(vector, FortressAssets.Radius + 20f))
			{
				FortressNotice(fort, "⟦dr_fortress_terrain_wait⟧");
				return;
			}
			if (fort.Phase == FortressPhase.Recovering)
			{
				RecoverFortress(fort);
				return;
			}
			if (fort.Phase == FortressPhase.Packing)
			{
				RequireFortressEmpty(fort);
				if (!fort.CargoReady)
				{
					CaptureFortressCargo(fort, vector, fort.Rotation);
					Save();
					return;
				}
				if (!fort.CargoSealed)
				{
					if (!RefreshCargoJournal(fort, vector, fort.Rotation))
					{
						fort.CargoSealed = true;
						Save();
					}
					return;
				}
				if (!fort.CargoStored)
				{
					StoreFortressCargo(fort);
				}
				fort.Phase = FortressPhase.Packed;
				string network = fort.NetworkId;
				fort.NetworkId = "";
				SaveWarehouseData(() =>
				{
					ZDO zDO = RiftWire.Find(network);
					if (zDO != null)
					{
						RemoveNetworkObject(zDO);
					}
					FortressNotice(fort, "⟦dr_fortress_packed⟧", done: true);
				});
				return;
			}
			if (fort.OldPosition != null)
			{
				if (!BiomeTerrain.Prepare(RiftWire.Vec(fort.OldPosition), FortressAssets.Radius))
				{
					FortressNotice(fort, "⟦dr_fortress_terrain_wait⟧");
					return;
				}
				RequireClearFootprint(RiftWire.Vec(fort.OldPosition), fort.Owner, fort.Id, placement: false);
				if (!fort.CargoSealed)
				{
					if (!RefreshCargoJournal(fort, RiftWire.Vec(fort.OldPosition), fort.CargoRotation))
					{
						fort.CargoSealed = true;
						Save();
					}
					return;
				}
				if (!fort.CargoStored)
				{
					StoreFortressCargo(fort);
				}
			}
			if (!fort.SitePrepared)
			{
				if (!ClearFortressSite(fort))
				{
					return;
				}
				List<Heightmap> list = new List<Heightmap>();
				Heightmap.FindHeightmap(vector, FortressAssets.Radius, list);
				if (list.Count == 0)
				{
					FortressNotice(fort, "⟦dr_fortress_terrain_wait⟧");
					return;
				}
				list = (from m in list
					orderby m.transform.position.x, m.transform.position.z
					select m).ToList();
				fortressTerrainSteps.TryGetValue(fort.Id, out var value);
				if (value < list.Count)
				{
					Heightmap map = list[value];
					TerrainComp terrainComp = FortressTerrainCompiler(map);
					if (!terrainComp)
					{
						FortressNotice(fort, "⟦dr_fortress_terrain_wait⟧");
						return;
					}
					ZNetView component = terrainComp.GetComponent<ZNetView>();
					if (!component || !component.IsValid())
					{
						FortressNotice(fort, "⟦dr_fortress_terrain_wait⟧");
						return;
					}
					component.ClaimOwnership();
					if (!component.IsOwner())
					{
						FortressNotice(fort, "⟦dr_fortress_terrain_wait⟧");
						return;
					}
					FortressFoundation.Level(terrainComp, map, vector, FortressAssets.Radius);
					fortressTerrainSteps[fort.Id] = value + 1;
				}
				else
				{
					fort.SitePrepared = true;
					Save();
				}
			}
			else
			{
				if (!EnsureFortressRoot(fort))
				{
					return;
				}
				if (fort.CargoStored)
				{
					RestoreFortressCargo(fort);
				}
				string old = fort.OldNetworkId;
				fort.OldNetworkId = "";
				fort.OldPosition = null;
				fort.Phase = FortressPhase.Placed;
				fortressTerrainSteps.Remove(fort.Id);
				SaveWarehouseData(() =>
				{
					ZDO zDO = RiftWire.Find(old);
					if (zDO != null)
					{
						RemoveNetworkObject(zDO);
					}
					FortressNotice(fort, "⟦dr_fortress_done⟧", done: true);
				});
			}
		}
		catch (InvalidOperationException ex)
		{
			nextFortress = Time.unscaledTime + 3f;
			FortressNotice(fort, ex.Message);
		}
		catch (Exception error)
		{
			nextFortress = Time.unscaledTime + 3f;
			FortressNotice(fort, "⟦dr_fortress_terrain_failed⟧");
			if (!fortressErrors.TryGetValue(fort.Id, out var value2) || Time.unscaledTime >= value2)
			{
				fortressErrors[fort.Id] = Time.unscaledTime + 30f;
				plugin.Fail(error);
			}
		}
	}

	private TerrainComp FortressTerrainCompiler(Heightmap map)
	{
		TerrainComp terrainComp = TerrainComp.FindTerrainCompiler(map.transform.position);
		if ((bool)terrainComp)
		{
			return terrainComp;
		}
		NearbyCargoObjects(map.transform.position, fortressNearby);
		int prefab = map.m_terrainCompilerPrefab.name.GetStableHashCode();
		ZDO zDO = fortressNearby.FirstOrDefault((ZDO z) => z.GetPrefab() == prefab && Vector3.Distance(z.GetPosition(), map.transform.position) < 1f);
		if (zDO == null)
		{
			return map.GetAndCreateTerrainCompiler();
		}
		ZNetView zNetView = ZNetScene.instance.FindInstance(zDO);
		GameObject gameObject = (zNetView ? zNetView.gameObject : ((GameObject)AccessTools.Method(typeof(ZNetScene), "CreateObject").Invoke(ZNetScene.instance, new object[1] { zDO })));
		if (!gameObject)
		{
			return null;
		}
		return gameObject.GetComponent<TerrainComp>();
	}

	private void RebindFortresses()
	{
		fortressTerrainSteps.Clear();
		fortressNotices.Clear();
		fortressErrors.Clear();
		nextFortress = 0f;
		ZDO[] source = RiftWire.NetworkObjects().ToArray();
		ZDO[] source2 = source.Where((ZDO z) => z.GetPrefab() == "DreadRifts_Fortress".GetStableHashCode()).ToArray();
		foreach (FortressRecord fort in world.Fortresses)
		{
			ZDO zDO = source2.FirstOrDefault((ZDO z) => z.GetString("dr_fortress_id") == fort.Id && z.GetInt("dr_fortress_revision") == fort.Revision);
			ZDO zDO2 = source2.FirstOrDefault((ZDO z) => z.GetString("dr_fortress_id") == fort.Id && z.GetInt("dr_fortress_revision") == fort.Revision - 1);
			fort.NetworkId = ((zDO == null) ? "" : RiftWire.Identity(zDO));
			fort.OldNetworkId = ((zDO2 == null || fort.OldPosition == null) ? "" : RiftWire.Identity(zDO2));
			bool flag = source.Any((ZDO z) => z.GetPrefab() == "DreadRifts_PackedFurniture".GetStableHashCode() && z.GetString("dr_cargo_fort") == fort.Id);
			bool flag2 = fort.Phase == FortressPhase.Building && fort.PlacementProtocol == 0 && fort.OldPosition == null && (zDO != null || (fort.CargoReady && fort.CargoStored));
			if ((fort.Phase == FortressPhase.Placed && ((zDO == null) | flag)) | flag2)
			{
				fort.Phase = FortressPhase.Recovering;
				fort.SitePrepared = true;
				plugin.LogInfo("Fortress recovery queued without site clearance: " + fort.Id);
			}
			if (fort.Phase == FortressPhase.Placed)
			{
				fort.SitePrepared = true;
			}
			if (fort.Phase == FortressPhase.Packed && fort.CargoReady && (zDO != null || zDO2 != null))
			{
				fort.Phase = FortressPhase.Packing;
				fort.CargoStored = false;
				fort.CargoSealed = true;
			}
		}
	}

	private void BeginLootCollection(RunState run)
	{
		string item = NextLevelCircle.Encounter(run);
		if (!run.ClearedLootRounds.Contains(item))
		{
			run.ClearedLootRounds.Add(item);
		}
		run.LootSettled = false;
		run.LootCollectAfterMs = RiftWire.Now + 1500;
		run.CircleEndsAtMs = 0L;
	}

	private LootIndex IndexLoot(RunState run)
	{
		if (!lootIndexes.TryGetValue(run.Id, out var value) || value.Run != run || value.Entries.Count != run.ArenaLoot.Count)
		{
			value = new LootIndex
			{
				Run = run
			};
			lootIndexes[run.Id] = value;
			foreach (ArenaLootEntry item in run.ArenaLoot)
			{
				value.Entries[item.Id] = item;
				if (!item.Stored)
				{
					value.Pending.Add(item);
				}
			}
		}
		return value;
	}

	private void TickArenaLoot()
	{
		if (Time.unscaledTime < nextLootTick)
		{
			return;
		}
		nextLootTick = Time.unscaledTime + 0.25f;
		List<RunState> updated = new List<RunState>();
		List<ZDO> remove = new List<ZDO>();
		foreach (RunState run in world.Runs)
		{
			ArenaSite arenaSite = ArenaSites.Current(run);
			if (arenaSite == null || !run.Members.Any((Member m) => m.Present && m.Connected))
			{
				continue;
			}
			RiftWire.NearbyObjects(RiftWire.Vec(arenaSite.Origin), nearbyLootObjects);
			LootIndex lootIndex = IndexLoot(run);
			bool flag = false;
			bool flag2 = false;
			foreach (ZDO nearbyLootObject in nearbyLootObjects)
			{
				if (nearbyLootObject.GetString("dr_loot_run") != run.Id || nearbyLootObject.GetBool("dr_player_drop"))
				{
					continue;
				}
				string text = nearbyLootObject.GetString("dr_loot_id");
				string text2 = nearbyLootObject.GetString("dr_loot_round");
				if (text.Length == 0)
				{
					continue;
				}
				if (lootIndex.Entries.TryGetValue(text, out var value))
				{
					if (value.Stored)
					{
						remove.Add(nearbyLootObject);
					}
					continue;
				}
				string text3 = nearbyLootObject.GetString("dr_loot_payload");
				if (text3.Length == 0)
				{
					flag2 = true;
					continue;
				}
				string text4 = nearbyLootObject.GetString("dr_loot_actor");
				bool flag3;
				if (text4 == "environment")
				{
					Vector3 vector = nearbyLootObject.GetPosition() - RiftWire.Vec(arenaSite.Origin);
					flag3 = (text2 == NextLevelCircle.Encounter(run) || run.ClearedLootRounds.Contains(text2)) && vector.x * vector.x + vector.z * vector.z <= 1024f && vector.y >= -2f && vector.y <= 30f;
					if (flag3 && !run.LootSources.Contains(text2 + "|" + text4))
					{
						run.LootSources.Add(text2 + "|" + text4);
					}
				}
				else
				{
					flag3 = run.LootSources.Contains(text2 + "|" + text4);
				}
				if (!flag3)
				{
					flag2 = true;
					continue;
				}
				ItemPayload itemPayload = DataCodec.Decode<ItemPayload>(text3, "⟦dr_error_087⟧");
				Expedition.Require(itemPayload.Prefab.GetStableHashCode() == nearbyLootObject.GetPrefab(), "⟦dr_error_109⟧");
				RoundLoot.Record(run, text, text2, RiftWire.Pos(nearbyLootObject.GetPosition()), itemPayload);
				value = run.ArenaLoot[run.ArenaLoot.Count - 1];
				lootIndex.Entries.Add(text, value);
				lootIndex.Pending.Add(value);
				remove.Add(nearbyLootObject);
				flag = true;
			}
			if (lootIndex.Pending.Count > 0)
			{
				run.LootOrigins = (from x in lootIndex.Pending.Take(8)
					select x.Origin.Copy()).ToList();
				run.LootCollectedUnits = RoundLoot.StorePending(run, lootIndex.Pending);
				lootIndex.Pending.Clear();
				run.LootCollectedAtMs = RiftWire.Now;
				flag = true;
				if (!run.LootSettled)
				{
					run.LootCollectAfterMs = Math.Max(run.LootCollectAfterMs, RiftWire.Now + 1000);
				}
			}
			if ((run.Phase == RunPhase.Intermission || run.Phase == RunPhase.Complete || (run.Phase == RunPhase.Paused && run.PhaseBeforePause == RunPhase.Intermission)) && RiftWire.Now >= run.LootCollectAfterMs && !flag2)
			{
				if (!run.LootSettled)
				{
					run.LootSettled = true;
					flag = true;
					run.LootSummaryEncounter = NextLevelCircle.Encounter(run);
					run.LootSummaryUnits = run.ArenaLoot.Where((ArenaLootEntry x) => x.Stored && x.Encounter == run.LootSummaryEncounter).Sum((ArenaLootEntry x) => x.Item.Quantity);
					run.LootSummaryAtMs = RiftWire.Now;
				}
				if (run.Level == 10 && run.Stage + 1 == StageCatalog.Stages.Length && run.Phase == RunPhase.Intermission)
				{
					run.Phase = RunPhase.Complete;
					flag = true;
				}
			}
			if (flag)
			{
				updated.Add(run);
			}
		}
		if (updated.Count > 0)
		{
			SaveWarehouseData(() =>
			{
				foreach (RunState item in updated)
				{
					SendRunState(item);
				}
				foreach (ZDO item2 in remove)
				{
					RemoveNetworkObject(item2);
				}
			});
			return;
		}
		foreach (ZDO item3 in remove)
		{
			RemoveNetworkObject(item3);
		}
	}

	private static string PulseKey(RunState run, long player)
	{
		return run.Id + ":" + player;
	}

	private void ReceiveCirclePresence(RunState run, Member member, RiftRequest request)
	{
		if (member.Present && member.Connected && !(request.Encounter != PartyCircle.Token(run)))
		{
			circlePulses[PulseKey(run, member.PlayerId)] = new CirclePulse
			{
				Token = request.Encounter,
				At = RiftWire.Now,
				Eligible = request.Flag
			};
		}
	}

	private void TickPartyCircles()
	{
		if (Time.unscaledTime < nextCircleTick)
		{
			return;
		}
		nextCircleTick = Time.unscaledTime + 0.1f;
		long now = RiftWire.Now;
		foreach (RunState run in world.Runs)
		{
			if (!partyCircles.TryGetValue(run.Id, out var value))
			{
				value = (partyCircles[run.Id] = new PartyCircle());
			}
			string text = CircleStamp(run);
			string text2 = PartyCircle.Token(run);
			CircleAction circleAction = PartyCircle.Action(run);
			List<CirclePresence> list = new List<CirclePresence>();
			foreach (Member item in run.Members.Where((Member x) => x.Present && x.Connected))
			{
				long num = PeerFor(item.PlayerId);
				bool num2;
				if (num != ZNet.GetUID())
				{
					ZNetPeer peer = ZNet.instance.GetPeer(num);
					num2 = peer != null && ZDOMan.instance.GetZDO(peer.m_characterID) != null;
				}
				else
				{
					num2 = (bool)Player.m_localPlayer && !Player.m_localPlayer.IsDead() && !Player.m_localPlayer.IsTeleporting();
				}
				bool flag = num2;
				bool flag2 = circlePulses.TryGetValue(PulseKey(run, item.PlayerId), out var value2) && value2.Token == text2 && value2.Eligible && now - value2.At <= 1000;
				list.Add(new CirclePresence
				{
					PlayerId = item.PlayerId,
					Position = (((num != 0) & flag) ? RiftWire.Pos(PlayerPosition(num)) : null),
					Eligible = ((flag & flag2) && !item.Dead)
				});
			}
			bool flag3 = HasPending(run, 0L);
			bool flag4 = ((circleAction == CircleAction.Start) ? WorldBoss(run.Stage) : (run.Level < 10 || WorldBoss(run.Stage + 1)));
			bool enabled = (run.LootSettled && !flag3) & flag4;
			ref string circleMessage = ref run.CircleMessage;
			string text3;
			if (run.LootSettled)
			{
				if (flag3)
				{
					text3 = "⟦dr_text_094⟧";
				}
				else
				{
					text3 = ((!flag4) ? "⟦dr_text_095⟧" : "");
				}
			}
			else
			{
				text3 = "⟦dr_text_093⟧";
			}
			circleMessage = text3;
			switch (value.Update(run, list, now, enabled))
			{
			case CircleAction.Start:
				Expedition.Begin(run, WorldBoss(run.Stage), now, StageCatalog.Waves(run.Level), Encounters.AltarHealthForParty(run));
				run.CircleEndsAtMs = 0L;
				Save();
				break;
			case CircleAction.Advance:
				if (Expedition.Advance(run, StageCatalog.Stages.Length, WorldBoss(run.Stage + 1)))
				{
					PrepareArena(run);
				}
				foreach (Member member in run.Members)
				{
					member.Ready = false;
				}
				run.CircleEndsAtMs = 0L;
				Save();
				break;
			}
			if (text != CircleStamp(run))
			{
				SendRunState(run);
			}
		}
	}

	private static string CircleStamp(RunState run)
	{
		return run.Phase.ToString() + ":" + run.Stage + ":" + run.Level + ":" + run.CircleEndsAtMs + ":" + run.CircleMessage + ":" + string.Join(",", from m in run.Members
			where m.Ready
			select m.PlayerId);
	}

	private void SendRunState(RunState run)
	{
		foreach (Member item in run.Members.Where((Member x) => x.Present && x.Connected))
		{
			long num = PeerFor(item.PlayerId);
			if (num != 0L)
			{
				plugin.Wire.Reply(num, View(run, item.PlayerId, "state"));
			}
		}
	}

	private void TickPortals()
	{
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime - lastPortalTick < 0.1f)
		{
			return;
		}
		long elapsedMs = ((lastPortalTick == 0f) ? 0 : ((long)((unscaledTime - lastPortalTick) * 1000f)));
		lastPortalTick = unscaledTime;
		if (Time.timeScale <= 0f)
		{
			return;
		}
		foreach (RunState item in world.Runs.Where(Expedition.IsCombat))
		{
			item.PortalClockAtMs = RiftWire.Now;
			if (item.Phase != RunPhase.Combat || !item.HasCheckpoint || !item.Members.Any((Member m) => m.Connected && m.Present))
			{
				continue;
			}
			ArenaRuntime arenaRuntime = ArenaRuntime.Find(item.Id, RiftWire.Vec(item.Checkpoint));
			if (arenaRuntime == null)
			{
				continue;
			}
			PortalWaves.Advance(item, elapsedMs);
			EnemyRecord enemyRecord = PortalWaves.Due(item);
			if (enemyRecord != null)
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(ActorLifecycle.ExpectedPrefab(item, enemyRecord));
				if (!prefab)
				{
					throw new InvalidOperationException("⟦dr_text_234⟧" + enemyRecord.Prefab);
				}
				if (arenaRuntime.TryPortalSpawn(enemyRecord.PortalIndex, enemyRecord.PortalSlot, prefab, out var position))
				{
					SpawnActor(item, enemyRecord, position, Quaternion.LookRotation(-ArenaPortals.Direction(enemyRecord.PortalIndex), Vector3.up));
				}
			}
		}
	}

	private void SpawnActor(RunState run, EnemyRecord actor, Vector3 position, Quaternion rotation)
	{
		bool flag = run.Enemies.Any((EnemyRecord x) => x.SpawnLevel == 0);
		ExpeditionTravel.CaptureSpawns(run);
		if (flag)
		{
			Save();
		}
		string text = ActorLifecycle.ExpectedPrefab(run, actor);
		ZDO zdo = CreateNetworkObject(text, position);
		zdo.SetRotation(rotation);
		zdo.Set("dr_run", run.Id);
		zdo.Set("dr_actor", actor.Id);
		zdo.Set("dr_phase", actor.PhaseIndex);
		zdo.Set("dr_stage", run.Stage);
		zdo.Set("dr_floor", run.Level);
		zdo.Set("dr_attempt", run.Attempt);
		zdo.Set("dr_health", (text == "FrozenKing_p2") ? 1f : StageCatalog.HealthFactor(actor.SpawnDifficulty));
		zdo.Set("dr_damage", StageCatalog.DamageFactor(actor.SpawnDifficulty));
		zdo.Set("dr_altar", Expedition.Objective(run.Level) == ObjectiveKind.Defend && run.Enemies.IndexOf(actor) % 2 == 0);
		zdo.Set("dr_portal", actor.PortalIndex);
		zdo.Set(ZDOVars.s_level, Math.Max(1, actor.SpawnLevel));
		actor.NetworkId = "";
		ActorLifecycle.Bind(run, actor.Id, actor.PhaseIndex, text, RiftWire.Identity(zdo));
		Action action = () =>
		{
			if (RiftWire.Find(RiftWire.Identity(zdo)) != null)
			{
				zdo.SetOwner(0L);
			}
		};
		if (!DeferReply(action))
		{
			action();
		}
	}

	public RiftServer(Plugin plugin)
	{
		this.plugin = plugin;
	}

	public RunState FindRun(string id)
	{
		return world?.Runs.FirstOrDefault((RunState x) => x.Id == id);
	}

	private bool WorldBoss(int stage)
	{
		if (stage >= 0 && stage < StageCatalog.Stages.Length)
		{
			return ZoneSystem.instance.GetGlobalKey(StageCatalog.WorldDefeatKeys[stage]);
		}
		return false;
	}

	private void Load()
	{
		if (world != null || fault.Length != 0 || !ZoneSystem.instance || ZDOMan.instance == null || !FortressWorldLoad.Ready)
		{
			return;
		}
		try
		{
			string text = ZNet.instance.GetWorldUID().ToString();
			store = new AtomicStore<WorldState>(Path.Combine(Paths.ConfigPath, "DreadRifts", "world-" + text + ".dat"));
			world = store.Load();
			Expedition.Require(world.SchemaVersion == 1, "⟦dr_error_110⟧");
			Expedition.Require(world.WorldId.Length == 0 || world.WorldId == text, "⟦dr_error_111⟧");
			world.WorldId = text;
			RebindLoadedObjects();
			RebindFortresses();
			foreach (RunState run in world.Runs)
			{
				ExpeditionTravel.Migrate(run);
				run.PortalClockAtMs = 0L;
				run.CircleEndsAtMs = 0L;
				run.CircleMessage = "";
				foreach (ArenaSite arenaSite in run.ArenaSites)
				{
					BiomeArenaPlacement.AuthorizePreparation(arenaSite);
				}
				if (ArenaSites.Current(run) == null && run.HasCheckpoint)
				{
					run.HasCheckpoint = false;
					arenaMigrations.Add(run.Id);
				}
				foreach (Member member in run.Members)
				{
					member.Connected = false;
					member.Ready = false;
				}
				if (run.Phase != RunPhase.Paused && run.Phase != RunPhase.Complete)
				{
					run.PhaseBeforePause = run.Phase;
					run.Phase = RunPhase.Paused;
				}
			}
			Save();
		}
		catch (Exception ex)
		{
			fault = ex.Message;
			plugin.Fail(ex);
		}
	}

	private void RebindLoadedObjects()
	{
		ZDO[] source = RiftWire.NetworkObjects().ToArray();
		ballistaObjects.Clear();
		ballistaObjects.AddRange(source.Where((ZDO z) => z.GetString("dr_ballista_run").Length > 0));
		foreach (GateState gate in world.Gates)
		{
			if (source.FirstOrDefault((ZDO x) => x.GetPrefab() == "DreadRifts_Gate".GetStableHashCode() && x.GetString("dr_gate_id") == gate.Id) == null)
			{
				ZDO[] array = source.Where((ZDO x) => x.GetPrefab() == "DreadRifts_Gate".GetStableHashCode() && x.GetString("dr_gate_id").Length == 0 && Vector3.Distance(x.GetPosition(), RiftWire.Vec(gate.Position)) < 0.1f).ToArray();
				if (array.Length == 1)
				{
					array[0].Set("dr_gate_id", gate.Id);
				}
			}
			ZDO[] source2 = source.Where((ZDO x) => x.GetString("dr_gate") == gate.Id && x.GetInt("dr_generation") == gate.GuardianGeneration).ToArray();
			ZDO guardian = (gate.GuardianAlive ? (source2.FirstOrDefault((ZDO x) => RiftWire.Identity(x) == gate.GuardianNetworkId) ?? source2.FirstOrDefault()) : null);
			gate.GuardianNetworkId = ((guardian == null) ? "" : RiftWire.Identity(guardian));
			foreach (ZDO item in source2.Where((ZDO x) => x != guardian))
			{
				RemoveNetworkObject(item);
			}
			foreach (KeyGrant grant in gate.KeyGrants)
			{
				ZDO zDO = source.FirstOrDefault((ZDO x) => x.GetString("dr_key_grant") == grant.Id);
				if (zDO != null)
				{
					grant.DropNetworkId = RiftWire.Identity(zDO);
					grant.SpawnConfirmed = true;
				}
			}
		}
		foreach (RunState run in world.Runs)
		{
			ZDO[] source3 = source.Where((ZDO x) => x.GetString("dr_run") == run.Id).ToArray();
			HashSet<ZDO> keep = new HashSet<ZDO>();
			foreach (EnemyRecord actor in run.Enemies.Where((EnemyRecord x) => !x.Dead))
			{
				ZDO[] source4 = source3.Where((ZDO x) => x.GetString("dr_actor") == actor.Id && x.GetInt("dr_phase") == actor.PhaseIndex && x.GetInt("dr_stage") == run.Stage && x.GetInt("dr_floor") == run.Level && x.GetInt("dr_attempt") == run.Attempt && x.GetPrefab() == ActorLifecycle.ExpectedPrefab(run, actor).GetStableHashCode()).ToArray();
				ZDO zDO2 = source4.FirstOrDefault((ZDO x) => RiftWire.Identity(x) == actor.NetworkId) ?? source4.FirstOrDefault();
				actor.NetworkId = ((zDO2 == null) ? "" : RiftWire.Identity(zDO2));
				if (zDO2 != null)
				{
					keep.Add(zDO2);
					actor.AwaitingNextPhase = false;
					if (actor.PortalIndex >= 0)
					{
						actor.PortalReleased = true;
					}
				}
			}
			foreach (ZDO item2 in source3.Where((ZDO x) => !keep.Contains(x)))
			{
				RemoveNetworkObject(item2);
			}
		}
	}

	private void Save()
	{
		world.Revision++;
		worldDirty = true;
	}

	public void Reset()
	{
		if (world != null || store != null || fault.Length != 0)
		{
			shopQuotes.Clear();
			revivePulses.Clear();
			battleHitReceipts.Clear();
			deferredRequests.Clear();
			durableActions.Clear();
			worldDirty = false;
			healingCooldown.Clear();
			ballistaObjects.Clear();
			nextBallistaTick = 0f;
			lootIndexes.Clear();
			nearbyLootObjects.Clear();
			stackPasses.Clear();
			rewardRetryAt.Clear();
			nextStackPass = (nextEquipmentReward = 0f);
			world = null;
			store = null;
			fault = "";
			sessions.Clear();
			observedPositions.Clear();
			altarHits.Clear();
			nextTick = 0f;
			lastPortalTick = 0f;
			partyCircles.Clear();
			circlePulses.Clear();
			nextCircleTick = 0f;
			nextLootTick = 0f;
			arenaSearches.Clear();
			arenaSearchRetries.Clear();
			arenaSearchTurn = 0;
			arenaMigrations.Clear();
			BiomeArenaPlacement.Reset();
			ArenaRuntime.Reset();
			FortressCargoRuntime.Reset();
		}
	}

	public void Tick()
	{
		operationDepth++;
		try
		{
			TickCore();
		}
		finally
		{
			EndOperation();
		}
	}

	private void TickCore()
	{
		if (!FinishWarehouseSave())
		{
			return;
		}
		DrainDeferredRequests();
		if (warehouseSave != null)
		{
			return;
		}
		Load();
		if (world == null || fault.Length != 0)
		{
			return;
		}
		SearchArenaSites();
		TickPortals();
		TickArenaLoot();
		if (warehouseSave != null)
		{
			return;
		}
		TickWarehouseStacks();
		if (warehouseSave != null)
		{
			return;
		}
		TickEquipmentRewards();
		TickBallistas();
		TickPartyCircles();
		TickRevives();
		TickFortresses();
		if (Time.unscaledTime < nextTick)
		{
			return;
		}
		nextTick = Time.unscaledTime + 1f;
		long[] live = (from x in ZNet.instance.GetPeers()
			select x.m_uid).Concat((!Game.instance || GUIManager.IsHeadless()) ? new long[0] : new long[1] { ZNet.GetUID() }).ToArray();
		long[] array = sessions.Keys.Where((long x) => !live.Contains(x)).ToArray();
		foreach (long key in array)
		{
			long player = sessions[key];
			sessions.Remove(key);
			observedPositions.Remove(key);
			foreach (RunState item in world.Runs.Where((RunState x) => x.Members.Any((Member m) => m.PlayerId == player && m.Connected)))
			{
				Expedition.Disconnect(item, player);
			}
			Save();
		}
		foreach (long key3 in sessions.Keys)
		{
			PlayerPosition(key3);
		}
		RunState[] array2 = world.Runs.Where((RunState x) => x.Members.Any((Member m) => m.Connected && m.Present)).ToArray();
		foreach (RunState runState in array2)
		{
			if (PrepareArena(runState) && runState.Phase == RunPhase.Combat)
			{
				ReconcileActors(runState);
				if (runState.Enemies.All((EnemyRecord x) => x.Dead) && RiftWire.Now >= runState.NextWaveAtMs)
				{
					if (runState.CurrentWave > 0)
					{
						Expedition.ReleaseRespawnsAfterWave(runState);
					}
					if (runState.CurrentWave < runState.TotalWaves)
					{
						SpawnWave(runState);
					}
					else
					{
						Expedition.CompleteLevel(runState);
						BeginLootCollection(runState);
						if (runState.Level == 10)
						{
							foreach (long item2 in runState.BattleRoster)
							{
								Warehouse.GrantReward(runState, item2, new ItemPayload[0]);
							}
						}
						Save();
					}
				}
			}
			foreach (Member item3 in runState.Members.Where((Member x) => x.Present && x.Connected))
			{
				long num2 = PeerFor(item3.PlayerId);
				if (num2 != 0L)
				{
					plugin.Wire.Reply(num2, View(runState, item3.PlayerId, "state"));
				}
			}
		}
		string[] array3 = (from x in altarHits
			where RiftWire.Now - x.Value > 180000
			select x.Key).ToArray();
		foreach (string key2 in array3)
		{
			altarHits.Remove(key2);
		}
	}

	public void Receive(long sender, RiftRequest request)
	{
		operationDepth++;
		try
		{
			ReceiveCore(sender, request);
		}
		finally
		{
			EndOperation();
		}
	}

	private void ReceiveCore(long sender, RiftRequest request)
	{
		if (warehouseSave != null)
		{
			DeferRequest(sender, request);
			return;
		}
		Load();
		try
		{
			Expedition.Require(fault.Length == 0 && world != null, (fault.Length > 0) ? fault : "⟦dr_text_041⟧");
			bool flag = request.Command == "actor_dead" || request.Command == "adopt" || request.Command == "altar_hit" || request.Command == "battle_hit";
			long player = (flag ? 0 : Authenticate(sender));
			if (flag)
			{
				Expedition.Require(sender == ZNet.GetUID() || (ZNet.instance.GetPeer(sender)?.IsReady() ?? false), "⟦dr_text_042⟧");
			}
			else
			{
				sessions[sender] = player;
				PlayerPosition(sender);
			}
			if (request.Command == "hello")
			{
				RunState active = world.Runs.LastOrDefault((RunState x) => x.Members.Any((Member m) => m.PlayerId == player && m.Present));
				if (active != null)
				{
					Member member = Expedition.RequireMember(active, player);
					if (!member.Connected)
					{
						Expedition.Join(active, player, member.Name, member.ReturnPosition);
						if (!active.HasCheckpoint)
						{
							PrepareArena(active);
						}
						Save();
					}
				}
				RiftReply riftReply = View(active, player, "hello");
				riftReply.OtherPending = world.Runs.Where((RunState r) => r != active).SelectMany((RunState r) => from t in r.Transfers
					where t.PlayerId == player && t.Phase == TransferPhase.Prepared
					select new PendingRunTransfer
					{
						Run = r.Id,
						Transfer = t
					}).ToList();
				plugin.Wire.Reply(sender, riftReply);
				return;
			}
			if (request.Command == "gate_seen" || request.Command == "gate_view" || request.Command == "guardian" || request.Command == "enter" || request.Command == "open_gate" || request.Command == "recover_gate" || request.Command == "restart_gate")
			{
				GateRequest(sender, player, request);
				return;
			}
			if (request.Command == "actor_dead" && request.GateId.Length > 0)
			{
				GuardianDeath(sender, request);
				return;
			}
			RunState run = FindRun(request.RunId);
			Expedition.Require(run != null, "⟦dr_text_043⟧");
			Member member2 = (flag ? null : Expedition.RequireMember(run, player));
			switch (request.Command)
			{
			case "adopt":
			{
				Expedition.Require(run.Phase == RunPhase.Combat, "⟦dr_text_044⟧");
				ZDO zDO = RiftWire.Find(request.NetworkId);
				Expedition.Require(zDO != null && zDO.GetOwner() == sender && zDO.GetString("dr_run") == run.Id && zDO.GetInt("dr_stage") == run.Stage && zDO.GetInt("dr_floor") == run.Level && zDO.GetInt("dr_attempt") == run.Attempt && request.ActorId == "summon:" + request.NetworkId && ArenaRuntime.Ensure(run).Geometry.Contains(zDO.GetPosition()), "⟦dr_text_045⟧");
				GameObject prefab = ZNetScene.instance.GetPrefab(zDO.GetPrefab());
				Expedition.Require((bool)prefab && (bool)prefab.GetComponent<Character>() && !prefab.GetComponent<Player>(), "⟦dr_text_046⟧");
				if (!run.Enemies.Any((EnemyRecord x) => x.Id == request.ActorId))
				{
					run.Enemies.Add(new EnemyRecord
					{
						Id = request.ActorId,
						NetworkId = request.NetworkId,
						Prefab = prefab.name,
						Wave = run.CurrentWave
					});
					Save();
				}
				return;
			}
			case "view":
				plugin.Wire.Reply(sender, View(run, player, "view"));
				return;
			case "retry_arena":
			{
				Expedition.Require(member2.Present && member2.Connected && !member2.Dead && !Expedition.IsCombat(run) && !run.HasCheckpoint && ArenaSites.Current(run) == null, "⟦dr_text_049⟧");
				string key = run.Id + ":" + run.Stage;
				Expedition.Require(arenaSearches.TryGetValue(key, out var value) && value.Exhausted, "⟦dr_arena_search_running⟧");
				arenaSearchRetries.TryGetValue(key, out var value2);
				arenaSearchRetries[key] = value2 + 1;
				arenaSearches.Remove(key);
				run.ArenaStatus = "⟦dr_text_079⟧" + StageCatalog.Stages[run.Stage].NameRu + "…";
				Save();
				SendRunState(run);
				return;
			}
			case "circle_presence":
				ReceiveCirclePresence(run, member2, request);
				return;
			case "ready":
			case "advance":
			case "circle":
				throw new InvalidOperationException("⟦dr_text_047⟧");
			case "leave_gate":
				Expedition.Require(member2.Present && run.HasCheckpoint && ArenaReturnGate.Contains(ArenaSites.Current(run), RequireLiveGatePosition(sender)), "⟦dr_text_048⟧");
				goto case "leave";
			case "leave":
			{
				if (run.HasCheckpoint)
				{
					RequirePresent(run, member2, sender);
				}
				else
				{
					Expedition.Require(member2.Present && !Expedition.IsCombat(run), "⟦dr_text_049⟧");
				}
				Expedition.Require(!member2.Dead && !HasPending(run, player), "⟦dr_text_050⟧");
				Expedition.Leave(run, player);
				Save();
				RiftReply riftReply2 = View(run, player, "leave");
				riftReply2.Destination = member2.ReturnPosition.Copy();
				plugin.Wire.Reply(sender, riftReply2);
				return;
			}
			case "revive_presence":
				ReceiveRevive(sender, run, member2, request);
				return;
			case "revive_hurt":
				revivePulses.Remove(player);
				return;
			case "battle_hit":
				ReceiveBattleHit(sender, run, request);
				return;
			case "choose_perk":
				ArenaProgress.Choose(run, player, request.Encounter, request.Number);
				Save();
				break;
			case "death":
				if (!member2.Dead)
				{
					member2.DeathPosition = RiftWire.Pos(PlayerPosition(sender));
				}
				Expedition.Require(member2.Present, "⟦dr_text_051⟧");
				if (Expedition.RecordDeath(run, player, RiftWire.Now))
				{
					Save();
					if (run.Phase == RunPhase.Failed)
					{
						RemoveActors(run);
						PrepareArena(run);
						Save();
					}
				}
				break;
			case "respawn":
				RequirePresent(run, member2, sender);
				if (member2.Dead)
				{
					Expedition.ConfirmRespawn(run, player, RiftWire.Now);
					Save();
				}
				break;
			case "actor_dead":
				ActorDeath(sender, run, request);
				return;
			case "altar_hit":
				RequireActorOwner(sender, run, request);
				Expedition.Require(run.Phase == RunPhase.Combat && Expedition.Objective(run.Level) == ObjectiveKind.Defend, "⟦dr_text_052⟧");
				Expedition.Require(request.Amount > 0f && request.Amount < 100000f && !float.IsNaN(request.Amount), "⟦dr_text_053⟧");
				if (!altarHits.ContainsKey(request.Id))
				{
					altarHits[request.Id] = RiftWire.Now;
					run.AltarHealth = Math.Max(0f, run.AltarHealth - request.Amount);
					if (run.AltarHealth <= 0f)
					{
						Expedition.Fail(run);
						Save();
						RemoveActors(run);
						PrepareArena(run);
					}
					Save();
				}
				return;
			case "fortress_prepare":
				PrepareFortress(sender, run, member2, request);
				return;
			case "fortress_pack":
				PackFortress(sender, run, member2, request);
				return;
			case "fortress_move":
				MoveFortress(sender, run, member2, request);
				return;
			case "fortress_door":
				FortressDoor(sender, run, member2, request);
				return;
			case "shop_quote":
				QuoteShop(sender, run, member2, request);
				return;
			case "shop_buy":
				BuyShop(sender, run, member2, request);
				return;
			case "difficulty":
				ChangeDifficulty(sender, run, member2, request);
				return;
			case "select_level":
				SelectLevel(sender, run, member2, request);
				return;
			case "heal":
				HealAtArch(sender, run, member2, request);
				return;
			case "buy_ballista":
				BuyBallista(sender, run, member2, request);
				return;
			case "repair":
				RepairAtArch(sender, run, member2, request);
				return;
			case "bank":
				SendBank(sender, run, player, request.Page, request.Flag, request.Id, request.KnownBankStamp);
				return;
			case "deposit":
			{
				RequireServiceAccess(run, member2, sender);
				Expedition.Require(!RiftAssets.IsGateKey(NativeItems.Decode(request.Item)), "⟦dr_text_055⟧");
				Transfer transfer2 = Warehouse.PrepareDeposit(run, player, request.Id, request.Item, RiftWire.Now, request.EntryId);
				if (transfer2.Phase == TransferPhase.Prepared)
				{
					member2.Ready = false;
				}
				SaveWarehouseTransfer(sender, run, player, transfer2);
				return;
			}
			case "withdraw":
			{
				RequireServiceAccess(run, member2, sender);
				ItemPayload portion = null;
				ItemPayload remainder = null;
				if (!run.Transfers.Any((Transfer t) => t.Id == request.Id) && request.Number > 0)
				{
					IEnumerable<BankEntry> source;
					if (request.RewardId.Length != 0)
					{
						source = run.Rewards.Where((PersonalReward r) => r.Id == request.RewardId && r.PlayerId == player).SelectMany((PersonalReward r) => r.Items);
					}
					else
					{
						IEnumerable<BankEntry> warehouse = run.Warehouse;
						source = warehouse;
					}
					BankEntry bankEntry3 = source.FirstOrDefault((BankEntry e) => e.Id == request.EntryId);
					Expedition.Require(bankEntry3 != null && request.Number <= bankEntry3.Item.Quantity, "⟦dr_error_112⟧");
					if (request.Number < bankEntry3.Item.Quantity)
					{
						ItemDrop.ItemData itemData3 = NativeItems.Decode(bankEntry3.Item);
						portion = NativeItems.EncodeAmount(itemData3, request.Number);
						remainder = NativeItems.EncodeAmount(itemData3, itemData3.m_stack - request.Number);
					}
				}
				Transfer transfer = Warehouse.PrepareWithdrawal(run, player, request.Id, request.EntryId, RiftWire.Now, request.RewardId, portion, remainder);
				SaveWarehouseTransfer(sender, run, player, transfer);
				return;
			}
			case "commit":
			{
				bool flag2 = run.Transfers.Any((Transfer t) => t.Id == request.Id && t.PlayerId == player && t.Phase == TransferPhase.Committed);
				Transfer committed = Warehouse.Commit(run, player, request.Id);
				if (!flag2)
				{
					SettleFortressTransfer(run, committed, cancelled: false);
					if (committed.Kind == TransferKind.Deposit && committed.DepositTargetId.Length > 0)
					{
						BankEntry bankEntry = run.Warehouse.FirstOrDefault((BankEntry e) => e.Id == committed.EntryId);
						BankEntry bankEntry2 = run.Warehouse.FirstOrDefault((BankEntry e) => e.Id == committed.DepositTargetId && e.ReservedBy.Length == 0);
						if (bankEntry != null && bankEntry2 != null && bankEntry2 != bankEntry)
						{
							try
							{
								ItemDrop.ItemData itemData = NativeItems.Decode(bankEntry.Item);
								ItemDrop.ItemData itemData2 = NativeItems.Decode(bankEntry2.Item);
								int num = Math.Min(itemData.m_stack, itemData2.m_shared.m_maxStackSize - itemData2.m_stack);
								if (num > 0 && NativeItems.SameStack(itemData, itemData2))
								{
									itemData2.m_stack += num;
									itemData.m_stack -= num;
									ItemPayload item = NativeItems.Encode(itemData2);
									ItemPayload itemPayload = ((itemData.m_stack > 0) ? NativeItems.Encode(itemData) : null);
									bankEntry2.Item = item;
									if (itemPayload == null)
									{
										run.Warehouse.Remove(bankEntry);
									}
									else
									{
										bankEntry.Item = itemPayload;
									}
								}
							}
							catch (Exception error)
							{
								plugin.Fail(error);
							}
						}
					}
					SaveWarehouseData(() =>
					{
						ReplyTransfer(sender, run, player, committed);
						if (committed.Kind == TransferKind.Ballista)
						{
							SendRunState(run);
						}
					});
				}
				else
				{
					ReplyTransfer(sender, run, player, committed);
				}
				return;
			}
			case "cancel":
			{
				Warehouse.CancelUnapplied(run, player, request.Id);
				Transfer cancelled = run.Transfers.Single((Transfer x) => x.Id == request.Id);
				SettleFortressTransfer(run, cancelled, cancelled: true);
				SaveWarehouseData(() =>
				{
					ReplyTransfer(sender, run, player, cancelled);
					if (cancelled.Kind == TransferKind.Ballista)
					{
						SendRunState(run);
					}
				});
				return;
			}
			default:
				throw new InvalidOperationException("⟦dr_text_056⟧");
			}
			plugin.Wire.Reply(sender, View(run, player, request.Command));
		}
		catch (Exception ex)
		{
			plugin.Wire.Reply(sender, new RiftReply
			{
				Command = request.Command,
				Id = request.Id,
				Error = ex.Message
			});
			if (!(ex is InvalidOperationException))
			{
				plugin.Fail(ex);
			}
		}
	}

	private void GateRequest(long sender, long player, RiftRequest request)
	{
		ZDO zDO = RiftWire.FindGate(request.GateId);
		Expedition.Require(zDO != null && zDO.GetPrefab() == "DreadRifts_Gate".GetStableHashCode(), "⟦dr_text_057⟧");
		Expedition.Require(Vector3.Distance(PlayerPosition(sender), zDO.GetPosition()) <= 30f, "⟦dr_text_058⟧");
		zDO.Set("dr_gate_id", RiftWire.GateIdentity(zDO));
		request.GateId = RiftWire.GateIdentity(zDO);
		bool flag = !world.Gates.Any((GateState x) => x.Id == request.GateId);
		GateState gate = Gates.Register(world, request.GateId, RiftWire.Pos(zDO.GetPosition()));
		if (flag)
		{
			Gates.ReserveGuardian(gate, RiftWire.Now, 8000L);
			Save();
		}
		if (request.Command == "guardian")
		{
			Gates.ReserveGuardian(gate, RiftWire.Now, 8000L);
			Save();
		}
		zDO.Set("dr_guardian_at", gate.GuardianSpawnAtMs);
		if (gate.GuardianAlive)
		{
			EnsureGuardian(gate, zDO);
		}
		RunState runState = FindRun(gate.RunId);
		if (request.Command == "recover_gate")
		{
			RequireGateKey(sender, gate, request);
			RunState runState2 = FindRun(request.RunId);
			Expedition.Require(runState2 != null && (runState2.GateId == gate.Id || RiftWire.FindGate(runState2.GateId) == null), "⟦dr_text_059⟧");
			runState = Gates.RecoverExpedition(world, gate, request.RunId, player);
			Save();
		}
		if (request.Command == "restart_gate")
		{
			Expedition.Require(runState != null, "⟦dr_text_060⟧");
			Expedition.RequireMember(runState, player);
			Expedition.Require(runState.Phase == RunPhase.Complete && runState.Members.All((Member x) => !x.Present), "⟦dr_text_061⟧");
			Expedition.Require(!HasPending(runState, 0L) && runState.Warehouse.Count == 0 && runState.Rewards.All((PersonalReward x) => x.Items.Count == 0), "⟦dr_text_062⟧");
			gate.RunId = "";
			runState = null;
			Save();
		}
		if (request.Command == "open_gate")
		{
			Expedition.Require(Vector3.Distance(PlayerPosition(sender), zDO.GetPosition()) <= 12f, "⟦dr_text_063⟧");
			RequireGateKey(sender, gate, request);
			Expedition.Require(runState != null || WorldBoss(0), "⟦dr_text_064⟧");
			Expedition.Require(Enum.IsDefined(typeof(Difficulty), request.Number), "⟦dr_text_065⟧");
			zDO.Set("dr_gate_difficulty", ((int?)runState?.Difficulty) ?? request.Number);
			if (zDO.GetInt(ZDOVars.s_state) == 0)
			{
				zDO.Set("dr_gate_open_ready_at", RiftWire.Now + 24600);
				zDO.Set(ZDOVars.s_state, 1);
			}
			RiftReply riftReply = View(null, player, "open_gate");
			riftReply.GateId = gate.Id;
			plugin.Wire.Reply(sender, riftReply);
		}
		else if (request.Command == "enter")
		{
			Vector3 vector = RequireLiveGatePosition(sender);
			Expedition.Require(RiftGate.ContainsEntry(Quaternion.Inverse(zDO.GetRotation()) * (vector - zDO.GetPosition())), "⟦dr_text_066⟧");
			Expedition.Require(zDO.GetInt(ZDOVars.s_state) != 0 && RiftWire.Now >= zDO.GetLong("dr_gate_open_ready_at", 0L), "⟦dr_text_067⟧");
			RequireGateKey(sender, gate, request);
			Expedition.Require(world.Runs.FirstOrDefault((RunState x) => x.Id != gate.RunId && x.Members.Any((Member m) => m.PlayerId == player && m.Present)) == null, "⟦dr_text_068⟧");
			if (runState == null)
			{
				Expedition.Require(WorldBoss(0), "⟦dr_text_064⟧");
				Expedition.Require(world.NextArenaSlot < 1024, "⟦dr_text_069⟧");
				runState = Expedition.Create(gate.Id, (Difficulty)zDO.GetInt("dr_gate_difficulty"));
				runState.ArenaSlot = world.NextArenaSlot++;
				world.Runs.Add(runState);
				gate.RunId = runState.Id;
			}
			bool flag2 = !runState.Members.Any((Member x) => x.PlayerId == player && x.Present);
			Vector3 value = zDO.GetPosition() + zDO.GetRotation() * new Vector3(0f, 0.2f, 4.5f);
			Member member = Expedition.Join(runState, player, PlayerName(sender), RiftWire.Pos(value));
			if (flag2)
			{
				member.ReturnPosition = RiftWire.Pos(value);
			}
			if (!runState.HasCheckpoint)
			{
				PrepareArena(runState);
			}
			member.Ready = false;
			Save();
			zDO.Set(ZDOVars.s_state, 1);
			RiftReply riftReply2 = View(runState, player, "enter");
			riftReply2.GateId = gate.Id;
			if (runState.HasCheckpoint)
			{
				riftReply2.Destination = runState.Checkpoint.Copy();
			}
			plugin.Wire.Reply(sender, riftReply2);
		}
		else
		{
			if (request.Command == "gate_seen")
			{
				return;
			}
			RiftReply riftReply3 = View((runState != null && runState.Members.Any((Member x) => x.PlayerId == player)) ? runState : null, player, "gate_view");
			riftReply3.GateId = gate.Id;
			riftReply3.GateUnlocked = gate.Unlocked;
			riftReply3.GuardianAlive = gate.GuardianAlive;
			riftReply3.GateHasExpedition = runState != null;
			riftReply3.GateDifficulty = ((int?)runState?.Difficulty) ?? zDO.GetInt("dr_gate_difficulty");
			if (gate.RunId.Length == 0)
			{
				riftReply3.Recoverable = (from x in world.Runs
					where x.GateId != gate.Id && x.Members.Any((Member m) => m.PlayerId == player) && !Expedition.IsCombat(x) && RiftWire.FindGate(x.GateId) == null
					select new SavedRunRow
					{
						Id = x.Id,
						Stage = x.Stage,
						Level = x.Level,
						Difficulty = x.Difficulty
					}).ToList();
			}
			plugin.Wire.Reply(sender, riftReply3);
		}
	}

	private static Vector3 RequireLiveGatePosition(long sender)
	{
		if (sender == ZNet.GetUID())
		{
			Player localPlayer = Player.m_localPlayer;
			Expedition.Require((bool)localPlayer && !localPlayer.IsDead() && !localPlayer.IsTeleporting(), "⟦dr_text_070⟧");
			return localPlayer.transform.position;
		}
		ZNetPeer peer = ZNet.instance.GetPeer(sender);
		ZDO zDO = ((peer == null) ? null : ZDOMan.instance.GetZDO(peer.m_characterID));
		Expedition.Require(zDO != null && zDO.GetFloat(ZDOVars.s_health) > 0f, "⟦dr_text_071⟧");
		return zDO.GetPosition();
	}

	private static void RequireGateKey(long sender, GateState gate, RiftRequest request)
	{
		Expedition.Require(gate.Unlocked && request.Item != null, "⟦dr_text_072⟧");
		ItemDrop.ItemData itemData = NativeItems.Decode(request.Item);
		Expedition.Require(RiftAssets.IsGateKey(itemData) && itemData.m_customData.TryGetValue("dreadrifts.gate", out var value) && value == gate.Id && itemData.m_customData.TryGetValue("dreadrifts.grant", out var grant) && gate.KeyGrants.Any((KeyGrant x) => x.Id == grant && x.GateId == gate.Id), "⟦dr_text_073⟧");
		if (sender == ZNet.GetUID())
		{
			Expedition.Require(RiftAssets.HasKey(Player.m_localPlayer, gate.Id), "⟦dr_text_074⟧");
		}
	}

	private void EnsureGuardian(GateState gate, ZDO gateZdo)
	{
		if (RiftWire.Find(gate.GuardianNetworkId) == null && RiftWire.Now >= gate.GuardianSpawnAtMs)
		{
			Vector3 position = gateZdo.GetPosition() + gateZdo.GetRotation() * Vector3.forward * 8f + Vector3.up;
			ZDO zDO = CreateNetworkObject("DreadRifts_Guardian", position);
			zDO.Set("dr_gate", gate.Id);
			zDO.Set("dr_generation", gate.GuardianGeneration);
			zDO.Set("dr_damage", 0.45f);
			zDO.Set("dr_health", 1f);
			gate.GuardianNetworkId = "";
			Gates.BindGuardian(gate, gate.GuardianGeneration, RiftWire.Identity(zDO));
			Save();
			zDO.SetOwner(0L);
		}
	}

	private void GuardianDeath(long sender, RiftRequest request)
	{
		GateState gateState = world.Gates.FirstOrDefault((GateState x) => x.Id == request.GateId);
		Expedition.Require(gateState != null, "⟦dr_text_075⟧");
		string item = gateState.Id + ":" + request.Number;
		if (!gateState.IssuedGuardianDeaths.Contains(item))
		{
			ZDO zDO = RiftWire.Find(request.NetworkId);
			Expedition.Require(zDO != null && zDO.GetOwner() == sender && zDO.GetString("dr_gate") == gateState.Id, "⟦dr_text_076⟧");
			Expedition.Require(zDO.GetFloat(ZDOVars.s_health, 1f) <= 0f, "⟦dr_text_077⟧");
			NearbyCharacter[] nearby = sessions.Select((KeyValuePair<long, long> pair) => new NearbyCharacter
			{
				PlayerId = pair.Value,
				Connected = true,
				Position = RiftWire.Pos(PlayerPosition(pair.Key))
			}).ToArray();
			Gates.DefeatGuardian(gateState, request.Number, request.NetworkId, RiftWire.Pos(zDO.GetPosition()), nearby, 30f, RiftWire.Now, 60000L);
			Save();
		}
		foreach (KeyGrant item2 in gateState.KeyGrants.Where((KeyGrant x) => !x.SpawnConfirmed))
		{
			ZDO zDO2 = CreateNetworkObject("DreadRifts_Key", RiftWire.Vec(gateState.Position) + Vector3.up * 1.5f);
			zDO2.Set("dr_key_gate", gateState.Id);
			zDO2.Set("dr_key_grant", item2.Id);
			Gates.ConfirmKeySpawn(gateState, item2.Id, RiftWire.Identity(zDO2));
			Save();
			zDO2.SetOwner(0L);
		}
		plugin.Wire.Reply(sender, new RiftReply
		{
			Command = "actor_ack",
			GateId = gateState.Id,
			NetworkId = request.NetworkId
		});
	}

	private void SearchArenaSites()
	{
		if (WorldGenerator.instance == null)
		{
			return;
		}
		RunState[] array = world.Runs.Where((RunState r) => r.Members.Any((Member m) => m.Connected && m.Present) && ArenaSites.Current(r) == null).ToArray();
		if (array.Length == 0)
		{
			return;
		}
		if (arenaSearchTurn >= array.Length)
		{
			arenaSearchTurn = 0;
		}
		RunState runState = array[arenaSearchTurn++];
		string key = runState.Id + ":" + runState.Stage;
		if (!arenaSearches.TryGetValue(key, out var value))
		{
			arenaSearchRetries.TryGetValue(key, out var value2);
			value = new BiomeArenaSearch(runState.Seed, runState.Stage, value2);
			arenaSearches.Add(key, value);
			runState.ArenaStatus = "⟦dr_text_079⟧" + StageCatalog.Stages[runState.Stage].NameRu + "…";
		}
		if (value.Exhausted)
		{
			ArenaSearchStopped(runState, value);
			return;
		}
		Vector3? vector = value.Step(world.Runs.SelectMany((RunState x) => x.ArenaSites), 2);
		if (!vector.HasValue)
		{
			if (value.Exhausted)
			{
				ArenaSearchStopped(runState, value);
			}
			else
			{
				runState.ArenaStatus = "⟦dr_text_079⟧" + StageCatalog.Stages[runState.Stage].NameRu + "…";
			}
			return;
		}
		ArenaSite site = new ArenaSite
		{
			Id = runState.Id + ":biome:" + runState.Stage,
			Stage = runState.Stage,
			Biome = (int)BiomeTerrain.StageBiome(runState.Stage),
			Origin = RiftWire.Pos(vector.Value),
			TerrainVersion = ((runState.Stage == 6) ? 1 : 0)
		};
		ArenaSites.Reserve(runState, site);
		SaveWarehouseData(() =>
		{
			BiomeArenaPlacement.AuthorizePreparation(site);
		});
		arenaSearches.Remove(key);
		plugin.LogInfo("Arena reserved stage=" + runState.Stage + " origin=" + vector.Value.ToString() + " " + value.Diagnostic);
	}

	private void ArenaSearchStopped(RunState run, BiomeArenaSearch search)
	{
		if (!(run.ArenaStatus == "⟦dr_text_078⟧"))
		{
			run.ArenaStatus = "⟦dr_text_078⟧";
			Save();
			plugin.LogInfo("Arena search stopped stage=" + run.Stage + " " + search.Diagnostic);
		}
	}

	private bool PrepareArena(RunState run)
	{
		if (WorldGenerator.instance == null)
		{
			return false;
		}
		string arenaStatus = run.ArenaStatus;
		try
		{
			ArenaSite arenaSite = ArenaSites.Current(run);
			if (arenaSite == null)
			{
				if (run.ArenaStatus.Length == 0)
				{
					run.ArenaStatus = "⟦dr_text_079⟧" + StageCatalog.Stages[run.Stage].NameRu + "…";
				}
				return false;
			}
			run.ArenaStatus = "⟦dr_text_080⟧" + StageCatalog.Stages[run.Stage].NameRu + "…";
			bool flag = arenaSite.Ready && arenaSite.ReadyCircle != null;
			if (!ArenaRuntime.TryEnsure(run, out var arena))
			{
				return false;
			}
			if (!arena.CheckpointSupported())
			{
				return false;
			}
			if (!run.HasCheckpoint)
			{
				ArenaSites.ApplyPreparedCheckpoint(run);
				if (arenaMigrations.Remove(run.Id))
				{
					for (int i = 0; i < run.Enemies.Count; i++)
					{
						RiftWire.Find(run.Enemies[i].NetworkId)?.SetPosition(arena.SpawnPoint(i * 7));
					}
				}
				run.ArenaStatus = "";
				Save();
			}
			else if (!flag)
			{
				run.ArenaStatus = "";
				Save();
			}
			else
			{
				run.ArenaStatus = "";
			}
			return true;
		}
		catch (InvalidOperationException ex)
		{
			string text = "⟦dr_text_081⟧" + ex.Message;
			if (arenaStatus != text)
			{
				plugin.LogInfo(text);
			}
			run.ArenaStatus = text;
			return false;
		}
	}

	private void SpawnWave(RunState run)
	{
		int wave = run.CurrentWave + 1;
		PortalWaves.Plan(run, wave);
		Save();
	}

	private void ReconcileActors(RunState run)
	{
		ArenaRuntime arenaRuntime = ArenaRuntime.Ensure(run);
		EnemyRecord[] array = run.Enemies.Where((EnemyRecord x) => !x.Dead).ToArray();
		foreach (EnemyRecord enemyRecord in array)
		{
			if (RiftWire.Find(enemyRecord.NetworkId) != null || PortalWaves.Pending(enemyRecord))
			{
				continue;
			}
			if (enemyRecord.PortalIndex >= 0 && enemyRecord.PhaseIndex == 0 && enemyRecord.PortalReleased)
			{
				PortalWaves.RequeueMissing(run, enemyRecord);
				Save();
				continue;
			}
			Vector3 vector = ((enemyRecord.PhasePosition == null) ? arenaRuntime.SpawnPoint(run.Enemies.IndexOf(enemyRecord) * 7) : RiftWire.Vec(enemyRecord.PhasePosition));
			if (!arenaRuntime.Geometry.Contains(vector))
			{
				vector = arenaRuntime.SpawnPoint(0);
			}
			if (enemyRecord.PhasePosition != null && BiomeTerrain.TryFloor(vector, out var floor, checkObstacles: false))
			{
				vector = floor + Vector3.up * 0.6f;
			}
			SpawnActor(run, enemyRecord, vector, Quaternion.identity);
		}
	}

	private void ActorDeath(long sender, RunState run, RiftRequest request)
	{
		EnemyRecord enemyRecord = run.Enemies.FirstOrDefault((EnemyRecord x) => x.Id == request.ActorId);
		Expedition.Require(enemyRecord != null, "⟦dr_text_082⟧");
		if (!enemyRecord.Dead && enemyRecord.PhaseIndex == request.Number)
		{
			ZDO zDO = RequireActorOwner(sender, run, request);
			Expedition.Require(zDO.GetFloat(ZDOVars.s_health, 1f) <= 0f, "⟦dr_text_083⟧");
			enemyRecord.LastOwner = zDO.GetOwner();
			enemyRecord.LastAttacker = zDO.GetLong("dr_last_hit_player", enemyRecord.LastAttacker);
			if (enemyRecord.Boss)
			{
				enemyRecord.PhasePosition = RiftWire.Pos(zDO.GetPosition());
			}
			ActorLifecycle.Died(run, enemyRecord.Id, request.Number, request.NetworkId);
			run.NextWaveAtMs = RiftWire.Now + 5000;
			Save();
			if (enemyRecord.AwaitingNextPhase)
			{
				ReconcileActors(run);
			}
		}
		plugin.Wire.Reply(sender, new RiftReply
		{
			Command = "actor_ack",
			ActorId = request.ActorId,
			NetworkId = request.NetworkId
		});
	}

	private ZDO RequireActorOwner(long sender, RunState run, RiftRequest request)
	{
		ZDO zDO = RiftWire.Find(request.NetworkId);
		Expedition.Require(zDO != null && zDO.GetOwner() == sender && zDO.GetString("dr_run") == run.Id && zDO.GetString("dr_actor") == request.ActorId && run.Enemies.Any((EnemyRecord x) => x.Id == request.ActorId && x.NetworkId == request.NetworkId && !x.Dead), "⟦dr_text_084⟧");
		return zDO;
	}

	private static ZDO CreateNetworkObject(string name, Vector3 position)
	{
		GameObject prefab = ZNetScene.instance.GetPrefab(name);
		Expedition.Require((bool)prefab && (bool)prefab.GetComponent<ZNetView>(), "⟦dr_text_085⟧" + name);
		ZNetView component = prefab.GetComponent<ZNetView>();
		ZDO zDO = ZDOMan.instance.CreateNewZDO(position, name.GetStableHashCode());
		zDO.Persistent = true;
		zDO.Type = component.m_type;
		zDO.Distant = component.m_distant;
		zDO.SetPrefab(name.GetStableHashCode());
		zDO.SetRotation(Quaternion.identity);
		return zDO;
	}

	private void RemoveActors(RunState run)
	{
		ZDO[] array = ((Dictionary<ZDOID, ZDO>)AccessTools.Field(typeof(ZDOMan), "m_objectsByID").GetValue(ZDOMan.instance)).Values.Where((ZDO x) => x.GetString("dr_run") == run.Id || x.GetString("dr_spawn_run") == run.Id).ToArray();
		for (int num = 0; num < array.Length; num++)
		{
			RemoveNetworkObject(array[num]);
		}
	}

	private static void RemoveNetworkObject(ZDO zdo)
	{
		zdo.SetOwner(ZNet.GetUID());
		ZDOMan.instance.DestroyZDO(zdo);
	}

	private void SendBank(long peer, RunState run, long player, int requestedPage, bool rewards, string requestId, string knownStamp = "")
	{
		Expedition.RequireWarehouseAccess(run, player, withdraw: false);
		IEnumerable<BankEntry> enumerable;
		if (!rewards)
		{
			IEnumerable<BankEntry> warehouse = run.Warehouse;
			enumerable = warehouse;
		}
		else
		{
			enumerable = run.Rewards.Where((PersonalReward x) => x.PlayerId == player).SelectMany((PersonalReward r) => r.Items);
		}
		IEnumerable<BankEntry> source = enumerable;
		int num = source.Count();
		Dictionary<string, string> rewardIds = (rewards ? run.Rewards.Where((PersonalReward x) => x.PlayerId == player).SelectMany((PersonalReward r) => r.Items.Select((BankEntry e) => new
		{
			Id = e.Id,
			Reward = r.Id
		})).ToDictionary(x => x.Id, x => x.Reward) : null);
		int num2 = num;
		int num3 = Math.Max(0, Math.Min(requestedPage, Math.Max(0, (num2 - 1) / 48)));
		RiftReply riftReply = View(run, player, rewards ? "rewards" : "bank");
		riftReply.Id = requestId;
		string s = string.Join("|", source.Select((BankEntry e) => e.Id + ":" + e.Item.Fingerprint + ":" + e.ReservedBy));
		using (SHA256 sHA = SHA256.Create())
		{
			riftReply.BankStamp = Convert.ToBase64String(sHA.ComputeHash(Encoding.UTF8.GetBytes(s)));
		}
		riftReply.Page = num3;
		riftReply.TotalRows = num2;
		if (num3 == requestedPage && knownStamp.Length > 0 && knownStamp == riftReply.BankStamp)
		{
			riftReply.BankUnchanged = true;
			plugin.Wire.Reply(peer, riftReply);
			return;
		}
		riftReply.Rows = (from e in source.Skip(num3 * 48).Take(48)
			select Row(e, rewards ? rewardIds[e.Id] : "")).ToList();
		plugin.Wire.Reply(peer, riftReply);
	}

	private static BankRow Row(BankEntry entry, string reward)
	{
		return new BankRow
		{
			Id = entry.Id,
			Name = entry.Item.DisplayName,
			Prefab = entry.Item.Prefab,
			Quantity = entry.Item.Quantity,
			Item = entry.Item,
			Reserved = (entry.ReservedBy.Length > 0),
			RewardId = reward
		};
	}

	private void ReplyTransfer(long sender, RunState run, long player, Transfer transfer)
	{
		RiftReply riftReply = View(run, player, "transfer");
		if (transfer.Phase != TransferPhase.Prepared && transfer.Kind != TransferKind.Ballista && transfer.Kind != TransferKind.Shop && transfer.Kind != TransferKind.FortressPlace && transfer.Kind != TransferKind.FortressPack)
		{
			foreach (string id in new string[2] { transfer.EntryId, transfer.DepositTargetId }.Where((string x) => x.Length > 0).Distinct())
			{
				IEnumerable<BankEntry> source;
				if (transfer.RewardId.Length != 0)
				{
					source = run.Rewards.Where((PersonalReward x) => x.Id == transfer.RewardId && x.PlayerId == player).SelectMany((PersonalReward x) => x.Items);
				}
				else
				{
					IEnumerable<BankEntry> warehouse = run.Warehouse;
					source = warehouse;
				}
				BankEntry bankEntry = source.FirstOrDefault((BankEntry x) => x.Id == id);
				if (bankEntry == null)
				{
					riftReply.RemovedRows.Add(id);
				}
				else
				{
					riftReply.Rows.Add(Row(bankEntry, transfer.RewardId));
				}
			}
		}
		riftReply.Transfer = transfer;
		riftReply.Id = transfer.Id;
		plugin.Wire.Reply(sender, riftReply);
	}

	private RiftReply View(RunState run, long player, string command)
	{
		RiftReply riftReply = new RiftReply
		{
			Command = command,
			WorldId = world.WorldId,
			Revision = world.Revision,
			WorldBosses = Enumerable.Range(0, StageCatalog.Stages.Length).Select(WorldBoss).ToArray()
		};
		if (run == null)
		{
			return riftReply;
		}
		riftReply.Run = new RunState
		{
			Id = run.Id,
			GateId = run.GateId,
			ArenaId = run.ArenaId,
			ArenaSlot = run.ArenaSlot,
			BallistaMask = run.BallistaMask,
			ReservedBallistaMask = ArenaUpgrades.ReservedMask(run),
			Seed = run.Seed,
			Stage = run.Stage,
			Level = run.Level,
			Attempt = run.Attempt,
			HighestCompletedStage = run.HighestCompletedStage,
			Difficulty = run.Difficulty,
			ProgressVersion = run.ProgressVersion,
			HighestClearedProgress = run.HighestClearedProgress,
			RewardDifficulty = run.RewardDifficulty,
			RewardDifficultyRecorded = run.RewardDifficultyRecorded,
			RecoveryProgress = run.RecoveryProgress,
			RecoveryProgressRecorded = run.RecoveryProgressRecorded,
			CombatRules = run.CombatRules,
			Phase = run.Phase,
			PhaseBeforePause = run.PhaseBeforePause,
			HasCheckpoint = run.HasCheckpoint,
			Checkpoint = run.Checkpoint,
			WarehouseLocked = run.WarehouseLocked,
			LockStage = run.LockStage,
			LockLevel = run.LockLevel,
			ArenaStatus = run.ArenaStatus,
			ArenaSites = run.ArenaSites.Where((ArenaSite x) => x.Stage == run.Stage).ToList(),
			CurrentWave = run.CurrentWave,
			TotalWaves = run.TotalWaves,
			AltarHealth = run.AltarHealth,
			AltarMaxHealth = run.AltarMaxHealth,
			StartedAtMs = run.StartedAtMs,
			NextWaveAtMs = run.NextWaveAtMs,
			BattleRoster = run.BattleRoster,
			PortalClockMs = run.PortalClockMs,
			PortalClockAtMs = run.PortalClockAtMs,
			NextPortal = run.NextPortal,
			Members = run.Members,
			Enemies = run.Enemies,
			Report = run.Report,
			PerkChoices = run.PerkChoices,
			CircleEndsAtMs = run.CircleEndsAtMs,
			CircleMessage = run.CircleMessage,
			LootSettled = run.LootSettled,
			LootSummaryAtMs = run.LootSummaryAtMs,
			LootSummaryUnits = run.LootSummaryUnits,
			LootSummaryEncounter = run.LootSummaryEncounter,
			LootCollectedAtMs = run.LootCollectedAtMs,
			LootCollectedUnits = run.LootCollectedUnits,
			LootOrigins = run.LootOrigins
		};
		riftReply.Pending = run.Transfers.Where((Transfer x) => x.PlayerId == player && x.Phase == TransferPhase.Prepared).ToList();
		return riftReply;
	}

	private long Authenticate(long sender)
	{
		if (sender == ZNet.GetUID())
		{
			Expedition.Require(Game.instance, "⟦dr_text_086⟧");
			if (!Player.m_localPlayer)
			{
				return Game.instance.GetPlayerProfile().GetPlayerID();
			}
			return Player.m_localPlayer.GetPlayerID();
		}
		ZNetPeer peer = ZNet.instance.GetPeer(sender);
		Expedition.Require(peer != null && peer.m_playerID != 0, "⟦dr_text_087⟧");
		return peer.m_playerID;
	}

	private long PeerFor(long player)
	{
		return sessions.FirstOrDefault((KeyValuePair<long, long> x) => x.Value == player).Key;
	}

	private Vector3 PlayerPosition(long peer)
	{
		if (peer == ZNet.GetUID() && (bool)Player.m_localPlayer)
		{
			Vector3 position = Player.m_localPlayer.transform.position;
			observedPositions[peer] = position;
			return position;
		}
		ZNetPeer peer2 = ZNet.instance.GetPeer(peer);
		ZDO zDO = ((peer2 == null) ? null : ZDOMan.instance.GetZDO(peer2.m_characterID));
		if (zDO != null)
		{
			Vector3 position2 = zDO.GetPosition();
			observedPositions[peer] = position2;
			return position2;
		}
		if (observedPositions.TryGetValue(peer, out var value))
		{
			return value;
		}
		if (sessions.TryGetValue(peer, out var player))
		{
			RunState runState = world.Runs.FirstOrDefault((RunState x) => x.Members.Any((Member m) => m.PlayerId == player && m.Present));
			if (runState != null)
			{
				return RiftWire.Vec(runState.Checkpoint);
			}
		}
		return new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
	}

	private string PlayerName(long sender)
	{
		string text;
		if (sender != ZNet.GetUID() || !Player.m_localPlayer)
		{
			text = ZNet.instance.GetPeer(sender)?.m_playerName;
			if (text == null)
			{
				return "Viking";
			}
		}
		else
		{
			text = Player.m_localPlayer.GetPlayerName();
		}
		return text;
	}

	private void RequirePresent(RunState run, Member member, long sender)
	{
		Expedition.Require(member.Present && member.Connected, "⟦dr_text_088⟧");
		Expedition.Require(ArenaRuntime.Ensure(run).Geometry.Contains(PlayerPosition(sender), 12f), "⟦dr_text_089⟧");
	}

	private void AdvanceLevel(RunState run, Member member, bool ready)
	{
		Expedition.Require(!member.Dead, "⟦dr_text_054⟧");
		Expedition.Require(!HasPending(run, 0L), "⟦dr_text_090⟧");
		Expedition.Require(run.Phase == RunPhase.Intermission, "⟦dr_text_091⟧");
		member.Ready = ready;
		if (!run.Members.Where((Member x) => x.Present && x.Connected && !x.Dead).All((Member x) => x.Ready))
		{
			return;
		}
		if (Expedition.Advance(run, StageCatalog.Stages.Length, WorldBoss(run.Stage + 1)))
		{
			PrepareArena(run);
		}
		foreach (Member member2 in run.Members)
		{
			member2.Ready = false;
		}
	}

	private void RequireServiceAccess(RunState run, Member member, long sender)
	{
		Expedition.Require(!member.Dead, "⟦dr_text_054⟧");
		Expedition.RequireWarehouseAccess(run, member.PlayerId, withdraw: false);
		if (member.Present)
		{
			RequirePresent(run, member, sender);
			return;
		}
		GateState gateState = world.Gates.FirstOrDefault((GateState x) => x.Id == run.GateId);
		Expedition.Require(gateState != null && Vector3.Distance(PlayerPosition(sender), RiftWire.Vec(gateState.Position)) <= 12f, "⟦dr_text_092⟧");
	}

	private static bool HasPending(RunState run, long player = 0L)
	{
		return run.Transfers.Any((Transfer x) => x.Phase == TransferPhase.Prepared && (player == 0L || x.PlayerId == player));
	}

	private void TickWarehouseStacks()
	{
		if (!ObjectDB.instance || Time.unscaledTime < nextStackPass)
		{
			return;
		}
		nextStackPass = Time.unscaledTime + 0.25f;
		foreach (RunState run in world.Runs)
		{
			if (run.Transfers.Any((Transfer t) => t.Phase == TransferPhase.Prepared))
			{
				continue;
			}
			if (!stackPasses.TryGetValue(run.Id, out var value) || value.Run != run || (value.Pending.Count == 0 && value.Count != run.Warehouse.Count))
			{
				value = new StackPass
				{
					Run = run,
					Pending = new Queue<BankEntry>(run.Warehouse),
					Count = run.Warehouse.Count
				};
				stackPasses[run.Id] = value;
			}
			bool flag = false;
			for (int num = 0; num < 8; num++)
			{
				if (value.Pending.Count <= 0)
				{
					break;
				}
				BankEntry bankEntry = value.Pending.Dequeue();
				if (bankEntry.ReservedBy.Length > 0 || !run.Warehouse.Contains(bankEntry))
				{
					continue;
				}
				try
				{
					ItemDrop.ItemData itemData = NativeItems.Decode(bankEntry.Item);
					if (itemData.m_shared.m_maxStackSize <= 1 || itemData.m_stack >= itemData.m_shared.m_maxStackSize)
					{
						continue;
					}
					string key = NativeItems.StackFingerprint(itemData);
					if (!value.Targets.TryGetValue(key, out var value2) || value2 == bankEntry || value2.ReservedBy.Length > 0 || !run.Warehouse.Contains(value2))
					{
						value.Targets[key] = bankEntry;
						continue;
					}
					ItemDrop.ItemData itemData2 = NativeItems.Decode(value2.Item);
					int num2 = Math.Min(itemData.m_stack, itemData2.m_shared.m_maxStackSize - itemData2.m_stack);
					if (num2 <= 0)
					{
						value.Targets[key] = bankEntry;
						continue;
					}
					itemData2.m_stack += num2;
					itemData.m_stack -= num2;
					ItemPayload item = NativeItems.Encode(itemData2);
					ItemPayload itemPayload = ((itemData.m_stack > 0) ? NativeItems.Encode(itemData) : null);
					value2.Item = item;
					if (itemPayload == null)
					{
						run.Warehouse.Remove(bankEntry);
						value.Count--;
					}
					else
					{
						bankEntry.Item = itemPayload;
						value.Targets[key] = bankEntry;
					}
					flag = true;
				}
				catch (Exception error)
				{
					plugin.Fail(error);
				}
			}
			if (flag)
			{
				SaveWarehouseData(() =>
				{
					SendRunState(run);
				});
				break;
			}
		}
	}

	private void SaveWarehouseTransfer(long sender, RunState run, long player, Transfer transfer)
	{
		SaveWarehouseData(() =>
		{
			ReplyTransfer(sender, run, player, transfer);
		});
	}

	private void SaveWarehouseData(Action acknowledged)
	{
		Save();
		durableActions.Add(acknowledged);
	}

	private void EndOperation()
	{
		operationDepth--;
		if (operationDepth != 0 || !worldDirty || warehouseSave != null || world == null || fault.Length != 0)
		{
			return;
		}
		worldDirty = false;
		WorldState snapshot = world;
		AtomicStore<WorldState> target = store;
		Action[] actions = durableActions.ToArray();
		durableActions.Clear();
		savingWorld = snapshot;
		warehouseSaved = () =>
		{
			Action[] array = actions;
			foreach (Action action in array)
			{
				try
				{
					action();
				}
				catch (Exception error)
				{
					plugin.Fail(error);
				}
			}
		};
		warehouseSave = Task.Run(() =>
		{
			target.Save(snapshot);
		});
	}

	internal bool DeferReply(Action send)
	{
		if (!worldDirty && warehouseSave == null)
		{
			return false;
		}
		durableActions.Add(send);
		return true;
	}

	private bool FinishWarehouseSave()
	{
		if (warehouseSave == null)
		{
			return true;
		}
		if (!warehouseSave.IsCompleted)
		{
			return false;
		}
		Task task = warehouseSave;
		Action action = warehouseSaved;
		bool flag = world == savingWorld;
		warehouseSave = null;
		warehouseSaved = null;
		savingWorld = null;
		try
		{
			task.GetAwaiter().GetResult();
			if (flag)
			{
				Action[] array = durableActions.ToArray();
				durableActions.Clear();
				action();
				Action[] array2 = array;
				for (int i = 0; i < array2.Length; i++)
				{
					array2[i]();
				}
			}
		}
		catch (Exception ex)
		{
			if (flag)
			{
				fault = "⟦dr_text_040⟧" + ex.Message;
			}
			plugin.Fail(ex);
		}
		return true;
	}

	private void DeferRequest(long sender, RiftRequest request)
	{
		if (!(request.Command == "circle_presence") && !(request.Command == "gate_seen"))
		{
			if (deferredRequests.Count >= 1024)
			{
				plugin.Wire.Reply(sender, new RiftReply
				{
					Command = request.Command,
					Id = request.Id,
					Error = "⟦dr_storage_busy⟧"
				});
			}
			else
			{
				deferredRequests.Enqueue(new KeyValuePair<long, RiftRequest>(sender, request));
			}
		}
	}

	private void DrainDeferredRequests()
	{
		for (int i = 0; i < 16; i++)
		{
			if (warehouseSave != null)
			{
				break;
			}
			if (deferredRequests.Count <= 0)
			{
				break;
			}
			KeyValuePair<long, RiftRequest> keyValuePair = deferredRequests.Dequeue();
			Receive(keyValuePair.Key, keyValuePair.Value);
		}
	}
}
