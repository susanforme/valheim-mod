using UnityEngine;

namespace EpicLoot.MagicItemEffects;

internal static class HomingWisp
{
	private static readonly Color PreviewColor = new Color(1f, 0.55f, 0.15f);

	private static readonly Color LockColor = new Color(1f, 0.18f, 0.08f);

	private const string WisplightItem = "Demister";

	private const string BallPrefab = "demister_ball";

	private const float SearchInterval = 0.1f;

	private static GameObject _holder;

	private static GameObject _template;

	private static HomingWispBall _ball;

	private static Character _marked;

	private static float _searchTimer;

	internal static Character MarkedTarget
	{
		get
		{
			if (!HomingMissile.IsValidTarget(Player.m_localPlayer, _marked))
			{
				return null;
			}
			return _marked;
		}
	}

	internal static void Update(Player player)
	{
		Character character = HomingMissile.LockedTarget();
		Character character2 = null;
		if (!player.IsDead() && HomingMissile.IsHomingWeapon(player.GetCurrentWeapon()))
		{
			if (player.InAttack() && HomingMissile.IsValidTarget(player, _marked))
			{
				character2 = _marked;
			}
			else
			{
				_searchTimer -= Time.deltaTime;
				if (_searchTimer > 0f && HomingMissile.IsValidTarget(player, _marked))
				{
					character2 = _marked;
				}
				else
				{
					_searchTimer = 0.1f;
					Vector3 eyePoint = player.GetEyePoint();
					character2 = HomingMissile.FindTarget(player, eyePoint, player.GetAimDir(eyePoint), HomingMissile.AcquireAngle, HomingMissile.RangeOf(player.GetCurrentWeapon()));
				}
			}
		}
		_marked = character2;
		Character character3 = character ?? character2;
		if (character3 != null)
		{
			Show(player.GetCenterPoint());
			if (_ball != null)
			{
				_ball.SetGoal(character3, (character != null) ? LockColor : PreviewColor);
			}
		}
		else if (_ball != null && _ball.gameObject.activeSelf)
		{
			_ball.ReturnHome(player);
		}
	}

	internal static void WarmupAtLoad(bool drawn)
	{
		if (drawn)
		{
			GetTemplate();
		}
	}

	private static void Show(Vector3 position)
	{
		if (_ball != null)
		{
			if (!_ball.gameObject.activeSelf)
			{
				_ball.transform.position = position;
				_ball.gameObject.SetActive(value: true);
			}
			return;
		}
		GameObject template = GetTemplate();
		if (!(template == null))
		{
			GameObject gameObject = Object.Instantiate(template, position, Quaternion.identity);
			gameObject.name = template.name;
			_ball = gameObject.GetComponent<HomingWispBall>();
		}
	}

	private static GameObject GetTemplate()
	{
		if (_template != null)
		{
			return _template;
		}
		GameObject gameObject = FindSourcePrefab();
		if (gameObject == null)
		{
			return null;
		}
		if (_holder == null)
		{
			_holder = new GameObject("EL_HomingWispTemplate");
			_holder.SetActive(value: false);
			Object.DontDestroyOnLoad(_holder);
		}
		_template = Object.Instantiate(gameObject, _holder.transform, worldPositionStays: false);
		_template.name = "EL_HomingWisp";
		ParticleSystemRenderer[] components = _template.GetComponents<ParticleSystemRenderer>();
		for (int i = 0; i < components.Length; i++)
		{
			Object.DestroyImmediate(components[i]);
		}
		ParticleSystem[] components2 = _template.GetComponents<ParticleSystem>();
		for (int i = 0; i < components2.Length; i++)
		{
			Object.DestroyImmediate(components2[i]);
		}
		LODGroup[] componentsInChildren = _template.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren[i]);
		}
		MonoBehaviour[] componentsInChildren2 = _template.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren2[i]);
		}
		ParticleSystemForceField[] componentsInChildren3 = _template.GetComponentsInChildren<ParticleSystemForceField>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren3[i]);
		}
		AudioSource[] componentsInChildren4 = _template.GetComponentsInChildren<AudioSource>(includeInactive: true);
		for (int i = 0; i < componentsInChildren4.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren4[i]);
		}
		Collider[] componentsInChildren5 = _template.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren5.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren5[i]);
		}
		Rigidbody[] componentsInChildren6 = _template.GetComponentsInChildren<Rigidbody>(includeInactive: true);
		for (int i = 0; i < componentsInChildren6.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren6[i]);
		}
		_template.AddComponent<HomingWispBall>();
		return _template;
	}

	private static GameObject FindSourcePrefab()
	{
		GameObject gameObject = WeaponAuraKit.FindPrefab("Demister");
		if (!(gameObject != null))
		{
			return WeaponAuraKit.FindPrefab("demister_ball");
		}
		return gameObject;
	}
}
