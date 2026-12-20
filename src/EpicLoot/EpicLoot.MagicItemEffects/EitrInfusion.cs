using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using EpicLoot.Config;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace EpicLoot.MagicItemEffects;

public static class EitrInfusion
{
	public enum Element
	{
		None,
		Fire,
		Frost,
		Lightning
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

	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
			{
				__instance.gameObject.AddComponent<EitrInfusionAura>();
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

	[HarmonyPatch(typeof(Player), "UpdateDodge")]
	private static class Player_UpdateDodge_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Player __instance, out float __state)
		{
			__state = float.NaN;
			if (_castUntil > 0f && (object)__instance == _owner)
			{
				__state = __instance.m_queuedDodgeTimer;
				__instance.m_queuedDodgeTimer = 0f;
			}
		}

		[HarmonyPostfix]
		private static void Postfix(Player __instance, float dt, float __state)
		{
			if (!float.IsNaN(__state))
			{
				__instance.m_queuedDodgeTimer = __state - dt;
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UpdateStats", new Type[] { typeof(float) })]
	private static class Player_UpdateStats_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Player __instance)
		{
			if (IsInfused && (object)__instance == _owner)
			{
				PauseEitrRegen(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(KeyHints), "UpdateHints")]
	private static class KeyHints_UpdateHints_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(KeyHints __instance)
		{
			InfuseHint.Refresh(__instance);
		}
	}

	public const float DefaultMinEitr = 20f;

	public const float DefaultEitrPerSecond = 4f;

	public const float DefaultMaxSeconds = 0f;

	private const string MinEitrKey = "MinEitr";

	private const string EitrPerSecondKey = "EitrPerSecond";

	private const string MaxSecondsKey = "MaxSeconds";

	private const float MinTopUp = 0.5f;

	private const string IndicatorName = "EL_EitrInfusion";

	private static readonly int IndicatorHash = "EL_EitrInfusion".GetStableHashCode();

	private const string IconItem = "Eitr";

	private const string FallbackIconItem = "MeadEitrMinor";

	private const string TopUpSfx = "sfx_Potion_eitr_minor";

	internal static readonly int AuraZdoHash = "el-einf".GetStableHashCode();

	internal const int ElementCount = 4;

	private const string CastAnimation = "recharge_lightningstaff";

	private const string CastDoneTrigger = "recharge_lightningstaff_done";

	private const float CastSeconds = 1f;

	private const float PressBufferSeconds = 0.5f;

	private const string ShrugEmote = "shrug";

	private static readonly string[] ElementIconItems = new string[4] { null, "SwordDyrnwyn", "SwordMistwalker", "SwordNiedhoggLightning" };

	private static readonly string[] IgniteSfx = new string[4] { null, "sfx_FireAddFuel", "sfx_Frost_Start", "sfx_weapons_lightning_enable" };

	private static readonly Sprite[] ElementIcons = new Sprite[4];

	private static StatusEffect _indicator;

	private static bool _iconMissingLogged;

	private static readonly HashSet<string> MissingFxLogged = new HashSet<string>();

	private static readonly SetAbilityKeyHint InfuseHint = new SetAbilityKeyHint("EL_EitrInfusion", "$mod_epicloot_eitrinfusion_hint", () => CanShowHint(Player.m_localPlayer), () => ELConfig.EitrInfusionKey, () => ELConfig.EitrInfusionGamepadButton);

	private static Player _owner;

	private static bool _hasSet;

	private static float _infusedUntil;

	private static Element _element;

	private static int _publishedAura = -1;

	private static float _castUntil;

	private static float _pressedUntil;

	private static float MinEitr => EffectConfig.GetClamped(MagicEffectType.EitrInfusion, "MinEitr", 20f, 1f, 1000f);

	private static float EitrPerSecond => EffectConfig.GetClamped(MagicEffectType.EitrInfusion, "EitrPerSecond", 4f, 0.1f, 100f);

	private static float MaxSeconds => EffectConfig.GetClamped(MagicEffectType.EitrInfusion, "MaxSeconds", 0f, 0f, 3600f);

	private static float EitrRate
	{
		get
		{
			if (!(Game.m_eitrRate > 0f))
			{
				return 1f;
			}
			return Game.m_eitrRate;
		}
	}

	public static bool IsInfused
	{
		get
		{
			if (_owner != null && _owner == Player.m_localPlayer)
			{
				return Time.time < _infusedUntil;
			}
			return false;
		}
	}

	public static float SecondsLeft
	{
		get
		{
			if (!IsInfused)
			{
				return 0f;
			}
			return _infusedUntil - Time.time;
		}
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.EitrInfusion, (float value) => new object[3] { value, MinEitr, EitrPerSecond });
	}

	private static void SyncOwner(Player player)
	{
		if (!(_owner == player))
		{
			_owner = player;
			_hasSet = false;
			_infusedUntil = 0f;
			_element = Element.None;
			_publishedAura = -1;
			_castUntil = 0f;
			_pressedUntil = 0f;
		}
	}

	private static bool CanShowHint(Player player)
	{
		if (player == null || player != _owner || !_hasSet || player.IsDead())
		{
			return false;
		}
		if (!IsInfused)
		{
			return player.GetEitr() >= MinEitr;
		}
		return player.GetEitr() >= 0.5f;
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
		_hasSet = player.HasActiveMagicEffect(MagicEffectType.EitrInfusion, out var _);
		HandleKey(player);
		RunPendingPress(player);
		UpdateCast(player);
		PublishAura(player);
	}

	private static void HandleKey(Player player)
	{
		KeyCode key = Bound(ELConfig.EitrInfusionKey);
		KeyCode keyCode = Bound(ELConfig.EitrInfusionGamepadButton);
		bool flag = KeyDown(key);
		bool flag2 = SetAbilityKeys.GamepadButtonDown(player, keyCode);
		if ((flag || flag2) && _hasSet && ((Character)player).TakeInput() && !Hud.InRadial() && !player.IsDead())
		{
			if (flag)
			{
				OverwhelmingLaunch.ConsumeKey(key, refresh: true);
			}
			if (flag2)
			{
				OverwhelmingLaunch.ConsumeKey(keyCode, refresh: true);
			}
			_pressedUntil = Time.time + 0.5f;
		}
	}

	private static void RunPendingPress(Player player)
	{
		if (!(_pressedUntil <= 0f))
		{
			if (Time.time > _pressedUntil || !_hasSet || player.IsDead())
			{
				_pressedUntil = 0f;
			}
			else if (CanCast(player))
			{
				_pressedUntil = 0f;
				TryInfuse(player);
			}
		}
	}

	private static bool CanCast(Player player)
	{
		if (_castUntil > 0f)
		{
			return true;
		}
		if (((Character)player).m_zanim != null && !player.InAttack() && !player.InDodge() && !player.IsStaggering() && !player.InMinorAction() && !player.IsAttached())
		{
			return !player.IsSwimming();
		}
		return false;
	}

	private static void OnLocalPlayerFixedUpdate(Player player)
	{
		KeyCode key = Bound(ELConfig.EitrInfusionKey);
		KeyCode keyCode = Bound(ELConfig.EitrInfusionGamepadButton);
		bool flag = KeyHeld(key);
		bool flag2 = SetAbilityKeys.GamepadButtonHeld(player, keyCode);
		if ((flag || flag2) && _hasSet && !(player != _owner) && ((Character)player).TakeInput())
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

	private static void TryInfuse(Player player)
	{
		if (!player.HasActiveMagicEffect(MagicEffectType.EitrInfusion, out var _))
		{
			return;
		}
		bool isInfused = IsInfused;
		float eitr = player.GetEitr();
		if ((!isInfused && eitr < MinEitr) || (isInfused && eitr < 0.5f))
		{
			Hud.instance?.EitrBarEmptyFlash();
			if (!isInfused)
			{
				player.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$mod_epicloot_eitrinfusion_noeitr", MinEitr.ToString("0")));
				if (((Character)player).m_moveDir == Vector3.zero)
				{
					player.StartEmote("shrug");
				}
			}
			return;
		}
		float time = Time.time;
		if (!isInfused)
		{
			_element = LockElement(player);
			_infusedUntil = time;
		}
		float num = EitrPerSecond * EitrRate;
		float num2 = eitr / num;
		float maxSeconds = MaxSeconds;
		if (maxSeconds > 0f)
		{
			num2 = Mathf.Clamp(time + maxSeconds - _infusedUntil, 0f, num2);
			if (isInfused && num2 <= 0f)
			{
				return;
			}
		}
		_infusedUntil += num2;
		player.m_eitr = Mathf.Max(0f, eitr - num2 * num);
		PauseEitrRegen(player);
		if (isInfused)
		{
			SpawnNetworkedFx("sfx_Potion_eitr_minor", player.transform.position, player.transform.rotation);
		}
		ShowIndicator(player);
		StartCast(player);
		EpicLoot.Log(string.Format("[EitrInfusion] {0} with {1:0.#} eitr: +{2:0.#} s ", isInfused ? "Topped up" : "Started", num2 * num, num2) + $"({SecondsLeft:0.#} s left), element {_element}.");
	}

	private static Element LockElement(Player player)
	{
		SEMan sEMan = player.GetSEMan();
		if (sEMan.HaveStatusEffect(SEMan.s_statusEffectLightning))
		{
			return Element.Lightning;
		}
		if (sEMan.HaveStatusEffect(SEMan.s_statusEffectFrost))
		{
			return Element.Frost;
		}
		if (sEMan.HaveStatusEffect(SEMan.s_statusEffectBurning) || sEMan.HaveStatusEffect(SEMan.s_statusEffectCampFire))
		{
			return Element.Fire;
		}
		return Element.None;
	}

	private static void PauseEitrRegen(Player player)
	{
		player.m_eitrRegenTimer = Mathf.Max(player.m_eitrRegenTimer, player.m_eitrRegenDelay);
	}

	private static void StartCast(Player player)
	{
		if (_castUntil > 0f)
		{
			_castUntil = Time.time + 1f;
			return;
		}
		if (player.InEmote())
		{
			((Character)player).StopEmote();
		}
		((Character)player).m_zanim.SetBool("recharge_lightningstaff", value: true);
		_castUntil = Time.time + 1f;
	}

	private static void UpdateCast(Player player)
	{
		if (!(_castUntil <= 0f) && !(Time.time < _castUntil))
		{
			_castUntil = 0f;
			((Character)player).m_zanim.SetBool("recharge_lightningstaff", value: false);
			if (!player.IsDead())
			{
				((Character)player).m_zanim.SetTrigger("recharge_lightningstaff_done");
			}
		}
	}

	private static void PublishAura(Player player)
	{
		int num = (int)((IsInfused && _hasSet) ? (_element + 1) : Element.None);
		if (num != _publishedAura)
		{
			ZDO zDO = ((((Character)player).m_nview != null && ((Character)player).m_nview.IsValid()) ? ((Character)player).m_nview.GetZDO() : null);
			if (zDO != null)
			{
				_publishedAura = num;
				zDO.Set(AuraZdoHash, num);
			}
		}
	}

	internal static void PlayIgnite(Element element, Vector3 position)
	{
		string text = IgniteSfx[(int)element];
		GameObject gameObject = ((text != null) ? FindFxPrefab(text, localCopy: true) : null);
		if (gameObject != null)
		{
			LocalFx.Spawn(gameObject, position, Quaternion.identity);
		}
	}

	internal static void WarmupAtLoad(bool drawn)
	{
		if (!drawn)
		{
			return;
		}
		EitrInfusionAura.BuildTemplates();
		string[] igniteSfx = IgniteSfx;
		foreach (string text in igniteSfx)
		{
			if (text != null)
			{
				LocalFx.Prewarm(FindFxPrefab(text, localCopy: true), scaled: false);
			}
		}
	}

	public static void AddInfusedDamage(Player player, ItemDrop.ItemData item, ref HitData.DamageTypes damages)
	{
		if (player == null || !IsInfused || player != _owner || item == null || item != player.GetCurrentWeapon() || !player.HasActiveMagicEffect(MagicEffectType.EitrInfusion, out var effectValue, 0.01f))
		{
			return;
		}
		float best = damages.m_blunt;
		int kind = 0;
		Consider(damages.m_slash, 1, ref best, ref kind);
		Consider(damages.m_pierce, 2, ref best, ref kind);
		Consider(damages.m_fire, 3, ref best, ref kind);
		Consider(damages.m_frost, 4, ref best, ref kind);
		Consider(damages.m_lightning, 5, ref best, ref kind);
		Consider(damages.m_poison, 6, ref best, ref kind);
		Consider(damages.m_spirit, 7, ref best, ref kind);
		if (best <= 0f)
		{
			return;
		}
		float num = best * effectValue;
		switch (_element)
		{
		case Element.Fire:
			damages.m_fire += num;
			return;
		case Element.Frost:
			damages.m_frost += num;
			return;
		case Element.Lightning:
			damages.m_lightning += num;
			return;
		}
		switch (kind)
		{
		case 0:
			damages.m_blunt += num;
			break;
		case 1:
			damages.m_slash += num;
			break;
		case 2:
			damages.m_pierce += num;
			break;
		case 3:
			damages.m_fire += num;
			break;
		case 4:
			damages.m_frost += num;
			break;
		case 5:
			damages.m_lightning += num;
			break;
		case 6:
			damages.m_poison += num;
			break;
		case 7:
			damages.m_spirit += num;
			break;
		}
	}

	private static void Consider(float amount, int index, ref float best, ref int kind)
	{
		if (amount > best)
		{
			best = amount;
			kind = index;
		}
	}

	private static void ShowIndicator(Player player)
	{
		SEMan sEMan = player.GetSEMan();
		if (sEMan.HaveStatusEffect(IndicatorHash))
		{
			return;
		}
		StatusEffect orCreateIndicator = GetOrCreateIndicator();
		if (orCreateIndicator == null)
		{
			return;
		}
		StatusEffect statusEffect = sEMan.AddStatusEffect(orCreateIndicator, resetTime: false, 0, 0f, -1);
		if (statusEffect != null)
		{
			statusEffect.m_name = IndicatorToken(_element);
			Sprite elementIcon = GetElementIcon(_element);
			if (elementIcon != null)
			{
				statusEffect.m_icon = elementIcon;
			}
		}
	}

	private static Sprite GetElementIcon(Element element)
	{
		if (ElementIcons[(int)element] == null && ElementIconItems[(int)element] != null)
		{
			ElementIcons[(int)element] = ObjectDB.instance?.GetItemPrefab(ElementIconItems[(int)element])?.GetComponent<ItemDrop>()?.m_itemData.GetIcon();
		}
		return ElementIcons[(int)element];
	}

	private static string IndicatorToken(Element element)
	{
		return element switch
		{
			Element.Fire => "$mod_epicloot_se_eitrinfusion_fire",
			Element.Frost => "$mod_epicloot_se_eitrinfusion_frost",
			Element.Lightning => "$mod_epicloot_se_eitrinfusion_lightning",
			_ => "$mod_epicloot_se_eitrinfusion",
		};
	}

	private static StatusEffect GetOrCreateIndicator()
	{
		if (_indicator != null)
		{
			return _indicator;
		}
		ObjectDB instance = ObjectDB.instance;
		Sprite sprite = instance?.GetItemPrefab("Eitr")?.GetComponent<ItemDrop>()?.m_itemData.GetIcon() ?? instance?.GetItemPrefab("MeadEitrMinor")?.GetComponent<ItemDrop>()?.m_itemData.GetIcon();
		if (sprite == null)
		{
			if (!_iconMissingLogged)
			{
				_iconMissingLogged = true;
				EpicLoot.LogWarning("[EitrInfusion] could not find the 'Eitr' or 'MeadEitrMinor' icon; the HUD indicator will not display.");
			}
			return null;
		}
		SE_EitrInfusion sE_EitrInfusion = ScriptableObject.CreateInstance<SE_EitrInfusion>();
		sE_EitrInfusion.name = "EL_EitrInfusion";
		sE_EitrInfusion.m_name = "$mod_epicloot_se_eitrinfusion";
		sE_EitrInfusion.m_icon = sprite;
		sE_EitrInfusion.m_ttl = 0f;
		List<EffectList.EffectData> list = new List<EffectList.EffectData>();
		AddEffect(list, "sfx_Potion_eitr_minor");
		if (list.Count > 0)
		{
			sE_EitrInfusion.m_startEffects = new EffectList
			{
				m_effectPrefabs = list.ToArray()
			};
		}
		_indicator = sE_EitrInfusion;
		return _indicator;
	}

	private static void AddEffect(List<EffectList.EffectData> effects, string name)
	{
		GameObject gameObject = FindFxPrefab(name);
		if (gameObject != null)
		{
			effects.Add(new EffectList.EffectData
			{
				m_prefab = gameObject,
				m_enabled = true,
				m_attach = false
			});
		}
	}

	private static void SpawnNetworkedFx(string name, Vector3 position, Quaternion rotation)
	{
		GameObject gameObject = FindFxPrefab(name);
		if (gameObject != null)
		{
			UnityEngine.Object.Instantiate(gameObject, position, rotation);
		}
	}

	private static GameObject FindFxPrefab(string name, bool localCopy = false)
	{
		object obj;
		if (localCopy)
		{
			obj = WeaponAuraKit.FindPrefab(name);
		}
		else
		{
			obj = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(name) : null);
		}
		if ((UnityEngine.Object)obj == null && MissingFxLogged.Add(name))
		{
			EpicLoot.LogWarning("[EitrInfusion] could not find the '" + name + "' prefab; playing without it.");
		}
		return (GameObject)obj;
	}
}
