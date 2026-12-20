using System;
using System.Reflection;
using BepInEx.Bootstrap;
using EpicLoot.Transformation;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.Compatibility;

public static class DualWieldCompat
{
	public const string PluginGuid = "org.bepinex.plugins.dualwield";

	public static void Initialize(Harmony harmony)
	{
		if (Chainloader.PluginInfos.TryGetValue("org.bepinex.plugins.dualwield", out var value) && !(value.Instance == null))
		{
			string text = value.Metadata.Version.ToString();
			Type type = value.Instance.GetType();
			bool flag = Patch(harmony, type, "Patch_ZSyncAnimation_RPC_SetTrigger", "TriggerPrefix");
			bool flag2 = Patch(harmony, type, "Patch_Attack_OnAttackTrigger", "AttackTriggerPrefix");
			if (flag & flag2)
			{
				EpicLoot.Log("Dual Wield " + text + " found; its animation and attack patches now leave the Hexen form alone.");
				return;
			}
			EpicLoot.LogWarningForce("Dual Wield " + text + " found, but only part of it could be patched (animation swap: " + Found(flag) + ", dual attack: " + Found(flag2) + "). Attacking in Hexen form may break.");
		}
	}

	[UsedImplicitly]
	private static bool TriggerPrefix(ZSyncAnimation __0)
	{
		HexenForm form;
		if (!(__0 == null))
		{
			return !HexenForm.TryGet(__0.GetComponent<Character>(), out form);
		}
		return true;
	}

	[UsedImplicitly]
	private static bool AttackTriggerPrefix(Attack __0)
	{
		HexenForm form;
		if (__0 != null)
		{
			return !HexenForm.TryGet(__0.m_character, out form);
		}
		return true;
	}

	private static string Found(bool found)
	{
		if (!found)
		{
			return "not found";
		}
		return "patched";
	}

	private static bool Patch(Harmony harmony, Type pluginType, string nestedType, string prefix)
	{
		MethodInfo methodInfo = pluginType.GetNestedType(nestedType, BindingFlags.NonPublic)?.GetMethod("Prefix", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.NonPublic);
		if (methodInfo == null)
		{
			return false;
		}
		try
		{
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(DualWieldCompat), prefix));
			return true;
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarningForce("Could not patch Dual Wield's " + nestedType + ".Prefix: " + ex.Message);
			return false;
		}
	}
}
