using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class GreenThumb
{
	[HarmonyPatch(typeof(Plant), "GetGrowTime")]
	private static class Plant_GetGrowTime_Patch
	{
		private static void Postfix(Plant __instance, ref float __result)
		{
			float growTimeReduction = GetGrowTimeReduction(__instance);
			if (growTimeReduction > 0f)
			{
				__result *= 1f - growTimeReduction;
			}
		}
	}

	[HarmonyPatch(typeof(Piece), "SetCreator")]
	private static class Piece_SetCreator_Patch
	{
		private static void Prefix(Piece __instance, out bool __state)
		{
			__state = __instance.GetCreator() == 0;
		}

		private static void Postfix(Piece __instance, long uid, bool __state)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!__state || localPlayer == null || uid != localPlayer.GetPlayerID())
			{
				return;
			}
			ZNetView nview = __instance.m_nview;
			if (!(nview == null) && nview.IsValid() && nview.IsOwner())
			{
				Plant component = __instance.GetComponent<Plant>();
				if (!(component == null) && localPlayer.HasActiveMagicEffect(MagicEffectType.GreenThumb, out var effectValue) && !(effectValue <= 0f))
				{
					nview.GetZDO().Set(ZdoKeyHash, effectValue);
					AttachVfx(component);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Plant), "Awake")]
	private static class Plant_Awake_Patch
	{
		private static void Postfix(Plant __instance)
		{
			if (GetStampedValue(__instance) > 0f)
			{
				AttachVfx(__instance);
			}
		}
	}

	public const string ZdoKey = "el-gt";

	private static readonly int ZdoKeyHash = "el-gt".GetStableHashCode();

	private const string MaxKey = "Max";

	public const float DefaultMax = 75f;

	private const float HardMax = 95f;

	private const string VfxName = "vfx_el_green_thumb";

	private const string VfxSourcePrefab = "Pickable_Mushroom_Magecap";

	private const string VfxSourcePath = "visual/Particle System";

	private static readonly Color VfxTint = new Color(0.6f, 1f, 0.3f, 1f);

	private static readonly Vector3 VfxOffset = new Vector3(0f, 0.5f, 0f);

	private static GameObject _vfxSource;

	private static Material _vfxMaterial;

	private static bool _vfxSourceMissingLogged;

	public static float GetGrowTimeReduction(Plant plant)
	{
		float stampedValue = GetStampedValue(plant);
		if (stampedValue <= 0f)
		{
			return 0f;
		}
		float clamped = EffectConfig.GetClamped(MagicEffectType.GreenThumb, "Max", 75f, 0f, 95f);
		return Mathf.Min(stampedValue, clamped) * 0.01f;
	}

	private static float GetStampedValue(Plant plant)
	{
		if (plant == null || plant.m_nview == null || !plant.m_nview.IsValid())
		{
			return 0f;
		}
		return plant.m_nview.GetZDO().GetFloat(ZdoKeyHash);
	}

	private static void AttachVfx(Plant plant)
	{
		if (ZNet.instance == null || ZNet.instance.IsDedicated())
		{
			return;
		}
		Transform transform = plant.transform;
		if (transform.Find("vfx_el_green_thumb") != null)
		{
			return;
		}
		GameObject vfxSource = GetVfxSource();
		if (!(vfxSource == null))
		{
			GameObject gameObject = Object.Instantiate(vfxSource, transform, worldPositionStays: false);
			gameObject.name = "vfx_el_green_thumb";
			gameObject.transform.localPosition = VfxOffset;
			gameObject.transform.localRotation = Quaternion.identity;
			if (_vfxMaterial != null && gameObject.TryGetComponent<ParticleSystemRenderer>(out var component))
			{
				component.sharedMaterial = _vfxMaterial;
			}
			if (gameObject.TryGetComponent<ParticleSystem>(out var component2))
			{
				ParticleSystem.MainModule main = component2.main;
				main.cullingMode = ParticleSystemCullingMode.Pause;
			}
		}
	}

	private static GameObject GetVfxSource()
	{
		if (_vfxSource != null)
		{
			return _vfxSource;
		}
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("Pickable_Mushroom_Magecap") : null);
		Transform transform = ((gameObject != null) ? gameObject.transform.Find("visual/Particle System") : null);
		if (transform == null)
		{
			if (!_vfxSourceMissingLogged)
			{
				_vfxSourceMissingLogged = true;
				EpicLoot.LogWarning("[GreenThumb] Pickable_Mushroom_Magecap/visual/Particle System not found; plants will grow faster without the visual effect.");
			}
			return null;
		}
		_vfxSource = transform.gameObject;
		ParticleSystemRenderer component = transform.GetComponent<ParticleSystemRenderer>();
		if (component != null && component.sharedMaterial != null)
		{
			_vfxMaterial = new Material(component.sharedMaterial)
			{
				name = "el_green_thumb_particle"
			};
			if (_vfxMaterial.HasProperty("_Color"))
			{
				_vfxMaterial.color = VfxTint;
			}
			if (_vfxMaterial.HasProperty("_EmissionColor"))
			{
				_vfxMaterial.SetColor("_EmissionColor", VfxTint);
			}
		}
		return _vfxSource;
	}
}
