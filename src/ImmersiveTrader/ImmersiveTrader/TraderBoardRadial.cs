using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using ImmersiveTrader.Models;
using UnityEngine;
using UnityEngine.UI;
using Valheim.UI;

namespace ImmersiveTrader;

internal static class TraderBoardRadial
{
	private static readonly List<ScriptableObject> OpenConfigs = new List<ScriptableObject>();

	private static readonly MethodInfo? SetName = AccessTools.PropertySetter(typeof(RadialMenuElement), "Name");

	private static readonly MethodInfo? SetSubTitle = AccessTools.PropertySetter(typeof(RadialMenuElement), "SubTitle");

	private static readonly MethodInfo? SetDescription = AccessTools.PropertySetter(typeof(RadialMenuElement), "Description");

	private static readonly FieldInfo? IconField = AccessTools.Field(typeof(RadialMenuElement), "m_icon");

	private static readonly MethodInfo? SharedClone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly MethodInfo? HoverMenuSetter = AccessTools.PropertySetter(typeof(ItemElement), "HoverMenuInteract");

	internal static bool TryOpen(Player player, TraderDefinition trader, MonoBehaviour host, Action onFailure, bool goods = false, Vector3? origin = null)
	{
		RadialBase radialBase = ((Hud.instance != null) ? Hud.instance.m_radialMenu : null);
		if (radialBase == null)
		{
			Plugin.Log.LogWarning("Board wheel: Hud.m_radialMenu is missing.");
			return false;
		}
		if (!EnsureRadialData())
		{
			return false;
		}
		if (Hud.InRadial())
		{
			return true;
		}
		try
		{
			TraderActivityService.HandInFinished(player, trader.Id);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Hand-in of finished contracts failed: " + ex.Message);
		}
		MultiplayerNetwork.SendHandshake();
		if (!radialBase.gameObject.activeInHierarchy)
		{
			radialBase.gameObject.SetActive(value: true);
		}
		host.StartCoroutine(OpenNextFrame(radialBase, player, trader, onFailure, goods, origin ?? host.transform.position));
		return true;
	}

	private static IEnumerator OpenNextFrame(RadialBase radial, Player player, TraderDefinition trader, Action onFailure, bool goods, Vector3 origin)
	{
		for (int attempt = 1; attempt <= 2; attempt++)
		{
			yield return null;
			foreach (ScriptableObject openConfig in OpenConfigs)
			{
				if (openConfig != null)
				{
					UnityEngine.Object.Destroy(openConfig);
				}
			}
			OpenConfigs.Clear();
			BoardRootConfig boardRootConfig = Create<BoardRootConfig>();
			boardRootConfig.Setup(player, trader, goods, origin);
			try
			{
				if (!radial.gameObject.activeInHierarchy)
				{
					radial.gameObject.SetActive(value: true);
				}
				radial.CanOpen = true;
				radial.Open(boardRootConfig);
			}
			catch (Exception arg)
			{
				Plugin.Log.LogWarning($"Board wheel could not open for {trader.Id}: {arg}");
			}
			yield return null;
			if (Hud.InRadial())
			{
				yield break;
			}
		}
		Plugin.Log.LogWarning($"Board wheel for {trader.Id} did not open (CanOpen={radial.CanOpen}, active={radial.gameObject.activeInHierarchy}); using the trade window.");
		onFailure();
	}

	private static bool EnsureRadialData()
	{
		if (RadialData.SO == null)
		{
			RadialDataSO radialDataSO = Resources.FindObjectsOfTypeAll<RadialDataSO>().FirstOrDefault();
			if (radialDataSO != null)
			{
				RadialData.Init(radialDataSO);
			}
		}
		RadialDataSO sO = RadialData.SO;
		if (sO == null)
		{
			Plugin.Log.LogWarning("Board wheel: RadialDataSO not found.");
			return false;
		}
		if (sO.EmoteElement == null)
		{
			Plugin.Log.LogWarning("Board wheel: RadialDataSO.EmoteElement is missing.");
			return false;
		}
		return true;
	}

	internal static void SetControls(RadialBase radial)
	{
		radial.SetXYControls();
		radial.SetItemInteractionControls();
		Func<bool> confirm = radial.GetConfirm;
		float openedAt = Time.time;
		if (confirm != null)
		{
			radial.GetConfirm = () => Time.time > openedAt + 0.3f && confirm();
		}
		radial.GetReleaseToUse = () => false;
	}

	internal static T Create<T>() where T : ScriptableObject
	{
		T val = ScriptableObject.CreateInstance<T>();
		val.hideFlags = HideFlags.DontSave;
		OpenConfigs.Add(val);
		return val;
	}

	internal static RadialMenuElement Element(string name, string subTitle, string description, Sprite? icon, Func<bool> interact, bool closeAfter)
	{
		EmoteElement emoteElement = UnityEngine.Object.Instantiate(RadialData.SO.EmoteElement);
		SetName?.Invoke(emoteElement, new object[1] { name });
		SetSubTitle?.Invoke(emoteElement, new object[1] { subTitle });
		SetDescription?.Invoke(emoteElement, new object[1] { description });
		emoteElement.Interact = interact;
		emoteElement.CloseOnInteract = () => closeAfter;
		if (IconField?.GetValue(emoteElement) is Image image)
		{
			image.gameObject.SetActive(icon != null);
			if (icon != null)
			{
				image.sprite = icon;
			}
		}
		return emoteElement;
	}

	internal static RadialMenuElement ContractElement(TraderDefinition trader, TraderActivityDefinition contract, int reputationLevel, Func<bool> take)
	{
		int num = ContractTargets.Required(contract, reputationLevel);
		string text = ContractTargets.Describe(contract.TargetPrefab, num);
		GameObject gameObject = ObjectDB.instance?.GetItemPrefab(ContractRegistry.GetPrefabName(contract.Id));
		ItemDrop itemDrop = ((gameObject != null) ? gameObject.GetComponent<ItemDrop>() : null);
		if (itemDrop == null || RadialData.SO.ItemElement == null)
		{
			return Element(contract.Title, text, Tr.F("Reward: +{0:0} levels ({1})", contract.RewardSkillLevels, contract.RewardSkill), ContractIconRegistry.ForSkill(contract.RewardSkill), take, closeAfter: true);
		}
		ItemDrop.ItemData itemData = itemDrop.m_itemData.Clone();
		itemData.m_dropPrefab = gameObject;
		itemData.m_stack = 1;
		ContractMetadata.Stamp(itemData, contract.Id, trader.Id, 0, num, rare: false, contract.RewardSkill);
		ItemElement itemElement = UnityEngine.Object.Instantiate(RadialData.SO.ItemElement);
		itemElement.Init(itemData);
		SetName?.Invoke(itemElement, new object[1] { contract.Title });
		MethodInfo? setSubTitle = SetSubTitle;
		if ((object)setSubTitle != null)
		{
			object[] array = new object[1];
			string text2 = WaitText(trader.Id, "contract", contract.Id);
			array[0] = ((text2 != null) ? text2 : (HeldText(contract.Id) ?? text));
			setSubTitle.Invoke(itemElement, array);
		}
		itemElement.Interact = take;
		itemElement.CloseOnInteract = () => true;
		itemElement.SecondaryInteract = () => false;
		itemElement.TryOpenSubRadial = (RadialBase _, int _) => false;
		try
		{
			HoverMenuSetter?.Invoke(itemElement, new object[1]);
		}
		catch
		{
		}
		return itemElement;
	}

	private static string? WaitText(string traderId, string kind, string id)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return null;
		}
		int num = ItemPurchaseCooldown.DaysLeftForDisplay(localPlayer, traderId, kind, id, ActivitySettings.PurchaseDays(kind));
		if (num <= 0)
		{
			return null;
		}
		return Tr.F("Available in {0} Valheim day{1}", num, (num == 1) ? "" : "s");
	}

	private static string? HeldText(string contractId)
	{
		Player player = Player.m_localPlayer;
		if (player == null)
		{
			return null;
		}
		if (!player.GetInventory().GetAllItems().Any((ItemDrop.ItemData x) => ItemOwnership.IsContractOwner(x, player) && ContractMetadata.TryRead(x, out string contractId2, out string _, out int _) && contractId2 == contractId))
		{
			return null;
		}
		return Tr.T("You hold this contract");
	}

	internal static RadialMenuElement CargoElement(TreasureDefinition cargo, Func<bool> buy)
	{
		GameObject gameObject = ObjectDB.instance?.GetItemPrefab("ImmersiveTrader_" + cargo.Id);
		ItemDrop itemDrop = ((gameObject != null) ? gameObject.GetComponent<ItemDrop>() : null);
		if (itemDrop == null || RadialData.SO.ItemElement == null)
		{
			return Element(cargo.DisplayName, Tr.T("10 coins"), Tr.T("Trade shipment. Deliver it to another trader."), CargoPresentation.IconFor(cargo.Id, cargo.DisplayName), buy, closeAfter: true);
		}
		ItemDrop.ItemData itemData = itemDrop.m_itemData.Clone();
		itemData.m_dropPrefab = gameObject;
		itemData.m_stack = 1;
		if (SharedClone?.Invoke(itemDrop.m_itemData.m_shared, null) is ItemDrop.ItemData.SharedData sharedData)
		{
			sharedData.m_description = Tr.F("{0}\n\n<color=yellow>Price: 10 coins</color>\nTrade shipment: deliver it to another trader.", sharedData.m_description);
			sharedData.m_value = 10;
			itemData.m_shared = sharedData;
		}
		ItemElement itemElement = UnityEngine.Object.Instantiate(RadialData.SO.ItemElement);
		itemElement.Init(itemData);
		SetName?.Invoke(itemElement, new object[1] { cargo.DisplayName });
		SetSubTitle?.Invoke(itemElement, new object[1] { WaitText(TreasureRegistry.GetOwnerTraderId(cargo.Id), "cargo", cargo.Id) ?? "10 coins" });
		itemElement.Interact = buy;
		itemElement.CloseOnInteract = () => true;
		itemElement.SecondaryInteract = () => false;
		itemElement.TryOpenSubRadial = (RadialBase _, int _) => false;
		try
		{
			HoverMenuSetter?.Invoke(itemElement, new object[1]);
		}
		catch
		{
		}
		return itemElement;
	}
}
