using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Roots;

public sealed class RnrFoodMachine : MonoBehaviour
{
	public bool Smoke;

	public Vector3[] SlotPositions;

	public float SlotSize = 0.15f;

	public float SlotHeight = 0.3f;

	public float[] SlotHeights;

	public Transform Door;

	private float doorAngle = -90f;

	private ZNetView view;

	private Smelter smelter;

	private GameObject[] slotObjects;

	private string[] slotShown;

	internal Smelter Smelter
	{
		get
		{
			if (!smelter)
			{
				return smelter = GetComponent<Smelter>();
			}
			return smelter;
		}
	}

	internal ZDO Z
	{
		get
		{
			if (!view || !view.IsValid())
			{
				return null;
			}
			return view.GetZDO();
		}
	}

	internal float Fuel
	{
		get
		{
			if (Z == null)
			{
				return 0f;
			}
			return Z.GetFloat(ZDOVars.s_fuel);
		}
	}

	internal int Tier
	{
		get
		{
			if (!(Fuel > 0f) || Z == null)
			{
				return 0;
			}
			return Math.Max(1, Z.GetInt("rnr_tier", 1));
		}
	}

	internal int Head
	{
		get
		{
			if (Z == null)
			{
				return 0;
			}
			return Z.GetInt("rnr_head");
		}
	}

	private void Awake()
	{
		view = GetComponent<ZNetView>();
		smelter = GetComponent<Smelter>();
		if ((bool)view && view.IsValid())
		{
			InvokeRepeating("Refresh", 0.3f, 0.5f);
		}
	}

	private void Update()
	{
		if ((bool)Door)
		{
			Player localPlayer = Player.m_localPlayer;
			bool flag = (bool)localPlayer && (localPlayer.transform.position - transform.position).sqrMagnitude < 16f;
			doorAngle = Mathf.MoveTowards(doorAngle, flag ? 0f : (-90f), Time.deltaTime * 160f);
			Door.localRotation = Quaternion.Euler(0f, doorAngle, 0f);
		}
	}

	internal List<string> Queue()
	{
		List<string> list = new List<string>();
		ZDO z = Z;
		if (z == null)
		{
			return list;
		}
		int num = z.GetInt(ZDOVars.s_queued);
		for (int i = 0; i < num; i++)
		{
			list.Add(z.GetString("item" + i));
		}
		return list;
	}

	internal string FuelHover()
	{
		int tier = Tier;
		string text = Smelter.m_name + " (" + Tr.F("Wood {0}/{1}", Mathf.Ceil(Fuel), Smelter.m_maxFuel) + ")\n[<color=yellow><b>$KEY_Use</b></color>] " + Tr.T("Add wood");
		if (tier > 0)
		{
			text = text + "\n<color=orange>" + Tr.T(Smelter.IsActive() ? Processing.FireName[tier] : Processing.LoadedName[tier]) + "</color>";
		}
		return Localization.instance.Localize(text);
	}

	internal bool AddFuel(Humanoid user, ItemDrop.ItemData item)
	{
		ZDO z = Z;
		if (z == null)
		{
			return false;
		}
		Inventory inventory = user.GetInventory();
		Smelter smelter = Smelter;
		if (Fuel > (float)(smelter.m_maxFuel - 1))
		{
			user.Message(MessageHud.MessageType.Center, "$msg_itsfull");
			return false;
		}
		int tier = Tier;
		ItemDrop.ItemData itemData = null;
		if (item != null)
		{
			int num = Processing.FuelTier(Processing.PrefabName(item));
			if (num == 0)
			{
				user.Message(MessageHud.MessageType.Center, "$msg_wrongitem");
				return false;
			}
			if (tier != 0 && num != tier)
			{
				user.Message(MessageHud.MessageType.Center, Tr.F("{0}. Use up the wood first", Tr.T(Processing.LoadedName[tier])));
				return false;
			}
			itemData = item;
			tier = num;
		}
		else
		{
			int[] haveCounts = new int[3]
			{
				Processing.CountFuel(inventory, 1),
				Processing.CountFuel(inventory, 2),
				Processing.CountFuel(inventory, 3)
			};
			int num2 = ProcessingRules.ChooseFuelTier(tier, haveCounts, best: false, out var blockedByOther);
			if (num2 == 0)
			{
				user.Message(MessageHud.MessageType.Center, blockedByOther ? Tr.F("{0}. Use up the wood first", Tr.T(Processing.LoadedName[tier])) : "$msg_donthaveany Wood");
				return false;
			}
			tier = num2;
			foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
			{
				if (Processing.FuelTier(Processing.PrefabName(allItem)) == tier)
				{
					itemData = allItem;
					break;
				}
			}
			if (itemData == null)
			{
				return false;
			}
		}
		view.ClaimOwnership();
		user.Message(MessageHud.MessageType.Center, "$msg_added " + itemData.m_shared.m_name + " (" + Tr.T(Processing.LoadedName[tier]) + ")");
		inventory.RemoveItem(itemData, 1);
		z.Set("rnr_tier", tier);
		view.InvokeRPC("RPC_AddFuel");
		return true;
	}

	internal void SpawnOutput(string source, int stack)
	{
		string text = Processing.FoodOutput(source, Math.Max(1, (Z == null) ? 1 : Z.GetInt("rnr_tier", 1)));
		if (text == null)
		{
			return;
		}
		GameObject gameObject = (ZNetScene.instance ? ZNetScene.instance.GetPrefab(text) : null);
		if ((bool)gameObject)
		{
			Vector3 vector = (Smelter.m_outputPoint ? Smelter.m_outputPoint.position : (transform.position + transform.forward));
			ItemDrop component = UnityEngine.Object.Instantiate(gameObject, vector + new Vector3(UnityEngine.Random.Range(-0.2f, 0.2f), 0f, UnityEngine.Random.Range(-0.1f, 0.1f)), Quaternion.Euler(0f, UnityEngine.Random.Range(0, 360), 0f)).GetComponent<ItemDrop>();
			if ((bool)component)
			{
				component.m_itemData.m_stack = stack;
				ItemDrop.OnCreateNew(component);
			}
			Smelter.m_produceEffects.Create(transform.position, transform.rotation);
		}
	}

	private void Refresh()
	{
		if (Z == null || SlotPositions == null)
		{
			return;
		}
		if (slotObjects == null)
		{
			slotObjects = new GameObject[SlotPositions.Length];
			slotShown = new string[SlotPositions.Length];
		}
		List<string> list = Queue();
		for (int i = 0; i < SlotPositions.Length; i++)
		{
			string text = null;
			int num = (Smoke ? ProcessingRules.ShelfIndex(i, list.Count) : ProcessingRules.RackIndex(i, Head, list.Count));
			if (num >= 0)
			{
				text = list[num];
			}
			if (!(slotShown[i] == text))
			{
				if ((bool)slotObjects[i])
				{
					UnityEngine.Object.Destroy(slotObjects[i]);
				}
				slotObjects[i] = (string.IsNullOrEmpty(text) ? null : FoodVisual.Create(text, SlotSize, (SlotHeights != null && i < SlotHeights.Length) ? SlotHeights[i] : SlotHeight, transform, SlotPositions[i], gameObject.layer));
				slotShown[i] = text;
			}
		}
	}
}
