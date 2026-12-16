using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx.Bootstrap;
using HarmonyLib;
using HypnoCode.Dungeons;
using ImmersiveTrader.Models;
using ImmersiveTrader.Patches;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmersiveTrader.Quests;

internal static class QuestWindow
{
	private enum CState
	{
		Available,
		Held,
		Lost,
		Wait,
		Gone
	}

	private sealed class CInfo
	{
		public CState State;

		public int Cooldown;

		public int IssuedRequired;

		public MultiplayerIssuedLedger.Order? Order;
	}

	private sealed class Need
	{
		public string Text;

		public bool? Met;
	}

	private enum Standing
	{
		Known,
		Locked,
		NotFound
	}

	private static bool cargoMode;

	private static Vector3 cargoOrigin;

	private static TreasureDefinition? chosenCargo;

	private static string chosenTarget = "";

	private static Button pageCargo;

	private static Image pageCargoFace;

	private static GameObject pageCargoFrame;

	private static BookTab pageCargoBook;

	private static Image? cargoTraderBox;

	private static Image? cargoMapBox;

	private static ScrollRect? cargoTraderScroll;

	private static RectTransform? cargoTraderList;

	private static RectTransform? mapArea;

	private static RectTransform? mapPinHere;

	private static RectTransform? mapPinThere;

	private static RectTransform? mapRope;

	private static RawImage? cargoMap;

	private static Text? mapNameHere;

	private static Text? mapNameThere;

	private static bool mapMaterialMade;

	private static bool inCargo;

	private static float savedTraders = 1f;

	private static float nextCargoRefresh;

	private static string cargoLeftSig = "";

	private static string cargoRightSig = "";

	private static int cargoRedraws;

	private const float TradersW = 164f;

	private const float PaneH = 292f;

	private const float MapX = 482f;

	private const float MapW = 350f;

	private const int CargoPrice = 10;

	private const int ListLevel = 0;

	private const int MapLevel = 3;

	private const int PayLevel = 4;

	private const float CarryH = 24f;

	private static Text? cargoCarry;

	private static readonly FieldInfo? exploredField = AccessTools.Field(typeof(Minimap), "m_explored");

	private static readonly FieldInfo? exploredOthersField = AccessTools.Field(typeof(Minimap), "m_exploredOthers");

	private static Texture2D? ownMap;

	private static bool ownMapWarned;

	private static bool contractMode;

	private static bool boardMode;

	private static int contractPage;

	private static TraderActivityDefinition? chosenContract;

	private static Button pageHunt;

	private static Button pageContracts;

	private static Button? tracking;

	private static Text? trackingLabel;

	private const float TrackW = 150f;

	private const float TrackH = 28f;

	private static Image pageHuntFace;

	private static Image pageContractsFace;

	private static GameObject pageHuntFrame;

	private static GameObject pageContractsFrame;

	private static BookTab pageHuntBook;

	private static BookTab pageContractsBook;

	private static RectTransform? contractInfo;

	private static RectTransform? contractBody;

	private static Text? infoKill;

	private static Text? infoCooldown;

	private static Text? infoCooldownTag;

	private static TextMeshProUGUI? infoCutStars;

	private static Text? infoCutText;

	private static GameObject? confirmRoot;

	private static Text? confirmTitle;

	private static Text? confirmText;

	private static Text? confirmYesLabel;

	private static Text? confirmNoLabel;

	private static Button? confirmYes;

	private static Button? confirmNo;

	private static MultiplayerIssuedLedger.Order? confirmOrder;

	private static float nextContractRefresh;

	private static float burstUntil;

	private static float nextCooldownAsk;

	private static string contractSignature = "";

	private static bool inContracts;

	private static float savedList = 1f;

	private static float savedBody = 1f;

	private static string bodyFor = "";

	private static readonly Dictionary<string, int> knownCooldown = new Dictionary<string, int>();

	private const float ContractInfoH = 88f;

	private const float GainLift = 20f;

	private static readonly Dictionary<string, Sprite> tabIcons = new Dictionary<string, Sprite>();

	private const int HuntIndex = 0;

	private const int ContractsIndex = 1;

	private const int WeakLevel = 2;

	private const int AttackLevel = 3;

	private const int LootLevel = 4;

	private static Sprite padlockSprite;

	private const float PortraitSide = 150f;

	private const float LootSide = 68f;

	private const float LootGap = 6f;

	private const float BodyWidth = 486f;

	private const float StoryRowH = 82f;

	private const float ScrollCellW = 100f;

	private static RectTransform storyRow;

	private static RectTransform storyCells;

	private static ScrollRect storyRowScroll;

	private static string storyShownFor = "";

	private static RectTransform stepRows;

	private const int RewardSlots = 7;

	private const float RightX = 310f;

	private const float RightW = 522f;

	private const float StoryTop = 138f;

	private const float StripBottom = 430f;

	private const float TagW = 96f;

	private const float LineH = 20f;

	private static GameObject root;

	private static Text windowTitle;

	private static Text header;

	private static Text titleText;

	private static Text stateText;

	private static Text descText;

	private static Text repText;

	private static Text repPoints;

	private static Text stepTag;

	private static Text stepText;

	private static ScrollRect listScroll;

	private static ScrollRect logScroll;

	private static RectTransform logList;

	private static bool logMode;

	private static RectTransform list;

	private static RectTransform content;

	private static RectTransform rewardRow;

	private static RectTransform storyBox;

	private static RectTransform strip;

	private static RectTransform repFill;

	private static RectTransform stripRule;

	private static RectTransform needTag;

	private static RectTransform needRow;

	private const string ColdHint = "Protection against the cold";

	private static ScrollRect descScroll;

	private static Button acceptButton;

	private static Button abortButton;

	private static Text noRoomText;

	private static QuestDef roomQuest;

	private static bool noRoomSaid;

	private static float nextRoom;

	private static Text acceptLabel;

	private static Text abortLabel;

	private static string traderId;

	private static string traderName;

	private static QuestDef selected;

	private static float nextStanding;

	private static bool dungeonMode;

	private static Button pageQuests;

	private static Button pageDungeons;

	private static Image pageQuestsFace;

	private static Image pageDungeonsFace;

	private static GameObject pageQuestsFrame;

	private static GameObject pageDungeonsFrame;

	private static GameObject pageLine;

	private static BookTab pageQuestsBook;

	private static BookTab pageDungeonsBook;

	private static Text pageLabel;

	private static GameObject pageBar;

	private const float PageW = 66f;

	private const float PageOpenH = 56f;

	private const float PageShutH = 38f;

	private const float PageLineY = 80f;

	private const float PageBarH = 38f;

	private const float PageX0 = 34f;

	private const float PageBarLen = 140f;

	private static TextMeshProUGUI headerStars;

	private static Image repBar;

	private static Font headerFont;

	private static Text tallyContracts;

	private static Text tallyCargo;

	private static Text tallyNew;

	private static RectTransform dungeonInfo;

	private static Text durationText;

	private static Text bossText;

	private static Text rewardText;

	private static Text monstersText;

	private static Text dungeonRepText;

	private static Text statusText;

	private static TextMeshProUGUI dungeonRepStars;

	private static TextMeshProUGUI bossStars;

	private static Button[] levelButtons;

	private static Image[] levelFaces;

	private static GameObject[] levelFrames;

	private static Text[] levelLabels;

	private static Image[][] levelSkulls;

	private static TraderDungeon chosenDungeon;

	private static TraderDungeon levelFor;

	private static int chosenLevel;

	private const float InfoRowH = 26f;

	private const float PickerH = 46f;

	private const float LevelW = 104f;

	private static readonly Color Amber = new Color(1f, 0.72f, 0.18f, 1f);

	internal static Transform Anchor;

	internal const float BaseW = 860f;

	internal const float WindowH = 560f;

	private static readonly MethodInfo explored = AccessTools.Method(typeof(Minimap), "IsExplored", new Type[1] { typeof(Vector3) });

	private static Sprite questTabIcon;

	private static readonly string[] DifficultyNames = new string[4]
	{
		Tr.N("Easy"),
		Tr.N("Medium"),
		Tr.N("Hard"),
		Tr.N("Overwhelming")
	};

	private static readonly string[] MonstersAt = new string[4]
	{
		Tr.N("Standard"),
		Tr.N("Standard / one star"),
		Tr.N("One star"),
		Tr.N("Two stars")
	};

	private static readonly Color[] DifficultyColors = new Color[4]
	{
		new Color(0.45f, 0.9f, 0.45f, 1f),
		new Color(1f, 0.86f, 0.25f, 1f),
		new Color(1f, 0.55f, 0.15f, 1f),
		new Color(0.95f, 0.22f, 0.18f, 1f)
	};

	private static Sprite skull;

	private static SeaJob seaChosen;

	private static SeaJob? seaConfirm;

	private static bool SenealUi
	{
		get
		{
			try
			{
				return Chainloader.PluginInfos.ContainsKey("seneaL.valheim.ui");
			}
			catch (Exception)
			{
				return false;
			}
		}
	}

	internal static bool IsOpen
	{
		get
		{
			if ((bool)root)
			{
				return root.activeSelf;
			}
			return false;
		}
	}

	internal static RectTransform Root
	{
		get
		{
			if (!root)
			{
				return null;
			}
			return (RectTransform)root.transform;
		}
	}

	internal static bool OpenCargo(string id, string name, Transform anchor, Vector3 origin)
	{
		if (!Player.m_localPlayer || GUIManager.CustomGUIFront == null || GUIManager.IsHeadless())
		{
			return false;
		}
		logMode = false;
		dungeonMode = false;
		chosenDungeon = null;
		levelFor = null;
		contractMode = false;
		boardMode = false;
		cargoMode = true;
		inCargo = false;
		cargoRedraws = 0;
		chosenCargo = null;
		chosenTarget = "";
		cargoOrigin = origin;
		traderId = id;
		traderName = Tr.T(name);
		Anchor = anchor;
		selected = null;
		if (!root || builtChinese != Tr.Chinese)
		{
			Build();
		}
		root.SetActive(value: true);
		root.transform.localScale = Vector3.one * QuestUi.Scale();
		GUIManager.BlockInput(state: true);
		Cursor.visible = true;
		Cursor.lockState = CursorLockMode.None;
		ItBridge.AskForCamps();
		OrderBook.AskSoon();
		nextCooldownAsk = 0f;
		burstUntil = Time.unscaledTime + 3f;
		Refresh();
		return true;
	}

	private static Sprite? CargoTabIcon()
	{
		Sprite sprite = TabIcon("TabCargo");
		if (sprite != null)
		{
			return sprite;
		}
		try
		{
			TreasureDefinition treasureDefinition = TreasureRegistry.Treasures.FirstOrDefault();
			Sprite sprite2 = ((treasureDefinition != null) ? CargoPresentation.IconFor(treasureDefinition.Id, treasureDefinition.DisplayName) : null);
			if (sprite2 != null)
			{
				return sprite2;
			}
		}
		catch (Exception)
		{
		}
		return QuestTabIcon();
	}

	private static string ShortName(TraderDefinition t)
	{
		if (t.Id == "spalony_zenek")
		{
			return "Zenek";
		}
		string text = Tr.T(t.Name);
		int num = text.IndexOf(' ');
		if (num <= 0)
		{
			return text;
		}
		return text.Substring(0, num);
	}

	private static void BuildCargo(Transform b)
	{
		Vector2 vector = new Vector2(0.5f, 0.5f);
		pageCargo = PageTab("PageCargo", b, TabX(0), dungeons: false, CargoTabIcon(), out pageCargoFace, out pageCargoFrame, out pageCargoBook, () =>
		{
		});
		pageCargo.gameObject.SetActive(value: false);
		cargoCarry = QuestUi.Label("CargoCarry", b, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(312f, -138f), new Vector2(518f, 22f), 16, QuestUi.Body, TextAnchor.MiddleLeft, outline: true);
		cargoCarry.text = Tr.T("Carry the cargo to another trader.");
		cargoCarry.gameObject.SetActive(value: false);
		cargoTraderBox = QuestSkin.Inset("CargoTraders", b, new Vector2(310f, -162f), new Vector2(164f, 248f));
		cargoTraderScroll = QuestUi.Scroll("CargoTraderList", cargoTraderBox.transform, Vector2.zero, Vector2.zero, out cargoTraderList, 2f);
		QuestUi.Stretch((RectTransform)cargoTraderScroll.transform, 3f);
		cargoTraderScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
		cargoTraderScroll.scrollSensitivity = 150f;
		cargoTraderBox.gameObject.SetActive(value: false);
		cargoMapBox = QuestSkin.Inset("CargoMap", b, new Vector2(482f, -162f), new Vector2(350f, 248f), 0.6f);
		mapArea = QuestUi.Rect("MapArea", cargoMapBox.transform, vector, vector, Vector2.zero, Vector2.zero);
		QuestUi.Stretch(mapArea, 3f);
		mapArea.gameObject.AddComponent<RectMask2D>();
		cargoMap = QuestUi.Rect("Map", mapArea, vector, vector, Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
		QuestUi.Stretch(cargoMap.rectTransform);
		cargoMap.raycastTarget = false;
		cargoMap.gameObject.SetActive(value: false);
		mapRope = QuestUi.Rect("Rope", mapArea, vector, vector, Vector2.zero, new Vector2(10f, 12f));
		Image image = mapRope.gameObject.AddComponent<Image>();
		image.raycastTarget = false;
		Sprite sprite = QuestSkin.Named("BraidLineHorisontalMedium");
		if (sprite != null)
		{
			image.sprite = sprite;
			image.color = new Color(1f, 0.92f, 0.78f, 1f);
		}
		else
		{
			image.color = new Color(0.85f, 0.62f, 0.3f, 1f);
		}
		mapRope.gameObject.SetActive(value: false);
		mapPinHere = MapPin("PinHere");
		mapPinThere = MapPin("PinThere");
		mapNameHere = QuestUi.Label("NameHere", mapArea, vector, vector, Vector2.zero, new Vector2(200f, 28f), 19, QuestUi.Body, TextAnchor.MiddleCenter, outline: true);
		mapNameThere = QuestUi.Label("NameThere", mapArea, vector, vector, Vector2.zero, new Vector2(200f, 28f), 19, QuestUi.Title, TextAnchor.MiddleCenter, outline: true);
		mapNameHere.gameObject.SetActive(value: false);
		mapNameThere.gameObject.SetActive(value: false);
		cargoMapBox.gameObject.SetActive(value: false);
	}

	private static RectTransform MapPin(string name)
	{
		Vector2 vector = new Vector2(0.5f, 0.5f);
		RectTransform rectTransform = QuestUi.Rect(name, mapArea, vector, vector, Vector2.zero, new Vector2(56f, 56f));
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.raycastTarget = false;
		Sprite sprite = null;
		try
		{
			if (Minimap.instance != null)
			{
				sprite = TraderMapIcon.For(Minimap.instance);
			}
		}
		catch (Exception)
		{
		}
		if (sprite != null)
		{
			image.sprite = sprite;
			image.preserveAspect = true;
		}
		else
		{
			image.color = new Color(1f, 0.82f, 0.25f, 1f);
		}
		rectTransform.gameObject.SetActive(value: false);
		return rectTransform;
	}

	private static void HideCargo()
	{
		inCargo = false;
		if (pageCargo != null)
		{
			pageCargo.gameObject.SetActive(value: false);
		}
		if (cargoTraderBox != null)
		{
			cargoTraderBox.gameObject.SetActive(value: false);
		}
		if (cargoMapBox != null)
		{
			cargoMapBox.gameObject.SetActive(value: false);
		}
		if (cargoCarry != null)
		{
			cargoCarry.gameObject.SetActive(value: false);
		}
	}

	private static void SaveCargoScroll()
	{
		if (inCargo && !(listScroll == null) && !(cargoTraderScroll == null))
		{
			savedList = listScroll.verticalNormalizedPosition;
			savedTraders = cargoTraderScroll.verticalNormalizedPosition;
		}
	}

	private static void ShutNotice(Transform parent, string title, int need, Vector2 at)
	{
		Vector2 vector = new Vector2(0f, 1f);
		QuestUi.Label("Note", parent, vector, vector, at, new Vector2(240f, 22f), 15, QuestUi.Orange, TextAnchor.UpperLeft).text = title;
		LockMark(QuestUi.Rect("Note", parent, vector, vector, new Vector2(at.x, at.y - 26f), new Vector2(240f, 24f)), Vector2.zero, need);
	}

	private static void ClearNotes(Transform parent)
	{
		for (int num = parent.childCount - 1; num >= 0; num--)
		{
			Transform child = parent.GetChild(num);
			if (child.name == "Note")
			{
				child.SetParent(null, worldPositionStays: false);
				UnityEngine.Object.Destroy(child.gameObject);
			}
		}
	}

	private static CInfo CargoCheck(Player player, TreasureDefinition c)
	{
		CInfo cInfo = new CInfo();
		HashSet<string> hashSet = MultiplayerNetwork.CarriedOrderTokens(player);
		foreach (MultiplayerIssuedLedger.Order item in OrderBook.All)
		{
			if (item.Kind == "cargo" && item.Trader == traderId && item.Subject == c.Id)
			{
				cInfo.Order = item;
				break;
			}
		}
		bool flag = InventoryTreasureService.GetCarried(player).Any((InventoryTreasureService.CarriedTreasure x) => x.TreasureId == c.Id && x.SourceTraderId == traderId && ItemOwnership.IsContractOwner(x.Item, player));
		cInfo.Cooldown = CooldownQuiet(player, traderId, "cargo", c.Id);
		if (cInfo.Order != null)
		{
			cInfo.State = ((hashSet.Contains(cInfo.Order.Token) | flag) ? CState.Held : CState.Lost);
		}
		else if (flag)
		{
			cInfo.State = CState.Held;
		}
		else if (cInfo.Cooldown > 0)
		{
			cInfo.State = CState.Wait;
		}
		else
		{
			cInfo.State = CState.Available;
		}
		return cInfo;
	}

	private static string CargoWords(CInfo info)
	{
		return info.State switch
		{
			CState.Held => Tr.T("In your backpack"),
			CState.Lost => Tr.T("Taken - not in your backpack"),
			CState.Wait => Tr.F("Available in {0} Valheim day{1}", info.Cooldown, (info.Cooldown == 1) ? "" : "s"),
			_ => Tr.T("10 coins"),
		};
	}

	private static List<TraderDefinition> Destinations(TreasureDefinition c)
	{
		return (from t in TraderRegistry.Traders
			where !t.IsLegendary && t.Id != traderId && RewardRegistry.Rewards.Any((RewardDefinition r) => r.TraderId == t.Id && r.TreasureId == c.Id)
			orderby t.BiomeTier, t.Name
			select t).ToList();
	}

	private static bool IsFound(string id)
	{
		return StandingOf(id) != Standing.NotFound;
	}

	private static bool PaysNow(Player player, TraderDefinition t)
	{
		return ProgressionGate.IsRewardTierUnlocked(player, t.BiomeTier);
	}

	private static Vector2 XZ(Vector3 v)
	{
		return new Vector2(v.x, v.z);
	}

	private static int CargoLevel(Player player)
	{
		return TraderReputation.GetLevel(player, traderId);
	}

	private static void EnsureTarget(Player player, List<TraderDefinition> destinations)
	{
		if (!destinations.Any((TraderDefinition t) => t.Id == chosenTarget))
		{
			chosenTarget = (destinations.FirstOrDefault((TraderDefinition t) => IsFound(t.Id) && PaysNow(player, t)) ?? destinations.FirstOrDefault((TraderDefinition t) => IsFound(t.Id)) ?? destinations.FirstOrDefault())?.Id ?? "";
		}
	}

	private static string CargoLeftSignature()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || string.IsNullOrEmpty(traderId))
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(CargoLevel(localPlayer)).Append('|').Append(chosenCargo?.Id)
			.Append('|')
			.Append(chosenTarget)
			.Append('|')
			.Append(OrderBook.All.Count)
			.Append('|');
		foreach (TreasureDefinition item in TreasureRegistry.GetForTrader(traderId))
		{
			CInfo cInfo = CargoCheck(localPlayer, item);
			stringBuilder.Append((int)cInfo.State).Append(':').Append(cInfo.Cooldown)
				.Append(':')
				.Append(cInfo.Order?.Token)
				.Append(';');
		}
		return stringBuilder.ToString();
	}

	private static string CargoRightSignature()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || string.IsNullOrEmpty(traderId))
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(CargoLevel(localPlayer)).Append('|').Append(chosenCargo?.Id)
			.Append('|')
			.Append(chosenTarget)
			.Append('|');
		if (chosenCargo != null)
		{
			foreach (TraderDefinition item in Destinations(chosenCargo))
			{
				stringBuilder.Append(IsFound(item.Id) ? 'f' : 'n').Append(PaysNow(localPlayer, item) ? 'o' : 'l').Append(ItBridge.TryTraderPosition(item.Id, out var _) ? 'p' : '-');
			}
		}
		return stringBuilder.ToString();
	}

	private static string FirstDifference(string before, string after)
	{
		int i;
		for (i = 0; i < before.Length && i < after.Length && before[i] == after[i]; i++)
		{
		}
		return "at " + i + ": '" + Cut(before) + "' -> '" + Cut(after) + "'";
		string Cut(string s)
		{
			return s.Substring(Math.Max(0, i - 12), Math.Min(s.Length - Math.Max(0, i - 12), 40));
		}
	}

	private static void RefreshCargo()
	{
		Player localPlayer = Player.m_localPlayer;
		TraderDefinition owner = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == traderId);
		bool flag = inCargo;
		HideContracts();
		inCargo = flag;
		int num = CargoLevel(localPlayer);
		windowTitle.gameObject.SetActive(value: false);
		pageQuests.gameObject.SetActive(value: false);
		pageDungeons.gameObject.SetActive(value: false);
		ExtraTabs(show: false, -1);
		pageCargo.gameObject.SetActive(value: true);
		PageTabLook(pageCargo, pageCargoBook, open: true);
		SetTabX(pageCargo, TabX(0));
		pageLine.SetActive(value: true);
		pageBar.SetActive(value: true);
		pageLabel.text = Tr.T("Cargo");
		AdjustBar(tabs: true);
		RectTransform rectTransform = (RectTransform)pageBar.transform;
		rectTransform.anchoredPosition = new Vector2(TabX(0), rectTransform.anchoredPosition.y);
		PlaceHead(trader: true);
		ShowStanding();
		strip.gameObject.SetActive(value: false);
		dungeonInfo.gameObject.SetActive(value: false);
		descScroll.gameObject.SetActive(value: false);
		logScroll.gameObject.SetActive(value: false);
		descText.gameObject.SetActive(value: false);
		rewardRow.gameObject.SetActive(value: true);
		rewardRow.anchoredPosition = new Vector2(310f, -416f);
		abortButton.gameObject.SetActive(value: true);
		acceptButton.gameObject.SetActive(value: true);
		cargoTraderBox.gameObject.SetActive(value: true);
		cargoMapBox.gameObject.SetActive(value: true);
		List<TreasureDefinition> list = TreasureRegistry.GetForTrader(traderId).ToList();
		if (chosenCargo == null || !list.Contains(chosenCargo))
		{
			chosenCargo = list.FirstOrDefault();
		}
		List<TraderDefinition> destinations = ((chosenCargo != null) ? Destinations(chosenCargo) : new List<TraderDefinition>());
		EnsureTarget(localPlayer, destinations);
		bool listOpen = num >= 0;
		foreach (TreasureDefinition item in list)
		{
			AddCargoRow(item, localPlayer, listOpen);
		}
		DrawCargoRight(localPlayer, owner, num, destinations);
		LayoutRebuilder.ForceRebuildLayoutImmediate(QuestWindow.list);
		bool flag2 = QuestWindow.list.rect.height > ((RectTransform)listScroll.transform).rect.height + 0.5f;
		listScroll.viewport.offsetMax = new Vector2(flag2 ? (-9f) : 0f, 0f);
		LayoutRebuilder.ForceRebuildLayoutImmediate(QuestWindow.list);
		bool flag3 = inCargo;
		inCargo = true;
		listScroll.verticalNormalizedPosition = (flag3 ? Mathf.Clamp01(savedList) : 1f);
		FinishCargoRight(flag3);
		cargoLeftSig = CargoLeftSignature();
	}

	private static void DrawCargoRight(Player player, TraderDefinition? owner, int level, List<TraderDefinition> destinations)
	{
		cargoTraderBox.gameObject.SetActive(value: true);
		cargoMapBox.gameObject.SetActive(value: true);
		foreach (Transform item in rewardRow)
		{
			UnityEngine.Object.Destroy(item.gameObject);
		}
		for (int num = cargoTraderList.childCount - 1; num >= 0; num--)
		{
			Transform child = cargoTraderList.GetChild(num);
			child.SetParent(null, worldPositionStays: false);
			UnityEngine.Object.Destroy(child.gameObject);
		}
		ClearNotes(cargoTraderBox.transform);
		ClearNotes(cargoMapBox.transform);
		bool flag = level >= 0;
		cargoTraderScroll.gameObject.SetActive(flag);
		cargoCarry.gameObject.SetActive(value: true);
		CInfo cInfo = ((chosenCargo != null) ? CargoCheck(player, chosenCargo) : null);
		titleText.text = ((chosenCargo != null) ? chosenCargo.DisplayName : "");
		Text text = stateText;
		string text2;
		if (cInfo == null)
		{
			text2 = "";
		}
		else
		{
			text2 = ((cInfo.State == CState.Available) ? Tr.T("Available") : CargoWords(cInfo));
		}
		text.text = text2;
		if (cInfo != null)
		{
			stateText.color = StateColour(cInfo.State);
		}
		if (chosenCargo == null || owner == null)
		{
			SetButton(acceptButton, acceptLabel, Tr.T("Buy"), enabled: false);
			SetButton(abortButton, abortLabel, Tr.T("Cancel"), enabled: false);
			UpdateCargoMap(null, "", "");
			return;
		}
		if (flag)
		{
			foreach (TraderDefinition destination in destinations)
			{
				AddCargoTraderRow(destination, chosenCargo, player);
			}
		}
		else
		{
			ShutNotice(cargoTraderBox.transform, Tr.T("Traders"), 0, new Vector2(12f, -14f));
		}
		ShowCargoDetails(owner, player, level);
		CInfo cInfo2 = CargoCheck(player, chosenCargo);
		bool enabled = cInfo2.State == CState.Available;
		bool enabled2 = cInfo2.Order != null && (cInfo2.State == CState.Held || cInfo2.State == CState.Lost);
		SetButton(acceptButton, acceptLabel, (cInfo2.Cooldown > 0) ? DaysWord(cInfo2.Cooldown) : Tr.T("Buy"), enabled);
		SetButton(abortButton, abortLabel, Tr.T("Cancel"), enabled2);
	}

	private static void FinishCargoRight(bool keepScroll)
	{
		LayoutRebuilder.ForceRebuildLayoutImmediate(cargoTraderList);
		cargoTraderScroll.verticalNormalizedPosition = (keepScroll ? Mathf.Clamp01(savedTraders) : 1f);
		cargoRightSig = CargoRightSignature();
	}

	private static void RefreshCargoRight()
	{
		Player localPlayer = Player.m_localPlayer;
		TraderDefinition owner = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == traderId);
		if ((bool)localPlayer && !(cargoTraderScroll == null))
		{
			savedTraders = cargoTraderScroll.verticalNormalizedPosition;
			List<TraderDefinition> destinations = ((chosenCargo != null) ? Destinations(chosenCargo) : new List<TraderDefinition>());
			DrawCargoRight(localPlayer, owner, CargoLevel(localPlayer), destinations);
			FinishCargoRight(keepScroll: true);
		}
	}

	private static void AddCargoRow(TreasureDefinition c, Player player, bool listOpen)
	{
		CInfo cInfo = CargoCheck(player, c);
		bool flag = c == chosenCargo;
		bool flag2 = cInfo.State == CState.Available;
		Vector2 vector = new Vector2(0f, 1f);
		RectTransform rectTransform = QuestUi.Rect("Cargo", list, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 64f));
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.color = Color.white;
		Button button = rectTransform.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		ColorBlock colors = button.colors;
		Color color = (colors.selectedColor = (colors.normalColor = (flag ? new Color(QuestUi.Orange.r, QuestUi.Orange.g, QuestUi.Orange.b, 0.47f) : new Color(1f, 1f, 1f, 0f))));
		colors.highlightedColor = (flag ? new Color(QuestUi.Orange.r, QuestUi.Orange.g, QuestUi.Orange.b, 0.66f) : new Color(1f, 1f, 1f, 0.12f));
		colors.pressedColor = new Color(1f, 1f, 1f, 0.28f);
		colors.colorMultiplier = 1f;
		colors.fadeDuration = 0.08f;
		colors.disabledColor = color;
		button.colors = colors;
		QuestUi.NoFade(image, color);
		LayoutElement layoutElement = rectTransform.gameObject.AddComponent<LayoutElement>();
		layoutElement.preferredHeight = 64f;
		layoutElement.minHeight = 64f;
		if (flag)
		{
			QuestSkin.Frame(rectTransform);
		}
		Sprite sprite = CargoPresentation.IconFor(c.Id, c.DisplayName);
		if (sprite != null)
		{
			Image image2 = QuestUi.Box("Icon", rectTransform, vector, vector, new Vector2(2f, -2f), new Vector2(60f, 60f), Color.white);
			image2.sprite = sprite;
			image2.preserveAspect = true;
			image2.raycastTarget = false;
		}
		Text text = QuestUi.Label("Text", rectTransform, vector, vector, Vector2.zero, Vector2.zero, 16, (flag2 || cInfo.State == CState.Held) ? QuestUi.Body : QuestUi.Grey, TextAnchor.MiddleLeft, outline: true);
		text.text = c.DisplayName;
		Across(text, 66f, 8f, 24f, 50f);
		OneLine(text, 11);
		Text text2 = QuestUi.Label("Sub", rectTransform, vector, vector, Vector2.zero, Vector2.zero, 13, StateColour(cInfo.State), TextAnchor.MiddleLeft, outline: true, bold: false);
		text2.text = CargoWords(cInfo);
		Across(text2, 66f, 34f, 18f, 50f);
		OneLine(text2, 10);
		if (listOpen && !string.IsNullOrEmpty(chosenTarget))
		{
			int route = TraderTally.GetRoute(player, c.Id, chosenTarget);
			QuestUi.Label("Count", rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(46f, 24f), 16, (route > 0) ? QuestUi.Orange : QuestUi.Grey, TextAnchor.MiddleRight, outline: true).text = route + "x";
		}
		TreasureDefinition captured = c;
		button.onClick.AddListener(() =>
		{
			chosenCargo = captured;
			Refresh();
		});
	}

	private static void AddCargoTraderRow(TraderDefinition t, TreasureDefinition c, Player player)
	{
		bool flag = IsFound(t.Id);
		bool flag2 = PaysNow(player, t);
		bool flag3 = t.Id == chosenTarget;
		Vector2 vector = new Vector2(0f, 1f);
		RectTransform rectTransform = QuestUi.Rect("Trader", cargoTraderList, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 40f));
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.color = Color.white;
		Button button = rectTransform.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		ColorBlock colors = button.colors;
		Color colour = (colors.selectedColor = (colors.normalColor = (flag3 ? new Color(QuestUi.Orange.r, QuestUi.Orange.g, QuestUi.Orange.b, 0.47f) : new Color(1f, 1f, 1f, 0.05f))));
		colors.highlightedColor = (flag3 ? new Color(QuestUi.Orange.r, QuestUi.Orange.g, QuestUi.Orange.b, 0.66f) : new Color(1f, 1f, 1f, 0.14f));
		colors.pressedColor = new Color(1f, 1f, 1f, 0.28f);
		colors.colorMultiplier = 1f;
		colors.fadeDuration = 0.08f;
		button.colors = colors;
		QuestUi.NoFade(image, colour);
		LayoutElement layoutElement = rectTransform.gameObject.AddComponent<LayoutElement>();
		layoutElement.preferredHeight = 40f;
		layoutElement.minHeight = 40f;
		if (flag3)
		{
			QuestSkin.Frame(rectTransform);
		}
		Vector2 pos = new Vector2(8f, -5f);
		Vector2 size = new Vector2(84f, 30f);
		Color color3;
		if (flag)
		{
			color3 = (flag3 ? QuestUi.Title : QuestUi.Body);
		}
		else
		{
			color3 = QuestUi.Grey;
		}
		Text text = QuestUi.Label("Name", rectTransform, vector, vector, pos, size, 16, color3, TextAnchor.MiddleLeft, outline: true);
		text.text = ShortName(t);
		OneLine(text, 11);
		if (!flag)
		{
			QuestSkin.StateIcon(rectTransform, "TraderNotFoundIcon", Tr.T("NOT FOUND"));
		}
		else
		{
			if (!flag2)
			{
				QuestSkin.StateIcon(rectTransform, "TraderLockedIcon", "(locked)");
			}
			int route = TraderTally.GetRoute(player, c.Id, t.Id);
			QuestUi.Label("Count", rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(flag2 ? (-8f) : (-44f), 0f), new Vector2(40f, 24f), 15, (route > 0) ? QuestUi.Orange : QuestUi.Grey, TextAnchor.MiddleRight, outline: true).text = route + "x";
		}
		string captured = t.Id;
		button.onClick.AddListener(() =>
		{
			chosenTarget = captured;
			Refresh();
		});
	}

	private static string Kilometres(Vector3 target)
	{
		return (Vector2.Distance(XZ(cargoOrigin), XZ(target)) * 1.1f / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " km";
	}

	private static int? RewardFor(TraderDefinition owner, TraderDefinition target, TreasureDefinition c, Vector3? position, out GameObject? prefab)
	{
		prefab = null;
		RewardDefinition rewardDefinition = RewardRegistry.Rewards.FirstOrDefault((RewardDefinition r) => r.TraderId == target.Id && r.TreasureId == c.Id);
		if (rewardDefinition == null || ObjectDB.instance == null)
		{
			return null;
		}
		prefab = ObjectDB.instance.GetItemPrefab(rewardDefinition.ItemPrefab);
		if (prefab == null)
		{
			return null;
		}
		float metres = (position.HasValue ? Vector2.Distance(XZ(cargoOrigin), XZ(position.Value)) : 0f);
		return RewardScaling.GetRewardAmount(rewardDefinition.BaseAmount, owner.BiomeTier, target.BiomeTier, metres);
	}

	private static void ShowCargoDetails(TraderDefinition owner, Player player, int level)
	{
		Vector2 vector = new Vector2(0f, 1f);
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == chosenTarget);
		if (level >= 4)
		{
			Text text = QuestUi.Label("Gain", rewardRow, vector, vector, new Vector2(2f, -66f), new Vector2(240f, 18f), 15, QuestUi.Body, TextAnchor.MiddleLeft, outline: true);
			text.verticalOverflow = VerticalWrapMode.Overflow;
			text.text = Tr.F("+{0} reputation + bonus", TraderReputation.CargoPoints(0, 0));
		}
		if (level < 4)
		{
			ShutNotice(rewardRow, Tr.T("Reward"), 4, new Vector2(2f, -4f));
		}
		if (level < 3)
		{
			UpdateCargoMap(null, "", "");
			ShutNotice(cargoMapBox.transform, Tr.T("Map"), 3, new Vector2(14f, -14f));
			return;
		}
		if (level < 0 || traderDefinition == null || chosenCargo == null || !IsFound(traderDefinition.Id))
		{
			UpdateCargoMap(null, "", "");
			return;
		}
		if (!ItBridge.TryTraderPosition(traderDefinition.Id, out var position))
		{
			ItBridge.AskForCamps();
			UpdateCargoMap(null, "", "");
			return;
		}
		UpdateCargoMap(position, ShortName(owner), ShortName(traderDefinition));
		bool flag = PaysNow(player, traderDefinition);
		float num = ((level < 4) ? 190f : 0f);
		if (flag && level >= 4)
		{
			int? num2 = RewardFor(owner, traderDefinition, chosenCargo, position, out GameObject prefab);
			if (num2.HasValue && prefab != null)
			{
				ItemDrop component = prefab.GetComponent<ItemDrop>();
				string itemName = ((component != null) ? Localization.instance.Localize(component.m_itemData.m_shared.m_name) : prefab.name);
				QuestSkin.Slot(rewardRow, Vector2.zero, (component != null) ? component.m_itemData.GetIcon() : null, itemName, num2.Value, out var size);
				num = size.x + 14f;
			}
		}
		Text text2 = QuestUi.Label("Way", rewardRow, vector, vector, new Vector2(num, -2f), new Vector2(522f - num - 6f, 62f), 17, QuestUi.Body, TextAnchor.MiddleLeft, outline: true, bold: false);
		string text3 = "<color=#" + QuestUi.Hex(QuestUi.Grey) + ">";
		string text4 = "<color=#" + QuestUi.Hex(QuestUi.Title) + ">" + ShortName(traderDefinition) + "</color>  -  " + Kilometres(position) + "\n<size=14>" + text3 + Tr.T("straight line and a tenth more") + "</color></size>";
		if (flag)
		{
			text4 = text4 + "\n<size=14>" + text3 + Tr.F("Delivered: {0}", TraderTally.GetRoute(player, chosenCargo.Id, traderDefinition.Id)) + "</color></size>";
		}
		text2.text = text4;
	}

	private static void PaintTerrain(Minimap? minimap, Vector3 middle, float zoom, float aspect, float span, Rect rect)
	{
		cargoMap.gameObject.SetActive(value: false);
		if (minimap == null || minimap.m_mapTexture == null)
		{
			return;
		}
		if (!SenealUi && minimap.m_mapImageLarge != null)
		{
			if (!mapMaterialMade)
			{
				cargoMap.material = new Material(minimap.m_mapImageLarge.material);
				mapMaterialMade = true;
			}
			cargoMap.texture = minimap.m_mapTexture;
			float num = (middle.x / minimap.m_pixelSize + (float)minimap.m_textureSize / 2f) / (float)minimap.m_textureSize;
			float num2 = (middle.z / minimap.m_pixelSize + (float)minimap.m_textureSize / 2f) / (float)minimap.m_textureSize;
			cargoMap.uvRect = new Rect(num - zoom * aspect / 2f, num2 - zoom / 2f, zoom * aspect, zoom);
			if (cargoMap.material != null)
			{
				cargoMap.material.SetFloat("_zoom", zoom);
				cargoMap.material.SetFloat("_pixelSize", 200f / zoom);
				cargoMap.material.SetVector("_mapCenter", middle);
			}
			cargoMap.gameObject.SetActive(value: true);
			return;
		}
		try
		{
			if (mapMaterialMade)
			{
				cargoMap.material = null;
				mapMaterialMade = false;
			}
			int num3 = Mathf.Max(16, Mathf.RoundToInt(rect.width / 2f));
			int num4 = Mathf.Max(16, Mathf.RoundToInt(rect.height / 2f));
			if (ownMap == null || ownMap.width != num3 || ownMap.height != num4)
			{
				if (ownMap != null)
				{
					UnityEngine.Object.Destroy(ownMap);
				}
				ownMap = new Texture2D(num3, num4, TextureFormat.RGBA32, mipChain: false)
				{
					name = "IT_CargoMap",
					wrapMode = TextureWrapMode.Clamp,
					filterMode = FilterMode.Bilinear
				};
			}
			BitArray bitArray = exploredField?.GetValue(minimap) as BitArray;
			BitArray bitArray2 = exploredOthersField?.GetValue(minimap) as BitArray;
			int textureSize = minimap.m_textureSize;
			float pixelSize = minimap.m_pixelSize;
			Texture2D mapTexture = minimap.m_mapTexture;
			Color32 color = new Color32(20, 17, 14, byte.MaxValue);
			Color32[] array = new Color32[num3 * num4];
			for (int i = 0; i < num4; i++)
			{
				for (int j = 0; j < num3; j++)
				{
					float num5 = middle.x + (((float)j + 0.5f) / (float)num3 - 0.5f) * zoom * aspect * span;
					float num6 = middle.z + (((float)i + 0.5f) / (float)num4 - 0.5f) * zoom * span;
					int num7 = Mathf.FloorToInt(num5 / pixelSize + (float)textureSize / 2f);
					int num8 = Mathf.FloorToInt(num6 / pixelSize + (float)textureSize / 2f);
					Color32 color2 = color;
					if (num7 >= 0 && num8 >= 0 && num7 < textureSize && num8 < textureSize)
					{
						int num9 = num8 * textureSize + num7;
						if ((bitArray != null && num9 < bitArray.Length && bitArray[num9]) || (bitArray2 != null && num9 < bitArray2.Length && bitArray2[num9]))
						{
							Color32 color3 = mapTexture.GetPixel(num7, num8);
							color3.a = byte.MaxValue;
							color2 = color3;
						}
					}
					array[i * num3 + j] = color2;
				}
			}
			ownMap.SetPixels32(array);
			ownMap.Apply(updateMipmaps: false);
			cargoMap.texture = ownMap;
			cargoMap.uvRect = new Rect(0f, 0f, 1f, 1f);
			cargoMap.gameObject.SetActive(value: true);
		}
		catch (Exception ex)
		{
			if (!ownMapWarned)
			{
				ImmersiveTrader.Plugin.Log.LogWarning("Caravan map: the ground could not be painted: " + ex.Message);
			}
			ownMapWarned = true;
		}
	}

	private static void UpdateCargoMap(Vector3? there, string hereName, string thereName)
	{
		mapPinHere.gameObject.SetActive(value: false);
		mapPinThere.gameObject.SetActive(value: false);
		mapRope.gameObject.SetActive(value: false);
		cargoMap.gameObject.SetActive(value: false);
		mapNameHere.gameObject.SetActive(value: false);
		mapNameThere.gameObject.SetActive(value: false);
		Minimap instance = Minimap.instance;
		Vector3 middle;
		Rect rect;
		float aspect;
		float span;
		float zoom;
		if (there.HasValue)
		{
			Vector3 vector = cargoOrigin;
			Vector3 value = there.Value;
			middle = (vector + value) * 0.5f;
			rect = mapArea.rect;
			aspect = ((rect.height > 1f) ? (rect.width / rect.height) : 1.2f);
			span = ((instance != null) ? (instance.m_pixelSize * (float)instance.m_textureSize) : 20000f);
			float num = Mathf.Abs(vector.x - value.x);
			float num2 = Mathf.Abs(vector.z - value.z);
			zoom = Mathf.Clamp(Mathf.Max(num / (0.62f * aspect * span), num2 / (0.62f * span)), 0.02f, 0.625f);
			PaintTerrain(instance, middle, zoom, aspect, span, rect);
			Vector2 vector2 = Place(vector);
			Vector2 vector3 = Place(value);
			mapPinHere.anchoredPosition = vector2;
			mapPinThere.anchoredPosition = vector3;
			mapPinHere.gameObject.SetActive(value: true);
			mapPinThere.gameObject.SetActive(value: true);
			Vector2 vector4 = vector3 - vector2;
			mapRope.anchoredPosition = (vector2 + vector3) * 0.5f;
			mapRope.sizeDelta = new Vector2(Mathf.Max(4f, vector4.magnitude), 12f);
			mapRope.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vector4.y, vector4.x) * 57.29578f);
			mapRope.gameObject.SetActive(value: true);
			mapNameHere.text = hereName;
			mapNameThere.text = thereName;
			mapNameHere.rectTransform.anchoredPosition = vector2 + new Vector2(0f, -44f);
			mapNameThere.rectTransform.anchoredPosition = vector3 + new Vector2(0f, -44f);
			mapNameHere.gameObject.SetActive(value: true);
			mapNameThere.gameObject.SetActive(value: true);
			mapPinHere.SetAsLastSibling();
			mapPinThere.SetAsLastSibling();
			mapNameHere.transform.SetAsLastSibling();
			mapNameThere.transform.SetAsLastSibling();
		}
		Vector2 Place(Vector3 world)
		{
			return new Vector2((world.x - middle.x) / (zoom * aspect * span) * rect.width, (world.z - middle.z) / (zoom * span) * rect.height);
		}
	}

	private static void CargoBuy()
	{
		Player localPlayer = Player.m_localPlayer;
		TreasureDefinition treasureDefinition = chosenCargo;
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == traderId);
		if ((bool)localPlayer && !(treasureDefinition == null) && !(traderDefinition == null) && CargoCheck(localPlayer, treasureDefinition).State == CState.Available)
		{
			QuestIssuing.TryBuyTreasure(localPlayer, traderDefinition, cargoOrigin, treasureDefinition.Id, 10);
			OrderBook.AskSoon();
			burstUntil = Time.unscaledTime + 4f;
		}
	}

	private static void CargoCancel()
	{
		Player localPlayer = Player.m_localPlayer;
		TreasureDefinition treasureDefinition = chosenCargo;
		if ((bool)localPlayer && !(treasureDefinition == null))
		{
			CInfo cInfo = CargoCheck(localPlayer, treasureDefinition);
			if (!(cInfo.Order == null) && (cInfo.State == CState.Held || cInfo.State == CState.Lost))
			{
				confirmOrder = cInfo.Order;
				confirmTitle.text = Tr.F("Cancel {0}?", treasureDefinition.DisplayName);
				confirmText.text = Tr.F("Frees one active slot. No refund. The original {0}-day cooldown remains. A lost item found later cannot earn a reward.", ActivitySettings.CargoCooldown.Value);
				SetButton(confirmYes, confirmYesLabel, Tr.T("Confirm cancellation"), enabled: true);
				SetButton(confirmNo, confirmNoLabel, Tr.T("Keep order"), enabled: true);
				confirmRoot.SetActive(value: true);
				confirmRoot.transform.SetAsLastSibling();
			}
		}
	}

	private static void CargoTick()
	{
		if (!root || Time.unscaledTime < nextCargoRefresh)
		{
			return;
		}
		nextCargoRefresh = Time.unscaledTime + ((Time.unscaledTime < burstUntil) ? 0.25f : 1f);
		Player localPlayer = Player.m_localPlayer;
		if ((bool)localPlayer && Time.unscaledTime >= nextCooldownAsk)
		{
			nextCooldownAsk = Time.unscaledTime + 15f;
			foreach (TreasureDefinition item in TreasureRegistry.GetForTrader(traderId))
			{
				try
				{
					ItemPurchaseCooldown.DaysLeftForDisplay(localPlayer, traderId, "cargo", item.Id, ActivitySettings.CargoCooldown.Value);
				}
				catch (Exception)
				{
				}
			}
			ItBridge.AskForCamps();
		}
		if (confirmRoot != null && confirmRoot.activeSelf)
		{
			return;
		}
		string text = CargoLeftSignature();
		if (text != cargoLeftSig)
		{
			if (cargoRedraws++ < 8)
			{
				ImmersiveTrader.Plugin.Log.LogDebug("Cargo window redrawn (shipments) " + FirstDifference(cargoLeftSig, text));
			}
			Refresh();
			return;
		}
		string text2 = CargoRightSignature();
		if (text2 != cargoRightSig)
		{
			List<TraderDefinition> destinations = ((chosenCargo != null) ? Destinations(chosenCargo) : new List<TraderDefinition>());
			string text3 = chosenTarget;
			if ((bool)localPlayer)
			{
				EnsureTarget(localPlayer, destinations);
			}
			if (cargoRedraws++ < 8)
			{
				ImmersiveTrader.Plugin.Log.LogDebug("Cargo window redrawn (traders and map) " + FirstDifference(cargoRightSig, text2));
			}
			if (text3 != chosenTarget)
			{
				Refresh();
			}
			else
			{
				RefreshCargoRight();
			}
		}
	}

	internal static void ForgetCooldowns()
	{
		knownCooldown.Clear();
		nextCooldownAsk = 0f;
	}

	internal static bool OpenContracts(string id, string name, Transform anchor)
	{
		if (!Player.m_localPlayer || GUIManager.CustomGUIFront == null || GUIManager.IsHeadless())
		{
			return false;
		}
		logMode = false;
		dungeonMode = false;
		chosenDungeon = null;
		levelFor = null;
		contractMode = true;
		boardMode = true;
		cargoMode = false;
		contractPage = 0;
		chosenContract = null;
		inContracts = false;
		traderId = id;
		traderName = Tr.T(name);
		Anchor = anchor;
		selected = null;
		if (!root || builtChinese != Tr.Chinese)
		{
			Build();
		}
		root.SetActive(value: true);
		root.transform.localScale = Vector3.one * QuestUi.Scale();
		GUIManager.BlockInput(state: true);
		Cursor.visible = true;
		Cursor.lockState = CursorLockMode.None;
		OrderBook.AskSoon();
		nextCooldownAsk = 0f;
		burstUntil = Time.unscaledTime + 3f;
		Refresh();
		return true;
	}

	private static void SwitchPage(int page)
	{
		if (contractPage != page)
		{
			contractPage = page;
			OrderBook.AskSoon();
			nextCooldownAsk = 0f;
			Refresh();
		}
	}

	internal static Sprite TabIcon(string name)
	{
		if (tabIcons.TryGetValue(name, out Sprite value) && value != null)
		{
			return value;
		}
		string resource = "ImmersiveTrader.Assets." + name + ".png";
		string spriteName = "ImmersiveTrader" + name;
		string missing = "Tab icon " + name + " missing; the tab keeps its old picture.";
		Sprite sprite = EmbeddedAssets.LoadSprite(resource, spriteName, null, missing);
		if (sprite != null)
		{
			tabIcons[name] = sprite;
		}
		return sprite;
	}

	private static Sprite? HuntIcon()
	{
		return TabIcon("TabHunting") ?? QuestTabIcon();
	}

	private static Sprite? ContractsIcon()
	{
		return TabIcon("TabContracts") ?? ContractIconRegistry.Parchment ?? QuestTabIcon();
	}

	private static void BuildContracts(Transform b)
	{
		Vector2 vector = new Vector2(0f, 1f);
		pageHunt = PageTab("PageHunt", b, TabX(0), dungeons: false, HuntIcon(), out pageHuntFace, out pageHuntFrame, out pageHuntBook, () =>
		{
			SwitchPage(0);
		});
		pageContracts = PageTab("PageContracts", b, TabX(1), dungeons: true, ContractsIcon(), out pageContractsFace, out pageContractsFrame, out pageContractsBook, () =>
		{
			SwitchPage(1);
		});
		pageHunt.gameObject.SetActive(value: false);
		pageContracts.gameObject.SetActive(value: false);
		contractInfo = QuestSkin.Inset("ContractInfo", b, new Vector2(310f, -322f), new Vector2(522f, 88f), 0.42f).rectTransform;
		float rowY = 5f;
		infoKill = ContractRow(Tr.T("Hunt"), ref rowY, out Text _);
		BuildCutRow(rowY);
		rowY += 26f;
		infoCooldown = ContractRow(Tr.T("Cooldown"), ref rowY, out infoCooldownTag);
		contractInfo.gameObject.SetActive(value: false);
		contractBody = QuestUi.Rect("ContractBody", content, vector, vector, Vector2.zero, Vector2.zero);
		VerticalLayoutGroup verticalLayoutGroup = contractBody.gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.spacing = 6f;
		verticalLayoutGroup.padding = new RectOffset(2, 2, 0, 6);
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childForceExpandWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		contractBody.gameObject.SetActive(value: false);
		tracking = QuestSkin.Button("Tracking", b, Vector2.zero, new Vector2(150f, 28f), out trackingLabel);
		trackingLabel.resizeTextForBestFit = true;
		trackingLabel.resizeTextMinSize = 10;
		trackingLabel.resizeTextMaxSize = 15;
		tracking.onClick.AddListener(ToggleTracking);
		tracking.gameObject.SetActive(value: false);
		BuildConfirm();
	}

	private static bool Trackable(Player player, out bool hidden)
	{
		hidden = false;
		if (!player || cargoMode || (dungeonMode && !logMode))
		{
			return false;
		}
		if (!contractMode)
		{
			if (selected == null || QuestProgress.GetState(selected) != QuestState.Active)
			{
				return false;
			}
			hidden = !QuestProgress.IsTracked(selected);
			return true;
		}
		if (contractPage == 0)
		{
			ItemDrop.ItemData itemData = ((chosenContract == null) ? null : QuestHud.TaskScroll(player, chosenContract));
			if (itemData == null)
			{
				return false;
			}
			hidden = QuestHud.Hidden(player, QuestHud.TaskKey(itemData));
			return true;
		}
		SeaOrder seaOrder = SeaContracts.Get(player, traderId, seaChosen);
		if (seaOrder == null)
		{
			return false;
		}
		hidden = QuestHud.Hidden(player, seaOrder.Key(player));
		return true;
	}

	private static void ShowTracking()
	{
		if (!(tracking == null))
		{
			bool flag = Trackable(Player.m_localPlayer, out var hidden);
			tracking.gameObject.SetActive(flag);
			if (flag)
			{
				RectTransform rectTransform = (RectTransform)tracking.transform;
				Vector2 vector = (rectTransform.pivot = new Vector2(0f, 1f));
				Vector2 anchorMin = (rectTransform.anchorMax = vector);
				rectTransform.anchorMin = anchorMin;
				rectTransform.anchoredPosition = new Vector2(682f, (contractMode && boardMode) ? (-60f) : (-82f));
				SetButton(tracking, trackingLabel, hidden ? Tr.T("Show Tracking") : Tr.T("Hide Tracking"), enabled: true);
			}
		}
	}

	private static void ToggleTracking()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!Trackable(localPlayer, out var hidden))
		{
			return;
		}
		if (!contractMode)
		{
			if (hidden)
			{
				QuestProgress.Track(selected);
			}
			else
			{
				QuestProgress.Untrack(selected);
			}
		}
		else if (contractPage == 0)
		{
			QuestHud.ToggleHidden(localPlayer, QuestHud.TaskKey(QuestHud.TaskScroll(localPlayer, chosenContract)));
		}
		else
		{
			QuestHud.ToggleHidden(localPlayer, SeaContracts.Get(localPlayer, traderId, seaChosen).Key(localPlayer));
		}
		Refresh();
	}

	private static string DaysWord(int days)
	{
		if (days != 1)
		{
			return Tr.F("{0} days", days);
		}
		return Tr.T("1 day");
	}

	private static float TabX(int index)
	{
		return 34f + (float)index * 72f;
	}

	private static void SetTabX(Button tab, float x)
	{
		RectTransform rectTransform = (RectTransform)tab.transform;
		rectTransform.anchoredPosition = new Vector2(x, rectTransform.anchoredPosition.y);
	}

	private static void ExtraTabs(bool show, int open)
	{
		if (!(pageHunt == null))
		{
			pageHunt.gameObject.SetActive(show);
			pageContracts.gameObject.SetActive(show);
			if (show)
			{
				SetTabX(pageHunt, TabX(0));
				SetTabX(pageContracts, TabX(1));
				PageTabLook(pageHunt, pageHuntBook, open == 0);
				PageTabLook(pageContracts, pageContractsBook, open == 1);
			}
		}
	}

	private static void AdjustBar(bool tabs)
	{
		float num = Mathf.Max(140f, pageLabel.preferredWidth + 28f);
		RectTransform rectTransform = (RectTransform)pageBar.transform;
		rectTransform.sizeDelta = new Vector2(num, rectTransform.sizeDelta.y);
		pageLabel.rectTransform.sizeDelta = new Vector2(num - 12f, pageLabel.rectTransform.sizeDelta.y);
		float x = 180f;
		RectTransform rectTransform2 = (RectTransform)pageLine.transform;
		rectTransform2.sizeDelta = new Vector2(x, rectTransform2.sizeDelta.y);
		Transform transform = rectTransform2.Find("Light");
		if (transform != null)
		{
			((RectTransform)transform).sizeDelta = new Vector2(x, ((RectTransform)transform).sizeDelta.y);
		}
	}

	private static void BuildCutRow(float rowY)
	{
		Vector2 vector = new Vector2(0f, 1f);
		TMP_FontAsset tMP_AveriaSansLibre = GUIManager.Instance.TMP_AveriaSansLibre;
		if (tMP_AveriaSansLibre != null)
		{
			infoCutStars = QuestUi.Tmp(QuestUi.Rect("CutStars", contractInfo, vector, vector, new Vector2(96f, 0f - (rowY + 3f)), new Vector2(100f, 20f)).gameObject, tMP_AveriaSansLibre);
			infoCutStars.fontSize = 19f;
			infoCutStars.alignment = TextAlignmentOptions.MidlineLeft;
			infoCutStars.raycastTarget = false;
			infoCutStars.enableWordWrapping = false;
			infoCutStars.richText = true;
		}
		infoCutText = QuestUi.Label("CutText", contractInfo, vector, vector, new Vector2(202f, 0f - (rowY + 5f)), new Vector2(308f, 20f), 16, QuestUi.Green, TextAnchor.UpperLeft, outline: true);
		OneLine(infoCutText, 11);
	}

	private static void LayoutHunt(int percent, int level)
	{
		bool flag = percent > 0;
		infoCutText.gameObject.SetActive(flag);
		if (infoCutStars != null)
		{
			infoCutStars.gameObject.SetActive(flag);
		}
		if (flag)
		{
			int num = Mathf.Clamp(level, 0, 5);
			if (infoCutStars != null)
			{
				infoCutStars.text = "<color=#" + QuestUi.Hex(QuestUi.Title) + ">" + new string('★', num) + "</color><color=#6E6A62>" + new string('☆', 5 - num) + "</color>";
			}
			infoCutText.text = Tr.F("{0}% reduction", percent);
		}
		float num2 = 0f - (5f + (flag ? 2f : 1f) * 26f);
		infoCooldownTag.rectTransform.anchoredPosition = new Vector2(12f, num2 - 7f);
		infoCooldown.rectTransform.anchoredPosition = new Vector2(96f, num2 - 5f);
		float num3 = (flag ? 3f : 2f) * 26f + 10f;
		contractInfo.sizeDelta = new Vector2(522f, num3);
		contractInfo.anchoredPosition = new Vector2(310f, 0f - (410f - num3));
		storyBox.sizeDelta = new Vector2(522f, 410f - num3 - 6f - 138f);
	}

	private static Text ContractRow(string tag, ref float rowY, out Text label)
	{
		Vector2 vector = new Vector2(0f, 1f);
		float num = 0f - rowY;
		rowY += 26f;
		label = QuestUi.Label(tag + "Tag", contractInfo, vector, vector, new Vector2(12f, num - 7f), new Vector2(80f, 20f), 13, QuestUi.Orange, TextAnchor.UpperLeft, outline: true);
		label.text = tag;
		Text text = QuestUi.Label(tag, contractInfo, vector, vector, new Vector2(96f, num - 5f), new Vector2(414f, 20f), 16, QuestUi.Body, TextAnchor.UpperLeft, outline: true);
		OneLine(text, 11);
		return text;
	}

	private static void BuildConfirm()
	{
		Vector2 vector = new Vector2(0.5f, 0.5f);
		Image image = QuestUi.Box("ConfirmDim", root.transform, vector, vector, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.6f));
		QuestUi.Stretch(image.rectTransform);
		image.raycastTarget = true;
		confirmRoot = image.gameObject;
		RectTransform parent = (RectTransform)QuestSkin.Panel(image.transform, new Vector2(470f, 230f)).transform;
		confirmTitle = QuestUi.Label("Title", parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(430f, 36f), 26, QuestUi.Title, TextAnchor.MiddleCenter, outline: true);
		OneLine(confirmTitle, 14);
		confirmText = QuestUi.Label("Text", parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(430f, 90f), 16, QuestUi.Body, TextAnchor.UpperCenter, outline: true, bold: false);
		confirmYes = QuestSkin.Button("ConfirmYes", parent, new Vector2(20f, 16f), new Vector2(205f, 46f), out confirmYesLabel);
		confirmNo = QuestSkin.Button("ConfirmNo", parent, new Vector2(245f, 16f), new Vector2(205f, 46f), out confirmNoLabel);
		OneLine(confirmYesLabel, 12);
		OneLine(confirmNoLabel, 12);
		confirmYes.onClick.AddListener(ConfirmCancel);
		confirmNo.onClick.AddListener(HideConfirm);
		confirmRoot.SetActive(value: false);
	}

	private static void HideConfirm()
	{
		if (confirmRoot != null)
		{
			confirmRoot.SetActive(value: false);
		}
		confirmOrder = null;
		seaConfirm = null;
	}

	private static void HideContracts()
	{
		inContracts = false;
		HideCargo();
		if (contractInfo != null)
		{
			contractInfo.gameObject.SetActive(value: false);
		}
		if (contractBody != null)
		{
			contractBody.gameObject.SetActive(value: false);
		}
		if (descText != null)
		{
			descText.gameObject.SetActive(value: true);
		}
		HideConfirm();
	}

	private static int CooldownQuiet(Player player, TraderActivityDefinition c)
	{
		return CooldownQuiet(player, c.TraderId, "contract", c.Id);
	}

	private static int CooldownQuiet(Player player, string trader, string kind, string id)
	{
		string key = player.GetPlayerID() + "|" + kind + "|" + id;
		int num;
		if (ZNet.instance != null && !ZNet.instance.IsServer())
		{
			if (!MultiplayerNetwork.TryGetCachedCooldown(player, trader, kind, id, out var days))
			{
				if (!knownCooldown.TryGetValue(key, out var value))
				{
					return 0;
				}
				return value;
			}
			num = Math.Max(0, days);
		}
		else
		{
			num = ItemPurchaseCooldown.DaysLeftForDisplay(player, trader, kind, id, ActivitySettings.PurchaseDays(kind));
		}
		knownCooldown[key] = num;
		return num;
	}

	private static List<TraderActivityDefinition> Listed(Player player)
	{
		List<TraderActivityDefinition> list = TraderActivityRegistry.OfferedBy(traderId).ToList();
		foreach (TraderActivityDefinition item in TraderActivityRegistry.Activities.Where((TraderActivityDefinition x) => x.TraderId == traderId && x.Retired))
		{
			CState state = Check(player, item).State;
			if (state == CState.Held || state == CState.Lost)
			{
				list.Add(item);
			}
		}
		return list;
	}

	private static void AskCooldowns(Player player)
	{
		foreach (TraderActivityDefinition item in Listed(player))
		{
			try
			{
				ItemPurchaseCooldown.DaysLeftForDisplay(player, item.TraderId, "contract", item.Id, ActivitySettings.HuntingTaskCooldown.Value);
			}
			catch (Exception)
			{
			}
		}
	}

	private static CInfo Check(Player player, TraderActivityDefinition c)
	{
		CInfo cInfo = new CInfo();
		HashSet<string> hashSet = MultiplayerNetwork.CarriedOrderTokens(player);
		foreach (MultiplayerIssuedLedger.Order item in OrderBook.All)
		{
			if (item.Kind == "contract" && item.Trader == c.TraderId && item.Subject == c.Id)
			{
				cInfo.Order = item;
				break;
			}
		}
		ItemDrop.ItemData itemData = player.GetInventory().GetAllItems().FirstOrDefault((ItemDrop.ItemData x) => ItemOwnership.IsContractOwner(x, player) && ContractMetadata.TryRead(x, out string contractId, out string _, out int _) && contractId == c.Id);
		bool flag = itemData != null;
		cInfo.IssuedRequired = cInfo.Order?.Required ?? ((itemData != null) ? ContractMetadata.GetRequiredAmount(itemData, c.RequiredAmount) : 0);
		cInfo.Cooldown = CooldownQuiet(player, c);
		if (cInfo.Order != null)
		{
			cInfo.State = ((hashSet.Contains(cInfo.Order.Token) | flag) ? CState.Held : CState.Lost);
		}
		else if (flag)
		{
			cInfo.State = CState.Held;
		}
		else if (!HildirBossLedger.Available(c.TargetPrefab))
		{
			cInfo.State = CState.Gone;
		}
		else if (cInfo.Cooldown > 0)
		{
			cInfo.State = CState.Wait;
		}
		else
		{
			cInfo.State = CState.Available;
		}
		return cInfo;
	}

	private static string StateWords(CInfo info)
	{
		return info.State switch
		{
			CState.Held => Tr.T("You hold this contract"),
			CState.Lost => Tr.T("Taken - not in your backpack"),
			CState.Wait => Tr.F("Available in {0} Valheim day{1}", info.Cooldown, (info.Cooldown == 1) ? "" : "s"),
			CState.Gone => Tr.T("The bounty is gone"),
			_ => Tr.T("Available"),
		};
	}

	private static Color StateColour(CState state)
	{
		return state switch
		{
			CState.Available => new Color(0.59f, 0.78f, 0.59f),
			CState.Held => QuestUi.Orange,
			CState.Lost => Amber,
			_ => QuestUi.Grey,
		};
	}

	private static string Signature()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || string.IsNullOrEmpty(traderId))
		{
			return "";
		}
		if (contractPage == 1)
		{
			return SeaSignature();
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(contractPage).Append('|').Append(chosenContract?.Id)
			.Append('|')
			.Append(OrderBook.All.Count)
			.Append('|');
		foreach (TraderActivityDefinition item in Listed(localPlayer))
		{
			CInfo cInfo = Check(localPlayer, item);
			stringBuilder.Append(ActivitySettings.BaseKills(item)).Append(':').Append((int)cInfo.State)
				.Append(':')
				.Append(cInfo.Cooldown)
				.Append(':')
				.Append(cInfo.Order?.Token)
				.Append(';');
		}
		return stringBuilder.ToString();
	}

	private static void SaveScroll()
	{
		if (inContracts && !(listScroll == null) && !(descScroll == null))
		{
			savedList = listScroll.verticalNormalizedPosition;
			savedBody = descScroll.verticalNormalizedPosition;
		}
	}

	private static void RefreshContracts()
	{
		Player localPlayer = Player.m_localPlayer;
		bool flag = contractPage == 0;
		HideCargo();
		windowTitle.gameObject.SetActive(value: false);
		pageQuests.gameObject.SetActive(!boardMode);
		pageDungeons.gameObject.SetActive(!boardMode);
		if (!boardMode)
		{
			PageTabLook(pageQuests, pageQuestsBook, open: false);
			PageTabLook(pageDungeons, pageDungeonsBook, open: false);
		}
		ExtraTabs(show: true, (!flag) ? 1 : 0);
		pageLine.SetActive(value: true);
		pageBar.SetActive(value: true);
		pageLabel.text = (flag ? Tr.T("Hunting Tasks") : Tr.T("Contracts"));
		AdjustBar(tabs: true);
		RectTransform rectTransform = (RectTransform)pageBar.transform;
		rectTransform.anchoredPosition = new Vector2(TabX((!flag) ? 1 : 0), rectTransform.anchoredPosition.y);
		PlaceHead(trader: true);
		ShowStanding();
		strip.gameObject.SetActive(value: false);
		dungeonInfo.gameObject.SetActive(value: false);
		rewardRow.gameObject.SetActive(value: true);
		abortButton.gameObject.SetActive(value: true);
		acceptButton.gameObject.SetActive(value: true);
		descScroll.gameObject.SetActive(value: true);
		logScroll.gameObject.SetActive(value: false);
		descText.gameObject.SetActive(value: false);
		contractBody.gameObject.SetActive(value: true);
		foreach (Transform item in rewardRow)
		{
			UnityEngine.Object.Destroy(item.gameObject);
		}
		for (int num = contractBody.childCount - 1; num >= 0; num--)
		{
			Transform child = contractBody.GetChild(num);
			child.SetParent(null, worldPositionStays: false);
			UnityEngine.Object.Destroy(child.gameObject);
		}
		if (!flag)
		{
			RefreshSea(localPlayer);
			return;
		}
		List<TraderActivityDefinition> list = Listed(localPlayer);
		if (chosenContract == null || !list.Contains(chosenContract))
		{
			chosenContract = list.FirstOrDefault();
		}
		foreach (TraderActivityDefinition item2 in list)
		{
			AddContractRow(item2, localPlayer);
		}
		contractInfo.gameObject.SetActive(value: true);
		LayoutHunt(0, 0);
		rewardRow.anchoredPosition = new Vector2(310f, -416f);
		TraderActivityDefinition traderActivityDefinition = chosenContract;
		if (traderActivityDefinition == null)
		{
			titleText.text = "";
			stateText.text = "";
			infoKill.text = "";
			infoCooldown.text = "";
			BodyLine(Tr.F("{0} has no hunting tasks for you.", traderName), 17, QuestUi.Grey, bold: false);
			SetButton(acceptButton, acceptLabel, Tr.T("Take"), enabled: false);
			SetButton(abortButton, abortLabel, Tr.T("Cancel"), enabled: false);
			FinishLayout();
		}
		else
		{
			CInfo cInfo = Check(localPlayer, traderActivityDefinition);
			titleText.text = traderActivityDefinition.Title;
			stateText.text = StateWords(cInfo);
			stateText.color = StateColour(cInfo.State);
			ShowHunt(traderActivityDefinition, cInfo, localPlayer);
			FillMonsters(traderActivityDefinition, TraderReputation.GetLevel(localPlayer, traderId));
			ShowReward(traderActivityDefinition, localPlayer);
			bool enabled = cInfo.State == CState.Available;
			bool enabled2 = cInfo.Order != null && (cInfo.State == CState.Held || cInfo.State == CState.Lost);
			SetButton(acceptButton, acceptLabel, (cInfo.Cooldown > 0 && cInfo.State != CState.Gone) ? DaysWord(cInfo.Cooldown) : Tr.T("Take"), enabled);
			SetButton(abortButton, abortLabel, Tr.T("Cancel"), enabled2);
			FinishLayout();
		}
	}

	private static void FinishLayout()
	{
		LayoutRebuilder.ForceRebuildLayoutImmediate(list);
		bool flag = list.rect.height > ((RectTransform)listScroll.transform).rect.height + 0.5f;
		listScroll.viewport.offsetMax = new Vector2(flag ? (-9f) : 0f, 0f);
		LayoutRebuilder.ForceRebuildLayoutImmediate(list);
		LayoutRebuilder.ForceRebuildLayoutImmediate(contractBody);
		LayoutRebuilder.ForceRebuildLayoutImmediate(content);
		bool flag2 = inContracts;
		inContracts = true;
		string text = traderId + "|" + contractPage + "|" + chosenContract?.Id;
		listScroll.verticalNormalizedPosition = (flag2 ? Mathf.Clamp01(savedList) : 1f);
		descScroll.verticalNormalizedPosition = ((flag2 && bodyFor == text) ? Mathf.Clamp01(savedBody) : 1f);
		bodyFor = text;
		contractSignature = Signature();
	}

	private static void AddContractRow(TraderActivityDefinition c, Player player)
	{
		CInfo cInfo = Check(player, c);
		bool flag = c == chosenContract;
		bool flag2 = cInfo.State == CState.Available;
		Vector2 vector = new Vector2(0f, 1f);
		RectTransform rectTransform = QuestUi.Rect("Contract", list, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 56f));
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.color = Color.white;
		Button button = rectTransform.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		ColorBlock colors = button.colors;
		Color color = (colors.selectedColor = (colors.normalColor = (flag ? new Color(QuestUi.Orange.r, QuestUi.Orange.g, QuestUi.Orange.b, 0.47f) : new Color(1f, 1f, 1f, 0f))));
		colors.highlightedColor = (flag ? new Color(QuestUi.Orange.r, QuestUi.Orange.g, QuestUi.Orange.b, 0.66f) : new Color(1f, 1f, 1f, 0.12f));
		colors.pressedColor = new Color(1f, 1f, 1f, 0.28f);
		colors.colorMultiplier = 1f;
		colors.fadeDuration = 0.08f;
		colors.disabledColor = color;
		button.colors = colors;
		QuestUi.NoFade(image, color);
		LayoutElement layoutElement = rectTransform.gameObject.AddComponent<LayoutElement>();
		layoutElement.preferredHeight = 56f;
		layoutElement.minHeight = 56f;
		if (flag)
		{
			QuestSkin.Frame(rectTransform);
		}
		QuestSkin.Mark(rectTransform, new Vector2(10f, -10f), 18f, flag2, cInfo.State == CState.Held || cInfo.State == CState.Lost, flag2 ? 0.85f : 0.45f);
		Text text = QuestUi.Label("Text", rectTransform, vector, vector, Vector2.zero, Vector2.zero, 17, (flag2 || cInfo.State == CState.Held) ? QuestUi.Body : QuestUi.Grey, TextAnchor.MiddleLeft, outline: true);
		text.text = c.Title;
		Across(text, 36f, 6f, 24f, 46f);
		OneLine(text, 12);
		Text text2 = QuestUi.Label("Sub", rectTransform, vector, vector, Vector2.zero, Vector2.zero, 13, StateColour(cInfo.State), TextAnchor.MiddleLeft, outline: true, bold: false);
		text2.text = StateWords(cInfo);
		Across(text2, 36f, 31f, 18f, 46f);
		OneLine(text2, 11);
		Sprite sprite = ContractIconRegistry.ForSkill(c.RewardSkill);
		if (sprite != null)
		{
			Image image2 = QuestUi.Box("Skill", rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(32f, 32f), Color.white);
			image2.sprite = sprite;
			image2.preserveAspect = true;
			image2.raycastTarget = false;
		}
		TraderActivityDefinition captured = c;
		button.onClick.AddListener(() =>
		{
			chosenContract = captured;
			Refresh();
		});
	}

	private static void ShowHunt(TraderActivityDefinition c, CInfo info, Player player)
	{
		int level = TraderReputation.GetLevel(player, traderId);
		int num = ((info.IssuedRequired > 0) ? info.IssuedRequired : ContractTargets.Required(c, level));
		infoKill.text = ContractTargets.Describe(c.TargetPrefab, num);
		LayoutHunt((!ContractTargets.IsComposite(c.TargetPrefab) && num < ActivitySettings.BaseKills(c)) ? Mathf.RoundToInt((1f - ContractRequirementScaling.MultiplierForLevel(level)) * 100f) : 0, level);
		int cooldown = info.Cooldown;
		infoCooldown.text = ((cooldown > 0) ? (cooldown + ((cooldown == 1) ? Tr.T(" day left") : Tr.T(" days left"))) : Tr.T("Ready"));
		infoCooldown.color = ((cooldown > 0) ? QuestUi.Orange : QuestUi.Green);
	}

	private static Text BodyLine(string text, int size, Color colour, bool bold)
	{
		Vector2 vector = new Vector2(0f, 1f);
		Text text2 = QuestUi.Label("Line", contractBody, vector, vector, Vector2.zero, Vector2.zero, size, colour, TextAnchor.UpperLeft, outline: false, bold);
		text2.text = text;
		return text2;
	}

	private static string Tag(string tag, string value)
	{
		return "<color=#" + QuestUi.Hex(QuestUi.Orange) + ">" + tag + "</color>  " + value;
	}

	private static float LockMark(Transform parent, Vector2 pos, int need)
	{
		Vector2 vector = new Vector2(0f, 1f);
		if (padlockSprite == null)
		{
			padlockSprite = EmbeddedAssets.LoadSprite("ImmersiveTrader.Assets.TraderLockedIcon.png", "ImmersiveTraderLockedIcon", null, "Padlock icon missing; the shut rows show words only.");
		}
		float num = 0f;
		if (padlockSprite != null)
		{
			Image image = QuestUi.Box("Padlock", parent, vector, vector, pos, new Vector2(20f, 20f), new Color(0.78f, 0.75f, 0.7f, 0.95f));
			image.sprite = padlockSprite;
			image.preserveAspect = true;
			image.raycastTarget = false;
			num = 24f;
		}
		Text text = QuestUi.Label("Need", parent, vector, vector, new Vector2(pos.x + num, pos.y), new Vector2(160f, 22f), 15, QuestUi.Grey, TextAnchor.UpperLeft, outline: false, bold: false);
		text.horizontalOverflow = HorizontalWrapMode.Overflow;
		text.text = Tr.F("Reputation {0}", need);
		return num + text.preferredWidth;
	}

	private static void FillMonsters(TraderActivityDefinition c, int level)
	{
		List<string> list = ContractTargets.Parts(c.TargetPrefab).SelectMany((ContractTargets.Part p) => p.Prefabs).Distinct()
			.Take(6)
			.ToList();
		bool flag = true;
		foreach (string item in list)
		{
			if (!flag)
			{
				QuestUi.Box("Rule", contractBody, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(0f, 1f), new Color(1f, 1f, 1f, 0.12f)).gameObject.AddComponent<LayoutElement>().preferredHeight = 1f;
			}
			flag = false;
			AddMonster(item, level);
		}
	}

	private static void AddMonster(string prefab, int level)
	{
		MonsterInfo monsterInfo = MonsterFacts.Get(prefab);
		Vector2 tl = new Vector2(0f, 1f);
		Vector2 vector = new Vector2(0.5f, 0.5f);
		BodyLine(monsterInfo.Name, 21, QuestUi.Title, bold: true);
		RectTransform rectTransform = QuestUi.Rect("Card", contractBody, tl, tl, Vector2.zero, new Vector2(0f, 158f));
		LayoutElement layoutElement = rectTransform.gameObject.AddComponent<LayoutElement>();
		QuestSkin.Inset("PortraitBack", rectTransform, new Vector2(4f, -4f), new Vector2(150f, 150f), 0.55f);
		RenderTexture renderTexture = MonsterFacts.Preview(prefab);
		if (renderTexture != null)
		{
			RawImage rawImage = QuestUi.Rect("Portrait", rectTransform, tl, tl, new Vector2(4f, -4f), new Vector2(150f, 150f)).gameObject.AddComponent<RawImage>();
			rawImage.texture = renderTexture;
			rawImage.raycastTarget = false;
		}
		else if (monsterInfo.Fallback != null)
		{
			Image image = QuestUi.Box("Portrait", rectTransform, tl, tl, new Vector2(24f, -24f), new Vector2(110f, 110f), Color.white);
			image.sprite = monsterInfo.Fallback;
			image.preserveAspect = true;
			image.raycastTarget = false;
		}
		float num = 164f;
		float textW = 486f - num;
		RectTransform column = QuestUi.Rect("Facts", rectTransform, tl, tl, new Vector2(num, -4f), new Vector2(textW, 10f));
		float factsY = 0f;
		if (!monsterInfo.FromPrefab)
		{
			Row(Tr.T("This creature's data is not available."));
		}
		if (monsterInfo.Health > 0f)
		{
			Row(Tag(Tr.T("Health"), monsterInfo.Health.ToString("0")));
		}
		if (level >= 2)
		{
			Row(Tag(Tr.T("Weak to"), (monsterInfo.Weak.Length > 0) ? monsterInfo.Weak : Tr.T("None")));
			Row(Tag(Tr.T("Resists"), (monsterInfo.Resists.Length > 0) ? monsterInfo.Resists : Tr.T("None")));
		}
		else
		{
			ShutRow(Tr.T("Weak to"), 2);
			ShutRow(Tr.T("Resists"), 2);
		}
		if (level >= 3)
		{
			Row("<color=#" + QuestUi.Hex(QuestUi.Orange) + ">" + Tr.T("Attacks") + "</color>" + ((monsterInfo.Attacks.Count > 0) ? ("\n  " + string.Join("\n  ", monsterInfo.Attacks)) : ("  " + Tr.T("None"))));
			Row(Tag(Tr.T("Found"), (monsterInfo.Found.Length > 0) ? monsterInfo.Found : Tr.T("Unknown")));
		}
		else
		{
			ShutRow(Tr.T("Attacks"), 3);
			ShutRow(Tr.T("Found"), 3);
		}
		if (monsterInfo.Drops.Count > 0 && level < 4)
		{
			ShutRow(Tr.T("Loot"), 4);
		}
		float num2 = Mathf.Max(158f, factsY + 10f);
		column.sizeDelta = new Vector2(textW, num2);
		layoutElement.preferredHeight = num2;
		layoutElement.minHeight = num2;
		if (monsterInfo.Drops.Count == 0 || level < 4)
		{
			return;
		}
		BodyLine("<color=#" + QuestUi.Hex(QuestUi.Orange) + ">" + Tr.T("Loot") + "</color>", 14, QuestUi.Body, bold: true);
		int num3 = Mathf.Max(1, Mathf.FloorToInt(6.6486487f));
		int num4 = (monsterInfo.Drops.Count + num3 - 1) / num3;
		float num5 = 86f;
		float num6 = (float)num4 * num5 + (float)(num4 - 1) * 2f + 4f;
		RectTransform rectTransform2 = QuestUi.Rect("Loot", contractBody, tl, tl, Vector2.zero, new Vector2(0f, num6));
		LayoutElement layoutElement2 = rectTransform2.gameObject.AddComponent<LayoutElement>();
		layoutElement2.preferredHeight = num6;
		layoutElement2.minHeight = num6;
		for (int i = 0; i < monsterInfo.Drops.Count; i++)
		{
			DropInfo dropInfo = monsterInfo.Drops[i];
			float num7 = 4f + (float)(i % num3) * 74f;
			float num8 = (float)(-(i / num3)) * (num5 + 2f) - 2f;
			Image image2 = QuestSkin.Inset("Slot", rectTransform2, new Vector2(num7, num8), new Vector2(68f, 68f), 0.55f);
			if (dropInfo.Icon != null)
			{
				Image image3 = QuestUi.Box("Icon", image2.transform, vector, vector, new Vector2(0f, 3f), new Vector2(48f, 48f), Color.white);
				image3.sprite = dropInfo.Icon;
				image3.preserveAspect = true;
				image3.raycastTarget = false;
			}
			QuestUi.Label("Amount", image2.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-4f, 2f), new Vector2(60f, 18f), 13, Color.white, TextAnchor.LowerRight, outline: true).text = dropInfo.Count;
			if (dropInfo.Chance.Length > 0)
			{
				QuestUi.Label("Chance", image2.transform, tl, tl, new Vector2(4f, -2f), new Vector2(60f, 16f), 12, QuestUi.Orange, TextAnchor.UpperLeft, outline: true, bold: false).text = dropInfo.Chance;
			}
			Text text = QuestUi.Label("Name", rectTransform2, tl, tl, new Vector2(num7 - 3f, num8 - 68f - 1f), new Vector2(74f, 16f), 11, QuestUi.Body, TextAnchor.UpperCenter, outline: false, bold: false);
			text.text = dropInfo.Name;
			OneLine(text, 8);
		}
		void Row(string rich)
		{
			Text text2 = QuestUi.Label("Fact", column, tl, tl, new Vector2(0f, 0f - factsY), new Vector2(textW, 400f), 15, QuestUi.Body, TextAnchor.UpperLeft, outline: false, bold: false);
			text2.text = rich;
			float preferredHeight = text2.preferredHeight;
			text2.rectTransform.sizeDelta = new Vector2(textW, preferredHeight);
			factsY += preferredHeight + 3f;
		}
		void ShutRow(string tag, int need)
		{
			Text text2 = QuestUi.Label("Tag", column, tl, tl, new Vector2(0f, 0f - factsY), new Vector2(textW, 22f), 15, QuestUi.Orange, TextAnchor.UpperLeft, outline: false, bold: false);
			text2.horizontalOverflow = HorizontalWrapMode.Overflow;
			text2.text = tag;
			float num9 = text2.preferredWidth + 6f;
			text2.rectTransform.sizeDelta = new Vector2(num9, 22f);
			LockMark(column, new Vector2(num9 + 4f, 0f - (factsY + 1f)), need);
			factsY += 25f;
		}
	}

	private static string SkillName(Skills.SkillType skill)
	{
		string text = ((Localization.instance != null) ? Localization.instance.Localize("$skill_" + skill.ToString().ToLowerInvariant()) : "");
		if (!string.IsNullOrEmpty(text) && !text.StartsWith("$") && !text.StartsWith("["))
		{
			return text;
		}
		return skill.ToString();
	}

	private static void ShowReward(TraderActivityDefinition c, Player player)
	{
		Vector2 vector = new Vector2(0f, 1f);
		int num = Mathf.RoundToInt(c.RewardSkillLevels);
		string text = SkillName(c.RewardSkill);
		bool active = PovXp.Active;
		float num2 = PovXp.ContractPercent(c.TraderId);
		QuestSkin.Slot(rewardRow, Vector2.zero, ContractIconRegistry.ForSkill(c.RewardSkill), active ? "XP" : text, num, out var size, active ? (num2.ToString("0.#") + " %") : ("+" + num));
		int num3 = TraderTally.Get(player, "contractdone", c.Id);
		Text text2 = QuestUi.Label("Done", rewardRow, vector, vector, new Vector2(size.x + 14f, -4f), new Vector2(522f - size.x - 20f, size.y - 8f), 17, QuestUi.Body, TextAnchor.MiddleLeft, outline: true, bold: false);
		text2.verticalOverflow = VerticalWrapMode.Overflow;
		text2.text = Tr.F("Completed {0} time(s)", num3) + "\n<size=14><color=#" + QuestUi.Hex(QuestUi.Grey) + ">" + (active ? Tr.F("Hand it in to receive {0:0.#} % of a level in XP", num2) : Tr.F("Hand it in to raise {0} by {1}", text, num)) + "\n" + Tr.F("+{0} reputation", 2) + "</color></size>";
	}

	private static void ContractTake()
	{
		Player localPlayer = Player.m_localPlayer;
		TraderActivityDefinition traderActivityDefinition = chosenContract;
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == traderId);
		if (contractPage == 1)
		{
			SeaAccept();
		}
		else if ((bool)localPlayer && !(traderActivityDefinition == null) && !(traderDefinition == null) && contractPage == 0 && Check(localPlayer, traderActivityDefinition).State == CState.Available)
		{
			NativeContractBridge.TryIssue(localPlayer, traderDefinition, traderActivityDefinition);
			OrderBook.AskSoon();
			burstUntil = Time.unscaledTime + 4f;
		}
	}

	private static void ContractCancel()
	{
		Player localPlayer = Player.m_localPlayer;
		TraderActivityDefinition traderActivityDefinition = chosenContract;
		if (contractPage == 1)
		{
			SeaAskCancel();
		}
		else if ((bool)localPlayer && !(traderActivityDefinition == null) && contractPage == 0)
		{
			CInfo cInfo = Check(localPlayer, traderActivityDefinition);
			if (!(cInfo.Order == null) && (cInfo.State == CState.Held || cInfo.State == CState.Lost))
			{
				confirmOrder = cInfo.Order;
				confirmTitle.text = Tr.F("Cancel {0}?", traderActivityDefinition.Title);
				confirmText.text = Tr.F("Frees one active slot. No refund. The original {0}-day cooldown remains. A lost item found later cannot earn a reward.", ActivitySettings.HuntingTaskCooldown.Value);
				SetButton(confirmYes, confirmYesLabel, Tr.T("Confirm cancellation"), enabled: true);
				SetButton(confirmNo, confirmNoLabel, Tr.T("Keep order"), enabled: true);
				confirmRoot.SetActive(value: true);
				confirmRoot.transform.SetAsLastSibling();
			}
		}
	}

	private static void ConfirmCancel()
	{
		Player localPlayer = Player.m_localPlayer;
		MultiplayerIssuedLedger.Order order = confirmOrder;
		SeaJob? seaJob = seaConfirm;
		HideConfirm();
		if ((bool)localPlayer && seaJob.HasValue)
		{
			SeaContracts.Cancel(localPlayer, traderId, seaJob.Value);
			Refresh();
		}
		else if ((bool)localPlayer && !(order == null))
		{
			MultiplayerNetwork.RequestCancellation(localPlayer, new MultiplayerIssuedLedger.ActiveJob(order.Token, order.Kind, order.Trader, order.Subject));
			OrderBook.AskSoon();
			burstUntil = Time.unscaledTime + 4f;
		}
	}

	private static void ContractTick()
	{
		if ((bool)root && !(Time.unscaledTime < nextContractRefresh))
		{
			nextContractRefresh = Time.unscaledTime + ((Time.unscaledTime < burstUntil) ? 0.25f : 1f);
			Player localPlayer = Player.m_localPlayer;
			if ((bool)localPlayer && Time.unscaledTime >= nextCooldownAsk)
			{
				nextCooldownAsk = Time.unscaledTime + 15f;
				AskCooldowns(localPlayer);
			}
			if ((!(confirmRoot != null) || !confirmRoot.activeSelf) && Signature() != contractSignature)
			{
				Refresh();
			}
		}
	}

	private static List<(string Title, string Text, Sprite Picture)> StoryPages(QuestDef q)
	{
		List<(string Title, string Text, Sprite Picture)> pages = new List<(string, string, Sprite)>();
		if (q == null)
		{
			return pages;
		}
		QuestState state = QuestProgress.GetState(q);
		if (state != QuestState.Active && state != QuestState.Done)
		{
			return pages;
		}
		bool flag = QuestProgress.Var(q, "shortcut") != null;
		Add(Tr.T("Beginning"), (flag && q.IntroVariant != null) ? q.IntroVariant : q.Description);
		foreach (RewardDef item in q.GiveOnAccept)
		{
			Letter(item.Prefab);
		}
		int num = ((state != QuestState.Done) ? Mathf.Min(QuestProgress.Step(q), q.Objectives.Count) : ((!flag) ? q.Objectives.Count : 0));
		for (int i = 0; i < num; i++)
		{
			ObjectiveDef objectiveDef = q.Objectives[i];
			if (objectiveDef.Kind == ObjectiveKind.Inspect)
			{
				Add(objectiveDef.ReadTitle ?? objectiveDef.Text, objectiveDef.ReadText);
			}
			if (objectiveDef.Pages != null)
			{
				for (int j = 0; j < objectiveDef.Pages.Length; j++)
				{
					Add((objectiveDef.ReadTitle ?? objectiveDef.Text) + " (" + (j + 1) + ")", Tr.T(objectiveDef.Pages[j]));
				}
			}
			if (!string.IsNullOrEmpty(objectiveDef.Dialogue))
			{
				Add(objectiveDef.Text, string.IsNullOrEmpty(objectiveDef.Shout) ? objectiveDef.Dialogue : (objectiveDef.Dialogue + "\n\n" + Tr.T(objectiveDef.Shout)));
			}
			Letter(objectiveDef.Item);
			Letter(objectiveDef.GiveItem);
		}
		if (state == QuestState.Done)
		{
			string text = QuestProgress.Var(q, "outcome");
			Add(Tr.T("Ending"), (text != null && q.CompleteVariants.TryGetValue(text, out string value)) ? Tr.T(value) : q.CompleteText);
		}
		return pages;
		void Add(string title, string text2, Sprite drawing = null)
		{
			if (!string.IsNullOrEmpty(text2) && pages.All(((string Title, string Text, Sprite Picture) p) => p.Text != text2))
			{
				pages.Add((string.IsNullOrEmpty(title) ? q.Title : title, text2, drawing));
			}
		}
		void Letter(string prefab)
		{
			if (!string.IsNullOrEmpty(prefab) && QuestItems.Readable.TryGetValue(prefab, out KeyValuePair<string, string> value2))
			{
				Add(Tr.T(value2.Key), value2.Value, QuestHideout.Picture(prefab));
			}
		}
	}

	private static void BuildStory(Transform parent)
	{
		Vector2 vector = new Vector2(0f, 1f);
		storyRow = QuestSkin.Inset("Scrolls", parent, new Vector2(310f, -138f), new Vector2(522f, 82f), 0.42f).rectTransform;
		Image image = QuestUi.Box("Viewport", storyRow, vector, vector, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
		QuestUi.Stretch(image.rectTransform);
		image.rectTransform.offsetMin = new Vector2(6f, 8f);
		image.rectTransform.offsetMax = new Vector2(-6f, -3f);
		image.raycastTarget = true;
		image.gameObject.AddComponent<RectMask2D>();
		storyCells = QuestUi.Rect("Cells", image.transform, vector, vector, Vector2.zero, Vector2.zero);
		storyCells.anchorMin = new Vector2(0f, 0f);
		storyCells.anchorMax = new Vector2(0f, 1f);
		storyCells.pivot = new Vector2(0f, 0.5f);
		HorizontalLayoutGroup horizontalLayoutGroup = storyCells.gameObject.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.spacing = 4f;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.childForceExpandHeight = true;
		storyCells.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
		RectTransform rectTransform = QuestUi.Rect("Scrollbar", storyRow, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = new Vector2(1f, 0f);
		rectTransform.pivot = new Vector2(0.5f, 0f);
		rectTransform.offsetMin = new Vector2(8f, 2f);
		rectTransform.offsetMax = new Vector2(-8f, 6f);
		rectTransform.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
		RectTransform rectTransform2 = QuestUi.Rect("Handle", rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
		Image image2 = rectTransform2.gameObject.AddComponent<Image>();
		image2.color = new Color(0.77f, 0.59f, 0.35f, 0.9f);
		Scrollbar scrollbar = rectTransform.gameObject.AddComponent<Scrollbar>();
		scrollbar.direction = Scrollbar.Direction.LeftToRight;
		scrollbar.handleRect = rectTransform2;
		scrollbar.targetGraphic = image2;
		storyRowScroll = storyRow.gameObject.AddComponent<ScrollRect>();
		storyRowScroll.viewport = image.rectTransform;
		storyRowScroll.content = storyCells;
		storyRowScroll.horizontal = true;
		storyRowScroll.vertical = false;
		storyRowScroll.movementType = ScrollRect.MovementType.Clamped;
		storyRowScroll.scrollSensitivity = 30f;
		storyRowScroll.horizontalScrollbar = scrollbar;
		storyRowScroll.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
		storyRow.gameObject.SetActive(value: false);
	}

	private static void HideStory()
	{
		if (storyRow != null)
		{
			storyRow.gameObject.SetActive(value: false);
		}
	}

	private static void ShowStory(QuestDef q)
	{
		List<(string, string, Sprite)> list = StoryPages(q);
		if (storyRow == null || list.Count == 0)
		{
			HideStory();
			return;
		}
		for (int num = storyCells.childCount - 1; num >= 0; num--)
		{
			Transform child = storyCells.GetChild(num);
			child.SetParent(null, worldPositionStays: false);
			UnityEngine.Object.Destroy(child.gameObject);
		}
		ItemDrop itemDrop = ((!(ObjectDB.instance != null)) ? null : ObjectDB.instance.GetItemPrefab("IT_MikiLetter")?.GetComponent<ItemDrop>());
		Sprite sprite = ((itemDrop != null) ? itemDrop.m_itemData.GetIcon() : null);
		Vector2 vector = new Vector2(0.5f, 1f);
		Vector2 vector2 = new Vector2(0.5f, 0f);
		foreach (var item4 in list)
		{
			string item = item4.Item1;
			string item2 = item4.Item2;
			Sprite item3 = item4.Item3;
			Image image = QuestUi.Box("Scroll", storyCells, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(100f, 0f), Color.white);
			LayoutElement layoutElement = image.gameObject.AddComponent<LayoutElement>();
			layoutElement.preferredWidth = 100f;
			layoutElement.minWidth = 100f;
			Button button = image.gameObject.AddComponent<Button>();
			button.targetGraphic = image;
			ColorBlock colors = button.colors;
			Color normalColor = (colors.selectedColor = new Color(1f, 1f, 1f, 0f));
			colors.normalColor = normalColor;
			colors.highlightedColor = new Color(1f, 1f, 1f, 0.14f);
			colors.pressedColor = new Color(1f, 1f, 1f, 0.28f);
			colors.colorMultiplier = 1f;
			colors.fadeDuration = 0.08f;
			button.colors = colors;
			QuestUi.NoFade(image, colors.normalColor);
			if (sprite != null)
			{
				Image image2 = QuestUi.Box("Icon", image.transform, vector, vector, new Vector2(0f, -1f), new Vector2(36f, 36f), Color.white);
				image2.sprite = sprite;
				image2.preserveAspect = true;
				image2.raycastTarget = false;
			}
			Text text = QuestUi.Label("Name", image.transform, vector2, vector2, new Vector2(0f, 1f), new Vector2(96f, 31f), 12, QuestUi.Body, TextAnchor.MiddleCenter, outline: true, bold: false);
			text.text = item;
			text.resizeTextForBestFit = true;
			text.resizeTextMinSize = 9;
			text.resizeTextMaxSize = 12;
			string pageTitle = item;
			string pageText = item2;
			Sprite pageDrawing = item3;
			button.onClick.AddListener(() =>
			{
				ShowReader(pageTitle, pageText, pageDrawing);
			});
		}
		float num2 = storyBox.sizeDelta.y - 82f - 6f;
		storyBox.sizeDelta = new Vector2(522f, num2);
		storyRow.anchoredPosition = new Vector2(310f, 0f - (138f + num2 + 6f));
		storyRow.gameObject.SetActive(value: true);
		if (storyShownFor != q.Id)
		{
			storyShownFor = q.Id;
			storyRowScroll.horizontalNormalizedPosition = 0f;
		}
	}

	private static void HideSteps()
	{
		if (stepRows != null)
		{
			stepRows.gameObject.SetActive(value: false);
		}
	}

	private static void ShowSteps(QuestDef q)
	{
		Vector2 vector = new Vector2(0f, 1f);
		if (stepRows == null)
		{
			stepRows = QuestUi.Rect("Steps", content, vector, vector, Vector2.zero, Vector2.zero);
			VerticalLayoutGroup verticalLayoutGroup = stepRows.gameObject.AddComponent<VerticalLayoutGroup>();
			verticalLayoutGroup.padding = new RectOffset(0, 0, 14, 4);
			verticalLayoutGroup.spacing = 3f;
			verticalLayoutGroup.childControlWidth = true;
			verticalLayoutGroup.childControlHeight = true;
			verticalLayoutGroup.childForceExpandWidth = true;
			verticalLayoutGroup.childForceExpandHeight = false;
		}
		for (int num = stepRows.childCount - 1; num >= 0; num--)
		{
			Transform child = stepRows.GetChild(num);
			child.SetParent(null, worldPositionStays: false);
			UnityEngine.Object.Destroy(child.gameObject);
		}
		foreach (ObjectiveDef objective in q.Objectives)
		{
			RectTransform rectTransform = QuestUi.Rect("Step", stepRows, vector, vector, Vector2.zero, Vector2.zero);
			VerticalLayoutGroup verticalLayoutGroup2 = rectTransform.gameObject.AddComponent<VerticalLayoutGroup>();
			verticalLayoutGroup2.padding = new RectOffset(28, 0, 1, 1);
			verticalLayoutGroup2.childControlWidth = true;
			verticalLayoutGroup2.childControlHeight = true;
			verticalLayoutGroup2.childForceExpandWidth = true;
			verticalLayoutGroup2.childForceExpandHeight = false;
			QuestSkin.Mark(rectTransform, new Vector2(2f, -2f), 18f, done: true, dot: false, 0.85f);
			Transform transform = rectTransform.Find("Mark");
			if (transform != null)
			{
				transform.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
			}
			QuestUi.Label("Text", rectTransform, vector, vector, Vector2.zero, Vector2.zero, 16, QuestUi.Body, TextAnchor.UpperLeft, outline: false, bold: false).text = objective.Text;
		}
		stepRows.SetAsLastSibling();
		stepRows.gameObject.SetActive(value: true);
	}

	private static void ShowReader(string title, string text, Sprite drawing)
	{
		QuestReader.Show(title, text, drawing);
	}

	private static void HideReader()
	{
		QuestReader.Hide();
	}

	internal static void SetShopWidth(float w)
	{
		if ((bool)root)
		{
			((RectTransform)root.transform).sizeDelta = new Vector2(860f + w, 560f);
		}
	}

	internal static void Open(string id, string name, Transform anchor, string select = null)
	{
		if ((bool)Player.m_localPlayer && !(GUIManager.CustomGUIFront == null) && !GUIManager.IsHeadless())
		{
			logMode = false;
			dungeonMode = false;
			chosenDungeon = null;
			levelFor = null;
			contractMode = false;
			boardMode = false;
			cargoMode = false;
			traderId = id;
			traderName = Tr.T(name);
			Anchor = anchor;
			selected = ((select == null) ? null : QuestCatalog.Get(select));
			if (!root || builtChinese != Tr.Chinese)
			{
				Build();
			}
			root.SetActive(value: true);
			root.transform.localScale = Vector3.one * QuestUi.Scale();
			GUIManager.BlockInput(state: true);
			Cursor.visible = true;
			Cursor.lockState = CursorLockMode.None;
			Refresh();
		}
	}

	internal static void OpenLog()
	{
		if (!Player.m_localPlayer || GUIManager.CustomGUIFront == null || GUIManager.IsHeadless())
		{
			return;
		}
		logMode = true;
		contractMode = false;
		boardMode = false;
		cargoMode = false;
		Anchor = null;
		selected = null;
		List<string> list = Traders();
		if (traderId == null || !list.Contains(traderId))
		{
			traderId = list.FirstOrDefault((string t) => Count(t, QuestState.Active) > 0) ?? list.LastOrDefault((string t) => Count(t, QuestState.Done) > 0) ?? list.FirstOrDefault();
		}
		if (traderId != null)
		{
			if (!root || builtChinese != Tr.Chinese)
			{
				Build();
			}
			root.SetActive(value: true);
			root.transform.localScale = Vector3.one * QuestUi.Scale();
			GUIManager.BlockInput(state: true);
			Cursor.visible = true;
			Cursor.lockState = CursorLockMode.None;
			Refresh();
		}
	}

	private static List<string> Traders()
	{
		return (from t in TraderRegistry.Traders
			orderby t.IsLegendary ? 1 : 0, t.BiomeTier
			select t.Id).ToList();
	}

	private static string NameOf(string id)
	{
		return Tr.T(TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == id)?.Name ?? id);
	}

	private static Standing StandingOf(string id)
	{
		Player localPlayer = Player.m_localPlayer;
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == id);
		if (!localPlayer || traderDefinition == null)
		{
			return Standing.NotFound;
		}
		bool flag = TraderReputation.Get(localPlayer, id) > 0 || Count(id, QuestState.Done) + Count(id, QuestState.Active) > 0 || TraderTally.Get(localPlayer, "contract", id) + TraderTally.Get(localPlayer, "cargo", id) > 0;
		if (!flag && (bool)Minimap.instance && explored != null && ItBridge.TryTraderPosition(id, out var position))
		{
			try
			{
				flag = (bool)explored.Invoke(Minimap.instance, new object[1] { position });
			}
			catch (Exception)
			{
				flag = false;
			}
		}
		if (!flag)
		{
			return Standing.NotFound;
		}
		if (!ProgressionGate.CanAccessTrader(localPlayer, traderDefinition))
		{
			return Standing.Locked;
		}
		return Standing.Known;
	}

	private static int Count(string trader, QuestState state)
	{
		return QuestCatalog.ForTrader(trader).Count((QuestDef q) => QuestProgress.GetState(q) == state);
	}

	internal static void Close()
	{
		if (IsOpen)
		{
			QuestRendering.Active = null;
			root.SetActive(value: false);
			HideConfirm();
			HideReader();
			TraderDock.Undock();
			GUIManager.BlockInput(state: false);
			Cursor.visible = false;
			Cursor.lockState = CursorLockMode.Locked;
		}
	}

	internal static void Tick()
	{
		if (IsOpen && contractMode)
		{
			ContractTick();
		}
		if (IsOpen && cargoMode)
		{
			CargoTick();
		}
		NoRoomTick();
		if (IsOpen && !(Time.unscaledTime < nextStanding))
		{
			ShowStanding();
		}
	}

	private static bool builtChinese;

	private static void Build()
	{
		if (root) UnityEngine.Object.Destroy(root);
		builtChinese = Tr.Chinese;
		QuestSkin.Discover();
		Vector2 vector = new Vector2(0f, 1f);
		Vector2 vector2 = new Vector2(0.5f, 1f);
		root = QuestSkin.Panel(GUIManager.CustomGUIFront.transform, new Vector2(860f, 560f));
		RectTransform rectTransform = QuestUi.Rect("Content", root.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(860f, 560f));
		windowTitle = QuestUi.Label("Title", rectTransform, vector2, vector2, new Vector2(0f, -14f), new Vector2(400f, 44f), 34, QuestUi.Orange, TextAnchor.MiddleCenter, outline: true);
		windowTitle.font = Tr.Chinese ? QuestUi.PickFont(true) : GUIManager.Instance.NorseBold;
		Image image = QuestUi.Box("PageLine", rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -80f), new Vector2(160f, 3f), new Color(0f, 0f, 0f, 0.55f));
		image.raycastTarget = false;
		pageLine = image.gameObject;
		QuestUi.Box("Light", image.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(160f, 1f), new Color(1f, 0.85f, 0.6f, 0.12f)).raycastTarget = false;
		pageQuests = PageTab("PageQuests", rectTransform, 34f, dungeons: false, QuestTabIcon(), out pageQuestsFace, out pageQuestsFrame, out pageQuestsBook);
		pageDungeons = PageTab("PageDungeons", rectTransform, 106f, dungeons: true, TabIcon("TabDungeons") ?? SkullSprite(), out pageDungeonsFace, out pageDungeonsFrame, out pageDungeonsBook);
		Image image2 = QuestUi.Box("PageBar", rectTransform, vector, vector, new Vector2(34f, -84f), new Vector2(140f, 38f), new Color(1f, 0.7f, 0.3f, 0.78f));
		image2.raycastTarget = false;
		pageBar = image2.gameObject;
		pageLabel = QuestUi.Label("PageName", image2.transform, vector, vector, new Vector2(12f, 0f), new Vector2(128f, 38f), 30, QuestUi.Body, TextAnchor.MiddleLeft, outline: true);
		pageLabel.font = Tr.Chinese ? QuestUi.PickFont(true) : GUIManager.Instance.NorseBold;
		header = QuestUi.Label("Header", rectTransform, vector2, vector2, new Vector2(0f, -58f), new Vector2(500f, 26f), 19, QuestUi.Body, TextAnchor.MiddleCenter, outline: true);
		headerFont = header.font;
		TMP_FontAsset tMP_AveriaSansLibre = GUIManager.Instance.TMP_AveriaSansLibre;
		if (tMP_AveriaSansLibre != null)
		{
			headerStars = QuestUi.Tmp(QuestUi.Rect("HeaderStars", rectTransform, vector2, new Vector2(0f, 1f), Vector2.zero, new Vector2(120f, 28f)).gameObject, tMP_AveriaSansLibre);
			headerStars.fontSize = 22f;
			headerStars.alignment = TextAlignmentOptions.MidlineLeft;
			headerStars.raycastTarget = false;
			headerStars.enableWordWrapping = false;
			headerStars.richText = true;
		}
		tallyCargo = QuestUi.Label("TallyCargo", rectTransform, vector, vector, new Vector2(582f, -14f), new Vector2(250f, 22f), 14, QuestUi.HudBeige, TextAnchor.MiddleRight, outline: true);
		tallyContracts = QuestUi.Label("TallyHunting", rectTransform, vector, vector, new Vector2(582f, -36f), new Vector2(250f, 22f), 14, QuestUi.HudBeige, TextAnchor.MiddleRight, outline: true);
		tallyNew = QuestUi.Label("TallyContracts", rectTransform, vector, vector, new Vector2(582f, -58f), new Vector2(250f, 22f), 14, QuestUi.HudBeige, TextAnchor.MiddleRight, outline: true);
		QuestSkin.Braid(rectTransform, new Vector2(0f, -80f), new Vector2(504f, 17f));
		repText = QuestUi.Label("Standing", rectTransform, vector, vector, new Vector2(30f, -100f), new Vector2(180f, 20f), 14, QuestUi.HudBeige, TextAnchor.MiddleLeft, outline: true);
		repPoints = QuestUi.Label("StandingPoints", rectTransform, vector, vector, new Vector2(208f, -100f), new Vector2(80f, 20f), 13, QuestUi.Grey, TextAnchor.MiddleRight, outline: true, bold: false);
		repBar = QuestUi.Box("StandingBar", rectTransform, vector, vector, new Vector2(30f, -123f), new Vector2(258f, 6f), new Color(0f, 0f, 0f, 0.6f));
		repBar.raycastTarget = false;
		Image image3 = QuestUi.Box("StandingFill", rectTransform, vector, vector, new Vector2(31f, -124f), new Vector2(0f, 4f), new Color(0.77f, 0.5f, 0.18f, 1f));
		image3.raycastTarget = false;
		repFill = image3.rectTransform;
		Image image4 = QuestSkin.Inset("ListBox", rectTransform, new Vector2(28f, -138f), new Vector2(262f, 410f));
		listScroll = QuestUi.Scroll("List", image4.transform, Vector2.zero, Vector2.zero, out list, 2f);
		QuestUi.Stretch((RectTransform)listScroll.transform, 3f);
		listScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
		titleText = QuestUi.Label("QuestTitle", rectTransform, vector, vector, new Vector2(310f, -96f), new Vector2(400f, 36f), 27, QuestUi.Title, TextAnchor.MiddleLeft, outline: true);
		OneLine(titleText, 18);
		stateText = QuestUi.Label("QuestState", rectTransform, vector, vector, new Vector2(712f, -95f), new Vector2(120f, 40f), 15, QuestUi.Orange, TextAnchor.MiddleRight, outline: true);
		stateText.resizeTextForBestFit = true;
		stateText.resizeTextMinSize = 10;
		stateText.resizeTextMaxSize = 15;
		storyBox = QuestSkin.Inset("StoryBox", rectTransform, new Vector2(310f, -138f), new Vector2(522f, 232f)).rectTransform;
		descScroll = QuestUi.Scroll("Story", storyBox, Vector2.zero, Vector2.zero, out content, 0f);
		descScroll.scrollSensitivity = 150f;
		RectTransform rectTransform2 = (RectTransform)descScroll.transform;
		QuestUi.Stretch(rectTransform2);
		rectTransform2.offsetMin = new Vector2(14f, 8f);
		rectTransform2.offsetMax = new Vector2(-4f, -8f);
		descText = QuestUi.Label("Text", content, vector, vector, Vector2.zero, Vector2.zero, 18, QuestUi.Body, TextAnchor.UpperLeft, outline: false, bold: false);
		logScroll = QuestUi.Scroll("Quests", storyBox, Vector2.zero, Vector2.zero, out logList, 2f);
		QuestUi.Stretch((RectTransform)logScroll.transform, 3f);
		logScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
		strip = QuestSkin.Inset("Strip", rectTransform, new Vector2(310f, -376f), new Vector2(522f, 54f), 0.42f).rectTransform;
		stepTag = QuestUi.Label("StepTag", strip, vector, vector, new Vector2(12f, -7f), new Vector2(80f, 20f), 13, QuestUi.Orange, TextAnchor.UpperLeft, outline: true);
		stepText = QuestUi.Label("Step", strip, vector, vector, new Vector2(96f, -6f), new Vector2(414f, 20f), 15, QuestUi.Body, TextAnchor.UpperLeft, outline: true);
		Image image5 = QuestUi.Box("Rule", strip, vector, vector, new Vector2(8f, -27f), new Vector2(506f, 1f), new Color(1f, 1f, 1f, 0.12f));
		image5.raycastTarget = false;
		stripRule = image5.rectTransform;
		Text text = QuestUi.Label("NeedTag", strip, vector, vector, new Vector2(12f, -32f), new Vector2(80f, 20f), 13, QuestUi.Orange, TextAnchor.UpperLeft, outline: true);
		text.text = Tr.T("Requires");
		needTag = text.rectTransform;
		needRow = QuestUi.Rect("Needs", strip, vector, vector, new Vector2(96f, -31f), new Vector2(414f, 20f));
		rewardRow = QuestUi.Rect("Rewards", rectTransform, vector, vector, new Vector2(310f, -436f), new Vector2(522f, 66f));
		BuildStory(rectTransform);
		dungeonInfo = QuestSkin.Inset("DungeonInfo", rectTransform, new Vector2(310f, -280f), new Vector2(522f, 212f), 0.42f).rectTransform;
		float rowY = 5f;
		InfoRow(Tr.T("Difficulty"), ref rowY, 46f).gameObject.SetActive(value: false);
		levelButtons = new Button[4];
		levelFaces = new Image[4];
		levelFrames = new GameObject[4];
		levelLabels = new Text[4];
		levelSkulls = new Image[4][];
		for (int i = 0; i < 4; i++)
		{
			LevelButton(i, 5f);
		}
		durationText = InfoRow(Tr.T("Duration"), ref rowY, 26f);
		float num = rowY;
		bossText = InfoRow(Tr.T("Boss"), ref rowY, 26f);
		rewardText = InfoRow(Tr.T("Reward"), ref rowY, 26f);
		monstersText = InfoRow(Tr.T("Monsters"), ref rowY, 26f);
		float num2 = rowY;
		dungeonRepText = InfoRow(Tr.T("Reputation"), ref rowY, 26f);
		dungeonRepText.gameObject.SetActive(value: false);
		TMP_FontAsset tMP_AveriaSansLibre2 = GUIManager.Instance.TMP_AveriaSansLibre;
		if (tMP_AveriaSansLibre2 != null)
		{
			bossText.rectTransform.sizeDelta = new Vector2(324f, bossText.rectTransform.sizeDelta.y);
			bossStars = QuestUi.Tmp(QuestUi.Rect("BossStars", dungeonInfo, vector, vector, new Vector2(426f, 0f - (num + 3f)), new Vector2(84f, 20f)).gameObject, tMP_AveriaSansLibre2);
			bossStars.fontSize = 19f;
			bossStars.alignment = TextAlignmentOptions.MidlineRight;
			bossStars.raycastTarget = false;
			bossStars.enableWordWrapping = false;
			bossStars.richText = true;
		}
		if (tMP_AveriaSansLibre2 != null)
		{
			dungeonRepStars = QuestUi.Tmp(QuestUi.Rect("RepStars", dungeonInfo, vector, vector, new Vector2(96f, 0f - (num2 + 3f)), new Vector2(140f, 20f)).gameObject, tMP_AveriaSansLibre2);
			dungeonRepStars.fontSize = 19f;
			dungeonRepStars.alignment = TextAlignmentOptions.MidlineLeft;
			dungeonRepStars.raycastTarget = false;
			dungeonRepStars.enableWordWrapping = false;
			dungeonRepStars.richText = true;
		}
		else
		{
			dungeonRepText.gameObject.SetActive(value: true);
		}
		statusText = InfoRow(Tr.T("Cooldown"), ref rowY, 26f);
		dungeonInfo.gameObject.SetActive(value: false);
		BuildContracts(rectTransform);
		BuildCargo(rectTransform);
		abortButton = QuestSkin.Button("Abort", rectTransform, new Vector2(310f, 10f), new Vector2(160f, 46f), out abortLabel);
		acceptButton = QuestSkin.Button("Accept", rectTransform, new Vector2(662f, 10f), new Vector2(170f, 46f), out acceptLabel);
		noRoomText = QuestUi.Label("NoRoom", rectTransform, Vector2.zero, Vector2.zero, new Vector2(662f, 58f), new Vector2(170f, 22f), 15, new Color(1f, 0.35f, 0.3f), TextAnchor.LowerCenter, outline: true);
		noRoomText.resizeTextForBestFit = true;
		noRoomText.resizeTextMinSize = 10;
		noRoomText.resizeTextMaxSize = 15;
		noRoomText.gameObject.SetActive(value: false);
		acceptButton.onClick.AddListener(OnAccept);
		abortButton.onClick.AddListener(OnAbort);
	}

	private static Button PageTab(string name, Transform parent, float x, bool dungeons, Sprite icon, out Image face, out GameObject frame, out BookTab book, Action click = null)
	{
		Vector2 anchor = new Vector2(0f, 1f);
		Vector2 vector = new Vector2(0.5f, 0.5f);
		RectTransform rectTransform = QuestUi.Rect(name, parent, anchor, Vector2.zero, new Vector2(x, -80f), new Vector2(66f, 38f));
		book = rectTransform.gameObject.AddComponent<BookTab>();
		book.Height = 38f;
		face = rectTransform.gameObject.AddComponent<Image>();
		face.color = Color.white;
		Button button = rectTransform.gameObject.AddComponent<Button>();
		button.targetGraphic = face;
		ColorBlock colors = button.colors;
		colors.colorMultiplier = 1f;
		colors.fadeDuration = 0.08f;
		button.colors = colors;
		frame = null;
		Image image = QuestUi.Box("Icon", rectTransform, vector, vector, Vector2.zero, new Vector2(40f, 40f), Color.white);
		image.sprite = icon;
		image.preserveAspect = true;
		image.raycastTarget = false;
		if (click != null)
		{
			button.onClick.AddListener(() =>
			{
				click();
			});
		}
		else
		{
			button.onClick.AddListener(() =>
			{
				if (dungeonMode != dungeons)
				{
					dungeonMode = dungeons;
					Refresh();
				}
			});
		}
		return button;
	}

	private static void PageTabLook(Button tab, BookTab book, bool open)
	{
		ColorBlock colors = tab.colors;
		Color disabledColor = (colors.selectedColor = (colors.normalColor = (open ? new Color(1f, 0.7f, 0.3f, 0.78f) : new Color(0f, 0f, 0f, 0.5f))));
		colors.disabledColor = disabledColor;
		colors.highlightedColor = (open ? new Color(1f, 0.78f, 0.42f, 0.88f) : new Color(1f, 1f, 1f, 0.18f));
		colors.pressedColor = new Color(1f, 1f, 1f, 0.3f);
		tab.colors = colors;
		book.Height = (open ? 56f : 38f);
		Image image = tab.transform.Find("Icon")?.GetComponent<Image>();
		if ((bool)image)
		{
			image.color = (open ? Color.white : QuestUi.Grey);
		}
	}

	internal static Sprite QuestTabIcon()
	{
		if ((bool)questTabIcon)
		{
			return questTabIcon;
		}
		questTabIcon = TabIcon("TabQuests") ?? EmbeddedAssets.LoadSprite("ImmersiveTrader.Assets.QuestLogIcon.png", "ImmersiveTraderQuestTab", null, "Quest log icon resource missing; the Quests tab has no icon.");
		return questTabIcon;
	}

	private static Text InfoRow(string tag, ref float rowY, float height)
	{
		Vector2 vector = new Vector2(0f, 1f);
		float num = 0f - rowY;
		rowY += height;
		QuestUi.Label(tag + "Tag", dungeonInfo, vector, vector, new Vector2(12f, num - 7f), new Vector2(80f, 20f), 13, QuestUi.Orange, TextAnchor.UpperLeft, outline: true).text = tag;
		Text text = QuestUi.Label(tag, dungeonInfo, vector, vector, new Vector2(96f, num - 5f), new Vector2(414f, 20f), 16, QuestUi.Body, TextAnchor.UpperLeft, outline: true);
		OneLine(text, 11);
		return text;
	}

	private static void LevelButton(int i, float top)
	{
		Vector2 vector = new Vector2(0f, 1f);
		Vector2 pivot = new Vector2(0.5f, 0.5f);
		RectTransform rectTransform = QuestUi.Rect("Level" + (i + 1), dungeonInfo, vector, vector, new Vector2(92f + (float)i * 108f, 0f - (top + 1f)), new Vector2(104f, 42f));
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.color = Color.white;
		Button button = rectTransform.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		ColorBlock colors = button.colors;
		colors.colorMultiplier = 1f;
		colors.fadeDuration = 0.08f;
		button.colors = colors;
		QuestSkin.Frame(rectTransform);
		Transform transform = rectTransform.Find("Frame");
		int num = i + 1;
		levelSkulls[i] = new Image[num];
		for (int j = 0; j < num; j++)
		{
			Image image2 = QuestUi.Box("Skull", rectTransform, new Vector2(0.5f, 1f), pivot, new Vector2(((float)j - (float)(num - 1) * 0.5f) * 15f, -11f), new Vector2(14f, 14f), Color.white);
			image2.sprite = SkullSprite();
			image2.preserveAspect = true;
			image2.raycastTarget = false;
			levelSkulls[i][j] = image2;
		}
		Text text = QuestUi.Label("Name", rectTransform, new Vector2(0.5f, 0f), pivot, new Vector2(0f, 11f), new Vector2(98f, 18f), 14, DifficultyColors[i], TextAnchor.MiddleCenter, outline: true);
		text.text = Tr.T(DifficultyNames[i]);
		OneLine(text, 10);
		levelButtons[i] = button;
		levelFaces[i] = image;
		levelFrames[i] = (transform ? transform.gameObject : null);
		levelLabels[i] = text;
		int level = num;
		button.onClick.AddListener(() =>
		{
			if (chosenDungeon != null)
			{
				chosenLevel = level;
				Refresh();
			}
		});
	}

	private static void ShowLevels(TraderDungeon d)
	{
		bool flag = TraderDungeonApi.Chooses(d);
		for (int i = 0; i < 4; i++)
		{
			int num = i + 1;
			bool flag2 = flag || num == Mathf.Clamp(d.Difficulty, 1, 4);
			RectTransform rectTransform = (RectTransform)levelButtons[i].transform;
			rectTransform.gameObject.SetActive(flag2);
			if (!flag)
			{
				rectTransform.anchoredPosition = new Vector2(92f, rectTransform.anchoredPosition.y);
			}
			else
			{
				rectTransform.anchoredPosition = new Vector2(92f + (float)i * 108f, rectTransform.anchoredPosition.y);
			}
			if (flag2)
			{
				bool flag3 = TraderDungeonApi.Allowed(d, num);
				bool flag4 = num == chosenLevel;
				Color color = DifficultyColors[i];
				ColorBlock colors = levelButtons[i].colors;
				Color selectedColor = (colors.normalColor = (flag4 ? new Color(color.r, color.g, color.b, 0.3f) : new Color(0f, 0f, 0f, 0.4f)));
				colors.selectedColor = selectedColor;
				colors.disabledColor = new Color(0f, 0f, 0f, 0.25f);
				colors.highlightedColor = (flag4 ? new Color(color.r, color.g, color.b, 0.4f) : new Color(1f, 1f, 1f, 0.14f));
				colors.pressedColor = new Color(1f, 1f, 1f, 0.28f);
				levelButtons[i].colors = colors;
				levelButtons[i].interactable = flag;
				if ((bool)levelFrames[i])
				{
					levelFrames[i].SetActive(flag4);
				}
				float a = (flag3 ? 1f : 0.3f);
				levelLabels[i].color = new Color(color.r, color.g, color.b, a);
				Image[] array = levelSkulls[i];
				for (int j = 0; j < array.Length; j++)
				{
					array[j].color = new Color(color.r, color.g, color.b, a);
				}
			}
		}
	}

	private static Sprite SkullSprite()
	{
		if ((bool)skull)
		{
			return skull;
		}
		Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false)
		{
			name = "IT_DungeonSkull",
			wrapMode = TextureWrapMode.Clamp
		};
		Color32[] array = new Color32[4096];
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				float num = (float)j + 0.5f;
				float num2 = (float)i + 0.5f;
				bool flag = (num - 32f) * (num - 32f) / 625f + (num2 - 38f) * (num2 - 38f) / 484f <= 1f;
				bool flag2 = num >= 19f && num <= 45f && num2 >= 8f && num2 <= 28f;
				bool flag3 = (num - 23f) * (num - 23f) + (num2 - 35f) * (num2 - 35f) <= 56.25f || (num - 41f) * (num - 41f) + (num2 - 35f) * (num2 - 35f) <= 56.25f;
				bool flag4 = num2 >= 20f && num2 <= 27f && Mathf.Abs(num - 32f) <= (27f - num2) * 0.5f + 0.5f;
				bool flag5 = num2 >= 8f && num2 <= 15f && (Mathf.Abs(num - 25.5f) < 1f || Mathf.Abs(num - 32f) < 1f || Mathf.Abs(num - 38.5f) < 1f);
				bool flag6 = (flag | flag2) && !flag3 && !flag4 && !flag5;
				array[i * 64 + j] = (flag6 ? new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue) : new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, 0));
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply();
		skull = Sprite.Create(texture2D, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 100f);
		return skull;
	}

	private static void Across(Text t, float left, float top, float height, float right = 6f)
	{
		RectTransform rectTransform = t.rectTransform;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(1f, 1f);
		rectTransform.pivot = new Vector2(0f, 1f);
		rectTransform.offsetMin = new Vector2(left, 0f - (top + height));
		rectTransform.offsetMax = new Vector2(0f - right, 0f - top);
	}

	private static void OneLine(Text t, int min)
	{
		t.resizeTextForBestFit = true;
		t.resizeTextMaxSize = t.fontSize;
		t.resizeTextMinSize = min;
	}

	private static void OnAccept()
	{
		if (cargoMode)
		{
			CargoBuy();
		}
		else if (contractMode)
		{
			ContractTake();
		}
		else if (!logMode && dungeonMode)
		{
			StartDungeon();
		}
		else if (logMode)
		{
			Close();
		}
		else if (selected != null)
		{
			QuestState state = QuestProgress.GetState(selected);
			bool flag = false;
			switch (state)
			{
			case QuestState.Available:
				flag = (QuestObjectives.CanShortcut(selected) ? QuestObjectives.Shortcut(selected) : QuestProgress.Accept(selected, Anchor ? Anchor.position : Player.m_localPlayer.transform.position));
				break;
			case QuestState.Active:
				flag = QuestObjectives.TurnIn(selected);
				break;
			}
			if (flag)
			{
				Refresh();
			}
		}
	}

	internal static void ShowNoRoom()
	{
		if ((bool)root && root.activeSelf)
		{
			noRoomSaid = true;
			nextRoom = 0f;
		}
	}

	private static void NoRoomTick()
	{
		if ((bool)noRoomText && !(Time.unscaledTime < nextRoom))
		{
			nextRoom = Time.unscaledTime + 0.25f;
			bool flag = IsOpen && !logMode && !dungeonMode && !contractMode && !cargoMode && (noRoomSaid || (roomQuest != null && QuestObjectives.NoRoom(roomQuest)));
			if (flag)
			{
				noRoomText.text = Tr.T("Make room in inventory");
			}
			if (noRoomText.gameObject.activeSelf != flag)
			{
				noRoomText.gameObject.SetActive(flag);
			}
		}
	}

	private static void OnAbort()
	{
		if (cargoMode)
		{
			CargoCancel();
		}
		else if (contractMode)
		{
			ContractCancel();
		}
		else if (selected != null && QuestProgress.GetState(selected) == QuestState.Active)
		{
			QuestProgress.Abort(selected);
			Refresh();
		}
	}

	private static void Refresh()
	{
		QuestRendering.Active = IsOpen ? root.transform : null;
		RefreshPage();
		ShowTracking();
	}

	private static void RefreshPage()
	{
		roomQuest = null;
		noRoomSaid = false;
		nextRoom = 0f;
		if (cargoMode)
		{
			SaveCargoScroll();
		}
		else if (!contractMode)
		{
			HideContracts();
		}
		else
		{
			SaveScroll();
		}
		HideStory();
		HideSteps();
		windowTitle.text = (logMode ? Tr.T("Quest Log") : Tr.T("Quests"));
		if (logMode)
		{
			traderName = NameOf(traderId);
		}
		listScroll.scrollSensitivity = (logMode ? 150f : 30f);
		logScroll.scrollSensitivity = 150f;
		header.text = traderName;
		rewardRow.anchoredPosition = new Vector2(310f, -436f);
		for (int num = QuestWindow.list.childCount - 1; num >= 0; num--)
		{
			Transform child = QuestWindow.list.GetChild(num);
			child.SetParent(null, worldPositionStays: false);
			UnityEngine.Object.Destroy(child.gameObject);
		}
		if (cargoMode)
		{
			RefreshCargo();
			return;
		}
		if (contractMode)
		{
			RefreshContracts();
			return;
		}
		bool flag = !logMode;
		bool flag2 = flag && dungeonMode;
		windowTitle.gameObject.SetActive(!flag);
		pageQuests.gameObject.SetActive(flag);
		pageDungeons.gameObject.SetActive(flag);
		pageLine.SetActive(flag);
		pageBar.SetActive(flag);
		PageTabLook(pageQuests, pageQuestsBook, !flag2);
		PageTabLook(pageDungeons, pageDungeonsBook, flag2);
		pageLabel.text = Tr.T(flag2 ? "Dungeons" : "Quests");
		RectTransform rectTransform = (RectTransform)pageBar.transform;
		rectTransform.anchoredPosition = new Vector2(flag2 ? 106f : 34f, rectTransform.anchoredPosition.y);
		ExtraTabs(show: false, -1);
		AdjustBar(flag);
		PlaceHead(flag);
		strip.gameObject.SetActive(!flag2);
		rewardRow.gameObject.SetActive(!flag2);
		dungeonInfo.gameObject.SetActive(flag2);
		abortButton.gameObject.SetActive(!flag2);
		if (flag2)
		{
			RefreshDungeons();
			return;
		}
		descScroll.gameObject.SetActive(!logMode);
		logScroll.gameObject.SetActive(logMode);
		if (logMode)
		{
			for (int num2 = logList.childCount - 1; num2 >= 0; num2--)
			{
				Transform child2 = logList.GetChild(num2);
				child2.SetParent(null, worldPositionStays: false);
				UnityEngine.Object.Destroy(child2.gameObject);
			}
			foreach (string item in Traders())
			{
				AddTraderRow(item);
			}
			Standing standing = StandingOf(traderId);
			List<QuestDef> list = QuestCatalog.ForTrader(traderId).ToList();
			if (standing == Standing.NotFound)
			{
				AddNote(Tr.F("You have not found {0} yet.", traderName));
			}
			else if (list.Count == 0)
			{
				AddNote(Tr.F("{0} has no quests to give.", traderName));
			}
			else
			{
				if (selected == null || !list.Contains(selected) || (QuestProgress.GetState(selected) != QuestState.Available && QuestProgress.GetState(selected) != QuestState.Done))
				{
					selected = list.FirstOrDefault((QuestDef q) => QuestProgress.GetState(q) == QuestState.Active);
				}
				foreach (QuestDef item2 in list)
				{
					switch (QuestProgress.GetState(item2))
					{
					case QuestState.Done:
						AddRow(item2, locked: false, 0f, logList);
						break;
					case QuestState.Available:
					case QuestState.Active:
						AddRow(item2, locked: false, 0f, logList);
						break;
					default:
						AddHiddenRow();
						break;
					}
				}
			}
			ShowStanding();
			ShowLog(standing, list);
			LayoutRebuilder.ForceRebuildLayoutImmediate(QuestWindow.list);
			bool flag3 = QuestWindow.list.rect.height > ((RectTransform)listScroll.transform).rect.height + 0.5f;
			listScroll.viewport.offsetMax = new Vector2(flag3 ? (-9f) : 0f, 0f);
			LayoutRebuilder.ForceRebuildLayoutImmediate(logList);
			bool flag4 = logList.rect.height > ((RectTransform)logScroll.transform).rect.height + 0.5f;
			logScroll.viewport.offsetMax = new Vector2(flag4 ? (-9f) : 0f, 0f);
			LayoutRebuilder.ForceRebuildLayoutImmediate(QuestWindow.list);
			LayoutRebuilder.ForceRebuildLayoutImmediate(logList);
			return;
		}
		List<QuestDef> list2 = (from q in QuestCatalog.ForTrader(traderId)
			where QuestProgress.GetState(q) != QuestState.Locked
			select q).ToList();
		List<QuestDef> list3 = QuestCatalog.ForTrader(traderId).Where(QuestProgress.IsReputationLocked).ToList();
		List<QuestDef> list4 = list2.Concat(list3).ToList();
		if (selected == null || !list4.Contains(selected))
		{
			selected = list2.FirstOrDefault((QuestDef q) => QuestProgress.GetState(q) != QuestState.Done) ?? list4.FirstOrDefault();
		}
		foreach (QuestDef item3 in list2)
		{
			AddRow(item3);
		}
		foreach (QuestDef item4 in list3)
		{
			AddRow(item4, locked: true);
		}
		bool empty = list4.Count == 0;
		ShowStanding();
		ShowDetails(empty);
		LayoutRebuilder.ForceRebuildLayoutImmediate(QuestWindow.list);
		bool flag5 = QuestWindow.list.rect.height > ((RectTransform)listScroll.transform).rect.height + 0.5f;
		listScroll.viewport.offsetMax = new Vector2(flag5 ? (-9f) : 0f, 0f);
		LayoutRebuilder.ForceRebuildLayoutImmediate(QuestWindow.list);
		LayoutRebuilder.ForceRebuildLayoutImmediate(content);
		descScroll.verticalNormalizedPosition = 1f;
	}

	private static void RefreshDungeons()
	{
		Player localPlayer = Player.m_localPlayer;
		List<TraderDungeon> list = TraderDungeonApi.ForTrader(traderId).ToList();
		if (chosenDungeon == null || !list.Contains(chosenDungeon))
		{
			chosenDungeon = list.FirstOrDefault();
		}
		foreach (TraderDungeon item in list)
		{
			AddDungeonRow(item, localPlayer);
		}
		ShowStanding();
		descScroll.gameObject.SetActive(value: true);
		logScroll.gameObject.SetActive(value: false);
		storyBox.sizeDelta = new Vector2(522f, 134f);
		TraderDungeon traderDungeon = chosenDungeon;
		if (traderDungeon == null)
		{
			titleText.text = "";
			stateText.text = "";
			descText.text = Tr.F("{0} has no dungeons for you yet.", traderName);
			dungeonInfo.gameObject.SetActive(value: false);
			SetButton(acceptButton, acceptLabel, Tr.T("Start"), enabled: false);
		}
		else
		{
			int num = TraderDungeonApi.DaysLeft(localPlayer, traderDungeon);
			bool flag = TraderDungeonApi.Locked(traderDungeon);
			if (levelFor != traderDungeon)
			{
				levelFor = traderDungeon;
				chosenLevel = ((!flag) ? TraderDungeonApi.Highest(traderDungeon) : (TraderDungeonApi.Chooses(traderDungeon) ? 1 : Mathf.Clamp(traderDungeon.Difficulty, 1, 4)));
			}
			int num2 = Mathf.Clamp(chosenLevel, 1, 4);
			bool flag2 = TraderDungeonApi.Allowed(traderDungeon, num2);
			bool flag3 = (num == 0) & flag2;
			int value = TraderDungeonApi.NeededReputation(traderDungeon, num2);
			titleText.text = Tr.T(traderDungeon.Name);
			stateText.text = "";
			dungeonRepText.text = value + " / 5";
			dungeonRepText.color = (flag2 ? QuestUi.Body : Amber);
			value = Mathf.Clamp(value, 0, 5);
			if (dungeonRepStars != null)
			{
				dungeonRepStars.text = "<color=#" + QuestUi.Hex(flag2 ? QuestUi.Title : Amber) + ">" + new string('★', value) + "</color><color=#6E6A62>" + new string('☆', 5 - value) + "</color>";
			}
			descText.text = Tr.T(traderDungeon.Description);
			durationText.text = traderDungeon.DurationMinutes + " min";
			ShowLevels(traderDungeon);
			bossText.text = (string.IsNullOrEmpty(traderDungeon.Boss) ? "-" : Tr.T(traderDungeon.Boss));
			if (bossStars != null)
			{
				int num3 = ((!string.IsNullOrEmpty(traderDungeon.Boss)) ? Difficulty.BossStars(num2) : 0);
				bossStars.text = ((num3 > 0) ? ("<color=#" + QuestUi.Hex(QuestUi.Title) + ">" + new string('★', num3) + "</color>") : "");
			}
			string text = TraderDungeonApi.RewardAt(traderDungeon, num2);
			rewardText.text = (string.IsNullOrEmpty(text) ? "-" : Tr.T(text));
			monstersText.text = Tr.T(MonstersAt[num2 - 1]);
			Text text2 = statusText;
			string text3;
			if (flag2)
			{
				text3 = ((num > 0) ? (num + ((num == 1) ? Tr.T(" day left") : Tr.T(" days left"))) : Tr.T("Ready"));
			}
			else
			{
				text3 = Tr.T("Locked");
			}
			text2.text = text3;
			Text text4 = statusText;
			Color color;
			if (flag2)
			{
				color = ((num > 0) ? QuestUi.Orange : QuestUi.Green);
			}
			else
			{
				color = Amber;
			}
			text4.color = color;
			SetButton(acceptButton, acceptLabel, (num > 0) ? DaysWord(num) : Tr.T("Start"), flag3 && (traderDungeon.StartAt != null || traderDungeon.Start != null));
		}
		LayoutRebuilder.ForceRebuildLayoutImmediate(QuestWindow.list);
		bool flag4 = QuestWindow.list.rect.height > ((RectTransform)listScroll.transform).rect.height + 0.5f;
		listScroll.viewport.offsetMax = new Vector2(flag4 ? (-9f) : 0f, 0f);
		LayoutRebuilder.ForceRebuildLayoutImmediate(QuestWindow.list);
		LayoutRebuilder.ForceRebuildLayoutImmediate(content);
		descScroll.verticalNormalizedPosition = 1f;
	}

	private static void AddDungeonRow(TraderDungeon d, Player player)
	{
		int num = TraderDungeonApi.DaysLeft(player, d);
		bool flag = TraderDungeonApi.Locked(d);
		bool flag2 = num == 0 && !flag;
		bool flag3 = d == chosenDungeon;
		Vector2 vector = new Vector2(0f, 1f);
		RectTransform rectTransform = QuestUi.Rect("Dungeon", list, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 56f));
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.color = Color.white;
		Button button = rectTransform.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		ColorBlock colors = button.colors;
		Color color = (colors.selectedColor = (colors.normalColor = (flag3 ? new Color(QuestUi.Orange.r, QuestUi.Orange.g, QuestUi.Orange.b, 0.47f) : new Color(1f, 1f, 1f, 0f))));
		colors.highlightedColor = (flag3 ? new Color(QuestUi.Orange.r, QuestUi.Orange.g, QuestUi.Orange.b, 0.66f) : new Color(1f, 1f, 1f, 0.12f));
		colors.pressedColor = new Color(1f, 1f, 1f, 0.28f);
		colors.colorMultiplier = 1f;
		colors.fadeDuration = 0.08f;
		colors.disabledColor = color;
		button.colors = colors;
		QuestUi.NoFade(image, color);
		LayoutElement layoutElement = rectTransform.gameObject.AddComponent<LayoutElement>();
		layoutElement.preferredHeight = 56f;
		layoutElement.minHeight = 56f;
		if (flag3)
		{
			QuestSkin.Frame(rectTransform);
		}
		QuestSkin.Mark(rectTransform, new Vector2(10f, -10f), 18f, flag2, dot: false, flag2 ? 0.85f : 0.4f);
		Text text = QuestUi.Label("Text", rectTransform, vector, vector, Vector2.zero, Vector2.zero, 17, flag2 ? QuestUi.Body : QuestUi.Grey, TextAnchor.MiddleLeft, outline: true);
		text.text = Tr.T(d.Name);
		Across(text, 36f, 6f, 24f);
		OneLine(text, 12);
		Vector2 zero = Vector2.zero;
		Vector2 zero2 = Vector2.zero;
		Color color4;
		if (flag)
		{
			color4 = Amber;
		}
		else
		{
			color4 = (flag2 ? new Color(0.59f, 0.78f, 0.59f) : QuestUi.Grey);
		}
		Text text2 = QuestUi.Label("Sub", rectTransform, vector, vector, zero, zero2, 13, color4, TextAnchor.MiddleLeft, outline: true, bold: false);
		string text3;
		if (flag)
		{
			text3 = Tr.F("Requires reputation {0}", TraderDungeonApi.NeededReputation(d, 1));
		}
		else
		{
			text3 = (flag2 ? Tr.T("Ready") : Tr.F("Cooldown: {0}{1}", num, (num == 1) ? Tr.T(" day") : Tr.T(" days")));
		}
		text2.text = text3;
		Across(text2, 36f, 31f, 18f);
		OneLine(text2, 11);
		TraderDungeon captured = d;
		button.onClick.AddListener(() =>
		{
			chosenDungeon = captured;
			Refresh();
		});
	}

	private static void StartDungeon()
	{
		TraderDungeon traderDungeon = chosenDungeon;
		Player localPlayer = Player.m_localPlayer;
		int level = chosenLevel;
		if (traderDungeon != null && (bool)localPlayer && TraderDungeonApi.DaysLeft(localPlayer, traderDungeon) <= 0 && TraderDungeonApi.Allowed(traderDungeon, level))
		{
			Transform anchor = Anchor;
			Close();
			if (!TraderDungeonApi.TryStart(localPlayer, traderDungeon, anchor, level))
			{
				localPlayer.Message(MessageHud.MessageType.Center, Tr.F("The way into {0} will not open.", Tr.T(traderDungeon.Name)));
			}
		}
	}

	private static void AddTraderRow(string id)
	{
		bool flag = id == traderId;
		Player localPlayer = Player.m_localPlayer;
		Standing standing = StandingOf(id);
		bool flag2 = standing == Standing.Known;
		RectTransform rectTransform = QuestUi.Rect("Trader", list, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 48f));
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.color = Color.white;
		Button button = rectTransform.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		ColorBlock colors = button.colors;
		Color colour = (colors.selectedColor = (colors.normalColor = (flag ? new Color(QuestUi.Orange.r, QuestUi.Orange.g, QuestUi.Orange.b, 0.47f) : new Color(1f, 1f, 1f, 0.05f))));
		colors.highlightedColor = (flag ? new Color(QuestUi.Orange.r, QuestUi.Orange.g, QuestUi.Orange.b, 0.66f) : new Color(1f, 1f, 1f, 0.14f));
		colors.pressedColor = new Color(1f, 1f, 1f, 0.28f);
		colors.colorMultiplier = 1f;
		colors.fadeDuration = 0.08f;
		button.colors = colors;
		QuestUi.NoFade(image, colour);
		LayoutElement layoutElement = rectTransform.gameObject.AddComponent<LayoutElement>();
		layoutElement.preferredHeight = 48f;
		layoutElement.minHeight = 48f;
		if (flag)
		{
			QuestSkin.Frame(rectTransform);
		}
		Vector2 zero = Vector2.zero;
		Vector2 zero2 = Vector2.zero;
		Vector2 zero3 = Vector2.zero;
		Vector2 zero4 = Vector2.zero;
		Color color3;
		if (flag2)
		{
			color3 = (flag ? QuestUi.Title : QuestUi.Body);
		}
		else
		{
			color3 = QuestUi.Grey;
		}
		Text text = QuestUi.Label("Name", rectTransform, zero, zero2, zero3, zero4, 17, color3, TextAnchor.MiddleLeft, outline: true);
		text.text = NameOf(id);
		Across(text, 10f, 4f, 24f, 104f);
		OneLine(text, 12);
		if (flag2)
		{
			QuestSkin.Stars(rectTransform, TraderReputation.GetLevel(localPlayer, id));
		}
		else
		{
			QuestSkin.StateIcon(rectTransform, (standing == Standing.Locked) ? "TraderLockedIcon" : "TraderNotFoundIcon", (standing == Standing.Locked) ? "(locked)" : Tr.T("NOT FOUND"));
		}
		Text text2 = QuestUi.Label("Sub", rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, 12, flag ? new Color(1f, 0.89f, 0.71f) : QuestUi.Grey, TextAnchor.MiddleLeft, outline: true, bold: false);
		int num = QuestCatalog.ForTrader(id).Count();
		int num2 = TraderTally.Get(localPlayer, "cargo", id);
		string text3;
		if (standing == Standing.NotFound)
		{
			text3 = "";
		}
		else
		{
			text3 = ((id == "legendary_mieteg") ? Tr.F("Deliveries {0}", num2) : (((num > 0) ? Tr.F("Quests {0}/{1}     ", Count(id, QuestState.Done), num) : "") + Tr.F("Contracts {0}     Cargo {1}", TraderTally.Get(localPlayer, "contract", id), num2)));
		}
		text2.text = text3;
		Across(text2, 10f, 28f, 16f);
		OneLine(text2, 10);
		button.onClick.AddListener(() =>
		{
			traderId = id;
			selected = null;
			Refresh();
		});
	}

	private static void AddHiddenRow()
	{
		RectTransform rectTransform = QuestUi.Rect("Hidden", logList, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 34f));
		LayoutElement layoutElement = rectTransform.gameObject.AddComponent<LayoutElement>();
		layoutElement.preferredHeight = 34f;
		layoutElement.minHeight = 34f;
		QuestSkin.Mark(rectTransform, new Vector2(12f, -10f), 14f, done: false, dot: false, 0.4f);
		Text text = QuestUi.Label("Text", rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, 15, QuestUi.Grey, TextAnchor.MiddleLeft, outline: true, bold: false);
		text.text = Tr.T("Locked...");
		Across(text, 36f, 6f, 22f);
	}

	private static void AddNote(string text)
	{
		RectTransform rectTransform = QuestUi.Rect("Note", logList, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 40f));
		LayoutElement layoutElement = rectTransform.gameObject.AddComponent<LayoutElement>();
		layoutElement.preferredHeight = 40f;
		layoutElement.minHeight = 40f;
		Text text2 = QuestUi.Label("Text", rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, 16, QuestUi.Grey, TextAnchor.MiddleLeft, outline: true, bold: false);
		text2.text = text;
		Across(text2, 12f, 8f, 24f);
	}

	private static void ShowLog(Standing standing, List<QuestDef> all)
	{
		foreach (Transform item in rewardRow)
		{
			UnityEngine.Object.Destroy(item.gameObject);
		}
		header.text = (Player.m_localPlayer ? Player.m_localPlayer.GetPlayerName() : "");
		titleText.text = traderName;
		int num = Enumerable.Count(all, (QuestDef q) => QuestProgress.GetState(q) == QuestState.Done);
		stateText.text = standing switch
		{
			Standing.Locked => Tr.T("Locked"),
			Standing.NotFound => Tr.T("Not found"),
			_ => (all.Count > 0) ? Tr.F("{0} / {1} quests done", num, all.Count) : "",
		};
		stateText.color = ((standing == Standing.Known) ? QuestUi.HudBeige : QuestUi.Grey);
		QuestDef questDef = selected;
		bool flag = questDef != null && QuestProgress.GetState(questDef) == QuestState.Available;
		if (questDef == null)
		{
			ShowStrip(Tr.T("Active"), Tr.T("None"), null);
		}
		else if (flag)
		{
			int count = questDef.Objectives.Count;
			ShowStrip(Tr.T("First step"), (count > 0) ? (questDef.Objectives[0].Text + ((count > 1) ? Tr.F("  <color=#{0}>({1} steps)</color>", QuestUi.Hex(QuestUi.HudGrey), count) : "")) : "", Needs(questDef));
			AddRewards(questDef);
		}
		else if (QuestProgress.GetState(questDef) == QuestState.Done)
		{
			ShowStrip(Tr.T("Completed"), questDef.Title, null);
			AddRewards(questDef);
		}
		else
		{
			int num2 = Mathf.Min(QuestProgress.Step(questDef), questDef.Objectives.Count - 1);
			ShowStrip(Tr.T("Active"), questDef.Title, null, Tr.F("Step {0} / {1}", num2 + 1, questDef.Objectives.Count), QuestHud.Line(questDef, num2, Player.m_localPlayer.transform.position));
			AddRewards(questDef);
		}
		ShowStory(questDef);
		bool enabled = questDef != null && QuestProgress.GetState(questDef) == QuestState.Active;
		SetButton(abortButton, abortLabel, Tr.T("Abort"), enabled);
		SetButton(acceptButton, acceptLabel, Tr.T("Close"), enabled: true);
	}

	private static void PlaceHead(bool trader)
	{
		Vector2 vector = new Vector2(0.5f, 1f);
		RectTransform rectTransform = header.rectTransform;
		if (trader)
		{
			Player localPlayer = Player.m_localPlayer;
			int num = (((bool)localPlayer && !string.IsNullOrEmpty(traderId)) ? Mathf.Clamp(TraderReputation.GetLevel(localPlayer, traderId), 0, 5) : 0);
			header.font = Tr.Chinese ? QuestUi.PickFont(true) : GUIManager.Instance.NorseBold;
			header.fontSize = 30;
			header.color = QuestUi.Title;
			float num2 = header.preferredWidth + 8f;
			float num3 = 0f;
			if (headerStars != null)
			{
				headerStars.text = "<color=#" + QuestUi.Hex(QuestUi.Title) + ">" + new string('★', num) + "</color><color=#6E6A62>" + new string('☆', 5 - num) + "</color>";
				headerStars.ForceMeshUpdate();
				num3 = headerStars.preferredWidth + 4f;
			}
			float num4 = ((num3 > 0f) ? 12f : 0f);
			float num5 = (0f - (num2 + num4 + num3)) / 2f;
			Vector2 anchorMin = (rectTransform.anchorMax = vector);
			rectTransform.anchorMin = anchorMin;
			rectTransform.pivot = new Vector2(0f, 1f);
			rectTransform.anchoredPosition = new Vector2(num5, -8f);
			rectTransform.sizeDelta = new Vector2(num2, 40f);
			if (headerStars != null)
			{
				RectTransform rectTransform2 = headerStars.rectTransform;
				anchorMin = (rectTransform2.anchorMax = vector);
				rectTransform2.anchorMin = anchorMin;
				rectTransform2.pivot = new Vector2(0f, 1f);
				rectTransform2.anchoredPosition = new Vector2(num5 + num2 + num4, -13f);
				rectTransform2.sizeDelta = new Vector2(num3, 28f);
				headerStars.gameObject.SetActive(value: true);
			}
			float num6 = 301f;
			((RectTransform)repText.transform).anchoredPosition = new Vector2(num6, -50f);
			((RectTransform)repPoints.transform).anchoredPosition = new Vector2(num6 + 178f, -50f);
			repBar.rectTransform.anchoredPosition = new Vector2(num6, -73f);
			repFill.anchoredPosition = new Vector2(num6 + 1f, -74f);
		}
		else
		{
			header.font = headerFont;
			header.fontSize = 19;
			header.color = QuestUi.Body;
			Vector2 anchorMin = (rectTransform.anchorMax = vector);
			rectTransform.anchorMin = anchorMin;
			rectTransform.pivot = vector;
			rectTransform.anchoredPosition = new Vector2(0f, -58f);
			rectTransform.sizeDelta = new Vector2(500f, 26f);
			if (headerStars != null)
			{
				headerStars.gameObject.SetActive(value: false);
			}
			((RectTransform)repText.transform).anchoredPosition = new Vector2(30f, -100f);
			((RectTransform)repPoints.transform).anchoredPosition = new Vector2(208f, -100f);
			repBar.rectTransform.anchoredPosition = new Vector2(30f, -123f);
			repFill.anchoredPosition = new Vector2(31f, -124f);
		}
		ShowTally();
	}

	private static void ShowTally()
	{
		Player localPlayer = Player.m_localPlayer;
		bool flag = !logMode && (bool)localPlayer && !string.IsNullOrEmpty(traderId);
		bool flag2 = contractMode && boardMode;
		tallyContracts.gameObject.SetActive(flag && !cargoMode);
		tallyCargo.gameObject.SetActive(flag && !flag2);
		tallyNew.gameObject.SetActive(flag && !cargoMode);
		if (flag)
		{
			float x = 582f;
			((RectTransform)tallyCargo.transform).anchoredPosition = new Vector2(x, -14f);
			((RectTransform)tallyContracts.transform).anchoredPosition = new Vector2(x, flag2 ? (-14f) : (-36f));
			((RectTransform)tallyNew.transform).anchoredPosition = new Vector2(x, flag2 ? (-36f) : (-58f));
			int n = TraderTally.Get(localPlayer, "cargo", traderId);
			if (traderId == "legendary_mieteg")
			{
				tallyContracts.gameObject.SetActive(value: false);
				tallyNew.gameObject.SetActive(value: false);
				tallyCargo.text = Tr.T("Deliveries done") + Val(n);
			}
			else
			{
				tallyCargo.text = Tr.T("Cargo delivered") + Val(n);
				tallyContracts.text = Tr.T("Hunting tasks done") + Val(TraderTally.Get(localPlayer, "contract", traderId));
				tallyNew.text = Tr.T("Contracts done") + Val(TraderTally.Get(localPlayer, "newcontract", traderId));
			}
		}
		static string Val(int num)
		{
			return "  <size=13><color=#" + QuestUi.Hex(QuestUi.Grey) + ">" + num + "</color></size>";
		}
	}

	private static void ShowStanding()
	{
		nextStanding = Time.unscaledTime + 2f;
		Player localPlayer = Player.m_localPlayer;
		if ((bool)localPlayer && !string.IsNullOrEmpty(traderId))
		{
			int num = TraderReputation.Get(localPlayer, traderId);
			int num2 = TraderReputation.LevelOf(num);
			int num3 = TraderReputation.NextLevelAt(num);
			repText.text = Tr.F("Reputation {0}  -  {1}", num2, TraderReputation.NameOf(num2));
			repPoints.text = num + " / " + num3;
			repFill.sizeDelta = new Vector2(256f * Mathf.Clamp01((float)num / (float)num3), 4f);
			ShowTally();
		}
	}

	private static void AddRow(QuestDef q, bool locked = false, float indent = 0f, RectTransform into = null, bool click = true)
	{
		QuestState state = QuestProgress.GetState(q);
		bool flag = state == QuestState.Done;
		bool flag2 = state == QuestState.Active;
		bool flag3 = click && q == selected;
		Vector2 vector = new Vector2(0f, 1f);
		RectTransform rectTransform = QuestUi.Rect("Row", into ? into : list, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 56f));
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.color = Color.white;
		Button button = rectTransform.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		button.interactable = click;
		ColorBlock colors = button.colors;
		Color color = (colors.selectedColor = (colors.normalColor = (flag3 ? new Color(QuestUi.Orange.r, QuestUi.Orange.g, QuestUi.Orange.b, 0.47f) : new Color(1f, 1f, 1f, 0f))));
		colors.highlightedColor = (flag3 ? new Color(QuestUi.Orange.r, QuestUi.Orange.g, QuestUi.Orange.b, 0.66f) : new Color(1f, 1f, 1f, 0.12f));
		colors.pressedColor = new Color(1f, 1f, 1f, 0.28f);
		colors.colorMultiplier = 1f;
		colors.fadeDuration = 0.08f;
		colors.disabledColor = color;
		button.colors = colors;
		QuestUi.NoFade(image, color);
		LayoutElement layoutElement = rectTransform.gameObject.AddComponent<LayoutElement>();
		layoutElement.preferredHeight = 56f;
		layoutElement.minHeight = 56f;
		if (flag3)
		{
			QuestSkin.Frame(rectTransform);
		}
		QuestSkin.Mark(rectTransform, new Vector2(10f + indent, -10f), 18f, flag, flag2, locked ? 0.4f : 0.85f);
		Vector2 zero = Vector2.zero;
		Vector2 zero2 = Vector2.zero;
		Color color4;
		if (flag)
		{
			color4 = QuestUi.Green;
		}
		else
		{
			color4 = (locked ? QuestUi.Grey : QuestUi.Body);
		}
		Text text = QuestUi.Label("Text", rectTransform, vector, vector, zero, zero2, 17, color4, TextAnchor.MiddleLeft, outline: true);
		text.text = q.Title;
		Across(text, 36f + indent, 6f, 24f);
		OneLine(text, 12);
		Vector2 zero3 = Vector2.zero;
		Vector2 zero4 = Vector2.zero;
		Color color5;
		if (flag)
		{
			color5 = new Color(0.59f, 0.78f, 0.59f);
		}
		else
		{
			color5 = (flag3 ? new Color(1f, 0.89f, 0.71f) : QuestUi.Grey);
		}
		Text text2 = QuestUi.Label("Sub", rectTransform, vector, vector, zero3, zero4, 13, color5, TextAnchor.MiddleLeft, outline: true, bold: false);
		string text3;
		if (locked)
		{
			text3 = Tr.F("Requires reputation level {0}", QuestProgress.NeededReputation(q));
		}
		else if (flag)
		{
			text3 = Tr.T("Completed");
		}
		else
		{
			text3 = (flag2 ? Tr.F("In progress  -  step {0} of {1}", Mathf.Min(QuestProgress.Step(q) + 1, q.Objectives.Count), q.Objectives.Count) : Tr.T("Available"));
		}
		text2.text = text3;
		Across(text2, 36f + indent, 31f, 18f);
		OneLine(text2, 11);
		if (click)
		{
			QuestDef captured = q;
			button.onClick.AddListener(() =>
			{
				selected = captured;
				Refresh();
			});
		}
	}

	private static void ShowDetails(bool empty)
	{
		foreach (Transform item in rewardRow)
		{
			UnityEngine.Object.Destroy(item.gameObject);
		}
		if (empty || selected == null)
		{
			titleText.text = "";
			stateText.text = "";
			Text text = descText;
			string text2;
			if (logMode)
			{
				text2 = Tr.F("Nothing from {0} in the log yet.\n\nA quest is written down here once you take it from the trader.", traderName);
			}
			else
			{
				text2 = ((!QuestProgress.TraderOpen(traderId)) ? Tr.F("{0} has nothing for you yet.\n\nCome back once the boss before this land is defeated.", traderName) : Tr.T("No quests right now."));
			}
			text.text = text2;
			ShowStrip("", "", null);
			SetButton(acceptButton, acceptLabel, logMode ? Tr.T("Close") : Tr.T("Accept"), logMode);
			SetButton(abortButton, abortLabel, Tr.T("Abort"), enabled: false);
			return;
		}
		QuestDef questDef = selected;
		QuestState state = QuestProgress.GetState(questDef);
		titleText.text = questDef.Title;
		if (state == QuestState.Locked)
		{
			stateText.text = Tr.T("Locked");
			stateText.color = QuestUi.Grey;
			descText.text = (string.IsNullOrEmpty(questDef.LockedText) ? Tr.T("I cannot trust you with this yet.") : questDef.LockedText);
			ShowStrip(Tr.T("Locked"), Tr.F("Come back when {0} trusts you more.", traderName), new List<Need>
			{
				new Need
				{
					Text = Tr.F("Reputation level {0} with {1}", QuestProgress.NeededReputation(questDef), traderName),
					Met = false
				}
			});
			SetButton(acceptButton, acceptLabel, Tr.T("Accept"), enabled: false);
			SetButton(abortButton, abortLabel, Tr.T("Abort"), enabled: false);
			return;
		}
		roomQuest = questDef;
		stateText.text = state switch
		{
			QuestState.Active => Tr.T("In progress"),
			QuestState.Done => Tr.T("Completed"),
			_ => Tr.T("Available"),
		};
		stateText.color = state switch
		{
			QuestState.Active => QuestUi.Orange,
			QuestState.Done => QuestUi.Green,
			_ => QuestUi.HudBeige,
		};
		StringBuilder stringBuilder = new StringBuilder((state == QuestState.Done && QuestProgress.Var(questDef, "shortcut") != null && questDef.IntroVariant != null) ? questDef.IntroVariant : questDef.Description);
		string value = null;
		string value2 = null;
		if (QuestObjectives.CarriedMissing(questDef))
		{
			string text3 = ((QuestProgress.Step(questDef) >= questDef.Objectives.Count - 1 && !string.IsNullOrEmpty(questDef.LostEndText)) ? questDef.LostEndText : questDef.LostText);
			value = (string.IsNullOrEmpty(text3) ? "" : (text3 + "\n\n")) + Tr.T("What was given to you for this quest is gone, and it is not given back. If you died, take it from your body. If you lost it, abort the quest in this window and accept it again for a new one.");
			value2 = Tr.T("In progress");
		}
		else if (state == QuestState.Active && !string.IsNullOrEmpty(questDef.ProgressText))
		{
			value = questDef.ProgressText;
			value2 = Tr.T("In progress");
		}
		else if (state == QuestState.Done)
		{
			string text4 = QuestProgress.Var(questDef, "outcome");
			value = ((text4 != null && questDef.CompleteVariants.TryGetValue(text4, out string value3)) ? Tr.T(value3) : questDef.CompleteText);
			value2 = Tr.T("Completed");
		}
		if (!string.IsNullOrEmpty(value))
		{
			stringBuilder.Append("\n\n<color=#").Append(QuestUi.Hex(QuestUi.Orange)).Append("><b>")
				.Append(value2)
				.Append("</b></color>\n")
				.Append(value);
		}
		descText.text = stringBuilder.ToString().TrimEnd();
		int count = questDef.Objectives.Count;
		string tag;
		string now;
		if (state == QuestState.Done)
		{
			tag = "Done";
			now = ((count == 1) ? Tr.T("The task is finished.") : Tr.F("All {0} steps are finished.", count));
		}
		else if (state == QuestState.Active && count > 0)
		{
			int num = Mathf.Min(QuestProgress.Step(questDef), count - 1);
			tag = Tr.F("Step {0} / {1}", num + 1, count);
			now = QuestHud.Line(questDef, num, Player.m_localPlayer ? new Vector3?(Player.m_localPlayer.transform.position) : ((Vector3?)null));
		}
		else
		{
			tag = "First step";
			now = ((count > 0) ? (questDef.Objectives[0].Text + ((count > 1) ? Tr.F("  <color=#{0}>({1} steps)</color>", QuestUi.Hex(QuestUi.HudGrey), count) : "")) : "");
		}
		ShowStrip(tag, now, (state == QuestState.Available) ? Needs(questDef) : null);
		if (state == QuestState.Done)
		{
			descText.text = "";
			descText.gameObject.SetActive(value: false);
			ShowSteps(questDef);
			ShowStory(questDef);
		}
		else
		{
			descText.gameObject.SetActive(value: true);
		}
		AddRewards(questDef);
		bool flag = QuestObjectives.CanShortcut(questDef);
		string text5 = state switch
		{
			QuestState.Active => Tr.T("Complete"),
			QuestState.Done => Tr.T("Completed"),
			_ => flag ? Tr.T("Hand in") : Tr.T("Accept"),
		};
		SetButton(acceptButton, acceptLabel, text5, state switch
		{
			QuestState.Active => QuestObjectives.CanTurnIn(questDef),
			QuestState.Available => true,
			_ => false,
		});
		SetButton(abortButton, abortLabel, Tr.T("Abort"), state == QuestState.Active);
		if (logMode)
		{
			SetButton(acceptButton, acceptLabel, Tr.T("Close"), enabled: true);
		}
	}

	private static List<Need> Needs(QuestDef q)
	{
		List<Need> list = new List<Need>();
		HashSet<string> hashSet = new HashSet<string>(q.GiveOnAccept.Select((RewardDef g) => g.Prefab));
		HashSet<string> hashSet2 = new HashSet<string>();
		foreach (ObjectiveDef item in q.Objectives.Where((ObjectiveDef o) => o.Kind == ObjectiveKind.Gather))
		{
			foreach (RewardDef need in item.Needs)
			{
				if (!hashSet.Contains(need.Prefab) && hashSet2.Add(need.Prefab))
				{
					int num = Mathf.Min(QuestObjectives.ItemCount(need.Prefab), need.Amount);
					list.Add(new Need
					{
						Text = QuestObjectives.DisplayName(need.Prefab) + " " + num + "/" + need.Amount,
						Met = (num >= need.Amount)
					});
				}
			}
		}
		foreach (string requirement in q.Requirements)
		{
			list.Add(new Need
			{
				Text = Tr.T(requirement),
				Met = ((requirement == "Protection against the cold") ? new bool?(Warm()) : ((bool?)null))
			});
		}
		return list;
	}

	private static bool Warm()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			return false;
		}
		HitData.DamageModifier modifier = localPlayer.GetDamageModifiers().GetModifier(HitData.DamageType.Frost);
		if (modifier != HitData.DamageModifier.Resistant && modifier != HitData.DamageModifier.VeryResistant)
		{
			return modifier == HitData.DamageModifier.Immune;
		}
		return true;
	}

	private static void ShowStrip(string tag, string now, List<Need> needs, string secondTag = null, string secondLine = null)
	{
		stepTag.text = tag;
		stepText.text = now;
		foreach (Transform item in needRow)
		{
			UnityEngine.Object.Destroy(item.gameObject);
		}
		float num = 414f;
		Vector2 vector = new Vector2(0f, 1f);
		int num2 = Lines(stepText, num);
		int num3 = 0;
		needTag.GetComponent<Text>().text = secondTag ?? Tr.T("Requires");
		if (secondLine != null)
		{
			Text text = QuestUi.Label("Line", needRow, vector, vector, Vector2.zero, new Vector2(num, 20f), 14, QuestUi.Body, TextAnchor.UpperLeft, outline: true, bold: false);
			text.text = secondLine;
			num3 = Lines(text, num);
			text.rectTransform.sizeDelta = new Vector2(num, (float)num3 * 20f);
		}
		if (needs != null && needs.Count > 0)
		{
			float num4 = 0f;
			num3 = 1;
			foreach (Need need in needs)
			{
				Text text2 = QuestUi.Label("Need", needRow, vector, vector, Vector2.zero, new Vector2(num, 20f), 14, (need.Met == true) ? QuestUi.Green : QuestUi.Body, TextAnchor.UpperLeft, outline: true, bold: false);
				text2.text = need.Text;
				text2.horizontalOverflow = HorizontalWrapMode.Overflow;
				float num5 = Mathf.Min(text2.preferredWidth + 2f, num - 20f);
				if (num4 > 0f && num4 + 20f + num5 > num)
				{
					if (num3 == 3)
					{
						UnityEngine.Object.Destroy(text2.gameObject);
						break;
					}
					num3++;
					num4 = 0f;
				}
				float num6 = (float)(-(num3 - 1)) * 20f;
				if (need.Met.HasValue)
				{
					QuestSkin.Mark(needRow, new Vector2(num4, num6 - 2f), 14f, need.Met.Value, dot: false, 0.8f);
				}
				else
				{
					QuestUi.Box("Dot", needRow, vector, vector, new Vector2(num4 + 5f, num6 - 7f), new Vector2(4f, 4f), QuestUi.HudBeige).raycastTarget = false;
				}
				text2.rectTransform.anchoredPosition = new Vector2(num4 + 20f, num6);
				text2.rectTransform.sizeDelta = new Vector2(num5, 20f);
				num4 += 20f + num5 + 18f;
			}
		}
		float num7 = 14f + (float)(num2 + num3) * 20f;
		strip.anchoredPosition = new Vector2(310f, 0f - (430f - num7));
		strip.sizeDelta = new Vector2(522f, num7);
		stepText.rectTransform.sizeDelta = new Vector2(num, (float)num2 * 20f);
		float num8 = 7f + (float)num2 * 20f;
		stripRule.gameObject.SetActive(num3 > 0);
		needTag.gameObject.SetActive(num3 > 0);
		stripRule.anchoredPosition = new Vector2(8f, 0f - num8);
		needTag.anchoredPosition = new Vector2(12f, 0f - (num8 + 5f));
		needRow.anchoredPosition = new Vector2(96f, 0f - (num8 + 4f));
		needRow.sizeDelta = new Vector2(num, (float)Mathf.Max(num3, 1) * 20f);
		storyBox.sizeDelta = new Vector2(522f, 430f - num7 - 8f - 138f);
	}

	private static int Lines(Text t, float width)
	{
		if (!string.IsNullOrEmpty(t.text))
		{
			return Mathf.Clamp(Mathf.CeilToInt(t.preferredWidth / (width * 0.93f)), 1, 3);
		}
		return 1;
	}

	private static void SetButton(Button b, Text label, string text, bool enabled)
	{
		Color color;
		if ((b == abortButton && (text == "Abort" || ((contractMode || cargoMode) && text == Tr.T("Cancel")))) || ((contractMode || cargoMode) && b == confirmYes))
		{
			color = new Color(0.96f, 0.36f, 0.28f, 1f);
		}
		else
		{
			color = ((b == acceptButton && text == "Complete") ? QuestUi.Green : QuestSkin.ButtonColor);
		}
		label.text = text;
		b.interactable = enabled;
		label.color = (enabled ? color : new Color(0.5f, 0.48f, 0.45f, 1f));
		Transform transform = b.transform.Find("Edge");
		if ((bool)transform)
		{
			transform.gameObject.SetActive(enabled);
			Image component = transform.GetComponent<Image>();
			Outline component2 = transform.GetComponent<Outline>();
			if ((bool)component2)
			{
				component2.effectColor = new Color(color.r, color.g, color.b, 0.9f);
			}
			else if ((bool)component)
			{
				component.color = new Color(color.r, color.g, color.b, 0.95f);
			}
		}
	}

	private static void AddRewards(QuestDef q)
	{
		float num = 0f;
		foreach (RewardDef item in q.Rewards.Where((RewardDef rw) => !RnrLink.IsRnrItem(rw.Prefab) || RnrLink.QuestRewardsEnabled()).Take(7))
		{
			ItemDrop itemDrop = (ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(item.Prefab)?.GetComponent<ItemDrop>() : null);
			Sprite icon = (itemDrop ? itemDrop.m_itemData.GetIcon() : null);
			string itemName = (itemDrop ? Localization.instance.Localize(itemDrop.m_itemData.m_shared.m_name) : item.Prefab);
			QuestSkin.Slot(rewardRow, new Vector2(num, 0f), icon, itemName, item.Amount, out var size);
			num += size.x + 8f;
		}
	}

	private static string SeaSignature()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder("sea|").Append(ActivitySettings.SeaContractCooldown.Value).Append('|').Append(ActivitySettings.SeaContractLifetime.Value)
			.Append('|')
			.Append((int)seaChosen);
		foreach (SeaJob value in Enum.GetValues(typeof(SeaJob)))
		{
			SeaOrder seaOrder = SeaContracts.Get(localPlayer, traderId, value);
			stringBuilder.Append('|').Append((seaOrder != null) ? (seaOrder.Step.ToString() + SeaContracts.Ready(localPlayer, seaOrder)) : (SeaContracts.Refusal(localPlayer, traderId, value) ?? "free"));
		}
		return stringBuilder.ToString();
	}

	private static void RefreshSea(Player player)
	{
		contractInfo.gameObject.SetActive(value: false);
		storyBox.sizeDelta = new Vector2(522f, 292f);
		TraderDefinition t = SeaContracts.Trader(traderId);
		if (!SeaContracts.Offers(t, seaChosen))
		{
			seaChosen = SeaJob.Pirates;
		}
		foreach (SeaJob value in Enum.GetValues(typeof(SeaJob)))
		{
			if (SeaContracts.Offers(t, value))
			{
				AddSeaRow(value, player);
			}
		}
		SeaOrder seaOrder = SeaContracts.Get(player, traderId, seaChosen);
		string text = ((seaOrder == null) ? SeaContracts.Refusal(player, traderId, seaChosen) : null);
		titleText.text = SeaContracts.Title(traderId, seaChosen);
		bool flag = seaOrder == null && SeaContracts.ShutByReputation(player, traderId, seaChosen);
		Text text2 = stateText;
		string text3;
		if (seaOrder == null)
		{
			text3 = (flag ? "" : (text ?? Tr.T("Available")));
		}
		else
		{
			text3 = (SeaContracts.Ready(player, seaOrder) ? Tr.T("Ready to complete") : Tr.T("You hold this contract"));
		}
		text2.text = text3;
		Text text4 = stateText;
		Color color;
		if (seaOrder != null)
		{
			color = QuestUi.Orange;
		}
		else
		{
			color = ((text == null) ? new Color(0.59f, 0.78f, 0.59f) : QuestUi.Grey);
		}
		text4.color = color;
		BodyLine(SeaContracts.About(traderId, seaChosen), 17, QuestUi.Body, bold: false);
		if (seaOrder != null)
		{
			for (int i = 0; i <= seaOrder.Step; i++)
			{
				BodyLine("- " + SeaContracts.StepText(seaOrder, i), 16, (i < seaOrder.Step) ? QuestUi.Green : QuestUi.Body, bold: false);
			}
		}
		BodyLine(Tag(Tr.T("Price"), Tr.F("{0} coins", 200)), 16, QuestUi.Body, bold: false);
		BodyLine(Tag(Tr.T("Time limit"), Tr.F("{0} days", ActivitySettings.SeaContractLifetime.Value)), 16, QuestUi.Body, bold: false);
		SeaReputationLine(player);
		BodyLine(Tag(Tr.T("Cooldown"), Tr.F("{0} days", ActivitySettings.SeaContractCooldown.Value)), 16, QuestUi.Body, bold: false);
		TraderDefinition traderDefinition = SeaContracts.Trader(traderId);
		if (traderDefinition != null && ObjectDB.instance != null)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(SeaContracts.ShardOf(traderDefinition));
			ItemDrop itemDrop = ((itemPrefab != null) ? itemPrefab.GetComponent<ItemDrop>() : null);
			if (itemDrop != null)
			{
				Sprite[] icons = itemDrop.m_itemData.m_shared.m_icons;
				QuestSkin.Slot(rewardRow, Vector2.zero, (icons != null && icons.Length != 0) ? icons[0] : null, Localization.instance.Localize(itemDrop.m_itemData.m_shared.m_name), 3, out var _, 3.ToString());
			}
		}
		if (seaOrder != null)
		{
			SetButton(acceptButton, acceptLabel, Tr.T("Complete"), boardMode && SeaContracts.Ready(player, seaOrder));
		}
		else
		{
			int num = SeaContracts.DaysToWait(player, traderId, seaChosen);
			SetButton(acceptButton, acceptLabel, (num > 0) ? DaysWord(num) : Tr.T("Take"), boardMode && text == null);
		}
		SetButton(abortButton, abortLabel, Tr.T("Cancel"), seaOrder != null);
		FinishLayout();
	}

	private static void SeaReputationLine(Player player)
	{
		int num = Mathf.Clamp(2, 0, 5);
		Color c = ((TraderReputation.GetLevel(player, traderId) >= num) ? QuestUi.Title : Amber);
		Text text = BodyLine(Tag(Tr.T("Reputation"), ""), 16, QuestUi.Body, bold: false);
		TMP_FontAsset tMP_AveriaSansLibre = GUIManager.Instance.TMP_AveriaSansLibre;
		if (tMP_AveriaSansLibre == null)
		{
			text.text = Tag(Tr.T("Reputation"), num + " / 5");
			return;
		}
		Vector2 vector = new Vector2(0f, 0.5f);
		TextMeshProUGUI textMeshProUGUI = QuestUi.Tmp(QuestUi.Rect("RepStars", text.transform, vector, vector, new Vector2(text.preferredWidth, 0f), new Vector2(120f, 22f)).gameObject, tMP_AveriaSansLibre);
		textMeshProUGUI.fontSize = 19f;
		textMeshProUGUI.alignment = TextAlignmentOptions.MidlineLeft;
		textMeshProUGUI.raycastTarget = false;
		textMeshProUGUI.enableWordWrapping = false;
		textMeshProUGUI.richText = true;
		textMeshProUGUI.text = "<color=#" + QuestUi.Hex(c) + ">" + new string('★', num) + "</color><color=#6E6A62>" + new string('☆', 5 - num) + "</color>";
	}

	private static void AddSeaRow(SeaJob job, Player player)
	{
		SeaOrder seaOrder = SeaContracts.Get(player, traderId, job);
		bool flag = job == seaChosen;
		bool flag2 = seaOrder == null && SeaContracts.Refusal(player, traderId, job) == null;
		bool flag3 = seaOrder != null;
		Vector2 vector = new Vector2(0f, 1f);
		RectTransform rectTransform = QuestUi.Rect("Contract", list, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 56f));
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.color = Color.white;
		Button button = rectTransform.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		ColorBlock colors = button.colors;
		Color color = (colors.selectedColor = (colors.normalColor = (flag ? new Color(QuestUi.Orange.r, QuestUi.Orange.g, QuestUi.Orange.b, 0.47f) : new Color(1f, 1f, 1f, 0f))));
		colors.highlightedColor = (flag ? new Color(QuestUi.Orange.r, QuestUi.Orange.g, QuestUi.Orange.b, 0.66f) : new Color(1f, 1f, 1f, 0.12f));
		colors.pressedColor = new Color(1f, 1f, 1f, 0.28f);
		colors.colorMultiplier = 1f;
		colors.fadeDuration = 0.08f;
		colors.disabledColor = color;
		button.colors = colors;
		QuestUi.NoFade(image, color);
		LayoutElement layoutElement = rectTransform.gameObject.AddComponent<LayoutElement>();
		layoutElement.preferredHeight = 56f;
		layoutElement.minHeight = 56f;
		if (flag)
		{
			QuestSkin.Frame(rectTransform);
		}
		QuestSkin.Mark(rectTransform, new Vector2(10f, -10f), 18f, flag2, flag3, flag2 ? 0.85f : 0.45f);
		Text text = QuestUi.Label("Text", rectTransform, vector, vector, Vector2.zero, Vector2.zero, 17, (flag2 | flag3) ? QuestUi.Body : QuestUi.Grey, TextAnchor.MiddleLeft, outline: true);
		text.text = SeaContracts.Title(traderId, job);
		Across(text, 36f, 6f, 24f, 8f);
		OneLine(text, 12);
		bool flag4 = !flag3 && !flag2 && SeaContracts.ShutByReputation(player, traderId, job);
		Vector2 zero = Vector2.zero;
		Vector2 zero2 = Vector2.zero;
		Color color4;
		if (flag3)
		{
			color4 = QuestUi.Orange;
		}
		else
		{
			color4 = (flag4 ? Amber : QuestUi.Grey);
		}
		Text text2 = QuestUi.Label("Sub", rectTransform, vector, vector, zero, zero2, 13, color4, TextAnchor.MiddleLeft, outline: true, bold: false);
		string text3;
		if (flag3)
		{
			text3 = Tr.T("You hold this contract");
		}
		else if (flag2)
		{
			text3 = Tr.T("Available");
		}
		else
		{
			text3 = (flag4 ? Tr.F("Requires reputation {0}", 2) : SeaContracts.Refusal(player, traderId, job));
		}
		text2.text = text3;
		Across(text2, 36f, 31f, 18f, 8f);
		OneLine(text2, 11);
		SeaJob captured = job;
		button.onClick.AddListener(() =>
		{
			seaChosen = captured;
			Refresh();
		});
	}

	private static void SeaAccept()
	{
		Player localPlayer = Player.m_localPlayer;
		if ((bool)localPlayer && boardMode)
		{
			if (SeaContracts.Get(localPlayer, traderId, seaChosen) != null)
			{
				SeaContracts.Complete(localPlayer, traderId, seaChosen);
			}
			else
			{
				SeaContracts.Take(localPlayer, traderId, seaChosen);
			}
			Refresh();
		}
	}

	private static void SeaAskCancel()
	{
		Player localPlayer = Player.m_localPlayer;
		if ((bool)localPlayer && SeaContracts.Get(localPlayer, traderId, seaChosen) != null)
		{
			seaConfirm = seaChosen;
			confirmOrder = null;
			confirmTitle.text = Tr.F("Cancel {0}?", SeaContracts.Title(traderId, seaChosen));
			confirmText.text = Tr.F("No refund. The {0}-day cooldown remains.", ActivitySettings.SeaContractCooldown.Value);
			SetButton(confirmYes, confirmYesLabel, Tr.T("Confirm cancellation"), enabled: true);
			SetButton(confirmNo, confirmNoLabel, Tr.T("Keep order"), enabled: true);
			confirmRoot.SetActive(value: true);
			confirmRoot.transform.SetAsLastSibling();
		}
	}
}
