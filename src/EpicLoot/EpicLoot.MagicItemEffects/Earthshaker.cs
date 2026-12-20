using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using EpicLoot.Config;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace EpicLoot.MagicItemEffects;

public static class Earthshaker
{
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

	[HarmonyPatch(typeof(Character), "UpdateMotion")]
	private static class Character_UpdateMotion_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Character __instance)
		{
			if (IsDiving(__instance))
			{
				__instance.m_moveDir = Vector3.zero;
			}
		}

		[HarmonyPostfix]
		private static void Postfix(Character __instance, float dt)
		{
			if (IsDiving(__instance))
			{
				OnDiveStep((Player)__instance, dt);
			}
		}
	}

	[HarmonyPatch(typeof(Character), "UpdateGroundContact")]
	private static class Character_UpdateGroundContact_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Character __instance)
		{
			if ((_diving || Time.time < _fallDamageGuardUntil) && (object)__instance == _owner && __instance == Player.m_localPlayer)
			{
				OnGroundContact((Player)__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Character), "UpdateGroundTilt")]
	private static class Character_UpdateGroundTilt_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Character __instance, float dt)
		{
			if (IsDiving(__instance) && !(__instance.m_visual == null))
			{
				Transform transform = __instance.m_visual.transform;
				transform.localRotation = Quaternion.RotateTowards(transform.localRotation, StoopRotation(), 360f * dt);
				Quaternion localRotation = transform.localRotation;
				if (!localRotation.Equals(__instance.m_tiltRotCached))
				{
					__instance.m_nview.GetZDO()?.Set(ZDOVars.s_tiltrot, localRotation);
					__instance.m_tiltRotCached = localRotation;
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "SetControls")]
	private static class Player_SetControls_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Player __instance, ref Vector3 movedir, ref bool attack, ref bool attackHold, ref bool secondaryAttack, ref bool secondaryAttackHold, ref bool block, ref bool blockHold, ref bool jump, ref bool crouch, ref bool autoRun, ref bool dodge)
		{
			if (IsDiving(__instance))
			{
				movedir = Vector3.zero;
				attack = (attackHold = (secondaryAttack = (secondaryAttackHold = false)));
				block = (blockHold = (jump = (crouch = (autoRun = (dodge = false)))));
			}
		}
	}

	[HarmonyPatch(typeof(Attack), "Start")]
	private static class Attack_Start_Patch
	{
		[HarmonyPrefix]
		private static bool Prefix(Humanoid character, ref bool __result)
		{
			if (!IsDiving(character))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			((Character)__instance).m_nview?.Register("el-esk", (long sender, Vector3 point, float multiplier, float radius) =>
			{
				OnFxRpc(point, multiplier, radius);
			});
			if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
			{
				__instance.gameObject.AddComponent<FreyjaWings>();
			}
		}
	}

	[HarmonyPatch(typeof(KeyHints), "UpdateHints")]
	private static class KeyHints_UpdateHints_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(KeyHints __instance)
		{
			DiveHint.Refresh(__instance);
		}
	}

	public const float DefaultRadius = 5f;

	public const float DefaultMinHeight = 3f;

	public const float DefaultLowDivePenalty = 50f;

	public const float DefaultStaminaCost = 25f;

	public const float DefaultDiveSpeed = 30f;

	public const float DefaultMinDiveAngle = 45f;

	public const float DefaultStaggerMultiplier = 2f;

	public const float DefaultPushForce = 80f;

	public const float DefaultWeightThreshold = 300f;

	public const float DefaultWeightPerPercent = 10f;

	public const float DefaultMaxWeightBonus = 300f;

	public const float DefaultFallThreshold = 5f;

	public const float DefaultFallBonusPerMetre = 2f;

	public const float DefaultMaxFallBonus = 0f;

	public const float DefaultFallPerRadiusMetre = 15f;

	public const float DefaultMaxRadius = 0f;

	public const float DefaultSteerRate = 60f;

	private const string RadiusKey = "Radius";

	private const string FallPerRadiusMetreKey = "FallPerRadiusMetre";

	private const string MaxRadiusKey = "MaxRadius";

	private const string MinHeightKey = "MinHeight";

	private const string LowDivePenaltyKey = "LowDivePenalty";

	private const string StaminaCostKey = "StaminaCost";

	private const string DiveSpeedKey = "DiveSpeed";

	private const string MinDiveAngleKey = "MinDiveAngle";

	private const string SteerRateKey = "SteerRate";

	private const string StaggerMultiplierKey = "StaggerMultiplier";

	private const string PushForceKey = "PushForce";

	private const string WeightThresholdKey = "WeightThreshold";

	private const string WeightPerPercentKey = "WeightPerPercent";

	private const string MaxWeightBonusKey = "MaxWeightBonus";

	private const string FallThresholdKey = "FallThreshold";

	private const string FallBonusPerMetreKey = "FallBonusPerMetre";

	private const string MaxFallBonusKey = "MaxFallBonus";

	private const float LandingNormalY = 0.35f;

	private const float StuckTime = 0.5f;

	private const float StuckDistance = 1f;

	private const float MaxDiveTime = 20f;

	private const float PositionJumpLimit = 2f;

	private const float WaterExitSpeed = 5f;

	private const float LandingAltitudeMargin = 0.9f;

	private const float ContactAltitudeMargin = 0.5f;

	private const float FallDamageGuardTime = 1f;

	private const float SlamCenterHeight = 0.6f;

	private const float MaxStoopAngle = 60f;

	private const float StoopTurnSpeed = 360f;

	internal static readonly int WingsZdoHash = "el-ffw".GetStableHashCode();

	internal static readonly int DivingZdoHash = "el-ffd".GetStableHashCode();

	private const string FxRpc = "el-esk";

	private const string DiveFxPrefab = "sfx_fallenvalkyrie_screech";

	internal const string WingFlapFxPrefab = "sfx_fallenvalkyrie_wingflap";

	private static readonly string[] SlamFxPrefabs = new string[2] { "fx_goblinbrute_groundslam", "vfx_troll_groundslam" };

	private const string FeatherFxPrefab = "fx_raven_despawn";

	private const float LocalFxLifetime = 10f;

	private static readonly SetAbilityKeyHint DiveHint = new SetAbilityKeyHint("EL_Earthshaker", "$mod_epicloot_earthshaker_hint", () => CanShowHint(Player.m_localPlayer), () => ELConfig.EarthshakerKey, () => ELConfig.EarthshakerGamepadButton);

	private static Player _owner;

	private static bool _hasSet;

	private static bool _wingsPublished;

	private static bool _divePublished;

	private static bool _diving;

	private static bool _landPending;

	private static Vector3 _diveDir;

	private static float _diveSpeed;

	private static float _diveValue;

	private static bool _lowDive;

	private static float _peakY;

	private static float _diveStartTime;

	private static Vector3 _progressPosition;

	private static float _lastProgressTime;

	private static Vector3 _expectedPosition;

	private static bool _hasExpected;

	private static CollisionDetectionMode _savedCollisionMode;

	private static float _fallDamageGuardUntil;

	private static readonly HashSet<string> MissingFxLogged = new HashSet<string>();

	private static readonly RaycastHit[] CastHits = new RaycastHit[64];

	private static readonly Collider[] SlamHits = new Collider[256];

	private static readonly HashSet<GameObject> SlamHitSet = new HashSet<GameObject>();

	private static int _groundMask;

	private static int _castMask;

	private static int _slamMask;

	private static float Radius => Get("Radius", 5f, 1f, 20f);

	private static float FallPerRadiusMetre => Get("FallPerRadiusMetre", 15f, 1f, 1000f);

	private static float MaxRadius => Get("MaxRadius", 0f, 0f, 200f);

	private static float MinHeight => Get("MinHeight", 3f, 0f, 50f);

	private static float LowDivePenalty => Get("LowDivePenalty", 50f, 0f, 100f);

	private static float StaminaCost => Get("StaminaCost", 25f, 0f, 200f);

	private static float DiveSpeed => Get("DiveSpeed", 30f, 10f, 80f);

	private static float MinDiveAngle => Get("MinDiveAngle", 45f, 0f, 90f);

	private static float SteerRate => Get("SteerRate", 60f, 0f, 360f);

	private static float StaggerMultiplier => Get("StaggerMultiplier", 2f, 0f, 10f);

	private static float PushForce => Get("PushForce", 80f, 0f, 500f);

	private static float WeightThreshold => Get("WeightThreshold", 300f, 0f, 10000f);

	private static float WeightPerPercent => Get("WeightPerPercent", 10f, 0.1f, 1000f);

	private static float MaxWeightBonus => Get("MaxWeightBonus", 300f, 0f, 10000f);

	private static float FallThreshold => Get("FallThreshold", 5f, 0f, 1000f);

	private static float FallBonusPerMetre => Get("FallBonusPerMetre", 2f, 0f, 100f);

	private static float MaxFallBonus => Get("MaxFallBonus", 0f, 0f, 100000f);

	private static int GroundMask
	{
		get
		{
			if (_groundMask == 0)
			{
				return _groundMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "blocker", "vehicle");
			}
			return _groundMask;
		}
	}

	private static int CastMask
	{
		get
		{
			if (_castMask == 0)
			{
				return _castMask = GroundMask | LayerMask.GetMask("character", "character_net", "character_noenv");
			}
			return _castMask;
		}
	}

	private static int SlamMask
	{
		get
		{
			if (_slamMask == 0)
			{
				return _slamMask = LayerMask.GetMask("character", "character_net", "character_ghost", "hitbox", "character_noenv");
			}
			return _slamMask;
		}
	}

	internal static bool LocalPlayerHasSet
	{
		get
		{
			if (_hasSet && _owner != null)
			{
				return _owner == Player.m_localPlayer;
			}
			return false;
		}
	}

	private static float Get(string key, float fallback, float min, float max)
	{
		return EffectConfig.GetClamped(MagicEffectType.Earthshaker, key, fallback, min, max);
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.Earthshaker, (float value) => new object[11]
		{
			value, Radius, MinHeight, StaminaCost, WeightPerPercent, WeightThreshold, MaxWeightBonus, FallBonusPerMetre, FallThreshold, FallPerRadiusMetre,
			LowDivePenalty
		});
	}

	public static bool IsDiving(Character character)
	{
		if (_diving && character != null)
		{
			return (object)character == _owner;
		}
		return false;
	}

	private static void SyncOwner(Player player)
	{
		if (!(_owner == player))
		{
			_owner = player;
			_hasSet = false;
			_wingsPublished = false;
			_divePublished = false;
			_diving = false;
			_landPending = false;
			_hasExpected = false;
			_fallDamageGuardUntil = 0f;
		}
	}

	private static bool IsAirborne(Player player)
	{
		if (!player.IsDead() && !player.IsOnGround() && !player.IsSwimming())
		{
			return !player.IsAttached();
		}
		return false;
	}

	private static bool CanShowHint(Player player)
	{
		if (player != null && player == _owner && _hasSet && !_diving)
		{
			return IsAirborne(player);
		}
		return false;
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
		_hasSet = player.HasActiveMagicEffect(MagicEffectType.Earthshaker, out var _);
		PublishWings(player);
		KeyCode key = Bound(ELConfig.EarthshakerKey);
		KeyCode keyCode = Bound(ELConfig.EarthshakerGamepadButton);
		bool flag = KeyDown(key);
		bool flag2 = SetAbilityKeys.GamepadButtonDown(player, keyCode);
		if ((flag || flag2) && _hasSet && ((Character)player).TakeInput() && !Hud.InRadial() && IsAirborne(player))
		{
			if (flag)
			{
				OverwhelmingLaunch.ConsumeKey(key, refresh: true);
			}
			if (flag2)
			{
				OverwhelmingLaunch.ConsumeKey(keyCode, refresh: true);
			}
			TryStartDive(player);
		}
	}

	private static void OnLocalPlayerFixedUpdate(Player player)
	{
		KeyCode key = Bound(ELConfig.EarthshakerKey);
		KeyCode keyCode = Bound(ELConfig.EarthshakerGamepadButton);
		bool flag = KeyHeld(key);
		bool flag2 = SetAbilityKeys.GamepadButtonHeld(player, keyCode);
		if ((flag || flag2) && ((Character)player).TakeInput() && (_diving || (_hasSet && IsAirborne(player))))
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

	private static void TryStartDive(Player player)
	{
		if (_diving || player.IsDebugFlying() || player.IsTeleporting() || player.InCutscene() || ((Character)player).InLiquidSwimDepth() || player.IsStaggering() || player.IsKnockedBack() || player.InAttack() || player.GetAttackDrawPercentage() > 0f || player.InPlaceMode() || player.m_grappling > 0f || ((Character)player).m_body == null || !player.HasActiveMagicEffect(MagicEffectType.Earthshaker, out var effectValue))
		{
			return;
		}
		float staminaCost = StaminaCost;
		if (staminaCost > 0f)
		{
			if (!player.HaveStamina(staminaCost))
			{
				Hud.instance?.StaminaBarEmptyFlash();
				return;
			}
			player.UseStamina(staminaCost);
		}
		StartDive(player, effectValue, !HasClearance(player, MinHeight));
	}

	private static bool HasClearance(Player player, float height)
	{
		if (height <= 0f)
		{
			return true;
		}
		Vector3 position = player.transform.position;
		float num = ((((Character)player).m_collider != null) ? (((Character)player).m_collider.radius * 0.9f) : 0.3f);
		if (Physics.SphereCast(position + Vector3.up * (num + 0.05f), num, Vector3.down, out var _, height + 0.05f, GroundMask, QueryTriggerInteraction.Ignore))
		{
			return false;
		}
		return position.y - Floating.GetLiquidLevel(position) >= height;
	}

	private static Vector3 DiveDirection(Vector3 look, Vector3 fallbackForward, float minAngle)
	{
		Vector3 vector = new Vector3(look.x, 0f, look.z);
		if (vector.sqrMagnitude < 0.0001f)
		{
			vector = new Vector3(fallbackForward.x, 0f, fallbackForward.z);
		}
		if (vector.sqrMagnitude < 0.0001f)
		{
			vector = Vector3.forward;
		}
		vector.Normalize();
		float f = Mathf.Clamp(Mathf.Max(Mathf.Asin(Mathf.Clamp(0f - look.normalized.y, -1f, 1f)) * 57.29578f, minAngle), 0f, 90f) * (UnityEngine.Mathf.PI / 180f);
		return (vector * Mathf.Cos(f) + Vector3.down * Mathf.Sin(f)).normalized;
	}

	private static Vector3 SlideAlong(Vector3 dir, Vector3 normal, float minAngle)
	{
		Vector3 vector = Vector3.ProjectOnPlane(dir, normal);
		if (vector.sqrMagnitude < 0.01f)
		{
			return Vector3.down;
		}
		vector.Normalize();
		return DiveDirection(vector, vector, minAngle);
	}

	private static void StartDive(Player player, float value, bool low)
	{
		Rigidbody body = ((Character)player).m_body;
		_diveDir = DiveDirection(player.GetLookDir(), player.transform.forward, MinDiveAngle);
		_diveSpeed = DiveSpeed;
		_diveValue = value;
		_lowDive = low;
		_peakY = Mathf.Max(((Character)player).m_maxAirAltitude, body.position.y);
		_diving = true;
		_landPending = false;
		_diveStartTime = Time.time;
		_progressPosition = body.position;
		_lastProgressTime = Time.time;
		_hasExpected = false;
		_savedCollisionMode = body.collisionDetectionMode;
		body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
		player.m_autoRun = false;
		FaceHeading(player);
		SpawnNetworkedFx("sfx_fallenvalkyrie_screech", body.position, player.transform.rotation);
		PublishDive(player, diving: true);
		EpicLoot.Log($"[Earthshaker] Dive from {body.position.y - _peakY:+0.#;-0.#;0} m below the peak, " + string.Format("heading {0}, base damage {1:0.#}{2}.", _diveDir, value, low ? ", too low for full damage" : ""));
	}

	private static void FaceHeading(Player player)
	{
		Vector3 vector = new Vector3(_diveDir.x, 0f, _diveDir.z);
		if (vector.sqrMagnitude > 0.001f)
		{
			((Character)player).m_body.rotation = Quaternion.LookRotation(vector.normalized);
		}
	}

	private static void OnDiveStep(Player player, float dt)
	{
		Rigidbody body = ((Character)player).m_body;
		if (body == null || player.IsDead() || player.IsDebugFlying() || player.InIntro() || player.IsTeleporting() || player.IsAttached() || player.InCutscene())
		{
			EndDive(player, landed: false);
			return;
		}
		if (((Character)player).InLiquidSwimDepth())
		{
			Vector3 linearVelocity = body.linearVelocity;
			linearVelocity.y = Mathf.Max(linearVelocity.y, -5f);
			body.linearVelocity = linearVelocity;
			EndDive(player, landed: false);
			return;
		}
		Vector3 position = body.position;
		if (_hasExpected && (position - _expectedPosition).sqrMagnitude > 4f)
		{
			EpicLoot.Log($"[Earthshaker] Dive ended: moved {Vector3.Distance(position, _expectedPosition):0.#} m off its path.");
			EndDive(player, landed: false);
			return;
		}
		if (_landPending)
		{
			body.linearVelocity = Vector3.zero;
			EndDive(player, landed: true);
			return;
		}
		float time = Time.time;
		if ((position - _progressPosition).sqrMagnitude > 1f)
		{
			_progressPosition = position;
			_lastProgressTime = time;
		}
		if (time - _lastProgressTime > 0.5f || time - _diveStartTime > 20f)
		{
			EpicLoot.Log("[Earthshaker] Dive ended: stuck.");
			EndDive(player, landed: false);
			return;
		}
		_peakY = Mathf.Max(_peakY, position.y);
		float steerRate = SteerRate;
		if (steerRate > 0f)
		{
			Vector3 target = DiveDirection(player.GetLookDir(), _diveDir, MinDiveAngle);
			_diveDir = Vector3.RotateTowards(_diveDir, target, steerRate * (UnityEngine.Mathf.PI / 180f) * dt, 0f).normalized;
		}
		if (CastAhead(player, _diveDir, _diveSpeed * dt + 0.1f, out var nearest, out var landing))
		{
			if (landing)
			{
				float num = Mathf.Max(0f, nearest.distance - 0.02f);
				Vector3 vector = position + _diveDir * num;
				body.linearVelocity = ((dt > 0f) ? (_diveDir * (num / dt)) : Vector3.zero);
				_expectedPosition = vector;
				_hasExpected = true;
				_landPending = true;
				Land(player, vector, nearest.point);
				return;
			}
			_diveDir = SlideAlong(_diveDir, nearest.normal, MinDiveAngle);
		}
		body.linearVelocity = _diveDir * _diveSpeed;
		FaceHeading(player);
		_expectedPosition = position + body.linearVelocity * dt;
		_hasExpected = true;
	}

	private static bool CastAhead(Player player, Vector3 dir, float distance, out RaycastHit nearest, out bool landing)
	{
		nearest = default;
		landing = false;
		CapsuleCollider collider = ((Character)player).m_collider;
		if (collider == null)
		{
			return false;
		}
		Transform transform = collider.transform;
		Vector3 vector = transform.TransformPoint(collider.center);
		Vector3 up = transform.up;
		float radius = collider.radius * 0.95f;
		float num = Mathf.Max(0f, collider.height * 0.5f - collider.radius);
		int num2 = Physics.CapsuleCastNonAlloc(vector + up * num, vector - up * num, radius, dir, CastHits, distance, CastMask, QueryTriggerInteraction.Ignore);
		bool flag = false;
		float num3 = float.MaxValue;
		for (int i = 0; i < num2; i++)
		{
			RaycastHit raycastHit = CastHits[i];
			if (!(raycastHit.collider == null) && !(raycastHit.collider.attachedRigidbody == ((Character)player).m_body) && (!(raycastHit.distance <= 0f) || !(raycastHit.point == Vector3.zero)) && !(raycastHit.distance >= num3))
			{
				num3 = raycastHit.distance;
				nearest = raycastHit;
				flag = true;
			}
		}
		if (!flag)
		{
			return false;
		}
		landing = nearest.normal.y >= 0.35f || nearest.collider.GetComponentInParent<Character>() != null;
		return true;
	}

	private static float WeightBonus(float weight)
	{
		return Mathf.Clamp((weight - WeightThreshold) / WeightPerPercent, 0f, MaxWeightBonus);
	}

	private static float FallBonus(float fall)
	{
		float num = Mathf.Max(0f, fall - FallThreshold) * FallBonusPerMetre;
		float maxFallBonus = MaxFallBonus;
		if (!(maxFallBonus > 0f))
		{
			return num;
		}
		return Mathf.Min(num, maxFallBonus);
	}

	private static float SlamRadius(float fall)
	{
		float radius = Radius;
		float num = radius + fall / FallPerRadiusMetre;
		float maxRadius = MaxRadius;
		if (!(maxRadius > 0f))
		{
			return num;
		}
		return Mathf.Min(num, Mathf.Max(maxRadius, radius));
	}

	private static void Land(Player player, Vector3 arrival, Vector3 groundPoint)
	{
		float num = Mathf.Max(0f, _peakY - arrival.y);
		float num2 = player.GetInventory()?.GetTotalWeight() ?? 0f;
		float num3 = WeightBonus(num2);
		float num4 = FallBonus(num);
		float num5 = 1f + (num3 + num4) / 100f;
		float num6 = _diveValue * num5;
		float num7 = SlamRadius(num);
		if (_lowDive)
		{
			num6 *= 1f - LowDivePenalty / 100f;
		}
		((Character)player).m_maxAirAltitude = arrival.y + 0.9f;
		_fallDamageGuardUntil = Time.time + 1f;
		EpicLoot.Log($"[Earthshaker] Landed: fell {num:0.#} m (+{num4:0.#}%), carrying {num2:0.#} " + string.Format("(+{0:0.#}%), x{1:0.##}{2} -> ", num3, num5, _lowDive ? $", -{LowDivePenalty:0.#}% for a low dive" : "") + $"{num6:0.#} damage in {num7:0.#} m.");
		DoSlam(player, arrival + Vector3.up * 0.6f, groundPoint, num6, num5, num7);
	}

	private static void EndDive(Player player, bool landed)
	{
		if (!_diving)
		{
			return;
		}
		_diving = false;
		_landPending = false;
		_hasExpected = false;
		Rigidbody body = ((Character)player).m_body;
		if (body != null)
		{
			body.collisionDetectionMode = _savedCollisionMode;
			if (landed)
			{
				body.linearVelocity = Vector3.zero;
			}
		}
		if (landed)
		{
			player.m_queuedDodgeTimer = 0f;
		}
		else
		{
			((Character)player).m_maxAirAltitude = player.transform.position.y;
		}
		PublishDive(player, diving: false);
	}

	private static void OnGroundContact(Player player)
	{
		if (!((Character)player).m_groundContact)
		{
			return;
		}
		float y = player.transform.position.y;
		if (_diving && !_landPending)
		{
			if (((Character)player).m_groundContactNormal.y < 0.35f)
			{
				((Character)player).m_maxAirAltitude = Mathf.Min(((Character)player).m_maxAirAltitude, y + 0.5f);
				return;
			}
			Land(player, ((Character)player).m_body.position, ((Character)player).m_groundContactPoint);
			EndDive(player, landed: true);
		}
		if (_diving || Time.time < _fallDamageGuardUntil)
		{
			((Character)player).m_maxAirAltitude = Mathf.Min(((Character)player).m_maxAirAltitude, y + 0.9f);
			if (!_diving)
			{
				_fallDamageGuardUntil = 0f;
			}
		}
	}

	private static void DoSlam(Player player, Vector3 center, Vector3 groundPoint, float damage, float multiplier, float radius)
	{
		PlaySlamFx(player, groundPoint, multiplier, radius);
		float staggerMultiplier = StaggerMultiplier;
		float pushForce = PushForce;
		float num = damage * 0.5f;
		int num2 = 0;
		SlamHitSet.Clear();
		int num3 = Physics.OverlapSphereNonAlloc(center, radius, SlamHits, SlamMask, QueryTriggerInteraction.UseGlobal);
		for (int i = 0; i < num3; i++)
		{
			Collider collider = SlamHits[i];
			if (collider == null)
			{
				continue;
			}
			GameObject gameObject = Projectile.FindHitObject(collider);
			if (gameObject == null || gameObject == player.gameObject || !SlamHitSet.Add(gameObject))
			{
				continue;
			}
			Character component = gameObject.GetComponent<Character>();
			if (component == null || component.IsDead())
			{
				continue;
			}
			bool flag = BaseAI.IsEnemy(player, component) || (component.GetBaseAI() != null && component.GetBaseAI().IsAggravatable());
			if (!player.IsPVPEnabled() && !flag)
			{
				continue;
			}
			if (component.IsDodgeInvincible())
			{
				(component as Player)?.HitWhileDodging();
				continue;
			}
			Vector3 vector = ((collider is MeshCollider) ? collider.ClosestPointOnBounds(center) : collider.ClosestPoint(center));
			Vector3 dir = vector - center;
			dir.y = 0f;
			if (dir.sqrMagnitude < 0.0001f)
			{
				dir = component.transform.position - player.transform.position;
				dir.y = 0f;
			}
			if (dir.sqrMagnitude < 0.0001f)
			{
				dir = player.transform.forward;
			}
			dir.Normalize();
			HitData hitData = new HitData
			{
				m_point = vector,
				m_dir = dir,
				m_hitCollider = collider,
				m_pushForce = pushForce,
				m_staggerMultiplier = staggerMultiplier,
				m_dodgeable = true,
				m_blockable = true,
				m_hitType = HitData.HitType.PlayerHit,
				m_skill = Skills.SkillType.None
			};
			hitData.m_damage.m_blunt = num;
			hitData.m_damage.m_pierce = num;
			hitData.SetAttacker(player);
			HitSource.DealBonusDamage(component, hitData);
			num2++;
		}
		SlamHitSet.Clear();
		EpicLoot.Log($"[Earthshaker] Slam at {center}: {num3} colliders, {num2} damaged for {damage:0.#} " + $"in {radius:0.#} m.");
	}

	private static void PlaySlamFx(Player player, Vector3 point, float multiplier, float radius)
	{
		ZNetView nview = ((Character)player).m_nview;
		if (nview != null && nview.IsValid())
		{
			nview.InvokeRPC(ZNetView.Everybody, "el-esk", point, multiplier, radius);
		}
	}

	internal static void SpawnNetworkedFx(string name, Vector3 position, Quaternion rotation)
	{
		GameObject gameObject = FindFxPrefab(name, logMissing: true);
		if (gameObject != null)
		{
			UnityEngine.Object.Instantiate(gameObject, position, rotation);
		}
	}

	private static GameObject FindFxPrefab(string name, bool logMissing)
	{
		GameObject obj = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(name) : null);
		if (((obj == null) & logMissing) && MissingFxLogged.Add(name))
		{
			EpicLoot.LogWarning("[Earthshaker] could not find the '" + name + "' prefab; playing without it.");
		}
		return obj;
	}

	private static void SpawnLocalFx(GameObject prefab, Vector3 position, float scale)
	{
		LocalFx.Spawn(prefab, position, Quaternion.identity, scale);
	}

	internal static void WarmupAtLoad(bool drawn)
	{
		if (!drawn)
		{
			return;
		}
		string[] slamFxPrefabs = SlamFxPrefabs;
		for (int i = 0; i < slamFxPrefabs.Length; i++)
		{
			GameObject gameObject = FindFxPrefab(slamFxPrefabs[i], logMissing: false);
			if (gameObject != null)
			{
				LocalFx.Prewarm(gameObject, scaled: false);
				LocalFx.Prewarm(gameObject, scaled: true);
				break;
			}
		}
		GameObject prefab = FindFxPrefab("fx_raven_despawn", logMissing: false);
		LocalFx.Prewarm(prefab, scaled: false);
		LocalFx.Prewarm(prefab, scaled: true);
		FreyjaWings.Prewarm();
	}

	private static void OnFxRpc(Vector3 point, float multiplier, float radius)
	{
		if (ZNet.instance != null && ZNet.instance.IsDedicated())
		{
			return;
		}
		float scale = Mathf.Max(0.2f, radius / 5f);
		string[] slamFxPrefabs = SlamFxPrefabs;
		for (int i = 0; i < slamFxPrefabs.Length; i++)
		{
			GameObject gameObject = FindFxPrefab(slamFxPrefabs[i], logMissing: false);
			if (gameObject != null)
			{
				SpawnLocalFx(gameObject, point, scale);
				break;
			}
		}
		GameObject gameObject2 = FindFxPrefab("fx_raven_despawn", logMissing: true);
		if (gameObject2 != null)
		{
			SpawnLocalFx(gameObject2, point, scale);
		}
		if (GameCamera.instance != null)
		{
			GameCamera.instance.AddShake(point, 20f + radius * 2f, Mathf.Clamp(0.75f + 0.25f * multiplier, 1f, 3f), continous: false);
		}
	}

	private static void PublishWings(Player player)
	{
		if (_hasSet != _wingsPublished)
		{
			_wingsPublished = _hasSet;
			((Character)player).m_nview?.GetZDO()?.Set(WingsZdoHash, _hasSet);
		}
	}

	private static void PublishDive(Player player, bool diving)
	{
		if (diving != _divePublished)
		{
			_divePublished = diving;
			((Character)player).m_nview?.GetZDO()?.Set(DivingZdoHash, diving);
		}
	}

	private static Quaternion StoopRotation()
	{
		return Quaternion.Euler(Mathf.Clamp(Mathf.Asin(Mathf.Clamp(0f - _diveDir.y, -1f, 1f)) * 57.29578f, 0f, 60f), 0f, 0f);
	}
}
