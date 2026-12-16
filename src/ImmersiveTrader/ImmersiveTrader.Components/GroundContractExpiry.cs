using System;
using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class GroundContractExpiry : MonoBehaviour
{
	private const string DroppedAtKey = "ImmersiveTrader_contract_dropped_at";

	private const double DroppedItemLifetime = 12600.0;

	private double Lifetime()
	{
		ItemDrop.ItemData itemData = GetComponent<ItemDrop>()?.m_itemData;
		if (itemData != null && ContractMetadata.TryRead(itemData, out string _, out string traderId, out int progress) && ContractExpiry.Limited(traderId))
		{
			return ContractExpiry.LifetimeSeconds;
		}
		if (itemData != null && TreasureMetadata.TryRead(itemData, out string sourceTraderId, out progress) && CargoExpiry.Limited(sourceTraderId))
		{
			return CargoExpiry.LifetimeSeconds;
		}
		return 12600.0;
	}

	private IEnumerator Start()
	{
		ZNetView view = GetComponent<ZNetView>();
		while (view != null && !view.IsValid())
		{
			yield return new WaitForSeconds(2f);
		}
		if (view == null)
		{
			yield break;
		}
		while (true)
		{
			if (view.IsOwner() && ZNet.instance != null)
			{
				ZDO zDO = view.GetZDO();
				if (zDO != null)
				{
					long num = zDO.GetLong("ImmersiveTrader_contract_dropped_at", 0L);
					double timeSeconds = ZNet.instance.GetTimeSeconds();
					if (num == 0L)
					{
						zDO.Set("ImmersiveTrader_contract_dropped_at", (long)Math.Max(1.0, Math.Floor(timeSeconds)));
					}
					else if (timeSeconds - (double)num >= Lifetime())
					{
						break;
					}
				}
			}
			yield return new WaitForSeconds(30f);
		}
		ReportLost();
		ZNetScene.instance.Destroy(gameObject);
	}

	private void ReportLost()
	{
		try
		{
			ItemDrop component = GetComponent<ItemDrop>();
			if (component == null)
			{
				return;
			}
			AccessTools.Method(typeof(ItemDrop), "Load")?.Invoke(component, null);
			ItemDrop.ItemData itemData = component.m_itemData;
			if (itemData != null)
			{
				bool flag = Utils.GetPrefabName(gameObject).StartsWith("ImmersiveTrader_ContractScroll", StringComparison.Ordinal);
				string text = (flag ? ContractMetadata.GetAuthorityToken(itemData) : TreasureMetadata.GetAuthorityToken(itemData));
				if (!string.IsNullOrEmpty(text))
				{
					MultiplayerNetwork.ReportOrderLost(text, flag ? "contract" : "cargo");
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Lost order could not be reported: " + ex.Message);
		}
	}
}
