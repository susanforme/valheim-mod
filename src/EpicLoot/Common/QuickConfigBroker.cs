using System;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace Common;

internal class QuickConfigBroker : MonoBehaviour
{
	internal const string BrokerObjectName = "ModQuickConfigLauncher";

	internal const string BrokerTypeName = "QuickConfigBroker";

	internal const string ButtonObjectName = "ModQuickConfigButton";

	internal const int ContractVersion = 2;

	private const float ButtonW = 150f;

	private const float ButtonH = 38f;

	private const float PanelW = 320f;

	private static QuickConfigBroker Instance;

	private static Harmony harmony;

	private readonly Dictionary<string, Action> entries = new Dictionary<string, Action>(StringComparer.Ordinal);

	private readonly List<string> order = new List<string>();

	private GameObject mainMenuButton;

	private GameObject pauseButton;

	private GameObject listPanel;

	public int BrokerVersion => 2;

	public void Register(string modName, Action openPanel)
	{
		if (!string.IsNullOrEmpty(modName) && openPanel != null)
		{
			if (!entries.ContainsKey(modName))
			{
				order.Add(modName);
			}
			entries[modName] = openPanel;
			RefreshVisibility();
		}
	}

	public void Unregister(string modName)
	{
		if (!string.IsNullOrEmpty(modName))
		{
			if (entries.Remove(modName))
			{
				order.Remove(modName);
			}
			if (listPanel != null)
			{
				CloseList();
			}
			RefreshVisibility();
		}
	}

	public bool IsRegistered(string modName)
	{
		if (!string.IsNullOrEmpty(modName))
		{
			return entries.ContainsKey(modName);
		}
		return false;
	}

	public void Awake()
	{
		Instance = this;
		GUIManager.OnCustomGUIAvailable += OnCustomGUIAvailable;
		SynchronizationManager.OnAdminStatusChanged += OnAdminStatusChanged;
		SynchronizationManager.OnConfigurationSynchronized += OnConfigurationSynchronized;
		Localization.OnLanguageChange = (Action)Delegate.Combine(Localization.OnLanguageChange, new Action(RelabelButtons));
		Jotunn.Managers.LocalizationManager.OnLocalizationAdded += RelabelButtons;
		try
		{
			if (harmony == null)
			{
				harmony = new Harmony("ModQuickConfigLauncher.broker");
				harmony.Patch(AccessTools.Method(typeof(Menu), "Start"), null, new HarmonyMethod(typeof(QuickConfigBroker), "OnMenuStart"));
				harmony.Patch(AccessTools.Method(typeof(Menu), "Update"), new HarmonyMethod(typeof(QuickConfigBroker), "OnMenuUpdate"));
			}
		}
		catch (Exception ex)
		{
			ModLogger.LogWarning("QuickConfig launcher could not patch Menu: " + ex.Message);
		}
		TryBuildButtons();
	}

	public void OnDestroy()
	{
		GUIManager.OnCustomGUIAvailable -= OnCustomGUIAvailable;
		SynchronizationManager.OnAdminStatusChanged -= OnAdminStatusChanged;
		SynchronizationManager.OnConfigurationSynchronized -= OnConfigurationSynchronized;
		Localization.OnLanguageChange = (Action)Delegate.Remove(Localization.OnLanguageChange, new Action(RelabelButtons));
		Jotunn.Managers.LocalizationManager.OnLocalizationAdded -= RelabelButtons;
		if (Instance == this)
		{
			Instance = null;
		}
	}

	private void OnAdminStatusChanged()
	{
		RefreshVisibility();
	}

	private void OnConfigurationSynchronized(object sender, EventArgs e)
	{
		RefreshVisibility();
	}

	private static void OnMenuStart(Menu __instance)
	{
		if (!(Instance == null))
		{
			Instance.EnsurePauseButton(__instance);
		}
	}

	private static bool OnMenuUpdate()
	{
		if (Instance == null || Instance.listPanel == null)
		{
			return true;
		}
		if (!ZInput.GetKeyDown(KeyCode.Escape))
		{
			return true;
		}
		Instance.CloseList();
		return false;
	}

	public void Update()
	{
		if (!(listPanel == null) && !(Menu.instance != null) && Input.GetKeyDown(KeyCode.Escape))
		{
			CloseList();
		}
	}

	private void OnCustomGUIAvailable()
	{
		TryBuildButtons();
	}

	private void TryBuildButtons()
	{
		if (!GUIManager.IsHeadless() && GUIManager.Instance != null)
		{
			if (FejdStartup.instance != null && GUIManager.CustomGUIFront != null)
			{
				mainMenuButton = EnsureCornerButton(mainMenuButton, GUIManager.CustomGUIFront.transform);
			}
			if (Menu.instance != null)
			{
				EnsurePauseButton(Menu.instance);
			}
			RefreshVisibility();
		}
	}

	private void EnsurePauseButton(Menu menu)
	{
		if (!(menu == null) && !(menu.m_root == null))
		{
			pauseButton = EnsureCornerButton(pauseButton, menu.m_root);
			RefreshVisibility();
		}
	}

	private GameObject EnsureCornerButton(GameObject existing, Transform parent)
	{
		if (GUIManager.IsHeadless() || GUIManager.Instance == null || parent == null)
		{
			return existing;
		}
		if (existing != null && existing.transform.parent == parent)
		{
			return existing;
		}
		Transform transform = parent.Find("ModQuickConfigButton");
		if (transform != null)
		{
			return transform.gameObject;
		}
		GameObject gameObject = GUIManager.Instance.CreateButton(ButtonLabel(), parent, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 20f), 150f, 38f);
		gameObject.name = "ModQuickConfigButton";
		ConfigUI.ClickSoundOnly(gameObject);
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.pivot = new Vector2(1f, 0f);
		rectTransform.anchoredPosition = new Vector2(-20f, 20f);
		gameObject.GetComponent<Button>().onClick.AddListener(OpenList);
		return gameObject;
	}

	private void RelabelButtons()
	{
		try
		{
			string label = ButtonLabel();
			SetLabel(mainMenuButton, label);
			SetLabel(pauseButton, label);
		}
		catch (Exception ex)
		{
			ModLogger.LogWarning("QuickConfig launcher could not update its button label: " + ex.Message);
		}
	}

	private static void SetLabel(GameObject button, string label)
	{
		if (!(button == null))
		{
			Text componentInChildren = button.GetComponentInChildren<Text>(includeInactive: true);
			if (componentInChildren != null)
			{
				componentInChildren.text = label;
			}
		}
	}

	private string ButtonLabel()
	{
		if (Localization.instance != null)
		{
			Localization.instance.ReLocalizeAll(transform);
		}
		return ConfigUI.L("$modquickconfig_button", "Mod Config");
	}

	private static bool CanConfigure()
	{
		if (GUIManager.IsHeadless() || GUIManager.Instance == null)
		{
			return false;
		}
		if (ZNet.instance == null)
		{
			return true;
		}
		if (ZNet.instance.IsServer())
		{
			return true;
		}
		if (SynchronizationManager.Instance != null)
		{
			return SynchronizationManager.Instance.PlayerIsAdmin;
		}
		return false;
	}

	private void RefreshVisibility()
	{
		bool flag = entries.Count > 0 && CanConfigure();
		if (mainMenuButton != null)
		{
			mainMenuButton.SetActive(flag && FejdStartup.instance != null);
		}
		if (pauseButton != null)
		{
			pauseButton.SetActive(flag);
		}
		if (!flag && listPanel != null)
		{
			CloseList();
		}
	}

	private void OpenList()
	{
		CloseList();
		if (!CanConfigure())
		{
			return;
		}
		if (order.Count == 1)
		{
			Invoke(order[0]);
			return;
		}
		float h = Mathf.Clamp(80f + 42f * (float)order.Count, 122f, 560f);
		listPanel = ConfigUI.CreatePanel(ConfigUI.L("$modquickconfig_list_title", "Configure a mod"), 320f, h, out var body);
		ConfigUI.AddCloseX(body, 320f, CloseList);
		float num = 64f;
		foreach (string item in order)
		{
			string entry = item;
			ConfigUI.AddButton(body, 20f, num, 280f, entry, () =>
			{
				CloseList();
				Invoke(entry);
			});
			num += 42f;
		}
	}

	private void CloseList()
	{
		if (!(listPanel == null))
		{
			UnityEngine.Object.Destroy(listPanel);
			listPanel = null;
		}
	}

	private void Invoke(string modName)
	{
		if (!entries.TryGetValue(modName, out var value) || value == null)
		{
			return;
		}
		try
		{
			value();
		}
		catch (Exception arg)
		{
			ModLogger.LogError($"The config panel for '{modName}' failed to open: {arg}");
		}
	}
}
