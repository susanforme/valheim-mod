using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using EpicLoot.MagicItemEffects.Shards;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

[HarmonyPatch]
internal static class SharedCharacterUseStaminaPatch
{
	private static readonly MethodInfo GetStaminaMethod = AccessTools.DeclaredMethod(typeof(Player), "GetStamina");

	private static readonly MethodInfo RunInputStaminaMethod = AccessTools.DeclaredMethod(typeof(SharedCharacterUseStaminaPatch), "RunInputStamina");

	private static float GetCoverable(Player player)
	{
		float num = 0f;
		if (player.HasActiveMagicEffect(MagicEffectType.UseAdrenalineAsStamina, out var effectValue, 0.01f))
		{
			num += UseAdrenalineAsStamina.GetCoverable(player, effectValue);
		}
		if (player.HasActiveMagicEffect(MagicEffectType.RunningOnEmpty, out var effectValue2, 0.01f))
		{
			num += RunningOnEmpty.GetCoverable(player, effectValue2);
		}
		return num;
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(Player), "HaveStamina")]
	[UsedImplicitly]
	private static void PostHaveStaminaPatch(Player __instance, float amount, ref bool __result)
	{
		try
		{
			AfterHaveStamina(__instance, amount, ref __result);
		}
		catch (Exception e)
		{
			DispatchGuard.Report("HaveStamina postfix", e);
		}
	}

	private static void AfterHaveStamina(Player __instance, float amount, ref bool __result)
	{
		if (!__result && !(__instance != Player.m_localPlayer))
		{
			__result = __instance.GetStamina() + GetCoverable(__instance) > amount;
		}
	}

	[HarmonyPrefix]
	[HarmonyPriority(0)]
	[HarmonyPatch(typeof(Player), "UseStamina")]
	[UsedImplicitly]
	private static void PreUseStaminaPatch(Player __instance, ref float v)
	{
		try
		{
			BeforeUseStamina(__instance, ref v);
		}
		catch (Exception e)
		{
			DispatchGuard.Report("UseStamina prefix", e);
		}
	}

	private static void BeforeUseStamina(Player __instance, ref float v)
	{
		if (v <= 0f || float.IsNaN(v) || __instance != Player.m_localPlayer)
		{
			return;
		}
		float staminaRate = Game.m_staminaRate;
		if (staminaRate <= 0f)
		{
			return;
		}
		float num = v * staminaRate - __instance.GetStamina();
		if (num <= 0f)
		{
			return;
		}
		if (__instance.HasActiveMagicEffect(MagicEffectType.UseAdrenalineAsStamina, out var effectValue, 0.01f))
		{
			float num2 = UseAdrenalineAsStamina.Pay(__instance, num, effectValue);
			if (num2 > 0f)
			{
				v -= num2 / staminaRate;
				num -= num2;
			}
		}
		if (num > 0f && __instance.HasActiveMagicEffect(MagicEffectType.RunningOnEmpty, out var effectValue2, 0.01f))
		{
			RunningOnEmpty.TryRefill(__instance, effectValue2);
		}
	}

	private static float RunInputStamina(Player player)
	{
		float stamina = player.GetStamina();
		if (!(stamina > 0f))
		{
			return GetCoverable(player);
		}
		return stamina;
	}

	[HarmonyTranspiler]
	[HarmonyPatch(typeof(PlayerController), "FixedUpdate")]
	[UsedImplicitly]
	private static IEnumerable<CodeInstruction> RunInputTranspiler(IEnumerable<CodeInstruction> instructions)
	{
		List<CodeInstruction> list = new List<CodeInstruction>(instructions);
		if (GetStaminaMethod == null || RunInputStaminaMethod == null)
		{
			EpicLoot.LogErrorForce("Unable to resolve Player.GetStamina or RunInputStamina. Sprinting on adrenaline or a health buffer WILL NOT WORK.");
			return list;
		}
		int num = 0;
		for (int i = 0; i < list.Count; i++)
		{
			if ((!(list[i].opcode != OpCodes.Callvirt) || !(list[i].opcode != OpCodes.Call)) && list[i].OperandIs(GetStaminaMethod))
			{
				list[i].opcode = OpCodes.Call;
				list[i].operand = RunInputStaminaMethod;
				num++;
			}
		}
		switch (num)
		{
		case 0:
			EpicLoot.LogErrorForce("Mod conflict or game update detected! Unable to patch any Player.GetStamina call site in PlayerController.FixedUpdate. Sprinting on adrenaline or a health buffer WILL NOT WORK.");
			break;
		default:
			EpicLoot.LogWarningForce("Expected 3 Player.GetStamina call sites in " + $"PlayerController.FixedUpdate, patched {num}. Sprint behaviour at zero stamina may " + "be inconsistent.");
			break;
		case 3:
			break;
		}
		return list;
	}
}
