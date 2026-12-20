using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using EpicLoot.Config;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using StarLevelSystem;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class SpiritAnimal
{
	private enum State
	{
		Idle,
		Active,
		Returning
	}

	[HarmonyPatch(typeof(Minimap), "SaveMapData")]
	private static class Minimap_SaveMapData_Patch
	{
		[HarmonyPrefix]
		private static bool Prefix()
		{
			return !SkipMapSave;
		}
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
			if (character == null || character != Player.m_localPlayer || _popupOpen)
			{
				return;
			}
			KeyCode key = Bound(ELConfig.SpiritAnimalKey);
			KeyCode keyCode = Bound(ELConfig.SpiritAnimalGamepadButton);
			bool flag = KeyHeld(key);
			bool flag2 = SetAbilityKeys.GamepadButtonHeld(character, keyCode);
			if ((flag || flag2) && CanUseBindKey(character) && !(GetHoveredCreature(character) == null))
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
	}

	[HarmonyPatch(typeof(Player), "TakeInput")]
	private static class Player_TakeInput_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(ref bool __result)
		{
			if (_popupOpen)
			{
				if (UnifiedPopup.IsVisible())
				{
					__result = false;
					return;
				}
				_popupOpen = false;
				_bindTarget = null;
			}
		}
	}

	[HarmonyPatch(typeof(PlayerController), "TakeInput")]
	private static class PlayerController_TakeInput_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(ref bool __result)
		{
			if (_popupOpen && UnifiedPopup.IsVisible())
			{
				__result = false;
			}
		}
	}

	[HarmonyPatch(typeof(UnifiedPopup), "LateUpdate")]
	private static class UnifiedPopup_LateUpdate_Patch
	{
		[HarmonyPostfix]
		private static void Postfix()
		{
			if (_popupOpen && UnifiedPopup.IsVisible() && (ZInput.GetKeyDown(KeyCode.Escape, logWarning: false) || ZInput.GetButtonDown("JoyButtonB")))
			{
				OnPopupNo();
			}
		}
	}

	[HarmonyPatch(typeof(Player), "RPC_OnTargeted")]
	private static class Player_RPC_OnTargeted_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance, bool alerted)
		{
			if (alerted && __instance == Player.m_localPlayer)
			{
				PingCombat();
			}
		}
	}

	[HarmonyPatch(typeof(Character), "Awake")]
	private static class Character_Awake_Patch
	{
		[HarmonyPriority(200)]
		[HarmonyPostfix]
		private static void Postfix(Character __instance)
		{
			if (!(__instance is Player) && IsSpirit(__instance))
			{
				LevelEffects[] componentsInChildren = __instance.GetComponentsInChildren<LevelEffects>(includeInactive: true);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].m_mainRender = null;
				}
				__instance.m_defeatSetGlobalKey = "";
				if (__instance.GetComponent<SpiritAnimalVisual>() == null)
				{
					__instance.gameObject.AddComponent<SpiritAnimalVisual>();
				}
			}
		}
	}

	[HarmonyPatch(typeof(Character), "CheckDeath")]
	private static class Character_CheckDeath_Patch
	{
		private static bool _logged;

		[HarmonyPrefix]
		private static bool Prefix(Character __instance)
		{
			if (!SpiritAnimalVisual.IsSpiritInstance(__instance) || __instance.IsDead() || __instance.GetHealth() > 0f)
			{
				return true;
			}
			if (!_logged)
			{
				_logged = true;
				EpicLoot.Log("[SpiritAnimal] a spirit fell and faded instead of dying.");
			}
			__instance.m_isDead = true;
			OnSpiritKilled(__instance);
			return false;
		}
	}

	[HarmonyPatch(typeof(Character), "GetHoverText")]
	private static class Character_GetHoverText_Patch
	{
		private const float RecheckInterval = 0.25f;

		private static Character _checked;

		private static float _recheckAt;

		private static bool _canBind;

		[HarmonyPostfix]
		private static void Postfix(Character __instance, ref string __result)
		{
			if (__instance is Player)
			{
				return;
			}
			ZNetView nview = __instance.m_nview;
			if (nview == null || !nview.IsValid())
			{
				return;
			}
			long num = nview.GetZDO().GetLong(ExpireHash, 0L);
			if (num != 0L)
			{
				double num2 = Math.Max(0.0, (double)(num - ZNet.instance.GetTime().Ticks) / 10000000.0);
				__result = __result + "\n" + Format("$mod_epicloot_spiritanimal_spirit_hover", Mathf.CeilToInt((float)num2));
				return;
			}
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null) && !BindKeysUnbound() && __instance.IsTamed() && localPlayer.HasActiveMagicEffect(MagicEffectType.SpiritAnimal, out var _) && CanBindHovered(localPlayer, __instance))
			{
				__result = __result + "\n[<color=yellow><b>" + KeyLabel() + "</b></color>] " + Localize("$mod_epicloot_spiritanimal_bind_hint");
			}
		}

		private static bool CanBindHovered(Player player, Character target)
		{
			if (target != _checked || Time.time >= _recheckAt)
			{
				_checked = target;
				_recheckAt = Time.time + 0.25f;
				_canBind = GetRefusal(player, target) == null;
			}
			return _canBind;
		}
	}

	[HarmonyPatch(typeof(Tameable), "Interact")]
	private static class Tameable_Interact_Patch
	{
		[HarmonyPrefix]
		private static bool Prefix(Tameable __instance, Humanoid user, bool alt, ref bool __result)
		{
			Character character = __instance.m_character;
			if (!IsSpirit(character))
			{
				return true;
			}
			long num = character.m_nview.GetZDO().GetLong(OwnerHash, 0L);
			if (alt || !(user is Player player) || player.GetPlayerID() != num)
			{
				__result = false;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Tameable), "UseItem")]
	private static class Tameable_UseItem_Patch
	{
		[HarmonyPrefix]
		private static bool Prefix(Tameable __instance, ref bool __result)
		{
			if (!IsSpirit(__instance.m_character))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	internal sealed class SpiritRecord
	{
		private const int Version = 1;

		public int PrefabHash;

		public string PrefabName = "";

		public int Level = 1;

		public string NameToken = "";

		public string TamedName = "";

		private readonly List<KeyValuePair<int, float>> _floats = new List<KeyValuePair<int, float>>();

		private readonly List<KeyValuePair<int, Vector3>> _vec3s = new List<KeyValuePair<int, Vector3>>();

		private readonly List<KeyValuePair<int, Quaternion>> _quats = new List<KeyValuePair<int, Quaternion>>();

		private readonly List<KeyValuePair<int, int>> _ints = new List<KeyValuePair<int, int>>();

		private readonly List<KeyValuePair<int, long>> _longs = new List<KeyValuePair<int, long>>();

		private readonly List<KeyValuePair<int, string>> _strings = new List<KeyValuePair<int, string>>();

		private readonly List<KeyValuePair<int, byte[]>> _bytes = new List<KeyValuePair<int, byte[]>>();

		private static HashSet<int> _blocked;

		private static readonly string[] BlockedNames = new string[101]
		{
			"health", "max_health", "Attackers", "Modifiers", "cheated", "cheatedQueued", "bosscount", "dead", "dodgeinv", "IsBlocking",
			"HitDir", "HitPoint", "InitVel", "lastAttack", "seAttrib", "stamina", "eitr", "adrenaline", "alert", "aggravated",
			"huntplayer", "haveTarget", "patrol", "patrolPoint", "patrolSpawnPoint", "spawnpoint", "SpawnPoint", "ShownAlertMessage", "targetHear", "targetSee",
			"LookTarget", "LookDir", "lastWorldTime", "inWater", "landed", "DebugFly", "emote", "emoteID", "emote_oneshot", "inBed",
			"TameTimeLeft", "TameLastFeeding", "lovePoints", "pregnant", "MaxInstances", "RandomSkillFactor", "HaveSaddle", "user", "RideSpeed", "attachJoint",
			"relPos", "relRot", "alive_time", "timeOfDeath", "SpawnTime", "spawn_time", "lastTime", "autoDespawn", "items", "addedDefaultItems",
			"drops", "item", "0_item", "item0", "level", "tamed", "sleeping", "DespawnInDay", "EventCreature", "follow",
			"el-msd", "el-sd", "el-hh", "el-prs", "el-lky", "el-lky-rolls", "epic loot executioner multiplier", "epic loot modify stagger damage", "el-spirit", "el-spirit-exp",
			"el-spirit-str", "BountyID", "BountyData", "BountyTarget", "MonsterID", "IsAdd", "BountyTargetName", "SLS_LOC_OWNER", "SLS_SPAWNER", "SLS_SPAWNER_POS",
			"SLS_SUMMONED", "SLS_NEM_PIN", "SLS_NEM_SCORE", "SLS_NEM_SCOREDATA", "SLS_NEM_BOSS", "SLS_RAIDS_ACTIVE", "SLS_PHASE_LVL", "SLS_CUSTOM_LOOT", "SLS_MULT", "SLS_EXTMGD",
			"SLS_NOSLEEP"
		};

		public string DisplayName
		{
			get
			{
				if (string.IsNullOrEmpty(TamedName))
				{
					return Localize(NameToken);
				}
				return TamedName;
			}
		}

		private static HashSet<int> Blocked
		{
			get
			{
				if (_blocked != null)
				{
					return _blocked;
				}
				HashSet<int> hashSet = new HashSet<int>(ZDOVars.s_sessionHashes);
				string[] blockedNames = BlockedNames;
				foreach (string str in blockedNames)
				{
					hashSet.Add(str.GetStableHashCode());
				}
				hashSet.Add(ZDOVars.s_spawnTime);
				KeyValuePair<int, int>[] array = new KeyValuePair<int, int>[6]
				{
					ZDOVars.s_zdoidUser,
					ZDOVars.s_zdoidRodOwner,
					ZDOVars.s_sessionCatchID,
					ZDOVars.s_toRemoveTarget,
					ZDOVars.s_toRemoveSpawnID,
					ZDOVars.s_toRemoveParentID
				};
				for (int i = 0; i < array.Length; i++)
				{
					KeyValuePair<int, int> keyValuePair = array[i];
					hashSet.Add(keyValuePair.Key);
					hashSet.Add(keyValuePair.Value);
				}
				return _blocked = hashSet;
			}
		}

		public bool TryGetVec3(int hash, out Vector3 value)
		{
			foreach (KeyValuePair<int, Vector3> vec in _vec3s)
			{
				if (vec.Key == hash)
				{
					value = vec.Value;
					return true;
				}
			}
			value = Vector3.zero;
			return false;
		}

		public static SpiritRecord Capture(Character target)
		{
			ZDO zDO = target.m_nview.GetZDO();
			SpiritRecord spiritRecord = new SpiritRecord
			{
				PrefabHash = zDO.GetPrefab(),
				PrefabName = Utils.GetPrefabName(target.gameObject),
				Level = Mathf.Max(1, target.GetLevel()),
				NameToken = (target.m_name ?? ""),
				TamedName = zDO.GetString(ZDOVars.s_tamedName)
			};
			HashSet<int> hashSet = new HashSet<int>(Blocked);
			hashSet.UnionWith(ZDOExtraData.s_sessionOnly);
			ZSyncAnimation component = target.GetComponent<ZSyncAnimation>();
			if (component != null)
			{
				int[][] array = new int[3][] { component.m_boolHashes, component.m_floatHashes, component.m_intHashes };
				foreach (int[] array2 in array)
				{
					if (array2 != null)
					{
						int[] array3 = array2;
						foreach (int num in array3)
						{
							hashSet.Add(438569 + num);
						}
					}
				}
			}
			// GetData returns lists in older game references and indexed structs in Valheim 1.0.
			object[] data = { zDO.m_uid, null, null, null, null, null, null, null, null };
			AccessTools.Method(typeof(ZDOExtraData), "GetData").Invoke(null, data);
			Copy(data[1], spiritRecord._floats, hashSet);
			Copy(data[2], spiritRecord._vec3s, hashSet);
			Copy(data[3], spiritRecord._quats, hashSet);
			Copy(data[4], spiritRecord._ints, hashSet);
			Copy(data[5], spiritRecord._longs, hashSet);
			Copy(data[6], spiritRecord._strings, hashSet);
			Copy(data[7], spiritRecord._bytes, hashSet);
			return spiritRecord;
		}

		internal static void Warmup()
		{
			SpiritRecord spiritRecord = new SpiritRecord();
			HashSet<int> blocked = Blocked;
			Copy(default, spiritRecord._floats, blocked);
			Copy(default, spiritRecord._vec3s, blocked);
			Copy(default, spiritRecord._quats, blocked);
			Copy(default, spiritRecord._ints, blocked);
			Copy(default, spiritRecord._longs, blocked);
			Copy(default, spiritRecord._strings, blocked);
			Copy(default, spiritRecord._bytes, blocked);
			TryParse(spiritRecord.Serialize(), out var _);
		}

		private static void Copy<T>(object source, List<KeyValuePair<int, T>> target, HashSet<int> skip)
		{
			if (source == null) return;
			var type = source.GetType();
			int count = (int)type.GetProperty("Count").GetValue(source);
			var indexer = type.GetProperty("Item");
			for (int i = 0; i < count; i++)
			{
				var item = (KeyValuePair<int, T>)indexer.GetValue(source, new object[] { i });
				if (!skip.Contains(item.Key))
				{
					target.Add(item);
				}
			}
		}

		public void WriteTo(ZDO zdo)
		{
			foreach (KeyValuePair<int, float> @float in _floats)
			{
				zdo.Set(@float.Key, @float.Value);
			}
			foreach (KeyValuePair<int, Vector3> vec in _vec3s)
			{
				zdo.Set(vec.Key, vec.Value);
			}
			foreach (KeyValuePair<int, Quaternion> quat in _quats)
			{
				zdo.Set(quat.Key, quat.Value);
			}
			foreach (KeyValuePair<int, int> @int in _ints)
			{
				zdo.Set(@int.Key, @int.Value);
			}
			foreach (KeyValuePair<int, long> @long in _longs)
			{
				zdo.Set(@long.Key, @long.Value);
			}
			foreach (KeyValuePair<int, string> @string in _strings)
			{
				zdo.Set(@string.Key, @string.Value ?? "");
			}
			foreach (KeyValuePair<int, byte[]> @byte in _bytes)
			{
				zdo.Set(@byte.Key, @byte.Value ?? Array.Empty<byte>());
			}
		}

		public string Serialize()
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write(1);
			zPackage.Write(PrefabHash);
			zPackage.Write(PrefabName ?? "");
			zPackage.Write(Level);
			zPackage.Write(NameToken ?? "");
			zPackage.Write(TamedName ?? "");
			WriteList(zPackage, _floats, (ZPackage p, float v) =>
			{
				p.Write(v);
			});
			WriteList(zPackage, _vec3s, (ZPackage p, Vector3 v) =>
			{
				p.Write(v);
			});
			WriteList(zPackage, _quats, (ZPackage p, Quaternion v) =>
			{
				p.Write(v);
			});
			WriteList(zPackage, _ints, (ZPackage p, int v) =>
			{
				p.Write(v);
			});
			WriteList(zPackage, _longs, (ZPackage p, long v) =>
			{
				p.Write(v);
			});
			WriteList(zPackage, _strings, (ZPackage p, string v) =>
			{
				p.Write(v ?? "");
			});
			WriteList(zPackage, _bytes, (ZPackage p, byte[] v) =>
			{
				p.Write(v ?? Array.Empty<byte>());
			});
			return zPackage.GetBase64();
		}

		public static bool TryParse(string text, out SpiritRecord record)
		{
			record = null;
			try
			{
				ZPackage zPackage = new ZPackage(text);
				if (zPackage.ReadInt() != 1)
				{
					return false;
				}
				SpiritRecord spiritRecord = new SpiritRecord
				{
					PrefabHash = zPackage.ReadInt(),
					PrefabName = zPackage.ReadString(),
					Level = zPackage.ReadInt(),
					NameToken = zPackage.ReadString(),
					TamedName = zPackage.ReadString()
				};
				ReadList(zPackage, spiritRecord._floats, (ZPackage p) => p.ReadSingle());
				ReadList(zPackage, spiritRecord._vec3s, (ZPackage p) => p.ReadVector3());
				ReadList(zPackage, spiritRecord._quats, (ZPackage p) => p.ReadQuaternion());
				ReadList(zPackage, spiritRecord._ints, (ZPackage p) => p.ReadInt());
				ReadList(zPackage, spiritRecord._longs, (ZPackage p) => p.ReadLong());
				ReadList(zPackage, spiritRecord._strings, (ZPackage p) => p.ReadString());
				ReadList(zPackage, spiritRecord._bytes, (ZPackage p) => p.ReadByteArray());
				record = spiritRecord;
				return true;
			}
			catch (Exception)
			{
				return false;
			}
		}

		private static void WriteList<T>(ZPackage pkg, List<KeyValuePair<int, T>> list, Action<ZPackage, T> write)
		{
			pkg.Write(list.Count);
			foreach (KeyValuePair<int, T> item in list)
			{
				pkg.Write(item.Key);
				write(pkg, item.Value);
			}
		}

		private static void ReadList<T>(ZPackage pkg, List<KeyValuePair<int, T>> list, Func<ZPackage, T> read)
		{
			int num = pkg.ReadInt();
			if (num < 0 || num > 100000)
			{
				throw new FormatException("bad count");
			}
			for (int i = 0; i < num; i++)
			{
				int key = pkg.ReadInt();
				list.Add(new KeyValuePair<int, T>(key, read(pkg)));
			}
		}
	}

	public const float DefaultLifetime = 120f;

	public const float DefaultReturnDelay = 30f;

	public const float DefaultCombatTimeout = 10f;

	public const float DefaultLeashDistance = 60f;

	private const string LifetimeKey = "Lifetime";

	private const string ReturnDelayKey = "ReturnDelay";

	private const string CombatTimeoutKey = "CombatTimeout";

	private const string LeashDistanceKey = "LeashDistance";

	internal static readonly string RecordKey = "randyknapp.mods.epicloot+SpiritAnimal";

	internal static readonly int OwnerHash = "el-spirit".GetStableHashCode();

	internal static readonly int ExpireHash = "el-spirit-exp".GetStableHashCode();

	private static readonly int StrengthHash = "el-spirit-str".GetStableHashCode();

	private static readonly int SlsSpawnMultHash = "SLS_MULT".GetStableHashCode();

	private static readonly int SlsSpawnManagedHash = "SLS_EXTMGD".GetStableHashCode();

	private static readonly int SlsNoSleepHash = "SLS_NOSLEEP".GetStableHashCode();

	internal static readonly int SlsSizeHash = "SLS_SIZE".GetStableHashCode();

	private const string IconItem = "StaffSpiritCaller";

	private static readonly string[] SummonFx = new string[1] { "fx_summon_spirit_spawn" };

	private static readonly string[] FadeFx = new string[2] { "vfx_ghost_death", "sfx_ghost_death" };

	private const float MaxWaterDepth = 1.2f;

	private const float FlyerLift = 2f;

	private const float SpawnRayUp = 2f;

	private const float SpawnRayLength = 6f;

	private const float NoSpotRetryDelay = 2f;

	private const float VanishedRetryDelay = 3f;

	private static Player _owner;

	private static State _state;

	private static Character _spirit;

	private static float _spiritValue = 100f;

	private static float _expireAt;

	private static float _returnAt;

	private static float _lastCombat = float.NegativeInfinity;

	private static bool _popupOpen;

	private static Character _bindTarget;

	private static bool _summonFxPending;

	private static bool _profileSavePending;

	private static string _recordSource;

	private static SpiritRecord _record;

	private static bool _recordUnreadable;

	private static bool _problemMessaged;

	private static bool _slsUnusable;

	private static bool _missingFxLogged;

	private static bool _iconMissingLogged;

	private const string LifeIndicatorName = "EL_SpiritAnimal";

	private const string ReturnIndicatorName = "EL_SpiritAnimalReturning";

	private static StatusEffect _lifeIndicator;

	private static StatusEffect _returnIndicator;

	private static int _groundMask;

	private static int _blockMask;

	private static int _sightMask;

	private static readonly Collider[] OverlapHits = new Collider[16];

	private static bool SkipMapSave;

	private static readonly float[] SpawnAngles = new float[9] { 150f, -150f, 120f, -120f, 180f, 90f, -90f, 60f, -60f };

	private static float Lifetime => EffectConfig.GetClamped(MagicEffectType.SpiritAnimal, "Lifetime", 120f, 10f, 600f);

	private static float ReturnDelay => EffectConfig.GetClamped(MagicEffectType.SpiritAnimal, "ReturnDelay", 30f, 1f, 600f);

	private static float CombatTimeout => EffectConfig.GetClamped(MagicEffectType.SpiritAnimal, "CombatTimeout", 10f, 2f, 60f);

	private static float LeashDistance => EffectConfig.GetClamped(MagicEffectType.SpiritAnimal, "LeashDistance", 60f, 20f, 200f);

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

	private static int SightMask
	{
		get
		{
			if (_sightMask == 0)
			{
				return _sightMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
			}
			return _sightMask;
		}
	}

	private static bool InCombat => Time.time - _lastCombat < CombatTimeout;

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.SpiritAnimal, (float value) => new object[3] { value, Lifetime, ReturnDelay });
	}

	internal static bool IsSpirit(Character character)
	{
		ZNetView zNetView = ((character != null) ? character.m_nview : null);
		if (zNetView != null && zNetView.IsValid())
		{
			return zNetView.GetZDO().GetLong(OwnerHash, 0L) != 0;
		}
		return false;
	}

	internal static bool IsTracked(Character character)
	{
		if (character != null)
		{
			return character == _spirit;
		}
		return false;
	}

	private static void PingCombat()
	{
		_lastCombat = Time.time;
	}

	private static string Localize(string token)
	{
		return Localization.instance.Localize(token);
	}

	private static string Format(string token, params object[] args)
	{
		string text = Localize(token);
		try
		{
			return string.Format(text, args);
		}
		catch (FormatException)
		{
			return text;
		}
	}

	private static void SyncOwner(Player player)
	{
		if (!(_owner == player))
		{
			if (_spirit != null)
			{
				Fade(_spirit);
			}
			_owner = player;
			_state = State.Idle;
			_spirit = null;
			_lastCombat = float.NegativeInfinity;
			_bindTarget = null;
			_summonFxPending = false;
			_profileSavePending = false;
			ClosePopup();
			_recordSource = null;
			_record = null;
			_recordUnreadable = false;
			_problemMessaged = false;
		}
	}

	internal static void WarmupAtLoad(bool drawn)
	{
		SpiritRecord.Warmup();
		SpiritAnimalVisual.ResetCache();
		if (drawn)
		{
			SpiritAnimalVisual.GetBaseMaterial();
		}
	}

	internal static void WarmupForPlayer(Player player, bool drawn)
	{
		SyncOwner(player);
		GetLifeIndicator();
		GetReturnIndicator();
		SpiritRecord record = GetRecord(player, out var _);
		if (drawn && record != null && ZNetScene.instance != null)
		{
			SpiritAnimalVisual.Prewarm(ZNetScene.instance.GetPrefab(record.PrefabHash));
		}
	}

	private static SpiritRecord GetRecord(Player player, out bool unreadable)
	{
		player.m_customData.TryGetValue(RecordKey, out var value);
		if ((object)value != _recordSource)
		{
			_recordSource = value;
			_record = null;
			_recordUnreadable = false;
			_problemMessaged = false;
			if (!string.IsNullOrEmpty(value) && !SpiritRecord.TryParse(value, out _record))
			{
				_recordUnreadable = true;
				EpicLoot.LogWarning("[SpiritAnimal] the saved spirit animal could not be read (a newer or damaged record); it is kept as it is and cannot be summoned or replaced.");
			}
		}
		unreadable = _recordUnreadable;
		return _record;
	}

	private static void SaveRecord(Player player, SpiritRecord record)
	{
		string text = record.Serialize();
		player.m_customData[RecordKey] = text;
		_recordSource = text;
		_record = record;
		_recordUnreadable = false;
		_problemMessaged = false;
	}

	private static void OnLocalPlayerUpdate(Player player)
	{
		SyncOwner(player);
		RunDeferredWork(player);
		if (_popupOpen)
		{
			if (!UnifiedPopup.IsVisible())
			{
				_popupOpen = false;
				_bindTarget = null;
			}
		}
		else
		{
			HandleBindKey(player);
		}
		Tick(player);
	}

	private static void Tick(Player player)
	{
		float time = Time.time;
		switch (_state)
		{
		case State.Active:
		{
			float effectValue;
			if (_spirit == null || _spirit.m_nview == null || !_spirit.m_nview.IsValid())
			{
				_spirit = null;
				_state = State.Returning;
				_returnAt = time + 3f;
				RemoveIndicator(player, _lifeIndicator);
			}
			else if (player.IsDead() || time >= _expireAt || !player.HasActiveMagicEffect(MagicEffectType.SpiritAnimal, out effectValue) || Vector3.Distance(player.transform.position, _spirit.transform.position) > LeashDistance)
			{
				Fade(_spirit);
				_spirit = null;
				_state = State.Idle;
				RemoveIndicator(player, _lifeIndicator);
			}
			break;
		}
		case State.Returning:
			if (time >= _returnAt)
			{
				_state = State.Idle;
			}
			break;
		}
		if (_state == State.Idle && CanSummon(player, out var record, out var prefab, out var value))
		{
			Summon(player, record, prefab, value);
		}
	}

	private static bool CanSummon(Player player, out SpiritRecord record, out GameObject prefab, out float value)
	{
		record = null;
		prefab = null;
		value = 0f;
		if (!InCombat || _popupOpen || player.IsDead() || player.IsTeleporting() || player.InIntro() || player.InCutscene() || player.IsSleeping() || ZNetScene.instance == null || !player.HasActiveMagicEffect(MagicEffectType.SpiritAnimal, out value))
		{
			return false;
		}
		record = GetRecord(player, out var unreadable);
		if (unreadable)
		{
			MessageProblemOnce(player, Localize("$mod_epicloot_spiritanimal_unreadable"));
			return false;
		}
		if (record == null)
		{
			return false;
		}
		prefab = ZNetScene.instance.GetPrefab(record.PrefabHash);
		if (prefab == null || prefab.GetComponent<ZNetView>() == null || prefab.GetComponent<Character>() == null)
		{
			MessageProblemOnce(player, Format("$mod_epicloot_spiritanimal_missing", record.DisplayName));
			return false;
		}
		return true;
	}

	private static void MessageProblemOnce(Player player, string text)
	{
		if (!_problemMessaged)
		{
			_problemMessaged = true;
			player.Message(MessageHud.MessageType.Center, text);
		}
	}

	private static void Summon(Player player, SpiritRecord record, GameObject prefab, float value)
	{
		Character character = null;
		float lifetime = Lifetime;
		try
		{
			if (!TryFindSpawnPoint(player, prefab, record, out var position))
			{
				_state = State.Returning;
				_returnAt = Time.time + 2f;
				return;
			}
			Vector3 forward = player.transform.forward;
			forward.y = 0f;
			Quaternion rotation = ((forward.sqrMagnitude > 0.0001f) ? Quaternion.LookRotation(forward.normalized) : Quaternion.identity);
			character = Spawn(record, prefab, position, rotation, player, value, lifetime);
		}
		catch (Exception arg)
		{
			EpicLoot.LogError($"[SpiritAnimal] summoning '{record.PrefabName}' failed: {arg}");
		}
		if (character == null)
		{
			_state = State.Returning;
			_returnAt = Time.time + 1f;
			return;
		}
		_spirit = character;
		_spiritValue = value;
		_expireAt = Time.time + lifetime;
		_state = State.Active;
		_summonFxPending = true;
		EpicLoot.Log($"[SpiritAnimal] summoned '{record.PrefabName}' (level {record.Level}) at {value}% strength.");
	}

	private static void RunDeferredWork(Player player)
	{
		if (_summonFxPending)
		{
			_summonFxPending = false;
			if (_state == State.Active && _spirit != null && _spirit.m_nview != null && _spirit.m_nview.IsValid())
			{
				RemoveIndicator(player, _returnIndicator);
				ShowIndicator(player, GetLifeIndicator(), Mathf.Max(1f, _expireAt - Time.time));
				PlayFx(SummonFx, _spirit.transform.position, _spirit.transform.rotation);
			}
		}
		else if (_profileSavePending)
		{
			_profileSavePending = false;
			SaveCharacter();
		}
	}

	private static void SaveCharacter()
	{
		if (Game.instance == null || Player.m_localPlayer == null)
		{
			return;
		}
		SkipMapSave = true;
		try
		{
			Game.instance.SavePlayerProfile(setLogoutPoint: false);
		}
		finally
		{
			SkipMapSave = false;
		}
	}

	private static Character Spawn(SpiritRecord record, GameObject prefab, Vector3 position, Quaternion rotation, Player player, float value, float lifetime)
	{
		ZNetView component = prefab.GetComponent<ZNetView>();
		int stableHashCode = prefab.name.GetStableHashCode();
		ZDO zDO = ZDOMan.instance.CreateNewZDO(position, stableHashCode);
		zDO.Persistent = false;
		zDO.Type = component.m_type;
		zDO.Distant = component.m_distant;
		zDO.SetPrefab(stableHashCode);
		zDO.SetRotation(rotation);
		record.WriteTo(zDO);
		zDO.Set(ZDOVars.s_level, Mathf.Max(1, record.Level));
		zDO.Set(ZDOVars.s_tamed, value: true);
		zDO.Set(ZDOVars.s_sleeping, value: false);
		zDO.Set(ZDOVars.s_despawnInDay, value: false);
		zDO.Set(ZDOVars.s_eventCreature, value: false);
		zDO.Set(ZDOVars.s_follow, player.GetPlayerName());
		zDO.Set(SlsSpawnMultHash, value: true);
		zDO.Set(SlsSpawnManagedHash, value: true);
		zDO.Set(SlsNoSleepHash, value: true);
		zDO.Set(OwnerHash, player.GetPlayerID());
		zDO.Set(ExpireHash, ZNet.instance.GetTime().Ticks + (long)(lifetime * 10000000f));
		zDO.Set(StrengthHash, value);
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
		SetSpawnManaged(character);
		if (character.GetBaseAI() is MonsterAI monsterAI)
		{
			monsterAI.m_fallAsleepDistance = 0f;
			monsterAI.SetFollowTarget(player.gameObject);
			monsterAI.Alert();
		}
		return character;
	}

	private static void SetSpawnManaged(Character character)
	{
		if (_slsUnusable || !StarLevelSystem.API.IsAvailable || !StarLevelSystem.API.SupportsSpawnManaged)
		{
			return;
		}
		try
		{
			StarLevelSystem.API.SetCreatureSpawnManaged(character);
		}
		catch (Exception arg)
		{
			_slsUnusable = true;
			EpicLoot.LogWarningForce($"StarLevelSystem's creature API could not be used for spirit animals this session. {arg}");
		}
	}

	private static bool TryFindSpawnPoint(Player player, GameObject prefab, SpiritRecord record, out Vector3 position)
	{
		Character component = prefab.GetComponent<Character>();
		bool flag = component != null && component.m_flying;
		bool flag2 = flag || (component != null && component.m_canSwim);
		float num = Mathf.Max(0.1f, prefab.transform.localScale.x);
		if (record.TryGetVec3(SlsSizeHash, out var value))
		{
			num = Mathf.Max(num, Mathf.Max(value.x, Mathf.Max(value.y, value.z)));
		}
		CapsuleCollider component2 = prefab.GetComponent<CapsuleCollider>();
		float num2 = ((component2 != null) ? component2.radius : 0.5f) * num;
		float height = Mathf.Max(num2 * 2f, ((component2 != null) ? component2.height : 1.5f) * num);
		float num3 = num2 + 1.5f;
		Vector3 position2 = player.transform.position;
		Vector3 forward = player.transform.forward;
		forward.y = 0f;
		forward = ((forward.sqrMagnitude > 0.0001f) ? forward.normalized : Vector3.forward);
		Vector3 centerPoint = player.GetCenterPoint();
		float[] spawnAngles = SpawnAngles;
		foreach (float y in spawnAngles)
		{
			if (Physics.Raycast(position2 + Quaternion.Euler(0f, y, 0f) * forward * num3 + Vector3.up * 2f, Vector3.down, out var hitInfo, 6f, GroundMask, QueryTriggerInteraction.Ignore))
			{
				Vector3 point = hitInfo.point;
				if ((flag2 || !(Floating.GetLiquidLevel(point) > point.y + 1.2f)) && !Physics.Linecast(centerPoint, point + Vector3.up * 0.5f, SightMask, QueryTriggerInteraction.Ignore) && Fits(player, point, num2, height))
				{
					position = (flag ? (point + Vector3.up * 2f) : point);
					return true;
				}
			}
		}
		if (flag)
		{
			position = position2 + Vector3.up * 2f;
			return true;
		}
		position = position2;
		if (Physics.Raycast(position2 + Vector3.up * 2f, Vector3.down, out var hitInfo2, 6f, GroundMask, QueryTriggerInteraction.Ignore))
		{
			if (!flag2)
			{
				return Floating.GetLiquidLevel(hitInfo2.point) <= hitInfo2.point.y + 1.2f;
			}
			return true;
		}
		return false;
	}

	private static bool Fits(Player player, Vector3 spot, float radius, float height)
	{
		Vector3 point = spot + Vector3.up * (radius + 0.25f);
		Vector3 point2 = spot + Vector3.up * Mathf.Max(radius + 0.25f, height - radius);
		int num = Physics.OverlapCapsuleNonAlloc(point, point2, radius, OverlapHits, BlockMask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num; i++)
		{
			Collider collider = OverlapHits[i];
			if (!((collider.attachedRigidbody != null) ? collider.attachedRigidbody.transform : collider.transform).IsChildOf(player.transform))
			{
				return false;
			}
		}
		return true;
	}

	internal static void Fade(Character spirit)
	{
		ZNetView zNetView = ((spirit != null) ? spirit.m_nview : null);
		if (!(zNetView == null) && zNetView.IsValid() && zNetView.IsOwner() && !(ZNetScene.instance == null))
		{
			PlayFx(FadeFx, spirit.GetCenterPoint(), spirit.transform.rotation);
			ZNetScene.instance.Destroy(spirit.gameObject);
		}
	}

	private static void OnSpiritKilled(Character spirit)
	{
		bool flag = IsTracked(spirit);
		Fade(spirit);
		if (flag)
		{
			_spirit = null;
			_state = State.Returning;
			float returnDelay = ReturnDelay;
			_returnAt = Time.time + returnDelay;
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer != null)
			{
				RemoveIndicator(localPlayer, _lifeIndicator);
				ShowIndicator(localPlayer, GetReturnIndicator(), returnDelay);
			}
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

	private static Character GetHoveredCreature(Player player)
	{
		GameObject hoverObject = player.GetHoverObject();
		Character character = ((hoverObject != null) ? hoverObject.GetComponentInParent<Character>() : null);
		if (!(character == null) && !(character is Player))
		{
			return character;
		}
		return null;
	}

	private static bool CanUseBindKey(Player player)
	{
		float effectValue;
		if (((Character)player).TakeInput() && !Hud.InRadial() && !player.InPlaceMode() && !player.IsDead())
		{
			return player.HasActiveMagicEffect(MagicEffectType.SpiritAnimal, out effectValue);
		}
		return false;
	}

	private static void HandleBindKey(Player player)
	{
		KeyCode key = Bound(ELConfig.SpiritAnimalKey);
		KeyCode keyCode = Bound(ELConfig.SpiritAnimalGamepadButton);
		bool flag = KeyDown(key);
		bool flag2 = SetAbilityKeys.GamepadButtonDown(player, keyCode);
		if ((!flag && !flag2) || !CanUseBindKey(player))
		{
			return;
		}
		Character hoveredCreature = GetHoveredCreature(player);
		if (hoveredCreature == null)
		{
			return;
		}
		if (flag)
		{
			OverwhelmingLaunch.ConsumeKey(key, refresh: true);
		}
		if (flag2)
		{
			OverwhelmingLaunch.ConsumeKey(keyCode, refresh: true);
		}
		string refusal = GetRefusal(player, hoveredCreature);
		if (refusal != null)
		{
			player.Message(MessageHud.MessageType.Center, Format(refusal, hoveredCreature.GetHoverName()));
			return;
		}
		SpiritRecord record = GetRecord(player, out var unreadable);
		if (unreadable)
		{
			player.Message(MessageHud.MessageType.Center, Localize("$mod_epicloot_spiritanimal_unreadable"));
			return;
		}
		if (!UnifiedPopup.IsAvailable())
		{
			EpicLoot.LogWarning("[SpiritAnimal] no popup is available to confirm the bind.");
			return;
		}
		hoveredCreature.m_nview.ClaimOwnership();
		_bindTarget = hoveredCreature;
		_popupOpen = true;
		string text = Format("$mod_epicloot_spiritanimal_popup_body", hoveredCreature.GetHoverName());
		if (record != null)
		{
			text = text + "\n\n" + Format("$mod_epicloot_spiritanimal_popup_replace", record.DisplayName);
		}
		UnifiedPopup.Push(new YesNoPopup(Localize("$mod_epicloot_spiritanimal_popup_title"), text, OnPopupYes, OnPopupNo, localizeText: false));
		UnifiedPopup.SetFocus();
	}

	private static string GetRefusal(Player player, Character target)
	{
		ZNetView nview = target.m_nview;
		if (target.IsDead() || nview == null || !nview.IsValid() || !target.IsTamed())
		{
			return "$mod_epicloot_spiritanimal_refuse_nottamed";
		}
		if (IsSpirit(target))
		{
			return "$mod_epicloot_spiritanimal_refuse_spirit";
		}
		if (!(target.GetBaseAI() is MonsterAI))
		{
			return "$mod_epicloot_spiritanimal_refuse_cannotfight";
		}
		ZDO zDO = nview.GetZDO();
		Tameable component = target.GetComponent<Tameable>();
		if (IsSummon(target, zDO, component))
		{
			return "$mod_epicloot_spiritanimal_refuse_summoned";
		}
		string text = zDO.GetString(ZDOVars.s_follow);
		if (!string.IsNullOrEmpty(text) && text != player.GetPlayerName())
		{
			return "$mod_epicloot_spiritanimal_refuse_otherplayer";
		}
		if (!PrivateArea.CheckAccess(target.transform.position, 0f, flash: false))
		{
			return "$mod_epicloot_spiritanimal_refuse_warded";
		}
		if (component != null && component.HaveRider())
		{
			return "$mod_epicloot_spiritanimal_refuse_ridden";
		}
		Container[] componentsInChildren = target.GetComponentsInChildren<Container>(includeInactive: true);
		foreach (Container container in componentsInChildren)
		{
			if (container.GetInventory() != null && container.GetInventory().NrOfItems() > 0)
			{
				return "$mod_epicloot_spiritanimal_refuse_items";
			}
		}
		if (!string.IsNullOrEmpty(zDO.GetString("BountyID")) || !string.IsNullOrEmpty(zDO.GetString("BountyTarget")))
		{
			return "$mod_epicloot_spiritanimal_refuse_bounty";
		}
		return null;
	}

	private static bool IsSummon(Character target, ZDO zdo, Tameable tameable)
	{
		if (!zdo.Persistent || zdo.GetInt(ZDOVars.s_maxInstances) > 0)
		{
			return true;
		}
		if (tameable != null && (tameable.m_levelUpOwnerSkill != Skills.SkillType.None || tameable.m_unsummonDistance > 0f || tameable.m_unsummonOnOwnerLogoutSeconds > 0f))
		{
			return true;
		}
		if (!(target.GetComponent<TimedDestruction>() != null))
		{
			return target.GetComponent<CharacterTimedDestruction>() != null;
		}
		return true;
	}

	private static void ClosePopup()
	{
		if (_popupOpen)
		{
			_popupOpen = false;
			if (UnifiedPopup.IsVisible())
			{
				UnifiedPopup.Pop();
			}
		}
	}

	private static void OnPopupNo()
	{
		ClosePopup();
		_bindTarget = null;
	}

	private static void OnPopupYes()
	{
		ClosePopup();
		Character bindTarget = _bindTarget;
		_bindTarget = null;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || bindTarget == null || localPlayer != _owner)
		{
			return;
		}
		try
		{
			Bind(localPlayer, bindTarget);
		}
		catch (Exception arg)
		{
			EpicLoot.LogError($"[SpiritAnimal] binding failed: {arg}");
		}
	}

	private static void Bind(Player player, Character target)
	{
		if (!player.HasActiveMagicEffect(MagicEffectType.SpiritAnimal, out var _))
		{
			return;
		}
		string hoverName = target.GetHoverName();
		string refusal = GetRefusal(player, target);
		if (refusal != null)
		{
			player.Message(MessageHud.MessageType.Center, Format(refusal, hoverName));
			return;
		}
		GetRecord(player, out var unreadable);
		if (unreadable)
		{
			player.Message(MessageHud.MessageType.Center, Localize("$mod_epicloot_spiritanimal_unreadable"));
			return;
		}
		if (!target.m_nview.IsOwner())
		{
			player.Message(MessageHud.MessageType.Center, Format("$mod_epicloot_spiritanimal_refuse_tryagain", hoverName));
			return;
		}
		if (_spirit != null)
		{
			Fade(_spirit);
			_spirit = null;
		}
		_state = State.Idle;
		RemoveIndicator(player, _lifeIndicator);
		RemoveIndicator(player, _returnIndicator);
		Tameable component = target.GetComponent<Tameable>();
		if (component != null)
		{
			component.DropSaddle(player.transform.position);
		}
		SpiritRecord spiritRecord = SpiritRecord.Capture(target);
		PlayFx(FadeFx, target.GetCenterPoint(), target.transform.rotation);
		ZNetScene.instance.Destroy(target.gameObject);
		SaveRecord(player, spiritRecord);
		_profileSavePending = true;
		player.Message(MessageHud.MessageType.Center, Format("$mod_epicloot_spiritanimal_bound", hoverName));
		EpicLoot.Log($"[SpiritAnimal] bound '{spiritRecord.PrefabName}' (level {spiritRecord.Level}).");
	}

	public static void ModifyOutgoingHit(Character target, HitData hit, Character attacker)
	{
		if (attacker == null || target == null || attacker == target)
		{
			return;
		}
		if (IsTracked(attacker))
		{
			if (!Mathf.Approximately(_spiritValue, 100f))
			{
				hit.m_damage.Modify(_spiritValue / 100f);
			}
			PingCombat();
		}
		else if (attacker == Player.m_localPlayer && IsCombatant(target))
		{
			PingCombat();
		}
	}

	public static void ModifyIncoming(Character target, HitData hit, Character attacker)
	{
		if (target == null)
		{
			return;
		}
		if (IsTracked(target))
		{
			if (!Mathf.Approximately(_spiritValue, 100f))
			{
				hit.m_damage.Modify(100f / Mathf.Max(1f, _spiritValue));
			}
			if (attacker != null)
			{
				PingCombat();
			}
		}
		else if (target == Player.m_localPlayer && attacker != null && attacker != target && IsCombatant(attacker))
		{
			PingCombat();
		}
	}

	private static bool IsCombatant(Character character)
	{
		if (!(character is Player) && !character.IsTamed())
		{
			return character.m_faction != Character.Faction.TrainingDummy;
		}
		return false;
	}

	private static void PlayFx(string[] names, Vector3 position, Quaternion rotation)
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null)
		{
			return;
		}
		foreach (string text in names)
		{
			GameObject prefab = instance.GetPrefab(text);
			if (prefab == null)
			{
				if (!_missingFxLogged)
				{
					_missingFxLogged = true;
					EpicLoot.LogWarning("[SpiritAnimal] could not find the '" + text + "' prefab; it plays without it.");
				}
			}
			else
			{
				UnityEngine.Object.Instantiate(prefab, position, rotation);
			}
		}
	}

	private static void ShowIndicator(Player player, StatusEffect indicator, float seconds)
	{
		if (!(indicator == null))
		{
			indicator.m_ttl = seconds;
			player.GetSEMan().AddStatusEffect(indicator, resetTime: true, 0, 0f, -1);
		}
	}

	private static void RemoveIndicator(Player player, StatusEffect indicator)
	{
		if (indicator != null)
		{
			player.GetSEMan().RemoveStatusEffect(indicator.NameHash(), quiet: true);
		}
	}

	private static StatusEffect GetLifeIndicator()
	{
		if (!(_lifeIndicator != null))
		{
			return _lifeIndicator = CreateIndicator("EL_SpiritAnimal", "$mod_epicloot_se_spiritanimal", cooldown: false);
		}
		return _lifeIndicator;
	}

	private static StatusEffect GetReturnIndicator()
	{
		if (!(_returnIndicator != null))
		{
			return _returnIndicator = CreateIndicator("EL_SpiritAnimalReturning", "$mod_epicloot_se_spiritanimal_returning", cooldown: true);
		}
		return _returnIndicator;
	}

	private static StatusEffect CreateIndicator(string name, string token, bool cooldown)
	{
		Sprite sprite = ObjectDB.instance?.GetItemPrefab("StaffSpiritCaller")?.GetComponent<ItemDrop>()?.m_itemData.GetIcon();
		if (sprite == null)
		{
			if (!_iconMissingLogged)
			{
				_iconMissingLogged = true;
				EpicLoot.LogWarning("[SpiritAnimal] could not find the 'StaffSpiritCaller' icon; the HUD indicators will not display.");
			}
			return null;
		}
		StatusEffect statusEffect = ScriptableObject.CreateInstance<StatusEffect>();
		statusEffect.name = name;
		statusEffect.m_name = token;
		statusEffect.m_icon = sprite;
		statusEffect.m_ttl = 120f;
		statusEffect.m_cooldownIcon = cooldown;
		return statusEffect;
	}

	private static string KeyLabel()
	{
		return SetAbilityKeys.ActiveLabel(Bound(ELConfig.SpiritAnimalKey), Bound(ELConfig.SpiritAnimalGamepadButton));
	}

	private static bool BindKeysUnbound()
	{
		if (Bound(ELConfig.SpiritAnimalKey) == KeyCode.None)
		{
			return Bound(ELConfig.SpiritAnimalGamepadButton) == KeyCode.None;
		}
		return false;
	}
}
