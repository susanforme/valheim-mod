using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace EpicLoot.MagicItemEffects;

public static class SniperVisuals
{
	[HarmonyPatch(typeof(Projectile), "OnHit")]
	private static class Projectile_OnHit_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Projectile __instance, out bool __state)
		{
			__state = __instance.m_didHit;
		}

		[HarmonyPostfix]
		private static void Postfix(Projectile __instance, bool __state, Vector3 hitPoint, Vector3 normal)
		{
			if (!__state && __instance.m_didHit && __instance.TryGetComponent<SniperArrowMarker>(out var component) && component.Local)
			{
				SendImpact(hitPoint, normal);
			}
		}
	}

	[HarmonyPatch(typeof(Projectile), "RPC_OnHit")]
	private static class Projectile_RPC_OnHit_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Projectile __instance)
		{
			if (__instance.TryGetComponent<SniperArrowMarker>(out var component) && component.Fx != null)
			{
				component.Fx.Fade();
			}
		}
	}

	[HarmonyPatch(typeof(ZNetScene), "CreateObject")]
	private static class ZNetScene_CreateObject_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(GameObject __result, ZDO zdo)
		{
			if (__result != null && zdo != null && Drawn && zdo.GetBool(ArrowZdoHash) && __result.TryGetComponent<Projectile>(out var component))
			{
				SniperArrowFx.Attach(component, local: false);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			((Character)__instance).m_nview?.Register("el-snhit", (long sender, Vector3 point, Vector3 normal) =>
			{
				OnImpact(point, normal);
			});
			if (Drawn)
			{
				__instance.gameObject.AddComponent<SniperCharge>();
			}
		}
	}

	internal static readonly Color Gold = new Color(1f, 0.76f, 0.23f);

	internal static readonly Color PaleGold = new Color(1f, 0.91f, 0.66f);

	private static readonly Color LightGold = new Color(1f, 0.78f, 0.35f);

	internal static readonly int DrawZdoHash = "el-snpd".GetStableHashCode();

	internal static readonly int ArrowZdoHash = "el-snipe".GetStableHashCode();

	private const string ImpactRpc = "el-snhit";

	private const string SparksSource = "Sparkler/attach/equiped/vfx_Firework_Sparkler";

	private const string FlareSource = "Sparkler/attach/equiped/vfx_Firework_Sparkler/Flare";

	private const string HaloSource = "bow_projectile_fire/visual/flare";

	private const string BurstSource = "fx_crit/particles";

	private const string LogTag = "Sniper";

	private const float FlashSeconds = 1f;

	private const float ImpactSeconds = 1.5f;

	private static GameObject _templateRoot;

	private static bool _built;

	internal static GameObject ChargeTemplate { get; private set; }

	internal static GameObject FlashTemplate { get; private set; }

	internal static GameObject ArrowTemplate { get; private set; }

	internal static GameObject ImpactTemplate { get; private set; }

	internal static bool Drawn { get; } = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;

	internal static void WarmupAtLoad(bool drawn)
	{
		if (drawn)
		{
			BuildTemplates();
		}
	}

	internal static void BuildTemplates()
	{
		if (!_built && !(ZNetScene.instance == null))
		{
			_built = true;
			_templateRoot = new GameObject("EL_SniperTemplates");
			_templateRoot.SetActive(value: false);
			Object.DontDestroyOnLoad(_templateRoot);
			ChargeTemplate = BuildCharge();
			FlashTemplate = BuildFlash();
			ArrowTemplate = BuildArrow();
			ImpactTemplate = BuildImpact();
		}
	}

	internal static void MarkArrow(Projectile projectile)
	{
		ZNetView component = projectile.GetComponent<ZNetView>();
		if (component != null && component.IsValid() && component.IsOwner())
		{
			component.GetZDO().Set(ArrowZdoHash, value: true);
		}
		SniperArrowFx.Attach(projectile, local: true);
	}

	private static void SendImpact(Vector3 point, Vector3 normal)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && ((Character)localPlayer).m_nview != null && ((Character)localPlayer).m_nview.IsValid())
		{
			((Character)localPlayer).m_nview.InvokeRPC(ZNetView.Everybody, "el-snhit", point, normal);
		}
	}

	private static void OnImpact(Vector3 point, Vector3 normal)
	{
		if (Drawn)
		{
			BuildTemplates();
			if (ImpactTemplate != null)
			{
				Quaternion rotation = ((normal.sqrMagnitude > 0.001f) ? Quaternion.LookRotation(normal) : Quaternion.identity);
				Object.Destroy(Object.Instantiate(ImpactTemplate, point, rotation), 1.5f);
			}
		}
	}

	internal static void SpawnFlash(Vector3 position)
	{
		if (FlashTemplate != null)
		{
			Object.Destroy(Object.Instantiate(FlashTemplate, position, Quaternion.identity), 1f);
		}
	}

	private static GameObject BuildCharge()
	{
		GameObject gameObject = NewRoot("EL_SniperCharge");
		ParticleSystem particleSystem = Copy("Sparkler/attach/equiped/vfx_Firework_Sparkler", gameObject.transform, "Sparks");
		if (particleSystem != null)
		{
			ParticleSystem.MainModule main = particleSystem.main;
			main.simulationSpace = ParticleSystemSimulationSpace.Local;
			main.scalingMode = ParticleSystemScalingMode.Local;
			main.startLifetime = 0.42f;
			main.startSpeed = -1.4f;
			main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.05f);
			main.maxParticles = 64;
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.enabled = true;
			shape.shapeType = ParticleSystemShapeType.Sphere;
			shape.radius = 0.6f;
			shape.radiusThickness = 0f;
			WeaponAuraKit.Tint(particleSystem, Gold, PaleGold);
			WeaponAuraKit.SetRate(particleSystem, 0f);
		}
		ParticleSystem particleSystem2 = Copy("Sparkler/attach/equiped/vfx_Firework_Sparkler/Flare", gameObject.transform, "Core");
		if (particleSystem2 != null)
		{
			ParticleSystem.MainModule main2 = particleSystem2.main;
			main2.simulationSpace = ParticleSystemSimulationSpace.Local;
			main2.scalingMode = ParticleSystemScalingMode.Local;
			main2.startLifetime = 0.2f;
			main2.startSpeed = 0f;
			main2.startSize = 0.2f;
			main2.startDelay = 0f;
			ParticleSystem.ShapeModule shape2 = particleSystem2.shape;
			shape2.enabled = false;
			WeaponAuraKit.Tint(particleSystem2, WithAlpha(Gold, 0.6f), WithAlpha(PaleGold, 0.6f));
			WeaponAuraKit.SetRate(particleSystem2, 0f);
			main2.maxParticles = 16;
		}
		WeaponAuraKit.AddLight(gameObject.transform, LightGold, 0f, 1.5f).enabled = false;
		return gameObject;
	}

	private static GameObject BuildFlash()
	{
		GameObject gameObject = NewRoot("EL_SniperFlash");
		ParticleSystem particleSystem = WeaponAuraKit.FindSparkleSource();
		if (particleSystem != null)
		{
			ParticleSystem system = WeaponAuraKit.CopySystem(particleSystem, gameObject.transform, "Star");
			OneShot(system, 1, 0.4f, 0.9f);
			WeaponAuraKit.Tint(system, PaleGold, Color.white);
		}
		ParticleSystem particleSystem2 = Copy("Sparkler/attach/equiped/vfx_Firework_Sparkler/Flare", gameObject.transform, "Puff");
		if (particleSystem2 != null)
		{
			OneShot(particleSystem2, 1, 0.25f, 1.4f);
			WeaponAuraKit.Tint(particleSystem2, WithAlpha(Gold, 0.8f), WithAlpha(PaleGold, 0.8f));
		}
		AddPulse(gameObject.transform, 3f, 4f, 0.3f);
		return gameObject;
	}

	private static GameObject BuildArrow()
	{
		GameObject gameObject = NewRoot("EL_SniperArrow");
		ParticleSystem particleSystem = Copy("bow_projectile_fire/visual/flare", gameObject.transform, "Halo");
		if (particleSystem != null)
		{
			ParticleSystem.MainModule main = particleSystem.main;
			main.simulationSpace = ParticleSystemSimulationSpace.Local;
			main.scalingMode = ParticleSystemScalingMode.Local;
			main.startLifetime = 0.15f;
			main.startSpeed = 0f;
			main.startSize = 1.1f;
			main.startDelay = 0.05f;
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.enabled = false;
			WeaponAuraKit.Tint(particleSystem, WithAlpha(Gold, 0.4f), WithAlpha(PaleGold, 0.4f));
			WeaponAuraKit.SetRate(particleSystem, 30f);
		}
		ParticleSystem particleSystem2 = Copy("Sparkler/attach/equiped/vfx_Firework_Sparkler", gameObject.transform, "Trail");
		if (particleSystem2 != null)
		{
			ParticleSystem.MainModule main2 = particleSystem2.main;
			main2.simulationSpace = ParticleSystemSimulationSpace.World;
			main2.scalingMode = ParticleSystemScalingMode.Local;
			main2.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
			main2.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.5f);
			main2.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
			main2.maxParticles = 160;
			ParticleSystem.ShapeModule shape2 = particleSystem2.shape;
			shape2.enabled = true;
			shape2.shapeType = ParticleSystemShapeType.Sphere;
			shape2.radius = 0.05f;
			WeaponAuraKit.Tint(particleSystem2, Gold, PaleGold);
			ParticleSystem.EmissionModule emission = particleSystem2.emission;
			emission.enabled = true;
			emission.rateOverTime = 0f;
			emission.rateOverDistance = 1.5f;
			emission.burstCount = 0;
		}
		WeaponAuraKit.AddLight(gameObject.transform, LightGold, 1.6f, 5f);
		gameObject.AddComponent<SniperArrowFx>();
		return gameObject;
	}

	private static GameObject BuildImpact()
	{
		GameObject gameObject = NewRoot("EL_SniperImpact");
		ParticleSystem particleSystem = Copy("fx_crit/particles", gameObject.transform, "Burst");
		if (particleSystem != null)
		{
			OneShot(particleSystem, 24, -1f, -1f);
			WeaponAuraKit.ClampLifetime(particleSystem, 1.2f);
			WeaponAuraKit.Tint(particleSystem, Gold, Color.Lerp(PaleGold, Color.white, 0.5f));
		}
		ParticleSystem particleSystem2 = Copy("Sparkler/attach/equiped/vfx_Firework_Sparkler/Flare", gameObject.transform, "Flash");
		if (particleSystem2 != null)
		{
			OneShot(particleSystem2, 1, 0.3f, 1.6f);
			WeaponAuraKit.Tint(particleSystem2, WithAlpha(Gold, 0.8f), WithAlpha(PaleGold, 0.8f));
		}
		AddPulse(gameObject.transform, 3f, 6f, 0.35f);
		return gameObject;
	}

	private static GameObject NewRoot(string name)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.layer = LayerMask.NameToLayer("effect");
		gameObject.transform.SetParent(_templateRoot.transform, worldPositionStays: false);
		return gameObject;
	}

	private static ParticleSystem Copy(string path, Transform parent, string name)
	{
		Transform transform = WeaponAuraKit.FindSource(path, "Sniper");
		ParticleSystem particleSystem = ((transform != null) ? transform.GetComponent<ParticleSystem>() : null);
		if (!(particleSystem != null))
		{
			return null;
		}
		return WeaponAuraKit.CopySystem(particleSystem, parent, name);
	}

	private static void OneShot(ParticleSystem system, int count, float lifetime, float size)
	{
		ParticleSystem.MainModule main = system.main;
		main.loop = false;
		main.playOnAwake = true;
		main.startDelay = 0f;
		if (lifetime > 0f)
		{
			main.startLifetime = lifetime;
		}
		if (size > 0f)
		{
			main.startSize = size;
		}
		main.duration = Mathf.Max(0.05f, WeaponAuraKit.MaxLifetime(system));
		main.maxParticles = Mathf.Max(main.maxParticles, count);
		ParticleSystem.EmissionModule emission = system.emission;
		emission.enabled = true;
		emission.rateOverTime = 0f;
		emission.rateOverDistance = 0f;
		emission.SetBursts(new ParticleSystem.Burst[1]
		{
			new ParticleSystem.Burst(0f, (short)count)
		});
	}

	private static void AddPulse(Transform parent, float intensity, float range, float seconds)
	{
		WeaponAuraKit.AddLight(parent, LightGold, intensity, range).gameObject.AddComponent<LightPulse>().Seconds = seconds;
	}

	private static Color WithAlpha(Color color, float alpha)
	{
		color.a = alpha;
		return color;
	}
}
