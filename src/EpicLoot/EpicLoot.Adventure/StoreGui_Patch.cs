using System;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.Adventure;

[HarmonyPatch(typeof(StoreGui))]
public static class StoreGui_Patch
{
	public static GameObject MerchantPanel;

	public static GameObject TemperPanel;

	[HarmonyPatch("Show")]
	[HarmonyFinalizer]
	public static void Show_Finalizer(StoreGui __instance)
	{
		try
		{
			OpenPanelFor(__instance);
		}
		catch (Exception arg)
		{
			EpicLoot.LogErrorForce($"[StoreGui] Failed to open the EpicLoot trader panel:\n{arg}");
		}
	}

	private static void OpenPanelFor(StoreGui __instance)
	{
		if (!EpicLoot.IsAdventureModeEnabled() || __instance == null || __instance.m_trader == null)
		{
			return;
		}
		if (__instance.m_trader.m_name == "$npc_hildir")
		{
			Transform transform = __instance.transform.Find("TemperPanel");
			if (transform != null)
			{
				TemperPanel = transform.gameObject;
			}
			else
			{
				if (TemperPanel != null)
				{
					UnityEngine.Object.Destroy(TemperPanel);
				}
				global::EpicLoot.TemperPanel.LoadFonts();
				TemperPanel = UnityEngine.Object.Instantiate(EpicAssets.TemperPanel, __instance.transform, worldPositionStays: false);
				TemperPanel.name = "TemperPanel";
			}
			TemperPanel.GetComponent<TemperPanel>().Show(Player.m_localPlayer);
		}
		else
		{
			if (__instance.m_trader.m_name != "$npc_haldor")
			{
				return;
			}
			Transform transform2 = __instance.transform.Find("MerchantPanel");
			if (transform2 != null)
			{
				MerchantPanel = transform2.gameObject;
			}
			else
			{
				if (MerchantPanel != null)
				{
					UnityEngine.Object.Destroy(MerchantPanel);
				}
				MerchantPanel = UnityEngine.Object.Instantiate(EpicAssets.MerchantPanel, __instance.transform, worldPositionStays: false);
				MerchantPanel.name = "MerchantPanel";
				MerchantPanel.AddComponent<MerchantPanel>();
			}
			MerchantPanel.SetActive(value: true);
		}
	}

	[HarmonyPatch("Hide")]
	[HarmonyPostfix]
	public static void Hide(StoreGui __instance)
	{
		if (MerchantPanel != null)
		{
			MerchantPanel.SetActive(value: false);
		}
		if ((bool)global::EpicLoot.TemperPanel.Instance)
		{
			global::EpicLoot.TemperPanel.Instance.Hide();
		}
	}

	[HarmonyPatch("OnDestroy")]
	[HarmonyPostfix]
	public static void OnDestroy(StoreGui __instance)
	{
		MerchantPanel = null;
		TemperPanel = null;
	}
}
