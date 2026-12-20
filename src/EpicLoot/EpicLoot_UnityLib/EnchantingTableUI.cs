using System;
using System.Collections.Generic;
using EpicLoot.Config;
using EpicLoot.Crafting;
using EpicLoot.CraftingV2;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot_UnityLib;

public class EnchantingTableUI : MonoBehaviour
{
	public GameObject Root;

	public GameObject Scrim;

	public TabHandler TabHandler;

	public GameObject TabScrim;

	[Header("Content")]
	public EnchantingTableUIPanelBase[] Panels;

	[Header("Audio")]
	public AudioSource Audio;

	public AudioClip TabClickSFX;

	public AudioClip EnchantBonusSFX;

	private const int HiddenGraceFrames = 2;

	private int _hiddenFrames;

	private GameObject[] _gamepadHintContainers = Array.Empty<GameObject>();

	private bool _gamepadHintsShown = true;

	private bool _correctingTab;

	private bool _setUp;

	public EnchantingTable SourceTable { get; private set; }

	public static EnchantingTableUI instance { get; set; }

	public void Awake()
	{
		instance = this;
	}

	public void Start()
	{
		Setup();
	}

	private void Setup()
	{
		if (!_setUp)
		{
			_setUp = true;
			Localization.instance.Localize(transform);
			EnchantingUIController.SetupUIAudioSource(Audio);
			EnchantingUIAugaFixup.AugaFixup(this);
			SetupTabs();
			CollectGamepadHints();
		}
	}

	public static void PrepareForWorld()
	{
		if (instance != null || ZNetScene.instance == null)
		{
			return;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab("piece_enchantingtable");
		EnchantingTable enchantingTable = ((prefab != null) ? prefab.GetComponent<EnchantingTable>() : null);
		if (enchantingTable == null || enchantingTable.EnchantingUIPrefab == null)
		{
			return;
		}
		try
		{
			CreateUI(enchantingTable.EnchantingUIPrefab);
			if (!(instance == null))
			{
				instance.Setup();
				instance.SelectStartingTab();
			}
		}
		catch (Exception arg)
		{
			Debug.LogError($"[EpicLoot] Could not prepare the enchanting table window: {arg}");
		}
		finally
		{
			if (instance != null)
			{
				instance.Root.SetActive(value: false);
				instance.Scrim.SetActive(value: false);
				instance._hiddenFrames = 3;
			}
		}
	}

	private void SelectStartingTab()
	{
		int count = TabHandler.m_tabs.Count;
		int num = Math.Max(0, TabHandler.m_tabs.FindIndex((TabHandler.Tab tab) => tab.m_default));
		for (int num2 = 0; num2 < count; num2++)
		{
			int index = (num + num2) % count;
			if (IsTabAvailable(index))
			{
				TabHandler.SetActiveTab(index, forceSelect: true, invokeOnClick: false);
				break;
			}
		}
	}

	private static void CreateUI(GameObject enchantingUIPrefab)
	{
		if (!(StoreGui.instance == null))
		{
			Transform parent = StoreGui.instance.transform.parent;
			int siblingIndex = StoreGui.instance.transform.GetSiblingIndex() + 1;
			ScrollRect[] componentsInChildren = enchantingUIPrefab.GetComponentsInChildren<ScrollRect>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].scrollSensitivity = 800f;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(enchantingUIPrefab, parent);
			gameObject.transform.SetSiblingIndex(siblingIndex);
			Transform transform = StoreGui.instance.m_rootPanel.transform.Find("border (1)");
			Transform transform2 = gameObject.transform.Find("Panel");
			if ((transform != null) & (transform2 != null))
			{
				Image component = transform.GetComponent<Image>();
				transform2.GetComponent<Image>().material = component.material;
			}
		}
	}

	private void SetupTabs()
	{
		foreach (TabHandler.Tab tab in TabHandler.m_tabs)
		{
			tab.m_onClick.AddListener(PlayTabSelectSFX);
			FeatureStatus component = tab.m_button.gameObject.GetComponent<FeatureStatus>();
			if (component != null)
			{
				component.Refresh();
			}
		}
		TabHandler.m_gamepadInput = true;
		TabHandler.m_gamepadNavigateLeft = "JoyLTrigger";
		TabHandler.m_gamepadNavigateRight = "JoyRTrigger";
		TabHandler.m_tabKeyInput = false;
		if (TabScrim != null && !TabHandler.m_blockingElements.Contains(TabScrim))
		{
			TabHandler.m_blockingElements.Add(TabScrim);
		}
		TabHandler.ActiveTabChanged += OnActiveTabChanged;
		SortTabsIntoVisualOrder();
		RefreshTabActivation();
	}

	private void SortTabsIntoVisualOrder()
	{
		TabHandler.Tab tab = ((TabHandler.m_selected >= 0 && TabHandler.m_selected < TabHandler.m_tabs.Count) ? TabHandler.m_tabs[TabHandler.m_selected] : null);
		TabHandler.m_tabs.Sort((TabHandler.Tab a, TabHandler.Tab b) => GetTabSiblingIndex(a).CompareTo(GetTabSiblingIndex(b)));
		if (tab != null)
		{
			TabHandler.m_selected = TabHandler.m_tabs.IndexOf(tab);
		}
	}

	private static int GetTabSiblingIndex(TabHandler.Tab tab)
	{
		if (!(tab.m_button != null))
		{
			return int.MaxValue;
		}
		return tab.m_button.transform.GetSiblingIndex();
	}

	private void RefreshTabActivation()
	{
		EnchantingUIController.TabActivation(this);
		if (TabHandler != null)
		{
			OnActiveTabChanged(TabHandler.GetActiveTab());
			PositionTabHints();
		}
	}

	private void PositionTabHints()
	{
		Transform transform = Root.transform.Find("TabGamepadHints");
		if (transform == null || !Root.activeInHierarchy)
		{
			return;
		}
		RectTransform rectTransform = transform.Find("LTrigger") as RectTransform;
		RectTransform rectTransform2 = transform.Find("RTrigger") as RectTransform;
		RectTransform rectTransform3 = (RectTransform)TabHandler.transform;
		RectTransform rectTransform4 = null;
		RectTransform rectTransform5 = null;
		foreach (RectTransform item in rectTransform3)
		{
			if (item.gameObject.activeSelf)
			{
				if (rectTransform4 == null)
				{
					rectTransform4 = item;
				}
				rectTransform5 = item;
			}
		}
		if (!(rectTransform == null) && !(rectTransform2 == null) && !(rectTransform5 == null))
		{
			LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform3);
			float y = transform.InverseTransformPoint(rectTransform4.TransformPoint(0f, rectTransform4.rect.yMax, 0f)).y;
			float y2 = transform.InverseTransformPoint(rectTransform5.TransformPoint(0f, rectTransform5.rect.yMin, 0f)).y;
			Vector3 localPosition = rectTransform2.localPosition;
			localPosition.y = y2 + (y - rectTransform.localPosition.y);
			rectTransform2.localPosition = localPosition;
		}
	}

	private void OnActiveTabChanged(int index)
	{
		if (_correctingTab || TabHandler == null || index < 0 || index >= TabHandler.m_tabs.Count || IsTabAvailable(index))
		{
			return;
		}
		int num = ((!ZInput.GetButtonDown(TabHandler.m_gamepadNavigateLeft)) ? 1 : (-1));
		int count = TabHandler.m_tabs.Count;
		for (int i = 1; i < count; i++)
		{
			int index2 = ((index + i * num) % count + count) % count;
			if (IsTabAvailable(index2))
			{
				_correctingTab = true;
				try
				{
					TabHandler.SetActiveTab(index2, forceSelect: false, Root.activeSelf);
					break;
				}
				finally
				{
					_correctingTab = false;
				}
			}
		}
	}

	private bool IsTabAvailable(int index)
	{
		TabHandler.Tab tab = TabHandler.m_tabs[index];
		if (tab.m_button != null)
		{
			return tab.m_button.gameObject.activeSelf;
		}
		return false;
	}

	private void CollectGamepadHints()
	{
		List<GameObject> list = new List<GameObject>();
		Transform[] componentsInChildren = Root.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			if (transform.name == "GamepadHints" || transform.name == "TabGamepadHints")
			{
				list.Add(transform.gameObject);
			}
		}
		_gamepadHintContainers = list.ToArray();
		RefreshGamepadHints();
	}

	private void RefreshGamepadHints()
	{
		bool flag = ZInput.IsGamepadActive();
		if (flag == _gamepadHintsShown)
		{
			return;
		}
		_gamepadHintsShown = flag;
		GameObject[] gamepadHintContainers = _gamepadHintContainers;
		foreach (GameObject gameObject in gamepadHintContainers)
		{
			if (gameObject != null)
			{
				gameObject.SetActive(flag);
			}
		}
	}

	public static void Show(EnchantingTable source)
	{
		if (instance == null)
		{
			CreateUI(source.EnchantingUIPrefab);
		}
		if (instance == null)
		{
			Debug.LogError("Enchanting Table UI not setup properly!");
			return;
		}
		instance.SourceTable = source;
		InventoryManagement.ActiveStash = source.Stash;
		if (ELConfig.AutoDepositMaterials.Value && source.Stash != null && source.Stash.CanDeposit && source.Stash.HasAccess())
		{
			source.Stash.DepositAll();
		}
		if (instance.Root.activeSelf)
		{
			instance.Root.SetActive(value: false);
		}
		instance.Root.SetActive(value: true);
		instance.Scrim.SetActive(value: true);
		instance.PositionTabHints();
		instance.SourceTable.Refresh();
		EnchantingTableUIPanelBase[] panels = instance.Panels;
		for (int i = 0; i < panels.Length; i++)
		{
			panels[i].DeselectAll();
		}
	}

	public static void Hide()
	{
		if (!(instance == null))
		{
			instance.Root.SetActive(value: false);
			instance.Scrim.SetActive(value: false);
			instance.SourceTable = null;
			InventoryManagement.ActiveStash = null;
		}
	}

	public static bool IsVisible()
	{
		if (instance != null)
		{
			if (instance._hiddenFrames > 2)
			{
				if (instance.Root != null)
				{
					return instance.Root.activeSelf;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	public void Update()
	{
		if (Root == null)
		{
			return;
		}
		if (!Root.activeSelf)
		{
			_hiddenFrames++;
			return;
		}
		_hiddenFrames = 0;
		RefreshGamepadHints();
		if (Player.m_localPlayer == null)
		{
			Hide();
		}
		else
		{
			if ((Chat.instance != null && Chat.instance.HasFocus()) || Console.IsVisible() || Menu.IsVisible() || (TextViewer.instance != null && TextViewer.instance.IsVisible()) || Player.m_localPlayer.InCutscene() || CraftSuccessDialog.ClosedByInputJustNow || (!ZInput.GetButtonDown("JoyButtonB") && !ZInput.GetKeyDown(KeyCode.Escape) && !ZInput.GetKeyDown(KeyCode.Tab)))
			{
				return;
			}
			ZInput.ResetButtonStatus("JoyButtonB");
			ZInput.ResetButtonStatus("JoyJump");
			bool flag = false;
			EnchantingTableUIPanelBase[] panels = Panels;
			foreach (EnchantingTableUIPanelBase enchantingTableUIPanelBase in panels)
			{
				if (enchantingTableUIPanelBase.isActiveAndEnabled && enchantingTableUIPanelBase.CanCancel())
				{
					enchantingTableUIPanelBase.Cancel();
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				Hide();
			}
		}
	}

	public static void UpdateTabActivation()
	{
		instance?.RefreshTabActivation();
	}

	public static void UpdateUpgradeActivation()
	{
		UpdateTabActivation();
	}

	public void LockTabs()
	{
		TabScrim.SetActive(value: true);
	}

	public void UnlockTabs()
	{
		TabScrim.SetActive(value: false);
	}

	public void PlayTabSelectSFX()
	{
		Audio.PlayOneShot(TabClickSFX);
	}

	public void PlayEnchantBonusSFX()
	{
		Audio.PlayOneShot(EnchantBonusSFX);
	}
}
