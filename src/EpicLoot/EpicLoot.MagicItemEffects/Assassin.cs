using System;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class Assassin
{
	[HarmonyPatch(typeof(Player), "Update")]
	private static class Player_Update_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				OnLocalPlayerUpdate(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Attack), "GetAttackEitr", new Type[]
	{
		typeof(Character),
		typeof(ItemDrop.ItemData)
	})]
	private static class Attack_GetAttackEitr_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Attack __instance, ref float __result)
		{
			if (__instance == _strike)
			{
				__result = 0f;
			}
		}
	}

	[HarmonyPatch(typeof(Hud), "Update")]
	private static class Hud_Update_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Hud __instance)
		{
			AssassinChargeHud.Refresh(__instance);
		}
	}

	public const float DefaultMaxDistance = 20f;

	public const float DefaultHoverTime = 2f;

	public const float DefaultCooldown = 340f;

	public const float DefaultCooldownPerValue = 0.8f;

	public const float DefaultMinCooldown = 30f;

	private const string MaxDistanceKey = "MaxDistance";

	private const string HoverTimeKey = "HoverTime";

	private const string CooldownKey = "Cooldown";

	private const string CooldownPerValueKey = "CooldownPerValue";

	private const string MinCooldownKey = "MinCooldown";

	private const float HoverGrace = 0.3f;

	private const float StandOff = 0.3f;

	private const float MaxStepUp = 1.5f;

	private const float MaxDrop = 4f;

	private const float MaxWaterDepth = 1.2f;

	private const float MaxPitch = 45f;

	private const string HoodItem = "HelmetFenring";

	private static readonly string[] FxPrefabs = new string[2] { "fx_JotunWitch_Dodge", "sfx_jotunwitch_dodge" };

	private const string CooldownName = "EL_AssassinCooldown";

	private static StatusEffect _cooldownIndicator;

	private static bool _cooldownMissingLogged;

	private static bool _missingFxLogged;

	private static Player _owner;

	private static float _readyAt;

	private static Character _target;

	private static float _hoverStart;

	private static float _lastSeen;

	private static Attack _strike;

	private static int _groundMask;

	private static int _blockMask;

	private static readonly RaycastHit[] RayHits = new RaycastHit[32];

	private static readonly Collider[] OverlapHits = new Collider[16];

	private static readonly float[] SearchAngles = new float[8] { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f };

	private static float MaxDistance => EffectConfig.GetClamped(MagicEffectType.Assassin, "MaxDistance", 20f, 2f, 50f);

	private static float HoverTime => Mathf.Max(0.1f, EffectConfig.Get(MagicEffectType.Assassin, "HoverTime", 2f));

	private static int GroundMask
	{
		get
		{
			if (_groundMask == 0)
			{
				return _groundMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
			return _groundMask;
		}
	}

	private static int BlockMask
	{
		get
		{
			if (_blockMask == 0)
			{
				return _blockMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "vehicle", "character", "character_net", "character_ghost", "character_noenv");
			}
			return _blockMask;
		}
	}

	internal static float ChargeProgress
	{
		get
		{
			if (_target == null || _owner == null || _owner != Player.m_localPlayer)
			{
				return -1f;
			}
			return Mathf.Clamp01((Time.time - _hoverStart) / HoverTime);
		}
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.Assassin, (float value) => new object[4]
		{
			value,
			GetCooldown(value),
			MaxDistance,
			HoverTime
		});
	}

	private static float GetCooldown(float value)
	{
		float b = EffectConfig.Get(MagicEffectType.Assassin, "Cooldown", 340f) - value * EffectConfig.Get(MagicEffectType.Assassin, "CooldownPerValue", 0.8f);
		float a = EffectConfig.Get(MagicEffectType.Assassin, "MinCooldown", 30f);
		return Mathf.Max(0.1f, Mathf.Max(a, b));
	}

	private static void SyncOwner(Player player)
	{
		if (!(_owner == player))
		{
			_owner = player;
			_readyAt = 0f;
			_target = null;
		}
	}

	private static ItemDrop.ItemData GetStrikeWeapon(Player player)
	{
		ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
		if (currentWeapon == null || currentWeapon.m_shared.m_tamedOnly || (player.m_unarmedWeapon != null && currentWeapon == player.m_unarmedWeapon.m_itemData))
		{
			return null;
		}
		ItemDrop.ItemData.ItemType itemType = currentWeapon.m_shared.m_itemType;
		if (itemType != ItemDrop.ItemData.ItemType.OneHandedWeapon && itemType != ItemDrop.ItemData.ItemType.TwoHandedWeapon && itemType != ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft)
		{
			return null;
		}
		switch (currentWeapon.m_shared.m_skillType)
		{
		case Skills.SkillType.Bows:
		case Skills.SkillType.ElementalMagic:
		case Skills.SkillType.BloodMagic:
		case Skills.SkillType.Pickaxes:
		case Skills.SkillType.Crossbows:
		case Skills.SkillType.Fishing:
			return null;
		default:
		{
			if (!currentWeapon.HavePrimaryAttack())
			{
				return null;
			}
			Attack.AttackType attackType = currentWeapon.m_shared.m_attack.m_attackType;
			if (attackType != Attack.AttackType.Horizontal && attackType != Attack.AttackType.Vertical && attackType != Attack.AttackType.Area)
			{
				return null;
			}
			return currentWeapon;
		}
		}
	}

	private static bool CanHover(Player player)
	{
		if (!player.IsDead() && ((Character)player).TakeInput() && !player.InPlaceMode() && !player.IsAttached() && !player.IsTeleporting() && !player.InIntro() && !player.InCutscene() && !player.IsSleeping())
		{
			return player.m_doodadController == null;
		}
		return false;
	}

	private static bool CanStrike(Player player)
	{
		if (!player.InAttack() && !player.InDodge() && player.CanMove() && !player.IsKnockedBack() && !player.IsStaggering() && !player.InMinorAction())
		{
			return !player.IsSwimming();
		}
		return false;
	}

	private static void OnLocalPlayerUpdate(Player player)
	{
		SyncOwner(player);
		float time = Time.time;
		if (!player.HasActiveMagicEffect(MagicEffectType.Assassin, out var effectValue) || time < _readyAt || !CanHover(player))
		{
			_target = null;
			return;
		}
		ItemDrop.ItemData strikeWeapon = GetStrikeWeapon(player);
		if (strikeWeapon == null)
		{
			_target = null;
			return;
		}
		Character character = FindHoveredEnemy(player);
		if (character == null)
		{
			if (_target != null && time - _lastSeen > 0.3f)
			{
				_target = null;
			}
			return;
		}
		if (character != _target)
		{
			_target = character;
			_hoverStart = time;
		}
		_lastSeen = time;
		if (!(time - _hoverStart < HoverTime) && CanStrike(player))
		{
			Character target = _target;
			_target = null;
			TryAssassinate(player, target, strikeWeapon, effectValue);
		}
	}

	private static Character FindHoveredEnemy(Player player)
	{
		GameCamera instance = GameCamera.instance;
		if (instance == null)
		{
			return null;
		}
		int num = Physics.RaycastNonAlloc(instance.transform.position, instance.transform.forward, RayHits, 50f, player.m_interactMask);
		float num2 = float.MaxValue;
		Collider collider = null;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = RayHits[i];
			if (!(raycastHit.distance >= num2) && (!(raycastHit.collider.attachedRigidbody != null) || !(raycastHit.collider.attachedRigidbody.gameObject == player.gameObject)))
			{
				num2 = raycastHit.distance;
				collider = raycastHit.collider;
			}
		}
		if (collider == null)
		{
			return null;
		}
		Character character = ((collider.attachedRigidbody != null) ? collider.attachedRigidbody.GetComponent<Character>() : collider.GetComponent<Character>());
		if (!IsValidTarget(player, character))
		{
			return null;
		}
		return character;
	}

	private static bool IsValidTarget(Player player, Character target)
	{
		if (target == null || target == player || target.IsDead() || target.m_nview == null || !target.m_nview.IsValid())
		{
			return false;
		}
		if (!BaseAI.IsEnemy(player, target) && (!(target is Player) || !player.IsPVPEnabled() || !target.IsPVPEnabled()))
		{
			return false;
		}
		if (Vector3.Distance(player.GetCenterPoint(), target.GetCenterPoint()) - target.GetRadius() <= MaxDistance)
		{
			return !ParticleMist.IsMistBlocked(player.GetCenterPoint(), target.GetCenterPoint());
		}
		return false;
	}

	private static void TryAssassinate(Player player, Character target, ItemDrop.ItemData weapon, float value)
	{
		if (FindStrikePoint(player, target, out var point))
		{
			Vector3 position = player.transform.position;
			Vector3 vector = target.transform.position - point;
			vector.y = 0f;
			if (vector.sqrMagnitude < 0.0001f)
			{
				vector = player.transform.forward;
			}
			Quaternion quaternion = Quaternion.LookRotation(vector.normalized);
			PlayFx(position + Vector3.up, quaternion);
			MagicEffectsHelper.MovePlayer(player, point, quaternion);
			AimAt(player, target, quaternion);
			PlayFx(point + Vector3.up, quaternion);
			StartStrike(player, weapon, value);
			StartCooldown(player, GetCooldown(value));
		}
	}

	private static bool FindStrikePoint(Player player, Character target, out Vector3 point)
	{
		point = Vector3.zero;
		CapsuleCollider collider = ((Character)player).m_collider;
		float num = ((collider != null) ? collider.radius : 0.4f);
		float height = ((collider != null) ? collider.height : 1.8f);
		Vector3 position = target.transform.position;
		Vector3 centerPoint = target.GetCenterPoint();
		Vector3 vector = -target.transform.forward;
		vector.y = 0f;
		if (vector.sqrMagnitude < 0.0001f)
		{
			vector = position - player.transform.position;
			vector.y = 0f;
		}
		vector.Normalize();
		float num2 = target.GetRadius() + num + 0.3f;
		float[] searchAngles = SearchAngles;
		foreach (float y in searchAngles)
		{
			if (Physics.Raycast(position + Quaternion.Euler(0f, y, 0f) * vector * num2 + Vector3.up * 1.5f, Vector3.down, out var hitInfo, 5.5f, GroundMask, QueryTriggerInteraction.Ignore))
			{
				Vector3 point2 = hitInfo.point;
				if (!(Floating.GetLiquidLevel(point2) > point2.y + 1.2f) && !Physics.Linecast(centerPoint, point2 + Vector3.up, GroundMask, QueryTriggerInteraction.Ignore) && Fits(player, target, point2, num, height))
				{
					point = point2;
					return true;
				}
			}
		}
		return false;
	}

	private static bool Fits(Player player, Character target, Vector3 spot, float radius, float height)
	{
		Vector3 point = spot + Vector3.up * (radius + 0.25f);
		Vector3 point2 = spot + Vector3.up * Mathf.Max(radius + 0.25f, height - radius);
		int num = Physics.OverlapCapsuleNonAlloc(point, point2, radius, OverlapHits, BlockMask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num; i++)
		{
			Collider collider = OverlapHits[i];
			Transform transform = ((collider.attachedRigidbody != null) ? collider.attachedRigidbody.transform : collider.transform);
			if (!transform.IsChildOf(player.transform) && !transform.IsChildOf(target.transform))
			{
				return false;
			}
		}
		return true;
	}

	private static void AimAt(Player player, Character target, Quaternion yaw)
	{
		Vector3 vector = ((player.m_eye != null) ? player.m_eye.position : player.GetCenterPoint());
		Vector3 normalized = (target.GetCenterPoint() - vector).normalized;
		((Character)player).m_lookYaw = yaw;
		player.m_lookPitch = Mathf.Clamp((0f - Mathf.Asin(Mathf.Clamp(normalized.y, -1f, 1f))) * 57.29578f, -45f, 45f);
		((Character)player).m_lookTransitionTime = 0f;
		if (player.m_eye != null)
		{
			((Character)player).UpdateEyeRotation();
			((Character)player).m_lookDir = player.m_eye.forward;
		}
	}

	private static void StartStrike(Player player, ItemDrop.ItemData weapon, float value)
	{
		Attack attack = weapon.m_shared.m_attack.Clone();
		attack.m_attackStamina = 0f;
		attack.m_attackHealth = 0f;
		attack.m_attackHealthPercentage = 0f;
		attack.m_damageMultiplier *= value / 100f;
		if (((Humanoid)player).m_currentAttack != null)
		{
			((Humanoid)player).m_currentAttack.Stop();
			((Humanoid)player).m_previousAttack = ((Humanoid)player).m_currentAttack;
			((Humanoid)player).m_currentAttack = null;
		}
		_strike = attack;
		bool flag = false;
		try
		{
			flag = attack.Start(player, ((Character)player).m_body, ((Character)player).m_zanim, ((Character)player).m_animEvent, ((Humanoid)player).m_visEquipment, weapon, null, float.MaxValue, player.GetAttackDrawPercentage());
		}
		finally
		{
			if (!flag)
			{
				_strike = null;
			}
		}
		if (flag)
		{
			((Humanoid)player).m_currentAttack = attack;
			((Humanoid)player).m_currentAttackIsSecondary = false;
			((Humanoid)player).m_lastCombatTimer = 0f;
		}
	}

	private static void PlayFx(Vector3 position, Quaternion rotation)
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null)
		{
			return;
		}
		string[] fxPrefabs = FxPrefabs;
		foreach (string text in fxPrefabs)
		{
			GameObject prefab = instance.GetPrefab(text);
			if (prefab == null)
			{
				if (!_missingFxLogged)
				{
					_missingFxLogged = true;
					EpicLoot.LogWarning("[Assassin] could not find the '" + text + "' prefab; the teleport plays without it.");
				}
			}
			else
			{
				UnityEngine.Object.Instantiate(prefab, position, rotation);
			}
		}
	}

	private static void StartCooldown(Player player, float cooldown)
	{
		_readyAt = Time.time + cooldown;
		StatusEffect orCreateCooldownIndicator = GetOrCreateCooldownIndicator();
		if (orCreateCooldownIndicator != null)
		{
			orCreateCooldownIndicator.m_ttl = cooldown;
			player.GetSEMan().AddStatusEffect(orCreateCooldownIndicator, resetTime: true, 0, 0f, -1);
		}
	}

	private static StatusEffect GetOrCreateCooldownIndicator()
	{
		if (_cooldownIndicator != null)
		{
			return _cooldownIndicator;
		}
		Sprite sprite = ObjectDB.instance?.GetItemPrefab("HelmetFenring")?.GetComponent<ItemDrop>()?.m_itemData.GetIcon();
		if (sprite == null)
		{
			if (!_cooldownMissingLogged)
			{
				_cooldownMissingLogged = true;
				EpicLoot.LogWarning("[Assassin] could not find the 'HelmetFenring' icon; the cooldown will not display.");
			}
			return null;
		}
		StatusEffect statusEffect = ScriptableObject.CreateInstance<StatusEffect>();
		statusEffect.name = "EL_AssassinCooldown";
		statusEffect.m_name = "$mod_epicloot_se_assassin";
		statusEffect.m_icon = sprite;
		statusEffect.m_ttl = 30f;
		statusEffect.m_cooldownIcon = true;
		_cooldownIndicator = statusEffect;
		return _cooldownIndicator;
	}
}
