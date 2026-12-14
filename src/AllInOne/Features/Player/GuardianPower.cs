// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class GuardianPower
{
	private const float RefreshInterval = 1f;

	private static float _nextRefresh;

	private static AccessTools.FieldRef<Player, StatusEffect> _guardianSeRef;

	private static AccessTools.FieldRef<Player, float> _cooldownRef;

	private static readonly List<string> Known = new List<string>();

	private static bool _loaded;

	internal static void Enforce()
	{
		if (AllInOnePlugin.PassiveGuardianPower == null || !AllInOnePlugin.PassiveGuardianPower.Value || Time.time < _nextRefresh)
		{
			return;
		}
		_nextRefresh = Time.time + 1f;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			return;
		}
		if (_guardianSeRef == null)
		{
			_guardianSeRef = AccessTools.FieldRefAccess<Player, StatusEffect>("m_guardianSE");
		}
		if (_cooldownRef == null)
		{
			_cooldownRef = AccessTools.FieldRefAccess<Player, float>("m_guardianPowerCooldown");
		}
		if (_guardianSeRef == null || _cooldownRef == null)
		{
			return;
		}
		LoadKnown(localPlayer);
		StatusEffect statusEffect = _guardianSeRef(localPlayer);
		if (statusEffect != null)
		{
			Remember(localPlayer, statusEffect.name);
		}
		_cooldownRef(localPlayer) = 0f;
		SEMan sEMan = localPlayer.GetSEMan();
		if (sEMan == null)
		{
			return;
		}
		for (int i = 0; i < Known.Count; i++)
		{
			StatusEffect statusEffect2 = Resolve(Known[i]);
			if (statusEffect2 != null)
			{
				sEMan.AddStatusEffect(statusEffect2.NameHash(), resetTime: true, 0, 0f, -1);
			}
		}
	}

	private static StatusEffect Resolve(string name)
	{
		if (ObjectDB.instance == null || string.IsNullOrEmpty(name))
		{
			return null;
		}
		return ObjectDB.instance.GetStatusEffect(name.GetStableHashCode());
	}

	private static void LoadKnown(Player player)
	{
		if (_loaded)
		{
			return;
		}
		_loaded = true;
		Known.Clear();
		if (!player.TryGetUniqueKeyValue(SaveKeys.GuardianPowers, out var value) || string.IsNullOrEmpty(value))
		{
			return;
		}
		string[] array = value.Split(new char[1] { ',' });
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length > 0 && !Known.Contains(text))
			{
				Known.Add(text);
			}
		}
		AllInOnePlugin.Log.LogInfo("Forsaken powers: " + Known.Count + " loaded.");
	}

	private static void Remember(Player player, string name)
	{
		if (!string.IsNullOrEmpty(name) && !Known.Contains(name))
		{
			Known.Add(name);
			player.AddUniqueKeyValue(SaveKeys.GuardianPowers, string.Join(",", Known.ToArray()));
			AllInOnePlugin.Log.LogInfo("Forsaken power learned: " + name + " (total " + Known.Count + ")");
		}
	}

	internal static void Reset()
	{
		_nextRefresh = 0;
		_loaded = false;
		Known.Clear();
	}
}

[HarmonyPatch(typeof(Player), "UpdateGuardianPower")]
internal static class Patch_Player_UpdateGuardianPower
{
	private static void Postfix(Player __instance, ref float ___m_guardianPowerCooldown)
	{
		if (Settings.Ready && AllInOnePlugin.PassiveGuardianPower != null && AllInOnePlugin.PassiveGuardianPower.Value && (object)__instance == Player.m_localPlayer)
		{
			___m_guardianPowerCooldown = 0f;
		}
	}
}

[HarmonyPatch(typeof(Player), "ActivateGuardianPower")]
internal static class Patch_Player_ActivateGuardianPower_Cooldown
{
	private static AccessTools.FieldRef<Player, StatusEffect> _se;

	private static void Postfix(Player __instance)
	{
		if (!Settings.Ready || AllInOnePlugin.GuardianPowerCooldown == null)
		{
			return;
		}
		float num = Mathf.Clamp01(AllInOnePlugin.GuardianPowerCooldown.Value / 100f);
		if (!(num >= 0.999f) && !(__instance.m_guardianPowerCooldown <= 0f) && (object)__instance == Player.m_localPlayer)
		{
			if (_se == null)
			{
				_se = AccessTools.FieldRefAccess<Player, StatusEffect>("m_guardianSE");
			}
			StatusEffect statusEffect = _se(__instance);
			if (!(statusEffect == null) && !(statusEffect.m_cooldown <= 0f))
			{
				__instance.m_guardianPowerCooldown = Mathf.Min(__instance.m_guardianPowerCooldown, statusEffect.m_cooldown * num);
			}
		}
	}
}
