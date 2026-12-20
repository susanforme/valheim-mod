using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace EpicLoot.MagicItemEffects;

public static class Frostwalker
{
	private enum State
	{
		Off,
		Frozen,
		Sunk
	}

	[HarmonyPatch(typeof(Character), "CalculateLiquidDepth")]
	private static class Character_CalculateLiquidDepth_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Character __instance)
		{
			if ((object)__instance == Player.m_localPlayer && __instance is Player player)
			{
				Tick(player);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "SetControls")]
	private static class Player_SetControls_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Player __instance, ref bool crouch)
		{
			if (crouch && (object)__instance == _player && !(__instance != Player.m_localPlayer))
			{
				if (IsHoldingLocalPlayer)
				{
					Sink(__instance);
					Publish(__instance);
					crouch = false;
				}
				else if (_state == State.Sunk && __instance.IsSwimming())
				{
					_state = State.Off;
					_cooldown = 0f;
					_swimTime = 0.3f;
					crouch = false;
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
			{
				__instance.gameObject.AddComponent<FrostwalkerSnow>();
				if (ZNetScene.instance != null)
				{
					FrostwalkerIceField.Ensure();
				}
			}
		}
	}

	public const float DefaultAshlandsDrainMultiplier = 3f;

	public const float DefaultMinEitr = 10f;

	public const float DefaultRadius = 3f;

	public const float DefaultChunkSize = 4f;

	private const string AshlandsDrainMultiplierKey = "AshlandsDrainMultiplier";

	private const string MinEitrKey = "MinEitr";

	private const string RadiusKey = "Radius";

	private const string ChunkSizeKey = "ChunkSize";

	public static readonly int ZdoHash = "el-fwk".GetStableHashCode();

	public static readonly int SnowZdoHash = "el-fws".GetStableHashCode();

	public const string FloePrefab = "ice1";

	private const string FreezeFxPrefab = "fx_iceshard_hit";

	private const string IconItem = "IceShoes";

	public const float IceOffset = 0.05f;

	private const float PlatformSize = 3f;

	private const float PlatformThickness = 1f;

	private const float EnterDepth = 0.4f;

	private const float ExitDepth = 0.3f;

	private const float AboveSurface = 0.6f;

	private const float SwimFreezeDelay = 0.3f;

	private const float RefreezeCooldown = 1f;

	private const float OffIceDelay = 0.3f;

	private const float MaxRise = 3f;

	private const float MaxFall = 6f;

	private const float Discontinuity = 1f;

	private const float FellThrough = 0.6f;

	private const float ClimbedOff = 1.5f;

	private const float BreakFallHeight = 4f;

	private const float BreakFallReach = 1.5f;

	private const float DryFeetTolerance = 0.15f;

	private const float EdgeOfWorld = 10420f;

	private const float NoWater = -1000f;

	private static Player _player;

	private static State _state;

	private static bool _onIce;

	private static float _offIceTime;

	private static float _top;

	private static float _lastSurface;

	private static float _swimTime;

	private static float _cooldown;

	private static float _drainPerSecond;

	private static bool _published;

	private static bool _freezeFxPending;

	private static bool _hasSet;

	private static bool _snowPublished;

	private static GameObject _platform;

	private static Collider _platformCollider;

	private static int _liftBlockMask;

	private const string IndicatorName = "EL_Frostwalker";

	private static readonly int IndicatorHash = "EL_Frostwalker".GetStableHashCode();

	private static StatusEffect _indicator;

	private static bool _iconMissingLogged;

	private static readonly Collider[] VolumeHits = new Collider[8];

	private static int _waterVolumeMask;

	private static float AshlandsDrainMultiplier => EffectConfig.GetClamped(MagicEffectType.Frostwalker, "AshlandsDrainMultiplier", 3f, 1f, 20f);

	private static float MinEitr => EffectConfig.GetClamped(MagicEffectType.Frostwalker, "MinEitr", 10f, 1f, 1000f);

	public static float Radius => EffectConfig.GetClamped(MagicEffectType.Frostwalker, "Radius", 3f, 1f, 10f);

	public static float ChunkSize => EffectConfig.GetClamped(MagicEffectType.Frostwalker, "ChunkSize", 4f, 1.5f, 10f);

	public static bool IsHoldingLocalPlayer
	{
		get
		{
			if (_state == State.Frozen && _onIce && _player != null)
			{
				return _player == Player.m_localPlayer;
			}
			return false;
		}
	}

	public static bool LocalPlayerHasSet
	{
		get
		{
			if (_hasSet && _player != null)
			{
				return _player == Player.m_localPlayer;
			}
			return false;
		}
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.Frostwalker, (float value) => new object[2]
		{
			value,
			value * AshlandsDrainMultiplier
		});
	}

	public static float SampleSurface(Vector3 position)
	{
		return Floating.GetLiquidLevel(new Vector3(position.x, ZoneSystem.instance.m_waterLevel, position.z), 1f, LiquidType.Water);
	}

	internal static WaterVolume FindWaterVolume(Vector3 position)
	{
		if (_waterVolumeMask == 0)
		{
			_waterVolumeMask = LayerMask.GetMask("WaterVolume");
		}
		int num = Physics.OverlapSphereNonAlloc(new Vector3(position.x, ZoneSystem.instance.m_waterLevel, position.z), 0f, VolumeHits, _waterVolumeMask);
		for (int i = 0; i < num; i++)
		{
			if (VolumeHits[i].TryGetComponent<WaterVolume>(out var component) && component.GetLiquidType() == LiquidType.Water)
			{
				return component;
			}
		}
		return null;
	}

	internal static void WarmupAtLoad(bool drawn)
	{
		if (drawn)
		{
			FloeTemplate.Get();
			FrostwalkerSnow.Prewarm();
		}
	}

	public static string GetSecondsLeftText()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer != null) || !(_drainPerSecond > 0f))
		{
			return "";
		}
		return StatusEffect.GetTimeString(localPlayer.m_eitr / _drainPerSecond);
	}

	private static void Tick(Player player)
	{
		if ((object)player != _player)
		{
			Reset(player);
		}
		float fixedDeltaTime = Time.fixedDeltaTime;
		_cooldown -= fixedDeltaTime;
		bool flag = (_hasSet = player.HasActiveMagicEffect(MagicEffectType.Frostwalker, out var effectValue));
		PublishSnow(player);
		if (!flag && _state == State.Off)
		{
			return;
		}
		Vector3 position = player.transform.position;
		bool flag2 = flag && IsAllowed(player, position);
		float num = SampleSurface(position);
		bool flag3 = num > -1000f;
		float num2;
		if (flag3)
		{
			num2 = (ZoneSystem.instance.GetGroundHeight(position, out var height) ? (num - height) : float.PositiveInfinity);
		}
		else
		{
			num2 = 0f;
		}
		float cashedInLiquidDepth = ((Character)player).m_cashedInLiquidDepth;
		float num3 = player.m_swimDepth - 0.4f;
		_swimTime = ((cashedInLiquidDepth > num3) ? (_swimTime + fixedDeltaTime) : 0f);
		if (flag && player.InWater())
		{
			PauseEitrRegen(player);
		}
		Collider collider = (((Character)player).m_groundContact ? ((Character)player).m_lowestContactCollider : null);
		bool flag4 = collider != null && collider == _platformCollider;
		bool flag5 = collider != null && !flag4;
		if (flag4)
		{
			_onIce = true;
			_offIceTime = 0f;
		}
		else if (flag5)
		{
			_offIceTime += fixedDeltaTime;
			if (_offIceTime >= 0.3f)
			{
				_onIce = false;
			}
		}
		switch (_state)
		{
		case State.Off:
		{
			bool flag6 = flag5 && position.y >= num - num3 && position.y <= num + 0.6f;
			if ((flag2 & flag3) && _cooldown <= 0f && player.m_eitr >= MinEitr && num2 >= 0.4f && (flag6 || _swimTime >= 0.3f))
			{
				Freeze(player, position, num);
			}
			break;
		}
		case State.Frozen:
			if (!flag)
			{
				Unfreeze(player, shatter: true);
			}
			else if (!flag2 || !flag3 || Mathf.Abs(num - _lastSurface) > 1f || num2 < 0.3f || (flag5 && position.y > _top + 1.5f))
			{
				Unfreeze(player, shatter: false);
			}
			else if (position.y < _top - 0.6f || IsBreakingFall(player, position))
			{
				Unfreeze(player, shatter: true);
			}
			else if (_onIce && player.m_eitr <= 0f)
			{
				Sink(player);
			}
			else
			{
				HoldUp(player, position, num, Mathf.Max(0f, effectValue), fixedDeltaTime);
			}
			break;
		case State.Sunk:
			if (!flag2 || (flag5 && cashedInLiquidDepth < 0.4f))
			{
				_state = State.Off;
			}
			break;
		}
		_lastSurface = num;
		Publish(player);
	}

	private static bool IsAllowed(Player player, Vector3 pos)
	{
		if (!player.IsDead() && !player.InIntro() && !player.IsTeleporting() && !player.IsAttached() && !player.IsDebugFlying() && !player.InInterior() && player.GetStandingOnShip() == null)
		{
			return new Vector2(pos.x, pos.z).magnitude < 10420f;
		}
		return false;
	}

	private static bool IsBreakingFall(Player player, Vector3 pos)
	{
		if (!player.IsOnGround() && ((Character)player).m_body.linearVelocity.y < 0f && ((Character)player).m_maxAirAltitude - _top > 4f)
		{
			return pos.y - _top < 1.5f;
		}
		return false;
	}

	private static void Freeze(Player player, Vector3 pos, float surface)
	{
		float num = surface + 0.05f;
		if (pos.y < num)
		{
			Vector3 vector = new Vector3(pos.x, num, pos.z);
			if (!IsLiftClear(player, vector))
			{
				return;
			}
			player.transform.position = vector;
			((Character)player).m_body.position = vector;
			Vector3 linearVelocity = ((Character)player).m_body.linearVelocity;
			linearVelocity.y = 0f;
			((Character)player).m_body.linearVelocity = linearVelocity;
			((Character)player).m_swimTimer = 999f;
			((Character)player).m_lastGroundTouch = 0f;
			((Character)player).m_maxAirAltitude = num;
			((Character)player).m_cashedInLiquidDepth = 0f;
			_onIce = true;
			_offIceTime = 0f;
		}
		player.m_crouchToggled = false;
		((Character)player).m_body.WakeUp();
		_state = State.Frozen;
		_top = num;
		_freezeFxPending = true;
		PlacePlatform(new Vector3(pos.x, num, pos.z));
	}

	private static bool IsLiftClear(Player player, Vector3 feet)
	{
		if (_liftBlockMask == 0)
		{
			_liftBlockMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
		}
		CapsuleCollider collider = ((Character)player).m_collider;
		float radius = collider.radius;
		Vector3 start = feet + Vector3.up * (radius + 0.05f);
		Vector3 end = feet + Vector3.up * Mathf.Max(radius + 0.05f, collider.height - radius);
		return !Physics.CheckCapsule(start, end, radius, _liftBlockMask, QueryTriggerInteraction.Ignore);
	}

	private static void HoldUp(Player player, Vector3 pos, float surface, float drain, float dt)
	{
		float num = surface + 0.05f;
		_top = ((num > _top) ? Mathf.Min(num, _top + 3f * dt) : Mathf.Max(num, _top - 6f * dt));
		Vector3 linearVelocity = ((Character)player).m_body.linearVelocity;
		PlacePlatform(new Vector3(pos.x + linearVelocity.x * dt, _top, pos.z + linearVelocity.z * dt));
		if (_onIce)
		{
			if (player.IsOnGround() && ((Character)player).m_jumpTimer > 0.1f)
			{
				linearVelocity.y = Mathf.Clamp((_top - pos.y) / dt, -6f, 3f);
				((Character)player).m_body.linearVelocity = linearVelocity;
			}
			bool flag = !(WorldGenerator.GetAshlandsOceanGradient(pos) < 0f);
			_drainPerSecond = drain * Game.m_eitrRate * (flag ? AshlandsDrainMultiplier : 1f);
			player.m_eitr = Mathf.Max(0f, player.m_eitr - _drainPerSecond * dt);
			PauseEitrRegen(player);
			if (pos.y >= _top - 0.15f)
			{
				((Character)player).m_cashedInLiquidDepth = 0f;
			}
			ShowIndicator(player);
		}
	}

	private static void PauseEitrRegen(Player player)
	{
		player.m_eitrRegenTimer = Mathf.Max(player.m_eitrRegenTimer, player.m_eitrRegenDelay);
	}

	private static void Unfreeze(Player player, bool shatter)
	{
		bool isHoldingLocalPlayer = IsHoldingLocalPlayer;
		_state = State.Off;
		_onIce = false;
		_offIceTime = 0f;
		_cooldown = 1f;
		_freezeFxPending = false;
		if (_platform != null)
		{
			_platform.SetActive(value: false);
		}
		((Character)player).m_body.WakeUp();
		if (shatter & isHoldingLocalPlayer)
		{
			PlayShatterFx(player.transform.position);
		}
	}

	private static void Sink(Player player)
	{
		Unfreeze(player, shatter: true);
		_state = State.Sunk;
	}

	private static void Reset(Player player)
	{
		_player = player;
		_state = State.Off;
		_onIce = false;
		_offIceTime = 0f;
		_swimTime = 0f;
		_cooldown = 0f;
		_published = false;
		_freezeFxPending = false;
		_hasSet = false;
		_snowPublished = false;
		if (_platform != null)
		{
			_platform.SetActive(value: false);
		}
	}

	private static void Publish(Player player)
	{
		bool isHoldingLocalPlayer = IsHoldingLocalPlayer;
		if (isHoldingLocalPlayer != _published)
		{
			_published = isHoldingLocalPlayer;
			if (isHoldingLocalPlayer && _freezeFxPending)
			{
				_freezeFxPending = false;
				PlayFreezeFx(player.transform.position);
			}
			((((Character)player).m_nview != null) ? ((Character)player).m_nview.GetZDO() : null)?.Set(ZdoHash, isHoldingLocalPlayer);
		}
	}

	private static void PublishSnow(Player player)
	{
		if (_hasSet != _snowPublished)
		{
			_snowPublished = _hasSet;
			((((Character)player).m_nview != null) ? ((Character)player).m_nview.GetZDO() : null)?.Set(SnowZdoHash, _hasSet);
		}
	}

	private static void PlacePlatform(Vector3 top)
	{
		if (_platform == null)
		{
			_platform = new GameObject("EL_FrostwalkerPlatform");
			_platform.layer = LayerMask.NameToLayer("Water");
			BoxCollider boxCollider = _platform.AddComponent<BoxCollider>();
			boxCollider.size = new Vector3(3f, 1f, 3f);
			boxCollider.excludeLayers = ~LayerMask.GetMask("character");
			_platformCollider = boxCollider;
			_platform.AddComponent<FootStepCollider>().m_material = FootStep.GroundMaterial.Ice;
		}
		_platform.transform.position = top + Vector3.down * 0.5f;
		if (!_platform.activeSelf)
		{
			_platform.SetActive(value: true);
		}
	}

	private static void PlayFreezeFx(Vector3 position)
	{
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("fx_iceshard_hit") : null);
		if (gameObject != null)
		{
			Object.Instantiate(gameObject, position, Quaternion.identity);
		}
	}

	private static void PlayShatterFx(Vector3 position)
	{
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("ice1") : null);
		((gameObject != null) ? gameObject.GetComponentInChildren<Destructible>(includeInactive: true) : null)?.m_destroyedEffect.Create(position, Quaternion.identity);
	}

	private static void ShowIndicator(Player player)
	{
		SEMan sEMan = player.GetSEMan();
		if (!sEMan.HaveStatusEffect(IndicatorHash))
		{
			StatusEffect orCreateIndicator = GetOrCreateIndicator();
			if (orCreateIndicator != null)
			{
				sEMan.AddStatusEffect(orCreateIndicator, resetTime: false, 0, 0f, -1);
			}
		}
	}

	private static StatusEffect GetOrCreateIndicator()
	{
		if (_indicator != null)
		{
			return _indicator;
		}
		Sprite sprite = ObjectDB.instance?.GetItemPrefab("IceShoes")?.GetComponent<ItemDrop>()?.m_itemData.GetIcon();
		if (sprite == null)
		{
			if (!_iconMissingLogged)
			{
				_iconMissingLogged = true;
				EpicLoot.LogWarning("[Frostwalker] could not find the 'IceShoes' icon; the HUD indicator will not display.");
			}
			return null;
		}
		SE_Frostwalker sE_Frostwalker = ScriptableObject.CreateInstance<SE_Frostwalker>();
		sE_Frostwalker.name = "EL_Frostwalker";
		sE_Frostwalker.m_name = "$mod_epicloot_se_frostwalker";
		sE_Frostwalker.m_icon = sprite;
		sE_Frostwalker.m_ttl = 0f;
		_indicator = sE_Frostwalker;
		return _indicator;
	}
}
