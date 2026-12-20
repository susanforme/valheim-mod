using System;
using System.Collections.Generic;
using System.Reflection;
using Common;
using EpicLoot.Config;
using HarmonyLib;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EpicLoot.QuickConfig;

internal static class QuickConfigureTool
{
	private sealed class PageInstance
	{
		internal string Name;

		internal string Title;

		internal GameObject Root;

		internal RowBinder Binder;
	}

	private sealed class PendingSave
	{
		internal int Generation;

		internal bool CloseAfter;

		internal int CfgWritten;

		internal List<string> Failures;

		internal List<string> Notes;
	}

	private class EscapeCloser : MonoBehaviour
	{
		public void Update()
		{
			TakeEscape();
		}

		public void LateUpdate()
		{
			textFocusedLastFrame = TextFieldFocused();
		}
	}

	private class MainMenuGuard : MonoBehaviour
	{
		private GameObject hiddenMenu;

		public void Awake()
		{
			FejdStartup instance = FejdStartup.instance;
			if (instance != null && instance.m_mainMenu != null && instance.m_mainMenu.activeSelf)
			{
				hiddenMenu = instance.m_mainMenu;
				hiddenMenu.SetActive(value: false);
			}
		}

		public void OnDestroy()
		{
			if (hiddenMenu != null)
			{
				hiddenMenu.SetActive(value: true);
			}
			hiddenMenu = null;
		}
	}

	private enum SaveOutcome
	{
		Saved,
		Failed,
		Sending
	}

	private const string LauncherEntry = "Epic Loot";

	internal const string PanelAsset = "QuickConfigPanel";

	internal static readonly string[] PageOrder = new string[12]
	{
		"Page_Welcome", "Page_Balance", "Page_LootDrops", "Page_Shardstones", "Page_EnchantingTable", "Page_Merchant", "Page_Bounties", "Page_Interface", "Page_ItemColors", "Page_Rarity",
		"Page_EffectTuning", "Page_Advanced"
	};

	private static readonly HashSet<string> BasicPages = new HashSet<string>(StringComparer.Ordinal) { "Page_Welcome", "Page_Balance" };

	internal const string ShowAdvancedKey = "action:advanced:show";

	internal const string HideAdvancedKey = "action:advanced:hide";

	private static GameObject panelRoot;

	private static List<PageInstance> pages;

	private static List<PageInstance> shownPages;

	private static bool advancedToggleMissing;

	private static int currentPage;

	private static bool tutorialMode;

	private static TMP_Text titleText;

	private static TMP_Text statusText;

	private static GameObject backBtn;

	private static GameObject nextBtn;

	private static GameObject finishBtn;

	private static GameObject resetBtn;

	private static TMP_Text nextCaption;

	private static bool discardArmed;

	private static bool overhaulBackupConfirmed;

	private static CanvasGroup pagesGroup;

	private static StagedConfig staged;

	private static StagedConfig baseline;

	private static PendingSave pendingSave;

	private static int panelGeneration;

	private static MethodInfo syncChangedConfig;

	private static bool syncChangedConfigResolved;

	private static int escapeFrame = -1;

	private static bool textFocusedLastFrame;

	internal static bool IsOpen => panelRoot != null;

	internal static bool AdvancedPagesShown
	{
		get
		{
			if (!advancedToggleMissing && ELConfig.ShowAdvancedQuickConfigPages != null)
			{
				return ELConfig.ShowAdvancedQuickConfigPages.Value;
			}
			return true;
		}
	}

	internal static string L(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		if (Localization.instance == null)
		{
			return text;
		}
		return Localization.instance.Localize(Common.EpicText.Display(text));
	}

	internal static void Init()
	{
		QuickConfigServerSave.Init();
		ConfigUILauncher.Init();
		ApplyRegistration();
		QueueWelcomeWizard();
	}

	internal static void ApplyRegistration()
	{
		if (ELConfig.ShowQuickConfigButton == null || !ELConfig.ShowQuickConfigButton.Value)
		{
			ConfigUILauncher.Unregister("Epic Loot");
			return;
		}
		CanPushRemoteConfig();
		ConfigUILauncher.Register("Epic Loot", OpenPanel);
	}

	private static bool IsHost()
	{
		return QuickConfigBindings.IsHost();
	}

	private static bool CanPushRemoteConfig()
	{
		if (!syncChangedConfigResolved)
		{
			syncChangedConfigResolved = true;
			syncChangedConfig = AccessTools.Method(typeof(SynchronizationManager), "SynchronizeChangedConfig");
			if (syncChangedConfig == null)
			{
				EpicLoot.LogWarningForce("Jotunn's SynchronizeChangedConfig could not be found. A remote admin cannot push Quick Configure changes to the server, and a host's changes reach its peers only on the next .cfg reload.");
			}
		}
		return syncChangedConfig != null;
	}

	private static void PushRemoteConfigChanges(List<string> failures)
	{
		if (!CanPushRemoteConfig())
		{
			if (!IsHost())
			{
				failures.Add("Server settings could not be sent to the server (Jotunn's sync method is missing).");
			}
			return;
		}
		try
		{
			syncChangedConfig.Invoke(SynchronizationManager.Instance, null);
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarningForce("Could not push config changes to the server: " + ex.Message);
			failures.Add("Server settings could not be sent to the server: " + ex.Message);
		}
	}

	private static void QueueWelcomeWizard()
	{
		ConfigUIFirstRun.QueueFirstRunPopup("EpicLoot", 1, ELConfig.WelcomeWizardMode, 110, OpenWelcomeWizard, () => IsOpen);
	}

	private static bool OpenWelcomeWizard()
	{
		if (IsOpen)
		{
			return false;
		}
		OpenPanel(tutorial: true);
		return IsOpen;
	}

	internal static void OpenPanel()
	{
		OpenPanel(tutorial: false);
	}

	internal static void OpenPanel(bool tutorial)
	{
		if (!GUIManager.IsHeadless() && GUIManager.Instance != null && !(GUIManager.CustomGUIFront == null))
		{
			DestroyPanel();
			panelGeneration++;
			tutorialMode = tutorial;
			staged = StagedConfig.Snapshot();
			baseline = StagedConfig.Snapshot();
			bool flag;
			try
			{
				flag = BuildPanel();
			}
			catch (Exception arg)
			{
				EpicLoot.LogErrorForce($"Quick Configure failed to build its panel: {arg}");
				flag = false;
			}
			if (!flag)
			{
				DestroyPanel();
			}
			else
			{
				ShowPage(0);
			}
		}
	}

	private static bool BuildPanel()
	{
		GameObject gameObject = EpicLoot.LoadAsset<GameObject>("QuickConfigPanel");
		if (gameObject == null)
		{
			EpicLoot.LogErrorForce("The QuickConfigPanel prefab is missing from the asset bundle; Quick Configure cannot open.");
			return false;
		}
		panelRoot = UnityEngine.Object.Instantiate(gameObject, GUIManager.CustomGUIFront.transform, worldPositionStays: false);
		panelRoot.name = "EpicLootQuickConfigure";
		QuickConfigUi.Stretch(panelRoot);
		panelRoot.AddComponent<ConfigUI.ConfigUIInputGuard>().Hold();
		panelRoot.AddComponent<MainMenuGuard>();
		panelRoot.AddComponent<EscapeCloser>();
		Transform transform = QuickConfigUi.FindChild(panelRoot.transform, "Panel") ?? panelRoot.transform;
		titleText = QuickConfigUi.TextAt(transform, "Title");
		statusText = QuickConfigUi.TextAt(transform, "Status");
		Transform transform2 = QuickConfigUi.FindChild(transform, "Pages") ?? transform;
		pagesGroup = transform2.GetComponent<CanvasGroup>() ?? transform2.gameObject.AddComponent<CanvasGroup>();
		Button button = QuickConfigUi.FindComponent<Button>(transform, "Close");
		if (button != null)
		{
			QuickConfigUi.Wire(button, RequestClose);
			QuickConfigTooltip.Attach(button.gameObject, QuickConfigTooltip.Text(L("$mod_epicloot_cfg_close"), "Closes the panel. If anything has not been saved yet you are asked about it first."));
		}
		backBtn = WireNav(transform, "Back", "$mod_epicloot_cfg_back", () =>
		{
			ShowPage(currentPage - 1);
		}, "The previous page. Moving between pages keeps your edits; only Save writes them.");
		WireNav(transform, "Save", "$mod_epicloot_cfg_save", OnSaveClicked, "Writes every page's changes: the .cfg entries and the JSON files behind them. A server admin's changes are sent to the server, which passes them on to every player. The panel stays open.");
		nextBtn = WireNav(transform, "Next", "$mod_epicloot_cfg_next", () =>
		{
			ShowPage(currentPage + 1);
		}, "The next page. Moving between pages keeps your edits; only Save writes them.");
		nextCaption = ((nextBtn != null) ? QuickConfigUi.CaptionOf(nextBtn.GetComponent<Button>()) : null);
		finishBtn = WireNav(transform, "Finish", "$mod_epicloot_cfg_finish", OnFinishClicked, "Saves everything and closes the panel.");
		resetBtn = WireNav(transform, "Reset", "$mod_epicloot_cfg_reset_page", OnResetPageClicked, "Puts every setting on this page back to the value Epic Loot ships with. Nothing is written until you save.");
		pages = new List<PageInstance>();
		string[] pageOrder = PageOrder;
		foreach (string text in pageOrder)
		{
			if (!(text == "Page_Welcome") || tutorialMode)
			{
				GameObject gameObject2 = EpicLoot.LoadAsset<GameObject>(text);
				if (gameObject2 == null)
				{
					EpicLoot.LogWarningForce("The " + text + " prefab is missing from the asset bundle; the page is skipped.");
					continue;
				}
				GameObject gameObject3 = UnityEngine.Object.Instantiate(gameObject2, transform2, worldPositionStays: false);
				gameObject3.name = text;
				QuickConfigUi.Stretch(gameObject3);
				PageInstance pageInstance = new PageInstance
				{
					Name = text,
					Title = PageTitle(text, gameObject3),
					Root = gameObject3,
					Binder = new RowBinder(gameObject3, staged, OnEdited)
				};
				pageInstance.Binder.Bind();
				pages.Add(pageInstance);
			}
		}
		if (pages.Count == 0)
		{
			EpicLoot.LogErrorForce("None of the Quick Configure page prefabs are in the asset bundle; the panel cannot open.");
			return false;
		}
		advancedToggleMissing = true;
		foreach (PageInstance page in pages)
		{
			if (BasicPages.Contains(page.Name) && QuickConfigUi.FindChild(page.Root.transform, "action:advanced:show") != null)
			{
				advancedToggleMissing = false;
			}
		}
		UpdateShownPages();
		QuickConfigStyle.Apply(panelRoot);
		RefreshAll();
		return true;
	}

	private static GameObject WireNav(Transform panel, string name, string token, Action onClick, string tooltip)
	{
		Button button = QuickConfigUi.FindComponent<Button>(panel, name);
		if (button == null)
		{
			EpicLoot.LogWarningForce("The QuickConfigPanel prefab has no '" + name + "' button.");
			return null;
		}
		QuickConfigUi.SetCaption(button, token);
		QuickConfigUi.Wire(button, () =>
		{
			onClick();
		});
		QuickConfigTooltip.Attach(button.gameObject, QuickConfigTooltip.Text(L(token), tooltip));
		return button.gameObject;
	}

	private static string PageTitle(string pageName, GameObject pageRoot)
	{
		TMP_Text tMP_Text = QuickConfigUi.TextAt(pageRoot.transform, "Title");
		if (tMP_Text != null && !string.IsNullOrWhiteSpace(tMP_Text.text))
		{
			return L(tMP_Text.text);
		}
		string text = (pageName.StartsWith("Page_", StringComparison.Ordinal) ? pageName.Substring(5) : pageName);
		string text2 = "$mod_epicloot_cfg_page_" + text.ToLowerInvariant();
		string text3 = L(text2);
		if (!string.IsNullOrEmpty(text3) && !(text3 == text2))
		{
			return text3;
		}
		return text;
	}

	private static void ShowPage(int page)
	{
		if (shownPages == null || shownPages.Count == 0)
		{
			return;
		}
		currentPage = Mathf.Clamp(page, 0, shownPages.Count - 1);
		PageInstance pageInstance = shownPages[currentPage];
		foreach (PageInstance page2 in pages)
		{
			page2.Root.SetActive(page2 == pageInstance);
		}
		if (titleText != null)
		{
			titleText.text = EpicText.Format("mod_epicloot_quick_page", pageInstance.Title, currentPage + 1, shownPages.Count);
		}
		if (backBtn != null)
		{
			backBtn.SetActive(currentPage > 0);
		}
		bool flag = currentPage == shownPages.Count - 1;
		if (nextBtn != null)
		{
			nextBtn.SetActive(!flag);
		}
		if (finishBtn != null)
		{
			finishBtn.SetActive(flag);
		}
		if (nextCaption != null)
		{
			nextCaption.text = L((tutorialMode && currentPage == 0) ? "$mod_epicloot_cfg_getstarted" : "$mod_epicloot_cfg_next");
		}
		if (resetBtn != null)
		{
			resetBtn.SetActive(pageInstance.Binder.ResettableKeys().Count > 0);
		}
		pageInstance.Binder.Refresh();
		if (pendingSave != null)
		{
			SetStatus(L("$mod_epicloot_cfg_sending_to_server"), ok: true);
		}
		else if (pageInstance.Binder.HasReadOnlyRows)
		{
			SetStatus(L("$mod_epicloot_cfg_readonly_offhost"), ok: true);
		}
		else
		{
			SetStatus("", ok: true);
		}
	}

	internal static void SetAdvancedPagesShown(bool shown)
	{
		if (ELConfig.ShowAdvancedQuickConfigPages != null)
		{
			ELConfig.ShowAdvancedQuickConfigPages.Value = shown;
		}
		if (pages != null && shownPages != null)
		{
			PageInstance pageInstance = ((currentPage >= 0 && currentPage < shownPages.Count) ? shownPages[currentPage] : null);
			UpdateShownPages();
			int num = ((pageInstance != null) ? shownPages.IndexOf(pageInstance) : (-1));
			ShowPage((num >= 0) ? num : (shownPages.Count - 1));
		}
	}

	private static void UpdateShownPages()
	{
		bool advancedPagesShown = AdvancedPagesShown;
		shownPages = new List<PageInstance>();
		foreach (PageInstance page in pages)
		{
			if (advancedPagesShown || BasicPages.Contains(page.Name))
			{
				shownPages.Add(page);
			}
		}
		if (shownPages.Count == 0)
		{
			shownPages.AddRange(pages);
		}
	}

	private static void SetStatus(string message, bool ok)
	{
		if (!(statusText == null))
		{
			statusText.text = message ?? "";
			if (GUIManager.Instance != null)
			{
				statusText.color = (ok ? GUIManager.Instance.ValheimBeige : GUIManager.Instance.ValheimOrange);
			}
		}
	}

	private static void OnEdited(string message)
	{
		discardArmed = false;
		RefreshAll();
		if (!string.IsNullOrEmpty(message))
		{
			SetStatus(message, ok: true);
		}
	}

	private static void RefreshAll()
	{
		if (pages == null)
		{
			return;
		}
		foreach (PageInstance page in pages)
		{
			page.Binder.Refresh();
		}
	}

	private static void OnResetPageClicked()
	{
		if (shownPages != null && currentPage >= 0 && currentPage < shownPages.Count && pendingSave == null)
		{
			PageInstance page = shownPages[currentPage];
			if (!QuickConfigConfirm.Show("$mod_epicloot_cfg_reset_title", "$mod_epicloot_cfg_reset_body", "$mod_epicloot_cfg_keep_editing", null, "$mod_epicloot_cfg_reset_confirm", null, null, () =>
			{
				ResetPage(page);
			}))
			{
				ResetPage(page);
			}
		}
	}

	private static void ResetPage(PageInstance page)
	{
		if (staged != null && page != null)
		{
			int num = QuickConfigDefaults.Reset(staged, page.Binder.ResettableKeys());
			discardArmed = false;
			RefreshAll();
			SetStatus(L((num > 0) ? "$mod_epicloot_cfg_reset_done" : "$mod_epicloot_cfg_reset_nothing"), ok: true);
		}
	}

	private static void RequestClose()
	{
		if (staged != null && baseline != null && !staged.Matches(baseline))
		{
			if (ShowDiscardConfirm())
			{
				return;
			}
			if (!discardArmed)
			{
				discardArmed = true;
				SetStatus(L("$mod_epicloot_cfg_discard_body"), ok: false);
				return;
			}
		}
		ClosePanel();
	}

	internal static bool TakeEscape()
	{
		if (escapeFrame >= 0 && Time.frameCount - escapeFrame <= 1)
		{
			return true;
		}
		if (panelRoot == null)
		{
			return false;
		}
		bool flag = ZInput.GetKeyDown(KeyCode.Escape) || ZInput.GetButtonDown("JoyButtonB");
		bool buttonDown = ZInput.GetButtonDown("JoyMenu");
		if (!flag && !buttonDown)
		{
			return false;
		}
		escapeFrame = Time.frameCount;
		if (!flag || Console.IsVisible() || UnifiedPopup.IsVisible() || EditingText())
		{
			return true;
		}
		if (QuickConfigPicker.IsOpen)
		{
			QuickConfigPicker.Close();
		}
		else if (QuickConfigConfirm.IsOpen)
		{
			QuickConfigConfirm.Close();
		}
		else
		{
			RequestClose();
		}
		return true;
	}

	private static bool EditingText()
	{
		if (!textFocusedLastFrame)
		{
			return TextFieldFocused();
		}
		return true;
	}

	private static bool TextFieldFocused()
	{
		GameObject gameObject = ((EventSystem.current != null) ? EventSystem.current.currentSelectedGameObject : null);
		if (gameObject == null)
		{
			return false;
		}
		TMP_InputField component = gameObject.GetComponent<TMP_InputField>();
		if (component != null)
		{
			return component.isFocused;
		}
		InputField component2 = gameObject.GetComponent<InputField>();
		if (component2 != null)
		{
			return component2.isFocused;
		}
		return false;
	}

	private static void ClosePanel()
	{
		if (tutorialMode)
		{
			ConfigUIFirstRun.MarkSeen("EpicLoot", 1);
		}
		DestroyPanel();
	}

	private static void DestroyPanel()
	{
		QuickConfigConfirm.Close();
		QuickConfigPicker.Close();
		QuickConfigTooltip.Close();
		if (panelRoot != null)
		{
			UnityEngine.Object.Destroy(panelRoot);
		}
		panelRoot = null;
		pages = null;
		shownPages = null;
		advancedToggleMissing = false;
		titleText = null;
		statusText = null;
		backBtn = null;
		nextBtn = null;
		finishBtn = null;
		resetBtn = null;
		nextCaption = null;
		pagesGroup = null;
		tutorialMode = false;
		textFocusedLastFrame = false;
		discardArmed = false;
		overhaulBackupConfirmed = false;
	}

	private static bool ShowDiscardConfirm()
	{
		return QuickConfigConfirm.Show("$mod_epicloot_cfg_discard_title", "$mod_epicloot_cfg_discard_body", "$mod_epicloot_cfg_keep_editing", "$mod_epicloot_cfg_discard", "$mod_epicloot_cfg_save_close", null, ClosePanel, OnFinishClicked);
	}

	private static void OnSaveClicked()
	{
		TrySave(closeAfter: false);
	}

	private static void OnFinishClicked()
	{
		TrySave(closeAfter: true);
	}

	private static void TrySave(bool closeAfter)
	{
		if (staged == null || baseline == null)
		{
			return;
		}
		if (pendingSave != null)
		{
			pendingSave.CloseAfter |= closeAfter;
			SetStatus(L("$mod_epicloot_cfg_sending_to_server"), ok: true);
			return;
		}
		if (IsHost() && !overhaulBackupConfirmed && BalancePreset.NeedsOverhaulRewrite(staged, baseline) && BalancePreset.AnyTemplateFilePlayerModified())
		{
			if (QuickConfigConfirm.Show("$mod_epicloot_cfg_backup_confirm_title", "$mod_epicloot_cfg_backup_confirm_body", "$mod_epicloot_cfg_keep_editing", null, "$mod_epicloot_cfg_backup_continue", null, null, () =>
			{
				overhaulBackupConfirmed = true;
				TrySave(closeAfter);
			}))
			{
				return;
			}
			overhaulBackupConfirmed = true;
		}
		SaveOutcome saveOutcome = SaveStaged(closeAfter, out var message);
		if (saveOutcome == SaveOutcome.Sending)
		{
			SetStatus(message, ok: true);
		}
		else
		{
			ReportSave(saveOutcome == SaveOutcome.Saved, message, closeAfter);
		}
	}

	private static void ReportSave(bool saved, string message, bool closeAfter)
	{
		if (!saved)
		{
			SetStatus(L("$mod_epicloot_cfg_saving_failed") + " " + message, ok: false);
			return;
		}
		if (closeAfter)
		{
			ClosePanel();
			return;
		}
		string text = L("$mod_epicloot_cfg_saved");
		SetStatus(string.IsNullOrEmpty(message) ? text : (text + " " + message), ok: true);
	}

	private static SaveOutcome SaveStaged(bool closeAfter, out string message)
	{
		message = "";
		if (staged == null || baseline == null)
		{
			return SaveOutcome.Failed;
		}
		string text = staged.ValidationError();
		if (text != null)
		{
			message = text;
			return SaveOutcome.Failed;
		}
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		int num = 0;
		try
		{
			ELConfig.cfg.SaveOnConfigSet = false;
			num = staged.ApplyTo(baseline);
		}
		catch (Exception ex)
		{
			EpicLoot.LogErrorForce($"Quick Configure failed to apply the .cfg entries: {ex}");
			list.Add("Settings were not saved: " + ex.Message);
		}
		finally
		{
			ELConfig.cfg.SaveOnConfigSet = true;
			try
			{
				ELConfig.cfg.Save();
			}
			catch (Exception ex2)
			{
				EpicLoot.LogErrorForce($"Quick Configure could not write the .cfg file: {ex2}");
				list.Add("The .cfg file could not be written: " + ex2.Message);
			}
		}
		string text2 = null;
		bool flag = false;
		if (IsHost())
		{
			if (BalancePreset.NeedsOverhaulRewrite(staged, baseline))
			{
				if (BalancePreset.ApplyOverhaulRewrite(overhaulBackupConfirmed, out var message2))
				{
					list2.Add(message2);
					staged.PresetPressed = null;
					BalancePreset.ReloadTemplateFiles(staged);
					BalancePreset.ReloadTemplateFiles(baseline);
				}
				else
				{
					list.Add(message2);
				}
			}
			JsonConfigEdits.ApplyDirty(staged, baseline, list, list2, hashSet);
		}
		else if (QuickConfigBindings.CanEditFiles())
		{
			if (BalancePreset.NeedsOverhaulRewrite(staged, baseline))
			{
				text2 = BalancePreset.Normalize(staged.Get("BalanceConfigurationType", "balanced"));
			}
			flag = text2 != null || staged.DirtyJsonFiles(baseline).Count > 0;
		}
		else
		{
			staged.PresetPressed = null;
		}
		if (ZNet.instance != null && num > 0)
		{
			PushRemoteConfigChanges(list);
			if (!IsHost() && list.Count == 0)
			{
				list2.Add(L("$mod_epicloot_cfg_sent_to_server"));
			}
		}
		overhaulBackupConfirmed = false;
		if (flag)
		{
			PendingSave pending = new PendingSave
			{
				Generation = panelGeneration,
				CloseAfter = closeAfter,
				CfgWritten = num,
				Failures = list,
				Notes = list2
			};
			if (QuickConfigServerSave.Begin(staged, baseline, text2, (ServerSaveResult result) =>
			{
				OnServerSaveFinished(pending, result);
			}))
			{
				pendingSave = pending;
				if (pagesGroup != null)
				{
					pagesGroup.interactable = false;
				}
				message = L("$mod_epicloot_cfg_sending_to_server");
				return SaveOutcome.Sending;
			}
			list.Add("The JSON settings could not be sent to the server.");
		}
		if (!CompleteSave(list, list2, hashSet, num, serverRewritten: false, out message))
		{
			return SaveOutcome.Failed;
		}
		return SaveOutcome.Saved;
	}

	private static bool CompleteSave(List<string> failures, List<string> notes, ICollection<string> writtenFiles, int cfgWritten, bool serverRewritten, out string message)
	{
		if (serverRewritten)
		{
			staged.PresetPressed = null;
			BalancePreset.ReloadTemplateFiles(staged);
		}
		baseline = StagedConfig.Snapshot();
		if (failures.Count == 0)
		{
			staged.CopyFrom(baseline);
		}
		else
		{
			staged.TakeFrom(baseline, (ConfigSlot slot) => slot is JsonSlot jsonSlot && writtenFiles.Contains(jsonSlot.File));
		}
		RefreshAll();
		if (failures.Count > 0)
		{
			message = string.Join(" ", failures);
			return false;
		}
		EpicLoot.Log($"Quick Configure applied and saved the configuration ({cfgWritten} .cfg entries).");
		message = string.Join(" ", notes);
		return true;
	}

	private static void OnServerSaveFinished(PendingSave pending, ServerSaveResult result)
	{
		if (pendingSave == pending)
		{
			pendingSave = null;
		}
		List<string> list = new List<string>(pending.Failures);
		list.AddRange(result.Failures);
		List<string> list2 = new List<string>(pending.Notes);
		list2.AddRange(result.Notes);
		if (!IsOpen || pending.Generation != panelGeneration || staged == null)
		{
			bool flag = list.Count == 0;
			string text = "Epic Loot: " + L(flag ? "$mod_epicloot_cfg_saved" : "$mod_epicloot_cfg_saving_failed") + " " + string.Join(" ", flag ? list2 : list);
			if (flag)
			{
				EpicLoot.Log(text);
			}
			else
			{
				EpicLoot.LogWarningForce(text);
			}
			if (MessageHud.instance != null)
			{
				MessageHud.instance.ShowMessage(MessageHud.MessageType.TopLeft, text);
			}
		}
		else
		{
			if (pagesGroup != null)
			{
				pagesGroup.interactable = true;
			}
			ReportSave(CompleteSave(list, list2, result.Written, pending.CfgWritten, result.Rewritten, out var message), message, pending.CloseAfter);
		}
	}
}
