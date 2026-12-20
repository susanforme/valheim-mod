using System;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class LifeSiphon
{
	[HarmonyPatch(typeof(Character), "ApplyDamage")]
	private static class Character_ApplyDamage_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Character __instance, HitData hit, out float __state)
		{
			__state = -1f;
			if (hit != null && !(__instance.m_nview == null) && __instance.m_nview.IsOwner() && TryGetSiphon(__instance, out var _) && hit.GetAttacker() is Player player && !(player == __instance))
			{
				__state = __instance.GetHealth();
			}
		}

		[HarmonyPostfix]
		private static void Postfix(Character __instance, HitData hit, float __state)
		{
			if (!(__state <= 0f) && TryGetSiphon(__instance, out var percent) && hit.GetAttacker() is Player player)
			{
				float num = __state - Mathf.Max(__instance.GetHealth(), 0f);
				if (num > 0f)
				{
					player.Heal(num * percent / 100f);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Character), "RPC_Heal")]
	private static class Character_RPC_Heal_Patch
	{
		[HarmonyPrefix]
		private static bool Prefix(Character __instance)
		{
			float percent;
			if (!(__instance.m_nview == null) && __instance.m_nview.IsOwner())
			{
				return !TryGetSiphon(__instance, out percent);
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Character), "Awake")]
	private static class Character_Awake_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Character __instance)
		{
			__instance.m_nview?.Register("el-lsiphfx", (long sender, long until) =>
			{
				OnAuraRpc(__instance, until);
			});
		}
	}

	public const float DefaultDuration = 30f;

	private const string DurationKey = "Duration";

	public const string ZdoValueKey = "el-lsiph";

	internal static readonly int UntilHash = "el-lsuntil".GetStableHashCode();

	private static readonly int PercentHash = "el-lspct".GetStableHashCode();

	private static readonly int AuraSentHash = "el-lsfx".GetStableHashCode();

	private const string AuraRpc = "el-lsiphfx";

	private const float AuraResendSeconds = 10f;

	private static readonly long AuraResendTicks = TimeSpan.FromSeconds(10.0).Ticks;

	private const string AuraPrefab = "vfx_Tared";

	private const string DropSystem = "tardrop";

	private static readonly Color AuraTint = new Color(0.4f, 0.02f, 0.03f);

	private static bool _auraMissingLogged;

	private static bool _dropsMissingLogged;

	private static float Duration => EffectConfig.GetClamped(MagicEffectType.LifeSiphon, "Duration", 30f, 1f, 300f);

	internal static long NowTicks
	{
		get
		{
			if (!(ZNet.instance != null))
			{
				return 0L;
			}
			return ZNet.instance.GetTime().Ticks;
		}
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.LifeSiphon, (float value) => new object[2] { value, Duration });
	}

	private static bool TryGetSiphon(Character target, out float percent)
	{
		percent = 0f;
		ZDO zDO = ((target != null && target.m_nview != null) ? target.m_nview.GetZDO() : null);
		if (zDO == null)
		{
			return false;
		}
		long num = zDO.GetLong(UntilHash, 0L);
		if (num == 0L || num <= NowTicks)
		{
			return false;
		}
		percent = zDO.GetFloat(PercentHash);
		return percent > 0f;
	}

	public static void OnHitLanding(Character target, HitData hit, Character attacker)
	{
		if (!(attacker is Player player) || ((Character)player).m_nview == null || !((Character)player).m_nview.IsValid() || target.m_nview == null || !target.m_nview.IsValid())
		{
			return;
		}
		float num = ((Character)player).m_nview.GetZDO().GetFloat("el-lsiph");
		long nowTicks = NowTicks;
		if (!(num <= 0f) && nowTicks != 0L)
		{
			ZDO zDO = target.m_nview.GetZDO();
			bool flag = zDO.GetLong(UntilHash, 0L) > nowTicks;
			if (flag)
			{
				num = Mathf.Max(num, zDO.GetFloat(PercentHash));
			}
			long num2 = nowTicks + TimeSpan.FromSeconds(Duration).Ticks;
			zDO.Set(UntilHash, num2);
			zDO.Set(PercentHash, num);
			if (!flag || nowTicks - zDO.GetLong(AuraSentHash, 0L) >= AuraResendTicks)
			{
				zDO.Set(AuraSentHash, nowTicks);
				target.m_nview.InvokeRPC(0L, "el-lsiphfx", num2);
			}
		}
	}

	private static void OnAuraRpc(Character target, long until)
	{
		if (target == null || target.IsDead() || (ZNet.instance != null && ZNet.instance.IsDedicated()))
		{
			return;
		}
		if (LifeSiphonAura.TryGet(target, out var aura))
		{
			aura.Extend(until);
			return;
		}
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("vfx_Tared") : null);
		if (gameObject == null)
		{
			if (!_auraMissingLogged)
			{
				_auraMissingLogged = true;
				EpicLoot.LogWarning("[LifeSiphon] Missing prefab vfx_Tared; siphoned targets will show no aura.");
			}
			return;
		}
		GameObject gameObject2 = LocalFx.Spawn(gameObject, target.GetCenterPoint(), target.transform.rotation, target.GetRadius() * 2f, target.transform, 0f);
		if (!(gameObject2 == null))
		{
			KeepOnlyDrops(gameObject2);
			ParticleSystem[] componentsInChildren = gameObject2.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				ParticleSystem.MainModule main = componentsInChildren[i].main;
				Color auraTint = AuraTint;
				auraTint.a = main.startColor.colorMax.a;
				main.startColor = auraTint;
			}
			gameObject2.AddComponent<LifeSiphonAura>().Begin(target, until);
		}
	}

	private static void KeepOnlyDrops(GameObject fx)
	{
		Transform transform = fx.transform.Find("tardrop");
		if (transform == null || transform.GetComponent<ParticleSystem>() == null)
		{
			if (!_dropsMissingLogged)
			{
				_dropsMissingLogged = true;
				EpicLoot.LogWarning("[LifeSiphon] vfx_Tared has no 'tardrop'; siphoned targets show its full drip.");
			}
			RemoveSplats(fx);
			return;
		}
		for (int num = fx.transform.childCount - 1; num >= 0; num--)
		{
			Transform child = fx.transform.GetChild(num);
			if (child != transform && child.GetComponentInChildren<ParticleSystem>(includeInactive: true) != null)
			{
				UnityEngine.Object.DestroyImmediate(child.gameObject);
			}
		}
	}

	private static void RemoveSplats(GameObject fx)
	{
		ParticleDecal[] componentsInChildren = fx.GetComponentsInChildren<ParticleDecal>(includeInactive: true);
		foreach (ParticleDecal particleDecal in componentsInChildren)
		{
			if (particleDecal.m_decalSystem != null && particleDecal.m_decalSystem.transform.IsChildOf(fx.transform))
			{
				UnityEngine.Object.DestroyImmediate(particleDecal.m_decalSystem.gameObject);
			}
			UnityEngine.Object.DestroyImmediate(particleDecal);
		}
	}
}
