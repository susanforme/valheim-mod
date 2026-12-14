// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static partial class AutoEat
{
	private const float CheckEvery = 1f;

	private static float _next;

	private static AccessTools.FieldRef<Character, ZSyncAnimation> _zanim;

	private static readonly List<string> Due = new List<string>();

	internal static void Reset()
	{
		_next = 0;
		Due.Clear();
	}

	internal static void HandleInput()
	{
		if (Settings.Remote) return;
		if (AllInOnePlugin.AutoEatKey != null && AllInOnePlugin.AutoEat != null)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null) && !GameplayWindows.AnyOpen && (!(Chat.instance != null) || !Chat.instance.HasFocus()) && !Console.IsVisible() && !TextInput.IsVisible() && AllInOnePlugin.AutoEatKey.Value.IsDown())
			{
				bool flag = !AllInOnePlugin.AutoEat.Value;
				AllInOnePlugin.AutoEat.Value = flag;
				localPlayer.Message(MessageHud.MessageType.Center, flag ? Loc.T("auto_eat_on") : Loc.T("auto_eat_off"));
			}
		}
	}

	internal static void Poll()
	{
		if (AllInOnePlugin.AutoEat == null || !AllInOnePlugin.AutoEat.Value || Time.time < _next)
		{
			return;
		}
		_next = Time.time + CheckEvery;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || !localPlayer.IsOwner() || localPlayer.IsDead() || localPlayer.IsTeleporting())
		{
			return;
		}
		float num = Mathf.Clamp(AllInOnePlugin.AutoEatPercent.Value, 1f, 50f) / 100f;
		Inventory inventory = localPlayer.GetInventory();
		List<Player.Food> foods = localPlayer.GetFoods();
		if (inventory == null || foods == null)
		{
			return;
		}
		Due.Clear();
		for (int i = 0; i < foods.Count; i++)
		{
			Player.Food food = foods[i];
			if (food != null && food.m_item != null && food.m_item.m_shared != null)
			{
				float foodBurnTime = food.m_item.m_shared.m_foodBurnTime;
				if (!(foodBurnTime <= 0f) && !(food.m_time / foodBurnTime > num) && food.CanEatAgain())
				{
					Due.Add(food.m_item.m_shared.m_name);
				}
			}
		}
		for (int j = 0; j < Due.Count; j++)
		{
			ItemDrop.ItemData item = SelectFood(inventory, Due[j]);
			if (item != null)
			{
				Eat(localPlayer, inventory, item);
			}
		}
		Due.Clear();
	}

	private static void Eat(Player player, Inventory inv, ItemDrop.ItemData item)
	{
		if (player.ConsumeItem(inv, item, checkWorldLevel: true))
		{
			player.m_consumeItemEffects.Create(player.transform.position, Quaternion.identity, null, 1f, -1, player.GetZDOID());
			if (_zanim == null)
			{
				_zanim = AccessTools.FieldRefAccess<Character, ZSyncAnimation>("m_zanim");
			}
			ZSyncAnimation zSyncAnimation = _zanim(player);
			if (zSyncAnimation != null)
			{
				zSyncAnimation.SetTrigger("eat");
			}
		}
	}
}
