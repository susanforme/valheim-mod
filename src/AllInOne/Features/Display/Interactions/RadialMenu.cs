// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Valheim.UI;

namespace AllInOne.Display;

internal static class RadialMenuHover
{
	[HarmonyPatch]
	private static class KnownHoverMethods_Localize_AddRadialHint
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			return GetKnownHoverMethods();
		}

		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			return ReplaceLocalizationCall(instructions);
		}
	}

	[HarmonyPatch(typeof(RadialBase), "SelectStartElement")]
	private static class RadialBase_SelectStartElement_AdjustInitialMousePosition
	{
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			foreach (CodeInstruction instruction in instructions)
			{
				if (SetMousePositionMethod != null && SetInitialMousePositionMethod != null && instruction.Calls(SetMousePositionMethod))
				{
					CodeInstruction loadRadial = new CodeInstruction(OpCodes.Ldarg_0);
					loadRadial.labels.AddRange(instruction.labels);
					instruction.labels.Clear();
					yield return loadRadial;
					instruction.opcode = OpCodes.Call;
					instruction.operand = SetInitialMousePositionMethod;
				}
				yield return instruction;
			}
		}
	}

	[HarmonyPatch(typeof(Hud), "Awake")]
	private static class Hud_Awake_ApplyHoverTextWidth
	{
		[HarmonyPriority(0)]
		[HarmonyAfter(new string[] { "Azumatt.MinimalUI" })]
		private static void Postfix(Hud __instance)
		{
			ApplyHoverTextWidth(__instance);
		}
	}

	[HarmonyPatch(typeof(OpenRadialConfig), "TryOpenNonDefaultRadials")]
	private static class OpenRadialConfig_TryOpenNonDefaultRadials_UseSafeItemSearch
	{
		[HarmonyPriority(800)]
		private static bool Prefix(OpenRadialConfig __instance, RadialBase radial, ref bool __result)
		{
			if (!DisplayModule.Enabled)
			{
				return true;
			}
			Player localPlayer = Player.m_localPlayer;
			GameObject hoverObject = (localPlayer ? localPlayer.GetHoverObject() : null);
			if (!localPlayer || !CanOpenContextualRadial(hoverObject) || !RadialMenuItemSearch.IsSearchTarget(hoverObject))
			{
				return true;
			}
			if (!RadialMenuItemSearch.TryGetItems(localPlayer, hoverObject, out var items))
			{
				__result = false;
				return false;
			}
			if (items == null || items.Count <= 0)
			{
				if (RadialData.SO.OpenNormalRadialWhenHoverMenuFails)
				{
					__result = false;
				}
				else
				{
					radial?.QueuedClose();
					__result = true;
				}
				return false;
			}
			__instance.OpenItemMenu(radial, localPlayer, items, hoverObject);
			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(ItemGroupConfig), "AddElement")]
	private static class ItemGroupConfig_AddElement_UseSafeHoverCloseCheck
	{
		private static void Postfix(List<RadialMenuElement> elements, RadialBase radial)
		{
			if (!(radial == null) && radial.IsHoverMenu && (bool)radial.HoverObject && RadialMenuItemSearch.IsSearchTarget(radial.HoverObject) && elements != null && elements.Count != 0 && elements[elements.Count - 1] is ItemElement itemElement)
			{
				itemElement.AdvancedCloseOnInteract = delegate(RadialBase currentRadial, RadialArray<RadialMenuElement> _)
				{
					Player localPlayer = Player.m_localPlayer;
					return !localPlayer || !currentRadial.HoverObject || !RadialMenuItemSearch.CanUseItems(localPlayer, currentRadial.HoverObject, sendErrorMessage: false);
				};
			}
		}
	}

	[HarmonyPatch(typeof(OpenRadialConfig), "TryOpenNonDefaultRadials")]
	private static class OpenRadialConfig_TryOpenNonDefaultRadials_SuppressDefaultRadial
	{
		[HarmonyPriority(0)]
		private static void Postfix(RadialBase radial, ref bool __result)
		{
			if (__result || !DisplayModule.Enabled)
			{
				return;
			}
			ConfigEntry<bool> hoverRadialMenuSuppressDefault = DisplayModule.hoverRadialMenuSuppressDefault;
			if (hoverRadialMenuSuppressDefault != null && hoverRadialMenuSuppressDefault.Value)
			{
				Player localPlayer = Player.m_localPlayer;
				Hud instance = Hud.instance;
				if ((bool)localPlayer && (bool)localPlayer.GetHoverObject() && (bool)instance && (bool)instance.m_hoverName && instance.m_hoverName.isActiveAndEnabled && !string.IsNullOrWhiteSpace(instance.m_hoverName.text))
				{
					radial?.QueuedClose();
					__result = true;
				}
			}
		}
	}

	private const string UseKey = "$KEY_Use";

	private const string RadialKey = "$KEY_OpenRadial";

	private const string RadialHint = "[<color=yellow><b>$KEY_OpenRadial</b></color>] $settings_open_radial";

	private static readonly HashSet<Type> CanUseErrorTypes = new HashSet<Type>();

	private static RectTransform hoverTextTransform;

	private static float originalHoverTextWidth;

	private static readonly MethodInfo LocalizeMethod = AccessTools.Method(typeof(Localization), "Localize", new Type[1] { typeof(string) });

	private static readonly MethodInfo LocalizeHoverTextMethod = AccessTools.Method(typeof(RadialMenuHover), "LocalizeHoverText");

	private static readonly MethodInfo SetMousePositionMethod = AccessTools.Method(typeof(ZInput), "SetMousePosition", new Type[1] { typeof(Vector2) });

	private static readonly MethodInfo SetInitialMousePositionMethod = AccessTools.Method(typeof(RadialMenuHover), "SetInitialMousePosition", new Type[2]
	{
		typeof(Vector2),
		typeof(RadialBase)
	});

	private static bool CanOpenContextualRadial(GameObject hoverObject)
	{
		if (!hoverObject)
		{
			return false;
		}
		if ((hoverObject.TryGetComponentInParent<Catapult>(out var _) || hoverObject.TryGetComponentInParent<ShieldGenerator>(out var _) || hoverObject.TryGetComponentInParent<Chair>(out var _)) && !hoverObject.TryGetComponent<Switch>(out var _))
		{
			return false;
		}
		return hoverObject.GetComponentInParent<Interactable>() != null;
	}

	private static bool CanUseHoveredItems(Player player, GameObject hoverObject)
	{
		Type type = null;
		try
		{
			type = (hoverObject ? hoverObject.GetComponentsInParent<MonoBehaviour>().FirstOrDefault((MonoBehaviour component) => component is IHasHoverMenu || component is IHasHoverMenuExtended) : null)?.GetType();
			return RadialMenuItemSearch.CanUseItems(player, hoverObject, sendErrorMessage: false);
		}
		catch (Exception arg)
		{
			if (type == null || CanUseErrorTypes.Add(type))
			{
				DisplayModule.LogWarning(string.Format("Failed to evaluate contextual radial availability for '{0}'.{1}{2}", type?.FullName ?? "unknown type", Environment.NewLine, arg));
			}
		}
		return false;
	}

	internal static string AddRadialHint(string hoverText)
	{
		if (DisplayModule.Enabled)
		{
			ConfigEntry<bool> hoverRadialMenuHint = DisplayModule.hoverRadialMenuHint;
			if (hoverRadialMenuHint != null && hoverRadialMenuHint.Value && !string.IsNullOrWhiteSpace(hoverText) && hoverText.IndexOf("$KEY_OpenRadial", StringComparison.Ordinal) < 0)
			{
				Player localPlayer = Player.m_localPlayer;
				GameObject hoverObject = (localPlayer ? localPlayer.GetHoverObject() : null);
				if (!localPlayer || !CanOpenContextualRadial(hoverObject) || !CanUseHoveredItems(localPlayer, hoverObject))
				{
					return hoverText;
				}
				int num = hoverText.IndexOf("$KEY_Use", StringComparison.Ordinal);
				if (num < 0)
				{
					return hoverText;
				}
				int num2 = hoverText.IndexOf('\n', num);
				if (num2 < 0)
				{
					return hoverText + "\n[<color=yellow><b>$KEY_OpenRadial</b></color>] $settings_open_radial";
				}
				return hoverText.Insert(num2 + 1, "[<color=yellow><b>$KEY_OpenRadial</b></color>] $settings_open_radial\n");
			}
		}
		return hoverText;
	}

	private static string LocalizeHoverText(Localization localization, string hoverText)
	{
		return localization.Localize(AddRadialHint(hoverText));
	}

	private static void SetInitialMousePosition(Vector2 selectedPosition, RadialBase radial)
	{
		float t = ((DisplayModule.Enabled && DisplayModule.radialMenuInitialCursorDistance != null) ? Mathf.Clamp(DisplayModule.radialMenuInitialCursorDistance.Value, 0f, 2f) : 1f);
		Vector2 a = (((bool)radial && (bool)radial.m_elementInfo && (bool)radial.m_elementInfo.m_title) ? ((Vector2)radial.m_elementInfo.m_title.transform.position) : selectedPosition);
		ZInput.SetMousePosition(Vector2.LerpUnclamped(a, selectedPosition, t));
	}

	private static IEnumerable<MethodInfo> GetArmorStandHoverMethods()
	{
		IEnumerable<Type> nestedTypes = typeof(ArmorStand).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic);
		return from method in typeof(ArmorStand).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Concat(nestedTypes.SelectMany((Type type) => type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)))
			where method.Name.IndexOf("<Awake>", StringComparison.Ordinal) >= 0 && method.ReturnType == typeof(string) && method.GetParameters().Length == 0
			select method;
	}

	private static IEnumerable<MethodBase> GetKnownHoverMethods()
	{
		MethodBase[] source = new MethodBase[8]
		{
			AccessTools.Method(typeof(Fireplace), "GetHoverText"),
			AccessTools.Method(typeof(CookingStation), "GetHoverText"),
			AccessTools.Method(typeof(CookingStation), "OnHoverFuelSwitch"),
			AccessTools.Method(typeof(Smelter), "OnHoverAddFuel"),
			AccessTools.Method(typeof(Smelter), "OnHoverAddOre"),
			AccessTools.Method(typeof(ShieldGenerator), "OnHoverAddFuel"),
			AccessTools.Method(typeof(Turret), "GetHoverText"),
			AccessTools.Method(typeof(Switch), "GetHoverText")
		};
		return source.Where((MethodBase method) => method != null).Concat(GetArmorStandHoverMethods()).Concat(RadialMenuItemReceiver.GetHoverTextMethods())
			.Distinct();
	}

	private static IEnumerable<CodeInstruction> ReplaceLocalizationCall(IEnumerable<CodeInstruction> instructions)
	{
		foreach (CodeInstruction instruction in instructions)
		{
			if (LocalizeMethod != null && LocalizeHoverTextMethod != null && instruction.Calls(LocalizeMethod))
			{
				instruction.opcode = OpCodes.Call;
				instruction.operand = LocalizeHoverTextMethod;
			}
			yield return instruction;
		}
	}

	internal static void ApplyHoverTextWidth(Hud hud = null)
	{
		if ((object)hud == null)
		{
			hud = Hud.instance;
		}
		if ((bool)hud && (bool)hud.m_hoverName && DisplayModule.hoverTextWidth != null)
		{
			RectTransform rectTransform = hud.m_hoverName.rectTransform;
			if (hoverTextTransform != rectTransform)
			{
				hoverTextTransform = rectTransform;
				originalHoverTextWidth = rectTransform.rect.width;
			}
			rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, DisplayModule.Enabled ? DisplayModule.hoverTextWidth.Value : originalHoverTextWidth);
		}
	}
}

internal sealed class RadialMenuItemReceiver : MonoBehaviour, IHasHoverMenu
{
	private sealed class ReceiverDefinition
	{
		internal Type TargetType { get; }

		internal Func<bool> Enabled { get; }

		internal Func<Component, Player, IEnumerable<string>> GetItems { get; }

		internal Func<Component, Player, bool, bool> CanUseItems { get; }

		internal MethodBase[] HoverTextMethods { get; }

		internal bool OverrideTargetHoverMenu { get; }

		internal ReceiverDefinition(Type targetType, Func<bool> enabled, Func<Component, Player, IEnumerable<string>> getItems, Func<Component, Player, bool, bool> canUseItems, MethodBase[] hoverTextMethods, bool overrideTargetHoverMenu)
		{
			TargetType = targetType;
			Enabled = enabled;
			GetItems = getItems;
			CanUseItems = canUseItems;
			HoverTextMethods = hoverTextMethods;
			OverrideTargetHoverMenu = overrideTargetHoverMenu;
		}
	}

	[HarmonyPatch]
	private static class RegisteredReceiver_Initialize_AttachAdapter
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			return GetTargetInitializationMethods();
		}

		[HarmonyPriority(0)]
		private static void Postfix(object __instance)
		{
			if (__instance is Component targetComponent)
			{
				TryAttach(targetComponent);
			}
		}
	}

	private static readonly ReceiverDefinition[] Definitions = new ReceiverDefinition[2]
	{
		Create<Fermenter>(() => DisplayModule.radialMenuFermenterItemSelection?.Value ?? false, GetFermenterItems, CanUseFermenterItems, new MethodBase[1] { AccessTools.Method(typeof(Fermenter), "GetHoverText") }),
		Create<ShieldGenerator>(() => DisplayModule.radialMenuShieldGeneratorItemSelection?.Value ?? false, GetShieldGeneratorItems, CanUseShieldGeneratorItems, overrideTargetHoverMenu: true, new MethodBase[1] { AccessTools.Method(typeof(ShieldGenerator), "OnHoverAddFuel") })
	};

	private static readonly HashSet<Type> ErrorTypes = new HashSet<Type>();

	private Component target;

	private ReceiverDefinition definition;

	internal bool IsActive => target && definition != null && DisplayModule.Enabled && definition.Enabled();

	private static ReceiverDefinition Create<T>(Func<bool> enabled, Func<T, Player, IEnumerable<string>> getItems, Func<T, Player, bool, bool> canUseItems, params MethodBase[] hoverTextMethods) where T : Component
	{
		return Create(enabled, getItems, canUseItems, overrideTargetHoverMenu: false, hoverTextMethods);
	}

	private static ReceiverDefinition Create<T>(Func<bool> enabled, Func<T, Player, IEnumerable<string>> getItems, Func<T, Player, bool, bool> canUseItems, bool overrideTargetHoverMenu, params MethodBase[] hoverTextMethods) where T : Component
	{
		return new ReceiverDefinition(typeof(T), enabled, (Component component, Player player) => getItems((T)component, player), (Component component, Player player, bool sendErrorMessage) => canUseItems((T)component, player, sendErrorMessage), hoverTextMethods?.Where((MethodBase method) => method != null).ToArray() ?? Array.Empty<MethodBase>(), overrideTargetHoverMenu);
	}

	internal static IEnumerable<MethodBase> GetHoverTextMethods()
	{
		return Definitions.SelectMany((ReceiverDefinition receiver) => receiver.HoverTextMethods).Distinct();
	}

	private static IEnumerable<MethodBase> GetTargetInitializationMethods()
	{
		return (from receiver in Definitions
			select GetLifecycleMethod(receiver.TargetType, "Awake") ?? GetLifecycleMethod(receiver.TargetType, "Start") into method
			where method != null
			select method).Distinct();
	}

	private static MethodInfo GetLifecycleMethod(Type type, string name)
	{
		return type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
	}

	private static void TryAttach(Component targetComponent)
	{
		if (!targetComponent)
		{
			return;
		}
		ReceiverDefinition targetDefinition = Definitions.FirstOrDefault((ReceiverDefinition receiver) => receiver.TargetType.IsInstanceOfType(targetComponent));
		if (targetDefinition != null)
		{
			MonoBehaviour[] components = targetComponent.GetComponents<MonoBehaviour>();
			if (!components.Any((MonoBehaviour component) => !(component is RadialMenuItemReceiver) && (component is IHasHoverMenu || component is IHasHoverMenuExtended) && (!targetDefinition.OverrideTargetHoverMenu || component != targetComponent)))
			{
				RadialMenuItemReceiver radialMenuItemReceiver = components.OfType<RadialMenuItemReceiver>().FirstOrDefault() ?? targetComponent.gameObject.AddComponent<RadialMenuItemReceiver>();
				radialMenuItemReceiver.target = targetComponent;
				radialMenuItemReceiver.definition = targetDefinition;
			}
		}
	}

	public bool TryGetItems(Player player, out List<string> items)
	{
		return TryGetItems(player, sendErrorMessage: true, out items);
	}

	internal bool TryGetItems(Player player, bool sendErrorMessage, out List<string> items)
	{
		items = new List<string>();
		if (!IsActive)
		{
			return false;
		}
		try
		{
			if (!definition.CanUseItems(target, player, sendErrorMessage))
			{
				return true;
			}
			items = (definition.GetItems(target, player) ?? Enumerable.Empty<string>()).Where((string item) => !string.IsNullOrWhiteSpace(item)).Distinct().ToList();
			return true;
		}
		catch (Exception exception)
		{
			LogFailure(exception);
			return false;
		}
	}

	public bool CanUseItems(Player player, bool sendErrorMessage = true)
	{
		if (!IsActive)
		{
			return false;
		}
		try
		{
			return definition.CanUseItems(target, player, sendErrorMessage);
		}
		catch (Exception exception)
		{
			LogFailure(exception);
			return false;
		}
	}

	private void LogFailure(Exception exception)
	{
		Type type = definition?.TargetType;
		if (type == null || ErrorTypes.Add(type))
		{
			DisplayModule.LogWarning(string.Format("Failed to evaluate radial menu item receiver for '{0}'.{1}{2}", type?.FullName ?? "unknown type", Environment.NewLine, exception));
		}
	}

	private static IEnumerable<string> GetFermenterItems(Fermenter fermenter, Player _)
	{
		if (!fermenter || fermenter.m_conversion == null)
		{
			yield break;
		}
		foreach (Fermenter.ItemConversion conversion in fermenter.m_conversion)
		{
			if (conversion?.m_from != null)
			{
				yield return conversion.m_from.m_itemData.m_shared.m_name;
			}
		}
	}

	private static bool CanUseFermenterItems(Fermenter fermenter, Player player, bool sendErrorMessage)
	{
		if (!fermenter || !player || fermenter.m_nview == null || fermenter.m_nview.GetZDO() == null)
		{
			return false;
		}
		if (sendErrorMessage)
		{
			fermenter.UpdateCover(0f, forceUpdate: true);
		}
		if (!PrivateArea.CheckAccess(fermenter.transform.position, 0f, sendErrorMessage))
		{
			return false;
		}
		if (fermenter.GetStatus() != Fermenter.Status.Empty)
		{
			return false;
		}
		if (!fermenter.m_hasRoof)
		{
			if (sendErrorMessage)
			{
				player.Message(MessageHud.MessageType.Center, "$piece_fermenter_needroof");
			}
			return false;
		}
		if (fermenter.m_exposed)
		{
			if (sendErrorMessage)
			{
				player.Message(MessageHud.MessageType.Center, "$piece_fermenter_exposed");
			}
			return false;
		}
		if (RadialMenuItemSearch.HasAnyInventoryItem(player, from conversion in fermenter.m_conversion
			where conversion?.m_from != null
			select conversion.m_from.m_itemData.m_shared.m_name))
		{
			return true;
		}
		if (sendErrorMessage)
		{
			player.Message(MessageHud.MessageType.Center, "$msg_noprocessableitems");
		}
		return false;
	}

	private static IEnumerable<string> GetShieldGeneratorItems(ShieldGenerator shieldGenerator, Player _)
	{
		if (!shieldGenerator || shieldGenerator.m_fuelItems == null)
		{
			yield break;
		}
		foreach (ItemDrop fuelItem in shieldGenerator.m_fuelItems)
		{
			if (fuelItem != null)
			{
				yield return fuelItem.m_itemData.m_shared.m_name;
			}
		}
	}

	private static bool CanUseShieldGeneratorItems(ShieldGenerator shieldGenerator, Player player, bool sendErrorMessage)
	{
		if (!shieldGenerator || !player || shieldGenerator.m_nview == null || !shieldGenerator.m_nview.IsValid())
		{
			return false;
		}
		if (shieldGenerator.GetFuel() > (float)shieldGenerator.m_maxFuel - 1f)
		{
			if (sendErrorMessage)
			{
				player.Message(MessageHud.MessageType.Center, "$msg_itsfull");
			}
			return false;
		}
		if (shieldGenerator.m_fuelItems != null && shieldGenerator.m_fuelItems.Any((ItemDrop item) => item != null && player.GetInventory().HaveItem(item.m_itemData.m_shared.m_name)))
		{
			return true;
		}
		if (sendErrorMessage)
		{
			player.Message(MessageHud.MessageType.Center, "$msg_donthaveany $piece_shieldgenerator_fuelname");
		}
		return false;
	}
}

public static class RadialMenuItemSearch
{
	private static bool UseNativeItemSearch => DisplayModule.radialMenuUseNativeItemSearch?.Value ?? false;

	public static bool CanUseItems(Player player, GameObject hoverObject, bool sendErrorMessage = true)
	{
		if (!player || !hoverObject)
		{
			return false;
		}
		RadialMenuItemReceiver componentInParent = hoverObject.GetComponentInParent<RadialMenuItemReceiver>();
		if ((bool)componentInParent && !componentInParent.IsActive)
		{
			return false;
		}
		if (UseNativeItemSearch && TryGetNativeHoverMenu(hoverObject, out var hoverMenu, out var extendedHoverMenu))
		{
			return hoverMenu?.CanUseItems(player, sendErrorMessage) ?? extendedHoverMenu.CanUseItems(player, hoverObject.GetComponent<Switch>(), sendErrorMessage);
		}
		if ((bool)componentInParent)
		{
			return componentInParent.CanUseItems(player, sendErrorMessage);
		}
		if (!CanTryGetInventoryItems(hoverObject))
		{
			return false;
		}
		return CanUseInventoryItems(player, hoverObject, sendErrorMessage);
	}

	public static bool TryGetItems(Player player, GameObject hoverObject, out List<string> items, bool sendErrorMessage = true)
	{
		items = new List<string>();
		if (!player || !hoverObject)
		{
			return false;
		}
		RadialMenuItemReceiver componentInParent = hoverObject.GetComponentInParent<RadialMenuItemReceiver>();
		if ((bool)componentInParent && !componentInParent.IsActive)
		{
			return false;
		}
		if (UseNativeItemSearch && TryGetNativeHoverMenu(hoverObject, out var hoverMenu, out var extendedHoverMenu))
		{
			return hoverMenu?.TryGetItems(player, out items) ?? extendedHoverMenu.TryGetItems(player, hoverObject.GetComponent<Switch>(), out items);
		}
		if ((bool)componentInParent)
		{
			return componentInParent.TryGetItems(player, sendErrorMessage, out items);
		}
		if (!IsInventorySearchTarget(hoverObject) || !CanTryGetInventoryItems(hoverObject))
		{
			return false;
		}
		if (!CanUseItems(player, hoverObject, sendErrorMessage))
		{
			return true;
		}
		return TryGetInventoryItems(player, hoverObject, out items);
	}

	internal static bool IsSearchTarget(GameObject hoverObject)
	{
		if (!hoverObject)
		{
			return false;
		}
		RadialMenuItemReceiver componentInParent = hoverObject.GetComponentInParent<RadialMenuItemReceiver>();
		if ((bool)componentInParent)
		{
			return componentInParent.IsActive;
		}
		IHasHoverMenu hoverMenu;
		IHasHoverMenuExtended extendedHoverMenu;
		if (UseNativeItemSearch)
		{
			return TryGetNativeHoverMenu(hoverObject, out hoverMenu, out extendedHoverMenu);
		}
		return IsInventorySearchTarget(hoverObject) || TryGetNativeHoverMenu(hoverObject, out hoverMenu, out extendedHoverMenu);
	}

	internal static bool HasAnyInventoryItem(Player player, IEnumerable<string> itemNames)
	{
		Inventory inventory = player?.GetInventory();
		if (inventory == null || itemNames == null)
		{
			return false;
		}
		foreach (string itemName in itemNames)
		{
			if (!string.IsNullOrWhiteSpace(itemName) && inventory.HaveItem(itemName))
			{
				return true;
			}
		}
		return false;
	}

	private static bool TryGetNativeHoverMenu(GameObject hoverObject, out IHasHoverMenu hoverMenu, out IHasHoverMenuExtended extendedHoverMenu)
	{
		hoverMenu = null;
		extendedHoverMenu = null;
		MonoBehaviour[] componentsInParent = hoverObject.GetComponentsInParent<MonoBehaviour>();
		hoverMenu = componentsInParent.Where((MonoBehaviour component) => !(component is RadialMenuItemReceiver)).OfType<IHasHoverMenu>().FirstOrDefault();
		if (hoverMenu != null)
		{
			return true;
		}
		extendedHoverMenu = componentsInParent.OfType<IHasHoverMenuExtended>().FirstOrDefault();
		return extendedHoverMenu != null;
	}

	private static bool IsInventorySearchTarget(GameObject hoverObject)
	{
		return (bool)hoverObject.GetComponentInParent<Fireplace>() || (bool)hoverObject.GetComponentInParent<Turret>() || (bool)hoverObject.GetComponentInParent<CookingStation>() || (bool)hoverObject.GetComponentInParent<Smelter>() || (bool)hoverObject.GetComponentInParent<ArmorStand>();
	}

	private static bool CanTryGetInventoryItems(GameObject hoverObject)
	{
		Fireplace componentInParent = hoverObject.GetComponentInParent<Fireplace>();
		if ((object)componentInParent != null)
		{
			return !componentInParent.m_infiniteFuel;
		}
		CookingStation componentInParent2 = hoverObject.GetComponentInParent<CookingStation>();
		if ((object)componentInParent2 != null)
		{
			Switch component = hoverObject.GetComponent<Switch>();
			return component != null || !componentInParent2.m_addFoodSwitch;
		}
		ArmorStand componentInParent3 = hoverObject.GetComponentInParent<ArmorStand>();
		if ((object)componentInParent3 != null)
		{
			Switch switchRef = hoverObject.GetComponent<Switch>();
			return componentInParent3.m_slots.Any((ArmorStand.ArmorStandSlot slot) => slot.m_switch == switchRef);
		}
		return true;
	}

	private static IEnumerable<string> FurnaceInputs(Smelter furnace)
	{
		if (!furnace.m_nview || !furnace.m_nview.IsValid()) yield break;
		var selected = furnace.m_nview.GetZDO().GetString(SaveKeys.StationInput);
		foreach (var input in CraftFromContainers.ManualInputs(furnace, selected))
			if (StationRecipeMenu.Known(input)) yield return input.m_itemData.m_shared.m_name;
	}

	private static bool TryGetInventoryItems(Player player, GameObject hoverObject, out List<string> items)
	{
		items = new List<string>();
		Fireplace componentInParent = hoverObject.GetComponentInParent<Fireplace>();
		if ((object)componentInParent != null)
		{
			items.Add(componentInParent.m_fuelItem.m_itemData.m_shared.m_name);
			return true;
		}
		Turret componentInParent2 = hoverObject.GetComponentInParent<Turret>();
		if ((object)componentInParent2 != null)
		{
			if (componentInParent2.GetAmmo() > 0)
			{
				ItemDrop.ItemData itemData = FindTurretAmmoInInventory(componentInParent2, player.GetInventory(), onlyCurrentlyLoadableType: true);
				if (itemData != null)
				{
					items.Add(itemData.m_shared.m_name);
				}
			}
			else
			{
				items.AddRange(componentInParent2.m_allowedAmmo.Select((Turret.AmmoType ammoType) => ammoType.m_ammo.m_itemData.m_shared.m_name));
			}
			return true;
		}
		CookingStation componentInParent3 = hoverObject.GetComponentInParent<CookingStation>();
		if ((object)componentInParent3 != null)
		{
			Switch component = hoverObject.GetComponent<Switch>();
			if (!component && (bool)componentInParent3.m_addFoodSwitch)
			{
				return false;
			}
			if (component == null || component == componentInParent3.m_addFoodSwitch)
			{
				items.AddRange(from conversion in componentInParent3.m_conversion
					where conversion?.m_from != null
					select conversion.m_from.m_itemData.m_shared.m_name);
			}
			else if (component == componentInParent3.m_addFuelSwitch && componentInParent3.m_fuelItem != null)
			{
				items.Add(componentInParent3.m_fuelItem.m_itemData.m_shared.m_name);
			}
			return true;
		}
		Smelter componentInParent4 = hoverObject.GetComponentInParent<Smelter>();
		if ((object)componentInParent4 != null)
		{
			Switch component2 = hoverObject.GetComponent<Switch>();
			if (component2 == componentInParent4.m_addOreSwitch)
			{
				items.AddRange(FurnaceInputs(componentInParent4));
			}
			else if (component2 == componentInParent4.m_addWoodSwitch && componentInParent4.m_fuelItem != null)
			{
				items.Add(componentInParent4.m_fuelItem.m_itemData.m_shared.m_name);
			}
			return true;
		}
		ArmorStand componentInParent5 = hoverObject.GetComponentInParent<ArmorStand>();
		if ((object)componentInParent5 != null)
		{
			Switch switchRef = hoverObject.GetComponent<Switch>();
			ArmorStand.ArmorStandSlot armorStandSlot = componentInParent5.m_slots.FirstOrDefault((ArmorStand.ArmorStandSlot candidate) => candidate.m_switch == switchRef);
			if (armorStandSlot == null)
			{
				return false;
			}
			items.Add("type");
			items.AddRange(armorStandSlot.m_supportedTypes.Select((ItemDrop.ItemData.ItemType type) => type.ToString()));
			return true;
		}
		return false;
	}

	private static bool CanUseInventoryItems(Player player, GameObject hoverObject, bool sendErrorMessage)
	{
		Inventory inventory = player.GetInventory();
		Fireplace componentInParent = hoverObject.GetComponentInParent<Fireplace>();
		if ((object)componentInParent != null)
		{
			if (componentInParent.m_infiniteFuel)
			{
				return false;
			}
			string name = componentInParent.m_fuelItem.m_itemData.m_shared.m_name;
			if (!inventory.HaveItem(name))
			{
				if (sendErrorMessage)
				{
					player.Message(MessageHud.MessageType.Center, "$msg_outof " + name);
				}
				return false;
			}
			if ((float)Mathf.CeilToInt(componentInParent.m_nview.GetZDO().GetFloat(ZDOVars.s_fuel)) < componentInParent.m_maxFuel)
			{
				return true;
			}
			if (sendErrorMessage)
			{
				player.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$msg_cantaddmore", name));
			}
			return false;
		}
		Turret componentInParent2 = hoverObject.GetComponentInParent<Turret>();
		if ((object)componentInParent2 != null)
		{
			if (componentInParent2.GetAmmo() >= componentInParent2.m_maxAmmo)
			{
				if (sendErrorMessage)
				{
					player.Message(MessageHud.MessageType.Center, "$msg_itsfull");
				}
				return false;
			}
			ItemDrop.ItemData itemData = FindTurretAmmoInInventory(componentInParent2, inventory, onlyCurrentlyLoadableType: true);
			if (componentInParent2.GetAmmo() > 0 && itemData == null)
			{
				if (sendErrorMessage)
				{
					ItemDrop itemDrop = ZNetScene.instance.GetPrefab(componentInParent2.GetAmmoType())?.GetComponent<ItemDrop>();
					if (itemDrop != null)
					{
						player.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$msg_turretotherammo") + Localization.instance.Localize(itemDrop.m_itemData.m_shared.m_name));
					}
				}
				return false;
			}
			if (FindTurretAmmoInInventory(componentInParent2, inventory, onlyCurrentlyLoadableType: false) != null)
			{
				return true;
			}
			if (sendErrorMessage)
			{
				player.Message(MessageHud.MessageType.Center, "$msg_noturretammo");
			}
			return false;
		}
		CookingStation componentInParent3 = hoverObject.GetComponentInParent<CookingStation>();
		if ((object)componentInParent3 != null)
		{
			Switch component = hoverObject.GetComponent<Switch>();
			if (component == null || component == componentInParent3.m_addFoodSwitch)
			{
				if (componentInParent3.m_requireFire && !componentInParent3.IsFireLit())
				{
					if (sendErrorMessage)
					{
						player.Message(MessageHud.MessageType.Center, "$msg_needfire");
					}
					return false;
				}
				if (componentInParent3.GetFreeSlot() == -1)
				{
					if (sendErrorMessage)
					{
						player.Message(MessageHud.MessageType.Center, "$msg_nocookroom");
					}
					return false;
				}
				if (HasAnyInventoryItem(player, from conversion in componentInParent3.m_conversion
					where conversion?.m_from != null
					select conversion.m_from.m_itemData.m_shared.m_name))
				{
					return true;
				}
				if (sendErrorMessage)
				{
					player.Message(MessageHud.MessageType.Center, "$msg_nocookitems");
				}
				return false;
			}
			if (component != componentInParent3.m_addFuelSwitch || componentInParent3.m_fuelItem == null)
			{
				return false;
			}
			if (componentInParent3.GetFuel() > (float)componentInParent3.m_maxFuel - 1f)
			{
				if (sendErrorMessage)
				{
					player.Message(MessageHud.MessageType.Center, "$msg_itsfull");
				}
				return false;
			}
			string name2 = componentInParent3.m_fuelItem.m_itemData.m_shared.m_name;
			if (inventory.HaveItem(name2))
			{
				return true;
			}
			if (sendErrorMessage)
			{
				player.Message(MessageHud.MessageType.Center, "$msg_donthaveany " + name2);
			}
			return false;
		}
		Smelter componentInParent4 = hoverObject.GetComponentInParent<Smelter>();
		if ((object)componentInParent4 != null)
		{
			Switch component2 = hoverObject.GetComponent<Switch>();
			if (component2 == componentInParent4.m_emptyOreSwitch)
			{
				return false;
			}
			if (component2 == componentInParent4.m_addOreSwitch)
			{
				if (!componentInParent4.m_nview || !componentInParent4.m_nview.IsValid()) return false;
				if (componentInParent4.GetQueueSize() >= componentInParent4.m_maxOre)
				{
					if (sendErrorMessage)
					{
						player.Message(MessageHud.MessageType.Center, "$msg_itsfull");
					}
					return false;
				}
				if (HasAnyInventoryItem(player, FurnaceInputs(componentInParent4)))
				{
					return true;
				}
				if (sendErrorMessage)
				{
					player.Message(MessageHud.MessageType.Center, "$msg_noprocessableitems");
				}
				return false;
			}
			if (component2 != componentInParent4.m_addWoodSwitch || componentInParent4.m_fuelItem == null)
			{
				return false;
			}
			if (componentInParent4.GetFuel() > (float)componentInParent4.m_maxFuel - 1f)
			{
				if (sendErrorMessage)
				{
					player.Message(MessageHud.MessageType.Center, "$msg_itsfull");
				}
				return false;
			}
			string name3 = componentInParent4.m_fuelItem.m_itemData.m_shared.m_name;
			if (inventory.HaveItem(name3))
			{
				return true;
			}
			if (sendErrorMessage)
			{
				player.Message(MessageHud.MessageType.Center, "$msg_donthaveany " + name3);
			}
			return false;
		}
		ArmorStand componentInParent5 = hoverObject.GetComponentInParent<ArmorStand>();
		if ((object)componentInParent5 != null)
		{
			Switch switchRef = hoverObject.GetComponent<Switch>();
			return componentInParent5.m_slots.Any((ArmorStand.ArmorStandSlot slot) => slot.m_switch == switchRef);
		}
		return false;
	}

	private static ItemDrop.ItemData FindTurretAmmoInInventory(Turret turret, Inventory inventory, bool onlyCurrentlyLoadableType)
	{
		if (turret == null || inventory == null)
		{
			return null;
		}
		string text = ((onlyCurrentlyLoadableType && turret.HasAmmo()) ? turret.GetAmmoType() : null);
		ItemDrop.ItemData result = null;
		int num = int.MaxValue;
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			if (allItem != null && (allItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Ammo || allItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.AmmoNonEquipable || allItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable) && !(allItem.m_shared.m_ammoType != turret.m_ammoType) && (text == null || !(allItem.m_dropPrefab?.name != text)))
			{
				int num2 = allItem.m_gridPos.y * inventory.GetWidth() + allItem.m_gridPos.x;
				if (num2 < num)
				{
					num = num2;
					result = allItem;
				}
			}
		}
		return result;
	}
}
