using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Pack;

public sealed class PackManager : MonoBehaviour
{
	private static ConfigEntry<KeyboardShortcut>[] keys;

	private static readonly PackAction[] actions = new PackAction[5]
	{
		PackAction.Return,
		PackAction.Call,
		PackAction.Stop,
		PackAction.Bags,
		PackAction.Mount
	};

	private float check;

	private PackBar bar;

	private static float quietUntil;

	private Player checkedFor;

	private float checkAt;

	internal static void Bind(ConfigFile config)
	{
		PackText.Register();
		keys = new ConfigEntry<KeyboardShortcut>[actions.Length];
		for (int i = 0; i < actions.Length; i++)
		{
			ref ConfigEntry<KeyboardShortcut> reference = ref keys[i];
			string key = "Key" + actions[i];
			KeyboardShortcut empty = KeyboardShortcut.Empty;
			string text;
			if (actions[i] == PackAction.Call)
			{
				text = "Follow";
			}
			else
			{
				text = ((actions[i] == PackAction.Bags) ? "Equipment" : actions[i].ToString());
			}
			reference = config.Bind("Juki", key, empty, "The key of the pack animal bar's '" + text + "' button (empty: no key; the button can be clicked while the inventory is open).");
		}
	}

	private void Update()
	{
		try
		{
			PackNet.ServerTick(Time.deltaTime);
			PackSummon.Tick(Time.deltaTime);
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer == null || ZNet.instance == null || ZoneSystem.instance == null)
			{
				return;
			}
			Reconcile(localPlayer);
			check += Time.deltaTime;
			if (check >= 1f)
			{
				check = 0f;
				Mourn(localPlayer);
				Follow(localPlayer);
			}
			if (bar == null && Hud.instance != null)
			{
				bar = PackBar.Make(Hud.instance);
			}
			if (bar != null)
			{
				bar.Tick(localPlayer);
			}
			if (keys == null || Typing() || PackItem.Active(localPlayer) == null)
			{
				return;
			}
			for (int i = 0; i < actions.Length; i++)
			{
				if (keys[i].Value.MainKey != KeyCode.None && keys[i].Value.IsDown())
				{
					PackBar.Do(localPlayer, actions[i]);
				}
			}
		}
		catch (Exception ex)
		{
			if (!(Time.time < quietUntil))
			{
				quietUntil = Time.time + 30f;
				Host.Log.LogError("[juki] " + ex);
			}
		}
	}

	internal static void StoreAtLogout(Player player)
	{
		if (player == null || ZNet.instance == null)
		{
			return;
		}
		PackSummon.Cancel();
		ItemDrop.ItemData itemData = PackItem.Active(player);
		if (itemData == null)
		{
			return;
		}
		long num = PackItem.Out(itemData);
		PackBeast packBeast = PackBeast.Find(num);
		if (packBeast != null)
		{
			if (!packBeast.Storable)
			{
				Host.Log.LogInfo("[juki] " + (num & 0xFFFF).ToString("x4") + " stays: something holds it back");
				return;
			}
			PackItem.SetBack(itemData, packBeast.HealthNow, Math.Max(1.0, packBeast.LifeLeft), ZNet.instance.GetTimeSeconds() + 20.0);
			Host.Log.LogInfo("[juki] " + (num & 0xFFFF).ToString("x4") + " back in its item: its owner leaves the world");
			if (ZNet.instance.IsServer() && packBeast.View != null && packBeast.View.IsOwner())
			{
				packBeast.Obey("logout", 0L, Vector3.zero, 0L);
				return;
			}
		}
		PackNet.Ask(num, "logout");
	}

	private void Reconcile(Player player)
	{
		if (player != checkedFor)
		{
			checkedFor = player;
			checkAt = Time.time + 6f;
		}
		else
		{
			if (checkAt <= 0f || Time.time < checkAt)
			{
				return;
			}
			checkAt = 0f;
			ItemDrop.ItemData itemData = PackItem.Active(player);
			if (itemData != null && PackItem.World(itemData) == ZNet.instance.GetWorldUID())
			{
				long id = PackItem.Out(itemData);
				if (PackBeast.Find(id) == null)
				{
					PackNet.Ask(id, "check");
				}
			}
		}
	}

	private static bool Typing()
	{
		if ((!(Chat.instance != null) || !Chat.instance.HasFocus()) && !Console.IsVisible() && !TextInput.IsVisible())
		{
			return Menu.IsVisible();
		}
		return true;
	}

	private static void Follow(Player player)
	{
		ItemDrop.ItemData itemData = PackItem.Active(player);
		PackBeast packBeast = ((itemData != null) ? PackBeast.Find(PackItem.Out(itemData)) : null);
		if (packBeast != null)
		{
			PackItem.Note(itemData, packBeast.Expires);
		}
	}

	private static void Mourn(Player player)
	{
		Inventory inventory = player.GetInventory();
		long worldUID = ZNet.instance.GetWorldUID();
		List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
		for (int num = allItems.Count - 1; num >= 0; num--)
		{
			ItemDrop.ItemData item = allItems[num];
			if (PackKind.Of(item) != null && PackItem.Out(item) != 0L && PackItem.World(item) == worldUID)
			{
				long num2 = PackItem.Out(item);
				if (ZoneSystem.instance.GetGlobalKey(PackBeast.DeadKey(num2)))
				{
					Host.Log.LogInfo("[juki] " + (num2 & 0xFFFF).ToString("x4") + " died: its item is gone");
					player.UnequipItem(item, triggerEquipEffects: false);
					inventory.RemoveItem(item);
					player.Message(MessageHud.MessageType.Center, "$td_juki_died");
				}
			}
		}
	}
}
