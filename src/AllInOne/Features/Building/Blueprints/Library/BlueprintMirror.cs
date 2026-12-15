using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn;
using UnityEngine;

namespace PlanBuild.Blueprints;

public static class BlueprintMirror
{
	public const string NameSuffix = " (mirrored)";

	public const string IDSuffix = "_(mirrored)";

	private static readonly int[] CorrectionCandidates = new int[4] { 0, 180, 90, 270 };

	private const float SnapPointTolerance = 0.02f;

	private static readonly Dictionary<string, int> Corrections = new Dictionary<string, int>();

	private static Dictionary<string, int> Overrides;

	public static Vector3 MirrorPosition(Vector3 position)
	{
		return new Vector3(0f - position.x, position.y, position.z);
	}

	public static Quaternion MirrorRotation(Quaternion rotation)
	{
		return new Quaternion(rotation.x, 0f - rotation.y, 0f - rotation.z, rotation.w);
	}

	public static Quaternion MirrorRotation(Quaternion rotation, int correction)
	{
		return MirrorRotation(rotation) * YawRotation(correction);
	}

	public static Vector3 MirrorScale(Vector3 scale, int correction)
	{
		if (correction % 180 != 0)
		{
			return new Vector3(scale.z, scale.y, scale.x);
		}
		return scale;
	}

	public static int MirrorYaw(int degrees)
	{
		return -degrees;
	}

	public static string MirroredName(string name)
	{
		if (!name.EndsWith(" (mirrored)", StringComparison.Ordinal))
		{
			return name + " (mirrored)";
		}
		return name.Substring(0, name.Length - " (mirrored)".Length);
	}

	public static string MirroredID(string id)
	{
		if (!IsMirroredID(id))
		{
			return id + "_(mirrored)";
		}
		return id.Substring(0, id.Length - "_(mirrored)".Length);
	}

	public static bool IsMirroredID(string id)
	{
		return id.EndsWith("_(mirrored)", StringComparison.Ordinal);
	}

	public static Quaternion YawRotation(int degrees)
	{
		float f = (float)degrees * ((float)Math.PI / 180f) / 2f;
		return new Quaternion(0f, Mathf.Sin(f), 0f, Mathf.Cos(f));
	}

	public static int FindCorrection(IList<Vector3> snapPoints)
	{
		if (snapPoints.Count == 0)
		{
			return 0;
		}
		int[] correctionCandidates = CorrectionCandidates;
		foreach (int num in correctionCandidates)
		{
			Quaternion turn = YawRotation(num);
			if (snapPoints.All((Vector3 p) => ContainsPoint(snapPoints, MirrorPosition(turn * p))))
			{
				return num;
			}
		}
		return 0;
	}

	private static bool ContainsPoint(IList<Vector3> points, Vector3 point)
	{
		return points.Any((Vector3 p) => (p - point).sqrMagnitude < 0.0004f);
	}

	internal static int GetCorrection(string prefabName)
	{
		if (Corrections.TryGetValue(prefabName, out var value))
		{
			return value;
		}
		if (Overrides == null)
		{
			Overrides = ParseOverrides(Config.MirrorOverridesConfig.Value);
		}
		if (!Overrides.TryGetValue(prefabName, out value))
		{
			value = FindCorrection(GetSnapPoints(prefabName));
		}
		Corrections[prefabName] = value;
		return value;
	}

	private static List<Vector3> GetSnapPoints(string prefabName)
	{
		List<Vector3> list = new List<Vector3>();
		GameObject gameObject = (ZNetScene.instance ? ZNetScene.instance.GetPrefab(prefabName) : null);
		if ((bool)gameObject && gameObject.TryGetComponent<Piece>(out var component))
		{
			List<Transform> list2 = new List<Transform>();
			component.GetSnapPoints(list2);
			list.AddRange(list2.Select((Transform x) => x.localPosition));
		}
		return list;
	}

	private static Dictionary<string, int> ParseOverrides(string value)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		string[] array = value.Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			string[] array2 = text.Split(new char[1] { ':' });
			if (array2.Length == 2 && int.TryParse(array2[1].Trim(), out var result) && result % 90 == 0)
			{
				dictionary[array2[0].Trim()] = (result % 360 + 360) % 360;
			}
			else
			{
				AllInOne.AllInOnePlugin.Log.LogWarning("Invalid mirror rotation override '" + text.Trim() + "', expected prefab:degrees with 0, 90, 180 or 270");
			}
		}
		return dictionary;
	}

	internal static void ClearCorrections()
	{
		Corrections.Clear();
		Overrides = null;
	}

	internal static void MirrorChildren(Transform root)
	{
		foreach (Transform item in root)
		{
			if (item.name == "_GhostOnly")
			{
				continue;
			}
			if (item.TryGetComponent<LineRenderer>(out var component))
			{
				Vector3[] array = new Vector3[component.positionCount];
				component.GetPositions(array);
				for (int i = 0; i < array.Length; i++)
				{
					array[i] = MirrorPosition(array[i]);
				}
				component.SetPositions(array);
			}
			else
			{
				int correction = ((!item.CompareTag("snappoint") && !(item.name == "place_collider")) ? GetCorrection(item.name.Split(new char[1] { '(' })[0]) : 0);
				item.localPosition = MirrorPosition(item.localPosition);
				item.localRotation = MirrorRotation(item.localRotation, correction);
				item.localScale = MirrorScale(item.localScale, correction);
			}
		}
	}
}
