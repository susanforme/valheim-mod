using System;
using UnityEngine;

namespace AllInOne.Combat;

public static class CrouchBowDrawOverlay
{
	private enum Phase
	{
		Off,
		Drawing,
		Releasing
	}

	private const string SourceClipName = "Charge Staff Loop";

	private const string RecoilClipName = "Bow Aim Recoil";

	private const string FireTriggerName = "bow_fire";

	private const int LayerIndex = 1;

	private const float ReleaseDuration = 0.6f;

	private const float MinReleaseHold = 0.2f;

	private static readonly int CrouchStateHash = Animator.StringToHash("Crouch");

	private static readonly int OverlayStateHash = Animator.StringToHash("staff_charge_loop");

	private static readonly int NoneStateHash = Animator.StringToHash("None");

	private static Player _installedPlayer;

	private static AnimatorOverrideController _overrideController;

	private static RuntimeAnimatorController _originalController;

	private static bool _ownsController;

	private static bool _slotOverridden;

	private static Phase _phase;

	private static float _releaseStartTime;

	private static bool _pendingRestore;

	private static bool _warned;

	private static RuntimeAnimatorController _scannedController;

	private static AnimationClip _sourceClip;

	private static AnimationClip _aimClip;

	private static AnimationClip _recoilClip;

	private static int _overlayLayer;

	private static AnimatorOverrideController _ownedController;

	public static bool IsActiveFor(Player player)
	{
		return _phase != Phase.Off && _installedPlayer != null && _installedPlayer == player;
	}

	public static void CancelBowDraw(Player player)
	{
		ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
		if (currentWeapon != null && currentWeapon.m_shared.m_attack.m_bowDraw)
		{
			player.m_attackDrawTime = -1f;
			if (!string.IsNullOrEmpty(currentWeapon.m_shared.m_attack.m_drawAnimationState))
			{
				player.m_zanim.SetBool(currentWeapon.m_shared.m_attack.m_drawAnimationState, value: false);
			}
		}
	}

	public static bool OnFireTrigger(ZSyncAnimation zanim, string name)
	{
		if (name != "bow_fire")
		{
			return false;
		}
		if (!ArcheryModule.ConfigCrouchBowDrawEnabled.Value)
		{
			return false;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.m_zanim != zanim)
		{
			return false;
		}
		if (!localPlayer.m_crouchToggled)
		{
			return false;
		}
		ItemDrop.ItemData currentWeapon = localPlayer.GetCurrentWeapon();
		if (currentWeapon == null || currentWeapon.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Bow)
		{
			return false;
		}
		if (_overrideController == null)
		{
			return false;
		}
		_phase = Phase.Releasing;
		_releaseStartTime = Time.time;
		PlayClip(localPlayer, _recoilClip);
		return true;
	}

	public static void Update(Player player)
	{
		if (!ArcheryModule.ConfigCrouchBowDrawEnabled.Value || player == null || player.m_animator == null)
		{
			if ((object)_installedPlayer != null)
			{
				Teardown();
			}
			return;
		}
		if (_installedPlayer != player)
		{
			if ((object)_installedPlayer != null)
			{
				Teardown();
			}
			_installedPlayer = player;
		}
		if (_phase == Phase.Off && !_pendingRestore && !player.m_crouchToggled)
		{
			return;
		}
		DetectExternalSwap(player);
		if (_pendingRestore)
		{
			TryRestoreClip(player);
		}
		int num;
		if (player.m_crouchToggled && player.IsDrawingBow())
		{
			ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
			num = ((currentWeapon != null && currentWeapon.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Bow) ? 1 : 0);
		}
		else
		{
			num = 0;
		}
		bool flag = (byte)num != 0;
		if (flag)
		{
			EnsureController(player);
		}
		if (_phase == Phase.Releasing)
		{
			if (_overrideController == null)
			{
				_phase = Phase.Off;
				return;
			}
			float num2 = Time.time - _releaseStartTime;
			if (num2 < 0.6f)
			{
				if (flag && num2 >= 0.2f)
				{
					StartAim(player);
				}
				else
				{
					KeepCrouch(player);
				}
			}
			else if (flag)
			{
				StartAim(player);
			}
			else
			{
				Stop();
			}
		}
		else if (!flag)
		{
			Stop();
		}
		else if (!(_overrideController == null))
		{
			StartAim(player);
		}
	}

	private static void DetectExternalSwap(Player player)
	{
		if (!(_overrideController == null) && !(player.m_animator.runtimeAnimatorController == _overrideController))
		{
			RestoreSourceClip();
			_phase = Phase.Off;
			_pendingRestore = false;
			_overrideController = null;
			_originalController = null;
			_ownsController = false;
		}
	}

	private static void StartAim(Player player)
	{
		if (_phase != Phase.Drawing)
		{
			_phase = Phase.Drawing;
			PlayClip(player, _aimClip);
		}
		KeepCrouch(player);
		player.m_animator.SetLayerWeight(_overlayLayer, Mathf.Clamp01(player.GetAttackDrawPercentage() * 1.5f));
	}

	private static void KeepCrouch(Player player)
	{
		if (player.GetNextOrCurrentAnimHash() != Player.s_animatorTagCrouch)
		{
			player.m_animator.CrossFadeInFixedTime(CrouchStateHash, 0.15f, 0);
		}
	}

	private static void PlayClip(Player player, AnimationClip clip)
	{
		_pendingRestore = false;
		_overrideController[_sourceClip.name] = clip;
		_slotOverridden = true;
		Animator animator = player.m_animator;
		animator.Play(OverlayStateHash, _overlayLayer, 0f);
		animator.SetLayerWeight(_overlayLayer, 1f);
	}

	private static void TryRestoreClip(Player player)
	{
		if (_overrideController == null || _sourceClip == null)
		{
			_pendingRestore = false;
			return;
		}
		Animator animator = player.m_animator;
		if (!animator.IsInTransition(_overlayLayer) && animator.GetCurrentAnimatorStateInfo(_overlayLayer).shortNameHash != OverlayStateHash)
		{
			RestoreSourceClip();
			_pendingRestore = false;
		}
	}

	private static void RestoreSourceClip()
	{
		if (_slotOverridden && !(_overrideController == null) && !(_sourceClip == null))
		{
			try
			{
				_overrideController[_sourceClip.name] = _sourceClip;
			}
			catch (Exception ex)
			{
				ArcheryModule.Log("Crouch bow draw overlay clip restore failed: " + ex.Message, 1);
			}
			_slotOverridden = false;
		}
	}

	private static void Stop()
	{
		if (_phase != Phase.Off)
		{
			_phase = Phase.Off;
			_pendingRestore = true;
			Animator animator = ((_installedPlayer != null) ? _installedPlayer.m_animator : null);
			if (animator != null && animator.runtimeAnimatorController == _overrideController)
			{
				animator.CrossFadeInFixedTime(NoneStateHash, 0.1f, _overlayLayer);
				animator.SetLayerWeight(_overlayLayer, 1f);
			}
		}
	}

	private static void Teardown()
	{
		Stop();
		Uninstall(_installedPlayer);
		_installedPlayer = null;
		_phase = Phase.Off;
		_pendingRestore = false;
		_warned = false;
	}

	private static void EnsureController(Player player)
	{
		if (_overrideController != null)
		{
			return;
		}
		Animator animator = player.m_animator;
		RuntimeAnimatorController runtimeAnimatorController = animator.runtimeAnimatorController;
		if (runtimeAnimatorController == null || !ScanClips(runtimeAnimatorController, animator))
		{
			return;
		}
		try
		{
			if (runtimeAnimatorController is AnimatorOverrideController overrideController)
			{
				_overrideController = overrideController;
				_originalController = null;
				_ownsController = false;
				return;
			}
			if (_ownedController == null || _ownedController.runtimeAnimatorController != runtimeAnimatorController)
			{
				_ownedController = new AnimatorOverrideController(runtimeAnimatorController);
			}
			_originalController = runtimeAnimatorController;
			_overrideController = _ownedController;
			_ownsController = true;
			animator.runtimeAnimatorController = _ownedController;
		}
		catch (Exception ex)
		{
			_overrideController = null;
			_originalController = null;
			_ownsController = false;
			if (!_warned)
			{
				ArcheryModule.Log("Crouch bow draw overlay failed: " + ex.Message, 0);
				_warned = true;
			}
		}
	}

	private static bool ScanClips(RuntimeAnimatorController controller, Animator animator)
	{
		if (controller != _scannedController)
		{
			_scannedController = controller;
			_sourceClip = null;
			_aimClip = null;
			_recoilClip = null;
			_overlayLayer = Mathf.Clamp(1, 0, animator.layerCount - 1);
			AnimationClip[] animationClips = controller.animationClips;
			foreach (AnimationClip animationClip in animationClips)
			{
				if (!(animationClip == null))
				{
					string name = animationClip.name;
					if (_sourceClip == null && name == "Charge Staff Loop")
					{
						_sourceClip = animationClip;
					}
					else if (_aimClip == null && name == "Bow Aim Idle 01")
					{
						_aimClip = animationClip;
					}
					else if (_recoilClip == null && name == "Bow Aim Recoil")
					{
						_recoilClip = animationClip;
					}
				}
			}
		}
		if (_sourceClip != null && _aimClip != null && _recoilClip != null)
		{
			return true;
		}
		if (!_warned)
		{
			ArcheryModule.Log("Crouch bow draw overlay disabled: clip 'Bow Aim Idle 01', 'Bow Aim Recoil' or 'Charge Staff Loop' not found.", 1);
			_warned = true;
		}
		return false;
	}

	private static void Uninstall(Player player)
	{
		if (!(_overrideController == null))
		{
			RestoreSourceClip();
			Animator animator = ((player != null) ? player.m_animator : null);
			if (_ownsController && animator != null && _originalController != null && animator.runtimeAnimatorController == _overrideController)
			{
				animator.runtimeAnimatorController = _originalController;
			}
			_overrideController = null;
			_originalController = null;
			_ownsController = false;
			_pendingRestore = false;
		}
	}
}
