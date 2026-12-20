using System.Collections.Generic;
using EpicLoot.MagicItemEffects;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.Transformation;

public class GiantsBloodForm : MonoBehaviour
{
	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_Patch
	{
		private static void Postfix(Player __instance)
		{
			__instance.gameObject.AddComponent<GiantsBloodForm>();
		}
	}

	[HarmonyPatch(typeof(Character), "SetExtraMass")]
	private static class Character_SetExtraMass_Patch
	{
		private static void Postfix(Character __instance)
		{
			if (TryGet(__instance, out var form) && __instance.m_body != null)
			{
				__instance.m_body.mass += form._extraMass;
			}
		}
	}

	public const string ZdoKey = "el-giant";

	private const float ReconcileInterval = 1f;

	private static int _blockMask;

	private static readonly Dictionary<Character, GiantsBloodForm> ActiveForms = new Dictionary<Character, GiantsBloodForm>();

	private Player _player;

	private ZNetView _nview;

	private float _reconcileTimer;

	private Vector3 _savedRootScale;

	private float _savedHeight;

	private float _savedRadius;

	private Vector3 _savedCenter;

	private float _collisionScale = 1f;

	private float _extraMass;

	private static int BlockMask
	{
		get
		{
			if (_blockMask == 0)
			{
				return _blockMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
			return _blockMask;
		}
	}

	public bool Active { get; private set; }

	public float Scale { get; private set; }

	private bool Small
	{
		get
		{
			if (!_player.IsCrouching() && !_player.InDodge())
			{
				return !_player.IsOnGround();
			}
			return true;
		}
	}

	public static bool TryGet(Character character, out GiantsBloodForm form)
	{
		form = null;
		if (character != null)
		{
			return ActiveForms.TryGetValue(character, out form);
		}
		return false;
	}

	public static float Of(Character character)
	{
		if (!TryGet(character, out var form) || !form.Active)
		{
			return 1f;
		}
		return form.Scale;
	}

	private void Awake()
	{
		_player = GetComponent<Player>();
		_nview = ((Character)_player).m_nview;
	}

	private void OnDestroy()
	{
		ActiveForms.Remove(_player);
	}

	private void Update()
	{
		if (!(_nview == null) && _nview.IsValid())
		{
			if (Active)
			{
				UpdateCollision();
			}
			_reconcileTimer += Time.deltaTime;
			if (!(_reconcileTimer < 1f))
			{
				Refresh();
			}
		}
	}

	public void Refresh()
	{
		_reconcileTimer = 0f;
		if (_nview == null || !_nview.IsValid())
		{
			return;
		}
		ZDO zDO = _nview.GetZDO();
		if (_nview.IsOwner())
		{
			float num = GiantScale();
			if (!Mathf.Approximately(num, zDO.GetFloat("el-giant")))
			{
				zDO.Set("el-giant", num);
			}
		}
		float num2 = zDO.GetFloat("el-giant");
		if (num2 <= 0f)
		{
			if (Active)
			{
				Revert();
			}
		}
		else if (!Active || !Mathf.Approximately(num2, Scale))
		{
			Apply(num2);
		}
	}

	private float GiantScale()
	{
		float num = GiantsBlood.GiantsBloodValue(_player);
		if (num <= 0f)
		{
			return 0f;
		}
		return 1f + num / 100f;
	}

	private void Apply(float scale)
	{
		if (!Active)
		{
			_savedRootScale = _player.transform.localScale;
			if (((Character)_player).m_collider != null)
			{
				_savedHeight = ((Character)_player).m_collider.height;
				_savedRadius = ((Character)_player).m_collider.radius;
				_savedCenter = ((Character)_player).m_collider.center;
			}
			_collisionScale = 1f;
			Active = true;
			ActiveForms[_player] = this;
		}
		Scale = scale;
		_player.transform.localScale = _savedRootScale * scale;
		SetCollisionScale(Small ? 1f : Mathf.Min(_collisionScale, scale));
		UpdateExtraMass();
	}

	private void Revert()
	{
		if (Active)
		{
			_player.transform.localScale = _savedRootScale;
			if (((Character)_player).m_collider != null)
			{
				((Character)_player).m_collider.height = _savedHeight;
				((Character)_player).m_collider.radius = _savedRadius;
				((Character)_player).m_collider.center = _savedCenter;
			}
			Active = false;
			Scale = 0f;
			_collisionScale = 1f;
			ActiveForms.Remove(_player);
			UpdateExtraMass();
		}
	}

	private void UpdateExtraMass()
	{
		if (_nview.IsOwner() && !(((Character)_player).m_body == null))
		{
			float num = (Active ? (((Character)_player).m_originalMass * (Mathf.Pow(Scale, 3f) - 1f)) : 0f);
			((Character)_player).m_body.mass += num - _extraMass;
			_extraMass = num;
		}
	}

	private void UpdateCollision()
	{
		float num = (Small ? 1f : Scale);
		if (!Mathf.Approximately(num, _collisionScale) && (!(num > _collisionScale) || CanBeBig(num)))
		{
			SetCollisionScale(num);
		}
	}

	private void SetCollisionScale(float s)
	{
		if (!(((Character)_player).m_collider == null) && !(Scale <= 0f))
		{
			float num = s / Scale;
			((Character)_player).m_collider.height = _savedHeight * num;
			((Character)_player).m_collider.radius = _savedRadius * num;
			((Character)_player).m_collider.center = _savedCenter * num;
			_collisionScale = s;
		}
	}

	private bool CanBeBig(float s)
	{
		if (((Character)_player).m_collider == null)
		{
			return false;
		}
		float num = _savedRadius * s;
		float num2 = Mathf.Max(0f, _savedHeight * s * 0.5f - num);
		Vector3 vector = _player.transform.position + _player.transform.rotation * (_savedCenter * s);
		Vector3 vector2 = _player.transform.up * num2;
		return !Physics.CheckCapsule(vector - vector2, vector + vector2, num * 0.95f, BlockMask, QueryTriggerInteraction.Ignore);
	}
}
