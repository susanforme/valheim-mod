using System;
using System.Reflection;
using BepInEx.Bootstrap;
using UnityEngine;

namespace AllInOne.SkillFeatures;

internal static class BaoHudEditorBridge
{
	private const string BaoGuid = "balrond.astafaraios.BalrondAbsoluteOverhaul";

	private const string RegistryName = "Balrond.Features.Interface.ExternalHudLayoutRegistry";

	private static RectTransform s_registeredRoot;

	private static MethodInfo s_register;

	private static MethodInfo s_unregister;

	private static bool s_probed;

	private static bool s_warned;

	internal static bool IsRegistered => s_registeredRoot != null;

	internal static void Published(RectTransform root)
	{
		if (root == null || s_registeredRoot == root)
		{
			return;
		}
		if (s_registeredRoot != null)
		{
			Withdrawn(s_registeredRoot);
		}
		if (!TryBind())
		{
			return;
		}
		try
		{
			s_register.Invoke(null, new object[1] { root });
			s_registeredRoot = root;
			SkillServices.Log?.LogInfo("[BES BAO HUD] Published ExtraSkillsXP RectTransform in BAO layout registry.");
		}
		catch (Exception ex)
		{
			if (!s_warned)
			{
				s_warned = true;
				SkillServices.Log?.LogWarning("[BES BAO HUD] Registration failed: " + ex.Message);
			}
		}
	}

	internal static void Withdrawn(RectTransform root)
	{
		if (s_registeredRoot == null)
		{
			s_registeredRoot = null;
		}
		else
		{
			if (root != null && root != s_registeredRoot)
			{
				return;
			}
			try
			{
				if (s_unregister != null)
				{
					s_unregister.Invoke(null, new object[1] { s_registeredRoot });
				}
			}
			catch (Exception ex)
			{
				SkillServices.Log?.LogWarning("[BES BAO HUD] Unregistration failed: " + ex.Message);
			}
			finally
			{
				s_registeredRoot = null;
			}
		}
	}

	private static bool TryBind()
	{
		if (s_probed)
		{
			return s_register != null && s_unregister != null;
		}
		if (Chainloader.PluginInfos == null || !Chainloader.PluginInfos.TryGetValue("balrond.astafaraios.BalrondAbsoluteOverhaul", out var value) || value == null || value.Instance == null)
		{
			return false;
		}
		s_probed = true;
		try
		{
			Type type = value.Instance.GetType().Assembly.GetType("Balrond.Features.Interface.ExternalHudLayoutRegistry", throwOnError: false);
			if (type != null)
			{
				s_register = type.GetMethod("RegisterExtraSkillsXp", BindingFlags.Static | BindingFlags.Public, null, new Type[1] { typeof(RectTransform) }, null);
				s_unregister = type.GetMethod("UnregisterExtraSkillsXp", BindingFlags.Static | BindingFlags.Public, null, new Type[1] { typeof(RectTransform) }, null);
			}
		}
		catch (Exception ex)
		{
			if (!s_warned)
			{
				s_warned = true;
				SkillServices.Log?.LogWarning("[BES BAO HUD] API discovery failed: " + ex.Message);
			}
		}
		if ((s_register == null || s_unregister == null) && !s_warned)
		{
			s_warned = true;
			SkillServices.Log?.LogWarning("[BES BAO HUD] BAO detected, but the 2.0.3 external HUD API is not available.");
		}
		return s_register != null && s_unregister != null;
	}
}
