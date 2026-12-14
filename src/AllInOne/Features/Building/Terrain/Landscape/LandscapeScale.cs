using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class LandscapeScale
{
	[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
	private static class Player_UpdatePlacementGhost_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static void Prefix(Player __instance, GameObject ___m_placementGhost, PieceTable ___m_buildPieces)
		{
			if (!(__instance != Player.m_localPlayer) && !(___m_placementGhost == null) && IsActive(___m_buildPieces, ___m_placementGhost.name))
			{
				GameObject selectedPrefab = ___m_buildPieces.GetSelectedPrefab();
				if (selectedPrefab != null && selectedPrefab.name == ___m_placementGhost.name)
				{
					___m_placementGhost.transform.localScale = Vector3.Scale(selectedPrefab.transform.localScale, CurrentScale(selectedPrefab.name));
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "PlacePiece")]
	private static class Player_PlacePiece_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static void Prefix(Player __instance, Piece piece, PieceTable ___m_buildPieces)
		{
			_placing = null;
			if (__instance == Player.m_localPlayer && piece != null && IsActive(___m_buildPieces, piece.name))
			{
				Vector3 vector = CurrentScale(piece.name);
				if (vector != Vector3.one)
				{
					_placing = (Vector3.Scale(piece.transform.localScale, vector), CostAdjust(vector));
				}
			}
		}

		private static void Postfix()
		{
			_placing = null;
		}
	}

	[HarmonyPatch(typeof(Piece), "SetCreator")]
	private static class Piece_SetCreator_Patch
	{
		private static void Postfix(Piece __instance)
		{
			if (!_placing.HasValue)
			{
				return;
			}
			(Vector3 Scale, int CostAdjust) value = _placing.Value;
			Vector3 item = value.Scale;
			int item2 = value.CostAdjust;
			_placing = null;
			ZNetView component = __instance.GetComponent<ZNetView>();
			if (component != null && component.IsValid())
			{
				component.SetLocalScale(item);
				if (item2 != 0)
				{
					component.GetZDO().Set(CostAdjustHash, item2);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Piece), "DropResources")]
	private static class Piece_DropResources_Patch
	{
		private static void Prefix(Piece __instance)
		{
			string prefabName = Utils.GetPrefabName(__instance.gameObject.name);
			if (!IsScalable(prefabName) || ZNetScene.instance == null)
			{
				return;
			}
			GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
			Piece piece = ((prefab == null) ? null : prefab.GetComponent<Piece>());
			if (!(piece == null))
			{
				ZNetView component = __instance.GetComponent<ZNetView>();
				int costAdjust = ((component != null && component.IsValid()) ? component.GetZDO().GetInt(CostAdjustHash) : 0);
				int num = Mathf.Min(__instance.m_resources.Length, piece.m_resources.Length);
				for (int i = 0; i < num; i++)
				{
					__instance.m_resources[i].m_amount = Adjusted(BaseAmount(piece, i), costAdjust);
				}
			}
		}
	}

	private const float RepeatDelay = 0.35f;

	private const float RepeatInterval = 0.07f;

	private static readonly Dictionary<string, Vector3> Scales = new Dictionary<string, Vector3>(StringComparer.Ordinal);

	private static readonly int CostAdjustHash = SaveKeys.HoeCostAdjust.GetStableHashCode();

	private static string _pieceName;

	private static KeyCode _heldKey;

	private static float _nextRepeat;

	private static (Vector3 Scale, int CostAdjust)? _placing;

	private static Piece _costPiece;

	private static int[] _baseAmounts;

	private static int _appliedAdjust;

	internal static bool IsScalable(string prefabName)
	{
		if (prefabName != null && prefabName.StartsWith("mm_place_", StringComparison.Ordinal))
		{
			return !prefabName.StartsWith("mm_place_pond_", StringComparison.Ordinal);
		}
		return false;
	}

	internal static void EnableScaleSync(GameObject prefab)
	{
		ZNetView zNetView = ((prefab == null) ? null : prefab.GetComponent<ZNetView>());
		if (zNetView != null)
		{
			zNetView.m_syncInitialScale = true;
		}
	}

	internal static void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		Piece piece = SelectedScalablePiece(localPlayer);
		string text = ((piece != null) ? piece.name : null);
		if (text != _pieceName)
		{
			_pieceName = text;
			_heldKey = KeyCode.None;
		}
		if (text != null && !TerrainReset_Patches.IgnoreKeyPresses())
		{
			HandleInput(localPlayer, text);
		}
		ApplyCost(piece, (text != null) ? CostAdjust(CurrentScale(text)) : 0);
	}

	private static void HandleInput(Player player, string pieceName)
	{
		if (LandscapeSettings.scaleResetKey.Value != KeyCode.None && Input.GetKeyDown(LandscapeSettings.scaleResetKey.Value))
		{
			Scales.Remove(pieceName);
			player.Message(MessageHud.MessageType.Center, RampText.Get("hoe_scale_reset"));
			return;
		}
		int num = PollDirection();
		if (num != 0)
		{
			Vector3 value = Adjust(CurrentScale(pieceName), num);
			Scales[pieceName] = value;
			player.Message(MessageHud.MessageType.Center, RampText.Get("hoe_scale_changed", value.x.ToString("0.##"), value.y.ToString("0.##"), value.z.ToString("0.##")));
		}
	}

	private static Piece SelectedScalablePiece(Player player)
	{
		if (!LandscapeTools.Enabled || !LandscapeSettings.enableScaling.Value || !Selection_Patches.IsUsingHoe(player) || Hud.IsPieceSelectionVisible())
		{
			return null;
		}
		Piece selectedPiece = player.GetSelectedPiece();
		if (!(selectedPiece != null) || !IsScalable(selectedPiece.name))
		{
			return null;
		}
		return selectedPiece;
	}

	private static int CostAdjust(Vector3 scale)
	{
		float num = Mathf.Log(1f + LandscapeSettings.scaleStep.Value);
		return Mathf.RoundToInt((Mathf.Log(scale.x) + Mathf.Log(scale.y) + Mathf.Log(scale.z)) / (3f * num)) * LandscapeSettings.scaleCostPerStep.Value;
	}

	private static int Adjusted(int baseAmount, int costAdjust)
	{
		if (baseAmount > 0)
		{
			return Mathf.Max(1, baseAmount + costAdjust);
		}
		return baseAmount;
	}

	private static int BaseAmount(Piece prefabPiece, int index)
	{
		if (prefabPiece == _costPiece && _baseAmounts != null && index < _baseAmounts.Length)
		{
			return _baseAmounts[index];
		}
		return prefabPiece.m_resources[index].m_amount;
	}

	private static void ApplyCost(Piece piece, int costAdjust)
	{
		if (piece != _costPiece)
		{
			RestoreCost();
			if (piece == null)
			{
				return;
			}
			_costPiece = piece;
			_baseAmounts = Array.ConvertAll(piece.m_resources, (Piece.Requirement requirement) => requirement.m_amount);
		}
		if (costAdjust != _appliedAdjust)
		{
			_appliedAdjust = costAdjust;
			int num = Mathf.Min(piece.m_resources.Length, _baseAmounts.Length);
			for (int num2 = 0; num2 < num; num2++)
			{
				piece.m_resources[num2].m_amount = Adjusted(_baseAmounts[num2], costAdjust);
			}
		}
	}

	internal static void Reset()
	{
		RestoreCost();
		Scales.Clear();
		_pieceName = null;
		_placing = null;
	}

	private static void RestoreCost()
	{
		if (_costPiece != null && _baseAmounts != null)
		{
			int num = Mathf.Min(_costPiece.m_resources.Length, _baseAmounts.Length);
			for (int i = 0; i < num; i++)
			{
				_costPiece.m_resources[i].m_amount = _baseAmounts[i];
			}
		}
		_costPiece = null;
		_baseAmounts = null;
		_appliedAdjust = 0;
	}

	private static bool IsActive(PieceTable table, string prefabName)
	{
		if (LandscapeTools.Enabled && IsScalable(prefabName))
		{
			return Selection_Patches.IsHoeTable(table);
		}
		return false;
	}

	private static Vector3 CurrentScale(string pieceName)
	{
		if (!LandscapeSettings.enableScaling.Value || !Scales.TryGetValue(pieceName, out var value))
		{
			return Vector3.one;
		}
		return new Vector3(Clamp(value.x), Clamp(value.y), Clamp(value.z));
	}

	private static int PollDirection()
	{
		KeyCode value = LandscapeSettings.scaleUpKey.Value;
		KeyCode value2 = LandscapeSettings.scaleDownKey.Value;
		KeyCode keyCode = ((value != KeyCode.None && Input.GetKey(value)) ? value : ((value2 != KeyCode.None && Input.GetKey(value2)) ? value2 : KeyCode.None));
		if (keyCode == KeyCode.None)
		{
			_heldKey = KeyCode.None;
			return 0;
		}
		if (keyCode != _heldKey)
		{
			_heldKey = keyCode;
			_nextRepeat = Time.time + 0.35f;
		}
		else
		{
			if (!(Time.time >= _nextRepeat))
			{
				return 0;
			}
			_nextRepeat = Time.time + 0.07f;
		}
		if (keyCode != value)
		{
			return -1;
		}
		return 1;
	}

	private static Vector3 Adjust(Vector3 scale, int direction)
	{
		float num = ((direction > 0) ? (1f + LandscapeSettings.scaleStep.Value) : (1f / (1f + LandscapeSettings.scaleStep.Value)));
		bool flag = IsHeld(LandscapeSettings.scaleXModifier.Value);
		bool flag2 = IsHeld(LandscapeSettings.scaleYModifier.Value);
		if (flag && flag2)
		{
			scale.z = Clamp(scale.z * num);
		}
		else if (flag)
		{
			scale.x = Clamp(scale.x * num);
		}
		else if (flag2)
		{
			scale.y = Clamp(scale.y * num);
		}
		else
		{
			scale = new Vector3(Clamp(scale.x * num), Clamp(scale.y * num), Clamp(scale.z * num));
		}
		return scale;
	}

	private static float Clamp(float value)
	{
		float num = Mathf.Clamp(value, LandscapeSettings.minScale.Value, Mathf.Max(LandscapeSettings.minScale.Value, LandscapeSettings.maxScale.Value));
		if (!(Mathf.Abs(num - 1f) < 0.001f))
		{
			return num;
		}
		return 1f;
	}

	private static bool IsHeld(KeyCode key)
	{
		if (key == KeyCode.None)
		{
			return false;
		}
		if (!Input.GetKey(key))
		{
			return Input.GetKey(OtherSide(key));
		}
		return true;
	}

	private static KeyCode OtherSide(KeyCode key)
	{
		return key switch
		{
			KeyCode.LeftShift => KeyCode.RightShift,
			KeyCode.RightShift => KeyCode.LeftShift,
			KeyCode.LeftControl => KeyCode.RightControl,
			KeyCode.RightControl => KeyCode.LeftControl,
			KeyCode.LeftAlt => KeyCode.RightAlt,
			KeyCode.RightAlt => KeyCode.LeftAlt,
			_ => key,
		};
	}
}
