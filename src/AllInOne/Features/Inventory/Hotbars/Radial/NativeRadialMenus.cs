using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Valheim.UI;

namespace AllInOne.InventoryFeatures;

internal static class NativeRadialMenus
{
	private sealed class ConstructionScope
	{
		internal readonly RadialBase Radial;

		internal readonly ConstructionScope Previous;

		internal ConstructionScope(RadialBase radial, ConstructionScope previous)
		{
			Radial = radial;
			Previous = previous;
		}
	}

	[HarmonyPatch(typeof(RadialBase), "ConstructRadial")]
	private static class RadialBase_ConstructRadial_QuickBarsEntry
	{
		private static void Prefix(RadialBase __instance, ref List<RadialMenuElement> elements, out ConstructionScope __state)
		{
			__state = null;
			if (!(__instance.CurrentConfig is HotbarGroupConfig) || !QuickBarsRadialConfig.HasAvailableSlots() || elements == null || elements.Count != 8)
			{
				return;
			}
			foreach (RadialMenuElement element in elements)
			{
				if (!(element is ItemElement) && !(element is EmptyElement))
				{
					return;
				}
			}
			List<RadialMenuElement> list = new List<RadialMenuElement>(4);
			bool flag = false;
			try
			{
				List<RadialMenuElement> list2 = new List<RadialMenuElement>(new RadialMenuElement[12]);
				BackElement backElement = Object.Instantiate(RadialData.SO.BackElement);
				list.Add(backElement);
				backElement.Init(__instance);
				list2[0] = backElement;
				for (int i = 0; i < 8; i++)
				{
					list2[(i < 4) ? (i + 8) : (i - 3)] = elements[i];
				}
				GroupElement groupElement = Object.Instantiate(RadialData.SO.GroupElement);
				list.Add(groupElement);
				groupElement.name = "ExtraSlotsQuickBarsRadialEntry";
				groupElement.Init(new QuickBarsRadialConfig(), __instance.CurrentConfig, __instance);
				list2[6] = groupElement;
				int[] array = new int[2] { 5, 7 };
				foreach (int index in array)
				{
					EmptyElement emptyElement = Object.Instantiate(RadialData.SO.EmptyElement);
					list.Add(emptyElement);
					emptyElement.Init();
					list2[index] = emptyElement;
				}
				constructionScopes.TryGetValue(__instance, out var value);
				__state = new ConstructionScope(__instance, value);
				constructionScopes[__instance] = __state;
				__instance.StartOffset = 0;
				if (!__instance.IsRefresh)
				{
					__instance.StartItemIndex = 0;
				}
				elements = list2;
				flag = true;
			}
			finally
			{
				if (!flag)
				{
					foreach (RadialMenuElement item in list)
					{
						if ((bool)item)
						{
							Object.Destroy(item.gameObject);
						}
					}
				}
			}
		}

		private static void Finalizer(ConstructionScope __state)
		{
			if (__state != null && constructionScopes.TryGetValue(__state.Radial, out var value) && value == __state)
			{
				if (__state.Previous == null)
				{
					constructionScopes.Remove(__state.Radial);
				}
				else
				{
					constructionScopes[__state.Radial] = __state.Previous;
				}
			}
		}
	}

	[HarmonyPatch(typeof(RadialBase), "SetElementsPerLayer")]
	private static class RadialBase_SetElementsPerLayer_QuickBars
	{
		private static bool Prefix(RadialBase __instance)
		{
			if (!(__instance.CurrentConfig is QuickBarsRadialConfig) && !constructionScopes.ContainsKey(__instance))
			{
				return true;
			}
			int num = ((__instance.CurrentConfig is QuickBarsRadialConfig) ? 13 : 12);
			if (__instance.MaxElementsPerLayer != num || __instance.m_segmentSize == 0f)
			{
				__instance.MaxElementsPerLayer = num;
				__instance.UpdateSegmentInfo();
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(RadialBase), "CenterBackButton")]
	private static class RadialBase_CenterBackButton_QuickBars
	{
		private static bool Prefix(RadialBase __instance)
		{
			return !(__instance.CurrentConfig is QuickBarsRadialConfig) && !constructionScopes.ContainsKey(__instance);
		}
	}

	[HarmonyPatch(typeof(RadialBase), "SetRadialLayout")]
	private static class RadialBase_SetRadialLayout_QuickBars
	{
		private static void Postfix(RadialBase __instance)
		{
			if (__instance.CurrentConfig is QuickBarsRadialConfig quickBarsRadialConfig)
			{
				quickBarsRadialConfig.ApplyLayout(__instance);
			}
			else
			{
				if (!IsExtendedHotbar(__instance))
				{
					return;
				}
				int[] array = new int[2] { 5, 7 };
				foreach (int index in array)
				{
					RadialMenuElement element = __instance.m_elements.GetElement(index);
					if ((bool)element.Background)
					{
						element.Background.enabled = false;
					}
					if ((bool)element.Icon)
					{
						element.Icon.gameObject.SetActive(value: false);
					}
				}
			}
		}
	}

	[HarmonyPatch(typeof(RadialBase), "UpdateSelection")]
	private static class RadialBase_UpdateSelection_QuickBarsGaps
	{
		private static void Prefix(RadialBase __instance)
		{
			if ((__instance.m_index == 5 || __instance.m_index == 7) && IsExtendedHotbar(__instance))
			{
				__instance.m_index = -1;
			}
		}
	}

	[HarmonyPatch(typeof(RadialBase), "SelectStartElement")]
	private static class RadialBase_SelectStartElement_QuickBars
	{
		private static bool Prefix(RadialBase __instance)
		{
			return !(__instance.CurrentConfig is QuickBarsRadialConfig quickBarsRadialConfig) || !quickBarsRadialConfig.SelectStart(__instance);
		}
	}

	[HarmonyPatch(typeof(RadialBase), "OnUpdateCursorInput")]
	private static class RadialBase_OnUpdateCursorInput_QuickBars
	{
		private static bool Prefix(RadialBase __instance, Vector2 newInput)
		{
			return !(__instance.CurrentConfig is QuickBarsRadialConfig quickBarsRadialConfig) || !quickBarsRadialConfig.UpdateCursor(__instance, newInput);
		}
	}

	[HarmonyPatch(typeof(RadialBase), "Update")]
	private static class RadialBase_Update_QuickBars
	{
		private static void Prefix(RadialBase __instance)
		{
			if (__instance.Active && !__instance.m_isClosing && !__instance.m_closeQueued && __instance.CurrentConfig is QuickBarsRadialConfig quickBarsRadialConfig && (bool)Player.m_localPlayer && !Player.m_localPlayer.IsDead() && __instance.m_queuedOpenConfigs.openConfig == null && quickBarsRadialConfig.NeedsRefresh)
			{
				if (QuickBarsRadialConfig.HasAvailableSlots())
				{
					__instance.Refresh();
				}
				else
				{
					__instance.Back();
				}
			}
		}
	}

	private const string EntryObjectName = "ExtraSlotsQuickBarsRadialEntry";

	private const int HotbarElementsPerLayer = 12;

	private static readonly Dictionary<RadialBase, ConstructionScope> constructionScopes = new Dictionary<RadialBase, ConstructionScope>();

	private static bool IsExtendedHotbar(RadialBase radial)
	{
		return radial.CurrentConfig is HotbarGroupConfig && radial.m_elements != null && radial.m_elements.Count == 12 && radial.m_elements.GetElement(6) is GroupElement groupElement && groupElement.name == "ExtraSlotsQuickBarsRadialEntry";
	}
}
