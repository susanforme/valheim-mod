using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HypnoCode.Crafting;

internal static class Tabs
{
	private sealed class Set
	{
		internal StationDef Def;

		internal GameObject[] Tab;

		internal GameObject[] Plate;

		internal GameObject[] Glow;

		internal Image[] Icon;

		internal GameObject Extra;

		internal TMP_Text ExtraText;
	}

	[HarmonyPatch(typeof(InventoryGui), "Awake")]
	internal static class HomePatch
	{
		private static void Postfix(InventoryGui __instance)
		{
			RememberHome(__instance);
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Hide")]
	internal static class HidePatch
	{
		private static void Postfix()
		{
			RestoreTabs();
			if (Tabs.shownExtra != null)
			{
				StationDef shownExtra = Tabs.shownExtra;
				Tabs.shownExtra = null;
				if (shownExtra.ExtraWindow != null)
				{
					shownExtra.ExtraWindow(obj: false);
				}
			}
		}
	}

	[DefaultExecutionOrder(32000)]
	internal sealed class Controller : MonoBehaviour
	{
		private void LateUpdate()
		{
			if (gui == null)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
			else if (gui.m_crafting != null && gui.m_crafting.gameObject.activeInHierarchy)
			{
				Follow();
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Show")]
	internal static class ShowPatch
	{
		private static void Postfix(InventoryGui __instance)
		{
			Ensure(__instance);
		}
	}

	private const float Step = 80f;

	private static InventoryGui gui;

	private static readonly List<Set> Sets = new List<Set>();

	private static readonly Dictionary<string, int> Open = new Dictionary<string, int>();

	private static bool failed;

	private static bool tabsHidden;

	private static readonly MethodInfo UpdatePanel = AccessTools.Method(typeof(InventoryGui), "UpdateCraftingPanel", new Type[1] { typeof(bool) });

	private static InventoryGui homeOf;

	private static Vector2 buttonHome;

	private static Vector2 plateHome;

	private static Vector3 buttonScale;

	private static Vector3 plateScale;

	private static bool? povHere;

	private static bool hooked;

	private static StationDef openExtra;

	private static StationDef shownExtra;

	private static bool craftWas;

	private static bool upgradeWas;

	private const float ExtraWidth = 104f;

	private const float ExtraGap = 8f;

	private static readonly Color Lit = new Color(1f, 0.63f, 0.235f, 1f);

	private static readonly Color Dim = new Color(0.98f, 0.95f, 0.9f, 1f);

	private static readonly Dictionary<RectTransform, Vector2[]> Origin = new Dictionary<RectTransform, Vector2[]>();

	private static bool upgradeHidden;

	private static Controller host;

	private static bool UnderWindow
	{
		get
		{
			if (!povHere.HasValue)
			{
				povHere = AppDomain.CurrentDomain.GetAssemblies().Any((Assembly a) => a.GetName().Name == "PathOfValheiman");
			}
			return povHere.Value;
		}
	}

	internal static int OpenPage(StationDef def)
	{
		if (!Open.TryGetValue(def.Name, out var value))
		{
			return def.DefaultPage;
		}
		return Mathf.Clamp(value, 0, Math.Max(0, def.Pages.Length - 1));
	}

	internal static bool Shows(StationDef def, Recipe recipe)
	{
		if (recipe == null || recipe.m_craftingStation == null || recipe.m_craftingStation.m_name != def.Name || def.Pages.Length == 0)
		{
			return false;
		}
		return def.Pages[OpenPage(def)].Has(recipe);
	}

	internal static void Ensure(InventoryGui window)
	{
		if (window == null || window.m_crafting == null || window.m_repairButton == null || window.m_repairPanel == null || (gui == window && (failed || Sets.Count > 0)))
		{
			return;
		}
		Destroy();
		gui = window;
		failed = false;
		try
		{
			foreach (StationDef item in Stations.All)
			{
				if (item.Pages.Length != 0)
				{
					Sets.Add(Build(window, item));
				}
			}
			if (Sets.Count > 0 && host == null)
			{
				host = new GameObject("HC_TabsHost").AddComponent<Controller>();
			}
			Follow();
		}
		catch (Exception ex)
		{
			failed = true;
			if (Stations.Log != null)
			{
				Stations.Log.LogError("The station tabs could not be built: " + ex);
			}
		}
	}

	private static void RememberHome(InventoryGui window)
	{
		if (!(window == null) && !(homeOf == window) && !(window.m_repairButton == null) && !(window.m_repairPanel == null))
		{
			homeOf = window;
			RectTransform rectTransform = (RectTransform)window.m_repairButton.transform;
			RectTransform rectTransform2 = (RectTransform)window.m_repairPanel;
			buttonHome = rectTransform.anchoredPosition;
			buttonScale = rectTransform.localScale;
			plateHome = rectTransform2.anchoredPosition;
			plateScale = rectTransform2.localScale;
		}
	}

	private static void PlaceUnder(RectTransform tab, int i)
	{
		RectTransform rectTransform = gui.m_crafting.Find("Bkg") as RectTransform;
		if (rectTransform == null)
		{
			rectTransform = gui.m_crafting;
		}
		Vector3[] array = new Vector3[4];
		Vector3[] array2 = new Vector3[4];
		rectTransform.GetWorldCorners(array);
		tab.GetWorldCorners(array2);
		float x = rectTransform.lossyScale.x;
		tab.position += new Vector3(array[0].x + 80f * (float)i * x - array2[0].x, array[0].y - 8f * x - array2[1].y, 0f);
	}

	private static void Destroy()
	{
		foreach (Set set in Sets)
		{
			for (int i = 0; i < set.Tab.Length; i++)
			{
				if (set.Tab[i] != null)
				{
					UnityEngine.Object.Destroy(set.Tab[i]);
				}
				if (set.Plate[i] != null)
				{
					UnityEngine.Object.Destroy(set.Plate[i]);
				}
			}
		}
		Sets.Clear();
		tabsHidden = false;
		Origin.Clear();
		gui = null;
	}

	private static bool Keep(Component c)
	{
		if (!(c is Graphic) && !(c is Selectable) && !(c is Mask) && !(c is RectMask2D) && !(c is LayoutGroup) && !(c is ContentSizeFitter) && !(c is LayoutElement) && !(c is BaseMeshEffect))
		{
			return c is UITooltip;
		}
		return true;
	}

	private static GameObject Clone(GameObject source, Transform parent, string name)
	{
		GameObject gameObject = new GameObject("HC_TabHolder");
		gameObject.SetActive(value: false);
		GameObject gameObject2 = UnityEngine.Object.Instantiate(source, gameObject.transform, worldPositionStays: false);
		gameObject2.name = name;
		foreach (MonoBehaviour item in gameObject2.GetComponentsInChildren<MonoBehaviour>(includeInactive: true).ToList())
		{
			if (item != null && !Keep(item))
			{
				UnityEngine.Object.DestroyImmediate(item);
			}
		}
		gameObject2.transform.SetParent(parent, worldPositionStays: false);
		UnityEngine.Object.Destroy(gameObject);
		return gameObject2;
	}

	private static Set Build(InventoryGui window, StationDef def)
	{
		int num = def.Pages.Length;
		Set set = new Set
		{
			Def = def,
			Tab = new GameObject[num],
			Plate = new GameObject[num],
			Glow = new GameObject[num],
			Icon = new Image[num]
		};
		RememberHome(window);
		for (int i = 0; i < num; i++)
		{
			Page page = def.Pages[i];
			GameObject gameObject = Clone(window.m_repairPanel.gameObject, window.m_crafting, "HC_TabPlate_" + def.Name + i);
			gameObject.transform.localScale = plateScale;
			gameObject.SetActive(value: false);
			set.Plate[i] = gameObject;
			gameObject.transform.SetSiblingIndex(window.m_repairPanel.GetSiblingIndex());
			GameObject gameObject2 = Clone(window.m_repairButton.gameObject, window.m_crafting, "HC_Tab_" + def.Name + i);
			gameObject2.transform.localScale = buttonScale;
			gameObject2.SetActive(value: false);
			set.Tab[i] = gameObject2;
			Image component = gameObject2.GetComponent<Image>();
			if (component != null)
			{
				component.color = Color.white;
			}
			Button component2 = gameObject2.GetComponent<Button>();
			if (component2 != null)
			{
				component2.interactable = true;
				component2.onClick = new Button.ButtonClickedEvent();
				int which = i;
				component2.onClick.AddListener(() =>
				{
					Choose(def, which);
				});
			}
			string[] array = new string[3] { "gamepad_hint", "Selected", "Text" };
			foreach (string n in array)
			{
				Transform transform = gameObject2.transform.Find(n);
				if (transform != null)
				{
					transform.gameObject.SetActive(value: false);
				}
			}
			Transform transform2 = gameObject2.transform.Find("Image");
			if (transform2 != null)
			{
				RectTransform rectTransform = (RectTransform)transform2;
				Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0.5f, 0.5f));
				rectTransform.anchorMin = anchorMin;
				rectTransform.anchoredPosition = Vector2.zero;
				rectTransform.sizeDelta = new Vector2(46f, 46f);
				Image component3 = transform2.GetComponent<Image>();
				if (component3 != null)
				{
					Sprite sprite;
					if (page.Icon == null)
					{
						sprite = null;
					}
					else
					{
						sprite = (page.AsIs ? page.Icon() : Icons.WhiteOf(page.Icon()));
					}
					component3.sprite = sprite;
					component3.type = Image.Type.Simple;
					component3.preserveAspect = true;
					component3.color = Color.white;
					component3.raycastTarget = false;
					set.Icon[i] = component3;
				}
			}
			Transform transform3 = gameObject2.transform.Find("Glow");
			set.Glow[i] = ((transform3 != null) ? transform3.gameObject : null);
			UITooltip component4 = gameObject2.GetComponent<UITooltip>();
			if (component4 != null)
			{
				component4.m_topic = page.Topic();
				component4.m_text = page.Text();
			}
		}
		if (def.ExtraTab != null && window.m_tabUpgrade != null)
		{
			GameObject gameObject3 = Clone(window.m_tabUpgrade.gameObject, window.m_crafting, "HC_ExtraTab_" + def.Name);
			gameObject3.SetActive(value: false);
			set.Extra = gameObject3;
			Button component5 = gameObject3.GetComponent<Button>();
			if (component5 != null)
			{
				component5.interactable = true;
				component5.onClick = new Button.ButtonClickedEvent();
				component5.onClick.AddListener(() =>
				{
					PressExtra(def);
				});
			}
			string[] array = new string[2] { "gamepad_hint", "Selected" };
			foreach (string n2 in array)
			{
				Transform transform4 = gameObject3.transform.Find(n2);
				if (transform4 != null)
				{
					transform4.gameObject.SetActive(value: false);
				}
			}
			Transform transform5 = gameObject3.transform.Find("Text");
			if (transform5 != null)
			{
				transform5.gameObject.SetActive(value: true);
				set.ExtraText = transform5.GetComponent<TMP_Text>();
				if (set.ExtraText != null)
				{
					set.ExtraText.text = def.ExtraTab();
				}
			}
			Transform transform6 = gameObject3.transform.Find("Glow");
			if (transform6 != null)
			{
				transform6.gameObject.SetActive(value: false);
			}
			if (!hooked)
			{
				hooked = true;
				if (window.m_tabCraft != null)
				{
					window.m_tabCraft.onClick.AddListener(CloseExtra);
				}
				if (window.m_tabUpgrade != null)
				{
					window.m_tabUpgrade.onClick.AddListener(CloseExtra);
				}
			}
		}
		return set;
	}

	private static void PressExtra(StationDef def)
	{
		if (!(gui == null) && openExtra != def)
		{
			if (openExtra == null)
			{
				craftWas = gui.m_tabCraft.interactable;
				upgradeWas = gui.m_tabUpgrade.interactable;
			}
			openExtra = def;
			gui.m_tabCraft.interactable = true;
			gui.m_tabUpgrade.interactable = true;
			ClickSound();
		}
	}

	private static void CloseExtra()
	{
		if (openExtra != null)
		{
			openExtra = null;
		}
	}

	private static void RestoreTabs()
	{
		if (gui != null && openExtra != null)
		{
			gui.m_tabCraft.interactable = craftWas;
			gui.m_tabUpgrade.interactable = upgradeWas;
		}
		openExtra = null;
	}

	private static float PlaceExtra(Set set, bool inPlaceOfUpgrade)
	{
		RectTransform crafting = gui.m_crafting;
		RectTransform rectTransform = (RectTransform)gui.m_tabUpgrade.transform;
		Vector3 vector = crafting.InverseTransformPoint(rectTransform.position);
		float num = vector.x + crafting.rect.width * crafting.pivot.x;
		float y = vector.y - crafting.rect.height * (1f - crafting.pivot.y);
		RectTransform rectTransform2 = (RectTransform)set.Extra.transform;
		Vector2 anchorMin = (rectTransform2.anchorMax = new Vector2(0f, 1f));
		rectTransform2.anchorMin = anchorMin;
		rectTransform2.pivot = new Vector2(0f, 0.5f);
		float num2 = num - rectTransform.rect.width * rectTransform.pivot.x;
		rectTransform2.anchoredPosition = (inPlaceOfUpgrade ? new Vector2(num2, y) : new Vector2(num2 + rectTransform.rect.width + 8f, y));
		float num3 = 104f;
		if (set.ExtraText != null)
		{
			num3 = Mathf.Max(104f, set.ExtraText.GetPreferredValues(set.ExtraText.text).x + 36f);
		}
		rectTransform2.sizeDelta = new Vector2(num3, rectTransform.rect.height);
		if (set.ExtraText != null)
		{
			set.ExtraText.color = ((openExtra == set.Def) ? Lit : Dim);
		}
		if (!inPlaceOfUpgrade)
		{
			return num3 + 8f;
		}
		return num3 - rectTransform.rect.width;
	}

	private static void MakeRoomForSearch(float shift)
	{
		string[] array = new string[2] { "SBQ_SearchButton", "SBQ_Search" };
		foreach (string text in array)
		{
			RectTransform rectTransform = gui.m_crafting.Find(text) as RectTransform;
			if (!(rectTransform == null))
			{
				if (!Origin.TryGetValue(rectTransform, out var value))
				{
					Dictionary<RectTransform, Vector2[]> origin = Origin;
					Vector2[] array2 = new Vector2[2] { rectTransform.anchoredPosition, rectTransform.sizeDelta };
					value = array2;
					origin[rectTransform] = array2;
				}
				bool flag = text == "SBQ_Search";
				float x = (flag ? Mathf.Max(60f, value[1].x - shift) : value[1].x);
				rectTransform.anchoredPosition = value[0] + new Vector2(shift, 0f);
				if (flag)
				{
					rectTransform.sizeDelta = new Vector2(x, value[1].y);
				}
			}
		}
	}

	private static void MakeRoomForPovTabs(RectTransform extra)
	{
		Transform parent = gui.m_tabUpgrade.transform.parent;
		if (parent == null)
		{
			return;
		}
		Vector3[] array = new Vector3[4];
		float num = 8f * extra.lossyScale.x;
		extra.GetWorldCorners(array);
		float num2 = array[2].x + num;
		string[] array2 = new string[2] { "PT_TabSalvage", "PT_TabEnchant" };
		foreach (string n in array2)
		{
			RectTransform rectTransform = parent.Find(n) as RectTransform;
			if (!(rectTransform == null) && rectTransform.gameObject.activeSelf)
			{
				rectTransform.GetWorldCorners(array);
				float num3 = num2 - array[0].x;
				if (num3 > 0.5f)
				{
					rectTransform.position += new Vector3(num3, 0f, 0f);
				}
				num2 = array[2].x + Mathf.Max(0f, num3) + num;
			}
		}
	}

	private static void FollowExtra(StationDef at)
	{
		float shift = 0f;
		bool flag = false;
		foreach (Set set in Sets)
		{
			if (!(set.Extra == null))
			{
				bool flag2 = at != null && set.Def == at && (set.Def.ExtraTabPage < 0 || OpenPage(set.Def) == set.Def.ExtraTabPage);
				if (set.Extra.activeSelf != flag2)
				{
					set.Extra.SetActive(flag2);
				}
				if (flag2)
				{
					bool flag3 = set.Def.ExtraTabPage >= 0;
					flag |= flag3;
					shift = PlaceExtra(set, flag3);
					MakeRoomForPovTabs((RectTransform)set.Extra.transform);
				}
			}
		}
		if (flag != upgradeHidden && gui.m_tabUpgrade != null)
		{
			upgradeHidden = flag;
			if (flag && openExtra == null && !gui.m_tabUpgrade.interactable)
			{
				gui.OnTabCraftPressed();
			}
			gui.m_tabUpgrade.gameObject.SetActive(!flag);
		}
		else if (upgradeHidden && gui.m_tabUpgrade != null && gui.m_tabUpgrade.gameObject.activeSelf)
		{
			gui.m_tabUpgrade.gameObject.SetActive(value: false);
		}
		if (at != null || Origin.Count > 0)
		{
			MakeRoomForSearch(shift);
		}
		if (openExtra != null && (at != openExtra || !InventoryGui.IsVisible()))
		{
			RestoreTabs();
		}
		StationDef stationDef = ((openExtra != null && openExtra.ExtraWindow != null && at == openExtra && InventoryGui.IsVisible()) ? openExtra : null);
		if (stationDef != shownExtra)
		{
			StationDef stationDef2 = shownExtra;
			shownExtra = stationDef;
			if (stationDef2 != null && stationDef2.ExtraWindow != null)
			{
				stationDef2.ExtraWindow(obj: false);
			}
			stationDef?.ExtraWindow(obj: true);
		}
	}

	private static void Choose(StationDef def, int page)
	{
		if (openExtra == def)
		{
			RestoreTabs();
		}
		if (OpenPage(def) == page)
		{
			if (gui != null && UpdatePanel != null)
			{
				UpdatePanel.Invoke(gui, new object[1] { false });
			}
			return;
		}
		Open[def.Name] = page;
		ClickSound();
		if (gui != null && UpdatePanel != null)
		{
			UpdatePanel.Invoke(gui, new object[1] { false });
		}
	}

	private static void ClickSound()
	{
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("sfx_gui_button") : null);
		if (gameObject != null && Utils.GetMainCamera() != null)
		{
			UnityEngine.Object.Instantiate(gameObject, Utils.GetMainCamera().transform.position, Quaternion.identity);
		}
	}

	internal static void Follow()
	{
		if (gui == null || gui.m_repairButton == null || gui.m_repairPanel == null)
		{
			return;
		}
		Stations.Ours(Player.m_localPlayer, out var def);
		// Leaving a trader station needs one cleanup pass. Ordinary inventories
		// have no trader controls to align on subsequent frames.
		if (def == null && tabsHidden && openExtra == null && shownExtra == null && !upgradeHidden && Origin.Count == 0) return;
		tabsHidden = false;
		foreach (Set set in Sets)
		{
			bool flag = def != null && set.Def == def;
			int num = OpenPage(set.Def);
			for (int i = 0; i < set.Tab.Length; i++)
			{
				if (set.Tab[i] == null || set.Plate[i] == null)
				{
					continue;
				}
				if (set.Tab[i].activeSelf != flag)
				{
					set.Tab[i].SetActive(flag);
				}
				bool flag2 = flag && !UnderWindow;
				if (set.Plate[i].activeSelf != flag2)
				{
					set.Plate[i].SetActive(flag2);
				}
				if (flag)
				{
					if (UnderWindow)
					{
						PlaceUnder((RectTransform)set.Tab[i].transform, i);
					}
					else
					{
						((RectTransform)set.Tab[i].transform).anchoredPosition = buttonHome + new Vector2(0f, -80f * (float)i);
						((RectTransform)set.Plate[i].transform).anchoredPosition = plateHome + new Vector2(0f, -80f * (float)i);
					}
					bool flag3 = num == i;
					if (set.Glow[i] != null && set.Glow[i].activeSelf != flag3)
					{
						set.Glow[i].SetActive(flag3);
					}
					if (set.Icon[i] != null)
					{
						set.Icon[i].color = (flag3 ? Color.white : new Color(1f, 1f, 1f, 0.5f));
					}
				}
			}
		}
		if (!UnderWindow && def != null && def.Pages.Length != 0)
		{
			MakeRoomForSortTab(def.Pages.Length);
		}
		FollowExtra(def);
		tabsHidden = def == null;
	}

	private static void MakeRoomForSortTab(int tabs)
	{
		string[] array = new string[3] { "SBQ_Tab", "SBQ_Plate", "SBQ_Menu" };
		foreach (string n in array)
		{
			RectTransform rectTransform = gui.m_crafting.Find(n) as RectTransform;
			if (rectTransform != null && rectTransform.gameObject.activeInHierarchy)
			{
				rectTransform.anchoredPosition += new Vector2(0f, -80f * (float)tabs);
			}
		}
	}
}
