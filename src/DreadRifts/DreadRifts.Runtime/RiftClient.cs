using DataCodec = ValheimCommon.Storage.DataCodec;
using System;
using System.Collections.Generic;
using System.Linq;
using DreadRifts.Core;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreadRifts.Runtime;

internal sealed class RiftClient
{
	private sealed class DepositSource
	{
		public Inventory Inventory;
		public ItemDrop.ItemData Item;
	}

	private sealed class WithdrawalTarget
	{
		public Inventory Inventory;
		public Vector2i? Position;
	}

	private sealed class QuickDepositBatch
	{
		public string World;
		public string Run;
		public string Encounter;
		public long Player;
		public bool Present;
		public bool ManualStackAll;
		public readonly Queue<LootStack> Remaining = new Queue<LootStack>();
		public readonly Dictionary<string, LootStack> InFlight = new Dictionary<string, LootStack>();
		public readonly Dictionary<string, float> RetryAt = new Dictionary<string, float>();
		public int Total;
		public int Stored;
		public int Skipped;
		public int Units;
		public int SentInBatch;
	}

	private float nextRestedCheck;
	internal ShopQuote ShopOffer;
	private readonly Dictionary<long, ArenaRescueMarker> rescueMarkers = new Dictionary<long, ArenaRescueMarker>();
	private readonly List<Member> rescueTargets = new();
	private readonly List<long> expiredMarkers = new();
	private float nextRescueCheck;
	private float nextPerkHeal;
	private RiftRequest pendingPurchase;
	private float nextPurchaseRetry;
	private string repairRequest = "";
	private string healingRequest = "";
	internal FortressRecord SelectedFortress;
	private FortressPreview fortressPreview;
	private const string ReceiptKey = "dreadrifts.transfers.v1";
	private readonly Plugin plugin;
	public RunState Run;
	public RiftReply Last = new RiftReply();
	public bool Synced;
	public string GateId = "";
	public string Notice = "";
	public string Tab = "run";
	public int Page;
	public readonly List<BankRow> Rows = new List<BankRow>();
	public int TotalRows;
	public bool MenuOpen;
	public bool GateUnlocked;
	public bool GuardianAlive;
	public bool GateHasExpedition;
	public int GateDifficulty;
	public readonly List<SavedRunRow> Recoverable = new List<SavedRunRow>();
	public bool[] WorldBosses = new bool[0];
	public string WorldId = "";
	private float nextHello;
	private float nextSave;
	private float nextTeleport;
	private float nextArenaUpdate;
	private float nextTransferSave;
	private int profileSaveFrame;
	private float transferBatchStarted;
	private float transferBatchIdle;
	private readonly Dictionary<string, ItemReceipt> pendingProfileSaves = new Dictionary<string, ItemReceipt>();
	private readonly HashSet<string> durableReceipts = new HashSet<string>();
	private readonly Queue<ItemReceipt> commitQueue = new Queue<ItemReceipt>();
	private readonly HashSet<string> queuedCommits = new HashSet<string>();
	private ReceiptBook receiptCache;
	private string receiptCacheText;
	private string latestBankRequest = "";
	private float nextBankPoll;
	private long bankRevision;
	public const int BankPageSize = 48;
	private bool arenaReady;
	private string lastLootVisual = "";
	private string checkpointToken = "";
	private Position destination;
	private string openingGate = "";
	private long clockOffset;
	private long latestStateRevision;
	private ZNetPeer announcedPeer;
	private string nativeSpawnReason = "";
	private float nextSyncErrorLog;
	private readonly Dictionary<string, DepositSource> sources = new Dictionary<string, DepositSource>();
	private readonly HashSet<string> activeSaves = new HashSet<string>();
	private readonly HashSet<string> bankRefreshes = new HashSet<string>();
	private RiftUI ui;
	private bool resetting;
	private readonly Dictionary<string, WithdrawalTarget> withdrawalTargets = new Dictionary<string, WithdrawalTarget>();
	private NativeWarehouse chest;
	private QuickDepositBatch quickDeposit;
	internal int Coins
	{
		get
		{
			if (!Player.m_localPlayer)
			{
				return 0;
			}
			return InventoryCompatibility.GetInventories(Player.m_localPlayer).SelectMany((Inventory i) => i.GetAllItems()).Where(IsCoin)
				.Sum((ItemDrop.ItemData i) => i.m_stack);
		}
	}

	public bool ArenaReady
	{
		get
		{
			if (arenaReady)
			{
				return Run?.HasCheckpoint ?? false;
			}
			return false;
		}
	}

	public long PlayerId
	{
		get
		{
			if (!Player.m_localPlayer)
			{
				if (!Game.instance)
				{
					return 0L;
				}
				return Game.instance.GetPlayerProfile().GetPlayerID();
			}
			return Player.m_localPlayer.GetPlayerID();
		}
	}

	public Member Own
	{
		get
		{
			var members = Run?.Members;
			if (members == null || members.Count == 0) return null;
			long playerId = PlayerId;
			foreach (var member in members)
				if (member.PlayerId == playerId) return member;
			return null;
		}
	}
	public long ServerNow => RiftWire.Now + clockOffset;
	public bool InTrial => Own?.Present == true;

	public bool BetweenLevels
	{
		get
		{
			if (Run != null)
			{
				return !Expedition.IsCombat(Run);
			}
			return false;
		}
	}

	public bool QuickDepositActive => quickDeposit != null;
	public bool TransferBusy
	{
		get
		{
			if (pendingPurchase == null && quickDeposit == null && sources.Count <= 0 && activeSaves.Count <= 0)
			{
				if ((bool)Player.m_localPlayer && WorldId.Length > 0)
				{
					return ReadBook().Items.Any((ItemReceipt r) => r.World == WorldId && !r.Completed);
				}
				return false;
			}
			return true;
		}
	}

	internal bool WarehouseInputBusy
	{
		get
		{
			if (quickDeposit == null && pendingPurchase == null && !sources.Keys.Any((string id) => !activeSaves.Contains(id)) && !activeSaves.Any((string id) => !ReadBook().Items.Any((ItemReceipt r) => r.Id == id && r.World == WorldId)))
			{
				return pendingProfileSaves.Count >= 24;
			}
			return true;
		}
	}

	public string QuickDepositProgress
	{
		get
		{
			if (quickDeposit != null)
			{
				return "⟦dr_text_235⟧" + quickDeposit.Stored + "/" + quickDeposit.Total + "⟦dr_text_236⟧";
			}
			return "";
		}
	}

	private bool QuickBatchAwaitingReceipts
	{
		get
		{
			if (quickDeposit != null && quickDeposit.InFlight.Count > 0)
			{
				if (quickDeposit.SentInBatch >= 8 || quickDeposit.Remaining.Count <= 0)
				{
					return quickDeposit.InFlight.Keys.Any((string id) => !activeSaves.Contains(id));
				}
				return true;
			}
			return false;
		}
	}

	private void TickRoundRested(Player player)
	{
		if (Time.unscaledTime < nextRestedCheck)
		{
			return;
		}
		nextRestedCheck = Time.unscaledTime + 0.25f;
		if (!InTrial || !ArenaReady || Own.Dead || player.IsDead() || player.IsTeleporting() || Run.Phase != RunPhase.Combat || !Run.BattleRoster.Contains(PlayerId) || ServerNow < Run.StartedAtMs)
		{
			return;
		}
		string text = WorldId + ":" + Run.Id + ":" + Run.StartedAtMs;
		if (player.m_customData.TryGetValue("DreadRifts.RoundRested", out var value) && value == text)
		{
			return;
		}
		float num = Mathf.Max(0f, 600f - (float)(ServerNow - Run.StartedAtMs) / 1000f);
		if (num <= 0f)
		{
			player.m_customData["DreadRifts.RoundRested"] = text;
			return;
		}
		SEMan sEMan = player.GetSEMan();
		StatusEffect statusEffect = sEMan.GetStatusEffect("Rested".GetStableHashCode()) ?? sEMan.AddStatusEffect("Rested".GetStableHashCode(), resetTime: false, 0, 0f, -1);
		if (!(statusEffect == null))
		{
			statusEffect.m_ttl = Math.Max(statusEffect.m_ttl, statusEffect.GetDuration() + num);
			player.m_customData["DreadRifts.RoundRested"] = text;
		}
	}

	internal void QuoteShop(string product, string currency)
	{
		if (!TransferBusy && AtService("shop"))
		{
			ShopOffer = null;
			plugin.Wire.Request(new RiftRequest
			{
				Command = "shop_quote",
				RunId = Run.Id,
				EntryId = product,
				Encounter = currency
			});
		}
	}

	internal void ConfirmShop()
	{
		if (ShopOffer == null || TransferBusy || !AtService("shop"))
		{
			return;
		}
		if (ShopOffer.Currency == "Coins" && Coins < ShopOffer.Price)
		{
			Notice = "⟦dr_coins_missing⟧";
			ui.Refresh();
			return;
		}
		if (ShopOffer.Currency == "Coins")
		{
			activeSaves.Add(ShopOffer.Id);
		}
		pendingPurchase = new RiftRequest
		{
			Command = "shop_buy",
			RunId = Run.Id,
			Id = ShopOffer.Id
		};
		nextPurchaseRetry = Time.unscaledTime + 3f;
		plugin.Wire.Request(pendingPurchase);
	}

	private bool ApplyShopPayment(Transfer transfer, string run, ReceiptBook book, out ItemReceipt receipt)
	{
		receipt = null;
		int num = ArenaShop.Price(transfer.ShopProduct);
		if (!activeSaves.Contains(transfer.Id) || num <= 0 || transfer.Item.Prefab != "Coins" || transfer.Item.Quantity != num || Coins < num)
		{
			SendTransfer("cancel", transfer.Id, run);
			return false;
		}
		Inventory[] inventories = InventoryCompatibility.GetInventories(Player.m_localPlayer);
		var array = inventories.SelectMany((Inventory inv) => from item in inv.GetAllItems().Where(IsCoin)
			select new
			{
				Inventory = inv,
				Item = item
			}).ToArray();
		receipt = AddReceipt(book, transfer.Id, run);
		var array2 = array;
		foreach (var anon in array2)
		{
			int num3 = Math.Min(num, anon.Item.m_stack);
			num -= num3;
			anon.Item.m_stack -= num3;
			if (anon.Item.m_stack == 0)
			{
				anon.Inventory.GetAllItems().Remove(anon.Item);
			}
			if (num == 0)
			{
				break;
			}
		}
		Inventory[] array3 = inventories;
		for (int num2 = 0; num2 < array3.Length; num2++)
		{
			NativeItems.NotifyChanged(array3[num2]);
		}
		ShopOffer = null;
		return true;
	}

	private void TickTeamplay(Player player)
	{
		if (Time.unscaledTime >= nextRescueCheck)
		{
			nextRescueCheck = Time.unscaledTime + 0.2f;
			RefreshRescueMarkers();
		}
		if (!(Time.unscaledTime >= nextPerkHeal))
		{
			return;
		}
		nextPerkHeal = Time.unscaledTime + 5f;
		if (InTrial && Run.Phase == RunPhase.Combat && !Own.Dead && !player.IsDead())
		{
			int num2 = ArenaProgress.Stacks(Run, PlayerId, 2);
			if (num2 > 0)
			{
				player.Heal((float)num2 * 3f);
			}
		}
	}

	private void RefreshRescueMarkers()
	{
		var own = Own;
		bool active = own != null && own.Present && !own.Dead && Run.Phase == RunPhase.Combat;
		if (!active && rescueMarkers.Count == 0) return;
		try
		{
			if (active)
			{
				long now = ServerNow;
				foreach (var member in Run.Members)
					if (member.PlayerId != own.PlayerId && member.Dead && member.Connected && member.Present &&
						member.DeathPosition != null && member.RespawnAtMs > now)
						rescueTargets.Add(member);
			}

			foreach (var pair in rescueMarkers)
			{
				bool keep = false;
				foreach (var member in rescueTargets)
					if (member.PlayerId == pair.Key && member.DeathSerial == pair.Value.Member.DeathSerial)
					{
						keep = true;
						break;
					}
				if (!keep) expiredMarkers.Add(pair.Key);
			}
			foreach (long id in expiredMarkers)
			{
				var marker = rescueMarkers[id];
				if (marker) UnityEngine.Object.Destroy(marker.gameObject);
				rescueMarkers.Remove(id);
			}
			foreach (var member in rescueTargets)
				if (!rescueMarkers.ContainsKey(member.PlayerId))
					rescueMarkers[member.PlayerId] = ArenaRescueMarker.Create(member, Run.Id);
		}
		finally
		{
			rescueTargets.Clear();
			expiredMarkers.Clear();
		}
	}

	internal void InterruptRescue()
	{
		foreach (ArenaRescueMarker value in rescueMarkers.Values)
		{
			value.Interrupt();
		}
		Send("revive_hurt");
	}

	private void ResetTeamplay()
	{
		foreach (ArenaRescueMarker value in rescueMarkers.Values)
		{
			if ((bool)value)
			{
				UnityEngine.Object.Destroy(value.gameObject);
			}
		}
		rescueMarkers.Clear();
		nextRescueCheck = (nextPerkHeal = 0f);
	}

	internal void ChoosePerk(PerkChoice choice, int perk)
	{
		plugin.Wire.Request(new RiftRequest
		{
			Command = "choose_perk",
			RunId = Run.Id,
			Encounter = choice.Encounter,
			Number = perk
		});
	}

	private static bool IsCoin(ItemDrop.ItemData item)
	{
		if (item != null && (bool)item.m_dropPrefab && item.m_dropPrefab.name == "Coins")
		{
			return !item.m_equipped;
		}
		return false;
	}

	internal bool AtService(string action)
	{
		if (!InTrial || !Player.m_localPlayer || !ArenaUpgrades.ServicesOpen(Run) || Own.Dead || Player.m_localPlayer.IsDead())
		{
			return false;
		}
		ArenaRuntime arenaRuntime = ArenaRuntime.Find(Run.Id, Player.m_localPlayer.transform.position);
		if (arenaRuntime != null && arenaRuntime.Id == Run.ArenaId)
		{
			return Vector3.Distance(Player.m_localPlayer.transform.position, arenaRuntime.ServicePoint(action)) <= 4.5f;
		}
		return false;
	}

	internal void BuyBallista(int slot)
	{
		if (TransferBusy || !AtService("upgrades"))
		{
			Notice = "⟦dr_service_near⟧";
			ui.Refresh();
			return;
		}
		if (Coins < 100)
		{
			Notice = "⟦dr_coins_missing⟧";
			ui.Refresh();
			return;
		}
		string text = Guid.NewGuid().ToString("N");
		activeSaves.Add(text);
		pendingPurchase = new RiftRequest
		{
			Command = "buy_ballista",
			RunId = Run.Id,
			Id = text,
			Number = slot
		};
		nextPurchaseRetry = Time.unscaledTime + 3f;
		plugin.Wire.Request(pendingPurchase);
		ui.Refresh();
	}

	private void TickUpgradeMenu()
	{
		if (pendingPurchase != null && Time.unscaledTime >= nextPurchaseRetry)
		{
			nextPurchaseRetry = Time.unscaledTime + 3f;
			plugin.Wire.Request(pendingPurchase);
		}
		if (MenuOpen && ((Tab == "upgrades" && !AtService("upgrades")) || (Tab == "shop" && !AtService("shop"))))
		{
			Close();
		}
	}

	private bool ApplyBallistaPayment(Transfer transfer, string runId, ReceiptBook book, out ItemReceipt receipt)
	{
		receipt = null;
		if (!activeSaves.Contains(transfer.Id) || transfer.Item.Prefab != "Coins" || transfer.Item.Quantity != 100 || Coins < 100)
		{
			Notice = "⟦dr_coins_missing⟧";
			SendTransfer("cancel", transfer.Id, runId);
			return false;
		}
		Inventory[] inventories = InventoryCompatibility.GetInventories(Player.m_localPlayer);
		var array = inventories.SelectMany((Inventory inv) => from item in inv.GetAllItems().Where(IsCoin)
			select new
			{
				Inventory = inv,
				Item = item
			}).ToArray();
		receipt = AddReceipt(book, transfer.Id, runId);
		int num = 100;
		var array2 = array;
		foreach (var anon in array2)
		{
			int num3 = Math.Min(num, anon.Item.m_stack);
			anon.Item.m_stack -= num3;
			num -= num3;
			if (anon.Item.m_stack == 0)
			{
				anon.Inventory.GetAllItems().Remove(anon.Item);
			}
			if (num == 0)
			{
				break;
			}
		}
		Inventory[] array3 = inventories;
		for (int num2 = 0; num2 < array3.Length; num2++)
		{
			NativeItems.NotifyChanged(array3[num2]);
		}
		return true;
	}

	private void RequestRepair()
	{
		if (AtService("repair"))
		{
			repairRequest = Guid.NewGuid().ToString("N");
			plugin.Wire.Request(new RiftRequest
			{
				Command = "repair",
				RunId = Run.Id,
				Id = repairRequest
			});
		}
	}

	internal void ChangeDifficulty(Difficulty difficulty)
	{
		plugin.Wire.Request(new RiftRequest
		{
			Command = "difficulty",
			RunId = Run.Id,
			Number = (int)difficulty
		});
	}

	internal void SelectLevel(int stage, int level)
	{
		plugin.Wire.Request(new RiftRequest
		{
			Command = "select_level",
			RunId = Run.Id,
			Stage = stage,
			Level = level
		});
	}

	private void RequestHealing()
	{
		if (AtService("heal"))
		{
			healingRequest = Guid.NewGuid().ToString("N");
			plugin.Wire.Request(new RiftRequest
			{
				Command = "heal",
				RunId = Run.Id,
				Id = healingRequest
			});
		}
	}

	private void ResetFortress()
	{
		if ((bool)fortressPreview)
		{
			UnityEngine.Object.Destroy(fortressPreview.gameObject);
		}
		fortressPreview = null;
		SelectedFortress = null;
	}

	internal void OpenFortress(FortressRecord fort)
	{
		if (fort.Owner != PlayerId)
		{
			RiftLocalization.Message(Player.m_localPlayer, MessageHud.MessageType.Center, "⟦dr_fortress_owner_only⟧");
			return;
		}
		Close();
		SelectedFortress = fort;
		Tab = "fortress";
		Notice = "";
		MenuOpen = true;
		ui.Refresh();
	}

	internal void UseBlueprint(Inventory inventory, ItemDrop.ItemData item)
	{
		if (TransferBusy || InTrial || !Synced)
		{
			Notice = "⟦dr_fortress_outside⟧";
			ShowFortressNotice();
			return;
		}
		if (FortressAssets.Data(item, "dr_fortress_owner") != PlayerId.ToString())
		{
			Notice = "⟦dr_fortress_owner_only⟧";
			ShowFortressNotice();
			return;
		}
		try
		{
			StartFortressPreview(new RiftRequest
			{
				Command = "fortress_prepare",
				Id = Guid.NewGuid().ToString("N"),
				RunId = FortressAssets.Data(item, "dr_fortress_run"),
				Item = NativeItems.EncodeAmount(item, 1)
			}, inventory, item);
		}
		catch (Exception ex)
		{
			Notice = ex.Message;
			ShowFortressNotice();
			plugin.Fail(ex);
		}
	}

	internal void MoveSelectedFortress()
	{
		if (SelectedFortress != null && !TransferBusy)
		{
			pendingPurchase = new RiftRequest
			{
				Command = "fortress_move",
				RunId = SelectedFortress.Run,
				EntryId = SelectedFortress.Id,
				Number = SelectedFortress.Revision,
				Id = Guid.NewGuid().ToString("N")
			};
			nextPurchaseRetry = Time.unscaledTime + 3f;
			plugin.Wire.Request(pendingPurchase);
		}
	}

	internal void PackSelectedFortress()
	{
		if (SelectedFortress != null && !TransferBusy)
		{
			string text = Guid.NewGuid().ToString("N");
			activeSaves.Add(text);
			pendingPurchase = new RiftRequest
			{
				Command = "fortress_pack",
				RunId = SelectedFortress.Run,
				EntryId = SelectedFortress.Id,
				Number = SelectedFortress.Revision,
				Id = text
			};
			nextPurchaseRetry = Time.unscaledTime + 3f;
			plugin.Wire.Request(pendingPurchase);
		}
	}

	private void StartFortressPreview(RiftRequest request, Inventory inventory = null, ItemDrop.ItemData item = null)
	{
		FortressAssets.EnsureTemplate();
		ResetFortress();
		Close();
		if ((bool)InventoryGui.instance)
		{
			InventoryGui.instance.Hide();
		}
		fortressPreview = new GameObject("DreadRifts fortress preview").AddComponent<FortressPreview>();
		fortressPreview.Initialize(request, inventory, item);
	}

	internal void ConfirmFortressPreview(RiftRequest request, Inventory inventory, ItemDrop.ItemData item)
	{
		if (TransferBusy)
		{
			return;
		}
		if (request.Command == "fortress_prepare")
		{
			if (inventory == null || item == null || !inventory.GetAllItems().Contains(item))
			{
				return;
			}
			sources[request.Id] = new DepositSource
			{
				Inventory = inventory,
				Item = item
			};
			activeSaves.Add(request.Id);
		}
		pendingPurchase = request;
		nextPurchaseRetry = Time.unscaledTime + 3f;
		ResetFortress();
		Notice = "⟦dr_fortress_checking⟧";
		ShowFortressNotice();
		plugin.Wire.Request(request);
	}

	private bool ReceiveFortress(RiftReply reply)
	{
		if (!reply.Command.StartsWith("fortress_", StringComparison.Ordinal))
		{
			return false;
		}
		if (reply.Command == "fortress_preview")
		{
			if (pendingPurchase?.Id != reply.Id || pendingPurchase.Flag)
			{
				return true;
			}
			pendingPurchase = null;
			FortressRecord fortress = reply.Fortress;
			StartFortressPreview(new RiftRequest
			{
				Command = "fortress_move",
				Id = reply.Id,
				RunId = fortress.Run,
				EntryId = fortress.Id,
				Number = fortress.Revision,
				Flag = true
			});
		}
		else if (reply.Command == "fortress_accepted")
		{
			if (pendingPurchase?.Id == reply.Id)
			{
				pendingPurchase = null;
			}
			Notice = "⟦dr_fortress_building⟧";
			ShowFortressNotice();
		}
		else if (reply.Command == "fortress_wait")
		{
			Notice = reply.Message;
			ShowFortressNotice();
		}
		else if (reply.Command == "fortress_done")
		{
			Notice = reply.Message;
			ShowFortressNotice();
		}
		return true;
	}

	private void ShowFortressNotice()
	{
		if ((bool)Player.m_localPlayer)
		{
			RiftLocalization.Message(Player.m_localPlayer, MessageHud.MessageType.Center, Notice);
		}
		ui.Refresh();
	}

	internal void CirclePresence(bool eligible)
	{
		if (InTrial && PartyCircle.Action(Run) != CircleAction.None)
		{
			plugin.Wire.Request(new RiftRequest
			{
				Command = "circle_presence",
				RunId = Run.Id,
				Encounter = PartyCircle.Token(Run),
				Flag = (eligible && !TransferBusy)
			});
		}
	}

	public RiftClient(Plugin plugin)
	{
		this.plugin = plugin;
		ui = new RiftUI(this);
	}

	internal bool UseNativeSpawn(string reason)
	{
		if (nativeSpawnReason != reason)
		{
			nativeSpawnReason = reason;
			plugin.LogInfo("World entry uses native spawn; " + reason);
		}
		return true;
	}

	public void TickUI()
	{
		try
		{
			if (!Game.instance || (!Player.m_localPlayer && !ArenaSpectator.Active) || GUIManager.IsHeadless() || SceneManager.GetActiveScene().name != "main")
			{
				Close();
				return;
			}
			if (MenuOpen && (Input.GetKeyDown(KeyCode.Escape) || plugin.MenuKey.Value.IsDown() || Menu.IsVisible()))
			{
				Close();
			}
			else if (!MenuOpen && chest == null && Run != null && !Menu.IsVisible() && plugin.MenuKey.Value.IsDown())
			{
				MenuOpen = true;
				Tab = ((Run.Phase == RunPhase.Intermission) ? "complete_level" : "run");
				ui.Refresh();
			}
			if (RiftLocalization.Tick())
			{
				ui.Refresh();
			}
			ui.Tick();
		}
		catch (Exception error)
		{
			Close();
			plugin.Fail(error);
		}
	}

	public void Tick()
	{
		if (!Game.instance || GUIManager.IsHeadless())
		{
			return;
		}
		if (Time.unscaledTime >= nextHello)
		{
			nextHello = Time.unscaledTime + 3f;
			if (!ZNet.instance.IsServer())
			{
				ZNetPeer serverPeer = ZNet.instance.GetServerPeer();
				if (serverPeer == null || !serverPeer.IsReady() || PlayerId == 0L)
				{
					return;
				}
				if (announcedPeer != serverPeer)
				{
					serverPeer.m_rpc.Invoke("PlayerID", PlayerId);
					announcedPeer = serverPeer;
				}
			}
			plugin.Wire.Request(new RiftRequest
			{
				Command = "hello"
			});
		}
		if (MenuOpen && (Tab == "bank" || Tab == "rewards") && Time.unscaledTime >= nextBankPoll && !TransferBusy)
		{
			nextBankPoll = Time.unscaledTime + 2f;
			if (latestStateRevision > bankRevision)
			{
				Bank(Tab == "rewards", Page, open: false);
			}
		}
		chest?.Tick();
		ArenaSpectator.Tick();
		Player localPlayer = Player.m_localPlayer;
		if (InTrial && Run.HasCheckpoint && Time.unscaledTime >= nextArenaUpdate)
		{
			nextArenaUpdate = Time.unscaledTime + 0.25f;
			arenaReady = ArenaRuntime.TryEnsure(Run, out var arena) && arena.CheckpointSupported();
			string text = Run.Id + ":" + Run.Stage + ":" + Run.Level + ":" + Run.Attempt;
			if (checkpointToken != text)
			{
				checkpointToken = text;
				if (!Own.Dead)
				{
					destination = Run.Checkpoint.Copy();
				}
			}
		}
		if (!localPlayer)
		{
			return;
		}
		if (openingGate.Length > 0 && RiftGate.HasOpened(openingGate))
		{
			openingGate = "";
		}
		if (InTrial && ArenaReady && destination == null && !localPlayer.IsDead() && !localPlayer.IsTeleporting())
		{
			ArenaRuntime arenaRuntime = ArenaRuntime.Find(Run.Id, RiftWire.Vec(Run.Checkpoint));
			if (arenaRuntime != null && !arenaRuntime.Geometry.Contains(localPlayer.transform.position))
			{
				destination = Run.Checkpoint.Copy();
			}
		}
		if (destination != null && (!InTrial || ArenaReady) && openingGate.Length == 0 && !localPlayer.IsDead() && !localPlayer.IsTeleporting() && Time.unscaledTime >= nextTeleport)
		{
			Vector3 vector = RiftWire.Vec(destination);
			if (Vector3.Distance(localPlayer.transform.position, vector) < 3f && (!InTrial || ArenaReady))
			{
				destination = null;
			}
			else
			{
				Quaternion rot = localPlayer.transform.rotation;
				if (InTrial)
				{
					ArenaRuntime arenaRuntime2 = ArenaRuntime.Find(Run.Id, vector);
					if (arenaRuntime2 != null)
					{
						rot = arenaRuntime2.ArrivalRotation;
					}
				}
				else if (Run != null)
				{
					ZDO zDO = RiftWire.FindGate(Run.GateId);
					if (zDO != null && Vector3.Distance(vector, zDO.GetPosition()) < 15f)
					{
						rot = zDO.GetRotation();
					}
				}
				nextTeleport = Time.unscaledTime + 4f;
				localPlayer.TeleportTo(vector, rot, distantTeleport: true);
			}
		}
		if (Own != null && Own.Dead && !localPlayer.IsDead() && ServerNow >= Own.RespawnAtMs)
		{
			Send("respawn");
		}
		if (Time.unscaledTime >= nextSave)
		{
			nextSave = Time.unscaledTime + 5f;
			ReconcileReceipts();
		}
		FlushTransferSaves();
		TickQuickDeposit();
		TickUpgradeMenu();
		TickRoundRested(localPlayer);
		TickTeamplay(localPlayer);
	}

	public void Receive(RiftReply reply)
	{
		if (reply.Error.Length > 0)
		{
			if (reply.Command == "hello" && Time.unscaledTime >= nextSyncErrorLog)
			{
				nextSyncErrorLog = Time.unscaledTime + 30f;
				plugin.LogInfo("Expedition sync delayed: " + reply.Error);
			}
			Notice = reply.Error;
			chest?.Error(reply);
			if ((reply.Command == "circle" || reply.Command == "enter" || reply.Command == "open_gate" || reply.Command == "leave_gate") && (bool)Player.m_localPlayer)
			{
				RiftLocalization.Message(Player.m_localPlayer, MessageHud.MessageType.Center, reply.Error);
			}
			if (reply.Command == "enter")
			{
				openingGate = "";
			}
			if (reply.Command == "buy_ballista" || reply.Command == "shop_buy")
			{
				pendingPurchase = null;
				activeSaves.Remove(reply.Id);
			}
			if (reply.Command.StartsWith("fortress_", StringComparison.Ordinal))
			{
				pendingPurchase = null;
				ShowFortressNotice();
			}
			if (reply.Command == "deposit" || reply.Command == "withdraw" || reply.Command.StartsWith("fortress_", StringComparison.Ordinal))
			{
				sources.Remove(reply.Id);
				withdrawalTargets.Remove(reply.Id);
				activeSaves.Remove(reply.Id);
			}
			QuickDepositError(reply);
			if (reply.Command != "actor_dead" && reply.Command != "adopt")
			{
				ui.Refresh();
			}
			return;
		}
		if ((reply.Command == "bank" || reply.Command == "rewards") && chest != null)
		{
			chest.Receive(reply);
			return;
		}
		clockOffset = reply.ServerTimeMs - RiftWire.Now;
		if (reply.Command == "actor_ack")
		{
			RiftActor.Acknowledge(reply.NetworkId);
			return;
		}
		if (reply.WorldId.Length > 0)
		{
			WorldId = reply.WorldId;
		}
		if (ReceiveFortress(reply))
		{
			return;
		}
		if (reply.Command == "hello")
		{
			Synced = true;
		}
		long num = latestStateRevision;
		if (reply.Command != "transfer" && reply.Revision < latestStateRevision)
		{
			if (reply.Run?.Id == Run?.Id && Own != null)
			{
				if (reply.Command == "leave" && !Own.Present)
				{
					openingGate = "";
					destination = reply.Destination;
					Close();
				}
				else if (reply.Command == "enter" && Own.Present && !Own.Dead)
				{
					openingGate = reply.GateId;
					destination = (Run.HasCheckpoint ? Run.Checkpoint.Copy() : null);
					Close();
				}
			}
			return;
		}
		if (reply.Command != "transfer")
		{
			latestStateRevision = Math.Max(latestStateRevision, reply.Revision);
		}
		bool flag = reply.WorldBosses.Length != 0 && !reply.WorldBosses.SequenceEqual(WorldBosses);
		if (reply.WorldBosses.Length != 0)
		{
			WorldBosses = reply.WorldBosses;
		}
		if (reply.Run != null && reply.Command != "transfer")
		{
			bool flag2 = Run?.Id == reply.Run.Id && Run.Phase == RunPhase.Combat && reply.Run.Phase == RunPhase.Intermission;
			bool flag3 = reply.Run.Phase == RunPhase.Combat && (Run?.Id != reply.Run.Id || Run.Phase != RunPhase.Combat);
			bool flag4 = Run?.ArenaId != reply.Run.ArenaId || Run?.Stage != reply.Run.Stage;
			Run = reply.Run;
			string text = Run.Id + ":" + Run.LootCollectedAtMs;
			if (InTrial && Run.LootCollectedAtMs > 0 && ServerNow - Run.LootCollectedAtMs < 5000 && text != lastLootVisual)
			{
				lastLootVisual = text;
				if ((bool)Player.m_localPlayer)
				{
					ArenaRuntime arenaRuntime = ArenaRuntime.Find(Run.Id, Player.m_localPlayer.transform.position);
					if (arenaRuntime != null && plugin.EffectsIntensity.Value > 0f)
					{
						foreach (Position lootOrigin in Run.LootOrigins)
						{
							RiftLootFlight.Show(RiftWire.Vec(lootOrigin), arenaRuntime.WarehousePoint);
						}
					}
				}
			}
			if (InTrial && (bool)Player.m_localPlayer && Run.LootSummaryAtMs > 0 && ServerNow - Run.LootSummaryAtMs < 15000)
			{
				string text2 = WorldId + ":" + Run.LootSummaryEncounter;
				if (!Player.m_localPlayer.m_customData.TryGetValue("dreadrifts.loot.summary", out var value) || value != text2)
				{
					Player.m_localPlayer.m_customData["dreadrifts.loot.summary"] = text2;
					RiftLocalization.Message(Player.m_localPlayer, MessageHud.MessageType.Center, "⟦dr_loot_round_total⟧" + Run.LootSummaryUnits);
				}
			}
			if (!Run.HasCheckpoint | flag4)
			{
				arenaReady = false;
				destination = null;
				checkpointToken = "";
				nextArenaUpdate = 0f;
			}
			if (flag3 && InTrial)
			{
				Close();
			}
			if (flag2 && InTrial && !Own.Dead)
			{
				Tab = "complete_level";
			}
		}
		if (reply.Command == "shop_quote")
		{
			ShopOffer = reply.ShopQuote;
		}
		if (reply.Command == "shop_bought")
		{
			pendingPurchase = null;
			ShopOffer = null;
			Notice = "⟦dr_shop_delivered⟧";
		}
		Last = reply;
		switch (reply.Command)
		{
		case "open_gate":
			Close();
			Notice = "⟦dr_text_194⟧";
			if ((bool)Player.m_localPlayer)
			{
				RiftLocalization.Message(Player.m_localPlayer, MessageHud.MessageType.Center, Notice);
			}
			break;
		case "gate_view":
			if (reply.Run == null && !InTrial)
			{
				Run = null;
			}
			GateId = reply.GateId;
			GateUnlocked = reply.GateUnlocked;
			GuardianAlive = reply.GuardianAlive;
			GateHasExpedition = reply.GateHasExpedition;
			GateDifficulty = reply.GateDifficulty;
			Recoverable.Clear();
			Recoverable.AddRange(reply.Recoverable);
			Tab = "gate";
			MenuOpen = true;
			break;
		case "enter":
		{
			openingGate = reply.GateId;
			RunState run = Run;
			destination = ((run != null && run.HasCheckpoint) ? reply.Destination : null);
			Close();
			break;
		}
		case "leave":
			openingGate = "";
			destination = reply.Destination;
			Close();
			break;
		case "bank":
		case "rewards":
			if (reply.Id != latestBankRequest)
			{
				bankRefreshes.Remove(reply.Id);
			}
			else if (!bankRefreshes.Remove(reply.Id) || (MenuOpen && !(Tab != reply.Command)))
			{
				bankRevision = reply.Revision;
				Rows.Clear();
				Rows.AddRange(reply.Rows);
				Page = reply.Page;
				TotalRows = reply.TotalRows;
				Tab = reply.Command;
				MenuOpen = true;
			}
			break;
		case "repair":
			if ((bool)Player.m_localPlayer && AtService("repair") && reply.Id == repairRequest && reply.Message == NextLevelCircle.Encounter(Run))
			{
				repairRequest = "";
				Notice = "⟦dr_text_195⟧" + NativeItems.RepairDurability(Player.m_localPlayer) + ".";
				if (!NativeProfileSave.TrySave(Player.m_localPlayer, out var error))
				{
					Notice = Notice + " " + error;
				}
				RiftLocalization.Message(Player.m_localPlayer, MessageHud.MessageType.Center, Notice);
			}
			break;
		case "transfer":
			HandleTransfer(reply.Transfer, reply.Run?.Id);
			if (reply.Run?.Id == Run?.Id)
			{
				Transfer transfer = reply.Transfer;
				if (transfer != null && transfer.Phase == TransferPhase.Prepared && ReadBook().Items.Any((ItemReceipt x) => x.World == WorldId && x.Run == Run.Id && x.Id == reply.Transfer.Id))
				{
					chest?.PreviewTransfer(reply.Transfer);
				}
			}
			if (reply.Run?.Id == Run?.Id)
			{
				Transfer transfer2 = reply.Transfer;
				if (transfer2 == null || transfer2.Phase != TransferPhase.Prepared)
				{
					chest?.ApplyTransfer(reply);
				}
			}
			break;
		case "difficulty":
			Notice = reply.Message;
			break;
		case "select_level":
			Close();
			Notice = reply.Message;
			break;
		case "heal":
			if ((bool)Player.m_localPlayer && !Player.m_localPlayer.IsDead() && AtService("heal") && reply.Id == healingRequest && reply.Message == NextLevelCircle.Encounter(Run))
			{
				healingRequest = "";
				Player.m_localPlayer.Heal(Player.m_localPlayer.GetMaxHealth());
				Notice = "⟦dr_healed⟧";
				RiftLocalization.Message(Player.m_localPlayer, MessageHud.MessageType.Center, Notice);
			}
			break;
		}
		if (reply.Command == "hello" && (bool)Player.m_localPlayer)
		{
			ReceiptBook receiptBook = ReadBook();
			foreach (PendingRunTransfer pending in reply.OtherPending)
			{
				ItemReceipt itemReceipt = receiptBook.Items.FirstOrDefault((ItemReceipt x) => x.World == WorldId && x.Run == pending.Run && x.Id == pending.Transfer.Id);
				if (itemReceipt != null)
				{
					SaveAndCommit(itemReceipt);
				}
				else if (!sources.ContainsKey(pending.Transfer.Id) && !activeSaves.Contains(pending.Transfer.Id))
				{
					SendTransfer("cancel", pending.Transfer.Id, pending.Run);
				}
			}
			foreach (Transfer pending2 in reply.Pending)
			{
				if (receiptBook.Items.FirstOrDefault((ItemReceipt x) => x.World == WorldId && x.Run == Run?.Id && x.Id == pending2.Id) == null && !sources.ContainsKey(pending2.Id) && !activeSaves.Contains(pending2.Id))
				{
					SendTransfer("cancel", pending2.Id);
				}
			}
		}
		if ((!QuickDepositActive || (reply.Command != "transfer" && reply.Command != "state" && reply.Command != "hello")) && (((reply.Command != "state" && reply.Command != "hello") || reply.Revision > num) | flag))
		{
			ui.Refresh();
		}
	}

	public void OpenGate(string id)
	{
		GateId = id;
		Notice = "";
		plugin.Wire.Request(new RiftRequest
		{
			Command = "gate_view",
			GateId = id
		});
	}

	public void Enter(int difficulty)
	{
		if ((bool)Player.m_localPlayer)
		{
			if (!RiftAssets.HasKey(Player.m_localPlayer, GateId))
			{
				Notice = "⟦dr_text_073⟧";
				ui.Refresh();
				return;
			}
			plugin.Wire.Request(new RiftRequest
			{
				Command = "open_gate",
				GateId = GateId,
				Number = difficulty,
				Item = NativeItems.Encode(RiftAssets.FindKey(Player.m_localPlayer, GateId))
			});
		}
	}

	internal void EnterInside(string gateId)
	{
		Player localPlayer = Player.m_localPlayer;
		ItemDrop.ItemData itemData = RiftAssets.FindKey(localPlayer, gateId);
		if ((bool)localPlayer && !localPlayer.IsDead() && !localPlayer.IsTeleporting() && !InTrial && itemData != null)
		{
			ZDO zDO = RiftWire.FindGate(gateId);
			if (zDO != null && RiftGate.ContainsEntry(Quaternion.Inverse(zDO.GetRotation()) * (localPlayer.transform.position - zDO.GetPosition())) && RiftGate.HasOpened(gateId))
			{
				plugin.Wire.Request(new RiftRequest
				{
					Command = "enter",
					GateId = gateId,
					Item = NativeItems.Encode(itemData)
				});
			}
		}
	}

	public void Recall()
	{
		plugin.Wire.Request(new RiftRequest
		{
			Command = "guardian",
			GateId = GateId
		});
	}

	public void RecoverGate(string runId)
	{
		if (!Player.m_localPlayer || !RiftAssets.HasKey(Player.m_localPlayer, GateId))
		{
			Notice = "⟦dr_text_196⟧";
			ui.Refresh();
			return;
		}
		plugin.Wire.Request(new RiftRequest
		{
			Command = "recover_gate",
			GateId = GateId,
			RunId = runId,
			Item = NativeItems.Encode(RiftAssets.FindKey(Player.m_localPlayer, GateId))
		});
	}

	public void RestartGate()
	{
		plugin.Wire.Request(new RiftRequest
		{
			Command = "restart_gate",
			GateId = GateId
		});
	}

	public void Send(string command, bool flag = true)
	{
		if (Run != null)
		{
			plugin.Wire.Request(new RiftRequest
			{
				Command = command,
				RunId = Run.Id,
				Flag = flag
			});
		}
	}

	public void ReadyForWave(string command)
	{
		if (TransferBusy)
		{
			Notice = "⟦dr_text_197⟧";
			ui.Refresh();
		}
		else
		{
			Notice = "⟦dr_text_198⟧";
			Close();
		}
	}

	public void EnterNextCircle()
	{
		if (!TransferBusy && NextLevelCircle.Available(Run) && Own != null && !Own.Dead)
		{
			CirclePresence(eligible: true);
		}
	}

	public void Bank(bool rewards = false, int page = 0, bool open = true)
	{
		if (Run != null && (bool)Player.m_localPlayer)
		{
			if (!open && chest != null)
			{
				chest.Refresh();
				return;
			}
			Close();
			chest = new NativeWarehouse(this, rewards);
			chest.Open();
		}
	}

	internal void RequestChestPage(string id, int page, bool rewards, string knownStamp = "")
	{
		plugin.Wire.Request(new RiftRequest
		{
			Command = "bank",
			RunId = Run.Id,
			Id = id,
			Page = page,
			Flag = rewards,
			KnownBankStamp = knownStamp
		});
	}

	internal void ChestClosed(NativeWarehouse closed)
	{
		if (chest == closed)
		{
			chest = null;
		}
	}

	public void Station(string action)
	{
		Notice = "";
		if (!BetweenLevels && action != "altar")
		{
			Notice = "⟦dr_text_199⟧";
			MenuOpen = true;
			Tab = "run";
			ui.Refresh();
			return;
		}
		switch (action)
		{
		case "bank":
			Bank();
			break;
		case "reward":
			Bank(rewards: true);
			break;
		case "repair":
			RequestRepair();
			break;
		case "shop":
			if (AtService("shop"))
			{
				ShopOffer = null;
				MenuOpen = true;
				Tab = "shop";
				ui.Refresh();
			}
			break;
		case "upgrades":
			if (AtService("upgrades"))
			{
				MenuOpen = true;
				Tab = "upgrades";
				ui.Refresh();
			}
			break;
		case "heal":
			RequestHealing();
			break;
		case "exit":
			MenuOpen = true;
			Tab = "exit";
			ui.Refresh();
			break;
		default:
			MenuOpen = true;
			Tab = "run";
			ui.Refresh();
			break;
		}
	}

	public void Close()
	{
		chest?.Close();
		chest = null;
		MenuOpen = false;
		latestBankRequest = "";
		bankRefreshes.Clear();
		ui.Close();
	}

	public void Deposit(Inventory inventory, ItemDrop.ItemData item, int amount = 0, string targetId = "")
	{
		if (Run != null && (bool)Player.m_localPlayer && InventoryCompatibility.GetInventories(Player.m_localPlayer).Contains(inventory) && inventory.GetAllItems().Contains(item))
		{
			if (RiftAssets.IsGateKey(item))
			{
				Notice = "⟦dr_text_055⟧";
				ui.Refresh();
				return;
			}
			if (item.m_equipped)
			{
				Notice = "⟦dr_text_200⟧";
				ui.Refresh();
				return;
			}
			if ((chest != null) ? WarehouseInputBusy : TransferBusy)
			{
				Notice = "⟦dr_text_201⟧";
				ui.Refresh();
				return;
			}
			ItemPayload item2 = NativeItems.EncodeAmount(item, (amount > 0) ? amount : item.m_stack);
			string text = Guid.NewGuid().ToString("N");
			sources[text] = new DepositSource
			{
				Inventory = inventory,
				Item = item
			};
			plugin.Wire.Request(new RiftRequest
			{
				Command = "deposit",
				RunId = Run.Id,
				Id = text,
				Item = item2,
				EntryId = targetId
			});
		}
	}

	public void Withdraw(BankRow row, int amount = 0, Inventory target = null, Vector2i? position = null)
	{
		if (Run != null && (bool)Player.m_localPlayer && !row.Reserved)
		{
			if (row.RewardId.Length == 0 && Run.WarehouseLocked)
			{
				Notice = Expedition.WarehouseLockMessage(Run);
				RiftLocalization.Message(Player.m_localPlayer, MessageHud.MessageType.Center, Notice);
				return;
			}
			if ((chest != null) ? WarehouseInputBusy : TransferBusy)
			{
				Notice = "⟦dr_text_201⟧";
				ui.Refresh();
				return;
			}
			string text = Guid.NewGuid().ToString("N");
			activeSaves.Add(text);
			withdrawalTargets[text] = new WithdrawalTarget
			{
				Inventory = (target ?? Player.m_localPlayer.GetInventory()),
				Position = position
			};
			plugin.Wire.Request(new RiftRequest
			{
				Command = "withdraw",
				RunId = Run.Id,
				Id = text,
				EntryId = row.Id,
				RewardId = row.RewardId,
				Number = amount
			});
		}
	}

	private void HandleTransfer(Transfer transfer, string runId)
	{
		if (transfer == null || !Player.m_localPlayer || string.IsNullOrEmpty(runId))
		{
			return;
		}
		if (transfer.PlayerId != PlayerId)
		{
			throw new InvalidOperationException("⟦dr_error_121⟧");
		}
		if (pendingPurchase?.Id == transfer.Id)
		{
			pendingPurchase = null;
		}
		ReceiptBook receiptBook = ReadBook();
		ItemReceipt receipt = receiptBook.Items.FirstOrDefault((ItemReceipt x) => x.Id == transfer.Id && x.Run == runId && x.World == WorldId);
		if (transfer.Phase == TransferPhase.Cancelled)
		{
			if (transfer.Kind == TransferKind.Ballista && Run?.Id == runId)
			{
				Run.ReservedBallistaMask &= ~(1 << transfer.BallistaSlot);
			}
			sources.Remove(transfer.Id);
			withdrawalTargets.Remove(transfer.Id);
			activeSaves.Remove(transfer.Id);
			Notice = "⟦dr_text_202⟧";
			CompleteQuickStack(transfer, runId);
			return;
		}
		if (transfer.Phase == TransferPhase.Committed)
		{
			if (receipt == null)
			{
				throw new InvalidOperationException("⟦dr_error_122⟧");
			}
			receipt.Completed = true;
			WriteBook(receiptBook);
			pendingProfileSaves.Remove(transfer.Id);
			sources.Remove(transfer.Id);
			withdrawalTargets.Remove(transfer.Id);
			activeSaves.Remove(transfer.Id);
			ref string notice = ref Notice;
			string text;
			if (transfer.Kind == TransferKind.Ballista)
			{
				text = "⟦dr_ballista_bought⟧";
			}
			else
			{
				text = ((transfer.Kind == TransferKind.Shop) ? "⟦dr_shop_delivered⟧" : "⟦dr_text_203⟧");
			}
			notice = text;
			if (transfer.Kind == TransferKind.FortressPlace || transfer.Kind == TransferKind.FortressPack)
			{
				Notice = "⟦dr_fortress_building⟧";
				ShowFortressNotice();
			}
			if (transfer.Kind == TransferKind.Ballista && Run?.Id == runId)
			{
				Run.BallistaMask |= 1 << transfer.BallistaSlot;
				Run.ReservedBallistaMask &= ~(1 << transfer.BallistaSlot);
			}
			if (!CompleteQuickStack(transfer, runId) && MenuOpen && Run?.Id == runId && (Tab == "bank" || Tab == "rewards"))
			{
				Bank(Tab == "rewards", Page, open: false);
			}
			return;
		}
		if (receipt != null)
		{
			SaveAndCommit(receipt);
			return;
		}
		if (transfer.Kind == TransferKind.Shop)
		{
			if (!ApplyShopPayment(transfer, runId, receiptBook, out receipt))
			{
				return;
			}
		}
		else if (transfer.Kind == TransferKind.Ballista)
		{
			if (!ApplyBallistaPayment(transfer, runId, receiptBook, out receipt))
			{
				return;
			}
		}
		else if (transfer.Kind == TransferKind.Deposit || transfer.Kind == TransferKind.FortressPlace)
		{
			if (!sources.TryGetValue(transfer.Id, out var value) || !value.Inventory.GetAllItems().Contains(value.Item) || value.Item.m_equipped || RiftAssets.IsGateKey(value.Item) || !QuickSourceStillValid(transfer.Id, value) || value.Item.m_stack < transfer.Item.Quantity || NativeItems.EncodeAmount(value.Item, transfer.Item.Quantity).Fingerprint != transfer.Item.Fingerprint)
			{
				SendTransfer("cancel", transfer.Id, runId);
				return;
			}
			receipt = AddReceipt(receiptBook, transfer.Id, runId);
			value.Item.m_stack -= transfer.Item.Quantity;
			if (value.Item.m_stack == 0)
			{
				value.Inventory.GetAllItems().Remove(value.Item);
			}
			NativeItems.NotifyChanged(value.Inventory);
		}
		else
		{
			if (!activeSaves.Contains(transfer.Id))
			{
				SendTransfer("cancel", transfer.Id, runId);
				return;
			}
			ItemDrop.ItemData item;
			try
			{
				item = NativeItems.Decode(transfer.Item);
			}
			catch (Exception ex)
			{
				Notice = ex.Message;
				RiftLocalization.Message(Player.m_localPlayer, MessageHud.MessageType.Center, Notice);
				SendTransfer("cancel", transfer.Id, runId);
				return;
			}
			withdrawalTargets.TryGetValue(transfer.Id, out var value2);
			Inventory inventory = value2?.Inventory ?? Player.m_localPlayer.GetInventory();
			List<NativeItems.Placement> list = (InventoryCompatibility.GetInventories(Player.m_localPlayer).Contains(inventory) ? NativeItems.PlanInsert(inventory, item, value2?.Position) : null);
			if (list == null)
			{
				Notice = "⟦dr_text_204⟧";
				RiftLocalization.Message(Player.m_localPlayer, MessageHud.MessageType.Center, Notice);
				SendTransfer("cancel", transfer.Id, runId);
				return;
			}
			receipt = AddReceipt(receiptBook, transfer.Id, runId);
			NativeItems.ApplyInsert(inventory, list);
		}
		activeSaves.Add(transfer.Id);
		SaveAndCommit(receipt);
	}

	private ItemReceipt AddReceipt(ReceiptBook book, string id, string runId)
	{
		ItemReceipt itemReceipt = new ItemReceipt
		{
			World = WorldId,
			Run = runId,
			Id = id
		};
		book.Items.Add(itemReceipt);
		WriteBook(book);
		return itemReceipt;
	}

	private ReceiptBook ReadBook()
	{
		if (!Player.m_localPlayer.m_customData.TryGetValue("dreadrifts.transfers.v1", out var value))
		{
			return new ReceiptBook();
		}
		if (receiptCache != null && receiptCacheText == value)
		{
			return receiptCache;
		}
		ReceiptBook receiptBook = DataCodec.Decode<ReceiptBook>(value, "⟦dr_error_087⟧");
		if (receiptBook == null || receiptBook.Items == null)
		{
			throw new InvalidOperationException("⟦dr_text_205⟧");
		}
		receiptCache = receiptBook;
		receiptCacheText = value;
		return receiptBook;
	}

	private void WriteBook(ReceiptBook book)
	{
		receiptCache = book;
		receiptCacheText = DataCodec.Encode(book);
		Player.m_localPlayer.m_customData["dreadrifts.transfers.v1"] = receiptCacheText;
	}

	private string ReceiptIdentity(ItemReceipt receipt)
	{
		return receipt.World + ":" + receipt.Run + ":" + receipt.Id;
	}

	private void SaveAndCommit(ItemReceipt receipt)
	{
		if (durableReceipts.Contains(ReceiptIdentity(receipt)))
		{
			QueueCommit(receipt);
		}
		else if (!pendingProfileSaves.ContainsKey(receipt.Id))
		{
			if (pendingProfileSaves.Count == 0)
			{
				profileSaveFrame = Time.frameCount + 1;
				transferBatchStarted = Time.unscaledTime;
			}
			transferBatchIdle = Time.unscaledTime + 0.75f;
			pendingProfileSaves[receipt.Id] = receipt;
		}
	}

	private void QueueCommit(ItemReceipt receipt)
	{
		if (queuedCommits.Add(ReceiptIdentity(receipt)))
		{
			commitQueue.Enqueue(receipt);
		}
	}

	private void FlushTransferSaves()
	{
		if (commitQueue.Count > 0)
		{
			ItemReceipt itemReceipt = commitQueue.Dequeue();
			queuedCommits.Remove(ReceiptIdentity(itemReceipt));
			if (!itemReceipt.Completed)
			{
				SendTransfer("commit", itemReceipt.Id, itemReceipt.Run);
			}
		}
		else
		{
			if (pendingProfileSaves.Count == 0 || QuickBatchAwaitingReceipts || Time.frameCount < profileSaveFrame || Time.unscaledTime < nextTransferSave || (chest != null && pendingPurchase == null && pendingProfileSaves.Count < 24 && Time.unscaledTime < transferBatchIdle && Time.unscaledTime - transferBatchStarted < 3f))
			{
				return;
			}
			nextTransferSave = Time.unscaledTime;
			if (!NativeProfileSave.TrySave(Player.m_localPlayer, out var error))
			{
				Notice = "⟦dr_text_206⟧" + error;
				nextTransferSave = Time.unscaledTime + 5f;
				return;
			}
			ItemReceipt[] array = pendingProfileSaves.Values.ToArray();
			pendingProfileSaves.Clear();
			ItemReceipt[] array2 = array;
			foreach (ItemReceipt receipt in array2)
			{
				durableReceipts.Add(ReceiptIdentity(receipt));
			}
			array2 = array;
			foreach (ItemReceipt receipt2 in array2)
			{
				QueueCommit(receipt2);
			}
		}
	}

	private void ReconcileReceipts()
	{
		if (WorldId.Length != 0)
		{
			ItemReceipt[] array = ReadBook().Items.Where((ItemReceipt x) => x.World == WorldId && !x.Completed).ToArray();
			foreach (ItemReceipt receipt in array)
			{
				SaveAndCommit(receipt);
			}
		}
	}

	private void SendTransfer(string command, string id, string runId = null)
	{
		plugin.Wire.Request(new RiftRequest
		{
			Command = command,
			RunId = (runId ?? Run.Id),
			Id = id
		});
	}

	public void Reset()
	{
		ResetFortress();
		ResetTeamplay();
		ArenaSpectator.Reset();
		ArenaMusic.Reset();
		pendingPurchase = null;
		ShopOffer = null;
		repairRequest = (healingRequest = "");
		if (resetting)
		{
			return;
		}
		resetting = true;
		try
		{
			Close();
			if (Run != null)
			{
				ArenaRuntime.Reset();
			}
			BiomeArenaPlacement.Reset();
			Synced = false;
			Run = null;
			GateId = "";
			WorldId = "";
			checkpointToken = "";
			destination = null;
			openingGate = "";
			GateHasExpedition = (GateUnlocked = (GuardianAlive = false));
			GateDifficulty = 0;
			pendingProfileSaves.Clear();
			durableReceipts.Clear();
			commitQueue.Clear();
			queuedCommits.Clear();
			receiptCache = null;
			receiptCacheText = null;
			latestBankRequest = "";
			withdrawalTargets.Clear();
			sources.Clear();
			activeSaves.Clear();
			bankRefreshes.Clear();
			quickDeposit = null;
			Rows.Clear();
			Recoverable.Clear();
			Notice = "";
			MenuOpen = false;
			ui.Destroy();
			nextHello = (nextSave = (nextTeleport = (nextArenaUpdate = 0f)));
			arenaReady = false;
			latestStateRevision = 0L;
			announcedPeer = null;
			WorldBosses = new bool[0];
			nativeSpawnReason = "";
			nextSyncErrorLog = 0f;
		}
		finally
		{
			resetting = false;
		}
	}

	public void DepositLoot()
	{
		if (!Player.m_localPlayer || Run == null || Own == null || Own.Dead || !BetweenLevels)
		{
			return;
		}
		if (TransferBusy)
		{
			Notice = "⟦dr_text_201⟧";
			ui.Refresh();
			return;
		}
		LootStack[] array = QuickLoot.Candidates(Player.m_localPlayer);
		if (array.Length == 0)
		{
			Notice = "⟦dr_text_237⟧";
			ui.Refresh();
			return;
		}
		QuickDepositBatch quickDepositBatch = new QuickDepositBatch
		{
			World = WorldId,
			Run = Run.Id,
			Encounter = NextLevelCircle.Encounter(Run),
			Player = PlayerId,
			Present = Own.Present,
			Total = array.Length
		};
		LootStack[] array2 = array;
		foreach (LootStack item in array2)
		{
			quickDepositBatch.Remaining.Enqueue(item);
		}
		quickDeposit = quickDepositBatch;
		Notice = QuickDepositProgress;
		ui.Refresh();
	}

	internal void DepositMatchingStacks(LootStack[] stacks)
	{
		if (!TransferBusy && (bool)Player.m_localPlayer && Run != null && Own != null && !Own.Dead && BetweenLevels && stacks.Length != 0)
		{
			QuickDepositBatch quickDepositBatch = new QuickDepositBatch
			{
				World = WorldId,
				Run = Run.Id,
				Encounter = NextLevelCircle.Encounter(Run),
				Player = PlayerId,
				Present = Own.Present,
				Total = stacks.Length,
				ManualStackAll = true
			};
			foreach (LootStack item in stacks)
			{
				quickDepositBatch.Remaining.Enqueue(item);
			}
			quickDeposit = quickDepositBatch;
		}
	}

	private static bool BatchEligible(QuickDepositBatch batch, Inventory inventory, ItemDrop.ItemData item)
	{
		if (!batch.ManualStackAll)
		{
			return QuickLoot.Eligible(Player.m_localPlayer, inventory, item);
		}
		if (item != null && item.m_stack > 0 && !item.m_equipped && !item.m_shared.m_questItem)
		{
			return !RiftAssets.IsGateKey(item);
		}
		return false;
	}

	public void StopQuickDeposit()
	{
		if (quickDeposit != null)
		{
			quickDeposit.Skipped += quickDeposit.Remaining.Count;
			quickDeposit.Remaining.Clear();
			if (quickDeposit.InFlight.Count == 0)
			{
				FinishQuickDeposit();
				return;
			}
			Notice = "⟦dr_text_238⟧";
			ui.Refresh();
		}
	}

	private bool QuickContextValid(QuickDepositBatch batch)
	{
		if ((bool)Player.m_localPlayer && batch.World == WorldId && batch.Player == PlayerId && Run?.Id == batch.Run && NextLevelCircle.Encounter(Run) == batch.Encounter && BetweenLevels && Own != null && !Own.Dead && Own.Present == batch.Present && Own.Connected && !Player.m_localPlayer.IsDead())
		{
			return !Player.m_localPlayer.IsTeleporting();
		}
		return false;
	}

	private bool QuickSourceStillValid(string id, DepositSource source)
	{
		if (quickDeposit != null && quickDeposit.InFlight.ContainsKey(id))
		{
			if (QuickContextValid(quickDeposit) && BatchEligible(quickDeposit, source.Inventory, source.Item))
			{
				return InventoryCompatibility.GetInventories(Player.m_localPlayer).Contains(source.Inventory);
			}
			return false;
		}
		return true;
	}

	private void TickQuickDeposit()
	{
		QuickDepositBatch quickDepositBatch = quickDeposit;
		if (quickDepositBatch == null)
		{
			return;
		}
		try
		{
			if (!QuickContextValid(quickDepositBatch))
			{
				StopQuickDeposit();
				if (quickDeposit == null)
				{
					return;
				}
			}
			string[] array = quickDepositBatch.InFlight.Keys.ToArray();
			foreach (string text in array)
			{
				if (!activeSaves.Contains(text) && Time.unscaledTime >= quickDepositBatch.RetryAt[text])
				{
					SendQuickStack(quickDepositBatch, text);
					return;
				}
			}
			if (quickDepositBatch.SentInBatch >= 8)
			{
				if (quickDepositBatch.InFlight.Count > 0)
				{
					return;
				}
				quickDepositBatch.SentInBatch = 0;
			}
			if (quickDepositBatch.Remaining.Count == 0)
			{
				if (quickDepositBatch.InFlight.Count == 0)
				{
					FinishQuickDeposit();
				}
				return;
			}
			LootStack lootStack = quickDepositBatch.Remaining.Dequeue();
			if (!InventoryCompatibility.GetInventories(Player.m_localPlayer).Contains(lootStack.Inventory) || !lootStack.Inventory.GetAllItems().Contains(lootStack.Item) || !BatchEligible(quickDepositBatch, lootStack.Inventory, lootStack.Item))
			{
				quickDepositBatch.Skipped++;
				Notice = QuickDepositProgress;
				ui.Refresh();
				return;
			}
			lootStack.Payload = NativeItems.Encode(lootStack.Item);
			string text2 = Guid.NewGuid().ToString("N");
			quickDepositBatch.SentInBatch++;
			quickDepositBatch.InFlight[text2] = lootStack;
			sources[text2] = new DepositSource
			{
				Inventory = lootStack.Inventory,
				Item = lootStack.Item
			};
			SendQuickStack(quickDepositBatch, text2);
		}
		catch (Exception ex)
		{
			quickDepositBatch.Skipped += quickDepositBatch.Remaining.Count;
			quickDepositBatch.Remaining.Clear();
			Notice = "⟦dr_text_239⟧" + ex.Message;
			if (quickDepositBatch.InFlight.Count == 0)
			{
				quickDeposit = null;
			}
			ui.Refresh();
			plugin.Fail(ex);
		}
	}

	private void SendQuickStack(QuickDepositBatch batch, string id)
	{
		batch.RetryAt[id] = Time.unscaledTime + 3f;
		plugin.Wire.Request(new RiftRequest
		{
			Command = "deposit",
			RunId = batch.Run,
			Id = id,
			Item = batch.InFlight[id].Payload,
			EntryId = batch.InFlight[id].TargetId
		});
	}

	private bool CompleteQuickStack(Transfer transfer, string runId)
	{
		QuickDepositBatch quickDepositBatch = quickDeposit;
		if (quickDepositBatch == null || quickDepositBatch.Run != runId || !quickDepositBatch.InFlight.Remove(transfer.Id))
		{
			return false;
		}
		quickDepositBatch.RetryAt.Remove(transfer.Id);
		if (transfer.Phase == TransferPhase.Committed)
		{
			quickDepositBatch.Stored++;
			quickDepositBatch.Units += transfer.Item.Quantity;
		}
		else
		{
			quickDepositBatch.Skipped++;
		}
		Notice = QuickDepositProgress;
		return true;
	}

	private void QuickDepositError(RiftReply reply)
	{
		QuickDepositBatch quickDepositBatch = quickDeposit;
		if (quickDepositBatch == null || !quickDepositBatch.InFlight.ContainsKey(reply.Id))
		{
			return;
		}
		quickDepositBatch.Skipped += quickDepositBatch.Remaining.Count;
		quickDepositBatch.Remaining.Clear();
		if (reply.Command == "deposit")
		{
			quickDepositBatch.Skipped++;
			quickDepositBatch.InFlight.Remove(reply.Id);
			quickDepositBatch.RetryAt.Remove(reply.Id);
			if (quickDepositBatch.InFlight.Count == 0)
			{
				FinishQuickDeposit();
			}
		}
	}

	private void FinishQuickDeposit()
	{
		QuickDepositBatch quickDepositBatch = quickDeposit;
		if (quickDepositBatch != null && quickDepositBatch.InFlight.Count == 0)
		{
			quickDeposit = null;
			Notice = "⟦dr_text_240⟧" + quickDepositBatch.Stored + "⟦dr_text_241⟧" + quickDepositBatch.Units + "⟦dr_text_242⟧" + ((quickDepositBatch.Skipped > 0) ? ("⟦dr_text_243⟧" + quickDepositBatch.Skipped + "⟦dr_text_244⟧") : "");
			if ((bool)Player.m_localPlayer)
			{
				RiftLocalization.Message(Player.m_localPlayer, MessageHud.MessageType.TopLeft, Notice);
			}
			if (MenuOpen && Tab == "bank" && Run?.Id == quickDepositBatch.Run)
			{
				Bank(rewards: false, Page, open: false);
			}
			ui.Refresh();
		}
	}
}
