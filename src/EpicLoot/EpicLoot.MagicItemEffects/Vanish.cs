using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class Vanish
{
	[HarmonyPatch(typeof(Player), "UpdateDodge")]
	private static class Player_UpdateDodge_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Player __instance, out float __state)
		{
			__state = ((__instance == Player.m_localPlayer) ? __instance.m_queuedDodgeTimer : 0f);
		}

		[HarmonyPostfix]
		private static void Postfix(Player __instance, float dt, float __state)
		{
			if (__state - dt > 0f && __instance.m_queuedDodgeTimer == 0f && __instance == Player.m_localPlayer)
			{
				OnDodge(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UpdateStealth")]
	private static class Player_UpdateStealth_Patch
	{
		[HarmonyPrefix]
		private static bool Prefix(Player __instance)
		{
			if ((object)__instance != _owner || __instance != Player.m_localPlayer)
			{
				return true;
			}
			ZDO zDO = ((((Character)__instance).m_nview != null) ? ((Character)__instance).m_nview.GetZDO() : null);
			if (IsHidden)
			{
				if (__instance.m_stealthFactor != 0f)
				{
					__instance.m_stealthFactor = 0f;
					zDO?.Set(ZDOVars.s_stealth, 0f);
				}
				return false;
			}
			if (_restoreStealth)
			{
				_restoreStealth = false;
				_sneakReady = false;
				if (!__instance.IsCrouching())
				{
					__instance.m_stealthFactor = 1f;
					__instance.m_stealthFactorTarget = 1f;
					zDO?.Set(ZDOVars.s_stealth, 1f);
				}
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Character), "RPC_AddNoise")]
	private static class Character_RPC_AddNoise_Patch
	{
		[HarmonyPrefix]
		private static bool Prefix(Character __instance)
		{
			if (IsHidden)
			{
				return (object)__instance != _owner;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			((Character)__instance).m_nview?.Register("el-vanish", (long sender, Vector3 position, float radius) =>
			{
				OnVanishRpc(__instance, position, radius);
			});
		}
	}

	public const float DefaultCooldown = 20f;

	public const float DefaultRadius = 15f;

	private const string CooldownKey = "Cooldown";

	private const string RadiusKey = "Radius";

	private const string VanishRpc = "el-vanish";

	private static readonly string[] SmokeFxPrefabs = new string[2] { "vfx_odin_despawn", "sfx_jotunwitch_dodge" };

	private const string HiddenName = "EL_Vanished";

	private const string CooldownName = "EL_VanishCooldown";

	private static readonly int HiddenHash = "EL_Vanished".GetStableHashCode();

	private static readonly int CooldownHash = "EL_VanishCooldown".GetStableHashCode();

	private const string IconStatusEffect = "SetEffect_TrollArmor";

	private const string FallbackIconItem = "HelmetTrollLeather";

	private static StatusEffect _hiddenPrototype;

	private static StatusEffect _cooldownPrototype;

	private static bool _iconMissingLogged;

	private static readonly HashSet<string> MissingFxLogged = new HashSet<string>();

	private static Player _owner;

	private static float _readyAt;

	private static float _hiddenUntil;

	private static bool _sneakReady;

	private static bool _restoreStealth;

	private static float Cooldown => EffectConfig.GetClamped(MagicEffectType.Vanish, "Cooldown", 20f, 1f, 600f);

	private static float Radius => EffectConfig.GetClamped(MagicEffectType.Vanish, "Radius", 15f, 1f, 50f);

	public static bool IsHidden
	{
		get
		{
			if (_owner != null && _owner == Player.m_localPlayer)
			{
				return Time.time < _hiddenUntil;
			}
			return false;
		}
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.Vanish, (float value) => new object[3] { value, Radius, Cooldown });
	}

	private static void SyncOwner(Player player)
	{
		if (!(_owner == player))
		{
			_owner = player;
			_readyAt = 0f;
			_hiddenUntil = 0f;
			_sneakReady = false;
			_restoreStealth = false;
		}
	}

	private static void OnDodge(Player player)
	{
		SyncOwner(player);
		float time = Time.time;
		if (!IsCoolingDown(player, time) && player.HasActiveMagicEffect(MagicEffectType.Vanish, out var effectValue) && !(effectValue <= 0f))
		{
			float radius = Radius;
			if (AlertedEnemyNear(player, radius))
			{
				StartHiding(player, effectValue, radius);
			}
		}
	}

	private static bool IsCoolingDown(Player player, float now)
	{
		if (!(GetOrCreateCooldown() != null))
		{
			return now < _readyAt;
		}
		return player.GetSEMan().HaveStatusEffect(CooldownHash);
	}

	private static bool AlertedEnemyNear(Player player, float radius)
	{
		Vector3 position = player.transform.position;
		float num = radius * radius;
		foreach (BaseAI baseAIInstance in BaseAI.BaseAIInstances)
		{
			Character character = ((baseAIInstance != null) ? baseAIInstance.m_character : null);
			if (!(character == null) && !character.IsDead() && baseAIInstance.IsAlerted() && BaseAI.IsEnemy(player, character) && (character.transform.position - position).sqrMagnitude <= num)
			{
				return true;
			}
		}
		return false;
	}

	private static void StartHiding(Player player, float seconds, float radius)
	{
		float time = Time.time;
		_hiddenUntil = time + seconds;
		_sneakReady = true;
		_restoreStealth = true;
		float cooldown = Cooldown;
		_readyAt = time + cooldown;
		ZDO zDO = ((((Character)player).m_nview != null) ? ((Character)player).m_nview.GetZDO() : null);
		player.m_stealthFactor = 0f;
		player.m_stealthFactorTarget = 0f;
		((Character)player).m_noiseRange = 0f;
		if (zDO != null)
		{
			zDO.Set(ZDOVars.s_stealth, 0f);
			zDO.Set(ZDOVars.s_noise, 0f);
		}
		Vector3 position = player.transform.position;
		string[] smokeFxPrefabs = SmokeFxPrefabs;
		for (int i = 0; i < smokeFxPrefabs.Length; i++)
		{
			GameObject gameObject = FindFxPrefab(smokeFxPrefabs[i]);
			if (gameObject != null)
			{
				Object.Instantiate(gameObject, position, player.transform.rotation);
			}
		}
		if (((Character)player).m_nview != null && ((Character)player).m_nview.IsValid())
		{
			((Character)player).m_nview.InvokeRPC(ZNetView.Everybody, "el-vanish", position, radius);
		}
		SEMan sEMan = player.GetSEMan();
		StatusEffect orCreateHidden = GetOrCreateHidden();
		if (orCreateHidden != null)
		{
			orCreateHidden.m_ttl = seconds;
			sEMan.AddStatusEffect(orCreateHidden, resetTime: true, 0, 0f, -1);
		}
		StatusEffect orCreateCooldown = GetOrCreateCooldown();
		if (orCreateCooldown != null)
		{
			orCreateCooldown.m_ttl = cooldown;
			sEMan.AddStatusEffect(orCreateCooldown, resetTime: true, 0, 0f, -1);
		}
		EpicLoot.Log($"[Vanish] Hidden for {seconds:0.#} s within {radius:0.#} m; ready again in {cooldown:0.#} s.");
	}

	private static void EndHiding(Player player)
	{
		_hiddenUntil = 0f;
		_sneakReady = false;
		player.GetSEMan().RemoveStatusEffect(HiddenHash, quiet: true);
	}

	private static void OnVanishRpc(Player vanished, Vector3 position, float radius)
	{
		float num = radius * radius;
		foreach (BaseAI baseAIInstance in BaseAI.BaseAIInstances)
		{
			if (baseAIInstance is MonsterAI monsterAI && !(monsterAI.m_targetCreature != vanished) && !(baseAIInstance.m_nview == null) && baseAIInstance.m_nview.IsValid() && baseAIInstance.m_nview.IsOwner() && !((baseAIInstance.transform.position - position).sqrMagnitude > num))
			{
				monsterAI.m_targetCreature = null;
				Character character = baseAIInstance.m_character;
				if (!monsterAI.HuntPlayer() && (character == null || !character.IsBoss()))
				{
					((BaseAI)monsterAI).SetAlerted(false);
				}
			}
		}
	}

	public static void ModifyOutgoingHit(Character target, HitData hit, Character attacker)
	{
		if (!_sneakReady || attacker == null || attacker != Player.m_localPlayer || target == null)
		{
			return;
		}
		Player player = (Player)attacker;
		if (!IsHidden)
		{
			_sneakReady = false;
			return;
		}
		EndHiding(player);
		if (!(target.GetBaseAI() == null))
		{
			if (hit.m_backstabBonus > 1f)
			{
				hit.ApplyModifier(hit.m_backstabBonus);
				target.m_backstabHitEffects.Create(hit.m_point, Quaternion.identity, target.transform, 1f, -1, attacker.GetZDOID());
				EpicLoot.Log($"[Vanish] Sneak attack on {target.m_name}: x{hit.m_backstabBonus:0.##}.");
			}
			hit.m_backstabBonus = 1f;
		}
	}

	private static GameObject FindFxPrefab(string name)
	{
		GameObject obj = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(name) : null);
		if (obj == null && MissingFxLogged.Add(name))
		{
			EpicLoot.LogWarning("[Vanish] could not find the '" + name + "' prefab; playing without it.");
		}
		return obj;
	}

	private static StatusEffect GetOrCreateHidden()
	{
		if (_hiddenPrototype == null)
		{
			_hiddenPrototype = CreateStatusEffect("EL_Vanished", "$mod_epicloot_se_vanish", cooldown: false);
		}
		return _hiddenPrototype;
	}

	private static StatusEffect GetOrCreateCooldown()
	{
		if (_cooldownPrototype == null)
		{
			_cooldownPrototype = CreateStatusEffect("EL_VanishCooldown", "$mod_epicloot_se_vanish_cooldown", cooldown: true);
		}
		return _cooldownPrototype;
	}

	private static StatusEffect CreateStatusEffect(string name, string token, bool cooldown)
	{
		ObjectDB instance = ObjectDB.instance;
		Sprite sprite = instance?.GetStatusEffect("SetEffect_TrollArmor".GetStableHashCode())?.m_icon ?? instance?.GetItemPrefab("HelmetTrollLeather")?.GetComponent<ItemDrop>()?.m_itemData.GetIcon();
		if (sprite == null)
		{
			if (!_iconMissingLogged)
			{
				_iconMissingLogged = true;
				EpicLoot.LogWarning("[Vanish] could not find the 'SetEffect_TrollArmor' or 'HelmetTrollLeather' icon; Vanish shows no HUD entry.");
			}
			return null;
		}
		StatusEffect statusEffect = ScriptableObject.CreateInstance<StatusEffect>();
		statusEffect.name = name;
		statusEffect.m_name = token;
		statusEffect.m_icon = sprite;
		statusEffect.m_ttl = 1f;
		statusEffect.m_cooldownIcon = cooldown;
		return statusEffect;
	}
}
