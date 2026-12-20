using System.Collections.Generic;
using EpicLoot.MagicItemEffects;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.Transformation;

public class HexenForm : MonoBehaviour
{
	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_Patch
	{
		private static void Postfix(Player __instance)
		{
			__instance.gameObject.AddComponent<HexenForm>();
		}
	}

	[HarmonyPatch(typeof(Humanoid), "GetCurrentWeapon")]
	private static class Humanoid_GetCurrentWeapon_Patch
	{
		private static bool Prefix(Humanoid __instance, ref ItemDrop.ItemData __result)
		{
			if (!TryGet(__instance, out var form))
			{
				return true;
			}
			__result = form._forcedWeapon ?? form._blast;
			return false;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "StartAttack")]
	private static class Humanoid_StartAttack_Patch
	{
		private static void Prefix(Humanoid __instance, ref bool secondaryAttack)
		{
			if (TryGet(__instance, out var form))
			{
				form._forcedWeapon = form._queuedDodge ?? (secondaryAttack ? form._bolt : form._blast);
				form.ScaleAttack(form._forcedWeapon);
				secondaryAttack = false;
			}
		}

		private static void Postfix(Humanoid __instance)
		{
			if (TryGet(__instance, out var form))
			{
				form._forcedWeapon = null;
			}
		}
	}

	[HarmonyPatch(typeof(Player), "InMinorAction")]
	private static class Player_InMinorAction_Patch
	{
		private static bool Prefix(Player __instance, ref bool __result)
		{
			if (!TryGet(__instance, out var _))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Player), "InMinorActionSlowdown")]
	private static class Player_InMinorActionSlowdown_Patch
	{
		private static bool Prefix(Player __instance, ref bool __result)
		{
			if (!TryGet(__instance, out var _))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Player), "Dodge")]
	private static class Player_Dodge_Patch
	{
		private static bool Prefix(Player __instance, Vector3 dodgeDir)
		{
			if (!TryGet(__instance, out var form))
			{
				return true;
			}
			form.Dodge(dodgeDir);
			return false;
		}
	}

	[HarmonyPatch(typeof(Character), "UpdateRotation")]
	private static class Character_UpdateRotation_Patch
	{
		private static bool Prefix(Character __instance, ref float __result, ref Vector3 __state)
		{
			if (!TryGet(__instance, out var form) || !form.Flying)
			{
				return true;
			}
			__state = __instance.m_moveDir;
			Vector3 moveDir = new Vector3(__state.x, 0f, __state.z);
			if (moveDir.sqrMagnitude < 0.0001f)
			{
				__result = 0f;
				return false;
			}
			__instance.m_moveDir = moveDir;
			return true;
		}

		private static void Postfix(Character __instance, Vector3 __state)
		{
			if (TryGet(__instance, out var form) && form.Flying)
			{
				__instance.m_moveDir = __state;
			}
		}
	}

	[HarmonyPatch(typeof(Player), "SetControls")]
	private static class Player_SetControls_Patch
	{
		private static void Prefix(Player __instance, ref bool jump, ref bool crouch, bool blockHold, bool dodge)
		{
			if (!TryGet(__instance, out var form))
			{
				return;
			}
			if (form.Flying)
			{
				crouch = false;
			}
			bool flag = (blockHold || ((Character)__instance).m_blocking || __instance.IsCrouching() || __instance.m_crouchToggled) | dodge;
			if (jump && !flag)
			{
				if (!__instance.m_flying && !__instance.IsSwimming() && form.CanTakeOff)
				{
					__instance.TakeOff();
				}
				jump = false;
			}
		}

		private static void Postfix(Player __instance)
		{
			if (TryGet(__instance, out var form) && form.Flying)
			{
				form.UpdateFlightInput(CrouchHeld, JumpHeld);
			}
		}
	}

	public const string PrefabName = "JotunWitch";

	public const string ZdoKey = "EpicLoot.Hexen";

	public const float DefaultScale = 0.6f;

	private const float PollInterval = 0.5f;

	private const float WitchEyeHeight = 2.45f;

	private const float WitchEyeForward = 0.163f;

	private static readonly Dictionary<Character, HexenForm> ActiveForms = new Dictionary<Character, HexenForm>();

	public static float? DebugScale;

	private Player _player;

	private ZNetView _nview;

	private float _pollTimer;

	private float _drainPerSecond;

	private GameObject _visual;

	private ItemDrop.ItemData _blast;

	private ItemDrop.ItemData _bolt;

	private ItemDrop.ItemData _dodgeLeft;

	private ItemDrop.ItemData _dodgeRight;

	private ItemDrop.ItemData _dodgeUp;

	private ItemDrop.ItemData _dodgeDown;

	private ItemDrop.ItemData _forcedWeapon;

	private ItemDrop.ItemData _queuedDodge;

	private GameObject _savedVisual;

	private Animator _savedAnimator;

	private CharacterAnimEvent _savedAnimEvent;

	private LODGroup _savedLodGroup;

	private Vector3 _savedLodRef;

	private Transform _savedHead;

	private Transform[] _savedFeet;

	private List<FootStep.StepEffect> _savedStepEffects;

	private Animator _savedFootStepAnimator;

	private Vector3 _savedEyePos;

	private float _savedFlyTurnSpeed;

	private EffectList _savedFlyingEffect;

	private EffectList _savedHitEffects;

	private EffectList _witchFlyingEffect;

	public bool Active { get; private set; }

	public float Scale { get; private set; }

	public bool Flying
	{
		get
		{
			if (Active)
			{
				return _player.m_flying;
			}
			return false;
		}
	}

	private bool CanTakeOff => _player.m_eitr >= Hexen.MinEitr;

	private bool OutOfEitr => _player.m_eitr <= 0f;

	private static bool JumpHeld
	{
		get
		{
			if (!ZInput.GetButton("Jump"))
			{
				return ZInput.GetButton("JoyJump");
			}
			return true;
		}
	}

	private static bool CrouchHeld
	{
		get
		{
			if (!ZInput.GetButton("Crouch"))
			{
				return ZInput.GetButton("JoyCrouch");
			}
			return true;
		}
	}

	public static bool TryGet(Character character, out HexenForm form)
	{
		form = null;
		if (character != null)
		{
			return ActiveForms.TryGetValue(character, out form);
		}
		return false;
	}

	public static ItemDrop.ItemData CostWeapon(Character character, ItemDrop.ItemData weapon)
	{
		if (weapon == null || !TryGet(character, out var form) || !form.IsOwnItem(weapon))
		{
			return weapon;
		}
		return Hexen.HeldWeapon(form._player) ?? weapon;
	}

	private bool IsOwnItem(ItemDrop.ItemData item)
	{
		if (item != _blast && item != _bolt && item != _dodgeLeft && item != _dodgeRight && item != _dodgeUp)
		{
			return item == _dodgeDown;
		}
		return true;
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
			if (Flying && _nview.IsOwner())
			{
				DrainEitr(Time.deltaTime);
			}
			_pollTimer += Time.deltaTime;
			if (!(_pollTimer < 0.5f))
			{
				_pollTimer = 0f;
				Refresh();
			}
		}
	}

	public void Refresh()
	{
		if (_nview == null || !_nview.IsValid())
		{
			return;
		}
		ZDO zDO = _nview.GetZDO();
		if (_nview.IsOwner())
		{
			float num = WantedScale();
			if (!Mathf.Approximately(num, zDO.GetFloat("EpicLoot.Hexen")))
			{
				zDO.Set("EpicLoot.Hexen", num);
			}
		}
		float num2 = zDO.GetFloat("EpicLoot.Hexen");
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

	private float WantedScale()
	{
		bool flag = _player.HasActiveMagicEffect(MagicEffectType.Hexen, out var effectValue);
		_drainPerSecond = (flag ? effectValue : Hexen.FallbackDrain) * Hexen.FlightDrainShare(_player);
		if (DebugScale.HasValue)
		{
			return DebugScale.Value;
		}
		if (!flag)
		{
			return 0f;
		}
		return Hexen.Scale;
	}

	private void DrainEitr(float dt)
	{
		_player.m_eitr = Mathf.Max(0f, _player.m_eitr - _drainPerSecond * Game.m_eitrRate * dt);
		_player.m_eitrRegenTimer = Mathf.Max(_player.m_eitrRegenTimer, _player.m_eitrRegenDelay);
	}

	private void Apply(float scale)
	{
		Scale = scale;
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("JotunWitch") : null);
		Transform transform = ((gameObject != null) ? gameObject.transform.Find("Visual") : null);
		Humanoid humanoid = ((gameObject != null) ? gameObject.GetComponent<Humanoid>() : null);
		if (transform == null || humanoid == null)
		{
			EpicLoot.LogWarning("HexenForm: prefab 'JotunWitch' is missing or has no Visual/Humanoid");
			return;
		}
		_blast = WeaponFrom(humanoid, "JotunWitch_attack_magicblast");
		_bolt = WeaponFrom(humanoid, "JotunWitch_attack_lightningbolt");
		_dodgeLeft = WeaponFrom(humanoid, "JotunWitch_attack_dodge");
		_dodgeRight = WeaponFrom(humanoid, "JotunWitch_attack_dodge2");
		_dodgeUp = WeaponFrom(humanoid, "JotunWitch_attack_dodge_up");
		_dodgeDown = WeaponFrom(humanoid, "JotunWitch_attack_dodge_down");
		if (_blast == null || _bolt == null || _dodgeLeft == null || _dodgeRight == null || _dodgeUp == null || _dodgeDown == null)
		{
			EpicLoot.LogWarning("HexenForm: 'JotunWitch' no longer carries the expected default attack items");
			return;
		}
		if (Active)
		{
			Revert();
		}
		_visual = Object.Instantiate(transform.gameObject, _player.transform);
		_visual.name = "HexenVisual";
		_visual.transform.localPosition = transform.localPosition;
		_visual.transform.localRotation = Quaternion.identity;
		_visual.transform.localScale = transform.localScale * scale;
		LevelEffects[] componentsInChildren = _visual.GetComponentsInChildren<LevelEffects>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Object.Destroy(componentsInChildren[i]);
		}
		Animator componentInChildren = _visual.GetComponentInChildren<Animator>();
		componentInChildren.logWarnings = false;
		LODGroup component = _visual.GetComponent<LODGroup>();
		_savedVisual = ((Character)_player).m_visual;
		_savedAnimator = ((Character)_player).m_animator;
		_savedAnimEvent = ((Character)_player).m_animEvent;
		_savedLodGroup = ((Character)_player).m_lodGroup;
		_savedLodRef = ((Character)_player).m_originalLocalRef;
		_savedHead = ((Character)_player).m_head;
		_savedEyePos = _player.m_eye.localPosition;
		_savedFlyTurnSpeed = _player.m_flyTurnSpeed;
		_savedFlyingEffect = _player.m_flyingContinuousEffect;
		_savedHitEffects = _player.m_hitEffects;
		_savedVisual.SetActive(value: false);
		((Character)_player).m_visual = _visual;
		((Character)_player).m_animator = componentInChildren;
		((Character)_player).m_animEvent = componentInChildren.GetComponent<CharacterAnimEvent>();
		((Character)_player).m_lodGroup = component;
		((Character)_player).m_originalLocalRef = ((component != null) ? component.localReferencePoint : Vector3.zero);
		((Character)_player).m_head = Utils.GetBoneTransform(componentInChildren, HumanBodyBones.Head) ?? _savedHead;
		((Character)_player).m_zanim.m_animator = componentInChildren;
		_player.m_eye.localPosition = new Vector3(_savedEyePos.x, Mathf.Max(_savedEyePos.y, 2.45f * scale), 0.163f * scale);
		_player.m_flyTurnSpeed = humanoid.m_flyTurnSpeed;
		_witchFlyingEffect = humanoid.m_flyingContinuousEffect;
		_player.m_flyingContinuousEffect = _witchFlyingEffect;
		_player.m_hitEffects = humanoid.m_hitEffects;
		FootStep component2 = _player.GetComponent<FootStep>();
		FootStep component3 = humanoid.GetComponent<FootStep>();
		if (component2 != null)
		{
			_savedFeet = component2.m_feet;
			_savedStepEffects = component2.m_effects;
			_savedFootStepAnimator = component2.m_animator;
			component2.m_feet = FindFeet(_visual.transform);
			if (component3 != null)
			{
				component2.m_effects = component3.m_effects;
			}
			component2.m_animator = componentInChildren;
		}
		Active = true;
		ActiveForms[_player] = this;
	}

	private void Revert()
	{
		if (Active)
		{
			if (_player.m_flying)
			{
				_player.Land();
			}
			if (((Humanoid)_player).m_currentAttack != null)
			{
				((Humanoid)_player).m_currentAttack.Stop();
				((Humanoid)_player).m_currentAttack = null;
			}
			Character.SetupContinuousEffect(_player.transform, _player.transform.position, enabledEffect: false, _witchFlyingEffect, ref ((Character)_player).m_flyingEffects_instances);
			((Character)_player).m_visual = _savedVisual;
			((Character)_player).m_animator = _savedAnimator;
			((Character)_player).m_animEvent = _savedAnimEvent;
			((Character)_player).m_lodGroup = _savedLodGroup;
			((Character)_player).m_originalLocalRef = _savedLodRef;
			((Character)_player).m_head = _savedHead;
			((Character)_player).m_zanim.m_animator = _savedAnimator;
			_player.m_eye.localPosition = _savedEyePos;
			_player.m_flyTurnSpeed = _savedFlyTurnSpeed;
			_player.m_flyingContinuousEffect = _savedFlyingEffect;
			_player.m_hitEffects = _savedHitEffects;
			FootStep component = _player.GetComponent<FootStep>();
			if (component != null && _savedFeet != null)
			{
				component.m_feet = _savedFeet;
				component.m_effects = _savedStepEffects;
				component.m_animator = _savedFootStepAnimator;
			}
			_savedVisual.SetActive(value: true);
			Object.Destroy(_visual);
			_visual = null;
			_forcedWeapon = null;
			_queuedDodge = null;
			Active = false;
			ActiveForms.Remove(_player);
		}
	}

	private static ItemDrop.ItemData WeaponFrom(Humanoid witch, string prefabName)
	{
		GameObject[] defaultItems = witch.m_defaultItems;
		foreach (GameObject gameObject in defaultItems)
		{
			if (!(gameObject == null) && !(gameObject.name != prefabName))
			{
				ItemDrop component = gameObject.GetComponent<ItemDrop>();
				if (component == null)
				{
					return null;
				}
				ItemDrop.ItemData itemData = component.m_itemData.Clone();
				itemData.m_shared = itemData.m_shared.Clone();
				itemData.m_shared.m_attack = itemData.m_shared.m_attack.Clone();
				itemData.m_shared.m_skillType = Skills.SkillType.ElementalMagic;
				itemData.m_dropPrefab = gameObject;
				return itemData;
			}
		}
		return null;
	}

	private void ScaleAttack(ItemDrop.ItemData item)
	{
		float num = Hexen.DamageScale(_player);
		HitData.DamageTypes damages = item.m_dropPrefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_damages;
		damages.Modify(num);
		item.m_shared.m_damages = damages;
		if (item == _blast || item == _bolt)
		{
			item.m_shared.m_attack.m_attackEitr = Hexen.AttackEitr * Hexen.EitrCostScale(num);
			item.m_shared.m_attack.m_attackStamina = Hexen.AttackStamina;
		}
	}

	private static Transform[] FindFeet(Transform root)
	{
		List<Transform> list = new List<Transform>(2);
		Transform transform = Utils.FindChild(root, "LeftFoot");
		Transform transform2 = Utils.FindChild(root, "RightFoot");
		if (transform != null)
		{
			list.Add(transform);
		}
		if (transform2 != null)
		{
			list.Add(transform2);
		}
		return list.ToArray();
	}

	private void Dodge(Vector3 direction)
	{
		Vector3 vector = _player.transform.InverseTransformDirection(direction);
		ref ItemDrop.ItemData queuedDodge = ref _queuedDodge;
		ItemDrop.ItemData itemData;
		if (Mathf.Abs(vector.x) > Mathf.Abs(vector.z))
		{
			itemData = ((vector.x < 0f) ? _dodgeLeft : _dodgeRight);
		}
		else
		{
			itemData = ((vector.z >= 0f) ? _dodgeUp : _dodgeDown);
		}
		queuedDodge = itemData;
		_player.StartAttack(null, false);
		_queuedDodge = null;
	}

	private void UpdateFlightInput(bool descendHeld, bool ascendHeld)
	{
		Vector3 moveDir = ((Character)_player).m_moveDir;
		moveDir.y = (OutOfEitr ? (-1f) : ((ascendHeld ? 1f : 0f) - (descendHeld ? 1f : 0f)));
		if (moveDir.sqrMagnitude > 1f)
		{
			moveDir.Normalize();
		}
		((Character)_player).m_moveDir = moveDir;
		if ((descendHeld || OutOfEitr) && _player.IsOnGround())
		{
			_player.Land();
		}
	}
}
