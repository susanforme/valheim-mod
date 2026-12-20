using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace EpicLoot.MagicItemEffects;

public static class KineticQuake
{
	[HarmonyPatch(typeof(Character), "AddStaggerDamage")]
	private static class Character_AddStaggerDamage_Patch
	{
		[HarmonyPriority(0)]
		[HarmonyPostfix]
		private static void Postfix(Character __instance, HitData hit, bool __result)
		{
			if (((_inBlock && hit == null) & __result) && __instance == Player.m_localPlayer)
			{
				_guardBroke = true;
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Update")]
	private static class Player_Update_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				PublishRocks(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			((Character)__instance).m_nview?.Register("el-kq", (long sender, Vector3 origin, Vector3 dir, int steps, float spacing, float interval, float fxScale) =>
			{
				OnFxRpc(__instance, origin, dir, steps, spacing, interval, fxScale);
			});
			if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
			{
				__instance.gameObject.AddComponent<KineticQuakeRocks>();
			}
		}
	}

	[HarmonyPatch(typeof(Hud), "Update")]
	private static class Hud_Update_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Hud __instance)
		{
			KineticQuakeHud.Refresh(__instance);
		}
	}

	public const float DefaultDamagePercent = 300f;

	public const float DefaultLength = 12f;

	public const float DefaultWidth = 4f;

	public const float DefaultStepSpacing = 2f;

	public const float DefaultWaveSpeed = 30f;

	public const float DefaultPushForce = 80f;

	public const float DefaultStaggerMultiplier = 2f;

	public const float DefaultMaxStepRise = 2.5f;

	public const float DefaultFxScale = 0.5f;

	private const string DamagePercentKey = "DamagePercent";

	private const string LengthKey = "Length";

	private const string WidthKey = "Width";

	private const string StepSpacingKey = "StepSpacing";

	private const string WaveSpeedKey = "WaveSpeed";

	private const string PushForceKey = "PushForce";

	private const string StaggerMultiplierKey = "StaggerMultiplier";

	private const string MaxStepRiseKey = "MaxStepRise";

	private const string FxScaleKey = "FxScale";

	internal const int MaxRocks = 5;

	internal static readonly int RocksZdoHash = "el-kqr".GetStableHashCode();

	private const string FxRpc = "el-kq";

	private const string CustomDataKey = "EpicLoot.KineticQuake";

	private static readonly string[] EruptionFxPrefabs = new string[2] { "vfx_gdking_stomp", "vfx_troll_groundslam" };

	private const string EruptionSfxPrefab = "sfx_gdking_stomp";

	private const string RockPuffFxPrefab = "vfx_RockDestroyed";

	private const float RockPuffScale = 0.5f;

	private const float LocalFxLifetime = 10f;

	private const float ShakeRange = 30f;

	private const float ShakeStrength = 2f;

	private const float HitHeight = 1f;

	private const float WallCheckHeight = 1f;

	private static Player _owner;

	private static int _charges;

	private static long _chargeProfileId;

	private static bool _chargeLoaded;

	private static int _publishedRocks = -1;

	private static bool _inBlock;

	private static bool _armed;

	private static bool _guardBroke;

	private static readonly HashSet<string> MissingFxLogged = new HashSet<string>();

	private static readonly Collider[] HitBuffer = new Collider[128];

	private static readonly RaycastHit[] GroundHits = new RaycastHit[16];

	private static readonly List<Vector3> StepPoints = new List<Vector3>();

	private static readonly List<Vector3> FxStepPoints = new List<Vector3>();

	private static int _groundMask;

	private static int _wallMask;

	private static int _characterMask;

	private static float DamagePercent => EffectConfig.GetClamped(MagicEffectType.KineticQuake, "DamagePercent", 300f, 0f, 2000f);

	private static float Length => EffectConfig.GetClamped(MagicEffectType.KineticQuake, "Length", 12f, 2f, 30f);

	private static float Width => EffectConfig.GetClamped(MagicEffectType.KineticQuake, "Width", 4f, 1f, 10f);

	private static float StepSpacing => EffectConfig.GetClamped(MagicEffectType.KineticQuake, "StepSpacing", 2f, 0.5f, 5f);

	private static float WaveSpeed => EffectConfig.GetClamped(MagicEffectType.KineticQuake, "WaveSpeed", 30f, 5f, 100f);

	private static float PushForce => EffectConfig.GetClamped(MagicEffectType.KineticQuake, "PushForce", 80f, 0f, 300f);

	private static float StaggerMultiplier => EffectConfig.GetClamped(MagicEffectType.KineticQuake, "StaggerMultiplier", 2f, 0f, 10f);

	private static float MaxStepRise => EffectConfig.GetClamped(MagicEffectType.KineticQuake, "MaxStepRise", 2.5f, 0.5f, 10f);

	private static float FxScale => EffectConfig.GetClamped(MagicEffectType.KineticQuake, "FxScale", 0.5f, 0.1f, 2f);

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

	private static int WallMask
	{
		get
		{
			if (_wallMask == 0)
			{
				return _wallMask = LayerMask.GetMask("static_solid", "piece", "blocker");
			}
			return _wallMask;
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

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.KineticQuake, (float value) => new object[3] { value, DamagePercent, Length });
	}

	private static void SyncOwner(Player player)
	{
		if (_owner == player)
		{
			return;
		}
		_owner = player;
		_publishedRocks = -1;
		_inBlock = false;
		_armed = false;
		_guardBroke = false;
		long num = ((Game.instance != null && Game.instance.GetPlayerProfile() != null) ? Game.instance.GetPlayerProfile().GetPlayerID() : 0);
		if (_chargeLoaded && num == _chargeProfileId)
		{
			SaveCharges(player);
			return;
		}
		_chargeProfileId = num;
		_chargeLoaded = true;
		_charges = 0;
		if (player.m_customData.TryGetValue("EpicLoot.KineticQuake", out var value) && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			_charges = Mathf.Max(0, result);
		}
	}

	private static void SaveCharges(Player player)
	{
		player.m_customData["EpicLoot.KineticQuake"] = _charges.ToString(CultureInfo.InvariantCulture);
	}

	private static int GetNeeded(Player player)
	{
		if (!player.HasActiveMagicEffect(MagicEffectType.KineticQuake, out var effectValue) || effectValue <= 0f)
		{
			return 0;
		}
		return Mathf.Max(1, Mathf.RoundToInt(effectValue));
	}

	internal static bool TryGetLocalState(Player player, out int charges, out int needed)
	{
		charges = 0;
		needed = 0;
		if (player == null)
		{
			return false;
		}
		SyncOwner(player);
		needed = GetNeeded(player);
		if (needed <= 0)
		{
			return false;
		}
		charges = Mathf.Min(_charges, needed);
		return true;
	}

	private static int GetRockCount(int charges, int needed)
	{
		if (needed <= 0 || charges <= 0)
		{
			return 0;
		}
		if (charges >= needed || needed <= 1)
		{
			return 5;
		}
		return 1 + Mathf.FloorToInt((float)(4 * (charges - 1)) / (float)(needed - 1));
	}

	private static void PublishRocks(Player player)
	{
		int num = (TryGetLocalState(player, out var charges, out var needed) ? GetRockCount(charges, needed) : 0);
		if (num != _publishedRocks)
		{
			ZDO zDO = ((((Character)player).m_nview != null && ((Character)player).m_nview.IsValid()) ? ((Character)player).m_nview.GetZDO() : null);
			if (zDO != null)
			{
				_publishedRocks = num;
				zDO.Set(RocksZdoHash, num);
			}
		}
	}

	public static void BeforeBlock(Humanoid blocker)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && !(blocker != localPlayer))
		{
			SyncOwner(localPlayer);
			int needed = GetNeeded(localPlayer);
			_inBlock = true;
			_guardBroke = false;
			_armed = needed > 0 && _charges >= needed;
		}
	}

	public static void AfterBlock(Humanoid blocker, Character attacker, bool blocked)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || blocker != localPlayer || !_inBlock)
		{
			return;
		}
		_inBlock = false;
		if (!blocked || _guardBroke || !localPlayer.HaveStamina())
		{
			return;
		}
		if (_armed)
		{
			Release(localPlayer);
		}
		else if (!(attacker == null))
		{
			int needed = GetNeeded(localPlayer);
			if (needed > 0 && _charges < needed)
			{
				_charges++;
				SaveCharges(localPlayer);
				PublishRocks(localPlayer);
			}
		}
	}

	private static void Release(Player player)
	{
		ItemDrop.ItemData currentBlocker = ((Humanoid)player).GetCurrentBlocker();
		Vector3 forward = player.transform.forward;
		forward.y = 0f;
		if (currentBlocker == null || forward.sqrMagnitude < 0.0001f)
		{
			return;
		}
		forward.Normalize();
		Vector3 position = player.transform.position;
		float stepSpacing = StepSpacing;
		int num = Mathf.Max(1, Mathf.CeilToInt(Length / stepSpacing));
		int num2 = WalkSteps(position, forward, num, stepSpacing, MaxStepRise, StepPoints);
		if (num2 <= 0)
		{
			EpicLoot.Log("[KineticQuake] No room for the wave; the charge is kept.");
			return;
		}
		_charges = 0;
		SaveCharges(player);
		PublishRocks(player);
		float blockPower = currentBlocker.GetBlockPower(player.GetSkillFactor(Skills.SkillType.Blocking));
		float num3 = blockPower * DamagePercent / 100f;
		float num4 = stepSpacing / WaveSpeed;
		EpicLoot.Log($"[KineticQuake] Release: block power {blockPower:0.#}, {num3:0.#} blunt, {num2} of " + $"{num} steps.");
		ZNetView nview = ((Character)player).m_nview;
		if (nview != null && nview.IsValid())
		{
			nview.InvokeRPC(ZNetView.Everybody, "el-kq", position, forward, num2, stepSpacing, num4, FxScale);
		}
		if (num3 > 0f)
		{
			player.StartCoroutine(DamageWave(player, position, forward, new List<Vector3>(StepPoints), num4, num3, Width * 0.5f));
		}
	}

	private static int WalkSteps(Vector3 origin, Vector3 dir, int maxSteps, float spacing, float maxRise, List<Vector3> points)
	{
		points.Clear();
		Vector3 vector = origin;
		for (int i = 1; i <= maxSteps; i++)
		{
			Vector3 point = origin + dir * ((float)i * spacing);
			if (!TryFindGround(point, vector.y, maxRise, out var groundY))
			{
				break;
			}
			Vector3 vector2 = new Vector3(point.x, groundY, point.z);
			Vector3 vector3 = Vector3.up * 1f;
			if (Physics.Linecast(vector + vector3, vector2 + vector3, WallMask, QueryTriggerInteraction.Ignore))
			{
				break;
			}
			points.Add(vector2);
			vector = vector2;
		}
		return points.Count;
	}

	private static bool TryFindGround(Vector3 point, float previousY, float maxRise, out float groundY)
	{
		groundY = 0f;
		float y = previousY + maxRise + 0.5f;
		float maxDistance = maxRise * 2f + 0.5f;
		int num = Physics.RaycastNonAlloc(new Vector3(point.x, y, point.z), Vector3.down, GroundHits, maxDistance, GroundMask, QueryTriggerInteraction.Ignore);
		bool flag = false;
		for (int i = 0; i < num; i++)
		{
			float y2 = GroundHits[i].point.y;
			if (!(y2 - previousY > maxRise) && !(previousY - y2 > maxRise) && (!flag || y2 > groundY))
			{
				groundY = y2;
				flag = true;
			}
		}
		return flag;
	}

	private static IEnumerator DamageWave(Player player, Vector3 origin, Vector3 dir, List<Vector3> points, float interval, float damage, float radius)
	{
		HashSet<GameObject> hitSet = new HashSet<GameObject>();
		Vector3 previous = origin;
		float stagger = StaggerMultiplier;
		float push = PushForce;
		Vector3 up = Vector3.up * 1f;
		int damaged = 0;
		yield return null;
		for (int i = 0; i < points.Count; i++)
		{
			if (i > 0)
			{
				yield return new WaitForSeconds(interval);
			}
			if (player == null || player.IsDead())
			{
				yield break;
			}
			Vector3 vector = points[i];
			int num = Physics.OverlapCapsuleNonAlloc(previous + up, vector + up, radius, HitBuffer, CharacterMask, QueryTriggerInteraction.UseGlobal);
			for (int j = 0; j < num; j++)
			{
				if (HitCharacter(player, HitBuffer[j], vector + up, dir, damage, push, stagger, hitSet))
				{
					damaged++;
				}
			}
			previous = vector;
		}
		EpicLoot.Log($"[KineticQuake] Wave done: {damaged} damaged.");
	}

	private static bool HitCharacter(Player player, Collider collider, Vector3 center, Vector3 dir, float damage, float push, float stagger, HashSet<GameObject> hitSet)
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
			m_pushForce = push,
			m_staggerMultiplier = stagger,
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

	private static void OnFxRpc(Player player, Vector3 origin, Vector3 dir, int steps, float spacing, float interval, float fxScale)
	{
		if ((!(ZNet.instance != null) || !ZNet.instance.IsDedicated()) && WalkSteps(origin, dir, Mathf.Clamp(steps, 0, 100), spacing, MaxStepRise, FxStepPoints) > 0 && !(player == null))
		{
			GameObject gameObject = FindFxPrefab("sfx_gdking_stomp", logMissing: true);
			if (gameObject != null)
			{
				LocalFx.Spawn(gameObject, origin, Quaternion.identity);
			}
			if (GameCamera.instance != null)
			{
				GameCamera.instance.AddShake(origin, 30f, 2f, continous: false);
			}
			player.StartCoroutine(PlayEruptions(new List<Vector3>(FxStepPoints), Quaternion.LookRotation(dir), interval, fxScale));
		}
	}

	private static IEnumerator PlayEruptions(List<Vector3> points, Quaternion rotation, float interval, float scale)
	{
		GameObject prefab = null;
		string[] eruptionFxPrefabs = EruptionFxPrefabs;
		foreach (string name in eruptionFxPrefabs)
		{
			prefab = FindFxPrefab(name, logMissing: false);
			if (prefab != null)
			{
				break;
			}
		}
		if (prefab == null)
		{
			if (MissingFxLogged.Add(EruptionFxPrefabs[0]))
			{
				EpicLoot.LogWarning("[KineticQuake] could not find the '" + EruptionFxPrefabs[0] + "' prefab; the wave plays without eruptions.");
			}
			yield break;
		}
		yield return null;
		for (int j = 0; j < points.Count; j++)
		{
			if (j > 0)
			{
				yield return new WaitForSeconds(interval);
			}
			LocalFx.Spawn(prefab, points[j], rotation, scale, null, 10f, noCameraShake: true);
		}
	}

	internal static void WarmupFx()
	{
		string[] eruptionFxPrefabs = EruptionFxPrefabs;
		for (int i = 0; i < eruptionFxPrefabs.Length; i++)
		{
			GameObject gameObject = FindFxPrefab(eruptionFxPrefabs[i], logMissing: false);
			if (gameObject != null)
			{
				LocalFx.Prewarm(gameObject, !Mathf.Approximately(FxScale, 1f), noCameraShake: true);
				break;
			}
		}
		LocalFx.Prewarm(FindFxPrefab("sfx_gdking_stomp", logMissing: false), scaled: false);
		LocalFx.Prewarm(FindFxPrefab("vfx_RockDestroyed", logMissing: false), scaled: true);
	}

	internal static void SpawnRockPuff(Vector3 position)
	{
		GameObject gameObject = FindFxPrefab("vfx_RockDestroyed", logMissing: true);
		if (gameObject != null)
		{
			LocalFx.Spawn(gameObject, position, Quaternion.identity, 0.5f);
		}
	}

	private static GameObject FindFxPrefab(string name, bool logMissing)
	{
		GameObject obj = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(name) : null);
		if (((obj == null) & logMissing) && MissingFxLogged.Add(name))
		{
			EpicLoot.LogWarning("[KineticQuake] could not find the '" + name + "' prefab; playing without it.");
		}
		return obj;
	}
}
