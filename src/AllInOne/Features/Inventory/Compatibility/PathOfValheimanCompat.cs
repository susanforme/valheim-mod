using SlotSettings = ExtraSlots.ExtraSlots;
using System;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.InventoryFeatures;

internal static class PathOfValheimanCompat
{
	private sealed class SkillsView
	{
		internal readonly InventoryGui Gui;

		internal readonly Player Player;

		private Button button;

		private RectTransform buttonRect;

		private TMP_Text label;

		private RectTransform host;

		private object board;

		private Action<bool> show;

		private Action<Vector2, Vector2> fit;

		private Action<Player> tick;

		private Action dispose;

		private Vector2 fittedSize;

		private CanvasGroup craftingGroup;

		private bool ownsCraftingGroup;

		private bool masked;

		private float originalAlpha;

		private bool originalInteractable;

		private bool originalRaycasts;

		internal bool Open { get; private set; }

		internal bool Failed { get; private set; }

		private bool CanOpen => Gui.m_animator.GetBool("visible") && Gui.m_crafting.gameObject.activeInHierarchy && Gui.m_craftTimer < 0f && Gui.m_dragItem == null && !Gui.m_splitDialog.IsActive;

		internal SkillsView(InventoryGui gui, Player player)
		{
			Gui = gui;
			Player = player;
		}

		internal void EnsureButton()
		{
			if (!button && showSkillsButton.Value && (bool)EquipmentPanel.equipmentBackground)
			{
				Button tabCraft = Gui.m_tabCraft;
				buttonRect = new GameObject("ExtraSlots PoV Skills", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<RectTransform>();
				buttonRect.SetParent(Gui.m_player, worldPositionStays: false);
				buttonRect.gameObject.layer = Gui.m_player.gameObject.layer;
				RectTransform rectTransform = buttonRect;
				RectTransform rectTransform2 = buttonRect;
				Vector2 vector = (buttonRect.pivot = new Vector2(0f, 1f));
				Vector2 anchorMin = (rectTransform2.anchorMax = vector);
				rectTransform.anchorMin = anchorMin;
				buttonRect.sizeDelta = new Vector2(90f, 30f);
				button = buttonRect.GetComponent<Button>();
				Image component = buttonRect.GetComponent<Image>();
				Image image = tabCraft.image;
				component.sprite = image.sprite;
				component.type = image.type;
				component.material = image.material;
				component.color = image.color;
				component.pixelsPerUnitMultiplier = image.pixelsPerUnitMultiplier;
				button.targetGraphic = component;
				button.colors = tabCraft.colors;
				button.spriteState = tabCraft.spriteState;
				button.transition = ((tabCraft.transition != Selectable.Transition.SpriteSwap) ? Selectable.Transition.ColorTint : Selectable.Transition.SpriteSwap);
				button.navigation = new Navigation
				{
					mode = Navigation.Mode.None
				};
				label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
				label.gameObject.layer = button.gameObject.layer;
				label.rectTransform.SetParent(buttonRect, worldPositionStays: false);
				label.rectTransform.anchorMin = Vector2.zero;
				label.rectTransform.anchorMax = Vector2.one;
				label.rectTransform.offsetMin = new Vector2(3f, 2f);
				label.rectTransform.offsetMax = new Vector2(-3f, -2f);
				TMP_Text componentInChildren = tabCraft.GetComponentInChildren<TMP_Text>(includeInactive: true);
				label.font = componentInChildren.font;
				label.color = componentInChildren.color;
				label.fontSize = 16f;
				label.enableAutoSizing = true;
				label.fontSizeMin = 10f;
				label.fontSizeMax = 16f;
				label.alignment = TextAlignmentOptions.Center;
				label.raycastTarget = false;
				UpdateLabel();
				PositionButton();
				button.onClick.AddListener(ToggleSkills);
			}
		}

		internal void PositionButton()
		{
			RectTransform equipmentBackground = EquipmentPanel.equipmentBackground;
			if ((bool)buttonRect && (bool)equipmentBackground && !(equipmentBackground.parent != buttonRect.parent))
			{
				Vector2 value = skillsButtonOffset.Value;
				buttonRect.anchoredPosition = equipmentBackground.anchoredPosition + new Vector2((0f - equipmentBackground.sizeDelta.x) * 0.5f - 5f + value.x, (0f - equipmentBackground.sizeDelta.y) * 0.5f - 10f - value.y);
			}
		}

		internal void UpdateButtonVisibility()
		{
			if (!showSkillsButton.Value)
			{
				CloseSkills();
			}
			if ((bool)button)
			{
				button.gameObject.SetActive(showSkillsButton.Value);
			}
		}

		private void UpdateLabel()
		{
			if ((bool)label)
			{
				label.text = (Open ? Localization.instance.Localize("$hud_crafting") : Loc.T("slots.skills"));
			}
		}

		private void ToggleSkills()
		{
			if (Open)
			{
				CloseSkills();
			}
			else
			{
				OpenSkills();
			}
		}

		internal void OpenSkills()
		{
			if (Failed || Open || !CanOpen)
			{
				return;
			}
			try
			{
				if (enchantOpen())
				{
					closeEnchant();
					Gui.OnTabCraftPressed();
				}
				if (board == null)
				{
					CreateBoard();
				}
				host.gameObject.SetActive(value: true);
				SyncBoardRect(forceFit: true);
				MaskCrafting();
				Open = true;
				show(obj: true);
				UpdateLabel();
			}
			catch (Exception error)
			{
				Fail(error);
			}
		}

		private void CreateBoard()
		{
			if (currentBoard.GetValue(null) != null)
			{
				throw new InvalidOperationException("Path of Valheiman already has a Skills panel.");
			}
			RectTransform crafting = Gui.m_crafting;
			host = new GameObject("ExtraSlots PoV Gem Board", typeof(RectTransform)).GetComponent<RectTransform>();
			host.gameObject.layer = crafting.gameObject.layer;
			host.SetParent(crafting.parent, worldPositionStays: false);
			host.SetSiblingIndex(crafting.GetSiblingIndex() + 1);
			SyncBoardRect(forceFit: false);
			try
			{
				TMP_FontAsset font = Gui.m_tabCraft.GetComponentInChildren<TMP_Text>(includeInactive: true).font;
				board = boardConstructor.Invoke(new object[3] { host, font, Gui });
				dispose = (Action)Delegate.CreateDelegate(typeof(Action), board, disposeBoard);
				show = (Action<bool>)Delegate.CreateDelegate(typeof(Action<bool>), board, showBoard);
				fit = (Action<Vector2, Vector2>)Delegate.CreateDelegate(typeof(Action<Vector2, Vector2>), board, fitBoard);
				tick = (Action<Player>)Delegate.CreateDelegate(typeof(Action<Player>), board, tickBoard);
			}
			catch
			{
				if (board == null)
				{
					object value = currentBoard.GetValue(null);
					if (value != null && boardRoot.GetValue(value) is RectTransform rectTransform && (bool)rectTransform && rectTransform.IsChildOf(host))
					{
						board = value;
					}
				}
				throw;
			}
		}

		private void SyncBoardRect(bool forceFit)
		{
			RectTransform crafting = Gui.m_crafting;
			if (host.anchorMin != crafting.anchorMin)
			{
				host.anchorMin = crafting.anchorMin;
			}
			if (host.anchorMax != crafting.anchorMax)
			{
				host.anchorMax = crafting.anchorMax;
			}
			if (host.pivot != crafting.pivot)
			{
				host.pivot = crafting.pivot;
			}
			if (host.sizeDelta != crafting.sizeDelta)
			{
				host.sizeDelta = crafting.sizeDelta;
			}
			if (host.anchoredPosition3D != crafting.anchoredPosition3D)
			{
				host.anchoredPosition3D = crafting.anchoredPosition3D;
			}
			if (host.localScale != crafting.localScale)
			{
				host.localScale = crafting.localScale;
			}
			if (host.localRotation != crafting.localRotation)
			{
				host.localRotation = crafting.localRotation;
			}
			Vector2 size = host.rect.size;
			if (fit != null && (forceFit || fittedSize != size))
			{
				fit(Vector2.zero, size);
				fittedSize = size;
			}
		}

		internal void Update()
		{
			if ((bool)button && showSkillsButton.Value)
			{
				button.interactable = Open || CanOpen;
			}
			if (Open)
			{
				SyncBoardRect(forceFit: false);
				tick(Player);
			}
		}

		private void MaskCrafting()
		{
			if (!craftingGroup)
			{
				craftingGroup = Gui.m_crafting.GetComponent<CanvasGroup>();
				if (!craftingGroup)
				{
					craftingGroup = Gui.m_crafting.gameObject.AddComponent<CanvasGroup>();
					ownsCraftingGroup = true;
				}
			}
			originalAlpha = craftingGroup.alpha;
			originalInteractable = craftingGroup.interactable;
			originalRaycasts = craftingGroup.blocksRaycasts;
			masked = true;
			craftingGroup.alpha = 0f;
			craftingGroup.interactable = false;
			craftingGroup.blocksRaycasts = false;
		}

		private void RestoreCrafting()
		{
			if (masked)
			{
				masked = false;
				if ((bool)craftingGroup)
				{
					craftingGroup.alpha = originalAlpha;
					craftingGroup.interactable = originalInteractable;
					craftingGroup.blocksRaycasts = originalRaycasts;
				}
			}
		}

		private void CloseBoard()
		{
			bool open = Open;
			Open = false;
			try
			{
				if (open)
				{
					show(obj: false);
				}
			}
			finally
			{
				RestoreCrafting();
				if ((bool)host)
				{
					host.gameObject.SetActive(value: false);
				}
				UpdateLabel();
			}
		}

		internal void CloseSkills()
		{
			if (!Open)
			{
				return;
			}
			try
			{
				CloseBoard();
			}
			catch (Exception error)
			{
				Fail(error);
			}
		}

		internal void Fail(Exception error)
		{
			Failed = true;
			SlotSettings.LogWarning("Path of Valheiman Skills panel unavailable: " + error.GetBaseException().Message);
			Dispose();
		}

		internal void Dispose()
		{
			try
			{
				CloseBoard();
			}
			catch (Exception ex)
			{
				SlotSettings.LogWarning("Path of Valheiman Skills panel close failed: " + ex.GetBaseException().Message);
			}
			try
			{
				if (dispose != null)
				{
					dispose();
				}
				else if (board != null)
				{
					disposeBoard.Invoke(board, null);
				}
			}
			catch (Exception ex2)
			{
				SlotSettings.LogWarning("Path of Valheiman Skills panel disposal failed: " + ex2.GetBaseException().Message);
			}
			finally
			{
				if ((bool)host)
				{
					UnityEngine.Object.Destroy(host.gameObject);
				}
				if ((bool)buttonRect)
				{
					UnityEngine.Object.Destroy(buttonRect.gameObject);
				}
				if (ownsCraftingGroup && (bool)craftingGroup)
				{
					UnityEngine.Object.Destroy(craftingGroup);
				}
				host = null;
				button = null;
				buttonRect = null;
				label = null;
				board = null;
				show = null;
				fit = null;
				tick = null;
				dispose = null;
				craftingGroup = null;
			}
		}
	}

	internal const string GUID = "treextr.pathofvalheiman";

	private static ConfigEntry<bool> showSkillsButton;

	private static ConfigEntry<Vector2> skillsButtonOffset;

	private static ConstructorInfo boardConstructor;

	private static FieldInfo currentBoard;

	private static PropertyInfo boardRoot;

	private static MethodInfo showBoard;

	private static MethodInfo fitBoard;

	private static MethodInfo tickBoard;

	private static MethodInfo disposeBoard;

	private static Func<bool> enchantOpen;

	private static Action closeEnchant;

	private static bool available;

	private static SkillsView view;

	internal static void BindSettings()
	{
		showSkillsButton = AllInOne.Settings.Module("ExtraSlots - Mods compatibility", "Path of Valheiman - Show Skills button", true, Loc.T("CompatibilityHelper.Extra_slots_Mod_compatibility"), Loc.T("PathOfValheimanCompat.Path_of_Valheiman_Show_Skills_button"), Loc.T("config.PathOfValheimanCompat.Path_of_Valheiman_Show_Skills_button.help"), local: true);
		skillsButtonOffset = AllInOne.Settings.Module("ExtraSlots - Mods compatibility", "Path of Valheiman - Skills button offset", Vector2.zero, Loc.T("CompatibilityHelper.Extra_slots_Mod_compatibility"), Loc.T("PathOfValheimanCompat.Path_of_Valheiman_Skills_button_offset"), Loc.T("config.PathOfValheimanCompat.Path_of_Valheiman_Skills_button_offset.help"), local: true);
	}

	internal static void CheckForCompatibility()
	{
		showSkillsButton.SettingChanged += delegate
		{
			view?.UpdateButtonVisibility();
		};
		skillsButtonOffset.SettingChanged += delegate
		{
			UpdateButtonPosition();
		};
		if (SlotSettings.IsDedicated || !Chainloader.PluginInfos.TryGetValue("treextr.pathofvalheiman", out var value))
		{
			return;
		}
		try
		{
			Assembly assembly = value.Instance.GetType().Assembly;
			Type type = assembly.GetType("PassiveTree.Gems.GemBoardPanel", throwOnError: true);
			boardConstructor = AccessTools.Constructor(type, new Type[3]
			{
				typeof(RectTransform),
				typeof(TMP_FontAsset),
				typeof(InventoryGui)
			}) ?? throw new MissingMethodException(type.FullName, ".ctor");
			currentBoard = AccessTools.DeclaredField(type, "Current");
			boardRoot = AccessTools.DeclaredProperty(type, "Root");
			if (currentBoard == null || !currentBoard.IsStatic || currentBoard.FieldType != type || boardRoot == null || boardRoot.PropertyType != typeof(RectTransform))
			{
				throw new MissingMemberException(type.FullName, "Current/Root");
			}
			showBoard = RequireMethod(type, "Show", false, typeof(bool));
			fitBoard = RequireMethod(type, "Fit", false, typeof(Vector2), typeof(Vector2));
			tickBoard = RequireMethod(type, "Tick", false, typeof(Player));
			disposeBoard = RequireMethod(type, "Dispose", false);
			MethodInfo original = RequireMethod(assembly.GetType("PassiveTree.Gear.Module", throwOnError: true), "ShowSkills", true);
			Type type2 = assembly.GetType("PassiveTree.UI.EnchantWindow", throwOnError: true);
			FieldInfo enchantField = AccessTools.DeclaredField(type2, "open");
			if (enchantField == null || !enchantField.IsStatic || enchantField.FieldType != typeof(bool))
			{
				throw new MissingFieldException(type2.FullName, "open");
			}
			closeEnchant = (Action)Delegate.CreateDelegate(typeof(Action), RequireMethod(type2, "Close", true));
			enchantOpen = () => (bool)enchantField.GetValue(null);
			Harmony harmony = SlotSettings.instance.harmony;
			harmony.Patch(original, null, Patch("ShowSkillsPostfix"));
			harmony.Patch(AccessTools.Method(typeof(InventoryGui), "Update"), null, Patch("UpdatePostfix"));
			harmony.Patch(AccessTools.Method(typeof(InventoryGui), "Show"), Patch("ShowPrefix"));
			harmony.Patch(AccessTools.Method(typeof(InventoryGui), "Hide"), null, Patch("HidePostfix"));
			harmony.Patch(AccessTools.Method(typeof(InventoryGui), "OnDestroy"), Patch("DestroyPrefix"));
			HarmonyMethod harmonyMethod = new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PathOfValheimanCompat), "AllowCrafting"));
			harmonyMethod.before = new string[1] { "treextr.pathofvalheiman" };
			harmonyMethod.priority = 800;
			HarmonyMethod prefix = harmonyMethod;
			harmony.Patch(AccessTools.Method(typeof(InventoryGui), "OnCraftPressed"), prefix);
			harmony.Patch(AccessTools.Method(typeof(InventoryGui), "OnRepairPressed"), prefix);
			harmony.Patch(AccessTools.Method(typeof(InventoryGui), "UpdateRecipeGamepadInput"), prefix);
			available = true;
			SlotSettings.LogInfo("Path of Valheiman Skills compatibility enabled.");
		}
		catch (Exception ex)
		{
			SlotSettings.LogWarning("Path of Valheiman Skills compatibility unavailable: " + ex.GetBaseException().Message);
		}
	}

	private static HarmonyMethod Patch(string name)
	{
		HarmonyMethod harmonyMethod = new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PathOfValheimanCompat), name));
		harmonyMethod.after = new string[1] { "treextr.pathofvalheiman" };
		harmonyMethod.priority = 0;
		return harmonyMethod;
	}

	private static MethodInfo RequireMethod(Type type, string name, bool isStatic, params Type[] args)
	{
		MethodInfo methodInfo = AccessTools.DeclaredMethod(type, name, args);
		if (methodInfo == null || methodInfo.IsStatic != isStatic || methodInfo.ReturnType != typeof(void))
		{
			throw new MissingMethodException(type.FullName, name);
		}
		return methodInfo;
	}

	private static SkillsView GetView(InventoryGui gui, Player player)
	{
		if (view != null && (view.Gui != gui || view.Player != player))
		{
			ReleaseView();
		}
		return view ?? (view = new SkillsView(gui, player));
	}

	internal static void UpdateButtonPosition()
	{
		view?.PositionButton();
	}

	private static void UpdatePostfix(InventoryGui __instance)
	{
		if (!available)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (view != null && (view.Gui != __instance || view.Player != localPlayer))
		{
			ReleaseView();
		}
		if (!localPlayer || localPlayer.IsDead() || !__instance.m_animator.GetBool("visible"))
		{
			return;
		}
		SkillsView skillsView = GetView(__instance, localPlayer);
		if (skillsView.Failed)
		{
			return;
		}
		try
		{
			skillsView.EnsureButton();
			skillsView.Update();
		}
		catch (Exception error)
		{
			skillsView.Fail(error);
		}
	}

	private static void ShowSkillsPostfix()
	{
		InventoryGui instance = InventoryGui.instance;
		Player localPlayer = Player.m_localPlayer;
		if (available && (bool)instance && (bool)localPlayer && !localPlayer.IsDead() && instance.m_animator.GetBool("visible"))
		{
			GetView(instance, localPlayer).OpenSkills();
		}
	}

	private static bool AllowCrafting(InventoryGui __instance)
	{
		return view == null || view.Gui != __instance || !view.Open;
	}

	private static void ShowPrefix(InventoryGui __instance)
	{
		CloseFor(__instance);
	}

	private static void HidePostfix(InventoryGui __instance)
	{
		CloseFor(__instance);
	}

	private static void CloseFor(InventoryGui gui)
	{
		if (view != null && view.Gui == gui)
		{
			view.CloseSkills();
		}
	}

	private static void DestroyPrefix(InventoryGui __instance)
	{
		if (view != null && view.Gui == __instance)
		{
			ReleaseView();
		}
	}

	private static void ReleaseView()
	{
		SkillsView skillsView = view;
		view = null;
		skillsView?.Dispose();
	}

	internal static void Shutdown()
	{
		available = false;
		ReleaseView();
	}
}
