using System;
using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class HelsHarvest
{
	private struct RaiseRequest
	{
		public Vector3 Position;

		public float Yaw;

		public int Level;

		public float Time;
	}

	[HarmonyPatch(typeof(SpawnAbility), "SetupAoe")]
	private static class SpawnAbility_SetupAoe_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(SpawnAbility __instance, Character owner)
		{
			if (!(owner == null) && __instance.m_owner is Player player && !(player != Player.m_localPlayer) && !(owner.m_nview == null) && owner.m_nview.IsValid() && owner.m_nview.IsOwner())
			{
				owner.m_nview.GetZDO().Set(SummonedByHash, player.GetPlayerID());
			}
		}
	}

	[HarmonyPatch(typeof(Character), "OnDeath")]
	private static class Character_OnDeath_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Character __instance)
		{
			try
			{
				OnCreatureDeath(__instance);
			}
			catch (Exception arg)
			{
				EpicLoot.LogError($"[HelsHarvest] {arg}");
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
				SyncOwner(__instance);
				PublishFlag(__instance);
				ProcessRaises(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			((Character)__instance).m_nview?.Register("el-helraise", (long sender, Vector3 position, float yaw, int level) =>
			{
				OnRaiseRpc(__instance, position, yaw, level);
			});
		}
	}

	public const float DefaultLifetime = 30f;

	public const float DefaultSkillFactorPerLevel = 0.02f;

	private const string LifetimeKey = "Lifetime";

	private const string SkillFactorPerLevelKey = "SkillFactorPerLevel";

	private const string SourcePrefab = "Skeleton_Friendly";

	public const string ThrallPrefab = "EL_HelThrall";

	private static readonly int ThrallHash = "EL_HelThrall".GetStableHashCode();

	private const string SpawnFxPrefab = "fx_summon_skeleton_spawn";

	private const float MaxWaterDepth = 1f;

	private const int GroundCastMargin = 2;

	internal static readonly int SummonedByHash = "el-sumby".GetStableHashCode();

	private static readonly int HelFlagHash = "el-hel".GetStableHashCode();

	private const string RaiseRpc = "el-helraise";

	private static readonly int SlsSpawnMultHash = "SLS_MULT".GetStableHashCode();

	private static readonly int SlsSpawnManagedHash = "SLS_EXTMGD".GetStableHashCode();

	private static readonly int SlsNoSleepHash = "SLS_NOSLEEP".GetStableHashCode();

	private static GameObject _container;

	private static GameObject _template;

	private static readonly HashSet<string> MissingLogged = new HashSet<string>();

	private static Player _owner;

	private static bool _flagPublished;

	private static readonly List<Character> Thralls = new List<Character>();

	private const float RaiseInterval = 0.2f;

	private const float RaiseMaxAge = 5f;

	private static readonly List<RaiseRequest> PendingRaises = new List<RaiseRequest>();

	private static float _nextRaiseAt;

	private static float Lifetime => EffectConfig.GetClamped(MagicEffectType.HelsHarvest, "Lifetime", 30f, 5f, 300f);

	private static float SkillFactorPerLevel => EffectConfig.GetClamped(MagicEffectType.HelsHarvest, "SkillFactorPerLevel", 0.02f, 0f, 0.1f);

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.HelsHarvest, (float value) => new object[2] { value, Lifetime });
	}

	private static void SyncOwner(Player player)
	{
		if (!(_owner == player))
		{
			_owner = player;
			_flagPublished = false;
			Thralls.Clear();
			PendingRaises.Clear();
		}
	}

	private static void PublishFlag(Player player)
	{
		bool flag = player.HasActiveMagicEffect(MagicEffectType.HelsHarvest, out var _);
		if (flag != _flagPublished)
		{
			ZDO zDO = ((((Character)player).m_nview != null) ? ((Character)player).m_nview.GetZDO() : null);
			if (zDO != null)
			{
				_flagPublished = flag;
				zDO.Set(HelFlagHash, flag);
			}
		}
	}

	private static void OnCreatureDeath(Character victim)
	{
		if (!(victim is Player) && !victim.IsTamed() && !(victim.m_nview == null) && victim.m_nview.IsValid() && victim.m_nview.IsOwner() && victim.m_nview.GetZDO().GetPrefab() != ThrallHash)
		{
			Character character = victim.m_lastHit?.GetAttacker();
			Player player = (character as Player) ?? SummonerOf(character);
			if (!(player == null) && !(((Character)player).m_nview == null) && ((Character)player).m_nview.IsValid() && ((Character)player).m_nview.GetZDO().GetBool(HelFlagHash))
			{
				Vector3 position = victim.transform.position;
				float y = victim.transform.rotation.eulerAngles.y;
				((Character)player).m_nview.InvokeRPC("el-helraise", position, y, victim.GetLevel());
			}
		}
	}

	private static Player SummonerOf(Character summon)
	{
		if (summon == null || summon.m_nview == null || !summon.m_nview.IsValid())
		{
			return null;
		}
		ZDO zDO = summon.m_nview.GetZDO();
		long num = zDO.GetLong(SummonedByHash, 0L);
		if (num != 0L)
		{
			return Player.GetPlayer(num);
		}
		if (!summon.IsTamed() || !summon.TryGetComponent<Tameable>(out var component) || (component.m_levelUpOwnerSkill != Skills.SkillType.BloodMagic && component.m_levelUpOwnerSkill != Skills.SkillType.ElementalMagic))
		{
			return null;
		}
		string text = zDO.GetString(ZDOVars.s_follow);
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (allPlayer.GetPlayerName() == text)
			{
				return allPlayer;
			}
		}
		return null;
	}

	private static void OnRaiseRpc(Player player, Vector3 position, float yaw, int level)
	{
		if (!(player != Player.m_localPlayer) && !player.IsDead() && player.HasActiveMagicEffect(MagicEffectType.HelsHarvest, out var effectValue))
		{
			SyncOwner(player);
			PendingRaises.Add(new RaiseRequest
			{
				Position = position,
				Yaw = yaw,
				Level = level,
				Time = Time.time
			});
			int num = Mathf.Max(1, Mathf.RoundToInt(effectValue));
			if (PendingRaises.Count > num)
			{
				PendingRaises.RemoveRange(0, PendingRaises.Count - num);
			}
		}
	}

	private static void ProcessRaises(Player player)
	{
		if (PendingRaises.Count != 0 && !(Time.time < _nextRaiseAt))
		{
			RaiseRequest raiseRequest = PendingRaises[0];
			PendingRaises.RemoveAt(0);
			if (!(Time.time - raiseRequest.Time > 5f) && !player.IsDead() && player.HasActiveMagicEffect(MagicEffectType.HelsHarvest, out var effectValue))
			{
				_nextRaiseAt = Time.time + 0.2f;
				Raise(player, raiseRequest.Position, raiseRequest.Yaw, raiseRequest.Level, effectValue);
			}
		}
	}

	private static void Raise(Player player, Vector3 position, float yaw, int level, float value)
	{
		Thralls.RemoveAll((Character character2) => character2 == null || character2.IsDead());
		int num = Mathf.Max(1, Mathf.RoundToInt(value));
		while (Thralls.Count >= num)
		{
			Character thrall = Thralls[0];
			Thralls.RemoveAt(0);
			Crumble(thrall);
		}
		if (ZoneSystem.instance != null && ZoneSystem.instance.GetSolidHeight(position, out var height, 2))
		{
			position.y = height;
		}
		if (Floating.GetLiquidLevel(position) - position.y > 1f)
		{
			return;
		}
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(ThrallHash) : null);
		if (gameObject == null)
		{
			if (MissingLogged.Add("EL_HelThrall"))
			{
				EpicLoot.LogWarning("[HelsHarvest] the 'EL_HelThrall' prefab is not registered; no thralls will rise.");
			}
			return;
		}
		Character character = null;
		try
		{
			character = Spawn(gameObject, position, Quaternion.Euler(0f, yaw, 0f), player, level);
		}
		catch (Exception arg)
		{
			EpicLoot.LogError($"[HelsHarvest] raising a thrall failed: {arg}");
		}
		if (!(character == null))
		{
			Thralls.Add(character);
			GameObject prefab = ZNetScene.instance.GetPrefab("fx_summon_skeleton_spawn");
			if (prefab != null)
			{
				UnityEngine.Object.Instantiate(prefab, position, Quaternion.identity);
			}
			EpicLoot.Log($"[HelsHarvest] A level {character.GetLevel()} thrall rises ({Thralls.Count}/{num}).");
		}
	}

	private static void Crumble(Character thrall)
	{
		if (!(thrall == null) && !thrall.IsDead() && !(thrall.m_nview == null) && thrall.m_nview.IsValid() && thrall.m_nview.IsOwner())
		{
			thrall.ApplyDamage(new HitData
			{
				m_damage =
				{
					m_damage = 99999f
				},
				m_point = thrall.transform.position
			}, showDamageText: false, triggerEffects: true);
		}
	}

	private static Character Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Player player, int level)
	{
		ZNetView component = prefab.GetComponent<ZNetView>();
		int stableHashCode = prefab.name.GetStableHashCode();
		ZDO zDO = ZDOMan.instance.CreateNewZDO(position, stableHashCode);
		zDO.Persistent = false;
		zDO.Type = component.m_type;
		zDO.Distant = component.m_distant;
		zDO.SetPrefab(stableHashCode);
		zDO.SetRotation(rotation);
		zDO.Set(ZDOVars.s_level, Mathf.Max(1, level));
		zDO.Set(ZDOVars.s_tamed, value: true);
		zDO.Set(ZDOVars.s_sleeping, value: false);
		zDO.Set(ZDOVars.s_despawnInDay, value: false);
		zDO.Set(ZDOVars.s_eventCreature, value: false);
		zDO.Set(ZDOVars.s_follow, player.GetPlayerName());
		zDO.Set(ZDOVars.s_randomSkillFactor, 1f + player.GetSkillLevel(Skills.SkillType.BloodMagic) * SkillFactorPerLevel);
		zDO.Set(SummonedByHash, player.GetPlayerID());
		zDO.Set(SlsSpawnMultHash, value: true);
		zDO.Set(SlsSpawnManagedHash, value: true);
		zDO.Set(SlsNoSleepHash, value: true);
		GameObject gameObject = null;
		ZNetView.m_useInitZDO = true;
		ZNetView.m_initZDO = zDO;
		try
		{
			gameObject = UnityEngine.Object.Instantiate(prefab, position, rotation);
		}
		finally
		{
			if (ZNetView.m_initZDO != null)
			{
				ZNetView.m_initZDO = null;
				ZDOMan.instance.DestroyZDO(zDO);
				if (gameObject != null)
				{
					UnityEngine.Object.Destroy(gameObject);
					gameObject = null;
				}
			}
			ZNetView.m_useInitZDO = false;
		}
		Character character = ((gameObject != null) ? gameObject.GetComponent<Character>() : null);
		if (character == null)
		{
			if (gameObject != null)
			{
				ZNetScene.instance.Destroy(gameObject);
			}
			return null;
		}
		if (character.GetBaseAI() is MonsterAI monsterAI)
		{
			monsterAI.m_fallAsleepDistance = 0f;
			monsterAI.SetFollowTarget(player.gameObject);
			monsterAI.Alert();
		}
		gameObject.GetComponent<ZSyncAnimation>()?.SetBool("wakeup", value: true);
		gameObject.GetComponent<CharacterTimedDestruction>()?.Trigger(Lifetime);
		return character;
	}

	public static void RegisterPrefabs()
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null)
		{
			return;
		}
		if (_template == null)
		{
			_template = BuildTemplate(instance);
		}
		if (!(_template == null))
		{
			if (!instance.m_prefabs.Contains(_template))
			{
				instance.m_prefabs.Add(_template);
			}
			instance.m_namedPrefabs[ThrallHash] = _template;
		}
	}

	private static GameObject BuildTemplate(ZNetScene zns)
	{
		GameObject prefab = zns.GetPrefab("Skeleton_Friendly");
		if (prefab == null)
		{
			if (MissingLogged.Add("Skeleton_Friendly"))
			{
				EpicLoot.LogWarning("[HelsHarvest] could not find the 'Skeleton_Friendly' prefab; no thralls will rise.");
			}
			return null;
		}
		if (_container == null)
		{
			_container = new GameObject("EL_HelThrallContainer");
			_container.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(_container);
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, _container.transform);
		gameObject.name = "EL_HelThrall";
		Character component = gameObject.GetComponent<Character>();
		if (component != null)
		{
			component.m_name = "$mod_epicloot_hel_thrall";
		}
		Tameable component2 = gameObject.GetComponent<Tameable>();
		if (component2 != null)
		{
			component2.m_randomStartingName = new List<string>();
		}
		ZNetView component3 = gameObject.GetComponent<ZNetView>();
		if (component3 != null)
		{
			component3.m_persistent = false;
		}
		CharacterDrop[] componentsInChildren = gameObject.GetComponentsInChildren<CharacterDrop>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		(gameObject.GetComponent<CharacterTimedDestruction>() ?? gameObject.AddComponent<CharacterTimedDestruction>()).m_triggerOnAwake = false;
		return gameObject;
	}
}
