// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class SnapPoints
{
	internal sealed class Extra : MonoBehaviour
	{
		internal Transform[] Points;
	}

	private static class Marker
	{
		private static GameObject _root;

		private static LineRenderer[] _lines;

		private static int _shownFrame = -10;

		internal static void HideIfStale()
		{
			if (_root != null && _root.activeSelf && Time.frameCount - _shownFrame > 1)
			{
				Hide();
			}
		}

		internal static void Show(Vector3 p)
		{
			Ensure();
			_shownFrame = Time.frameCount;
			_root.SetActive(value: true);
			Set(_lines[0], p - Vector3.right * 0.3f, p + Vector3.right * 0.3f);
			Set(_lines[1], p - Vector3.up * 0.3f, p + Vector3.up * 0.3f);
			Set(_lines[2], p - Vector3.forward * 0.3f, p + Vector3.forward * 0.3f);
		}

		internal static void Hide()
		{
			if (_root != null)
			{
				_root.SetActive(value: false);
			}
		}

		private static void Set(LineRenderer lr, Vector3 from, Vector3 to)
		{
			lr.SetPosition(0, from);
			lr.SetPosition(1, to);
		}

		private static void Ensure()
		{
			if (_root != null)
			{
				return;
			}
			_root = new GameObject("AllInOne.SnapMarker");
			UnityEngine.Object.DontDestroyOnLoad(_root);
			Shader shader = Shader.Find("Sprites/Default");
			Color color = new Color(1f, 0.85f, 0.2f, 0.95f);
			_lines = new LineRenderer[3];
			for (int i = 0; i < 3; i++)
			{
				GameObject gameObject = new GameObject("axis" + i);
				gameObject.transform.SetParent(_root.transform);
				LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
				lineRenderer.positionCount = 2;
				lineRenderer.useWorldSpace = true;
				lineRenderer.startWidth = 0.05f;
				lineRenderer.endWidth = 0.05f;
				if (shader != null)
				{
					lineRenderer.material = new Material(shader);
				}
				lineRenderer.startColor = color;
				lineRenderer.endColor = color;
				_lines[i] = lineRenderer;
			}
		}
	}

	private const float Same = 0.05f;

	private static Piece _target;

	private static int _targetIndex = -1;

	internal static bool RayHit;

	internal static Piece RayPiece;

	private static readonly List<Transform> _tmp = new List<Transform>();

	private static AccessTools.FieldRef<Player, int> _manualRef;

	private static AccessTools.FieldRef<Player, List<Transform>> _ghostPointsRef;

	internal static bool ExtraEnabled
	{
		get
		{
			if (AllInOnePlugin.ExtraSnapPoints != null)
			{
				return AllInOnePlugin.ExtraSnapPoints.Value;
			}
			return false;
		}
	}

	internal static bool TargetEnabled
	{
		get
		{
			if (AllInOnePlugin.SnapTargetEnabled != null)
			{
				return AllInOnePlugin.SnapTargetEnabled.Value;
			}
			return false;
		}
	}

	internal static void Append(Piece piece, List<Transform> points)
	{
		if (!ExtraEnabled || piece == null || points == null)
		{
			return;
		}
		Extra extra = piece.GetComponent<Extra>();
		if (extra == null)
		{
			extra = Build(piece);
		}
		if (extra.Points == null)
		{
			return;
		}
		for (int i = 0; i < extra.Points.Length; i++)
		{
			if (extra.Points[i] != null)
			{
				points.Add(extra.Points[i]);
			}
		}
	}

	private static bool Eligible(Piece piece)
	{
		if (piece.m_cultivatedGroundOnly || piece.m_groundPiece)
		{
			return false;
		}
		if (piece.GetComponent<Plant>() != null)
		{
			return false;
		}
		if (piece.GetComponent<TerrainModifier>() != null)
		{
			return false;
		}
		if (piece.GetComponent<TerrainOp>() != null)
		{
			return false;
		}
		return true;
	}

	private static Extra Build(Piece piece)
	{
		Extra extra = piece.gameObject.AddComponent<Extra>();
		if (!Eligible(piece))
		{
			return extra;
		}
		Transform transform = piece.transform;
		List<Vector3> list = new List<Vector3>();
		for (int i = 0; i < transform.childCount; i++)
		{
			Transform child = transform.GetChild(i);
			if (child.CompareTag("snappoint"))
			{
				list.Add(child.localPosition);
			}
		}
		List<Vector3> list2 = new List<Vector3>();
		List<string> list3 = new List<string>();
		Add(list, list2, list3, Vector3.zero, Loc.T("snap_center", "Base"));
		Vector3[] quad;
		if (list.Count == 2)
		{
			Add(list, list2, list3, (list[0] + list[1]) * 0.5f, Loc.T("snap_middle", "Middle"));
		}
		else if (list.Count == 4 && SortQuad(list, out quad))
		{
			for (int j = 0; j < 4; j++)
			{
				Add(list, list2, list3, (quad[j] + quad[(j + 1) % 4]) * 0.5f, Loc.F("snap_edge", "Edge {0}", j + 1));
			}
			Add(list, list2, list3, (quad[0] + quad[1] + quad[2] + quad[3]) * 0.25f, Loc.T("snap_middle", "Middle"));
		}
		extra.Points = new Transform[list2.Count];
		for (int k = 0; k < list2.Count; k++)
		{
			GameObject gameObject = new GameObject(list3[k]);
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			gameObject.transform.localPosition = list2[k];
			extra.Points[k] = gameObject.transform;
		}
		return extra;
	}

	private static void Add(List<Vector3> vanilla, List<Vector3> pos, List<string> names, Vector3 p, string name)
	{
		for (int i = 0; i < vanilla.Count; i++)
		{
			if ((vanilla[i] - p).sqrMagnitude < 0.0025000002f)
			{
				return;
			}
		}
		for (int j = 0; j < pos.Count; j++)
		{
			if ((pos[j] - p).sqrMagnitude < 0.0025000002f)
			{
				return;
			}
		}
		pos.Add(p);
		names.Add(name);
	}

	private static bool SortQuad(List<Vector3> p, out Vector3[] quad)
	{
		quad = null;
		Vector3 vector = (p[0] + p[1] + p[2] + p[3]) * 0.25f;
		Vector3 vector2 = Vector3.Cross(p[1] - p[0], p[2] - p[0]);
		if (vector2.sqrMagnitude < 1E-06f)
		{
			vector2 = Vector3.Cross(p[1] - p[0], p[3] - p[0]);
		}
		if (vector2.sqrMagnitude < 1E-06f)
		{
			return false;
		}
		vector2.Normalize();
		for (int i = 0; i < 4; i++)
		{
			if (Mathf.Abs(Vector3.Dot(p[i] - p[0], vector2)) > 0.05f)
			{
				return false;
			}
		}
		Vector3 rhs = p[0] - vector;
		if (rhs.sqrMagnitude < 1E-06f)
		{
			return false;
		}
		rhs.Normalize();
		Vector3 rhs2 = Vector3.Cross(vector2, rhs);
		float[] array = new float[4];
		int[] array2 = new int[4] { 0, 1, 2, 3 };
		for (int j = 0; j < 4; j++)
		{
			Vector3 lhs = p[j] - vector;
			array[j] = Mathf.Atan2(Vector3.Dot(lhs, rhs2), Vector3.Dot(lhs, rhs));
		}
		Array.Sort(array, array2);
		quad = new Vector3[4];
		for (int k = 0; k < 4; k++)
		{
			quad[k] = p[array2[k]];
		}
		return true;
	}

	private static void ResetTarget()
	{
		_target = null;
		_targetIndex = -1;
		Marker.Hide();
	}

	internal static void HandleInput()
	{
		Marker.HideIfStale();
		Player localPlayer = Player.m_localPlayer;
		if (!TargetEnabled || localPlayer == null || localPlayer.IsDead() || !localPlayer.InPlaceMode())
		{
			if (_target != null)
			{
				ResetTarget();
			}
		}
		else
		{
			if (ConfigWindow.AnyOpen || (Chat.instance != null && Chat.instance.HasFocus()) || Console.IsVisible() || TextInput.IsVisible() || Hud.IsPieceSelectionVisible() || !AllInOnePlugin.SnapTargetKey.Value.IsDown())
			{
				return;
			}
			Piece rayPiece = RayPiece;
			if (rayPiece == null)
			{
				if (_target != null)
				{
					ResetTarget();
					ShowAuto(localPlayer);
				}
				return;
			}
			_tmp.Clear();
			rayPiece.GetSnapPoints(_tmp);
			if (_tmp.Count == 0)
			{
				ResetTarget();
				ShowAuto(localPlayer);
				return;
			}
			if (rayPiece != _target)
			{
				_target = rayPiece;
				_targetIndex = 0;
			}
			else
			{
				_targetIndex++;
			}
			if (_targetIndex >= _tmp.Count)
			{
				ResetTarget();
				ShowAuto(localPlayer);
				return;
			}
			localPlayer.Message(MessageHud.MessageType.Center, Loc.F("snap_target", "Snap to: {0} ({1}/{2})", _tmp[_targetIndex].name, _targetIndex + 1, _tmp.Count));
		}
	}

	private static void ShowAuto(Player player)
	{
		player.Message(MessageHud.MessageType.Center, Loc.T("snap_target_auto", "Snap to: automatic"));
	}

	internal static void Override(Player player, Transform ghost, ref Transform a, ref Transform b, ref bool result)
	{
		if (!TargetEnabled || _target == null)
		{
			Marker.Hide();
			return;
		}
		if (RayHit && RayPiece != _target)
		{
			ResetTarget();
			return;
		}
		_tmp.Clear();
		_target.GetSnapPoints(_tmp);
		if (_targetIndex < 0 || _targetIndex >= _tmp.Count)
		{
			ResetTarget();
			return;
		}
		Transform transform = _tmp[_targetIndex];
		if (_manualRef == null)
		{
			_manualRef = AccessTools.FieldRefAccess<Player, int>("m_manualSnapPoint");
			_ghostPointsRef = AccessTools.FieldRefAccess<Player, List<Transform>>("m_tempSnapPoints1");
		}
		List<Transform> list = _ghostPointsRef(player);
		int num = _manualRef(player);
		Transform transform2 = null;
		if (list != null && num >= 0 && num < list.Count)
		{
			transform2 = list[num];
		}
		else if (list != null)
		{
			float num2 = float.MaxValue;
			for (int i = 0; i < list.Count; i++)
			{
				float sqrMagnitude = (list[i].position - transform.position).sqrMagnitude;
				if (sqrMagnitude < num2)
				{
					num2 = sqrMagnitude;
					transform2 = list[i];
				}
			}
		}
		if (transform2 == null)
		{
			transform2 = ghost;
		}
		a = transform2;
		b = transform;
		result = true;
		Marker.Show(transform.position);
	}
}

[HarmonyPatch(typeof(Piece), "GetSnapPoints", new Type[] { typeof(List<Transform>) })]
internal static class Patch_Piece_GetSnapPoints
{
	private static void Postfix(Piece __instance, List<Transform> points)
	{
		SnapPoints.Append(__instance, points);
	}
}

[HarmonyPatch(typeof(Player), "PieceRayTest")]
internal static class Patch_Player_PieceRayTest
{
	private static void Postfix(bool __result, ref Piece piece)
	{
		SnapPoints.RayHit = __result;
		SnapPoints.RayPiece = (__result ? piece : null);
	}
}

[HarmonyPatch(typeof(Player), "FindClosestSnapPoints")]
internal static class Patch_Player_FindClosestSnapPoints
{
	private static void Postfix(Player __instance, Transform ghost, ref Transform a, ref Transform b, ref bool __result)
	{
		SnapPoints.Override(__instance, ghost, ref a, ref b, ref __result);
	}
}
