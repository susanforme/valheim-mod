using System.Collections.Generic;
using HypnoCode.Dungeons;
using UnityEngine;
using UnityEngine.UI;

namespace HypnoCode.Pack;

internal sealed class PackBar
{
	private sealed class Slot
	{
		internal PackAction Action;

		internal GameObject Root;

		internal Image Icon;

		internal UITooltip Tip;
	}

	private const float Side = 40f;

	private const float Gap = 4f;

	private const float Picture = 34f;

	private const float Lift = 56f;

	private GameObject root;

	private RectTransform rect;

	private readonly List<Slot> slots = new List<Slot>();

	private Sprite mount;

	private Sprite unmount;

	private static readonly Vector3[] corners = new Vector3[4];

	internal static PackBar Make(Hud hud)
	{
		PackBar packBar = new PackBar();
		packBar.root = new GameObject("td_juki_bar", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(Image));
		packBar.root.transform.SetParent(hud.m_rootObject.transform, worldPositionStays: false);
		packBar.rect = (RectTransform)packBar.root.transform;
		packBar.rect.pivot = new Vector2(0f, 0f);
		Canvas component = packBar.root.GetComponent<Canvas>();
		component.overrideSorting = true;
		component.sortingOrder = 650;
		Image component2 = packBar.root.GetComponent<Image>();
		component2.color = Color.clear;
		component2.raycastTarget = false;
		packBar.mount = PackItems.Picture("juki_bar_mount");
		packBar.unmount = PackItems.Picture("juki_bar_unmount");
		packBar.Add(PackAction.Return, PackItems.Picture("juki_bar_return"));
		packBar.Add(PackAction.Call, PackItems.Picture("juki_bar_call"));
		packBar.Add(PackAction.Stop, PackItems.Picture("juki_bar_stop"));
		packBar.Add(PackAction.Bags, PackItems.Picture("juki_bar_eq"));
		packBar.Add(PackAction.Mount, packBar.mount);
		packBar.root.SetActive(value: false);
		return packBar;
	}

	private static void Dress(Image slot)
	{
		HotkeyBar hotkeyBar = ((Hud.instance != null) ? Hud.instance.m_rootObject.GetComponentInChildren<HotkeyBar>(includeInactive: true) : null);
		Image image = ((hotkeyBar != null && hotkeyBar.m_elementPrefab != null) ? hotkeyBar.m_elementPrefab.GetComponent<Image>() : null);
		if (image != null && image.color.a > 0.1f)
		{
			slot.sprite = image.sprite;
			slot.type = image.type;
			slot.material = image.material;
			slot.color = image.color;
			slot.pixelsPerUnitMultiplier = image.pixelsPerUnitMultiplier;
		}
		else
		{
			slot.color = new Color(0f, 0f, 0f, 0.45f);
		}
	}

	private void Add(PackAction action, Sprite picture)
	{
		Slot slot = new Slot();
		slot.Action = action;
		slot.Root = new GameObject(action.ToString(), typeof(RectTransform), typeof(Image), typeof(Button));
		Slot slot2 = slot;
		slot2.Root.transform.SetParent(root.transform, worldPositionStays: false);
		RectTransform rectTransform = (RectTransform)slot2.Root.transform;
		Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0f, 0.5f));
		rectTransform.anchorMin = anchorMin;
		rectTransform.pivot = new Vector2(0f, 0.5f);
		rectTransform.sizeDelta = new Vector2(40f, 40f);
		Dress(slot2.Root.GetComponent<Image>());
		GameObject gameObject = new GameObject("icon", typeof(RectTransform), typeof(Image));
		gameObject.transform.SetParent(slot2.Root.transform, worldPositionStays: false);
		((RectTransform)gameObject.transform).sizeDelta = new Vector2(34f, 34f);
		slot2.Icon = gameObject.GetComponent<Image>();
		slot2.Icon.sprite = picture;
		slot2.Icon.raycastTarget = false;
		Button component = slot2.Root.GetComponent<Button>();
		component.targetGraphic = slot2.Icon;
		Navigation navigation = component.navigation;
		navigation.mode = Navigation.Mode.None;
		component.navigation = navigation;
		component.onClick.AddListener(() =>
		{
			if (Player.m_localPlayer != null)
			{
				Do(Player.m_localPlayer, action);
			}
		});
		slot2.Root.AddComponent<PackRightClick>().Action = action;
		slots.Add(slot2);
	}

	private static void Hint(Slot slot, bool riding)
	{
		if (slot.Tip == null)
		{
			InventoryGui instance = InventoryGui.instance;
			GameObject gameObject = ((instance != null && instance.m_playerGrid != null) ? instance.m_playerGrid.m_elementPrefab : null);
			UITooltip uITooltip = ((gameObject != null) ? gameObject.GetComponentInChildren<UITooltip>(includeInactive: true) : null);
			if (uITooltip == null || uITooltip.m_tooltipPrefab == null)
			{
				return;
			}
			slot.Tip = slot.Root.AddComponent<UITooltip>();
			slot.Tip.m_tooltipPrefab = uITooltip.m_tooltipPrefab;
		}
		string text;
		if (slot.Action != PackAction.Return)
		{
			if (slot.Action == PackAction.Call)
			{
				text = "$td_juki_follow";
			}
			else if (slot.Action == PackAction.Stop)
			{
				text = "$td_juki_stop";
			}
			else if (slot.Action == PackAction.Bags)
			{
				text = "$td_juki_equipment";
			}
			else
			{
				text = (riding ? "$td_juki_unmount" : "$td_juki_mount");
			}
		}
		else
		{
			text = "$td_juki_return";
		}
		if (slot.Tip.m_topic != text)
		{
			slot.Tip.Set(text, "");
		}
	}

	internal void Tick(Player player)
	{
		if (root == null)
		{
			return;
		}
		ItemDrop.ItemData itemData = PackItem.Active(player);
		bool flag = itemData != null && !player.IsDead() && !Menu.IsVisible() && !Minimap.IsOpen();
		if (root.activeSelf != flag)
		{
			root.SetActive(flag);
		}
		if (!flag)
		{
			return;
		}
		PackKind packKind = PackKind.Of(itemData);
		PackBeast packBeast = PackBeast.Find(PackItem.Out(itemData));
		bool flag2 = packBeast != null && packBeast.Panicking;
		bool flag3 = player.IsRiding();
		bool flag4 = packBeast != null && packBeast.Wounded;
		bool flag5 = packBeast != null && packBeast.Leaving;
		float num = ((packBeast != null) ? packBeast.DistanceTo(player.transform.position) : float.MaxValue);
		bool flag6 = num <= 2f;
		bool flag7 = num <= packKind.Reach;
		float num2 = 0f;
		foreach (Slot slot in slots)
		{
			bool flag8 = slot.Action != PackAction.Mount || packKind.Saddle;
			if (slot.Root.activeSelf != flag8)
			{
				slot.Root.SetActive(flag8);
			}
			if (flag8)
			{
				bool flag9 = true;
				switch (slot.Action)
				{
				case PackAction.Return:
					flag9 = !flag2 && !flag4 && !flag5 && !flag3 && (packBeast == null || (!packBeast.Ridden && packBeast.Cargo == 0));
					break;
				case PackAction.Call:
				case PackAction.Stop:
					flag9 = !flag2 && !flag5;
					break;
				case PackAction.Bags:
					flag9 = flag7;
					break;
				case PackAction.Mount:
					slot.Icon.sprite = (flag3 ? unmount : mount);
					flag9 = flag3 || (flag6 && !flag2);
					break;
				}
				slot.Icon.color = new Color(1f, 1f, 1f, flag9 ? 0.9f : 0.3f);
				Hint(slot, flag3);
				((RectTransform)slot.Root.transform).anchoredPosition = new Vector2(num2, 0f);
				num2 += 44f;
			}
		}
		rect.sizeDelta = new Vector2(num2 - 4f, 40f);
		Place();
	}

	private void Place()
	{
		RectTransform gpRoot = Hud.instance.m_gpRoot;
		if (gpRoot == null)
		{
			return;
		}
		float num = float.MaxValue;
		float num2 = float.MinValue;
		RectTransform[] componentsInChildren = gpRoot.GetComponentsInChildren<RectTransform>(includeInactive: true);
		foreach (RectTransform rectTransform in componentsInChildren)
		{
			if (!(rectTransform.rect.width <= 0f) && !(rectTransform.rect.height <= 0f))
			{
				rectTransform.GetWorldCorners(corners);
				Vector3[] array = corners;
				for (int j = 0; j < array.Length; j++)
				{
					Vector3 vector = array[j];
					num = Mathf.Min(num, vector.x);
					num2 = Mathf.Max(num2, vector.y);
				}
			}
		}
		if (num == float.MaxValue)
		{
			num = gpRoot.position.x;
			num2 = gpRoot.position.y;
		}
		rect.position = new Vector3(num, num2 + 56f * rect.lossyScale.y, gpRoot.position.z);
	}

	internal static void Do(Player player, PackAction action)
	{
		ItemDrop.ItemData itemData = PackItem.Active(player);
		if (itemData == null)
		{
			return;
		}
		long id = PackItem.Out(itemData);
		PackBeast packBeast = PackBeast.Find(id);
		switch (action)
		{
		case PackAction.Return:
			if (!(packBeast != null) || !packBeast.Wounded)
			{
				if (player.IsRiding() || (packBeast != null && packBeast.Ridden))
				{
					Say(player, "$td_juki_dismount");
				}
				else
				{
					PackNet.Ask(id, "return");
				}
			}
			break;
		case PackAction.Call:
			PackNet.Ask(id, "call");
			break;
		case PackAction.Stop:
			PackNet.Ask(id, "stop");
			break;
		case PackAction.Bags:
			if (packBeast == null)
			{
				Say(player, PackText.T("$td_juki_closer", PackKind.Of(itemData).Reach));
				break;
			}
			if (InventoryGui.IsVisible())
			{
				InventoryGui.instance.Hide();
			}
			packBeast.Open(player);
			break;
		case PackAction.Mount:
		{
			if (player.IsRiding())
			{
				player.StopDoodadControl();
				break;
			}
			if (packBeast == null || packBeast.Kind == null || !packBeast.Kind.Saddle || packBeast.DistanceTo(player.transform.position) > 2f)
			{
				Say(player, PackText.T("$td_juki_closer", 2f));
				break;
			}
			if (packBeast.Panicking)
			{
				Say(player, "$td_juki_panic");
				break;
			}
			Sadle componentInChildren = packBeast.GetComponentInChildren<Sadle>(includeInactive: false);
			if (componentInChildren == null)
			{
				Host.Log.LogWarning("[juki] no saddle on " + packBeast.name);
				break;
			}
			if (InventoryGui.IsVisible())
			{
				InventoryGui.instance.Hide();
			}
			componentInChildren.Interact(player, repeat: false, alt: false);
			break;
		}
		}
	}

	private static void Say(Player player, string text)
	{
		player.Message(MessageHud.MessageType.Center, text);
	}
}
