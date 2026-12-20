using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class SniperCharge : MonoBehaviour
{
	private const float EaseRate = 4f;

	private const float SparkRate = 90f;

	private const float CoreRate = 25f;

	private Player _player;

	private float _published = -1f;

	private float _target;

	private float _shown;

	private GameObject _fx;

	private ParticleSystem _sparks;

	private ParticleSystem _core;

	private Light _light;

	private GameObject _weapon;

	private Renderer _anchor;

	private void Awake()
	{
		_player = GetComponent<Player>();
	}

	private void LateUpdate()
	{
		float num = ReadDraw();
		if (num >= 1f && _target < 1f)
		{
			SniperVisuals.SpawnFlash(GetPosition());
		}
		_target = num;
		float num2 = Mathf.MoveTowards(_shown, num, 4f * Time.deltaTime);
		if (!(num2 <= 0f) || !(_shown <= 0f))
		{
			_shown = num2;
			if (EnsureFx())
			{
				_fx.transform.position = GetPosition();
				Apply(num2);
			}
		}
	}

	private float ReadDraw()
	{
		ZDO zDO = ((_player != null && ((Character)_player).m_nview != null) ? ((Character)_player).m_nview.GetZDO() : null);
		if (zDO == null)
		{
			return 0f;
		}
		if ((object)_player != Player.m_localPlayer)
		{
			return Mathf.Clamp01(zDO.GetFloat(SniperVisuals.DrawZdoHash));
		}
		float num = 0f;
		if (!_player.IsDead() && Sniper.IsSniperBow(_player.GetCurrentWeapon()) && _player.HasActiveMagicEffect(MagicEffectType.Sniper, out var effectValue) && effectValue > 0f)
		{
			num = _player.GetAttackDrawPercentage();
		}
		float num2 = ((num >= 1f) ? 1f : (Mathf.Floor(num * 20f) / 20f));
		if (!Mathf.Approximately(num2, _published))
		{
			_published = num2;
			zDO.Set(SniperVisuals.DrawZdoHash, num2);
		}
		return num;
	}

	private bool EnsureFx()
	{
		if (_fx != null)
		{
			return true;
		}
		SniperVisuals.BuildTemplates();
		GameObject chargeTemplate = SniperVisuals.ChargeTemplate;
		if (chargeTemplate == null)
		{
			return false;
		}
		_fx = Object.Instantiate(chargeTemplate, transform, worldPositionStays: false);
		_fx.name = chargeTemplate.name;
		_sparks = _fx.transform.Find("Sparks")?.GetComponent<ParticleSystem>();
		_core = _fx.transform.Find("Core")?.GetComponent<ParticleSystem>();
		_light = _fx.GetComponentInChildren<Light>(includeInactive: true);
		return true;
	}

	private void Apply(float draw)
	{
		if (_sparks != null)
		{
			ParticleSystem.EmissionModule emission = _sparks.emission;
			emission.rateOverTime = 90f * draw * draw;
		}
		if (_core != null)
		{
			ParticleSystem.EmissionModule emission2 = _core.emission;
			emission2.rateOverTime = ((draw > 0.01f) ? 25f : 0f);
			ParticleSystem.MainModule main = _core.main;
			main.startSize = Mathf.Lerp(0.2f, 1f, draw);
		}
		if (_light != null)
		{
			_light.enabled = draw > 0.01f;
			_light.intensity = 2.2f * draw;
			_light.range = Mathf.Lerp(1.5f, 4f, draw);
		}
	}

	private Vector3 GetPosition()
	{
		GameObject weaponModel = WeaponAuraKit.GetWeaponModel(((Humanoid)_player).m_visEquipment, out var _);
		if (weaponModel != _weapon)
		{
			_weapon = weaponModel;
			_anchor = ((weaponModel != null) ? LargestRenderer(weaponModel) : null);
		}
		if (_anchor != null)
		{
			return _anchor.bounds.center;
		}
		if (!(weaponModel != null))
		{
			return _player.GetCenterPoint();
		}
		return weaponModel.transform.position;
	}

	private static Renderer LargestRenderer(GameObject weapon)
	{
		Renderer result = null;
		float num = 0f;
		MeshRenderer[] componentsInChildren = weapon.GetComponentsInChildren<MeshRenderer>();
		foreach (MeshRenderer meshRenderer in componentsInChildren)
		{
			float sqrMagnitude = meshRenderer.bounds.size.sqrMagnitude;
			if (meshRenderer.enabled && sqrMagnitude > num)
			{
				result = meshRenderer;
				num = sqrMagnitude;
			}
		}
		return result;
	}
}
