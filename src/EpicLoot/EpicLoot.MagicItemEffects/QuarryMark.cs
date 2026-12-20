using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class QuarryMark
{
	private struct Mark
	{
		public float Until;

		public float Value;

		public QuarryMarker Marker;
	}

	public const float DefaultMarkDuration = 10f;

	public const float DefaultStaminaRefund = 25f;

	private const string MarkDurationKey = "MarkDuration";

	private const string StaminaRefundKey = "StaminaRefund";

	private const string MarkFxPrefab = "vfx_archerytarget_bullseye";

	private const string ConsumeFxPrefab = "vfx_archerytarget_bullseye_quint";

	private const string ConsumeCritFxPrefab = "fx_crit";

	private static readonly Dictionary<ZDOID, Mark> Marks = new Dictionary<ZDOID, Mark>();

	private static readonly List<ZDOID> Expired = new List<ZDOID>();

	private static readonly HashSet<string> MissingFxLogged = new HashSet<string>();

	private static Player _owner;

	private static float MarkDuration => EffectConfig.GetClamped(MagicEffectType.QuarryMark, "MarkDuration", 10f, 1f, 60f);

	private static float StaminaRefund => EffectConfig.GetClamped(MagicEffectType.QuarryMark, "StaminaRefund", 25f, 0f, 200f);

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.QuarryMark, (float value) => new object[3] { value, MarkDuration, StaminaRefund });
	}

	private static void SyncOwner(Player player)
	{
		if (_owner == player)
		{
			return;
		}
		_owner = player;
		foreach (Mark value in Marks.Values)
		{
			DestroyMarker(value.Marker);
		}
		Marks.Clear();
	}

	private static void PruneExpired()
	{
		float time = Time.time;
		Expired.Clear();
		foreach (KeyValuePair<ZDOID, Mark> mark in Marks)
		{
			if (time > mark.Value.Until)
			{
				Expired.Add(mark.Key);
			}
		}
		foreach (ZDOID item in Expired)
		{
			DestroyMarker(Marks[item].Marker);
			Marks.Remove(item);
		}
	}

	public static void OnDamageDealt(Character target, HitData hit, Character attacker)
	{
		if (attacker == null || attacker != Player.m_localPlayer || target == null || target is Player || target.IsTamed() || target.IsDead() || target.m_nview == null || !target.m_nview.IsValid() || !ElementalArchery.IsDrawnBow(HitSource.FiringWeapon))
		{
			return;
		}
		Player player = (Player)attacker;
		if (player.HasActiveMagicEffect(MagicEffectType.QuarryMark, out var effectValue))
		{
			SyncOwner(player);
			PruneExpired();
			ZDOID zDOID = target.GetZDOID();
			float until = Time.time + MarkDuration;
			Marks.TryGetValue(zDOID, out var value);
			value.Until = until;
			value.Value = effectValue;
			if (value.Marker == null)
			{
				value.Marker = QuarryMarker.Create(target);
			}
			if (value.Marker != null)
			{
				value.Marker.Until = until;
			}
			Marks[zDOID] = value;
			SpawnLocalFx("vfx_archerytarget_bullseye", (hit.m_point != Vector3.zero) ? hit.m_point : target.GetCenterPoint());
		}
	}

	public static void ModifyOutgoingHit(Character target, HitData hit, Character attacker)
	{
		if (Marks.Count == 0 || attacker == null || attacker != Player.m_localPlayer || target == null || HitSource.FiringWeapon != null || target.m_nview == null || !target.m_nview.IsValid())
		{
			return;
		}
		Player player = (Player)attacker;
		SyncOwner(player);
		if (Marks.Count == 0)
		{
			return;
		}
		ItemDrop.ItemData activeWeapon = MagicEffectsHelper.GetActiveWeapon(player);
		if (activeWeapon == null)
		{
			return;
		}
		Skills.SkillType skillType = activeWeapon.m_shared.m_skillType;
		if (skillType != Skills.SkillType.Axes && skillType != Skills.SkillType.Polearms)
		{
			return;
		}
		ZDOID zDOID = target.GetZDOID();
		if (!Marks.TryGetValue(zDOID, out var value))
		{
			return;
		}
		Marks.Remove(zDOID);
		DestroyMarker(value.Marker);
		if (!(Time.time > value.Until))
		{
			hit.ApplyModifier(1f + value.Value / 100f);
			float staminaRefund = StaminaRefund;
			if (staminaRefund > 0f)
			{
				player.AddStamina(staminaRefund);
			}
			Vector3 position = ((hit.m_point != Vector3.zero) ? hit.m_point : target.GetCenterPoint());
			SpawnLocalFx("vfx_archerytarget_bullseye_quint", position);
			SpawnLocalFx("fx_crit", position);
			EpicLoot.Log($"[QuarryMark] Mark used up on {target.m_name}: +{value.Value:0.#}% damage, +{staminaRefund:0.#} stamina.");
		}
	}

	private static void DestroyMarker(QuarryMarker marker)
	{
		if (marker != null)
		{
			Object.Destroy(marker.gameObject);
		}
	}

	internal static void WarmupAtLoad(bool drawn)
	{
		if (drawn && !(ZNetScene.instance == null))
		{
			string[] array = new string[3] { "vfx_archerytarget_bullseye", "vfx_archerytarget_bullseye_quint", "fx_crit" };
			foreach (string name in array)
			{
				LocalFx.Prewarm(ZNetScene.instance.GetPrefab(name), scaled: false);
			}
		}
	}

	private static void SpawnLocalFx(string name, Vector3 position)
	{
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(name) : null);
		if (gameObject == null)
		{
			if (MissingFxLogged.Add(name))
			{
				EpicLoot.LogWarning("[QuarryMark] could not find the '" + name + "' prefab; playing without it.");
			}
		}
		else
		{
			LocalFx.Spawn(gameObject, position, Quaternion.identity);
		}
	}
}
