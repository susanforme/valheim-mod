using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Pack;

internal static class PackPatches
{
	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[] { typeof(ItemDrop.ItemData) })]
	internal static class AddWhole
	{
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (item == null || PackStore.Fits(__instance, item, item.m_stack))
			{
				return true;
			}
			PackStore.Refuse();
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(Vector2i)
	})]
	internal static class AddAt
	{
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (item == null || PackStore.Fits(__instance, item, item.m_stack))
			{
				return true;
			}
			PackStore.Refuse();
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(int),
		typeof(int),
		typeof(bool)
	})]
	internal static class AddAmount
	{
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref int amount, ref bool __result)
		{
			if (item == null)
			{
				return true;
			}
			int num = Mathf.Min(amount, item.m_stack);
			int num2 = PackStore.Room(__instance, item, num);
			if (num2 >= num)
			{
				return true;
			}
			PackStore.Refuse();
			if (num2 <= 0)
			{
				__result = false;
				return false;
			}
			amount = num2;
			return true;
		}
	}

	[HarmonyPatch]
	internal static class Loading
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			return (from m in AccessTools.GetDeclaredMethods(typeof(Inventory))
				where m.Name == "Load"
				select m).Cast<MethodBase>();
		}

		private static void Prefix()
		{
			PackStore.Loading++;
		}

		private static void Finalizer()
		{
			PackStore.Loading--;
		}
	}

	[HarmonyPatch(typeof(InventoryGrid), "DropItem")]
	internal static class Swap
	{
		private static bool Prefix(InventoryGrid __instance, Inventory fromInventory, ItemDrop.ItemData item, int amount, Vector2i pos, ref bool __result)
		{
			Inventory inventory = __instance.GetInventory();
			if (inventory == null || fromInventory == null || item == null || inventory == fromInventory)
			{
				return true;
			}
			ItemDrop.ItemData itemAt = inventory.GetItemAt(pos.x, pos.y);
			if (itemAt == null || itemAt == item || item.m_stack != amount)
			{
				return true;
			}
			if (itemAt.m_shared.m_name == item.m_shared.m_name && (item.m_shared.m_maxQuality <= 1 || itemAt.m_quality == item.m_quality) && itemAt.m_shared.m_maxStackSize != 1)
			{
				return true;
			}
			float num = item.GetWeight(amount) - itemAt.GetWeight();
			if ((!PackStore.Limited(inventory, out var weight) || !(PackStore.Carried(inventory) + num > weight + 0.001f)) && (!PackStore.Limited(fromInventory, out weight) || !(PackStore.Carried(fromInventory) - num > weight + 0.001f)))
			{
				return true;
			}
			PackStore.Refuse();
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateContainerWeight")]
	internal static class WeightText
	{
		private static readonly AccessTools.FieldRef<InventoryGui, Container> Open = AccessTools.FieldRefAccess<InventoryGui, Container>("m_currentContainer");

		private static void Postfix(InventoryGui __instance)
		{
			Container container = Open(__instance);
			if (!(container == null) && PackStore.Limited(container.GetInventory(), out var weight))
			{
				__instance.m_containerWeight.text = Mathf.CeilToInt(container.GetInventory().GetTotalWeight()) + "/" + weight;
			}
		}
	}

	[HarmonyPatch(typeof(Tameable), "Interact")]
	internal static class Use
	{
		private static bool Prefix(Tameable __instance, Humanoid user, bool hold, bool alt, ref bool __result)
		{
			PackBeast packBeast = Beast(__instance);
			if ((packBeast == null) | hold)
			{
				return true;
			}
			if (alt)
			{
				packBeast.Open(user);
				__result = true;
				return false;
			}
			if (!packBeast.Panicking)
			{
				return true;
			}
			user.Message(MessageHud.MessageType.Center, "$td_juki_panic");
			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(Tameable), "GetHoverText")]
	internal static class UseText
	{
		private static void Postfix(Tameable __instance, ref string __result)
		{
			PackBeast packBeast = Beast(__instance);
			if (!(packBeast == null) && !string.IsNullOrEmpty(__result))
			{
				__result = __result.Replace(Localization.instance.Localize("$hud_rename"), Localization.instance.Localize("$piece_container_open")) + "\n" + packBeast.LifeLine;
			}
		}
	}

	[HarmonyPatch(typeof(Sadle), "Interact")]
	internal static class Saddle
	{
		private static bool Prefix(Sadle __instance, Humanoid character, bool repeat, bool alt, ref bool __result)
		{
			PackBeast packBeast = Beast(__instance.GetCharacter());
			if ((packBeast == null) | repeat)
			{
				return true;
			}
			if (alt)
			{
				packBeast.Open(character);
				__result = true;
				return false;
			}
			if (!packBeast.Panicking)
			{
				return true;
			}
			character.Message(MessageHud.MessageType.Center, "$td_juki_panic");
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Sadle), "GetHoverText")]
	internal static class SaddleText
	{
		private static void Postfix(Sadle __instance, ref string __result)
		{
			PackBeast packBeast = Beast(__instance.GetCharacter());
			if (!(packBeast == null) && !string.IsNullOrEmpty(__result))
			{
				__result = __result.Replace(Localization.instance.Localize("$hud_saddle_remove"), Localization.instance.Localize("$piece_container_open")) + "\n" + packBeast.LifeLine;
			}
		}
	}

	[HarmonyPatch(typeof(MonsterAI), "UpdateTarget")]
	internal static class NoTarget
	{
		private static bool Prefix(MonsterAI __instance, ref bool canHearTarget, ref bool canSeeTarget)
		{
			if (Beast(__instance) == null)
			{
				return true;
			}
			canHearTarget = false;
			canSeeTarget = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(MonsterAI), "SetAlerted")]
	internal static class NoAlarm
	{
		private static void Prefix(MonsterAI __instance, ref bool alert)
		{
			if (alert && Beast(__instance) != null)
			{
				alert = false;
			}
		}
	}

	[HarmonyPatch(typeof(MonsterAI), "OnDamaged")]
	internal static class Hit
	{
		private static readonly AccessTools.FieldRef<BaseAI, float> SinceHurt = AccessTools.FieldRefAccess<BaseAI, float>("m_timeSinceHurt");

		private static bool Prefix(MonsterAI __instance, Character attacker)
		{
			PackBeast packBeast = Beast(__instance);
			if (packBeast == null)
			{
				return true;
			}
			SinceHurt(__instance) = 0f;
			if (attacker != null && !attacker.IsPlayer())
			{
				packBeast.Hurt(attacker);
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(MonsterAI), "UpdateAI")]
	internal static class Flight
	{
		private static readonly Func<BaseAI, float, bool> Base = AccessTools.MethodDelegate<Func<BaseAI, float, bool>>(AccessTools.DeclaredMethod(typeof(BaseAI), "UpdateAI"), null, virtualCall: false);

		private static bool Prefix(MonsterAI __instance, float dt, ref bool __result)
		{
			PackBeast packBeast = Beast(__instance);
			if (packBeast == null || packBeast.View == null || !packBeast.View.IsValid() || !packBeast.View.IsOwner())
			{
				return true;
			}
			if (packBeast.Held && !packBeast.Ridden)
			{
				__result = Base(__instance, dt);
				if (__result)
				{
					__instance.StopMoving();
				}
				return false;
			}
			if (packBeast.Leaving || packBeast.Standing || packBeast.CloseEnough())
			{
				__result = Base(__instance, dt);
				if (__result)
				{
					packBeast.Stand(dt);
				}
				return false;
			}
			if (packBeast.Running)
			{
				__result = Base(__instance, dt);
				if (__result)
				{
					packBeast.Step(dt);
				}
				return false;
			}
			if (!packBeast.Detour())
			{
				return true;
			}
			__result = Base(__instance, dt);
			return false;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Show")]
	internal static class Riding
	{
		private static void Postfix(Container container)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(container != null) && !(localPlayer == null) && localPlayer.IsRiding())
			{
				Sadle sadle = localPlayer.GetDoodadController() as Sadle;
				PackBeast packBeast = ((sadle != null) ? Beast(sadle.GetCharacter()) : null);
				if (packBeast != null)
				{
					packBeast.Open(localPlayer);
				}
			}
		}
	}

	[HarmonyPatch(typeof(MonsterAI), "UpdateConsumeItem")]
	internal static class Eat
	{
		private static void Prefix(MonsterAI __instance)
		{
			eating = ((Beast(__instance) != null) ? __instance.gameObject : null);
		}

		private static void Finalizer()
		{
			eating = null;
		}
	}

	[HarmonyPatch(typeof(Tameable), "IsHungry")]
	internal static class Appetite
	{
		private static void Postfix(Tameable __instance, ref bool __result)
		{
			if (eating != null && __instance.gameObject == eating)
			{
				__result = true;
			}
		}
	}

	private static GameObject eating;

	internal static Type[] Types => new Type[17]
	{
		typeof(AddWhole),
		typeof(AddAt),
		typeof(AddAmount),
		typeof(Loading),
		typeof(Swap),
		typeof(WeightText),
		typeof(Use),
		typeof(UseText),
		typeof(Saddle),
		typeof(SaddleText),
		typeof(NoTarget),
		typeof(NoAlarm),
		typeof(Hit),
		typeof(Flight),
		typeof(Eat),
		typeof(Appetite),
		typeof(Riding)
	};

	private static PackBeast Beast(Component c)
	{
		if (!(c != null) || !c.TryGetComponent<PackBeast>(out var component))
		{
			return null;
		}
		return component;
	}
}
