using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImmersiveTrader.Quests;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmersiveTrader;

internal static class ShipAddons
{
	private enum UpState
	{
		None,
		Gold,
		Green
	}

	private sealed class UpgradeTimer : MonoBehaviour
	{
		internal GuiBar? Bar;

		internal float Duration;

		internal Action? Done;

		private float _time;

		private void Update()
		{
			if (!(Bar == null) && Done != null)
			{
				Bar.SetMaxValue(Duration);
				Bar.SetValue(_time);
				_time += Time.deltaTime;
				if (!(_time < Duration))
				{
					Action? done = Done;
					Done = null;
					enabled = false;
					done();
				}
			}
		}

		private void OnDisable()
		{
			if (Done != null)
			{
				Done = null;
				UnityEngine.Object.Destroy(gameObject);
			}
		}
	}

	private static GameObject? _root;

	private static ShipPart _open = ShipPart.Sail;

	private static Text? _info;

	private static readonly Color Green = new Color(0.45f, 0.9f, 0.45f, 1f);

	private static readonly Color Red = new Color(0.96f, 0.36f, 0.28f, 1f);

	private static readonly ShipPart[] Parts = new ShipPart[5]
	{
		ShipPart.Sail,
		ShipPart.Oars,
		ShipPart.Hull,
		ShipPart.Bow,
		ShipPart.Lantern
	};

	private static ShipUpgrade? _selected;

	internal static void Window(bool show)
	{
		try
		{
			if (!show)
			{
				if (_root != null)
				{
					_root.SetActive(value: false);
				}
				return;
			}
			RectTransform rectTransform = ((InventoryGui.instance != null) ? InventoryGui.instance.m_crafting : null);
			if (rectTransform == null || Player.m_localPlayer == null)
			{
				return;
			}
			if (_root == null || _root.transform.parent != rectTransform)
			{
				if (_root != null)
				{
					UnityEngine.Object.Destroy(_root);
				}
				_root = MakePanel(rectTransform, "IT_ShipAddons");
			}
			Fill();
			_root.SetActive(value: true);
			_root.transform.SetAsLastSibling();
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError("The Addons window failed: " + ex);
		}
	}

	internal static GameObject MakePanel(RectTransform crafting, string name)
	{
		QuestSkin.Discover();
		InventoryGui instance = InventoryGui.instance;
		List<RectTransform> parts = new List<RectTransform>();
		Add((instance.m_recipeListRoot != null) ? instance.m_recipeListRoot.parent : null);
		Add(instance.m_craftButton);
		Add(instance.m_recipeName);
		Add(instance.m_recipeDecription);
		Add(instance.m_recipeIcon);
		float num = float.MaxValue;
		float num2 = float.MinValue;
		float num3 = float.MaxValue;
		float num4 = float.MinValue;
		Vector3[] array = new Vector3[4];
		foreach (RectTransform item in parts)
		{
			item.GetWorldCorners(array);
			Vector3[] array2 = array;
			foreach (Vector3 position in array2)
			{
				Vector3 vector = crafting.InverseTransformPoint(position);
				num = Mathf.Min(num, vector.x);
				num2 = Mathf.Max(num2, vector.x);
				num3 = Mathf.Min(num3, vector.y);
				num4 = Mathf.Max(num4, vector.y);
			}
		}
		Rect rect = crafting.rect;
		if (parts.Count == 0 || num2 - num < 100f || num4 - num3 < 100f)
		{
			num = rect.xMin + 20f;
			num2 = rect.xMax - 20f;
			num3 = rect.yMin + 20f;
			num4 = rect.yMax - 120f;
			Plugin.Log.LogWarning("The Addons window could not read the recipe list's place: the crafting window's size is used.");
		}
		float x = num - rect.xMin - 6f;
		float y = num4 - rect.yMax + 6f;
		float x2 = num2 - num + 12f;
		float y2 = num4 - num3 + 12f;
		GameObject gameObject = QuestSkin.Panel(crafting, new Vector2(x2, y2));
		gameObject.name = name;
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0f, 1f));
		rectTransform.anchorMin = anchorMin;
		rectTransform.pivot = new Vector2(0f, 1f);
		rectTransform.anchoredPosition = new Vector2(x, y);
		rectTransform.sizeDelta = new Vector2(x2, y2);
		return gameObject;
		void Add(Component? c)
		{
			if (c != null && c.transform is RectTransform rectTransform2 && rectTransform2.gameObject.activeInHierarchy)
			{
				parts.Add(rectTransform2);
			}
		}
	}

	private static void Fill()
	{
		RectTransform rectTransform = (RectTransform)_root.transform;
		for (int num = rectTransform.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.Destroy(rectTransform.GetChild(num).gameObject);
		}
		Player player = Player.m_localPlayer;
		float width = rectTransform.rect.width;
		float height = rectTransform.rect.height;
		Vector2 vector = new Vector2(0f, 1f);
		Text text = QuestUi.Label("Title", rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(width - 40f, 40f), 32, QuestUi.Orange, TextAnchor.MiddleCenter, outline: true);
		text.font = GUIManager.Instance.NorseBold;
		text.text = Tr.T("Ship upgrade").ToUpperInvariant();
		QuestSkin.Braid(rectTransform, new Vector2(0f, -52f), new Vector2(Mathf.Min(width - 60f, 520f), 14f));
		float num2 = width - 24f;
		float num3 = 12f;
		float num4 = 8f;
		float num5 = Mathf.Min(78f, (num2 - 4f * num4) / 5f);
		float num6 = 5f * num5 + 4f * num4;
		float num7 = num3 + (num2 - num6) * 0.5f;
		for (int i = 0; i < Parts.Length; i++)
		{
			ShipPart shipPart = Parts[i];
			float num8 = num7 + (float)i * (num5 + num4);
			QuestUi.Label("Name", rectTransform, vector, vector, new Vector2(num8 - 6f, -66f), new Vector2(num5 + 12f, 20f), 14, (shipPart == _open) ? QuestUi.Title : QuestUi.Body, TextAnchor.MiddleCenter, outline: true).text = ShipUpgrades.PartName(shipPart);
			ShipUpgrade shipUpgrade = ShipUpgrades.FittedOf(player, shipPart);
			Sprite icon = ((shipUpgrade != null) ? ShipIcons.Of(shipUpgrade) : null);
			ShipPart captured = shipPart;
			Image box = Slot(rectTransform, new Vector2(num8, -88f), num5, icon, shipPart == _open, () =>
			{
				_open = captured;
				_selected = ShipUpgrades.FittedOf(player, captured);
				Fill();
			}, shipUpgrade);
			if (shipUpgrade == null)
			{
				EmptyMark(box, num5);
			}
		}
		float num9 = 88f + num5 + 16f;
		QuestUi.Label("Open", rectTransform, vector, vector, new Vector2(num3, 0f - num9), new Vector2(num2, 24f), 18, QuestUi.Orange, TextAnchor.MiddleLeft, outline: true).text = ShipUpgrades.PartName(_open);
		float num10 = 138f;
		float num11 = num9 + 28f;
		float num12 = height - num11 - num10 - 20f;
		float num13 = Mathf.Min(64f, num5);
		List<ShipUpgrade> list = ShipUpgrades.Choices(player, _open);
		ShipUpgrade shipUpgrade2 = ShipUpgrades.FittedOf(player, _open);
		float num14 = Mathf.Clamp(num12 - 62f, num13 + 14f, 2f * num13 + 20f);
		QuestUi.Scroll("Choices", rectTransform, new Vector2(num3, 0f - num11), new Vector2(num2, num14), out RectTransform content, 4f).verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
		if (list.Count == 0)
		{
			QuestUi.Label("None", content, vector, vector, Vector2.zero, new Vector2(num2 - 20f, 26f), 17, QuestUi.Grey, TextAnchor.MiddleLeft, outline: true).text = Tr.T("Nothing unlocked yet.");
		}
		RectTransform rectTransform2 = QuestUi.Rect("Grid", content, vector, vector, Vector2.zero, new Vector2(num2 - 20f, 60f));
		GridLayoutGroup gridLayoutGroup = rectTransform2.gameObject.AddComponent<GridLayoutGroup>();
		gridLayoutGroup.cellSize = new Vector2(num13, num13);
		gridLayoutGroup.spacing = new Vector2(6f, 6f);
		gridLayoutGroup.padding = new RectOffset(2, 2, 2, 2);
		rectTransform2.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		foreach (ShipUpgrade item in list)
		{
			ShipUpgrade upgrade = item;
			Image image = Slot(rectTransform2, Vector2.zero, num13, ShipIcons.Of(item), chosen: false, () =>
			{
				ShipUpgrades.Choose(player, upgrade);
				_selected = upgrade;
				Fill();
			}, item);
			UpState upState = StateOf(player, item);
			if (upState != UpState.None)
			{
				QuestSkin.Edge(image.rectTransform, (upState == UpState.Green) ? QuestUi.Green : QuestSkin.EdgeGold);
			}
		}
		EmptyMark(Slot(rectTransform2, Vector2.zero, num13, null, shipUpgrade2 == null, () =>
		{
			ShipUpgrades.Remove(player, _open);
			_selected = null;
			Fill();
		}, null), num13);
		ShipUpgrade shipUpgrade3 = null;
		if (_selected != null && _selected.Part == _open)
		{
			shipUpgrade3 = list.FirstOrDefault((ShipUpgrade c) => c.Variant == _selected.Variant && c.Biome == _selected.Biome);
		}
		if (shipUpgrade3 != null && StateOf(player, shipUpgrade3) != UpState.None)
		{
			ShipUpgrade scrollNow = shipUpgrade3;
			Button button = QuestSkin.Button("Upgrade", rectTransform, Vector2.zero, new Vector2(Mathf.Min(220f, num2), 42f), out Text label);
			RectTransform rectTransform3 = (RectTransform)button.transform;
			Vector2 anchorMin = (rectTransform3.anchorMax = vector);
			rectTransform3.anchorMin = anchorMin;
			rectTransform3.pivot = vector;
			rectTransform3.anchoredPosition = new Vector2(num3, 0f - (num11 + num14 + 10f));
			label.text = Tr.T("Upgrade");
			button.onClick.AddListener(() =>
			{
				OpenPopup(player, scrollNow);
			});
		}
		Totals(rectTransform, num3, num2, height, num10);
	}

	private static int Have(Player player, string prefab, out ItemDrop? item)
	{
		item = ((!(ObjectDB.instance != null)) ? null : ObjectDB.instance.GetItemPrefab(prefab)?.GetComponent<ItemDrop>());
		if (!(item != null))
		{
			return 0;
		}
		return player.GetInventory().CountItems(item.m_itemData.m_shared.m_name);
	}

	private static UpState StateOf(Player player, ShipUpgrade u)
	{
		int num = u.Level + 1;
		if (num > ShipUpgrades.MaxLevel(u.Part) || !TraderTable.ShipAllowedHere(player, u, num))
		{
			return UpState.None;
		}
		bool flag = player.NoCostCheat();
		if (!flag && TraderTable.ShipDenial(player, u, num) != null)
		{
			return UpState.None;
		}
		if (flag)
		{
			return UpState.Green;
		}
		foreach (var (prefab, num2) in ShipUpgrades.CostOf(u, num))
		{
			if (Have(player, prefab, out ItemDrop _) < num2)
			{
				return UpState.Gold;
			}
		}
		return UpState.Green;
	}

	private static void OpenPopup(Player player, ShipUpgrade now)
	{
		try
		{
			int next = now.Level + 1;
			ShipUpgrade shipUpgrade = new ShipUpgrade(now.Part, now.Variant, next, now.Biome);
			RectTransform rectTransform = (RectTransform)_root.transform;
			Vector2 vector = new Vector2(0f, 1f);
			Image dim = QuestUi.Box("PopupDim", rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.6f));
			QuestUi.Stretch(dim.rectTransform);
			dim.raycastTarget = true;
			List<string> list = ShipUpgrades.DeltaLines(now, shipUpgrade).ToList();
			float num = Mathf.Min(rectTransform.rect.width - 30f, 620f);
			float y = 224f + (float)list.Count * 26f;
			GameObject gameObject = QuestSkin.Panel(dim.transform, new Vector2(num, y));
			RectTransform prt = (RectTransform)gameObject.transform;
			Text text = QuestUi.Label("Title", prt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(num - 40f, 36f), 26, QuestUi.Orange, TextAnchor.MiddleCenter, outline: true);
			text.font = GUIManager.Instance.NorseBold;
			text.text = ShipUpgrades.NameOf(shipUpgrade);
			QuestSkin.Braid(prt, new Vector2(0f, -50f), new Vector2(Mathf.Min(num - 60f, 420f), 12f));
			float num2 = 64f;
			foreach (string item4 in list)
			{
				QuestUi.Label("Gives", prt, vector, vector, new Vector2(20f, 0f - num2), new Vector2(num - 40f, 26f), 18, QuestUi.Body, TextAnchor.MiddleCenter, outline: true).text = item4;
				num2 += 26f;
			}
			num2 += 8f;
			List<(string, int)> list2 = ShipUpgrades.CostOf(now, next);
			InventoryGui instance = InventoryGui.instance;
			int num3;
			float num4;
			if (instance != null)
			{
				num3 = ((instance.m_minStationLevelIcon != null) ? 1 : 0);
				if (num3 != 0)
				{
					num4 = 72f;
					goto IL_029d;
				}
			}
			else
			{
				num3 = 0;
			}
			num4 = 0f;
			goto IL_029d;
			IL_029d:
			float num5 = num4 + (float)list2.Count * 76f;
			float num6 = Mathf.Max(14f, (num - num5) / 2f);
			if (num3 != 0)
			{
				GameObject gameObject2 = UnityEngine.Object.Instantiate(instance.m_minStationLevelIcon.gameObject, prt, worldPositionStays: false);
				gameObject2.name = "Star";
				gameObject2.SetActive(value: true);
				foreach (MonoBehaviour item5 in gameObject2.GetComponentsInChildren<MonoBehaviour>(includeInactive: true).ToList())
				{
					if (item5 != null && !(item5 is Graphic) && !(item5 is TMP_Text))
					{
						UnityEngine.Object.DestroyImmediate(item5);
					}
				}
				RectTransform rectTransform2 = (RectTransform)gameObject2.transform;
				Vector2 anchorMin = (rectTransform2.anchorMax = vector);
				rectTransform2.anchorMin = anchorMin;
				rectTransform2.pivot = vector;
				rectTransform2.anchoredPosition = new Vector2(num6, 0f - num2 - 4f);
				TMP_Text[] componentsInChildren = gameObject2.GetComponentsInChildren<TMP_Text>(includeInactive: true);
				foreach (TMP_Text obj in componentsInChildren)
				{
					obj.gameObject.SetActive(value: true);
					obj.text = ShipUpgrades.Reputation(now.Part, next).ToString();
					obj.color = Color.white;
				}
				num6 += 72f;
			}
			bool all = true;
			foreach (var item6 in list2)
			{
				string item = item6.Item1;
				int item2 = item6.Item2;
				int num7 = Have(player, item, out ItemDrop item3);
				bool flag = player.NoCostCheat() || num7 >= item2;
				all &= flag;
				Sprite icon = ((item3 != null) ? item3.m_itemData.GetIcon() : null);
				string itemName = ((item3 != null) ? Localization.instance.Localize(item3.m_itemData.m_shared.m_name) : item);
				QuestSkin.Slot(prt, new Vector2(num6, 0f - num2), icon, itemName, item2, out var size, flag ? item2.ToString() : ("<color=#ff6a5a>" + item2 + "</color>"));
				num6 += size.x + 12f;
			}
			float num8 = 150f;
			float num9 = 16f;
			float by = 14f;
			Button craft = QuestSkin.Button("Craft", prt, new Vector2(num / 2f - num8 - num9 / 2f, by), new Vector2(num8, 46f), out Text label);
			label.text = Tr.T("Craft");
			craft.interactable = all;
			label.color = (all ? QuestSkin.ButtonColor : new Color(0.5f, 0.48f, 0.45f, 1f));
			Transform transform = craft.transform.Find("Edge");
			if (transform != null)
			{
				transform.gameObject.SetActive(all);
			}
			Button abort = QuestSkin.Button("Abort", prt, new Vector2(num / 2f + num9 / 2f, by), new Vector2(num8, 46f), out Text label2);
			label2.text = Tr.T("Abort");
			label2.color = new Color(0.96f, 0.36f, 0.28f, 1f);
			abort.onClick.AddListener(() =>
			{
				UnityEngine.Object.Destroy(dim.gameObject);
			});
			ShipUpgrade capturedNow = now;
			craft.onClick.AddListener(() =>
			{
				if (all)
				{
					StartCraft(player, capturedNow, next, dim.gameObject, prt, craft.gameObject, abort.gameObject, by);
				}
			});
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError("The ship upgrade window could not be opened: " + ex);
		}
	}

	private static void StartCraft(Player player, ShipUpgrade now, int next, GameObject dim, RectTransform prt, GameObject craft, GameObject abort, float by)
	{
		try
		{
			InventoryGui instance = InventoryGui.instance;
			if (instance == null || instance.m_craftProgressPanel == null || instance.m_craftProgressBar == null)
			{
				Plugin.Log.LogError("The ship upgrade could not start: the game's craft bar was not found.");
				return;
			}
			float num = instance.m_craftDuration;
			CraftingStation currentCraftingStation = player.GetCurrentCraftingStation();
			if (currentCraftingStation != null && currentCraftingStation.m_craftingSkill != Skills.SkillType.None)
			{
				num *= 1f - player.GetSkillFactor(currentCraftingStation.m_craftingSkill) * instance.m_craftDurationSkillMaxDecrease;
			}
			Transform craftProgressPanel = instance.m_craftProgressPanel;
			GameObject gameObject = UnityEngine.Object.Instantiate(craftProgressPanel.gameObject, prt, worldPositionStays: false);
			gameObject.name = "CraftProgress";
			gameObject.SetActive(value: true);
			RectTransform rectTransform = (RectTransform)gameObject.transform;
			Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0.5f, 0f));
			rectTransform.anchorMin = anchorMin;
			rectTransform.pivot = new Vector2(0.5f, 0f);
			rectTransform.sizeDelta = ((RectTransform)craftProgressPanel).rect.size;
			rectTransform.anchoredPosition = new Vector2(0f, by);
			GuiBar componentInChildren = gameObject.GetComponentInChildren<GuiBar>(includeInactive: true);
			Button componentInChildren2 = gameObject.GetComponentInChildren<Button>(includeInactive: true);
			if (componentInChildren == null)
			{
				UnityEngine.Object.Destroy(gameObject);
				Plugin.Log.LogError("The ship upgrade could not start: the craft bar has no bar.");
				return;
			}
			if (componentInChildren2 != null)
			{
				componentInChildren2.onClick.RemoveAllListeners();
				componentInChildren2.onClick.AddListener(() =>
				{
					UnityEngine.Object.Destroy(dim);
				});
			}
			craft.SetActive(value: false);
			abort.SetActive(value: false);
			UpgradeTimer upgradeTimer = dim.AddComponent<UpgradeTimer>();
			upgradeTimer.Bar = componentInChildren;
			upgradeTimer.Duration = Mathf.Max(0.01f, num);
			upgradeTimer.Done = () =>
			{
				bool flag = player.NoCostCheat();
				if (!flag)
				{
					flag = true;
					foreach (var (prefab, num2) in ShipUpgrades.CostOf(now, next))
					{
						if (Have(player, prefab, out ItemDrop _) < num2)
						{
							flag = false;
						}
					}
				}
				if (flag)
				{
					if (!player.NoCostCheat())
					{
						foreach (var (prefab2, amount) in ShipUpgrades.CostOf(now, next))
						{
							Have(player, prefab2, out ItemDrop item2);
							if (item2 != null)
							{
								player.GetInventory().RemoveItem(item2.m_itemData.m_shared.m_name, amount);
							}
						}
					}
					ShipUpgrades.UpgradeTo(player, now, next);
					_selected = new ShipUpgrade(now.Part, now.Variant, next, now.Biome);
				}
				Fill();
			};
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError("The ship upgrade craft failed: " + ex);
		}
	}

	private static void Totals(RectTransform parent, float x, float w, float height, float h)
	{
		Vector2 vector = new Vector2(0f, 1f);
		RectTransform rectTransform = QuestSkin.Inset("Totals", parent, new Vector2(x, 0f - (height - h - 10f)), new Vector2(w, h), 0.42f).rectTransform;
		QuestUi.Label("Heading", rectTransform, vector, vector, new Vector2(12f, -8f), new Vector2(w - 24f, 26f), 20, QuestUi.Orange, TextAnchor.MiddleLeft, outline: true).text = Tr.T("Total bonuses");
		ShipUpgrades.Effects effects = ShipUpgrades.TotalOf(Player.m_localPlayer);
		List<(string, float, string)> list = new List<(string, float, string)>
		{
			(Tr.T("Sailing speed"), effects.SailSpeed, "+"),
			(Tr.T("Sailing manoeuvrability"), effects.SailTurn, "+"),
			(Tr.T("Rowing speed"), effects.OarSpeed, "+"),
			(Tr.T("Rowing manoeuvrability"), effects.OarTurn, "+"),
			(Tr.T("Hitpoints"), effects.Health, "+"),
			(Tr.T("Collision damage taken"), effects.Impact, "-"),
			(Tr.T("Ramming damage"), effects.Ram, "+")
		};
		float num = (w - 36f) * 0.5f;
		for (int i = 0; i < list.Count; i++)
		{
			int num2 = ((i >= 4) ? 1 : 0);
			int num3 = ((i < 4) ? i : (i - 4));
			Text text = QuestUi.Label("Row", rectTransform, vector, vector, new Vector2(12f + (float)num2 * (num + 12f), 0f - (38f + (float)num3 * 24f)), new Vector2(num, 24f), 16, QuestUi.Body, TextAnchor.MiddleLeft, outline: true);
			(string, float, string) tuple = list[i];
			string item = tuple.Item1;
			float item2 = tuple.Item2;
			string item3 = tuple.Item3;
			text.text = item + ": " + ((item2 > 0.0001f) ? ("<color=#" + QuestUi.Hex(Green) + ">" + item3 + Fmt(item2 * 100f) + "%</color>") : "<color=#8a8478>-</color>");
		}
	}

	private static Image Slot(Transform parent, Vector2 pos, float size, Sprite? icon, bool chosen, Action click, ShipUpgrade? scroll)
	{
		Vector2 vector = new Vector2(0.5f, 0.5f);
		Image image = QuestSkin.Inset("Slot", parent, pos, new Vector2(size, size), 0.6f);
		image.raycastTarget = true;
		image.gameObject.AddComponent<LayoutElement>().preferredWidth = size;
		if (icon != null)
		{
			Image image2 = QuestUi.Box("Icon", image.transform, vector, vector, Vector2.zero, new Vector2(size - 8f, size - 8f), Color.white);
			image2.sprite = icon;
			image2.preserveAspect = true;
			image2.raycastTarget = false;
		}
		if (chosen)
		{
			QuestSkin.Frame(image.rectTransform);
		}
		Button button = image.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		button.onClick.AddListener(() =>
		{
			click();
		});
		if (scroll != null && ShipUpgrades.TooltipOf(scroll, out string topic, out string text))
		{
			InventoryGui instance = InventoryGui.instance;
			UITooltip uITooltip = image.gameObject.AddComponent<UITooltip>();
			InventoryGrid inventoryGrid = ((instance != null) ? instance.m_playerGrid : null);
			UITooltip uITooltip2 = ((inventoryGrid != null && inventoryGrid.m_elementPrefab != null) ? inventoryGrid.m_elementPrefab.GetComponent<UITooltip>() : null);
			uITooltip.m_tooltipPrefab = ((uITooltip2 != null) ? uITooltip2.m_tooltipPrefab : null);
			uITooltip.Set(topic, text, (inventoryGrid != null) ? inventoryGrid.m_tooltipAnchor : null);
		}
		return image;
	}

	private static void EmptyMark(Image box, float size)
	{
		Vector2 vector = new Vector2(0.5f, 0.5f);
		QuestUi.Label("Empty", box.transform, vector, vector, Vector2.zero, new Vector2(size, size), (int)(size * 0.4f), new Color(1f, 1f, 1f, 0.25f), TextAnchor.MiddleCenter).text = "-";
	}

	private static string Fmt(float v)
	{
		return v.ToString("0.#", CultureInfo.InvariantCulture);
	}
}
