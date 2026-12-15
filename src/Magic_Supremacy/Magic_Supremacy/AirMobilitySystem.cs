using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace Magic_Supremacy;

public static class AirMobilitySystem
{
	private static class DevLog
	{
		public const bool Enabled = false;
		public const bool Core = true;
		public const bool Movement = true;
		public const bool Resource = true;
		public const bool Verbose = false;
	}

	private static readonly Dictionary<string, float> LogThrottle = new Dictionary<string, float>();
	public static readonly List<AirMobilityDef> Defs = new List<AirMobilityDef>
	{
		new AirMobilityDef
		{
			DefName = "Windcaller",
			RequiredSEName = "SE_WindcallerArmor_DO",
			Mode = AirMobilityMode.VerticalBoost,
			DirectionMode = AirMobilityDirectionMode.LookDirection,
			StaminaCost = 15f,
			EitrCost = 0f,
			AdrenalineCost = 0f,
			JumpFxPrefabName = "fx_windcaller_jump_start_DO",
			AttachedFxPrefabName = "",
			RequireJumpRelease = true,
			MinAirborneTimeBeforeRelease = 0.05f,
			MinAirborneTimeBeforeSecondJump = 0.05f,
			AllowStandingStillActivation = true,
			MinimumHorizontalSpeedForActivation = 0f,
			MinimumMoveInputMagnitudeForActivation = 0f,
			ResetNegativeVerticalVelocity = true,
			ZeroVerticalVelocityBeforeJump = false,
			PreserveCurrentHorizontalVelocity = true,
			OverrideVerticalVelocity = true,
			VerticalVelocity = 14f,
			ForwardVelocity = 2.5f
		},
		new AirMobilityDef
		{
			DefName = "Stormcaller",
			RequiredSEName = "SE_StormcallerArmor_DO",
			Mode = AirMobilityMode.ForwardDashAir,
			DirectionMode = AirMobilityDirectionMode.CharacterForward,
			StaminaCost = 0f,
			EitrCost = 20f,
			AdrenalineCost = 0f,
			JumpFxPrefabName = "",
			AttachedFxPrefabName = "fx_stormcaller_jump_horizontal_attach_DO",
			RequireJumpRelease = true,
			MinAirborneTimeBeforeRelease = 0.05f,
			MinAirborneTimeBeforeSecondJump = 0.05f,
			AllowStandingStillActivation = false,
			MinimumHorizontalSpeedForActivation = 3.5f,
			MinimumMoveInputMagnitudeForActivation = 0.15f,
			ResetNegativeVerticalVelocity = true,
			ZeroVerticalVelocityBeforeJump = true,
			PreserveCurrentHorizontalVelocity = false,
			OverrideVerticalVelocity = false,
			VerticalVelocity = 0f,
			ForwardVelocity = 30f,
			DashDistance = 11f,
			DashLockDuration = 0.15f,
			DashFlattenVerticalVelocity = true,
			DashKeepConstantHeight = true,
			DashWallBuffer = 0.25f,
			DashMinimumUsableDistance = 1f
		}
	};
	private static readonly ConditionalWeakTable<Player, AirMobilityState> States = new ConditionalWeakTable<Player, AirMobilityState>();
	private static void Log(bool gate, string message)
	{
	}

	private static void LogThrottled(bool gate, string key, float intervalSeconds, string message)
	{
	}

	public static AirMobilityState GetState(Player player)
	{
		if (player == null)
		{
			LogThrottled(gate: false, "state.player_null", 2f, "GetState skipped => player is null");
			return null;
		}
		if (!States.TryGetValue(player, out var value))
		{
			value = new AirMobilityState
			{
				WasGrounded = player.IsOnGround()
			};
			States.Add(player, value);
			Log(gate: true, $"State created | player='{SafePlayerName(player)}' | WasGrounded={value.WasGrounded}");
		}
		return value;
	}

	private static Rigidbody GetBody(Player player)
	{
		if (player == null)
		{
			return null;
		}
		return Traverse.Create(player).Field("m_body").GetValue<Rigidbody>();
	}

	private static Vector3 GetMoveDir(Player player)
	{
		if (player == null)
		{
			return Vector3.zero;
		}
		return Traverse.Create(player).Field("m_moveDir").GetValue<Vector3>();
	}

	private static Transform GetEye(Player player)
	{
		if (player == null)
		{
			return null;
		}
		return Traverse.Create(player).Field("m_eye").GetValue<Transform>();
	}

	private static float GetHorizontalSpeed(Player player)
	{
		Rigidbody body = GetBody(player);
		if (body == null)
		{
			return 0f;
		}
		Vector3 linearVelocity = body.linearVelocity;
		linearVelocity.y = 0f;
		return linearVelocity.magnitude;
	}

	private static float GetMoveInputMagnitude(Player player)
	{
		Vector3 moveDir = GetMoveDir(player);
		moveDir.y = 0f;
		return moveDir.magnitude;
	}

	public static AirMobilityDef GetActiveDef(Player player)
	{
		if (player == null)
		{
			return null;
		}
		foreach (AirMobilityDef def in Defs)
		{
			if (def != null && !string.IsNullOrWhiteSpace(def.RequiredSEName) && HasRequiredSE(player, def.RequiredSEName))
			{
				return def;
			}
		}
		return null;
	}

	private static bool HasRequiredSE(Player player, string seName)
	{
		if (player == null || string.IsNullOrWhiteSpace(seName))
		{
			return false;
		}
		SEMan sEMan = player.GetSEMan();
		if (sEMan == null)
		{
			return false;
		}
		int stableHashCode = seName.GetStableHashCode();
		return sEMan.HaveStatusEffect(stableHashCode);
	}

	private static bool HaveResources(Player player, AirMobilityDef def)
	{
		bool flag = def.StaminaCost <= 0f || player.HaveStamina(def.StaminaCost);
		bool flag2 = def.EitrCost <= 0f || player.HaveEitr(def.EitrCost);
		bool flag3 = def.AdrenalineCost <= 0f || player.GetAdrenaline() >= def.AdrenalineCost;
		bool flag4 = flag & flag2 & flag3;
		Log(gate: true, "HaveResources | player='" + SafePlayerName(player) + "' | def='" + def.DefName + "' | " + $"staminaNeed={def.StaminaCost:0.##} ok={flag} current={player.GetStamina():0.##} | " + $"eitrNeed={def.EitrCost:0.##} ok={flag2} current={player.GetEitr():0.##} | " + $"adrenalineNeed={def.AdrenalineCost:0.##} ok={flag3} current={player.GetAdrenaline():0.##} | " + $"result={flag4}");
		return flag4;
	}

	private static void ConsumeResources(Player player, AirMobilityDef def)
	{
		if (def.StaminaCost > 0f)
		{
			player.UseStamina(def.StaminaCost);
		}
		if (def.EitrCost > 0f)
		{
			player.UseEitr(def.EitrCost);
		}
		if (def.AdrenalineCost > 0f)
		{
			player.AddAdrenaline(0f - def.AdrenalineCost);
		}
		Log(gate: true, "ConsumeResources | player='" + SafePlayerName(player) + "' | def='" + def.DefName + "' | " + $"stamina-={def.StaminaCost:0.##} | eitr-={def.EitrCost:0.##} | adrenaline-={def.AdrenalineCost:0.##}");
	}

	private static void FlashEmptyResources(Player player, AirMobilityDef def)
	{
		if (!(Hud.instance == null) && def.StaminaCost > 0f && !player.HaveStamina(def.StaminaCost))
		{
			Hud.instance.StaminaBarEmptyFlash();
		}
	}

	public static void UpdateGroundedState(Player player)
	{
		if (!(player == null) && IsLocalOwner(player))
		{
			AirMobilityState state = GetState(player);
			bool flag = player.IsOnGround();
			if (!flag)
			{
				state.AirborneTime += Time.fixedDeltaTime;
			}
			if (flag && !state.WasGrounded)
			{
				state.SecondJumpUsed = false;
				state.JumpReleasedAfterTakeoff = false;
				state.AirMobilityArmed = false;
				state.AirborneTime = 0f;
				ClearDashLock(state);
				Log(gate: true, "Landing reset | player='" + SafePlayerName(player) + "' | SecondJumpUsed=false | JumpReleasedAfterTakeoff=false | AirMobilityArmed=false | DashLock cleared");
			}
			if (!flag && state.WasGrounded)
			{
				state.SecondJumpUsed = false;
				state.JumpReleasedAfterTakeoff = false;
				state.AirMobilityArmed = true;
				state.AirborneTime = 0f;
				Log(gate: true, "Takeoff detected | player='" + SafePlayerName(player) + "' | airborne cycle started | AirMobilityArmed=true");
			}
			state.WasGrounded = flag;
		}
	}

	public static void UpdateJumpHoldState(Player player, bool jumpHeld)
	{
		if (!(player == null) && IsLocalOwner(player))
		{
			AirMobilityState state = GetState(player);
			AirMobilityDef activeDef = GetActiveDef(player);
			float num = 0.05f;
			if (activeDef != null)
			{
				num = Mathf.Max(0f, activeDef.MinAirborneTimeBeforeRelease);
			}
			if (!player.IsOnGround() && state.AirMobilityArmed && state.AirborneTime >= num && !jumpHeld && !state.JumpReleasedAfterTakeoff)
			{
				state.JumpReleasedAfterTakeoff = true;
				Log(gate: true, $"Jump release registered in air | player='{SafePlayerName(player)}' | airborneTime={state.AirborneTime:0.###}");
			}
			state.WasJumpHeldLastFrame = jumpHeld;
		}
	}

	public static void UpdateDashLock(Player player)
	{
		if (player == null || !IsLocalOwner(player))
		{
			return;
		}
		AirMobilityState state = GetState(player);
		if (state == null || state.DashLockUntil <= 0f)
		{
			return;
		}
		if (Time.time >= state.DashLockUntil)
		{
			ClearDashLock(state);
			Log(gate: true, "Dash lock expired | player='" + SafePlayerName(player) + "'");
			return;
		}
		if (player.IsOnGround() || player.IsDead() || player.IsTeleporting() || player.IsSwimming() || player.IsAttached())
		{
			ClearDashLock(state);
			Log(gate: true, $"Dash lock interrupted | player='{SafePlayerName(player)}' | onGround={player.IsOnGround()} dead={player.IsDead()} teleporting={player.IsTeleporting()} swimming={player.IsSwimming()} attached={player.IsAttached()}");
			return;
		}
		Rigidbody body = GetBody(player);
		if (!(body == null))
		{
			Vector3 linearVelocity = body.linearVelocity;
			linearVelocity.x = state.DashDirection.x * state.DashSpeed;
			linearVelocity.z = state.DashDirection.z * state.DashSpeed;
			if (state.DashFlattenVerticalVelocity)
			{
				linearVelocity.y = 0f;
			}
			body.linearVelocity = linearVelocity;
			if (state.DashKeepConstantHeight)
			{
				Vector3 position = player.transform.position;
				position.y = state.DashFlatY;
				player.transform.position = position;
			}
		}
	}

	private static void SetupDashLock(Player player, AirMobilityDef def, Vector3 direction, float actualDashDistance, Vector3 resultingVelocity)
	{
		if (player == null || def == null || def.DashLockDuration <= 0f)
		{
			return;
		}
		AirMobilityState state = GetState(player);
		if (state != null)
		{
			Vector3 dashDirection = direction;
			dashDirection.y = 0f;
			if (dashDirection.sqrMagnitude > 0.0001f)
			{
				dashDirection.Normalize();
			}
			float dashSpeed = ((!(actualDashDistance > 0f) || !(def.DashLockDuration > 0f)) ? new Vector3(resultingVelocity.x, 0f, resultingVelocity.z).magnitude : (actualDashDistance / def.DashLockDuration));
			state.DashLockUntil = Time.time + def.DashLockDuration;
			state.DashDirection = dashDirection;
			state.DashSpeed = dashSpeed;
			state.DashFlattenVerticalVelocity = def.DashFlattenVerticalVelocity;
			state.DashKeepConstantHeight = def.DashKeepConstantHeight;
			state.DashFlatY = player.transform.position.y;
			Log(gate: true, $"Dash lock setup | player='{SafePlayerName(player)}' | def='{def.DefName}' | duration={def.DashLockDuration:0.###} | safeDistance={actualDashDistance:0.##} | direction={state.DashDirection} | speed={state.DashSpeed:0.##} | flatY={state.DashFlatY:0.##} | flattenY={state.DashFlattenVerticalVelocity} | keepHeight={state.DashKeepConstantHeight}");
		}
	}

	private static void ClearDashLock(AirMobilityState state)
	{
		if (state != null)
		{
			state.DashLockUntil = 0f;
			state.DashDirection = Vector3.zero;
			state.DashSpeed = 0f;
			state.DashFlattenVerticalVelocity = false;
			state.DashKeepConstantHeight = false;
			state.DashFlatY = 0f;
		}
	}

	public static bool TryUseAirMobility(Player player, bool jumpPressedThisFrame)
	{
		if (player == null || !IsLocalOwner(player) || !jumpPressedThisFrame)
		{
			return false;
		}
		AirMobilityDef activeDef = GetActiveDef(player);
		if (activeDef == null)
		{
			return false;
		}
		AirMobilityState state = GetState(player);
		if (!CanUseAirMobility(player, activeDef, state, out var reason))
		{
			Log(gate: true, "Second jump denied | player='" + SafePlayerName(player) + "' | def='" + activeDef.DefName + "' | reason=" + reason);
			return false;
		}
		if (!HaveResources(player, activeDef))
		{
			FlashEmptyResources(player, activeDef);
			Log(gate: true, "Second jump denied | player='" + SafePlayerName(player) + "' | def='" + activeDef.DefName + "' | reason=NotEnoughResources");
			return false;
		}
		ConsumeResources(player, activeDef);
		bool flag = false;
		switch (activeDef.Mode)
		{
		case AirMobilityMode.VerticalBoost:
			ApplyVerticalBoost(player, activeDef);
			SpawnFx(player, activeDef.JumpFxPrefabName);
			SpawnAttachedFx(player, activeDef.AttachedFxPrefabName);
			flag = true;
			break;
		case AirMobilityMode.ForwardDashAir:
			flag = ApplyForwardDashAir(player, activeDef);
			break;
		}
		if (flag)
		{
			state.SecondJumpUsed = true;
			Log(gate: true, $"Second jump SUCCESS | player='{SafePlayerName(player)}' | def='{activeDef.DefName}' | mode={activeDef.Mode}");
		}
		return flag;
	}

	private static bool CanUseAirMobility(Player player, AirMobilityDef def, AirMobilityState state, out string reason)
	{
		reason = "Unknown";
		if (player == null)
		{
			reason = "PlayerNull";
			return false;
		}
		if (def == null)
		{
			reason = "DefNull";
			return false;
		}
		if (state == null)
		{
			reason = "StateNull";
			return false;
		}
		if (player.IsDead())
		{
			reason = "IsDead";
			return false;
		}
		if (player.IsTeleporting())
		{
			reason = "IsTeleporting";
			return false;
		}
		if (player.IsSwimming())
		{
			reason = "IsSwimming";
			return false;
		}
		if (player.IsAttached())
		{
			reason = "IsAttached";
			return false;
		}
		if (player.InBed())
		{
			reason = "InBed";
			return false;
		}
		if (player.InCutscene())
		{
			reason = "InCutscene";
			return false;
		}
		if (player.InEmote())
		{
			reason = "InEmote";
			return false;
		}
		if (player.InDodge())
		{
			reason = "InDodge";
			return false;
		}
		if (player.IsKnockedBack())
		{
			reason = "IsKnockedBack";
			return false;
		}
		if (player.IsStaggering())
		{
			reason = "IsStaggering";
			return false;
		}
		if (player.IsEncumbered())
		{
			reason = "IsEncumbered";
			return false;
		}
		if (!player.CanMove())
		{
			reason = "CanMoveFalse";
			return false;
		}
		if (player.IsOnGround())
		{
			reason = "IsOnGround";
			return false;
		}
		if (!state.AirMobilityArmed)
		{
			reason = "AirMobilityNotArmed";
			return false;
		}
		if (state.SecondJumpUsed)
		{
			reason = "SecondJumpAlreadyUsed";
			return false;
		}
		if (state.AirborneTime < Mathf.Max(0f, def.MinAirborneTimeBeforeSecondJump))
		{
			reason = "AirborneTooShort";
			return false;
		}
		if (def.RequireJumpRelease && !state.JumpReleasedAfterTakeoff)
		{
			reason = "JumpNotReleasedAfterTakeoff";
			return false;
		}
		float horizontalSpeed = GetHorizontalSpeed(player);
		float moveInputMagnitude = GetMoveInputMagnitude(player);
		if (!def.AllowStandingStillActivation && horizontalSpeed < def.MinimumHorizontalSpeedForActivation)
		{
			reason = "BelowMinimumHorizontalSpeed";
			return false;
		}
		if (def.MinimumHorizontalSpeedForActivation > 0f && horizontalSpeed < def.MinimumHorizontalSpeedForActivation)
		{
			reason = "BelowMinimumHorizontalSpeed";
			return false;
		}
		if (def.MinimumMoveInputMagnitudeForActivation > 0f && moveInputMagnitude < def.MinimumMoveInputMagnitudeForActivation)
		{
			reason = "BelowMinimumMoveInput";
			return false;
		}
		reason = "Allowed";
		return true;
	}

	private static void ApplyVerticalBoost(Player player, AirMobilityDef def)
	{
		Rigidbody body = GetBody(player);
		if (body == null)
		{
			LogThrottled(gate: false, "movement.vertical.body_null." + SafePlayerName(player), 2f, "ApplyVerticalBoost aborted => body null | player='" + SafePlayerName(player) + "' | def='" + def.DefName + "'");
			return;
		}
		Vector3 linearVelocity = body.linearVelocity;
		Vector3 vector = linearVelocity;
		if (def.OverrideVerticalVelocity)
		{
			vector.y = def.VerticalVelocity;
		}
		else
		{
			if (def.ZeroVerticalVelocityBeforeJump)
			{
				vector.y = 0f;
			}
			else if (def.ResetNegativeVerticalVelocity && vector.y < 0f)
			{
				vector.y = 0f;
			}
			vector.y += def.VerticalVelocity;
		}
		Vector3 desiredPlanarDirection = GetDesiredPlanarDirection(player, def);
		if (desiredPlanarDirection.sqrMagnitude > 0.0001f && Mathf.Abs(def.ForwardVelocity) > 0.001f)
		{
			if (def.PreserveCurrentHorizontalVelocity)
			{
				vector += desiredPlanarDirection * def.ForwardVelocity;
			}
			else
			{
				vector.x = desiredPlanarDirection.x * def.ForwardVelocity;
				vector.z = desiredPlanarDirection.z * def.ForwardVelocity;
			}
		}
		body.linearVelocity = vector;
		Log(gate: true, $"ApplyVerticalBoost | player='{SafePlayerName(player)}' | def='{def.DefName}' | before={linearVelocity} | after={vector} | vertical={def.VerticalVelocity:0.##} | forward={def.ForwardVelocity:0.##} | overrideVertical={def.OverrideVerticalVelocity}");
	}

	private static bool ApplyForwardDashAir(Player player, AirMobilityDef def)
	{
		Rigidbody body = GetBody(player);
		if (body == null)
		{
			LogThrottled(gate: false, "movement.dash.body_null." + SafePlayerName(player), 2f, "ApplyForwardDashAir aborted => body null | player='" + SafePlayerName(player) + "' | def='" + def.DefName + "'");
			return false;
		}
		Vector3 vector = GetDesiredPlanarDirection(player, def);
		if (vector.sqrMagnitude < 0.0001f)
		{
			vector = player.transform.forward;
			vector.y = 0f;
			vector.Normalize();
		}
		float num = Mathf.Max(0f, def.DashDistance);
		float safeDashDistance = GetSafeDashDistance(player, vector, num, def.DashWallBuffer);
		if (safeDashDistance < def.DashMinimumUsableDistance)
		{
			Log(gate: true, $"Dash denied by wall proximity | player='{SafePlayerName(player)}' | def='{def.DefName}' | desiredDistance={num:0.##} | safeDistance={safeDashDistance:0.##} | minUsable={def.DashMinimumUsableDistance:0.##}");
			return false;
		}
		Vector3 linearVelocity = body.linearVelocity;
		Vector3 vector2 = linearVelocity;
		if (def.ZeroVerticalVelocityBeforeJump)
		{
			vector2.y = 0f;
		}
		else if (def.ResetNegativeVerticalVelocity && vector2.y < 0f)
		{
			vector2.y = 0f;
		}
		float num2 = def.ForwardVelocity;
		if (safeDashDistance > 0f && def.DashLockDuration > 0f)
		{
			num2 = safeDashDistance / def.DashLockDuration;
		}
		Vector3 vector3 = vector * num2;
		if (def.PreserveCurrentHorizontalVelocity)
		{
			vector2.x += vector3.x;
			vector2.z += vector3.z;
		}
		else
		{
			vector2.x = vector3.x;
			vector2.z = vector3.z;
		}
		vector2.y += def.VerticalVelocity;
		body.linearVelocity = vector2;
		SetupDashLock(player, def, vector, safeDashDistance, vector2);
		SpawnFx(player, def.JumpFxPrefabName);
		SpawnAttachedFx(player, def.AttachedFxPrefabName);
		Log(gate: true, $"ApplyForwardDashAir | player='{SafePlayerName(player)}' | def='{def.DefName}' | dir={vector} | before={linearVelocity} | after={vector2} | desiredDistance={num:0.##} | safeDistance={safeDashDistance:0.##} | horizontalSpeed={num2:0.##}");
		return true;
	}

	private static Vector3 GetDesiredPlanarDirection(Player player, AirMobilityDef def)
	{
		if (player == null)
		{
			return Vector3.zero;
		}
		Vector3 zero = Vector3.zero;
		switch (def.DirectionMode)
		{
		case AirMobilityDirectionMode.LookDirection:
		{
			Transform eye = GetEye(player);
			zero = ((eye != null) ? eye.forward : player.transform.forward);
			break;
		}
		case AirMobilityDirectionMode.MoveDirection:
			zero = GetMoveDir(player);
			if (zero.sqrMagnitude < 0.0001f)
			{
				zero = player.transform.forward;
			}
			break;
		default:
			zero = player.transform.forward;
			break;
		}
		zero.y = 0f;
		if (zero.sqrMagnitude > 0.0001f)
		{
			zero.Normalize();
		}
		return zero;
	}

	private static float GetSafeDashDistance(Player player, Vector3 direction, float desiredDistance, float wallBuffer)
	{
		if (player == null || desiredDistance <= 0f)
		{
			return 0f;
		}
		CapsuleCollider collider = player.GetCollider();
		if (collider == null)
		{
			LogThrottled(gate: false, "dash.safe.no_capsule." + SafePlayerName(player), 2f, $"GetSafeDashDistance => no capsule | player='{SafePlayerName(player)}' | fallbackDistance={desiredDistance:0.##}");
			return desiredDistance;
		}
		Transform transform = player.transform;
		float num = collider.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z) * 0.95f;
		float num2 = Mathf.Max(collider.height * transform.lossyScale.y, num * 2f);
		Vector3 vector = transform.position + transform.rotation * Vector3.Scale(collider.center, transform.lossyScale);
		Vector3 vector2 = Vector3.up * (num2 * 0.5f - num);
		Vector3 point = vector + vector2;
		Vector3 point2 = vector - vector2;
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain", "vehicle");
		if (Physics.CapsuleCast(point, point2, num, direction, out var hitInfo, desiredDistance, mask, QueryTriggerInteraction.Ignore))
		{
			float num3 = Mathf.Max(0f, hitInfo.distance - Mathf.Max(0f, wallBuffer));
			Log(gate: true, $"Dash collision probe hit | player='{SafePlayerName(player)}' | hit='{hitInfo.collider.name}' | rawHitDistance={hitInfo.distance:0.##} | safeDistance={num3:0.##} | desiredDistance={desiredDistance:0.##}");
			return num3;
		}
		return desiredDistance;
	}

	private static void SpawnFx(Player player, string prefabName)
	{
		if (!(player == null))
		{
			SpawnFxAtPosition(prefabName, player.transform.position, player.transform.rotation);
		}
	}

	private static void SpawnAttachedFx(Player player, string prefabName)
	{
		if (!(player == null) && !string.IsNullOrWhiteSpace(prefabName))
		{
			GameObject fxPrefab = GetFxPrefab(prefabName);
			if (fxPrefab == null)
			{
				LogThrottled(gate: false, "fx.attached.not_found." + prefabName, 2f, "Attached FX prefab not found: " + prefabName);
				return;
			}
			GameObject gameObject = Object.Instantiate(fxPrefab, player.transform.position, player.transform.rotation);
			gameObject.transform.SetParent(player.transform, worldPositionStays: false);
			gameObject.transform.localPosition = Vector3.zero;
			gameObject.transform.localRotation = Quaternion.identity;
			Log(gate: true, "Attached FX spawned | prefab='" + prefabName + "' | player='" + SafePlayerName(player) + "'");
		}
	}

	private static void SpawnFxAtPosition(string prefabName, Vector3 position, Quaternion rotation)
	{
		if (!string.IsNullOrWhiteSpace(prefabName))
		{
			GameObject fxPrefab = GetFxPrefab(prefabName);
			if (fxPrefab == null)
			{
				LogThrottled(gate: false, "fx.not_found." + prefabName, 2f, "FX prefab not found: " + prefabName);
			}
			else
			{
				Object.Instantiate(fxPrefab, position, rotation);
			}
		}
	}

	private static GameObject GetFxPrefab(string prefabName)
	{
		if (string.IsNullOrWhiteSpace(prefabName))
		{
			return null;
		}
		if (ZNetScene.instance != null)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
			if (prefab != null)
			{
				return prefab;
			}
		}
		if (ObjectDB.instance != null)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(prefabName);
			if (itemPrefab != null)
			{
				return itemPrefab;
			}
		}
		return null;
	}

	private static bool IsLocalOwner(Player player)
	{
		if (player == null || player.m_nview == null || !player.m_nview.IsValid())
		{
			return false;
		}
		return player.m_nview.IsOwner();
	}

	private static string SafePlayerName(Player player)
	{
		if (player == null)
		{
			return "null";
		}
		try
		{
			string playerName = player.GetPlayerName();
			return string.IsNullOrEmpty(playerName) ? "unknown" : playerName;
		}
		catch
		{
			return "unknown";
		}
	}
}
