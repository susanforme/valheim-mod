using System;
using System.Linq;
using HarmonyLib;
using HypnoCode;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

internal static class RecipeUnlocks
{
	[HarmonyPatch(typeof(Player), "Update")]
	internal static class UpdatePatch
	{
		private static void Postfix(Player __instance)
		{
			if ((object)__instance != Player.m_localPlayer || Time.time < _next)
			{
				return;
			}
			_next = Time.time + 3f;
			try
			{
				Check(__instance);
			}
			catch (Exception ex)
			{
				LogLimit.Warn(Plugin.Log, "recipe.unlocks", "The unlocked recipes could not be announced: " + ex.Message);
			}
		}
	}

	private const string SeenKey = "it.unlockseen.";

	private static float _next;

	private static void Check(Player player)
	{
		if (MessageHud.instance == null || player.m_customData == null || ObjectDB.instance == null)
		{
			return;
		}
		foreach (TraderDefinition item in TraderRegistry.Traders.Where((TraderDefinition t) => !t.IsLegendary))
		{
			int num = TraderTable.StandingWith(player, item.Id, out var known);
			if (!known)
			{
				continue;
			}
			string key = "it.unlockseen." + item.Id;
			if (!player.m_customData.TryGetValue(key, out var value) || !int.TryParse(value, out var result))
			{
				player.m_customData[key] = num.ToString();
			}
			else if (num != result)
			{
				player.m_customData[key] = num.ToString();
				for (int num2 = result + 1; num2 <= num; num2++)
				{
					Announce(item.BiomeTier, num2);
				}
			}
		}
	}

	private static void Show(Sprite? icon, string name)
	{
		MessageHud.instance.QueueUnlockMsg(icon, "$msg_newrecipe", name);
	}

	private static void Announce(int tier, int level)
	{
		string text = ShipUpgrades.Biomes[Math.Max(0, Math.Min(ShipUpgrades.Biomes.Length - 1, tier))];
		if (level == 2)
		{
			ItemDrop itemDrop = ObjectDB.instance.GetItemPrefab("IT_ShipRepairKit")?.GetComponent<ItemDrop>();
			if (itemDrop != null)
			{
				Show(itemDrop.m_itemData.GetIcon(), Localization.instance.Localize(itemDrop.m_itemData.m_shared.m_name));
			}
		}
		ShipPart[] array = new ShipPart[4]
		{
			ShipPart.Sail,
			ShipPart.Oars,
			ShipPart.Hull,
			ShipPart.Bow
		};
		foreach (ShipPart shipPart in array)
		{
			for (int j = 1; j <= ShipUpgrades.MaxLevel(shipPart); j++)
			{
				if (ShipUpgrades.Reputation(shipPart, j) == level)
				{
					string variant = ((shipPart == ShipPart.Bow) ? "ram" : "speed");
					ShipUpgrade u = new ShipUpgrade(shipPart, variant, j, (shipPart == ShipPart.Sail) ? text : "");
					if (ShipUpgrades.AllowedBiomes(u, j).Contains(text))
					{
						string name = shipPart switch
						{
							ShipPart.Sail => Tr.F("Sail {0} ({1})", ShipUpgrades.Roman(j), ShipUpgrades.BiomeName(text)),
							ShipPart.Bow => Tr.F("Bow ram {0}", ShipUpgrades.Roman(j)),
							_ => Tr.F("{0} {1}", ShipUpgrades.PartName(shipPart), ShipUpgrades.Roman(j)),
						};
						Show(ShipIcons.Of(u), name);
					}
				}
			}
		}
		if (level == 4)
		{
			Show(TraderTable.DecorationsIcon(), Tr.T("Decorations"));
		}
	}
}
