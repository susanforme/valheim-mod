using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Hunter_Legacy;

public static class MultiStageDraw
{
	private static class DevLog
	{
		public const bool Enabled = false;
		public const bool Validation = true;
		public const bool Draw = true;
		public const bool Stage = true;
		public const bool Effects = true;
		public const bool Damage = true;
		public const bool Hud = true;
		public const bool Reset = true;
	}

	private enum EffectAnchor
	{
		CharacterCenter,
		CharacterFeet,
		RightHand,
		LeftHand,
		Crosshair
	}

	private sealed class StageEffectDef
	{
		public string PrefabName = "";
		public EffectAnchor Anchor = EffectAnchor.LeftHand;
		public float ForwardDistance = 1f;
		public StageEffectDef()
		{
		}

		public StageEffectDef(string prefabName, EffectAnchor anchor, float forwardDistance = 1f)
		{
			PrefabName = prefabName ?? "";
			Anchor = anchor;
			ForwardDistance = Mathf.Max(0f, forwardDistance);
		}
	}

	private sealed class StageHudDef
	{
		public bool UseVanilla;
		public Color StartColor = Color.yellow;
		public Color FullColor = Color.yellow;
		public string SpriteKey = "";
		public StageHudDef()
		{
		}

		public StageHudDef(bool useVanilla, Color startColor, Color fullColor, string spriteKey = "")
		{
			UseVanilla = useVanilla;
			StartColor = startColor;
			FullColor = fullColor;
			SpriteKey = spriteKey ?? "";
		}
	}

	private sealed class MultiStageDrawDef
	{
		public string[] PrefabNames;
		public float Stage1Multiplier = 1f;
		public float Stage2Multiplier = 2f;
		public float Stage3Multiplier = 3f;
		public StageEffectDef Stage1CompleteEffect = new StageEffectDef();
		public StageEffectDef Stage2CompleteEffect = new StageEffectDef();
		public StageEffectDef Stage3FullEffect = new StageEffectDef();
		public StageHudDef Stage1Hud = new StageHudDef
		{
			UseVanilla = true
		};
		public StageHudDef Stage2Hud = new StageHudDef
		{
			UseVanilla = false,
			StartColor = new Color(1f, 0.92f, 0.45f, 0.35f),
			FullColor = Color.yellow
		};
		public StageHudDef Stage3Hud = new StageHudDef
		{
			UseVanilla = false,
			StartColor = new Color(1f, 0.72f, 0.2f, 0.45f),
			FullColor = new Color(1f, 0.45f, 0.05f, 1f)
		};
		public MultiStageDrawDef(params string[] prefabNames)
		{
			PrefabNames = prefabNames ?? Array.Empty<string>();
		}

		public MultiStageDrawDef SetMultipliers(float stage1, float stage2, float stage3)
		{
			Stage1Multiplier = Mathf.Max(0f, stage1);
			Stage2Multiplier = Mathf.Max(0f, stage2);
			Stage3Multiplier = Mathf.Max(0f, stage3);
			return this;
		}

		public MultiStageDrawDef SetStage1Effect(string prefabName, EffectAnchor anchor = EffectAnchor.LeftHand, float forwardDistance = 1f)
		{
			Stage1CompleteEffect = new StageEffectDef(prefabName, anchor, forwardDistance);
			return this;
		}

		public MultiStageDrawDef SetStage2Effect(string prefabName, EffectAnchor anchor = EffectAnchor.LeftHand, float forwardDistance = 1f)
		{
			Stage2CompleteEffect = new StageEffectDef(prefabName, anchor, forwardDistance);
			return this;
		}

		public MultiStageDrawDef SetStage3Effect(string prefabName, EffectAnchor anchor = EffectAnchor.LeftHand, float forwardDistance = 1f)
		{
			Stage3FullEffect = new StageEffectDef(prefabName, anchor, forwardDistance);
			return this;
		}

		public MultiStageDrawDef SetStage2Hud(Color startColor, Color fullColor, string spriteKey = "")
		{
			Stage2Hud = new StageHudDef(useVanilla: false, startColor, fullColor, spriteKey);
			return this;
		}

		public MultiStageDrawDef SetStage3Hud(Color startColor, Color fullColor, string spriteKey = "")
		{
			Stage3Hud = new StageHudDef(useVanilla: false, startColor, fullColor, spriteKey);
			return this;
		}
	}

	private sealed class PlayerState
	{
		public string PrefabName = "";
		public bool Drawing;
		public float PreviousRawProgress;
		public bool Stage1EffectTriggered;
		public bool Stage2EffectTriggered;
		public bool Stage3EffectTriggered;
		public void Begin(string prefabName)
		{
			PrefabName = prefabName ?? "";
			Drawing = true;
			PreviousRawProgress = 0f;
			Stage1EffectTriggered = false;
			Stage2EffectTriggered = false;
			Stage3EffectTriggered = false;
		}

		public void Reset()
		{
			PrefabName = "";
			Drawing = false;
			PreviousRawProgress = 0f;
			Stage1EffectTriggered = false;
			Stage2EffectTriggered = false;
			Stage3EffectTriggered = false;
		}
	}

	private sealed class ShotContext
	{
		public Player Player;
		public ItemDrop.ItemData Weapon;
		public string PrefabName = "";
		public float RawProgress = 1f;
		public float DamageMultiplier = 1f;
	}

	[HarmonyPatch(typeof(Player), "UpdateAttackBowDraw")]
	private static class Player_UpdateAttackBowDraw_MultiStageDraw_Patch
	{
		private static void Postfix(Player __instance, ItemDrop.ItemData weapon, float dt)
		{
			try
			{
				if (!(__instance == null))
				{
					UpdateDrawState(__instance, weapon);
				}
			}
			catch (Exception)
			{
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "StartAttack", new Type[]
	{
		typeof(Character),
		typeof(bool)
	})]
	private static class Humanoid_StartAttack_MultiStageDraw_Patch
	{
		private static void Prefix(Humanoid __instance, bool secondaryAttack)
		{
			s_preparingAttackStart = null;
			try
			{
				if (secondaryAttack)
				{
					return;
				}
				Player player = __instance as Player;
				if (!(player == null))
				{
					ShotContext shotContext = BuildReleasedShotContext(player);
					if (shotContext != null)
					{
						s_preparingAttackStart = shotContext;
						LogDamage("Heavy bow release prepared | player=" + SafePlayerName(player) + " | prefab=" + shotContext.PrefabName + " | raw=" + shotContext.RawProgress.ToString("0.###") + " | multiplier=x" + shotContext.DamageMultiplier.ToString("0.###"));
					}
				}
			}
			catch (Exception)
			{
				s_preparingAttackStart = null;
			}
		}

		private static void Postfix()
		{
			s_preparingAttackStart = null;
		}
	}

	[HarmonyPatch(typeof(Attack), "Start", new Type[]
	{
		typeof(Humanoid),
		typeof(Rigidbody),
		typeof(ZSyncAnimation),
		typeof(CharacterAnimEvent),
		typeof(VisEquipment),
		typeof(ItemDrop.ItemData),
		typeof(Attack),
		typeof(float),
		typeof(float)
	})]
	private static class Attack_Start_MultiStageDraw_Patch
	{
		private static void Postfix(Attack __instance, Humanoid character, ItemDrop.ItemData weapon, bool __result)
		{
			try
			{
				if (__result && __instance != null && !(character == null) && weapon != null)
				{
					ShotContext s_preparingAttackStart = MultiStageDraw.s_preparingAttackStart;
					if (s_preparingAttackStart != null && !(s_preparingAttackStart.Player != character) && s_preparingAttackStart.Weapon == weapon && __instance.m_bowDraw)
					{
						s_attackContexts[__instance] = s_preparingAttackStart;
						LogDamage("Attack context bound | prefab=" + s_preparingAttackStart.PrefabName + " | multiplier=x" + s_preparingAttackStart.DamageMultiplier.ToString("0.###"));
					}
				}
			}
			catch (Exception)
			{
			}
		}
	}

	[HarmonyPatch(typeof(Attack), "FireProjectileBurst")]
	private static class Attack_FireProjectileBurst_MultiStageDraw_Patch
	{
		private static void Prefix(Attack __instance)
		{
			s_activeProjectileBurst = null;
			if (__instance != null && s_attackContexts.TryGetValue(__instance, out var value))
			{
				s_activeProjectileBurst = value;
			}
		}

		private static void Postfix()
		{
			s_activeProjectileBurst = null;
		}
	}

	[HarmonyPatch(typeof(SEMan), "ModifyAttack")]
	private static class SEMan_ModifyAttack_MultiStageDraw_Patch
	{
		private static void Postfix(Skills.SkillType skill, ref HitData hitData)
		{
			try
			{
				ShotContext s_activeProjectileBurst = MultiStageDraw.s_activeProjectileBurst;
				if (s_activeProjectileBurst == null || hitData == null)
				{
					return;
				}
				Player player = hitData.GetAttacker() as Player;
				if (!(player == null) && !(player != s_activeProjectileBurst.Player))
				{
					float num = Mathf.Max(0f, s_activeProjectileBurst.DamageMultiplier);
					if (!(Mathf.Abs(num - 1f) < 0.001f))
					{
						hitData.m_damage.Modify(num);
						LogDamage("Final projectile damage scaled | player=" + SafePlayerName(player) + " | prefab=" + s_activeProjectileBurst.PrefabName + " | raw=" + s_activeProjectileBurst.RawProgress.ToString("0.###") + " | multiplier=x" + num.ToString("0.###"));
					}
				}
			}
			catch (Exception)
			{
			}
		}
	}

	[HarmonyPatch(typeof(Attack), "Stop")]
	private static class Attack_Stop_MultiStageDraw_Patch
	{
		private static void Postfix(Attack __instance)
		{
			if (__instance != null)
			{
				s_attackContexts.Remove(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Hud), "UpdateCrosshair")]
	private static class Hud_UpdateCrosshair_MultiStageDraw_Patch
	{
		private static void Postfix(Hud __instance, Player player, float bowDrawPercentage)
		{
			try
			{
				UpdateMultiStageHud(__instance, player);
			}
			catch (Exception)
			{
				RestoreHudSprite();
			}
		}
	}

	[HarmonyPatch(typeof(Player), "OnDestroy")]
	private static class Player_OnDestroy_MultiStageDraw_Patch
	{
		private static void Prefix(Player __instance)
		{
			try
			{
				if (!(__instance == null))
				{
					if (Player.m_localPlayer == __instance)
					{
						RestoreHudSprite();
					}
					RemovePlayerState(__instance);
				}
			}
			catch
			{
			}
		}
	}

	private const string SystemPrefix = "HL";
	private const string LogPrefix = "[HL:MultiStageDraw]";
	private const float FullDrawEpsilon = 0.0001f;
	private const float BowCrosshairScaleOpen = 1f;
	private const float BowCrosshairScaleClosed = 0.15f;
	private static readonly MultiStageDrawDef[] Definitions;
	private static readonly Dictionary<string, MultiStageDrawDef> s_definitions;
	private static readonly Dictionary<string, Sprite> s_crosshairSprites;
	private static bool s_refsReady;
	private static AccessTools.FieldRef<Humanoid, float> s_attackDrawTimeRef;
	private static readonly Dictionary<int, PlayerState> s_playerStates;
	private static readonly Dictionary<Attack, ShotContext> s_attackContexts;
	[ThreadStatic]
	private static ShotContext s_preparingAttackStart;
	[ThreadStatic]
	private static ShotContext s_activeProjectileBurst;
	private static bool s_hudSpriteOverridden;
	private static Hud s_hudSpriteOwner;
	private static Sprite s_previousHudOverrideSprite;
	static MultiStageDraw()
	{
		Definitions = new MultiStageDrawDef[1] { new MultiStageDrawDef("BowGoldenStrider_DO", "BowSapphireFalcon_DO", "BowAshenExile_DO", "BowEvoCoreAshlandsBlood_DO").SetMultipliers(1f, 2f, 3f).SetStage1Effect("fx_bow_heavy_stage_1_DO", EffectAnchor.Crosshair, 5f).SetStage2Effect("fx_bow_heavy_stage_2_DO", EffectAnchor.Crosshair, 5f)
			.SetStage3Effect("fx_bow_heavy_stage_3_DO", EffectAnchor.Crosshair, 5f) };
		s_definitions = new Dictionary<string, MultiStageDrawDef>(StringComparer.OrdinalIgnoreCase);
		s_crosshairSprites = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
		s_playerStates = new Dictionary<int, PlayerState>();
		s_attackContexts = new Dictionary<Attack, ShotContext>();
		BuildDefinitionLookup();
		EnsureRefs();
	}

	private static void BuildDefinitionLookup()
	{
		s_definitions.Clear();
		for (int i = 0; i < Definitions.Length; i++)
		{
			MultiStageDrawDef multiStageDrawDef = Definitions[i];
			if (multiStageDrawDef == null || multiStageDrawDef.PrefabNames == null)
			{
				continue;
			}
			for (int j = 0; j < multiStageDrawDef.PrefabNames.Length; j++)
			{
				string text = multiStageDrawDef.PrefabNames[j];
				if (!string.IsNullOrWhiteSpace(text))
				{
					if (s_definitions.ContainsKey(text))
					{
						LogValidation("Duplicate definition ignored | prefab=" + text);
					}
					else
					{
						s_definitions.Add(text, multiStageDrawDef);
					}
				}
			}
		}
		LogValidation("Definitions initialized | count=" + s_definitions.Count);
	}

	private static void EnsureRefs()
	{
		if (!s_refsReady)
		{
			s_refsReady = true;
			s_attackDrawTimeRef = AccessTools.FieldRefAccess<Humanoid, float>("m_attackDrawTime");
			LogValidation("Reflection refs initialized.");
		}
	}

	public static void RegisterCrosshairSprite(string key, Sprite sprite)
	{
		if (!string.IsNullOrWhiteSpace(key))
		{
			if (sprite == null)
			{
				s_crosshairSprites.Remove(key);
				return;
			}
			s_crosshairSprites[key] = sprite;
			LogHud("Crosshair sprite registered | key=" + key + " | sprite=" + sprite.name);
		}
	}

	private static PlayerState GetPlayerState(Player player)
	{
		if (player == null)
		{
			return null;
		}
		int instanceID = player.GetInstanceID();
		if (!s_playerStates.TryGetValue(instanceID, out var value))
		{
			value = new PlayerState();
			s_playerStates[instanceID] = value;
		}
		return value;
	}

	private static void RemovePlayerState(Player player)
	{
		if (player == null)
		{
			return;
		}
		int instanceID = player.GetInstanceID();
		s_playerStates.Remove(instanceID);
		List<Attack> list = null;
		foreach (KeyValuePair<Attack, ShotContext> s_attackContext in s_attackContexts)
		{
			ShotContext value = s_attackContext.Value;
			if (value != null && !(value.Player != player))
			{
				if (list == null)
				{
					list = new List<Attack>();
				}
				list.Add(s_attackContext.Key);
			}
		}
		if (list != null)
		{
			for (int i = 0; i < list.Count; i++)
			{
				s_attackContexts.Remove(list[i]);
			}
		}
	}

	private static string GetPrefabName(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return "";
		}
		if (item.m_dropPrefab != null)
		{
			return CleanPrefabName(item.m_dropPrefab.name);
		}
		return "";
	}

	private static string CleanPrefabName(string raw)
	{
		if (string.IsNullOrEmpty(raw))
		{
			return "";
		}
		return raw.Replace("(Clone)", "").Trim();
	}

	private static bool TryGetDefinition(ItemDrop.ItemData weapon, out MultiStageDrawDef def, out string prefabName)
	{
		def = null;
		prefabName = GetPrefabName(weapon);
		if (string.IsNullOrEmpty(prefabName))
		{
			return false;
		}
		return s_definitions.TryGetValue(prefabName, out def);
	}

	private static bool IsValidMultiStageWeapon(ItemDrop.ItemData weapon, MultiStageDrawDef def)
	{
		if (weapon == null || def == null)
		{
			return false;
		}
		Attack attack = weapon.m_shared?.m_attack;
		if (attack == null)
		{
			return false;
		}
		if (!attack.m_bowDraw)
		{
			return false;
		}
		return true;
	}

	private static float GetVanillaFullDrawDuration(Player player, ItemDrop.ItemData weapon)
	{
		if (player == null || weapon == null)
		{
			return 0f;
		}
		Attack attack = weapon.m_shared?.m_attack;
		if (attack == null || !attack.m_bowDraw)
		{
			return 0f;
		}
		float skillFactor = player.GetSkillFactor(weapon.m_shared.m_skillType);
		float b = Mathf.Lerp(attack.m_drawDurationMin, attack.m_drawDurationMin * 0.2f, skillFactor);
		return Mathf.Max(0f, b);
	}

	private static float GetRawProgress(Player player, ItemDrop.ItemData weapon)
	{
		if (player == null || weapon == null)
		{
			return 0f;
		}
		EnsureRefs();
		float num = s_attackDrawTimeRef(player);
		if (num <= 0f)
		{
			return 0f;
		}
		float vanillaFullDrawDuration = GetVanillaFullDrawDuration(player, weapon);
		if (vanillaFullDrawDuration <= 0f)
		{
			return 3f;
		}
		return Mathf.Max(0f, num / vanillaFullDrawDuration);
	}

	private static int GetStage(float rawProgress)
	{
		if (rawProgress < 1f)
		{
			return 1;
		}
		if (rawProgress < 2f)
		{
			return 2;
		}
		return 3;
	}

	private static float GetStageProgress(float rawProgress)
	{
		if (rawProgress < 1f)
		{
			return Mathf.Clamp01(rawProgress);
		}
		if (rawProgress < 2f)
		{
			return Mathf.Clamp01(rawProgress - 1f);
		}
		return Mathf.Clamp01(rawProgress - 2f);
	}

	private static float EvaluateDamageMultiplier(MultiStageDrawDef def, float rawProgress)
	{
		if (def == null)
		{
			return 1f;
		}
		if (rawProgress <= 1.0001f)
		{
			return 1f;
		}
		if (rawProgress < 2f)
		{
			float t = Mathf.Clamp01(rawProgress - 1f);
			return Mathf.Lerp(def.Stage1Multiplier, def.Stage2Multiplier, t);
		}
		if (rawProgress < 3f)
		{
			float t2 = Mathf.Clamp01(rawProgress - 2f);
			return Mathf.Lerp(def.Stage2Multiplier, def.Stage3Multiplier, t2);
		}
		return def.Stage3Multiplier;
	}

	private static void UpdateDrawState(Player player, ItemDrop.ItemData weapon)
	{
		if (player == null)
		{
			return;
		}
		PlayerState playerState = GetPlayerState(player);
		if (playerState == null)
		{
			return;
		}
		if (!TryGetDefinition(weapon, out var def, out var prefabName))
		{
			ResetPlayerDrawState(player, playerState, "weapon-not-defined");
			return;
		}
		if (!IsValidMultiStageWeapon(weapon, def))
		{
			ResetPlayerDrawState(player, playerState, "invalid-bow-draw-definition");
			return;
		}
		float rawProgress = GetRawProgress(player, weapon);
		if (rawProgress <= 0f)
		{
			ResetPlayerDrawState(player, playerState, "draw-ended");
			return;
		}
		if (!playerState.Drawing || !string.Equals(playerState.PrefabName, prefabName, StringComparison.OrdinalIgnoreCase))
		{
			playerState.Begin(prefabName);
			LogDraw("Draw started | player=" + SafePlayerName(player) + " | prefab=" + prefabName);
		}
		float previousRawProgress = playerState.PreviousRawProgress;
		if (!playerState.Stage1EffectTriggered && previousRawProgress < 1f && rawProgress >= 1f)
		{
			playerState.Stage1EffectTriggered = true;
			LogStage("Stage 1 complete | player=" + SafePlayerName(player) + " | prefab=" + prefabName + " | multiplier=x" + def.Stage1Multiplier.ToString("0.###"));
			SpawnStageEffect(player, def.Stage1CompleteEffect, prefabName, 1);
		}
		if (!playerState.Stage2EffectTriggered && previousRawProgress < 2f && rawProgress >= 2f)
		{
			playerState.Stage2EffectTriggered = true;
			LogStage("Stage 2 complete | player=" + SafePlayerName(player) + " | prefab=" + prefabName + " | multiplier=x" + def.Stage2Multiplier.ToString("0.###"));
			SpawnStageEffect(player, def.Stage2CompleteEffect, prefabName, 2);
		}
		if (!playerState.Stage3EffectTriggered && previousRawProgress < 3f && rawProgress >= 3f)
		{
			playerState.Stage3EffectTriggered = true;
			LogStage("Stage 3 FULL | player=" + SafePlayerName(player) + " | prefab=" + prefabName + " | multiplier=x" + def.Stage3Multiplier.ToString("0.###"));
			SpawnStageEffect(player, def.Stage3FullEffect, prefabName, 3);
		}
		playerState.PreviousRawProgress = rawProgress;
	}

	private static void ResetPlayerDrawState(Player player, PlayerState state, string reason)
	{
		if (state != null && state.Drawing)
		{
			string prefabName = state.PrefabName;
			state.Reset();
			if (Player.m_localPlayer == player)
			{
				RestoreHudSprite();
			}
			LogReset("Draw state reset | player=" + SafePlayerName(player) + " | prefab=" + prefabName + " | reason=" + reason);
		}
	}

	private static void SpawnStageEffect(Player player, StageEffectDef effect, string weaponPrefabName, int stage)
	{
		if (player == null || effect == null || string.IsNullOrEmpty(effect.PrefabName))
		{
			return;
		}
		if (ZNetScene.instance == null)
		{
			LogEffects("FX spawn skipped: ZNetScene.instance is null | fx=" + effect.PrefabName);
			return;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab(effect.PrefabName);
		if (prefab == null)
		{
			LogEffects("FX prefab not found | fx=" + effect.PrefabName + " | weapon=" + weaponPrefabName + " | stage=" + stage);
		}
		else
		{
			GetEffectTransform(player, effect, out var position, out var rotation);
			UnityEngine.Object.Instantiate(prefab, position, rotation);
			LogEffects("FX spawned | fx=" + effect.PrefabName + " | weapon=" + weaponPrefabName + " | stage=" + stage + " | anchor=" + effect.Anchor);
		}
	}

	private static void GetEffectTransform(Humanoid character, StageEffectDef effect, out Vector3 position, out Quaternion rotation)
	{
		position = character.transform.position;
		rotation = character.transform.rotation;
		if (effect == null)
		{
			return;
		}
		EffectAnchor anchor = effect.Anchor;
		VisEquipment component = character.GetComponent<VisEquipment>();
		if (anchor == EffectAnchor.RightHand && component != null && component.m_rightHand != null)
		{
			position = component.m_rightHand.position;
			rotation = component.m_rightHand.rotation;
			return;
		}
		if (anchor == EffectAnchor.LeftHand && component != null && component.m_leftHand != null)
		{
			position = component.m_leftHand.position;
			rotation = component.m_leftHand.rotation;
			return;
		}
		if (anchor == EffectAnchor.Crosshair)
		{
			Camera mainCamera = Utils.GetMainCamera();
			if (mainCamera != null)
			{
				Vector3 pos = new Vector3((float)mainCamera.pixelWidth * 0.5f, (float)mainCamera.pixelHeight * 0.5f, 0f);
				Ray ray = mainCamera.ScreenPointToRay(pos);
				position = ray.origin + ray.direction * effect.ForwardDistance;
				rotation = Quaternion.LookRotation(ray.direction);
				return;
			}
		}
		switch (anchor)
		{
		case EffectAnchor.CharacterCenter:
			position = character.GetCenterPoint();
			rotation = character.transform.rotation;
			break;
		case EffectAnchor.CharacterFeet:
			position = character.transform.position;
			rotation = character.transform.rotation;
			break;
		}
	}

	private static ShotContext BuildReleasedShotContext(Player player)
	{
		if (player == null)
		{
			return null;
		}
		ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
		if (!TryGetDefinition(currentWeapon, out var def, out var prefabName))
		{
			return null;
		}
		if (!IsValidMultiStageWeapon(currentWeapon, def))
		{
			return null;
		}
		float rawProgress = GetRawProgress(player, currentWeapon);
		if (rawProgress <= 1.0001f)
		{
			return null;
		}
		float damageMultiplier = EvaluateDamageMultiplier(def, rawProgress);
		return new ShotContext
		{
			Player = player,
			Weapon = currentWeapon,
			PrefabName = prefabName,
			RawProgress = rawProgress,
			DamageMultiplier = damageMultiplier
		};
	}

	private static void UpdateMultiStageHud(Hud hud, Player player)
	{
		if (hud == null || player == null || player != Player.m_localPlayer || hud.m_crosshairBow == null)
		{
			RestoreHudSprite();
			return;
		}
		ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
		if (!TryGetDefinition(currentWeapon, out var def, out var _))
		{
			RestoreHudSprite();
			return;
		}
		if (!IsValidMultiStageWeapon(currentWeapon, def))
		{
			RestoreHudSprite();
			return;
		}
		float rawProgress = GetRawProgress(player, currentWeapon);
		if (rawProgress < 1f)
		{
			RestoreHudSprite();
			return;
		}
		int stage = GetStage(rawProgress);
		float stageProgress = GetStageProgress(rawProgress);
		StageHudDef stageHudDef = ((stage != 2) ? def.Stage3Hud : def.Stage2Hud);
		if (stageHudDef == null || stageHudDef.UseVanilla)
		{
			RestoreHudSprite();
			return;
		}
		float num = Mathf.Lerp(1f, 0.15f, stageProgress);
		hud.m_crosshairBow.gameObject.SetActive(value: true);
		hud.m_crosshairBow.transform.localScale = new Vector3(num, num, num);
		hud.m_crosshairBow.color = Color.Lerp(stageHudDef.StartColor, stageHudDef.FullColor, stageProgress);
		ApplyHudSprite(hud, stageHudDef.SpriteKey);
	}

	private static void ApplyHudSprite(Hud hud, string spriteKey)
	{
		if (hud == null || hud.m_crosshairBow == null)
		{
			return;
		}
		if (string.IsNullOrEmpty(spriteKey) || !s_crosshairSprites.TryGetValue(spriteKey, out var value) || value == null)
		{
			RestoreHudSprite();
			return;
		}
		if (!s_hudSpriteOverridden)
		{
			s_hudSpriteOverridden = true;
			s_hudSpriteOwner = hud;
			s_previousHudOverrideSprite = hud.m_crosshairBow.overrideSprite;
		}
		hud.m_crosshairBow.overrideSprite = value;
	}

	private static void RestoreHudSprite()
	{
		if (s_hudSpriteOverridden)
		{
			if (s_hudSpriteOwner != null && s_hudSpriteOwner.m_crosshairBow != null)
			{
				s_hudSpriteOwner.m_crosshairBow.overrideSprite = s_previousHudOverrideSprite;
			}
			s_hudSpriteOverridden = false;
			s_hudSpriteOwner = null;
			s_previousHudOverrideSprite = null;
			LogHud("Crosshair sprite restored.");
		}
	}

	private static string SafePlayerName(Player player)
	{
		if (player == null)
		{
			return "NULL";
		}
		try
		{
			return player.GetPlayerName();
		}
		catch
		{
			return player.name;
		}
	}

	private static void LogValidation(string message)
	{
	}

	private static void LogDraw(string message)
	{
	}

	private static void LogStage(string message)
	{
	}

	private static void LogEffects(string message)
	{
	}

	private static void LogDamage(string message)
	{
	}

	private static void LogHud(string message)
	{
	}

	private static void LogReset(string message)
	{
	}
}
