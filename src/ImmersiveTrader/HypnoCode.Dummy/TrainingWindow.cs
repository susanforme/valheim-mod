using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HypnoCode.Dummy;

internal static class TrainingWindow
{
	private static GameObject root;

	private static RectTransform panelRt;

	private static TrainingDummyBase dummy;

	private static Image[] ticks = new Image[0];

	private static TMP_Text trainLabel;

	private static TMP_Text warnLine;

	private static TMP_Text state;

	private static TMP_Text timer;

	private static TMP_Text weaponLine;

	private static TMP_Text noteLine;

	private static TMP_Text startLabel;

	private static TMP_Text modeLabel;

	private static TMP_Text slotCount;

	private static TMP_Text slotInfo;

	private static Image slotIcon;

	private static Image trainIcon;

	private static readonly List<GameObject> listParts = new List<GameObject>();

	private static Button addButton;

	private static Button startButton;

	private static bool blockMode;

	private static bool listOpen;

	private static float nextRefresh;

	private static float listHeightOpen;

	private static float listHeightClosed;

	private static bool loggedItem;

	private static string slotPrefab = "";

	private static int slotAmount;

	private const float PanelWidth = 900f;

	private const float ShiftX = 420f;

	private const float TickCount = 15f;

	private static readonly FieldInfo DragItemField = AccessTools.Field(typeof(InventoryGui), "m_dragItem");

	private static readonly FieldInfo DragInventoryField = AccessTools.Field(typeof(InventoryGui), "m_dragInventory");

	private static readonly FieldInfo DragAmountField = AccessTools.Field(typeof(InventoryGui), "m_dragAmount");

	private static readonly MethodInfo SetupDrag = AccessTools.Method(typeof(InventoryGui), "SetupDragItem", new Type[3]
	{
		typeof(ItemDrop.ItemData),
		typeof(Inventory),
		typeof(int)
	});

	private static readonly Color Beige = new Color(0.98f, 0.95f, 0.9f);

	private static readonly Color Grey = new Color(0.65f, 0.62f, 0.58f);

	private static readonly Color Orange = new Color(1f, 0.63f, 0.235f);

	private static readonly Color Green = new Color(0.45f, 0.9f, 0.45f);

	private static readonly Color Amber = new Color(1f, 0.63f, 0.235f);

	private static readonly Color Red = new Color(0.96f, 0.36f, 0.28f);

	private static readonly Color Empty = new Color(0f, 0f, 0f, 0.5f);

	private static readonly Color RowBack = new Color(1f, 1f, 1f, 0.05f);

	internal static bool IsOpen => root != null;

	internal static void Open(TrainingDummyBase piece)
	{
		Close();
		Animator animator = ((InventoryGui.instance != null) ? (AccessTools.Field(typeof(InventoryGui), "m_animator").GetValue(InventoryGui.instance) as Animator) : null);
		bool flag = animator != null && animator.GetBool("visible");
		dummy = piece;
		slotPrefab = "";
		slotAmount = 0;
		listOpen = false;
		loggedItem = false;
		Training.Capabilities(Player.m_localPlayer, out var canAttack, out var canBlock, out var _);
		blockMode = (Training.Active ? Training.BlockMode : (!canAttack & canBlock));
		Build();
		InventoryGui instance = InventoryGui.instance;
		if (instance != null && !flag)
		{
			try
			{
				instance.Show(null);
			}
			catch (Exception ex)
			{
				DummySettings.Log.LogWarning("The inventory could not be opened: " + ex.Message);
			}
		}
		Refresh();
	}

	internal static void Close()
	{
		if (root != null)
		{
			GiveBack();
			UnityEngine.Object.Destroy(root);
		}
		root = null;
		dummy = null;
		listParts.Clear();
	}

	internal static void Tick()
	{
		if (!(root == null))
		{
			if (dummy == null)
			{
				Close();
			}
			else if (Time.unscaledTime >= nextRefresh)
			{
				nextRefresh = Time.unscaledTime + 0.2f;
				Refresh();
			}
		}
	}

	private static void Build()
	{
		UiKit.Warn = (string data) =>
		{
			DummySettings.Log.LogWarning(data);
		};
		UiKit.Discover();
		List<KeyValuePair<string, float>> all = TrainingItems.All;
		int num = Mathf.Max(1, (all.Count + 2) / 3);
		listHeightOpen = 382f + (float)num * 50f + 222f;
		listHeightClosed = 586f;
		root = new GameObject("TD_Window", typeof(RectTransform));
		root.layer = LayerMask.NameToLayer("UI");
		Canvas canvas = root.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 900;
		CanvasScaler canvasScaler = root.AddComponent<CanvasScaler>();
		canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		canvasScaler.referenceResolution = new Vector2(2300f, 1294f);
		canvasScaler.matchWidthOrHeight = 0.5f;
		root.AddComponent<GraphicRaycaster>();
		Vector2 vector = new Vector2(0.5f, 0.5f);
		Vector2 vector2 = new Vector2(0f, 1f);
		Vector2 aMax = new Vector2(1f, 1f);
		Vector2 vector3 = new Vector2(0f, 0f);
		Vector2 vector4 = new Vector2(1f, 0f);
		Image image = UiKit.Box("panel", root.transform, vector, vector, new Vector2(-30f, (0f - listHeightOpen) / 2f), new Vector2(870f, listHeightOpen / 2f), new Color(0.25f, 0.17f, 0.1f, 0.97f));
		if (UiKit.skin)
		{
			image.sprite = UiKit.panelSprite;
			image.type = UiKit.panelType;
			image.color = UiKit.panelColor;
			image.pixelsPerUnitMultiplier = UiKit.panelPpu;
			if (UiKit.panelMaterial != null)
			{
				image.material = UiKit.panelMaterial;
			}
		}
		panelRt = image.rectTransform;
		Font font = Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault((Font f) => f != null && f.name == "Norsebold");
		if (font != null)
		{
			RectTransform rectTransform = UiKit.Rect("title", image.transform, vector2, aMax, new Vector2(40f, -80f), new Vector2(-40f, -20f));
			Text text = rectTransform.gameObject.AddComponent<Text>();
			text.font = font;
			text.fontSize = 46;
			text.color = UiKit.titleColor;
			text.alignment = TextAnchor.MiddleCenter;
			text.raycastTarget = false;
			text.horizontalOverflow = HorizontalWrapMode.Overflow;
			text.verticalOverflow = VerticalWrapMode.Overflow;
			text.text = DummySettings.Title;
			Outline outline = rectTransform.gameObject.AddComponent<Outline>();
			outline.effectColor = Color.black;
			outline.effectDistance = new Vector2(2.5f, -2.5f);
		}
		else
		{
			UiKit.Label("title", image.transform, vector2, aMax, new Vector2(40f, -80f), new Vector2(-40f, -20f), DummySettings.TitleCaps, 44f, UiKit.titleColor, TextAlignmentOptions.Center);
		}
		state = UiKit.Label("state", image.transform, vector2, aMax, new Vector2(40f, -106f), new Vector2(-40f, -80f), "", 26f, UiKit.bodyColor, TextAlignmentOptions.Center);
		Sprite sprite = UiKit.FindSprite("BraidLineHorisontalMedium");
		if (sprite != null)
		{
			Image image2 = UiKit.Box("braid", image.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-400f, -134f), new Vector2(400f, -112f), new Color(1f, 1f, 1f, 0.55f));
			image2.sprite = sprite;
			image2.raycastTarget = false;
		}
		ticks = new Image[15];
		Color[] array = new Color[3] { Green, Amber, Red };
		for (int num2 = 0; num2 < 15; num2++)
		{
			float num3 = 33f + (float)num2 * 56f;
			Image image3 = UiKit.Box("tick" + num2, image.transform, vector2, vector2, new Vector2(num3, -208f), new Vector2(num3 + 50f, -140f), Empty);
			Image image4 = UiKit.Box("fill", image3.transform, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f), array[num2 / 5]);
			image4.sprite = UiKit.FlatSprite();
			image4.type = Image.Type.Filled;
			image4.fillMethod = Image.FillMethod.Vertical;
			image4.fillOrigin = 0;
			image4.fillAmount = 0f;
			image4.raycastTarget = false;
			ticks[num2] = image4;
		}
		timer = UiKit.Label("timer", image.transform, vector2, aMax, new Vector2(30f, -282f), new Vector2(-30f, -212f), "", 44f, Beige, TextAlignmentOptions.Center);
		Image image5 = UiKit.Box("slot", image.transform, vector2, vector2, new Vector2(30f, -364f), new Vector2(104f, -290f), Empty);
		Button button = image5.gameObject.AddComponent<Button>();
		button.targetGraphic = image5;
		ColorBlock colors = button.colors;
		colors.highlightedColor = new Color(1.4f, 1.3f, 1.2f, 1f);
		button.colors = colors;
		button.onClick.AddListener(() =>
		{
			UiKit.ClickSound();
			SlotClicked();
		});
		slotIcon = UiKit.Box("icon", image5.transform, Vector2.zero, Vector2.one, new Vector2(5f, 5f), new Vector2(-5f, -5f), new Color(1f, 1f, 1f, 0f));
		slotIcon.raycastTarget = false;
		slotIcon.preserveAspect = true;
		slotCount = UiKit.Label("count", image5.transform, Vector2.zero, Vector2.one, new Vector2(4f, 2f), new Vector2(-6f, -2f), "", 28f, Beige, TextAlignmentOptions.BottomRight);
		slotInfo = UiKit.Label("slotinfo", image.transform, vector2, aMax, new Vector2(470f, -364f), new Vector2(-30f, -290f), "", 24f, Beige, TextAlignmentOptions.Left);
		addButton = UiKit.MakeButton("add", image.transform, vector2, vector2, new Vector2(118f, -355f), new Vector2(268f, -299f), DummySettings.T("Add Fuel"), Green, AddFuel, out var labelOut, 26f);
		UiKit.MakeButton("toggle", image.transform, vector2, vector2, new Vector2(284f, -355f), new Vector2(454f, -299f), DummySettings.T("Materials"), Orange, () =>
		{
			listOpen = !listOpen;
			Layout();
			Refresh();
		}, out labelOut, 26f);
		for (int num4 = 0; num4 < all.Count; num4++)
		{
			string key = all[num4].Key;
			float value = all[num4].Value;
			int num5 = num4 % 3;
			int num6 = num4 / 3;
			float num7 = 30f + (float)num5 * 290f;
			float num8 = -382f - (float)num6 * 50f;
			Image image6 = UiKit.Box("item" + num4, image.transform, vector2, vector2, new Vector2(num7, num8 - 46f), new Vector2(num7 + 280f, num8), RowBack);
			image6.raycastTarget = false;
			ItemDrop itemDrop = TrainingItems.Item(key);
			Image image7 = UiKit.Box("icon", image6.transform, Vector2.zero, Vector2.zero, new Vector2(6f, 3f), new Vector2(46f, 43f), Color.white);
			image7.raycastTarget = false;
			image7.preserveAspect = true;
			if (itemDrop != null)
			{
				image7.sprite = itemDrop.m_itemData.GetIcon();
			}
			else
			{
				image7.color = new Color(1f, 1f, 1f, 0.1f);
			}
			string text2 = ((itemDrop != null && Localization.instance != null) ? Localization.instance.Localize(itemDrop.m_itemData.m_shared.m_name) : key);
			UiKit.Label("name", image6.transform, Vector2.zero, Vector2.one, new Vector2(52f, 0f), new Vector2(-82f, 0f), text2, 22f, Beige, TextAlignmentOptions.Left);
			UiKit.Label("min", image6.transform, Vector2.zero, Vector2.one, new Vector2(200f, 0f), new Vector2(-6f, 0f), Mathf.Round(value * 10f) / 10f + ImmersiveTrader.Tr.T(" min"), 22f, Orange, TextAlignmentOptions.Right);
			listParts.Add(image6.gameObject);
		}
		trainLabel = UiKit.Label("trainlabel", image.transform, vector3, vector3, new Vector2(30f, 150f), new Vector2(140f, 202f), "Trains:", 26f, Beige, TextAlignmentOptions.Left);
		trainIcon = UiKit.Box("trainicon", image.transform, vector3, vector3, new Vector2(146f, 152f), new Vector2(198f, 200f), new Color(1f, 1f, 1f, 0f));
		trainIcon.raycastTarget = false;
		trainIcon.preserveAspect = true;
		weaponLine = UiKit.Label("weapon", image.transform, vector3, vector4, new Vector2(208f, 150f), new Vector2(-30f, 202f), "", 26f, Beige, TextAlignmentOptions.Left);
		warnLine = UiKit.Label("warn", image.transform, vector3, vector4, new Vector2(30f, 150f), new Vector2(-30f, 202f), "", 26f, Orange, TextAlignmentOptions.Left);
		noteLine = UiKit.Label("note", image.transform, vector3, vector4, new Vector2(30f, 112f), new Vector2(-30f, 148f), "", 22f, Grey, TextAlignmentOptions.Left);
		startButton = UiKit.MakeButton("start", image.transform, vector3, vector3, new Vector2(30f, 40f), new Vector2(230f, 104f), DummySettings.T("Start"), Green, StartPressed, out var labelOut2);
		startLabel = labelOut2;
		UiKit.MakeButton("stop", image.transform, vector3, vector3, new Vector2(246f, 40f), new Vector2(396f, 104f), DummySettings.T("Stop"), Red, () =>
		{
			Training.Stop(DummySettings.Stopped, quit: true);
		}, out var _);
		UiKit.MakeButton("mode", image.transform, vector3, vector3, new Vector2(412f, 40f), new Vector2(690f, 104f), DummySettings.T("Mode: Attack"), Orange, ModePressed, out var labelOut4);
		modeLabel = labelOut4;
		UiKit.MakeButton("close", image.transform, vector4, vector4, new Vector2(-186f, 40f), new Vector2(-30f, 104f), DummySettings.T("Close"), Beige, Close, out var _);
		Layout();
	}

	private static void Layout()
	{
		if (panelRt == null)
		{
			return;
		}
		float num = (listOpen ? listHeightOpen : listHeightClosed);
		panelRt.offsetMin = new Vector2(-30f, (0f - num) / 2f);
		panelRt.offsetMax = new Vector2(870f, num / 2f);
		foreach (GameObject listPart in listParts)
		{
			if (listPart != null)
			{
				listPart.SetActive(listOpen);
			}
		}
	}

	private static float Stored()
	{
		if (!Training.Active || (object)Training.Dummy != dummy)
		{
			if (!(dummy != null))
			{
				return 0f;
			}
			return dummy.Stored;
		}
		return Training.Remaining;
	}

	private static float MinutesOf(string prefab)
	{
		foreach (KeyValuePair<string, float> item in TrainingItems.All)
		{
			if (item.Key == prefab)
			{
				return item.Value;
			}
		}
		return 0f;
	}

	internal static bool TryMoveToSlot(ItemDrop.ItemData item)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!IsOpen || localPlayer == null || item == null)
		{
			return false;
		}
		if (MinutesOf((item.m_dropPrefab != null) ? item.m_dropPrefab.name : "") <= 0f)
		{
			localPlayer.Message(MessageHud.MessageType.Center, DummySettings.T("The dummy does not take this."));
			return true;
		}
		Put(localPlayer.GetInventory(), item, item.m_stack);
		return true;
	}

	private static void Put(Inventory source, ItemDrop.ItemData held, int amount)
	{
		if (source != null && held != null)
		{
			string text = ((held.m_dropPrefab != null) ? held.m_dropPrefab.name : "");
			amount = Mathf.Clamp(amount, 1, held.m_stack);
			if (slotAmount > 0 && slotPrefab != text)
			{
				GiveBack();
			}
			if (source.RemoveItem(held, amount))
			{
				slotPrefab = text;
				slotAmount += amount;
				Refresh();
			}
		}
	}

	private static void SlotClicked()
	{
		Player localPlayer = Player.m_localPlayer;
		InventoryGui instance = InventoryGui.instance;
		if (localPlayer == null || instance == null)
		{
			return;
		}
		ItemDrop.ItemData itemData = ((DragItemField != null) ? (DragItemField.GetValue(instance) as ItemDrop.ItemData) : null);
		if (itemData == null)
		{
			if (slotAmount > 0)
			{
				GiveBack();
				Refresh();
			}
			return;
		}
		if (MinutesOf((itemData.m_dropPrefab != null) ? itemData.m_dropPrefab.name : "") <= 0f)
		{
			localPlayer.Message(MessageHud.MessageType.Center, DummySettings.T("The dummy does not take this."));
			return;
		}
		Inventory inventory = ((DragInventoryField != null) ? (DragInventoryField.GetValue(instance) as Inventory) : null);
		int amount = ((DragAmountField != null) ? ((int)DragAmountField.GetValue(instance)) : itemData.m_stack);
		if (inventory != null)
		{
			Put(inventory, itemData, amount);
			if (SetupDrag != null)
			{
				SetupDrag.Invoke(instance, new object[3] { null, null, 1 });
			}
		}
	}

	private static void GiveBack()
	{
		Player localPlayer = Player.m_localPlayer;
		if (slotAmount <= 0 || slotPrefab == "" || localPlayer == null)
		{
			slotAmount = 0;
			slotPrefab = "";
			return;
		}
		ItemDrop itemDrop = TrainingItems.Item(slotPrefab);
		if (itemDrop != null)
		{
			int num = slotAmount;
			if (!localPlayer.GetInventory().AddItem(itemDrop.gameObject, num))
			{
				ItemDrop component = UnityEngine.Object.Instantiate(itemDrop.gameObject, localPlayer.transform.position + localPlayer.transform.forward + Vector3.up, Quaternion.identity).GetComponent<ItemDrop>();
				if (component != null)
				{
					component.SetStack(num);
				}
			}
		}
		slotAmount = 0;
		slotPrefab = "";
	}

	private static void AddFuel()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || dummy == null || slotAmount <= 0)
		{
			return;
		}
		if (dummy.BusyWithOther)
		{
			localPlayer.Message(MessageHud.MessageType.Center, DummySettings.T("Somebody else is training on this dummy."));
			return;
		}
		float num = MinutesOf(slotPrefab);
		int b = Mathf.Max(0, Mathf.FloorToInt((TrainingItems.Capacity - Stored() + 0.001f) / num));
		int num2 = Mathf.Min(slotAmount, b);
		if (num2 <= 0)
		{
			localPlayer.Message(MessageHud.MessageType.Center, DummySettings.Full);
			return;
		}
		float num3 = (float)num2 * num;
		if (Training.Active && (object)Training.Dummy == dummy)
		{
			Training.Add(num3);
		}
		else
		{
			dummy.SetStored(Stored() + num3);
		}
		slotAmount -= num2;
		if (slotAmount <= 0)
		{
			slotAmount = 0;
			slotPrefab = "";
		}
		localPlayer.Message(MessageHud.MessageType.TopLeft, DummySettings.F("+{0} min of fuel", Mathf.Round(num3 * 10f) / 10f) + ((slotAmount > 0) ? DummySettings.F(" ({0} left in the slot: the dummy is full)", slotAmount) : ""));
		Refresh();
	}

	private static void StartPressed()
	{
		if (dummy == null || (Training.Active && (object)Training.Dummy == dummy))
		{
			return;
		}
		if (Training.Active)
		{
			Training.Stop("");
		}
		if (Training.Start(dummy, blockMode))
		{
			Close();
			InventoryGui instance = InventoryGui.instance;
			if (instance != null)
			{
				instance.Hide();
			}
		}
	}

	private static void ModePressed()
	{
		if (Training.Active && (object)Training.Dummy == dummy)
		{
			if (Training.SetMode(!Training.BlockMode))
			{
				blockMode = Training.BlockMode;
			}
			Refresh();
		}
		else
		{
			blockMode = !blockMode;
			Refresh();
		}
	}

	private static void Refresh()
	{
		if (root == null || dummy == null)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		bool flag = Training.Active && (object)Training.Dummy == dummy;
		if (flag)
		{
			blockMode = Training.BlockMode;
		}
		float num = Stored();
		float num2 = DummySettings.SegmentMinutes.Value / 5f;
		for (int i = 0; i < ticks.Length; i++)
		{
			if (ticks[i] != null)
			{
				ticks[i].fillAmount = Mathf.Clamp01((num - (float)i * num2) / num2);
			}
		}
		int num3 = Mathf.FloorToInt(num);
		int num4 = Mathf.FloorToInt((num - (float)num3) * 60f);
		int trainers = dummy.Trainers;
		timer.text = $"{num3}:{num4:00}" + ((trainers > 1) ? ("   x" + trainers + " (" + trainers + ImmersiveTrader.Tr.T(" players)")) : "");
		timer.color = ((num < 5f) ? Red : Beige);
		state.text = "";
		if (!loggedItem)
		{
			loggedItem = true;
			DummySettings.Log.LogInfo("Training Dummy panel: trains " + ((Training.TrainedItem(localPlayer, blockMode) != null) ? Training.TrainedItem(localPlayer, blockMode).m_shared.m_name : "nothing") + ", time " + num + " min.");
		}
		ItemDrop itemDrop = ((slotAmount > 0) ? TrainingItems.Item(slotPrefab) : null);
		slotIcon.sprite = ((itemDrop != null) ? itemDrop.m_itemData.GetIcon() : null);
		slotIcon.color = ((itemDrop != null) ? Color.white : new Color(1f, 1f, 1f, 0f));
		slotCount.text = ((slotAmount > 1) ? slotAmount.ToString() : "");
		if (slotAmount > 0 && itemDrop != null)
		{
			float num5 = MinutesOf(slotPrefab);
			string text = ((Localization.instance != null) ? Localization.instance.Localize(itemDrop.m_itemData.m_shared.m_name) : slotPrefab);
			slotInfo.text = slotAmount + " x " + text + "  =  " + Mathf.Round((float)slotAmount * num5 * 10f) / 10f + ImmersiveTrader.Tr.T(" min");
		}
		else
		{
			slotInfo.text = "";
		}
		if (addButton != null)
		{
			addButton.interactable = slotAmount > 0;
		}
		Training.Capabilities(localPlayer, out var canAttack, out var canBlock, out var weapon);
		ItemDrop.ItemData itemData = Training.TrainedItem(localPlayer, blockMode);
		string text2 = ((itemData != null && Localization.instance != null) ? Localization.instance.Localize(itemData.m_shared.m_name) : weapon);
		bool flag2 = (blockMode ? canBlock : canAttack);
		TMP_Text tMP_Text = warnLine;
		string text3;
		if (flag2)
		{
			text3 = "";
		}
		else
		{
			text3 = (blockMode ? Training.NeedShield : Training.NothingToTrain);
		}
		tMP_Text.text = text3;
		trainLabel.gameObject.SetActive(flag2);
		weaponLine.gameObject.SetActive(flag2);
		trainIcon.gameObject.SetActive(flag2);
		weaponLine.text = text2;
		Skills.SkillType skillType = Training.TrainedSkill(localPlayer, blockMode);
		noteLine.text = ((skillType != Skills.SkillType.None) ? DummySettings.F("Current skill level: {0} {1}", Training.SkillName(skillType), Mathf.FloorToInt(localPlayer.GetSkillLevel(skillType))) : "");
		Sprite sprite = Training.TrainingIcon(localPlayer, blockMode);
		trainIcon.sprite = sprite;
		trainIcon.color = ((sprite != null) ? Color.white : new Color(1f, 1f, 1f, 0f));
		modeLabel.text = (blockMode ? DummySettings.T("Mode: Block") : DummySettings.T("Mode: Attack"));
		startLabel.text = (flag ? DummySettings.T("Training") : DummySettings.T("Start"));
		if (startButton != null)
		{
			startButton.interactable = !flag;
		}
	}
}
