using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using EpicLoot.Config;
using EpicLoot.General;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class OverwhelmingLaunch
{
	private class PendingSlam
	{
		public float Time;

		public Vector3 Point;

		public ItemDrop.ItemData Weapon;

		public HitData.DamageTypes Damage;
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

	[HarmonyPatch(typeof(Attack), "Start")]
	private static class Attack_Start_Patch
	{
		[HarmonyPrefix]
		private static bool Prefix(Attack __instance, Humanoid character, ItemDrop.ItemData weapon, ref bool __result)
		{
			if (character == null || character != Player.m_localPlayer || __instance == _launchAttack || !IsInFlight(weapon))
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
			if (__instance != _launchAttack)
			{
				return true;
			}
			if (__instance.m_character is Player player && IsFromInterruptedSwing(player))
			{
				return false;
			}
			_launchAttack = null;
			Release(__instance);
			return false;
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
			if (__instance == _launchAttack)
			{
				__result *= CostScale;
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			((Character)__instance).m_nview?.Register("el-olv", (long sender, ZPackage pkg) =>
			{
				LaunchedWeaponVisual.OnRpc(__instance, pkg);
			});
		}
	}

	[HarmonyPatch(typeof(KeyHints), "UpdateHints")]
	private static class KeyHints_UpdateHints_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(KeyHints __instance)
		{
			LaunchHint.Refresh(__instance);
		}
	}

	public const float DefaultMaxDistance = 30f;

	public const float DefaultProjectileSpeed = 25f;

	public const float DefaultHangTime = 0.2f;

	public const float DefaultRadius = 4f;

	public const float DefaultStaggerMultiplier = 2f;

	public const float DefaultCostScale = 3f;

	public const float DefaultThrowAnimationSpeed = 1.3f;

	private const string MaxDistanceKey = "MaxDistance";

	private const string ProjectileSpeedKey = "ProjectileSpeed";

	private const string HangTimeKey = "HangTime";

	private const string RadiusKey = "Radius";

	private const string StaggerMultiplierKey = "StaggerMultiplier";

	private const string CostScaleKey = "CostScale";

	private const string ThrowAnimationSpeedKey = "ThrowAnimationSpeed";

	private const string ThrowAttackItem = "SpearFlint";

	private const string SlamEffectItem = "SledgeDemolisher";

	private static readonly int ThrowStateHash = Animator.StringToHash("spear_throw");

	private const float InterruptCrossFade = 0.1f;

	private static readonly string[] SlamEffectPrefabs = new string[2] { "fx_swing_camshake", "fx_sledge_demolisher_hit" };

	private static Player _owner;

	private static Attack _launchAttack;

	private static Attack _throwAttack;

	private static ItemDrop.ItemData _inFlightWeapon;

	private static float _inFlightUntil;

	private static PendingSlam _pendingSlam;

	private static bool _missingPrefabLogged;

	private static readonly SetAbilityKeyHint LaunchHint = new SetAbilityKeyHint("EL_OverwhelmingLaunch", "$mod_epicloot_overwhelminglaunch_hint", () => GetLaunchWeapon(Player.m_localPlayer) != null, () => ELConfig.OverwhelmingLaunchKey, () => ELConfig.OverwhelmingLaunchGamepadButton);

	private static int _landMask;

	private static readonly RaycastHit[] RayHits = new RaycastHit[32];

	private static readonly Collider[] SlamHits = new Collider[128];

	private static readonly HashSet<GameObject> SlamHitSet = new HashSet<GameObject>();

	private static readonly Dictionary<KeyCode, List<string>> CollidingButtons = new Dictionary<KeyCode, List<string>>();

	private static float MaxDistance => EffectConfig.GetClamped(MagicEffectType.OverwhelmingLaunch, "MaxDistance", 30f, 1f, 200f);

	private static float ProjectileSpeed => Mathf.Max(1f, EffectConfig.Get(MagicEffectType.OverwhelmingLaunch, "ProjectileSpeed", 25f));

	private static float HangTime => Mathf.Max(0f, EffectConfig.Get(MagicEffectType.OverwhelmingLaunch, "HangTime", 0.2f));

	private static float Radius => EffectConfig.GetClamped(MagicEffectType.OverwhelmingLaunch, "Radius", 4f, 0.5f, 30f);

	private static float StaggerMultiplier => Mathf.Max(0f, EffectConfig.Get(MagicEffectType.OverwhelmingLaunch, "StaggerMultiplier", 2f));

	private static float CostScale => Mathf.Max(0f, EffectConfig.Get(MagicEffectType.OverwhelmingLaunch, "CostScale", 3f));

	private static float ThrowAnimationSpeed => EffectConfig.GetClamped(MagicEffectType.OverwhelmingLaunch, "ThrowAnimationSpeed", 1.3f, 0.25f, 4f);

	private static int LandMask
	{
		get
		{
			if (_landMask == 0)
			{
				return _landMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain", "character", "character_net", "character_ghost", "hitbox", "character_noenv", "vehicle");
			}
			return _landMask;
		}
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.OverwhelmingLaunch, (float value) => new object[2] { value, CostScale });
	}

	private static void SyncOwner(Player player)
	{
		if (!(_owner == player))
		{
			_owner = player;
			_launchAttack = null;
			_throwAttack = null;
			_inFlightWeapon = null;
			_inFlightUntil = 0f;
			_pendingSlam = null;
		}
	}

	internal static bool IsInFlight(ItemDrop.ItemData weapon)
	{
		if (weapon != null && weapon == _inFlightWeapon)
		{
			return Time.time < _inFlightUntil;
		}
		return false;
	}

	private static bool IsLaunchable(Player player, ItemDrop.ItemData weapon)
	{
		if (weapon == null || weapon.m_dropPrefab == null || weapon.m_shared.m_tamedOnly || (player.m_unarmedWeapon != null && weapon == player.m_unarmedWeapon.m_itemData))
		{
			return false;
		}
		ItemDrop.ItemData.ItemType itemType = weapon.m_shared.m_itemType;
		if (itemType != ItemDrop.ItemData.ItemType.OneHandedWeapon && itemType != ItemDrop.ItemData.ItemType.TwoHandedWeapon && itemType != ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft)
		{
			return false;
		}
		switch (weapon.m_shared.m_skillType)
		{
		case Skills.SkillType.Bows:
		case Skills.SkillType.ElementalMagic:
		case Skills.SkillType.BloodMagic:
		case Skills.SkillType.Pickaxes:
		case Skills.SkillType.Crossbows:
		case Skills.SkillType.Fishing:
			return false;
		default:
		{
			if (!weapon.HavePrimaryAttack())
			{
				return false;
			}
			Attack.AttackType attackType = weapon.m_shared.m_attack.m_attackType;
			if (attackType != Attack.AttackType.Horizontal && attackType != Attack.AttackType.Vertical)
			{
				return attackType == Attack.AttackType.Area;
			}
			return true;
		}
		}
	}

	internal static ItemDrop.ItemData GetLaunchWeapon(Player player)
	{
		if (player == null || !player.HasActiveMagicEffect(MagicEffectType.OverwhelmingLaunch, out var _))
		{
			return null;
		}
		ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
		if (!IsLaunchable(player, currentWeapon))
		{
			return null;
		}
		return currentWeapon;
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
			_pendingSlam = null;
			return;
		}
		if (_pendingSlam != null && Time.time >= _pendingSlam.Time)
		{
			PendingSlam pendingSlam = _pendingSlam;
			_pendingSlam = null;
			DoSlam(player, pendingSlam);
		}
		KeyCode key = Bound(ELConfig.OverwhelmingLaunchKey);
		KeyCode keyCode = Bound(ELConfig.OverwhelmingLaunchGamepadButton);
		bool flag = KeyDown(key);
		bool flag2 = SetAbilityKeys.GamepadButtonDown(player, keyCode);
		if ((!flag && !flag2) || !((Character)player).TakeInput() || Hud.InRadial())
		{
			return;
		}
		ItemDrop.ItemData launchWeapon = GetLaunchWeapon(player);
		if (launchWeapon != null)
		{
			if (flag)
			{
				ConsumeKey(key, refresh: true);
			}
			if (flag2)
			{
				ConsumeKey(keyCode, refresh: true);
			}
			TryStartLaunch(player, launchWeapon);
		}
	}

	private static void OnLocalPlayerFixedUpdate(Player player)
	{
		KeyCode key = Bound(ELConfig.OverwhelmingLaunchKey);
		KeyCode keyCode = Bound(ELConfig.OverwhelmingLaunchGamepadButton);
		bool flag = KeyHeld(key);
		bool flag2 = SetAbilityKeys.GamepadButtonHeld(player, keyCode);
		if ((flag || flag2) && ((Character)player).TakeInput() && GetLaunchWeapon(player) != null)
		{
			if (flag)
			{
				ConsumeKey(key, refresh: false);
			}
			if (flag2)
			{
				ConsumeKey(keyCode, refresh: false);
			}
		}
	}

	internal static void ConsumeKey(KeyCode key, bool refresh)
	{
		ZInput instance = ZInput.instance;
		if (instance == null)
		{
			return;
		}
		if (refresh || !CollidingButtons.TryGetValue(key, out var value))
		{
			value = new List<string>();
			string text = ZInput.KeyCodeToPath(key, false);
			foreach (KeyValuePair<string, ZInput.ButtonDef> button in instance.m_buttons)
			{
				ZInput.ButtonDef value2 = button.Value;
				if (value2?.ButtonAction != null && value2.ButtonAction.bindings.Count != 0 && (value2.GetActionPath() == text || value2.GetActionPath(effective: false) == text))
				{
					value.Add(button.Key);
				}
			}
			CollidingButtons[key] = value;
		}
		foreach (string item in value)
		{
			ZInput.ResetButtonStatus(item);
		}
	}

	private static void TryStartLaunch(Player player, ItemDrop.ItemData weapon)
	{
		if (_pendingSlam != null || Time.time < _inFlightUntil || IsThrowing(player) || player.InDodge() || !player.CanMove() || player.IsKnockedBack() || player.IsStaggering() || player.InMinorAction() || player.IsSwimming() || player.IsAttached() || player.InPlaceMode())
		{
			return;
		}
		bool flag = player.InAttack();
		ItemDrop itemDrop = ObjectDB.instance?.GetItemPrefab("SpearFlint")?.GetComponent<ItemDrop>();
		if (itemDrop == null)
		{
			if (!_missingPrefabLogged)
			{
				_missingPrefabLogged = true;
				EpicLoot.LogWarning("[OverwhelmingLaunch] SpearFlint not found; launch disabled.");
			}
			return;
		}
		Attack attack = weapon.m_shared.m_attack;
		float costScale = CostScale;
		Attack attack2 = itemDrop.m_itemData.m_shared.m_secondaryAttack.Clone();
		attack2.m_consumeItem = false;
		attack2.m_attackStamina = attack.m_attackStamina * costScale;
		attack2.m_attackHealth = attack.m_attackHealth * costScale;
		attack2.m_attackHealthPercentage = attack.m_attackHealthPercentage * costScale;
		if (((Humanoid)player).m_currentAttack != null)
		{
			((Humanoid)player).m_currentAttack.Stop();
			((Humanoid)player).m_previousAttack = ((Humanoid)player).m_currentAttack;
			((Humanoid)player).m_currentAttack = null;
		}
		_launchAttack = attack2;
		if (!attack2.Start(player, ((Character)player).m_body, ((Character)player).m_zanim, ((Character)player).m_animEvent, ((Humanoid)player).m_visEquipment, weapon, ((Humanoid)player).m_previousAttack, ((Humanoid)player).m_timeSinceLastAttack, player.GetAttackDrawPercentage()))
		{
			_launchAttack = null;
			return;
		}
		_throwAttack = attack2;
		((Humanoid)player).m_currentAttack = attack2;
		((Humanoid)player).m_lastCombatTimer = 0f;
		if (flag)
		{
			CutToThrow(player, attack2);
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

	internal static void CutToThrow(Player player, Attack throwAttack)
	{
		Animator animator = ((Character)player).m_animator;
		if (!(animator == null) && animator.HasState(0, ThrowStateHash))
		{
			animator.CrossFadeInFixedTime(ThrowStateHash, 0.1f, 0);
			animator.ResetTrigger(throwAttack.m_attackAnimation);
			if (((Character)player).m_animEvent != null)
			{
				((Character)player).m_animEvent.m_pauseTimer = 0f;
			}
			animator.speed = 1f;
		}
	}

	internal static bool IsFromInterruptedSwing(Player player)
	{
		Animator animator = ((Character)player).m_animator;
		if (animator != null && animator.IsInTransition(0) && animator.GetCurrentAnimatorStateInfo(0).shortNameHash != ThrowStateHash)
		{
			return animator.GetNextAnimatorStateInfo(0).shortNameHash == ThrowStateHash;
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

	private static void Release(Attack attack)
	{
		Player player = attack.m_character as Player;
		ItemDrop.ItemData weapon = attack.m_weapon;
		if (!(player == null) && !(player != Player.m_localPlayer) && weapon != null && !player.IsStaggering() && player.HasActiveMagicEffect(MagicEffectType.OverwhelmingLaunch, out var effectValue))
		{
			bool flag = weapon == ((Humanoid)player).m_leftItem && weapon != ((Humanoid)player).m_rightItem;
			VisEquipment visEquipment = ((Humanoid)player).m_visEquipment;
			Transform transform;
			if (visEquipment == null)
			{
				transform = null;
			}
			else
			{
				transform = (flag ? visEquipment.m_leftHand : visEquipment.m_rightHand);
			}
			Vector3 a = ((transform != null) ? transform.position : player.GetCenterPoint());
			Vector3 vector = FindLandingPoint(player, MaxDistance);
			float projectileSpeed = ProjectileSpeed;
			float hangTime = HangTime;
			float num = Vector3.Distance(a, vector) / projectileSpeed;
			HitData.DamageTypes damage = weapon.GetDamage();
			damage.Modify(1f + effectValue / 100f);
			float time = Time.time;
			_inFlightWeapon = weapon;
			_inFlightUntil = time + num + hangTime + num;
			_pendingSlam = new PendingSlam
			{
				Time = time + num,
				Point = vector,
				Weapon = weapon,
				Damage = damage
			};
			EpicLoot.Log($"[OverwhelmingLaunch] Released {weapon.m_shared.m_name}: lands at {vector} in {num:0.00}s, " + $"slam damage {damage.EpicLootGetTotalDamage():0.#}.");
			LaunchedWeaponVisual.Broadcast(player, weapon, flag, vector, num, hangTime, num);
		}
	}

	private static Vector3 FindLandingPoint(Player player, float maxDistance)
	{
		Vector3 eyePoint = player.GetEyePoint();
		Vector3 lookDir = player.GetLookDir();
		int num = Physics.RaycastNonAlloc(eyePoint, lookDir, RayHits, maxDistance, LandMask, QueryTriggerInteraction.Ignore);
		float num2 = float.MaxValue;
		Vector3 result = Vector3.zero;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = RayHits[i];
			if (!(raycastHit.distance >= num2) && !(Projectile.FindHitObject(raycastHit.collider) == player.gameObject))
			{
				num2 = raycastHit.distance;
				result = raycastHit.point;
			}
		}
		if (num2 < float.MaxValue)
		{
			return result;
		}
		Vector3 vector = eyePoint + lookDir * maxDistance;
		if (Physics.Raycast(vector + Vector3.up, Vector3.down, out var hitInfo, 500f, LandMask, QueryTriggerInteraction.Ignore))
		{
			return hitInfo.point;
		}
		if (ZoneSystem.instance != null)
		{
			vector.y = ZoneSystem.instance.GetGroundHeight(vector);
		}
		return vector;
	}

	private static int PlaySlamEffects(Player player, Vector3 center, out int itemEffectCount)
	{
		EffectList effectList = ObjectDB.instance?.GetItemPrefab("SledgeDemolisher")?.GetComponent<ItemDrop>()?.m_itemData.m_shared.m_triggerEffect;
		itemEffectCount = (effectList?.m_effectPrefabs?.Length).GetValueOrDefault();
		int num = 0;
		ZNetScene instance = ZNetScene.instance;
		string[] slamEffectPrefabs = SlamEffectPrefabs;
		foreach (string name in slamEffectPrefabs)
		{
			GameObject gameObject = ((instance != null) ? instance.GetPrefab(name) : null);
			if (gameObject != null)
			{
				UnityEngine.Object.Instantiate(gameObject, center, player.transform.rotation);
				num++;
			}
		}
		if (num == 0 && effectList != null)
		{
			num = effectList.Create(center, player.transform.rotation, null, 1f, -1, player.GetZDOID()).Length;
		}
		return num;
	}

	private static void DoSlam(Player player, PendingSlam slam)
	{
		ItemDrop.ItemData weapon = slam.Weapon;
		Vector3 point = slam.Point;
		Attack attack = weapon.m_shared.m_attack;
		Skills.SkillType skillType = weapon.m_shared.m_skillType;
		int num = PlaySlamEffects(player, point, out var itemEffectCount);
		float randomSkillFactor = player.GetRandomSkillFactor(skillType);
		float staggerMultiplier = StaggerMultiplier;
		int num2 = 0;
		int num3 = 0;
		bool flag = false;
		float num4 = 0f;
		SlamHitSet.Clear();
		int num5 = Physics.OverlapSphereNonAlloc(point, Radius, SlamHits, LandMask, QueryTriggerInteraction.UseGlobal);
		HitSource.Scope scope = HitSource.Enter(null, player, weapon);
		try
		{
			for (int i = 0; i < num5; i++)
			{
				Collider collider = SlamHits[i];
				if (collider == null || collider.gameObject == player.gameObject)
				{
					continue;
				}
				GameObject gameObject = Projectile.FindHitObject(collider);
				if (gameObject == null || gameObject == player.gameObject || !SlamHitSet.Add(gameObject))
				{
					continue;
				}
				Vector3 vector = ((collider is MeshCollider) ? collider.ClosestPointOnBounds(point) : collider.ClosestPoint(point));
				num2++;
				IDestructible component = gameObject.GetComponent<IDestructible>();
				if (component == null)
				{
					continue;
				}
				Vector3 dir = vector - point;
				dir.y = 0f;
				if (dir.sqrMagnitude < 0.0001f)
				{
					dir = vector - player.transform.position;
					dir.y = 0f;
				}
				dir.Normalize();
				ItemDrop.ItemData.SharedData shared = weapon.m_shared;
				HitData hitData = new HitData
				{
					m_toolTier = (short)shared.m_toolTier,
					m_statusEffectHash = ((shared.m_attackStatusEffect != null && (shared.m_attackStatusEffectChance == 1f || UnityEngine.Random.Range(0f, 1f) < shared.m_attackStatusEffectChance)) ? shared.m_attackStatusEffect.NameHash() : 0),
					m_skillLevel = player.GetSkillLevel(skillType),
					m_itemLevel = (short)weapon.m_quality,
					m_itemWorldLevel = (byte)weapon.m_worldLevel,
					m_pushForce = shared.m_attackForce * randomSkillFactor,
					m_backstabBonus = shared.m_backstabBonus,
					m_staggerMultiplier = staggerMultiplier,
					m_dodgeable = shared.m_dodgeable,
					m_blockable = shared.m_blockable,
					m_skill = skillType,
					m_skillRaiseAmount = attack.m_raiseSkillAmount,
					m_damage = slam.Damage,
					m_point = vector,
					m_dir = dir,
					m_hitCollider = collider,
					m_hitType = HitData.HitType.PlayerHit,
					m_healthReturn = attack.m_attackHealthReturnHit,
					m_eitrAdd = attack.m_attackEitrAdd,
					m_variant = shared.m_hitVariant
				};
				hitData.m_damage.Modify(randomSkillFactor);
				hitData.SetAttacker(player);
				player.GetSEMan().ModifyAttack(skillType, ref hitData);
				bool flag2 = false;
				if (component is Character character)
				{
					flag2 = BaseAI.IsEnemy(player, character) || (character.GetBaseAI() != null && character.GetBaseAI().IsAggravatable());
					if (!player.IsPVPEnabled() && !flag2)
					{
						continue;
					}
					if (flag2 && character.m_enemyAdrenalineMultiplier > num4)
					{
						num4 = character.m_enemyAdrenalineMultiplier;
					}
					if (hitData.m_dodgeable && character.IsDodgeInvincible())
					{
						(character as Player)?.HitWhileDodging();
						continue;
					}
				}
				if ((attack.m_attackHealthReturnHit > 0f) & flag2)
				{
					player.Heal(attack.m_attackHealthReturnHit);
				}
				if (attack.m_attackEitrAdd > 0f)
				{
					player.AddEitr(attack.m_attackEitrAdd);
				}
				component.Damage(hitData);
				num3++;
				if ((component.GetDestructibleType() & attack.m_skillHitType) != 0)
				{
					flag = true;
				}
			}
		}
		finally
		{
			HitSource.Exit(scope);
		}
		EpicLoot.Log($"[OverwhelmingLaunch] Slam at {point}: {num5} colliders, {num3} damaged, " + $"{num} effects spawned (the Demolisher item lists {itemEffectCount}).");
		if (num2 != 0)
		{
			weapon.m_shared.m_hitEffect.Create(point, Quaternion.identity, null, 1f, -1, player.GetZDOID());
			if (weapon.m_shared.m_useDurability)
			{
				weapon.m_durability -= weapon.m_shared.m_useDurabilityDrain * Game.m_durabilityRate;
			}
			player.AddNoise(attack.m_attackHitNoise);
			if (num4 > 0f)
			{
				player.AddAdrenaline(attack.m_attackAdrenaline * num4);
			}
			if (flag)
			{
				player.RaiseSkill(skillType, attack.m_raiseSkillAmount);
			}
		}
	}
}
