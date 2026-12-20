using System.Collections.Generic;
using EpicLoot.General;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class EitrBarrier
{
	[HarmonyPatch(typeof(Player), "Update")]
	private static class Player_Update_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				Tick(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			((Character)__instance).m_nview?.Register("el-ebhit", (long sender, Vector3 point, Vector3 facing) =>
			{
				OnHitFxRpc(point, facing);
			});
		}
	}

	public const float DefaultCooldown = 5f;

	public const float DefaultMinEitr = 5f;

	public const float DefaultDamagePerEitr = 1f;

	private const string CooldownKey = "Cooldown";

	private const string MinEitrKey = "MinEitr";

	private const string DamagePerEitrKey = "DamagePerEitr";

	private const float EmptyEitr = 0.5f;

	private const float HitFxInterval = 0.2f;

	private const float BarrierHue = 0.76f;

	private const string BubbleSource = "vfx_StaffShield";

	private const string HitFxSource = "fx_StaffShield_Hit";

	private const string BreakFxSource = "fx_StaffShield_Break";

	public const string BubblePrefab = "vfx_EL_EitrBarrier";

	public const string HitFxPrefab = "fx_EL_EitrBarrier_Hit";

	public const string BreakFxPrefab = "fx_EL_EitrBarrier_Break";

	private const string IconItem = "Eitr";

	private const string FallbackIconStatusEffect = "Staff_shield";

	private const string BarrierName = "EL_EitrBarrier";

	private static readonly int BarrierHash = "EL_EitrBarrier".GetStableHashCode();

	private const string BrokenName = "EL_EitrBarrierBroken";

	private static readonly int BrokenHash = "EL_EitrBarrierBroken".GetStableHashCode();

	private static GameObject _container;

	private static GameObject _bubble;

	private static GameObject _hitFx;

	private static GameObject _breakFx;

	private static SE_EitrBarrier _barrier;

	private static StatusEffect _broken;

	private static bool _iconMissingLogged;

	private static readonly HashSet<string> MissingLogged = new HashSet<string>();

	private static float _nextHitFx;

	private const string HitFxRpc = "el-ebhit";

	private static int _iconTextValue = -1;

	private static string _iconText = "";

	private static float Cooldown => EffectConfig.GetClamped(MagicEffectType.EitrBarrier, "Cooldown", 5f, 0.1f, 600f);

	private static float MinEitr => EffectConfig.GetClamped(MagicEffectType.EitrBarrier, "MinEitr", 5f, 0.5f, 1000f);

	private static float DamagePerEitr => EffectConfig.GetClamped(MagicEffectType.EitrBarrier, "DamagePerEitr", 1f, 0.1f, 100f);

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

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.EitrBarrier, (float value) => new object[3] { value, Cooldown, DamagePerEitr });
	}

	public static string GetIconText()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return "";
		}
		if (localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.EitrBarrier) <= 0f)
		{
			return "";
		}
		int num = Mathf.FloorToInt(localPlayer.m_eitr * DamagePerEitr / EitrRate);
		if (num != _iconTextValue)
		{
			_iconTextValue = num;
			_iconText = num.ToString();
		}
		return _iconText;
	}

	internal static void Absorb(Player player, HitData hit, Character attacker)
	{
		if (hit == null || player == null || player != Player.m_localPlayer || SharedCharacterRpcDamagePatch.IsSelfInflicted(player, hit, attacker))
		{
			return;
		}
		float num = Mathf.Clamp(player.GetTotalActiveMagicEffectValue(MagicEffectType.EitrBarrier), 0f, 100f);
		if (num <= 0f)
		{
			return;
		}
		float num2 = hit.m_damage.EpicLootGetTotalDamageAgainstPlayer();
		if (!(num2 <= 0f))
		{
			float damagePerEitr = DamagePerEitr;
			float eitrRate = EitrRate;
			float num3 = Mathf.Min(num2 * num / 100f, player.m_eitr * damagePerEitr / eitrRate);
			if (!(num3 <= 0f))
			{
				player.m_eitr = Mathf.Max(0f, player.m_eitr - num3 * eitrRate / damagePerEitr);
				player.m_eitrRegenTimer = Mathf.Max(player.m_eitrRegenTimer, player.m_eitrRegenDelay);
				hit.m_damage.Modify(1f - num3 / num2);
				PlayHitFx(player, hit);
			}
		}
	}

	private static void Tick(Player player)
	{
		SEMan sEMan = player.GetSEMan();
		bool flag = sEMan.HaveStatusEffect(BarrierHash);
		if (player.IsDead() || !player.HasActiveMagicEffect(MagicEffectType.EitrBarrier, out var _))
		{
			if (flag)
			{
				sEMan.RemoveStatusEffect(BarrierHash, quiet: true);
			}
		}
		else if (flag)
		{
			if (player.m_eitr < 0.5f)
			{
				Break(player);
			}
		}
		else if (!sEMan.HaveStatusEffect(BrokenHash) && !(player.m_eitr < MinEitr))
		{
			StatusEffect orCreateBarrier = GetOrCreateBarrier();
			if (orCreateBarrier != null)
			{
				sEMan.AddStatusEffect(orCreateBarrier, resetTime: false, 0, 0f, -1);
			}
		}
	}

	private static void Break(Player player)
	{
		SEMan sEMan = player.GetSEMan();
		sEMan.RemoveStatusEffect(BarrierHash, quiet: true);
		StatusEffect orCreateBroken = GetOrCreateBroken();
		if (orCreateBroken != null)
		{
			orCreateBroken.m_ttl = Cooldown;
			sEMan.AddStatusEffect(orCreateBroken, resetTime: true, 0, 0f, -1);
		}
		if (_breakFx != null)
		{
			Object.Instantiate(_breakFx, player.GetCenterPoint(), player.transform.rotation);
		}
	}

	private static void PlayHitFx(Player player, HitData hit)
	{
		if (!(_hitFx == null) && !(Time.time < _nextHitFx))
		{
			_nextHitFx = Time.time + 0.2f;
			Vector3 vector = ((hit.m_point != Vector3.zero) ? hit.m_point : player.GetCenterPoint());
			Vector3 vector2 = ((hit.m_dir.sqrMagnitude > 0.001f) ? (-hit.m_dir) : Vector3.zero);
			if (((Character)player).m_nview != null && ((Character)player).m_nview.IsValid())
			{
				((Character)player).m_nview.InvokeRPC(ZNetView.Everybody, "el-ebhit", vector, vector2);
			}
		}
	}

	private static void OnHitFxRpc(Vector3 point, Vector3 facing)
	{
		if (!(_hitFx == null) && (!(ZNet.instance != null) || !ZNet.instance.IsDedicated()))
		{
			Quaternion rotation = ((facing.sqrMagnitude > 0.001f) ? Quaternion.LookRotation(facing) : Quaternion.identity);
			LocalFx.Spawn(_hitFx, point, rotation);
		}
	}

	internal static void WarmupAtLoad(bool drawn)
	{
		if (drawn)
		{
			LocalFx.Prewarm(_hitFx, scaled: false);
		}
	}

	private static StatusEffect GetOrCreateBarrier()
	{
		if (_barrier != null)
		{
			return _barrier;
		}
		Sprite icon = GetIcon();
		if (icon == null)
		{
			return null;
		}
		SE_EitrBarrier sE_EitrBarrier = ScriptableObject.CreateInstance<SE_EitrBarrier>();
		sE_EitrBarrier.name = "EL_EitrBarrier";
		sE_EitrBarrier.m_name = "$mod_epicloot_se_eitrbarrier";
		sE_EitrBarrier.m_icon = icon;
		sE_EitrBarrier.m_ttl = 0f;
		if (_bubble != null)
		{
			sE_EitrBarrier.m_startEffects = new EffectList
			{
				m_effectPrefabs = new EffectList.EffectData[1]
				{
					new EffectList.EffectData
					{
						m_prefab = _bubble,
						m_enabled = true,
						m_attach = true,
						m_scale = true
					}
				}
			};
		}
		_barrier = sE_EitrBarrier;
		return _barrier;
	}

	private static StatusEffect GetOrCreateBroken()
	{
		if (_broken != null)
		{
			return _broken;
		}
		Sprite icon = GetIcon();
		if (icon == null)
		{
			return null;
		}
		StatusEffect statusEffect = ScriptableObject.CreateInstance<StatusEffect>();
		statusEffect.name = "EL_EitrBarrierBroken";
		statusEffect.m_name = "$mod_epicloot_se_eitrbarrier_broken";
		statusEffect.m_icon = icon;
		statusEffect.m_ttl = Cooldown;
		statusEffect.m_cooldownIcon = true;
		_broken = statusEffect;
		return _broken;
	}

	private static Sprite GetIcon()
	{
		ObjectDB instance = ObjectDB.instance;
		if (instance == null || _iconMissingLogged)
		{
			return null;
		}
		Sprite sprite = instance.GetItemPrefab("Eitr")?.GetComponent<ItemDrop>()?.m_itemData.GetIcon();
		if (sprite == null)
		{
			sprite = instance.GetStatusEffect("Staff_shield".GetStableHashCode())?.m_icon;
		}
		if (sprite == null && !_iconMissingLogged)
		{
			_iconMissingLogged = true;
			EpicLoot.LogWarning("[EitrBarrier] could not find the 'Eitr' or 'Staff_shield' icon; the barrier will not rise.");
		}
		return sprite;
	}

	public static void RegisterPrefabs()
	{
		ZNetScene instance = ZNetScene.instance;
		if (!(instance == null))
		{
			if (_bubble == null)
			{
				_bubble = BuildTemplate(instance, "vfx_StaffShield", "vfx_EL_EitrBarrier");
				_barrier = null;
			}
			if (_hitFx == null)
			{
				_hitFx = BuildTemplate(instance, "fx_StaffShield_Hit", "fx_EL_EitrBarrier_Hit");
			}
			if (_breakFx == null)
			{
				_breakFx = BuildTemplate(instance, "fx_StaffShield_Break", "fx_EL_EitrBarrier_Break");
			}
			Register(instance, _bubble, "vfx_EL_EitrBarrier");
			Register(instance, _hitFx, "fx_EL_EitrBarrier_Hit");
			Register(instance, _breakFx, "fx_EL_EitrBarrier_Break");
		}
	}

	private static void Register(ZNetScene zns, GameObject template, string name)
	{
		if (!(template == null))
		{
			if (!zns.m_prefabs.Contains(template))
			{
				zns.m_prefabs.Add(template);
			}
			zns.m_namedPrefabs[name.GetStableHashCode()] = template;
		}
	}

	private static GameObject BuildTemplate(ZNetScene zns, string sourceName, string name)
	{
		GameObject prefab = zns.GetPrefab(sourceName);
		if (prefab == null)
		{
			if (MissingLogged.Add(sourceName))
			{
				EpicLoot.LogWarning("[EitrBarrier] could not find the '" + sourceName + "' prefab; that part of the barrier will not show.");
			}
			return null;
		}
		if (_container == null)
		{
			_container = new GameObject("EL_EitrBarrierContainer");
			_container.SetActive(value: false);
			Object.DontDestroyOnLoad(_container);
		}
		GameObject gameObject = Object.Instantiate(prefab, _container.transform);
		gameObject.name = name;
		Recolor(gameObject);
		return gameObject;
	}

	private static void Recolor(GameObject root)
	{
		Dictionary<Material, Material> dictionary = new Dictionary<Material, Material>();
		Renderer[] componentsInChildren = root.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			Material[] sharedMaterials = renderer.sharedMaterials;
			for (int j = 0; j < sharedMaterials.Length; j++)
			{
				Material material = sharedMaterials[j];
				if (!(material == null))
				{
					if (!dictionary.TryGetValue(material, out var value))
					{
						value = new Material(material)
						{
							name = material.name + "_eitrbarrier"
						};
						RecolorProperty(value, "_Color");
						RecolorProperty(value, "_TintColor");
						RecolorProperty(value, "_EmissionColor");
						dictionary[material] = value;
					}
					sharedMaterials[j] = value;
				}
			}
			renderer.sharedMaterials = sharedMaterials;
		}
		Light[] componentsInChildren2 = root.GetComponentsInChildren<Light>(includeInactive: true);
		foreach (Light obj in componentsInChildren2)
		{
			obj.color = Shift(obj.color);
		}
		ParticleSystem[] componentsInChildren3 = root.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem obj2 in componentsInChildren3)
		{
			ParticleSystem.MainModule main = obj2.main;
			main.startColor = Shift(main.startColor);
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = obj2.colorOverLifetime;
			if (colorOverLifetime.enabled)
			{
				colorOverLifetime.color = Shift(colorOverLifetime.color);
			}
		}
	}

	private static void RecolorProperty(Material material, string property)
	{
		if (material.HasProperty(property))
		{
			material.SetColor(property, Shift(material.GetColor(property)));
		}
	}

	private static Color Shift(Color color)
	{
		Color.RGBToHSV(color, out var _, out var S, out var V);
		if (S < 0.05f)
		{
			return color;
		}
		Color result = Color.HSVToRGB(0.76f, S, V, hdr: true);
		result.a = color.a;
		return result;
	}

	private static Gradient Shift(Gradient gradient)
	{
		if (gradient == null)
		{
			return null;
		}
		GradientColorKey[] colorKeys = gradient.colorKeys;
		for (int i = 0; i < colorKeys.Length; i++)
		{
			colorKeys[i].color = Shift(colorKeys[i].color);
		}
		Gradient gradient2 = new Gradient();
		gradient2.mode = gradient.mode;
		gradient2.SetKeys(colorKeys, gradient.alphaKeys);
		return gradient2;
	}

	private static ParticleSystem.MinMaxGradient Shift(ParticleSystem.MinMaxGradient gradient)
	{
		switch (gradient.mode)
		{
		case ParticleSystemGradientMode.Color:
			return new ParticleSystem.MinMaxGradient(Shift(gradient.color));
		case ParticleSystemGradientMode.TwoColors:
			return new ParticleSystem.MinMaxGradient(Shift(gradient.colorMin), Shift(gradient.colorMax));
		case ParticleSystemGradientMode.Gradient:
			return new ParticleSystem.MinMaxGradient(Shift(gradient.gradient));
		case ParticleSystemGradientMode.TwoGradients:
			return new ParticleSystem.MinMaxGradient(Shift(gradient.gradientMin), Shift(gradient.gradientMax));
		case ParticleSystemGradientMode.RandomColor:
		{
			ParticleSystem.MinMaxGradient result = new ParticleSystem.MinMaxGradient(Shift(gradient.gradient));
			result.mode = ParticleSystemGradientMode.RandomColor;
			return result;
		}
		default:
			return gradient;
		}
	}
}
