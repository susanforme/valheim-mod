using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public sealed class Slow : MonoBehaviour
{
	public const string RPCKey = "epic loot slow";

	public const float MinMultiplier = 0.1f;

	public float Multiplier = 1f;

	public float TimeToLive;

	private Character _character;

	private bool _applied;

	private float _acceleration;

	private float _runSpeed;

	private float _flyFastSpeed;

	private float _swimSpeed;

	public static float ClampMultiplier(float multiplier)
	{
		return Mathf.Clamp(multiplier, 0.1f, 1f);
	}

	public void Start()
	{
		_character = GetComponent<Character>();
		if (_character == null)
		{
			Object.Destroy(this);
			return;
		}
		Multiplier = ClampMultiplier(Multiplier);
		_acceleration = _character.m_acceleration;
		_runSpeed = _character.m_runSpeed;
		_flyFastSpeed = _character.m_flyFastSpeed;
		_swimSpeed = _character.m_swimSpeed;
		_applied = true;
		_character.m_acceleration *= Multiplier;
		_character.m_runSpeed *= Multiplier;
		_character.m_flyFastSpeed *= Multiplier;
		_character.m_swimSpeed *= Multiplier;
	}

	public void FixedUpdate()
	{
		TimeToLive -= Time.fixedDeltaTime;
		if (!(TimeToLive > 0f))
		{
			Object.Destroy(this);
		}
	}

	public void OnDestroy()
	{
		if (_applied && !(_character == null))
		{
			_applied = false;
			_character.m_acceleration = _acceleration;
			_character.m_runSpeed = _runSpeed;
			_character.m_flyFastSpeed = _flyFastSpeed;
			_character.m_swimSpeed = _swimSpeed;
		}
	}
}
