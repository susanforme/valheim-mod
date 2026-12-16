using System;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class ContractInventorySync : MonoBehaviour
{
	[HarmonyPatch(typeof(Player), "OnSpawned")]
	private static class Attach
	{
		private static void Postfix(Player __instance)
		{
			if (__instance == Player.m_localPlayer && __instance.GetComponent<ContractInventorySync>() == null)
			{
				__instance.gameObject.AddComponent<ContractInventorySync>();
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "Changed")]
	private static class InventoryChanged
	{
		private static void Postfix(Inventory __instance)
		{
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer != null && __instance == localPlayer.GetInventory())
			{
				localPlayer.GetComponent<ContractInventorySync>()?.Refresh();
			}
		}
	}

	private float _nextCheck;

	private string _tokens = string.Empty;

	private float _retryAt;

	internal void Refresh()
	{
		_nextCheck = 0f;
		Update();
	}

	private void Update()
	{
		if (Time.time < _nextCheck)
		{
			return;
		}
		_nextCheck = Time.time + 1f;
		Player component = GetComponent<Player>();
		if (component == null || component != Player.m_localPlayer || ZNet.instance == null)
		{
			return;
		}
		string[] array = MultiplayerNetwork.ReportedOrderTokens(component);
		string text = string.Join("|", array);
		if (text == _tokens && Time.time < _retryAt)
		{
			return;
		}
		_tokens = text;
		_retryAt = Time.time + (MultiplayerNetwork.ContractAnswerFresh ? 8f : 2f);
		try
		{
			if (MultiplayerAuthority.CanMutatePersistentState())
			{
				MultiplayerIssuedLedger.Adopt(component.GetPlayerID(), array);
				MultiplayerNetwork.ApplyContractProgress(MultiplayerIssuedLedger.GetContractProgress(component));
			}
			else
			{
				MultiplayerNetwork.PublishContractPossession(component, array);
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Contract recovery sync failed: " + ex.Message);
		}
	}
}
