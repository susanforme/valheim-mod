using System;
using System.Reflection;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ProfessionGate
{
	private static MethodInfo? _getActive;

	private static float _nextLook;

	private static MethodInfo? Resolve()
	{
		if (_getActive != null || Time.unscaledTime < _nextLook)
		{
			return _getActive;
		}
		_nextLook = Time.unscaledTime + 30f;
		try
		{
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			for (int i = 0; i < assemblies.Length; i++)
			{
				MethodInfo methodInfo = assemblies[i].GetType("ValheimProfessions.ProfessionManager", throwOnError: false)?.GetMethod("GetActive", BindingFlags.Static | BindingFlags.Public, null, new Type[1] { typeof(Player) }, null);
				if (methodInfo != null)
				{
					_getActive = methodInfo;
					Plugin.Log.LogDebug("ValheimProfessions found: traders can turn away players with a profession.");
					break;
				}
			}
		}
		catch (Exception)
		{
		}
		return _getActive;
	}

	internal static bool Blocks(Player? player)
	{
		if (player == null || !Plugin.BlockProfession.Value)
		{
			return false;
		}
		MethodInfo methodInfo = Resolve();
		if (methodInfo == null)
		{
			return false;
		}
		try
		{
			return methodInfo.Invoke(null, new object[1] { player }) != null;
		}
		catch (Exception)
		{
			return false;
		}
	}

	internal static bool Refuse(Humanoid user, ref bool result)
	{
		if (!(user is Player player) || !Blocks(player))
		{
			return true;
		}
		player.Message(MessageHud.MessageType.Center, Tr.T("The trader will not deal with you:\n<color=#EAA63B>'You have already learned a trade at a guild. We only deal with wanderers without a profession.'</color>"));
		result = false;
		return false;
	}

	internal static void Hint(ref string text, string who)
	{
		if (Blocks(Player.m_localPlayer))
		{
			text += Tr.F("\n<color=#FF6666>[You have a profession - {0} turns you away]</color>", who);
		}
	}
}
