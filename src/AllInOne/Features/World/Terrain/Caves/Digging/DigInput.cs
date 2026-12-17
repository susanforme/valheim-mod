using System.Text;
using BepInEx.Configuration;
using AllInOne.Terrain.Caves.Patches;
using AllInOne.Terrain.Caves.Util;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Terrain.Caves.Digging;

internal static partial class DigHud
{
	private static void HandleInput()
	{
		StepSize();
		if (Down(CaveSettings.DigShapeKey.Value) && !DigSettings.CycleShape())
		{
			Notify("$hearthbelow_dig_locked", ref _lastLockedMessage);
		}
		if (Down(CaveSettings.DigModeKey.Value) && !DigSettings.CycleMode())
		{
			Notify("$hearthbelow_dig_locked", ref _lastLockedMessage);
		}
	}

	private static void StepSize()
	{
		Player localPlayer = Player.m_localPlayer;
		float num = ((localPlayer != null) ? Mathf.Max(0.01f, localPlayer.m_scrollAmountThreshold) : 0.1f);
		if (Mathf.Abs(_pendingScroll) < num)
		{
			return;
		}
		float num2 = Mathf.Sign(_pendingScroll);
		_pendingScroll = 0f;
		if (Time.unscaledTime - _lastScrollStep < 0.05f)
		{
			return;
		}
		_lastScrollStep = Time.unscaledTime;
		float num3 = num2 * CaveSettings.DigSizeStep.Value * 0.5f;
		if (!DigSettings.AdjustRadius(num3, _radiusCap))
		{
			if (!DigSettings.CustomizationAllowed)
			{
				Notify("$hearthbelow_dig_locked", ref _lastLockedMessage);
			}
			else if (num3 > 0f && ToolCapped)
			{
				Notify("$hearthbelow_dig_tool_capped", ref _lastToolCapMessage);
			}
		}
	}

	private static bool Held(KeyboardShortcut shortcut)
	{
		if (shortcut.MainKey == KeyCode.None || !Input.GetKey(shortcut.MainKey))
		{
			return false;
		}
		foreach (KeyCode modifier in shortcut.Modifiers)
		{
			if (!Input.GetKey(modifier))
			{
				return false;
			}
		}
		return true;
	}

	private static bool Down(KeyboardShortcut shortcut)
	{
		if (shortcut.MainKey == KeyCode.None || !Input.GetKeyDown(shortcut.MainKey))
		{
			return false;
		}
		foreach (KeyCode modifier in shortcut.Modifiers)
		{
			if (!Input.GetKey(modifier))
			{
				return false;
			}
		}
		return true;
	}

	private static void Notify(string token, ref float lastShownAt)
	{
		if (!(Time.time - lastShownAt < 3f))
		{
			lastShownAt = Time.time;
			Player.m_localPlayer?.Message(MessageHud.MessageType.Center, token);
		}
	}

	private static bool AimAtTerrain(Player player, ItemDrop.ItemData tool)
	{
		if (!MeleeAim.Predict(player, tool, out var point, out var normal))
		{
			return false;
		}
		_aimPoint = point;
		_aimNormal = normal;
		return true;
	}

	internal static Vector3 AttackOrigin(Player player, Attack attack)
	{
		Transform transform = player.transform;
		return transform.position + Vector3.up * attack.m_attackHeight + transform.right * attack.m_attackOffset;
	}

	private static void UpdateProjector(Player player, ItemDrop.ItemData tool, bool held)
	{
		if (EnsureProjector())
		{
			if (!AimAtTerrain(player, tool))
			{
				ShowProjector(show: false);
				return;
			}
			ShowProjector(show: true);
			_projector.transform.position = _aimPoint;
			_projector.Normal = _aimNormal;
			_projector.Radius = Shown.Radius;
			_projector.Square = Shown.Shape == CaveSettings.DigShape.Cube;
			_projector.Width = CaveSettings.DigPreviewWidth.Value;
			_projector.EdgeTint = CaveSettings.DigPreviewOutlineColor.Value;
			_projector.CenterAlpha = CaveSettings.DigPreviewFillCenterAlpha.Value;
			_projector.EdgeAlpha = CaveSettings.DigPreviewFillEdgeAlpha.Value;
			_projector.ShowFill = CaveSettings.DigPreviewFill.IsOn();
			_projector.ShowOutline = CaveSettings.DigPreviewOutline.IsOn();
			_projector.ShowImpact = CaveSettings.DigPreviewImpact.IsOn();
			_projector.ImpactSize = CaveSettings.DigPreviewImpactSize.Value;
			Color value = CaveSettings.DigPreviewColor.Value;
			_projector.Tint = (held ? new Color(value.r, value.g, value.b, Mathf.Min(1f, value.a * 2f)) : value);
		}
	}

	private static void ShowProjector(bool show)
	{
		if (_projector != null && _projector.gameObject.activeSelf != show)
		{
			_projector.gameObject.SetActive(show);
		}
	}

	private static CircleProjector? FindSegmentSource()
	{
		Player localPlayer = Player.m_localPlayer;
		CircleProjector circleProjector = ((localPlayer != null && localPlayer.m_placeMarker != null) ? localPlayer.m_placeMarker.GetComponentInChildren<CircleProjector>(includeInactive: true) : null);
		if (circleProjector != null && circleProjector.m_prefab != null)
		{
			_projectorSource = Loc.T("cave.preview.place", circleProjector.name);
			return circleProjector;
		}
		CircleProjector[] array = Resources.FindObjectsOfTypeAll<CircleProjector>();
		foreach (CircleProjector circleProjector2 in array)
		{
			if (!(circleProjector2 == null) && !(circleProjector2.m_prefab == null))
			{
				_projectorSource = Loc.T("cave.preview.scan", circleProjector2.name);
				return circleProjector2;
			}
		}
		_projectorSource = Loc.T("cave.none");
		return null;
	}

	private static bool EnsureProjector()
	{
		if (_projector != null)
		{
			return true;
		}
		if (_projectorFailed)
		{
			return false;
		}
		CircleProjector circleProjector = FindSegmentSource();
		GameObject gameObject = new GameObject("HearthBelow_DigPreview");
		DigProjector digProjector = gameObject.AddComponent<DigProjector>();
		if (circleProjector == null || !digProjector.Bind(circleProjector.m_prefab, Layers.Terrain))
		{
			Object.Destroy(gameObject);
			_projectorFailed = true;
			AllInOnePlugin.Log.LogWarning("No usable line material found - the dig preview is off for this session.");
			return false;
		}
		AllInOnePlugin.Log.Debug?.Write(string.Format("Dig preview material from {0}", _projectorSource));
		_projector = digProjector;
		return true;
	}
}
