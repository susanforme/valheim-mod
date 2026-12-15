using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DreadRifts.Core;
using HarmonyLib;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class RiftActor : MonoBehaviour
{
	[HarmonyPatch(typeof(Character), "Awake")]
	private static class Attach
	{
		private static void Postfix(Character __instance)
		{
			if (__instance.IsPlayer() || !Plugin.Instance)
			{
				return;
			}
			ZNetView component = __instance.GetComponent<ZNetView>();
			if (!component || !component.IsValid())
			{
				return;
			}
			ZDO zDO = component.GetZDO();
			if (zDO.GetString("dr_run").Length == 0 && zDO.GetString("dr_gate").Length == 0)
			{
				if (spawnOrigin == null || !component.IsOwner())
				{
					return;
				}
				RunState runState = spawnOrigin.Resolve();
				if (runState == null)
				{
					return;
				}
				zDO.Set("dr_run", runState.Id);
				zDO.Set("dr_actor", "summon:" + RiftWire.Identity(zDO));
				zDO.Set("dr_stage", runState.Stage);
				zDO.Set("dr_floor", runState.Level);
				zDO.Set("dr_attempt", runState.Attempt);
				zDO.Set("dr_damage", StageCatalog.DamageFactor(runState.Difficulty));
				zDO.Set("dr_health", StageCatalog.HealthFactor(runState.Difficulty));
				zDO.Persistent = true;
			}
			if (!__instance.GetComponent<RiftActor>())
			{
				__instance.gameObject.AddComponent<RiftActor>();
			}
			__instance.enabled = true;
		}
	}

	private sealed class DeathScope
	{
		public RiftSpawnContext Spawn;
		public RiftSpawnContext Loot;
	}

	[HarmonyPatch(typeof(Character), "OnDeath")]
	private static class Death
	{
		private static bool Prefix(Character __instance, out DeathScope __state)
		{
			__state = new DeathScope
			{
				Spawn = spawnOrigin,
				Loot = RiftLootDrop.Origin
			};
			RiftActor component = __instance.GetComponent<RiftActor>();
			if ((bool)component && component.DeferDeath())
			{
				return false;
			}
			spawnOrigin = Origin(__instance);
			RiftLootDrop.Origin = (((bool)component && component.approvedDeath) ? spawnOrigin : null);
			return true;
		}

		private static Exception Finalizer(Exception __exception, DeathScope __state)
		{
			if (__state != null)
			{
				spawnOrigin = __state.Spawn;
				RiftLootDrop.Origin = __state.Loot;
			}
			return __exception;
		}
	}

	[HarmonyPatch(typeof(Projectile), "Awake")]
	private static class RememberDeathProjectile
	{
		private static void Postfix(Projectile __instance)
		{
			RiftSpawnSource.Remember(__instance, spawnOrigin);
		}
	}

	[HarmonyPatch(typeof(Projectile), "Setup")]
	private static class RememberAttackProjectile
	{
		private static void Prefix(Projectile __instance, Character owner)
		{
			RiftSpawnSource.Remember(__instance, Origin(owner) ?? spawnOrigin);
		}
	}

	[HarmonyPatch(typeof(SpawnAbility), "Awake")]
	private static class RememberSpawnAbility
	{
		private static void Prefix(SpawnAbility __instance)
		{
			RiftSpawnSource.Remember(__instance, spawnOrigin);
		}
	}

	[HarmonyPatch(typeof(Projectile), "SpawnOnHit")]
	private static class ProjectileSummons
	{
		private static void Prefix(Projectile __instance, out RiftSpawnContext __state)
		{
			__state = spawnOrigin;
			spawnOrigin = Origin((Character)AccessTools.Field(typeof(Projectile), "m_owner").GetValue(__instance)) ?? RiftSpawnSource.Read(__instance) ?? spawnOrigin;
		}

		private static Exception Finalizer(Exception __exception, RiftSpawnContext __state)
		{
			spawnOrigin = __state;
			return __exception;
		}
	}

	[HarmonyPatch(typeof(Attack), "SpawnOnHit")]
	private static class AttackSummons
	{
		private static void Prefix(Attack __instance, out RiftSpawnContext __state)
		{
			__state = spawnOrigin;
			spawnOrigin = Origin((Character)AccessTools.Field(typeof(Attack), "m_character").GetValue(__instance));
		}

		private static Exception Finalizer(Exception __exception, RiftSpawnContext __state)
		{
			spawnOrigin = __state;
			return __exception;
		}
	}

	[HarmonyPatch(typeof(Attack), "SpawnOnHitTerrain")]
	private static class TerrainSummons
	{
		private static void Prefix(Character character, out RiftSpawnContext __state)
		{
			__state = spawnOrigin;
			spawnOrigin = Origin(character);
		}

		private static Exception Finalizer(Exception __exception, RiftSpawnContext __state)
		{
			spawnOrigin = __state;
			return __exception;
		}
	}

	[HarmonyPatch(typeof(SpawnAbility), "Spawn")]
	private static class AbilitySummons
	{
		private static void Postfix(SpawnAbility __instance, ref IEnumerator __result)
		{
			RiftSpawnContext riftSpawnContext = Origin((Character)AccessTools.Field(typeof(SpawnAbility), "m_owner").GetValue(__instance)) ?? RiftSpawnSource.Read(__instance) ?? spawnOrigin;
			if (riftSpawnContext != null)
			{
				__result = WithOrigin(__result, riftSpawnContext);
			}
		}

		private static IEnumerator WithOrigin(IEnumerator routine, RiftSpawnContext origin)
		{
			while (true)
			{
				if (origin.Resolve() == null)
				{
					(routine as IDisposable)?.Dispose();
					break;
				}
				RiftSpawnContext spawnOrigin = RiftActor.spawnOrigin;
				bool flag;
				object obj;
				try
				{
					RiftActor.spawnOrigin = origin;
					flag = routine.MoveNext();
					obj = (flag ? routine.Current : null);
				}
				finally
				{
					RiftActor.spawnOrigin = spawnOrigin;
				}
				if (!flag)
				{
					break;
				}
				yield return obj;
			}
		}
	}

	[HarmonyPatch(typeof(Character), "RPC_Damage")]
	private static class Damage
	{
		private static void Prefix(HitData hit)
		{
			Character attacker = hit.GetAttacker();
			RiftActor riftActor = (attacker ? attacker.GetComponent<RiftActor>() : null);
			if ((bool)riftActor)
			{
				hit.ApplyModifier(riftActor.DamageFactor);
			}
		}
	}

	[HarmonyPatch(typeof(MonsterAI), "UpdateTarget")]
	private static class AltarTarget
	{
		private static void Postfix(MonsterAI __instance)
		{
			RiftActor component = __instance.GetComponent<RiftActor>();
			if (!component || !component.View || !component.View.IsValid() || !component.View.IsOwner() || !component.View.GetZDO().GetBool("dr_altar"))
			{
				return;
			}
			RunState state = component.State;
			if (state != null && state.Phase == RunPhase.Combat && !(state.AltarHealth <= 0f))
			{
				ArenaRuntime arenaRuntime = ArenaRuntime.Find(state.Id, component.transform.position);
				if (arenaRuntime != null && (bool)arenaRuntime.AltarTarget)
				{
					AccessTools.Field(typeof(MonsterAI), "m_targetStatic").SetValue(__instance, arenaRuntime.AltarTarget);
					AccessTools.Field(typeof(MonsterAI), "m_targetCreature").SetValue(__instance, null);
				}
			}
		}
	}

	[HarmonyPatch(typeof(BaseAI), "UpdateAI")]
	private static class PausedAI
	{
		private static bool Prefix(BaseAI __instance, ref bool __result)
		{
			RiftActor component = __instance.GetComponent<RiftActor>();
			if (!component || !component.Paused)
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(ItemDrop), "Load")]
	private static class KeyBinding
	{
		private static void Postfix(ItemDrop __instance)
		{
			ZNetView component = __instance.GetComponent<ZNetView>();
			if ((bool)component && component.IsValid())
			{
				string text = component.GetZDO().GetString("dr_key_gate");
				if (text.Length != 0)
				{
					__instance.m_itemData.m_customData["dreadrifts.gate"] = text;
					__instance.m_itemData.m_customData["dreadrifts.grant"] = component.GetZDO().GetString("dr_key_grant");
				}
			}
		}
	}

	[ThreadStatic]
	private static RiftSpawnContext spawnOrigin;
	private static readonly List<RiftActor> live = new List<RiftActor>();
	public ZNetView View;
	private Character character;
	private BaseAI ai;
	private bool initialized;
	private bool awaitingDeath;
	private bool approvedDeath;
	private float nextTick;
	private Rigidbody body;
	private bool frozen;
	public string RunId
	{
		get
		{
			if (!View || !View.IsValid())
			{
				return "";
			}
			return View.GetZDO().GetString("dr_run");
		}
	}

	public string ActorId
	{
		get
		{
			if (!View || !View.IsValid())
			{
				return "";
			}
			return View.GetZDO().GetString("dr_actor");
		}
	}

	public float DamageFactor
	{
		get
		{
			if (!View || !View.IsValid())
			{
				return 1f;
			}
			return View.GetZDO().GetFloat("dr_damage", 1f);
		}
	}

	private RunState State
	{
		get
		{
			RunState runState = Plugin.Instance.Server.FindRun(RunId);
			if (runState == null)
			{
				if (!(Plugin.Instance.Client.Run?.Id == RunId))
				{
					return null;
				}
				runState = Plugin.Instance.Client.Run;
			}
			return runState;
		}
	}

	private bool Paused
	{
		get
		{
			if (RunId.Length > 0)
			{
				if (State != null && State.Phase != RunPhase.Paused && State.HasCheckpoint)
				{
					ArenaSite arenaSite = ArenaSites.Current(State);
					if (arenaSite == null)
					{
						return true;
					}
					return !arenaSite.Ready;
				}
				return true;
			}
			return false;
		}
	}

	private void Awake()
	{
		View = GetComponent<ZNetView>();
		character = GetComponent<Character>();
		ai = GetComponent<BaseAI>();
		body = GetComponent<Rigidbody>();
		live.Add(this);
	}

	private void OnDestroy()
	{
		live.Remove(this);
	}

	private void Start()
	{
		if ((bool)character && (bool)View && View.IsValid())
		{
			character.enabled = true;
			Initialize();
		}
	}

	private void Initialize()
	{
		if (initialized || !character || !View || !View.IsValid())
		{
			return;
		}
		character.enabled = true;
		character.m_defeatSetGlobalKey = "";
		character.m_dreamCinematic = "";
		character.m_bossEvent = "";
		character.m_group = "DreadRifts";
		character.m_faction = Character.Faction.Boss;
		character.m_tolerateFire = true;
		character.m_tolerateSmoke = true;
		if (RunId.Length > 0 && View.GetZDO().GetInt(ZDOVars.s_level, 1) > 1)
		{
			character.m_name = "⟦dr_text_224⟧" + character.m_name;
			Light light = gameObject.AddComponent<Light>();
			light.color = new Color(0.64f, 0.3f, 1f);
			light.range = 2.2f;
			light.intensity = 0.7f;
			gameObject.AddComponent<RiftEffects>();
		}
		if (View.GetZDO().GetString("dr_gate").Length > 0)
		{
			CharacterDrop component = GetComponent<CharacterDrop>();
			if ((bool)component)
			{
				component.m_drops = new List<CharacterDrop.Drop>();
				component.SetDropsEnabled(enabled: false);
			}
		}
		if ((bool)ai)
		{
			string[] array = new string[2] { "m_despawnInDay", "m_eventCreature" };
			foreach (string text in array)
			{
				FieldInfo fieldInfo = AccessTools.Field(ai.GetType(), text);
				if (fieldInfo != null && fieldInfo.FieldType == typeof(bool))
				{
					fieldInfo.SetValue(ai, false);
				}
			}
			ai.SetHuntPlayer(hunt: true);
		}
		HashSet<string> phases = new HashSet<string> { "FrozenKing_p2", "FrozenKing_p3" };
		character.m_deathEffects = new EffectList
		{
			m_effectPrefabs = character.m_deathEffects.m_effectPrefabs.Where((EffectList.EffectData x) => !x.m_prefab || !phases.Contains(x.m_prefab.name)).ToArray()
		};
		initialized = true;
	}

	private void Update()
	{
		if (!View || !View.IsValid())
		{
			return;
		}
		if (!initialized)
		{
			Initialize();
		}
		if (!View.IsOwner())
		{
			return;
		}
		if (RunId.Length > 0)
		{
			_ = State;
			bool paused = Paused;
			if ((bool)body && frozen != paused)
			{
				body.isKinematic = paused;
				frozen = paused;
			}
			if (paused)
			{
				return;
			}
		}
		if (Time.unscaledTime < nextTick)
		{
			return;
		}
		nextTick = Time.unscaledTime + 1f;
		ZDO zDO = View.GetZDO();
		if (!zDO.GetBool("dr_initialized"))
		{
			float num = ((zDO.GetPrefab() == "FrozenKing_p2".GetStableHashCode()) ? 1f : zDO.GetFloat("dr_health", 1f));
			float num2 = character.GetMaxHealth() * num;
			float num3 = character.GetHealth() / Math.Max(1f, character.GetMaxHealth());
			character.SetMaxHealth(num2);
			character.SetHealth(num2 * num3);
			zDO.Set("dr_initialized", value: true);
		}
		if (RunId.Length > 0)
		{
			RunState state = State;
			ArenaRuntime arenaRuntime = ArenaRuntime.Find(RunId, transform.position);
			if (state != null && arenaRuntime == null && state.HasCheckpoint)
			{
				if (ArenaRuntime.TryEnsure(state, out var arena))
				{
					Vector3 position = arena.SpawnPoint(0);
					transform.position = position;
					if ((bool)body)
					{
						body.position = position;
						body.linearVelocity = Vector3.zero;
					}
				}
				return;
			}
			if (state != null && !state.Enemies.Any((EnemyRecord x) => x.Id == ActorId))
			{
				if (arenaRuntime == null || !arenaRuntime.Geometry.Contains(zDO.GetPosition()))
				{
					return;
				}
				Plugin.Instance.Wire.Request(new RiftRequest
				{
					Command = "adopt",
					RunId = RunId,
					ActorId = ActorId,
					NetworkId = RiftWire.Identity(zDO)
				});
				if (!state.Enemies.Any((EnemyRecord x) => x.Id == ActorId))
				{
					return;
				}
			}
		}
		if (awaitingDeath)
		{
			Plugin.Instance.Wire.Request(new RiftRequest
			{
				Command = "actor_dead",
				RunId = RunId,
				ActorId = ActorId,
				NetworkId = RiftWire.Identity(zDO),
				Number = ((zDO.GetString("dr_gate").Length > 0) ? zDO.GetInt("dr_generation") : zDO.GetInt("dr_phase")),
				GateId = zDO.GetString("dr_gate")
			});
		}
		else if (!(character.GetHealth() <= 0f) && ai is MonsterAI monsterAI)
		{
			if (monsterAI.m_sleeping)
			{
				AccessTools.Method(typeof(MonsterAI), "Wakeup").Invoke(monsterAI, null);
			}
			monsterAI.SetHuntPlayer(hunt: true);
			monsterAI.Alert();
		}
	}

	public static void Acknowledge(string networkId)
	{
		RiftActor riftActor = live.FirstOrDefault((RiftActor x) => (bool)x && (bool)x.View && x.View.IsValid() && RiftWire.Identity(x.View.GetZDO()) == networkId);
		if ((bool)riftActor && riftActor.View.IsOwner() && riftActor.awaitingDeath && !riftActor.approvedDeath)
		{
			riftActor.approvedDeath = true;
			riftActor.character.OnDeath();
		}
	}

	private bool DeferDeath()
	{
		if (approvedDeath || !View || !View.IsValid() || !View.IsOwner())
		{
			return false;
		}
		awaitingDeath = true;
		nextTick = 0f;
		return true;
	}

	private static RiftSpawnContext Origin(Character character)
	{
		return RiftSpawnContext.FromActor(character);
	}
}
