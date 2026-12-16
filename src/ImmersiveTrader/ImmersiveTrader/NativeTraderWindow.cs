using System;
using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Components;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

public static class NativeTraderWindow
{
	private static GameObject? activeHelper;

	private static readonly Dictionary<Trader.TradeItem, TraderOfferDefinition> OrdinarySales = new Dictionary<Trader.TradeItem, TraderOfferDefinition>();

	internal static int OpeningFrame { get; private set; } = -1000;

	internal static bool HasActiveHelper => activeHelper != null;

	public static GameObject? ActiveNpc
	{
		get
		{
			if (!(activeHelper == null))
			{
				return activeHelper.transform.parent?.gameObject;
			}
			return null;
		}
	}

	internal static void KeepHelperAtNpc()
	{
		if (!(activeHelper == null) && !(activeHelper.transform.parent == null))
		{
			activeHelper.transform.localPosition = Vector3.zero;
			activeHelper.transform.localRotation = Quaternion.identity;
		}
	}

	internal static float HelperDistance(Player player)
	{
		if (!(activeHelper != null) || !(player != null))
		{
			return -1f;
		}
		return Vector3.Distance(activeHelper.transform.position, player.transform.position);
	}

	public static bool TryGetOrdinarySale(Trader.TradeItem row, out TraderOfferDefinition offer)
	{
		if (OrdinarySales.TryGetValue(row, out TraderOfferDefinition value))
		{
			offer = value;
			return true;
		}
		offer = null;
		return false;
	}

	public static void Close()
	{
		OrdinarySales.Clear();
		NativeCargoBridge.Clear();
		NativeContractBridge.Clear();
		if (activeHelper != null)
		{
			UnityEngine.Object.Destroy(activeHelper);
		}
		activeHelper = null;
		OpeningFrame = -1000;
	}

	internal static string VoiceTemplate(string traderId)
	{
		bool flag;
		switch (traderId)
		{
		case "mokra_dzika":
		case "ylva_frost":
		case "grelka":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			return "Haldor";
		}
		return "Hildir";
	}

	public static bool TryOpen(Player player, TraderDefinition definition, GameObject npc)
	{
		Close();
		StoreGui instance = StoreGui.instance;
		if (instance == null)
		{
			player.Message(MessageHud.MessageType.Center, Tr.T("Trader window is not ready."));
			return false;
		}
		MultiplayerNetwork.SendHandshake();
		int level = TraderReputation.GetLevel(player, definition.Id);
		bool flag = ProgressionGate.CanAccessTrader(player, definition);
		TraderOfferDefinition[] availableOffers = TraderShop.GetAvailableOffers(player, definition.Id);
		Plugin.Log.LogDebug($"Shop access {definition.Id}: reputationLevel={level}, tierUnlocked={flag}, offers={availableOffers.Length}.");
		string name = VoiceTemplate(definition.Id);
		GameObject gameObject = ZNetScene.instance?.GetPrefab(name);
		Trader trader = gameObject?.GetComponent<Trader>();
		if (gameObject == null || trader == null)
		{
			player.Message(MessageHud.MessageType.Center, Tr.T("Native trader template is unavailable."));
			return false;
		}
		bool activeSelf = gameObject.activeSelf;
		GameObject gameObject2;
		try
		{
			gameObject.SetActive(value: false);
			gameObject2 = UnityEngine.Object.Instantiate(gameObject, npc.transform.position, npc.transform.rotation);
		}
		finally
		{
			gameObject.SetActive(activeSelf);
		}
		gameObject2.name = "ImmersiveTrader_Store_" + definition.Id;
		gameObject2.transform.SetParent(npc.transform, worldPositionStays: true);
		gameObject2.transform.localScale = Vector3.one;
		SnapToGround[] componentsInChildren = gameObject2.GetComponentsInChildren<SnapToGround>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		Rigidbody[] componentsInChildren2 = gameObject2.GetComponentsInChildren<Rigidbody>(includeInactive: true);
		foreach (Rigidbody obj in componentsInChildren2)
		{
			obj.useGravity = false;
			obj.isKinematic = true;
		}
		ZNetView component = gameObject2.GetComponent<ZNetView>();
		if (component != null)
		{
			UnityEngine.Object.DestroyImmediate(component);
		}
		gameObject2.transform.localPosition = Vector3.zero;
		gameObject2.transform.localRotation = Quaternion.identity;
		gameObject2.SetActive(value: true);
		Renderer[] componentsInChildren3 = gameObject2.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			componentsInChildren3[i].enabled = false;
		}
		Collider[] componentsInChildren4 = gameObject2.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren4.Length; i++)
		{
			componentsInChildren4[i].enabled = false;
		}
		Trader component2 = gameObject2.GetComponent<Trader>();
		if (component2 == null)
		{
			UnityEngine.Object.Destroy(gameObject2);
			return false;
		}
		component2.m_name = definition.Name;
		component2.m_items.Clear();
		TraderOfferDefinition[] array = availableOffers;
		foreach (TraderOfferDefinition traderOfferDefinition in array)
		{
			ItemDrop itemDrop = (ObjectDB.instance?.GetItemPrefab(traderOfferDefinition.ItemPrefab))?.GetComponent<ItemDrop>();
			if (itemDrop == null)
			{
				Plugin.Log.LogWarning("Store item prefab missing for " + definition.Id + ": " + traderOfferDefinition.ItemPrefab);
				continue;
			}
			string text = EnhancementScrollItems.IdFor(itemDrop.m_itemData);
			string tooltip = ((text != null) ? EnhancementScrollItems.ShopTooltip(text) : (itemDrop.m_itemData?.m_shared?.m_description ?? string.Empty));
			Trader.TradeItem tradeItem = new Trader.TradeItem
			{
				m_prefab = itemDrop,
				m_price = traderOfferDefinition.Price,
				m_stack = traderOfferDefinition.Stack,
				m_requiredGlobalKey = string.Empty,
				m_levelUpEffect = false,
				m_buyPlayerEffects = new EffectList(),
				m_icon = null,
				m_name = (itemDrop.m_itemData?.m_shared?.m_name ?? string.Empty),
				m_tooltip = tooltip,
				m_buyKey = string.Empty,
				m_incrementKey = string.Empty,
				m_incrementAmount = 0
			};
			component2.m_items.Add(tradeItem);
			OrdinarySales[tradeItem] = traderOfferDefinition;
			Plugin.Log.LogDebug($"Native shop {definition.Id}: {traderOfferDefinition.ItemPrefab}, configured={traderOfferDefinition.Price}, native={tradeItem.m_price}, stack={tradeItem.m_stack}");
		}
		NativeCargoBridge.Clear();
		foreach (TreasureDefinition item3 in (TraderCaravan.Find(definition.Id) != null) ? Enumerable.Empty<TreasureDefinition>() : TreasureRegistry.GetForTrader(definition.Id))
		{
			ItemDrop itemDrop2 = (ObjectDB.instance?.GetItemPrefab("ImmersiveTrader_" + item3.Id))?.GetComponent<ItemDrop>();
			if (!(itemDrop2 == null))
			{
				Trader.TradeItem tradeItem2 = new Trader.TradeItem();
				tradeItem2.m_prefab = itemDrop2;
				tradeItem2.m_price = 10;
				tradeItem2.m_stack = 1;
				tradeItem2.m_requiredGlobalKey = string.Empty;
				tradeItem2.m_levelUpEffect = false;
				tradeItem2.m_buyPlayerEffects = new EffectList();
				tradeItem2.m_icon = null;
				tradeItem2.m_name = itemDrop2.m_itemData?.m_shared?.m_name ?? item3.DisplayName;
				tradeItem2.m_tooltip = Tr.F("Trade shipment. Deliver it to another trader.\nOrigin: <color=yellow>{0}</color>\nPrice: <color=yellow>10 coins</color>", definition.Name);
				tradeItem2.m_buyKey = string.Empty;
				tradeItem2.m_incrementKey = string.Empty;
				tradeItem2.m_incrementAmount = 0;
				Trader.TradeItem item = tradeItem2;
				component2.m_items.Add(item);
				NativeCargoBridge.Register(item, definition, npc.transform.position, item3.Id);
			}
		}
		NativeContractBridge.Clear();
		if (TraderNoticeBoard.Find(definition.Id) != null)
		{
			Plugin.Log.LogDebug("Native shop " + definition.Id + ": contracts are on the camp board, not in the shop.");
		}
		else if (ObjectDB.instance != null)
		{
			foreach (TraderActivityDefinition item4 in TraderActivityRegistry.OfferedBy(definition.Id))
			{
				ItemDrop itemDrop3 = ObjectDB.instance.GetItemPrefab(ContractRegistry.GetPrefabName(item4.Id))?.GetComponent<ItemDrop>();
				if (itemDrop3?.m_itemData?.m_shared != null)
				{
					Sprite sprite = ContractIconRegistry.ForSkill(item4.RewardSkill);
					if (sprite != null)
					{
						itemDrop3.m_itemData.m_shared.m_icons = new Sprite[1] { sprite };
					}
					if (itemDrop3.m_itemData.m_shared.m_icons != null && itemDrop3.m_itemData.m_shared.m_icons.Length != 0 && !(itemDrop3.m_itemData.m_shared.m_icons[0] == null))
					{
						Trader.TradeItem tradeItem2 = new Trader.TradeItem();
						tradeItem2.m_prefab = itemDrop3;
						tradeItem2.m_price = 0;
						tradeItem2.m_stack = 1;
						tradeItem2.m_requiredGlobalKey = string.Empty;
						tradeItem2.m_levelUpEffect = false;
						tradeItem2.m_buyPlayerEffects = new EffectList();
						tradeItem2.m_icon = sprite ?? itemDrop3.m_itemData.m_shared.m_icons[0];
						tradeItem2.m_name = item4.Title;
						tradeItem2.m_tooltip = (PovXp.Active ? Tr.F("Hunting contract. Carry this scroll while hunting and return it to the issuing trader.\nTarget: <color=yellow>{0}</color>\nReward: <color=yellow>{1}{2}</color>\nIssued by: <color=yellow>{3}</color>", ContractTargets.Describe(item4.TargetPrefab, ContractTargets.Required(item4, level)), PovXp.RewardText(definition.Id), (item4.RewardValue > 0) ? $" and valuables worth {item4.RewardValue} coins" : "", definition.Name) : Tr.F("Hunting contract. Carry this scroll while hunting and return it to the issuing trader.\nTarget: <color=yellow>{0}</color>\nReward: <color=yellow>+{1:0} levels ({2}){3}</color>\nIssued by: <color=yellow>{4}</color>", ContractTargets.Describe(item4.TargetPrefab, ContractTargets.Required(item4, level)), item4.RewardSkillLevels, item4.RewardSkill, (item4.RewardValue > 0) ? $" and valuables worth {item4.RewardValue} coins" : "", definition.Name));
						tradeItem2.m_buyKey = string.Empty;
						tradeItem2.m_incrementKey = string.Empty;
						tradeItem2.m_incrementAmount = 0;
						Trader.TradeItem item2 = tradeItem2;
						component2.m_items.Add(item2);
						NativeContractBridge.Register(item2, definition, item4);
					}
				}
			}
		}
		else
		{
			Plugin.Log.LogWarning("Contract shop rows skipped: ObjectDB is unavailable.");
		}
		if (component2.m_items.Count == 0)
		{
			UnityEngine.Object.Destroy(gameObject2);
			NativeCargoBridge.Clear();
			NativeContractBridge.Clear();
			return false;
		}
		int num = Enumerable.Count(component2.m_items, (Trader.TradeItem x) => NativeCargoBridge.IsCargo(x));
		int num2 = Enumerable.Count(component2.m_items, (Trader.TradeItem x) => NativeContractBridge.IsContract(x));
		Plugin.Log.LogDebug($"Native shop {definition.Id}: {availableOffers.Length} ordinary configured, {num} cargo rows, {num2} contract rows, {component2.m_items.Count} total rows.");
		activeHelper = gameObject2;
		try
		{
			OpeningFrame = Time.frameCount;
			ZInput.ResetButtonStatus("Use");
			instance.Show(component2);
		}
		catch
		{
			Close();
			throw;
		}
		try
		{
			TraderTrustReward.TryGrant(player, definition.Id);
		}
		catch (Exception arg)
		{
			Plugin.Log.LogWarning($"Trust gift delivery deferred for {definition.Id}: {arg}");
		}
		return true;
	}
}
