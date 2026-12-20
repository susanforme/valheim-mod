using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using EpicLoot.Config;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class ShieldThrow
{
	private class Flight
	{
		public Vector3 Start;

		public Vector3 End;

		public float OutTime;

		public float HangTime;

		public float BackTime;

		public float ReleaseTime;

		public float Damage;

		public Vector3 LastPosition;

		public int LastLeg;

		public bool AnyHit;

		public readonly HashSet<GameObject> OutHits = new HashSet<GameObject>();

		public readonly HashSet<GameObject> BackHits = new HashSet<GameObject>();
	}

	[HarmonyPatch(typeof(Player), "Update")]
	private static class Player_Update_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Player __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				OnLocalPlayerUpdate(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(PlayerController), "FixedUpdate")]
	private static class PlayerController_FixedUpdate_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(PlayerController __instance)
		{
			Player character = __instance.m_character;
			if (character != null && character == Player.m_localPlayer)
			{
				OnLocalPlayerFixedUpdate(character);
			}
		}
	}

	[HarmonyPatch(typeof(HitData), "BlockDamage")]
	private static class HitData_BlockDamage_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(float damage)
		{
			if (_measuring)
			{
				OnBlocked(damage);
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "IsBlocking")]
	private static class Humanoid_IsBlocking_Patch
	{
		[HarmonyPrefix]
		private static bool Prefix(Humanoid __instance, ref bool __result)
		{
			if (_flight == null || (object)__instance != Player.m_localPlayer)
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Attack), "OnAttackTrigger")]
	private static class Attack_OnAttackTrigger_Patch
	{
		[HarmonyPriority(800)]
		[HarmonyPrefix]
		private static bool Prefix(Attack __instance)
		{
			if (__instance != _windup)
			{
				return true;
			}
			if (__instance.m_character is Player player && OverwhelmingLaunch.IsFromInterruptedSwing(player))
			{
				return false;
			}
			_windup = null;
			Release(__instance);
			return false;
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
			if (__instance == _windup)
			{
				__result = 0f;
			}
		}
	}

	[HarmonyPatch(typeof(Game), "Awake")]
	private static class Game_Awake_Patch
	{
		private static bool _speedHandlerAdded;

		[HarmonyPostfix]
		private static void Postfix()
		{
			if (!_speedHandlerAdded)
			{
				_speedHandlerAdded = true;
				AnimationSpeedManager.Add(ModifyThrowSpeed);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			((Character)__instance).m_nview?.Register("el-stv", (long sender, ZPackage pkg) =>
			{
				ThrownShieldVisual.OnRpc(__instance, pkg);
			});
		}
	}

	[HarmonyPatch(typeof(KeyHints), "UpdateHints")]
	private static class KeyHints_UpdateHints_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(KeyHints __instance)
		{
			ThrowHint.Refresh(__instance);
		}
	}

	[HarmonyPatch(typeof(Hud), "Update")]
	private static class Hud_Update_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Hud __instance)
		{
			RefreshGauge(__instance);
		}
	}

	public const float DefaultMaxDistance = 15f;

	public const float DefaultProjectileSpeed = 30f;

	public const float DefaultHangTime = 0.1f;

	public const float DefaultThrowAnimationSpeed = 1.3f;

	public const float DefaultStaggerMultiplier = 1.5f;

	public const float DefaultHitRadius = 0.75f;

	public const float DefaultStaminaCost = 20f;

	public const float DefaultMaxGaugeBonusPercent = 300f;

	public const float DefaultGaugeCapacity = 5f;

	public const float DefaultGaugeDecayDelay = 10f;

	public const float DefaultGaugeDecayRate = 20f;

	public const float DefaultPushForce = 40f;

	private const string MaxDistanceKey = "MaxDistance";

	private const string ProjectileSpeedKey = "ProjectileSpeed";

	private const string HangTimeKey = "HangTime";

	private const string ThrowAnimationSpeedKey = "ThrowAnimationSpeed";

	private const string StaggerMultiplierKey = "StaggerMultiplier";

	private const string HitRadiusKey = "HitRadius";

	private const string StaminaCostKey = "StaminaCost";

	private const string MaxGaugeBonusPercentKey = "MaxGaugeBonusPercent";

	private const string GaugeCapacityKey = "GaugeCapacity";

	private const string GaugeDecayDelayKey = "GaugeDecayDelay";

	private const string GaugeDecayRateKey = "GaugeDecayRate";

	private const string PushForceKey = "PushForce";

	private const string ThrowAttackItem = "SpearFlint";

	private const float WallStandOff = 0.3f;

	private const float MinPhaseTime = 0.05f;

	private const float BlockingSkillRaise = 1f;

	internal const int LegOut = 0;

	internal const int LegHang = 1;

	internal const int LegBack = 2;

	internal const int LegDone = 3;

	private static Player _owner;

	private static Attack _windup;

	private static Attack _throwAttack;

	private static Flight _flight;

	private static bool _missingPrefabLogged;

	private static float _stored;

	private static float _fullAt;

	private static float _capacity;

	private static float _lastBlockTime = float.NegativeInfinity;

	private static bool _measuring;

	private static readonly SetAbilityKeyHint ThrowHint = new SetAbilityKeyHint("EL_ShieldThrow", "$mod_epicloot_shieldthrow_hint", () => GetThrowShield(Player.m_localPlayer) != null, () => ELConfig.ShieldThrowKey, () => ELConfig.ShieldThrowGamepadButton);

	private static readonly SetGaugeBar GaugeBar = new SetGaugeBar("EL_ShieldThrowGauge", 160f, new Color(0.85f, 0.66f, 0.22f), new Color(1f, 0.9f, 0.5f), new Color(0.5f, 0.38f, 0.1f));

	private static int _shownBonus = -1;

	private static string _shownBonusText = "";

	private static int _solidMask;

	private static int _characterMask;

	private static readonly RaycastHit[] RayHits = new RaycastHit[32];

	private static readonly Collider[] HitBuffer = new Collider[128];

	private static float MaxDistance => EffectConfig.GetClamped(MagicEffectType.ShieldThrow, "MaxDistance", 15f, 5f, 60f);

	private static float ProjectileSpeed => EffectConfig.GetClamped(MagicEffectType.ShieldThrow, "ProjectileSpeed", 30f, 5f, 100f);

	private static float HangTime => EffectConfig.GetClamped(MagicEffectType.ShieldThrow, "HangTime", 0.1f, 0f, 2f);

	private static float ThrowAnimationSpeed => EffectConfig.GetClamped(MagicEffectType.ShieldThrow, "ThrowAnimationSpeed", 1.3f, 0.25f, 4f);

	private static float StaggerMultiplier => EffectConfig.GetClamped(MagicEffectType.ShieldThrow, "StaggerMultiplier", 1.5f, 0f, 10f);

	private static float HitRadius => EffectConfig.GetClamped(MagicEffectType.ShieldThrow, "HitRadius", 0.75f, 0.2f, 3f);

	private static float StaminaCost => EffectConfig.GetClamped(MagicEffectType.ShieldThrow, "StaminaCost", 20f, 0f, 200f);

	private static float MaxGaugeBonusPercent => EffectConfig.GetClamped(MagicEffectType.ShieldThrow, "MaxGaugeBonusPercent", 300f, 0f, 1000f);

	private static float GaugeCapacity => EffectConfig.GetClamped(MagicEffectType.ShieldThrow, "GaugeCapacity", 5f, 0.5f, 50f);

	private static float GaugeDecayDelay => EffectConfig.GetClamped(MagicEffectType.ShieldThrow, "GaugeDecayDelay", 10f, 0f, 60f);

	private static float GaugeDecayRate => EffectConfig.GetClamped(MagicEffectType.ShieldThrow, "GaugeDecayRate", 20f, 1f, 100f);

	private static float PushForce => EffectConfig.GetClamped(MagicEffectType.ShieldThrow, "PushForce", 40f, 0f, 300f);

	private static int SolidMask
	{
		get
		{
			if (_solidMask == 0)
			{
				return _solidMask = LayerMask.GetMask("Default", "static_solid", "piece", "terrain", "blocker", "vehicle");
			}
			return _solidMask;
		}
	}

	private static int CharacterMask
	{
		get
		{
			if (_characterMask == 0)
			{
				return _characterMask = LayerMask.GetMask("character", "character_net", "character_ghost", "hitbox", "character_noenv");
			}
			return _characterMask;
		}
	}

	private static float GaugeFraction
	{
		get
		{
			if (!(_capacity > 0f))
			{
				return 0f;
			}
			return Mathf.Clamp01(_stored / _capacity);
		}
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.ShieldThrow, (float value) => new object[3] { value, MaxGaugeBonusPercent, StaminaCost });
	}

	private static void SyncOwner(Player player)
	{
		if (!(_owner == player))
		{
			_owner = player;
			_windup = null;
			_throwAttack = null;
			_flight = null;
			_stored = 0f;
			_fullAt = 0f;
			_capacity = 0f;
			_lastBlockTime = float.NegativeInfinity;
			_measuring = false;
		}
	}

	internal static ItemDrop.ItemData GetThrowShield(Player player)
	{
		if (player == null || !player.HasActiveMagicEffect(MagicEffectType.ShieldThrow, out var _))
		{
			return null;
		}
		ItemDrop.ItemData leftItem = player.LeftItem;
		if (leftItem == null || leftItem.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Shield || !(leftItem.m_dropPrefab != null))
		{
			return null;
		}
		return leftItem;
	}

	private static float BlockPower(Player player, ItemDrop.ItemData shield)
	{
		return shield.GetBlockPower(player.GetSkillFactor(Skills.SkillType.Blocking));
	}

	public static void BeforeBlock(Humanoid blocker)
	{
		_measuring = false;
		if (!(blocker == null) && !(blocker != Player.m_localPlayer))
		{
			Player player = (Player)blocker;
			SyncOwner(player);
			_measuring = GetThrowShield(player) != null;
		}
	}

	public static void AfterBlock()
	{
		_measuring = false;
	}

	private static void OnBlocked(float blocked)
	{
		Player owner = _owner;
		ItemDrop.ItemData throwShield = GetThrowShield(owner);
		if (throwShield != null && !(blocked <= 0f))
		{
			_capacity = GaugeCapacity * BlockPower(owner, throwShield);
			_fullAt = _capacity;
			_stored = Mathf.Min(_stored + blocked, _capacity);
			_lastBlockTime = Time.time;
		}
	}

	private static void UpdateGauge(Player player, float dt)
	{
		ItemDrop.ItemData throwShield = GetThrowShield(player);
		_capacity = ((throwShield != null) ? (GaugeCapacity * BlockPower(player, throwShield)) : 0f);
		if (_stored > 0f && Time.time - _lastBlockTime > GaugeDecayDelay)
		{
			float num = Mathf.Max(_fullAt, 1f);
			_stored = Mathf.Max(0f, _stored - num * GaugeDecayRate / 100f * dt);
		}
	}

	private static KeyCode Bound(ConfigEntry<KeyCode> entry)
	{
		return entry?.Value ?? KeyCode.None;
	}

	private static bool KeyDown(KeyCode key)
	{
		if (key != KeyCode.None)
		{
			return ZInput.GetKeyDown(key, logWarning: false);
		}
		return false;
	}

	private static bool KeyHeld(KeyCode key)
	{
		if (key != KeyCode.None)
		{
			return ZInput.GetKey(key, logWarning: false);
		}
		return false;
	}

	private static void OnLocalPlayerUpdate(Player player)
	{
		SyncOwner(player);
		if (player.IsDead())
		{
			_flight = null;
			return;
		}
		UpdateGauge(player, Time.deltaTime);
		if (_flight != null)
		{
			AdvanceFlight(player, _flight);
		}
		KeyCode key = Bound(ELConfig.ShieldThrowKey);
		KeyCode keyCode = Bound(ELConfig.ShieldThrowGamepadButton);
		bool flag = KeyDown(key);
		bool flag2 = SetAbilityKeys.GamepadButtonDown(player, keyCode);
		if ((flag || flag2) && ((Character)player).TakeInput() && !Hud.InRadial() && GetThrowShield(player) != null)
		{
			if (flag)
			{
				OverwhelmingLaunch.ConsumeKey(key, refresh: true);
			}
			if (flag2)
			{
				OverwhelmingLaunch.ConsumeKey(keyCode, refresh: true);
			}
			TryStartThrow(player);
		}
	}

	private static void OnLocalPlayerFixedUpdate(Player player)
	{
		KeyCode key = Bound(ELConfig.ShieldThrowKey);
		KeyCode keyCode = Bound(ELConfig.ShieldThrowGamepadButton);
		bool flag = KeyHeld(key);
		bool flag2 = SetAbilityKeys.GamepadButtonHeld(player, keyCode);
		if ((flag || flag2) && ((Character)player).TakeInput() && GetThrowShield(player) != null)
		{
			if (flag)
			{
				OverwhelmingLaunch.ConsumeKey(key, refresh: false);
			}
			if (flag2)
			{
				OverwhelmingLaunch.ConsumeKey(keyCode, refresh: false);
			}
		}
	}

	private static void TryStartThrow(Player player)
	{
		if (_flight != null || IsThrowing(player) || player.InDodge() || !player.CanMove() || player.IsKnockedBack() || player.IsStaggering() || player.InMinorAction() || player.IsSwimming() || player.IsAttached() || player.InPlaceMode())
		{
			return;
		}
		float staminaCost = StaminaCost;
		if (staminaCost > 0f && !player.HaveStamina(staminaCost))
		{
			Hud.instance?.StaminaBarEmptyFlash();
			return;
		}
		ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
		ItemDrop itemDrop = ObjectDB.instance?.GetItemPrefab("SpearFlint")?.GetComponent<ItemDrop>();
		if (currentWeapon == null || itemDrop == null)
		{
			if (itemDrop == null && !_missingPrefabLogged)
			{
				_missingPrefabLogged = true;
				EpicLoot.LogWarning("[ShieldThrow] SpearFlint not found; shield throw disabled.");
			}
			return;
		}
		bool flag = player.InAttack();
		Attack attack = itemDrop.m_itemData.m_shared.m_secondaryAttack.Clone();
		attack.m_consumeItem = false;
		attack.m_attackStamina = 0f;
		attack.m_attackHealth = 0f;
		attack.m_attackHealthPercentage = 0f;
		if (((Humanoid)player).m_currentAttack != null)
		{
			((Humanoid)player).m_currentAttack.Stop();
			((Humanoid)player).m_previousAttack = ((Humanoid)player).m_currentAttack;
			((Humanoid)player).m_currentAttack = null;
		}
		_windup = attack;
		if (!attack.Start(player, ((Character)player).m_body, ((Character)player).m_zanim, ((Character)player).m_animEvent, ((Humanoid)player).m_visEquipment, currentWeapon, ((Humanoid)player).m_previousAttack, ((Humanoid)player).m_timeSinceLastAttack, player.GetAttackDrawPercentage()))
		{
			_windup = null;
			return;
		}
		if (staminaCost > 0f)
		{
			player.UseStamina(staminaCost);
		}
		_throwAttack = attack;
		((Humanoid)player).m_currentAttack = attack;
		((Humanoid)player).m_lastCombatTimer = 0f;
		if (flag)
		{
			OverwhelmingLaunch.CutToThrow(player, attack);
		}
	}

	private static bool IsThrowing(Player player)
	{
		if (_throwAttack != null && ((Humanoid)player).m_currentAttack == _throwAttack && !_throwAttack.IsDone())
		{
			return player.InAttack();
		}
		return false;
	}

	private static double ModifyThrowSpeed(Character character, double speed)
	{
		if (!(_owner != null) || (object)character != _owner || !IsThrowing(_owner))
		{
			return speed;
		}
		return speed * (double)ThrowAnimationSpeed;
	}

	internal static Vector3 LeftHandPosition(Player player)
	{
		Transform transform = ((((Humanoid)player).m_visEquipment != null) ? ((Humanoid)player).m_visEquipment.m_leftHand : null);
		if (!(transform != null))
		{
			return player.GetCenterPoint();
		}
		return transform.position;
	}

	private static void Release(Attack attack)
	{
		Player player = attack.m_character as Player;
		if (!(player == null) && !(player != Player.m_localPlayer) && !player.IsStaggering() && player.HasActiveMagicEffect(MagicEffectType.ShieldThrow, out var effectValue))
		{
			ItemDrop.ItemData throwShield = GetThrowShield(player);
			if (throwShield != null)
			{
				Vector3 vector = LeftHandPosition(player);
				Vector3 vector2 = FindTurnPoint(player, vector, MaxDistance, out var hitSolid);
				float projectileSpeed = ProjectileSpeed;
				float num = Mathf.Max(0.05f, Vector3.Distance(vector, vector2) / projectileSpeed);
				float hangTime = HangTime;
				float gaugeFraction = GaugeFraction;
				float num2 = BlockPower(player, throwShield) * effectValue / 100f * (1f + MaxGaugeBonusPercent / 100f * gaugeFraction);
				_stored = 0f;
				_flight = new Flight
				{
					Start = vector,
					End = vector2,
					OutTime = num,
					HangTime = hangTime,
					BackTime = num,
					ReleaseTime = Time.time,
					Damage = num2,
					LastPosition = vector,
					LastLeg = 0
				};
				EpicLoot.Log($"[ShieldThrow] Released {throwShield.m_shared.m_name}: turns at {vector2} in {num:0.00}s " + $"(solid: {hitSolid}), gauge {gaugeFraction:P0}, damage {num2:0.#} per hit.");
				ThrownShieldVisual.Broadcast(player, throwShield, vector2, num, hangTime, num, hitSolid);
			}
		}
	}

	private static Vector3 FindTurnPoint(Player player, Vector3 start, float maxDistance, out bool hitSolid)
	{
		Vector3 eyePoint = player.GetEyePoint();
		Vector3 lookDir = player.GetLookDir();
		hitSolid = RaycastSolid(player, eyePoint, lookDir, maxDistance, out var point);
		if (!hitSolid)
		{
			point = eyePoint + lookDir * maxDistance;
		}
		Vector3 vector = point - start;
		float num = vector.magnitude;
		if (num < 0.01f)
		{
			return start;
		}
		Vector3 vector2 = vector / num;
		if (RaycastSolid(player, start, vector2, num, out var point2))
		{
			point = point2;
			hitSolid = true;
			num = Vector3.Distance(start, point);
		}
		if (!hitSolid)
		{
			return point;
		}
		return start + vector2 * Mathf.Max(0f, num - 0.3f);
	}

	private static bool RaycastSolid(Player player, Vector3 from, Vector3 dir, float distance, out Vector3 point)
	{
		int num = Physics.RaycastNonAlloc(from, dir, RayHits, distance, SolidMask, QueryTriggerInteraction.Ignore);
		float num2 = float.MaxValue;
		point = Vector3.zero;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = RayHits[i];
			if (!(raycastHit.distance >= num2) && !(Projectile.FindHitObject(raycastHit.collider) == player.gameObject))
			{
				num2 = raycastHit.distance;
				point = raycastHit.point;
			}
		}
		return num2 < float.MaxValue;
	}

	internal static Vector3 PathPosition(Vector3 start, Vector3 end, Vector3 hand, float outTime, float hangTime, float backTime, float elapsed, out int leg)
	{
		if (elapsed < outTime)
		{
			leg = 0;
			return Vector3.Lerp(start, end, elapsed / outTime);
		}
		float num = elapsed - outTime - hangTime;
		if (num < 0f)
		{
			leg = 1;
			return end;
		}
		if (num >= backTime)
		{
			leg = 3;
			return hand;
		}
		leg = 2;
		return Vector3.Lerp(end, hand, num / backTime);
	}

	private static void AdvanceFlight(Player player, Flight flight)
	{
		float elapsed = Time.time - flight.ReleaseTime;
		Vector3 vector = PathPosition(flight.Start, flight.End, LeftHandPosition(player), flight.OutTime, flight.HangTime, flight.BackTime, elapsed, out var leg);
		Vector3 dir = flight.End - flight.Start;
		if (flight.LastLeg == 0 && leg != 0)
		{
			Sweep(player, flight, flight.LastPosition, flight.End, dir, flight.OutHits);
			flight.LastPosition = flight.End;
		}
		switch (leg)
		{
		case 0:
			Sweep(player, flight, flight.LastPosition, vector, dir, flight.OutHits);
			break;
		default:
		{
			Vector3 dir2 = vector - flight.LastPosition;
			if (dir2.sqrMagnitude < 0.0001f)
			{
				dir2 = vector - flight.End;
			}
			Sweep(player, flight, flight.LastPosition, vector, dir2, flight.BackHits);
			break;
		}
		case 1:
			break;
		}
		flight.LastPosition = vector;
		flight.LastLeg = leg;
		if (leg == 3)
		{
			_flight = null;
		}
	}

	private static void Sweep(Player player, Flight flight, Vector3 from, Vector3 to, Vector3 dir, HashSet<GameObject> hitSet)
	{
		dir.y = 0f;
		dir = ((dir.sqrMagnitude > 0.0001f) ? dir.normalized : player.transform.forward);
		int num = Physics.OverlapCapsuleNonAlloc(from, to, HitRadius, HitBuffer, CharacterMask, QueryTriggerInteraction.UseGlobal);
		int num2 = 0;
		for (int i = 0; i < num; i++)
		{
			if (HitCharacter(player, HitBuffer[i], to, dir, flight.Damage, hitSet))
			{
				num2++;
			}
		}
		if (num2 > 0 && !flight.AnyHit)
		{
			flight.AnyHit = true;
			player.RaiseSkill(Skills.SkillType.Blocking);
		}
	}

	private static bool HitCharacter(Player player, Collider collider, Vector3 center, Vector3 dir, float damage, HashSet<GameObject> hitSet)
	{
		if (collider == null)
		{
			return false;
		}
		GameObject gameObject = Projectile.FindHitObject(collider);
		if (gameObject == null || gameObject == player.gameObject || !hitSet.Add(gameObject))
		{
			return false;
		}
		Character component = gameObject.GetComponent<Character>();
		if (component == null || component.IsDead())
		{
			return false;
		}
		bool flag = BaseAI.IsEnemy(player, component) || (component.GetBaseAI() != null && component.GetBaseAI().IsAggravatable());
		if (!player.IsPVPEnabled() && !flag)
		{
			return false;
		}
		if (component.IsDodgeInvincible())
		{
			(component as Player)?.HitWhileDodging();
			return false;
		}
		Vector3 point = ((collider is MeshCollider) ? collider.ClosestPointOnBounds(center) : collider.ClosestPoint(center));
		HitData hitData = new HitData
		{
			m_point = point,
			m_dir = dir,
			m_hitCollider = collider,
			m_pushForce = PushForce,
			m_staggerMultiplier = StaggerMultiplier,
			m_dodgeable = true,
			m_blockable = true,
			m_hitType = HitData.HitType.PlayerHit,
			m_skill = Skills.SkillType.None
		};
		hitData.m_damage.m_blunt = damage;
		hitData.SetAttacker(player);
		HitSource.DealBonusDamage(component, hitData);
		return true;
	}

	private static void RefreshGauge(Hud hud)
	{
		Player localPlayer = Player.m_localPlayer;
		bool flag = localPlayer != null && localPlayer == _owner && GetThrowShield(localPlayer) != null;
		float num = (flag ? GaugeFraction : 0f);
		int num2 = Mathf.RoundToInt(MaxGaugeBonusPercent * num);
		if (num2 != _shownBonus)
		{
			_shownBonus = num2;
			_shownBonusText = $"+{num2}%";
		}
		GaugeBar.Refresh(hud, flag, num, _shownBonusText);
	}
}
