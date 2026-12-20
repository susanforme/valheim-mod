using System.Collections.Generic;
using EpicLoot.MagicItemEffects;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace EpicLoot.LegendarySystem;

public class SetVisuals : MonoBehaviour
{
	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
			{
				__instance.gameObject.AddComponent<SetVisuals>();
			}
		}
	}

	private const float PollSeconds = 0.25f;

	private const float GlowFadeSeconds = 3f;

	private const string LogTag = "SetVisuals";

	private static readonly int BowAimHash = Animator.StringToHash("bow_aim");

	private const float RemoteDrawSeconds = 1f;

	private const float ArrowMinScale = 0.25f;

	private static GameObject _templateRoot;

	private static readonly Dictionary<string, GameObject> GlowTemplates = new Dictionary<string, GameObject>();

	private static readonly Dictionary<string, GameObject> AuraTemplates = new Dictionary<string, GameObject>();

	private static readonly HashSet<string> UnknownPresetsLogged = new HashSet<string>();

	private Player _player;

	private float _nextPoll;

	private string _setID = "";

	private LegendarySetInfo _set;

	private GameObject _glowTemplate;

	private GameObject _weapon;

	private GameObject _glow;

	private GameObject _auraTemplate;

	private GameObject _aura;

	private GameObject _handTemplate;

	private GameObject _leftHandGlow;

	private GameObject _rightHandGlow;

	private GameObject _arrowTemplate;

	private GameObject _arrow;

	private float _remoteDraw;

	private void Awake()
	{
		_player = GetComponent<Player>();
	}

	private void LateUpdate()
	{
		if (Time.time >= _nextPoll)
		{
			_nextPoll = Time.time + 0.25f;
			Poll();
		}
		UpdateGlow();
		UpdateHandGlows();
		UpdateArrow();
	}

	private void OnDestroy()
	{
		StopAura();
	}

	private void Poll()
	{
		ZDO zDO = ((_player != null && ((Character)_player).m_nview != null) ? ((Character)_player).m_nview.GetZDO() : null);
		string text = ((zDO != null && !_player.IsDead()) ? zDO.GetString(SetAura.ZdoHash) : "");
		LegendarySetInfo legendarySetInfo = null;
		if (!string.IsNullOrEmpty(text))
		{
			UniqueLegendaryHelper.TryGetLegendarySetInfo(text, out legendarySetInfo);
		}
		if (text == _setID && legendarySetInfo == _set)
		{
			return;
		}
		if (text != _setID && zDO != null)
		{
			SetAura.Refresh(_player);
		}
		_setID = text;
		_set = legendarySetInfo;
		GameObject gameObject = ((legendarySetInfo?.WeaponGlow != null) ? GetGlowTemplate(legendarySetInfo.WeaponGlow) : null);
		if (gameObject != _glowTemplate)
		{
			_glowTemplate = gameObject;
			RemoveGlow();
		}
		GameObject gameObject2 = ((legendarySetInfo?.HandGlow != null) ? GetGlowTemplate(legendarySetInfo.HandGlow) : null);
		if (gameObject2 != _handTemplate)
		{
			_handTemplate = gameObject2;
			RemoveHandGlows();
		}
		GameObject gameObject3 = ((legendarySetInfo?.DrawArrow != null) ? SetDrawArrow.GetTemplate(legendarySetInfo.DrawArrow, TemplateRoot()) : null);
		if (gameObject3 != _arrowTemplate)
		{
			_arrowTemplate = gameObject3;
			RemoveArrow();
		}
		GameObject gameObject4 = ((legendarySetInfo?.BodyAura != null) ? GetAuraTemplate(legendarySetInfo.BodyAura) : null);
		if (gameObject4 != _auraTemplate)
		{
			StopAura();
			_auraTemplate = gameObject4;
			if (gameObject4 != null)
			{
				_aura = Object.Instantiate(gameObject4, transform, worldPositionStays: false);
				_aura.name = gameObject4.name;
			}
		}
	}

	private void UpdateGlow()
	{
		Transform hand = null;
		GameObject gameObject = null;
		if (_glowTemplate != null)
		{
			gameObject = WeaponAuraKit.GetWeaponModel(((Humanoid)_player).m_visEquipment, out hand);
			if (gameObject == null)
			{
				gameObject = WeaponAuraKit.GetStowedWeaponModel(((Humanoid)_player).m_visEquipment, out hand);
			}
		}
		if (!(gameObject == _weapon))
		{
			RemoveGlow();
			_weapon = gameObject;
			if (gameObject != null)
			{
				_glow = WeaponAuraKit.AttachFitted(_glowTemplate, gameObject, hand);
			}
		}
	}

	private void RemoveGlow()
	{
		if (_glow != null)
		{
			_glow.AddComponent<AuraFade>().Begin(3f);
		}
		_glow = null;
		_weapon = null;
	}

	private void UpdateHandGlows()
	{
		VisEquipment visEquipment = ((Humanoid)_player).m_visEquipment;
		if (!(_handTemplate == null) && !(visEquipment == null))
		{
			if (_leftHandGlow == null && visEquipment.m_leftHand != null)
			{
				_leftHandGlow = WeaponAuraKit.AttachToHand(_handTemplate, visEquipment.m_leftHand);
			}
			if (_rightHandGlow == null && visEquipment.m_rightHand != null)
			{
				_rightHandGlow = WeaponAuraKit.AttachToHand(_handTemplate, visEquipment.m_rightHand);
			}
		}
	}

	private void RemoveHandGlows()
	{
		if (_leftHandGlow != null)
		{
			_leftHandGlow.AddComponent<AuraFade>().Begin(3f);
		}
		if (_rightHandGlow != null)
		{
			_rightHandGlow.AddComponent<AuraFade>().Begin(3f);
		}
		_leftHandGlow = null;
		_rightHandGlow = null;
	}

	private void UpdateArrow()
	{
		float num = ((_arrowTemplate != null) ? ReadDraw() : 0f);
		VisEquipment visEquipment = ((Humanoid)_player).m_visEquipment;
		Transform transform = ((visEquipment != null) ? visEquipment.m_rightHand : null);
		Transform transform2 = ((visEquipment != null) ? visEquipment.m_leftHand : null);
		if (num <= 0f || transform == null || transform2 == null)
		{
			if (_arrow != null && _arrow.activeSelf)
			{
				_arrow.SetActive(value: false);
			}
			return;
		}
		if (_arrow == null)
		{
			_arrow = Object.Instantiate(_arrowTemplate, base.transform, worldPositionStays: false);
			_arrow.name = _arrowTemplate.name;
		}
		Vector3 forward = transform2.position - transform.position;
		if (forward.sqrMagnitude < 0.0001f)
		{
			forward = _player.transform.forward;
		}
		_arrow.transform.SetPositionAndRotation(transform.position, Quaternion.LookRotation(forward, _player.transform.up));
		_arrow.transform.localScale = Vector3.one * Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(num * 2f));
		if (!_arrow.activeSelf)
		{
			_arrow.SetActive(value: true);
		}
	}

	private float ReadDraw()
	{
		Animator animator = ((Character)_player).m_animator;
		if (animator == null || _player.IsDead() || !animator.GetBool(BowAimHash))
		{
			_remoteDraw = 0f;
			return 0f;
		}
		if ((object)_player == Player.m_localPlayer)
		{
			return Mathf.Max(0.01f, _player.GetAttackDrawPercentage());
		}
		_remoteDraw = Mathf.MoveTowards(_remoteDraw, 1f, Time.deltaTime / 1f);
		return Mathf.Max(0.01f, _remoteDraw);
	}

	private void RemoveArrow()
	{
		if (_arrow != null)
		{
			Object.Destroy(_arrow);
		}
		_arrow = null;
	}

	private void StopAura()
	{
		if (_aura != null)
		{
			float num = 0f;
			ParticleSystem[] componentsInChildren = _aura.GetComponentsInChildren<ParticleSystem>();
			foreach (ParticleSystem particleSystem in componentsInChildren)
			{
				particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
				num = Mathf.Max(num, WeaponAuraKit.MaxLifetime(particleSystem));
			}
			Object.Destroy(_aura, num + 0.5f);
		}
		_aura = null;
		_auraTemplate = null;
	}

	internal static void WarmupAtLoad(bool drawn)
	{
		if (!drawn)
		{
			return;
		}
		foreach (LegendarySetInfo value in UniqueLegendaryHelper.AllSets.Values)
		{
			if (value?.WeaponGlow != null)
			{
				GetGlowTemplate(value.WeaponGlow);
			}
			if (value?.HandGlow != null)
			{
				GetGlowTemplate(value.HandGlow);
			}
			if (value?.DrawArrow != null)
			{
				SetDrawArrow.GetTemplate(value.DrawArrow, TemplateRoot());
			}
			if (value?.BodyAura != null)
			{
				GetAuraTemplate(value.BodyAura);
			}
		}
	}

	private static Transform TemplateRoot()
	{
		if (_templateRoot == null)
		{
			_templateRoot = new GameObject("EL_SetVisualTemplates");
			_templateRoot.SetActive(value: false);
			Object.DontDestroyOnLoad(_templateRoot);
		}
		return _templateRoot.transform;
	}

	private static GameObject GetGlowTemplate(WeaponGlowInfo info)
	{
		Color color = ParseColor(info.Color, Color.white);
		Color color2 = ParseColor(info.GlintColor, Color.Lerp(color, Color.white, 0.5f));
		Color color3 = ParseColor(info.AccentColor, Color.clear);
		float num = Mathf.Clamp(info.Alpha, 0.02f, 1f);
		float num2 = Mathf.Clamp(info.Rate, 0f, 200f);
		float num3 = Mathf.Clamp(info.Size, 0.2f, 4f);
		float num4 = Mathf.Clamp(info.Speed, 0f, 2f);
		float num5 = Mathf.Clamp(info.Glints, 0f, 30f);
		float num6 = Mathf.Clamp(info.AccentScale, 0.05f, 5f);
		float num7 = Mathf.Clamp(info.LightIntensity, 0f, 4f);
		float num8 = Mathf.Clamp(info.LightRange, 0f, 10f);
		string key = string.Join("|", ColorUtility.ToHtmlStringRGBA(color), ColorUtility.ToHtmlStringRGBA(color2), ColorUtility.ToHtmlStringRGBA(color3), num, num2, num3, num4, num5, info.Accent, num6, num7, num8);
		if (GlowTemplates.TryGetValue(key, out var value) && value != null)
		{
			return value;
		}
		if (ZNetScene.instance == null)
		{
			return null;
		}
		Transform transform = WeaponAuraKit.NewTemplate(TemplateRoot(), "EL_SetWeaponGlow", out var root);
		ParticleSystem particleSystem = ((num2 > 0f) ? WeaponAuraKit.FindGlowSource() : null);
		if (particleSystem != null)
		{
			WeaponAuraKit.AddGlow(particleSystem, transform, color, num, 0.1f * num3, 0.28f * num3, num2, num4);
		}
		ParticleSystem particleSystem2 = ((num5 > 0f) ? WeaponAuraKit.FindSparkleSource() : null);
		if (particleSystem2 != null)
		{
			WeaponAuraKit.AddGlints(particleSystem2, transform, color2, num5);
		}
		if (!string.IsNullOrEmpty(info.Accent))
		{
			Transform transform2 = WeaponAuraKit.FindSource(info.Accent, "SetVisuals");
			bool includeRoot = transform2 != null && transform2.root.GetComponent<ItemDrop>() == null;
			foreach (ParticleSystem item in WeaponAuraKit.CopyBranch(transform2, transform, num6, includeRoot))
			{
				if (color3.a > 0f)
				{
					WeaponAuraKit.Tint(item, color3, Color.Lerp(color3, Color.white, 0.3f));
				}
			}
		}
		if (num7 > 0f && num8 > 0f)
		{
			WeaponAuraKit.AddLight(transform, color, num7, num8);
		}
		root.SetActive(value: false);
		GlowTemplates[key] = root;
		return root;
	}

	private static GameObject GetAuraTemplate(BodyAuraInfo info)
	{
		Color color = ParseColor(info.Color, Color.white);
		Color color2 = ParseColor(info.Color2, color);
		float num = Mathf.Clamp(info.Density, 0.1f, 5f);
		string text = info.Preset ?? "";
		string key = string.Join("|", text, ColorUtility.ToHtmlStringRGBA(color), ColorUtility.ToHtmlStringRGBA(color2), num);
		if (AuraTemplates.TryGetValue(key, out var value) && value != null)
		{
			return value;
		}
		if (ZNetScene.instance == null)
		{
			return null;
		}
		if (text == "FallingLeaves")
		{
			value = FallingLeaves.Build(TemplateRoot(), color, color2, num);
			if (value != null)
			{
				AuraTemplates[key] = value;
			}
			return value;
		}
		if (UnknownPresetsLogged.Add(text))
		{
			EpicLoot.LogWarning("[SetVisuals] unknown BodyAura preset '" + text + "'; the set shows no aura.");
		}
		return null;
	}

	internal static Color ParseColor(string html, Color fallback)
	{
		if (string.IsNullOrEmpty(html) || !ColorUtility.TryParseHtmlString(html, out var color))
		{
			return fallback;
		}
		return color;
	}
}
