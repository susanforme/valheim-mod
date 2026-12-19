// Adapted from More Vanilla Build Prefabs 1.7.3 by Searica.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BuildingPieces.Extensions;
using BuildingPieces.Utils;
using UnityEngine;

namespace BuildingPieces.Utils
{
	internal static class ColliderManager
	{
		internal static void AddBoxCollider(GameObject prefab, Vector3 center, Vector3 size, bool local = true)
		{
			BoxCollider boxCollider = prefab.AddComponent<BoxCollider>();
			if (local)
			{
				boxCollider.center = center;
				boxCollider.size = size;
			}
			else
			{
				boxCollider.center = prefab.transform.InverseTransformPoint(center);
				boxCollider.size = prefab.transform.InverseTransformPoint(size);
			}
		}

		internal static void PatchCollider(GameObject prefab)
		{
			Bounds meshBounds = GetMeshBounds(prefab);
			AddBoxCollider(prefab, meshBounds.center, meshBounds.size);
		}

		internal static Bounds GetRendererBounds(GameObject prefab)
		{
			Bounds result = new Bounds
			{
				center = prefab.transform.localPosition
			};
			Renderer[] componentsInChildren = prefab.GetComponentsInChildren<Renderer>();
			foreach (Renderer renderer in componentsInChildren)
			{
				result.Encapsulate(renderer.bounds);
			}
			return result;
		}

		internal static Bounds GetMeshBounds(GameObject prefab)
		{
			Bounds result = default(Bounds);
			bool flag = false;
			MeshRenderer[] componentsInChildren = prefab.GetComponentsInChildren<MeshRenderer>();
			foreach (MeshRenderer meshRenderer in componentsInChildren)
			{
				if (!flag)
				{
					result.center = meshRenderer.bounds.center;
					result.size = meshRenderer.bounds.size;
					flag = true;
				}
				else
				{
					result.Encapsulate(meshRenderer.bounds);
				}
			}
			SkinnedMeshRenderer[] componentsInChildren2 = prefab.GetComponentsInChildren<SkinnedMeshRenderer>();
			foreach (SkinnedMeshRenderer obj in componentsInChildren2)
			{
				Bounds bounds = obj.sharedMesh.bounds;
				Transform transform = obj.transform;
				Vector3 point = transform.TransformPoint(bounds.max);
				Vector3 point2 = transform.TransformPoint(bounds.min);
				if (!flag)
				{
					result.center = 0.5f * (bounds.min + bounds.max);
					result.size = bounds.max - bounds.min;
					flag = true;
				}
				else
				{
					result.Encapsulate(point);
					result.Encapsulate(point2);
				}
			}
			return result;
		}

		internal static Bounds GetColliderBounds(GameObject prefab)
		{
			Bounds result = default(Bounds);
			foreach (Collider allCollider in GetAllColliders(prefab))
			{
				result.Encapsulate(allCollider.bounds);
			}
			return result;
		}

		internal static void RemoveColliders(GameObject prefab)
		{
			Collider[] componentsInChildren = prefab.GetComponentsInChildren<Collider>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
			}
		}

		internal static Vector3 GetCenter(GameObject prefab)
		{
			List<Collider> allColliders = GetAllColliders(prefab);
			Vector3 zero = Vector3.zero;
			foreach (Collider item in allColliders)
			{
				if ((bool)item)
				{
					zero += item.bounds.center;
				}
			}
			return zero / allColliders.Count;
		}

		internal static List<Collider> GetAllColliders(GameObject prefab)
		{
			Collider[] componentsInChildren = prefab.GetComponentsInChildren<Collider>();
			List<Collider> list = new List<Collider>
			{
				Capacity = componentsInChildren.Length
			};
			Collider[] array = componentsInChildren;
			foreach (Collider collider in array)
			{
				if (collider.enabled && collider.gameObject.activeInHierarchy && !collider.isTrigger)
				{
					list.Add(collider);
				}
			}
			return list;
		}
	}
	internal static class ReflectionUtils
	{
		public const BindingFlags AllBindings = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.GetField | BindingFlags.SetField | BindingFlags.GetProperty | BindingFlags.SetProperty;

		internal static MethodInfo GetMethod(Type type, string name, Type[] types)
		{
			MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.GetField | BindingFlags.SetField | BindingFlags.GetProperty | BindingFlags.SetProperty);
			foreach (MethodInfo methodInfo in methods)
			{
				if (methodInfo.Name == name && HasMatchingParameterTypes(0, types, methodInfo.GetParameters()))
				{
					return methodInfo;
				}
			}
			return null;
		}

		internal static MethodInfo GetGenericMethod(Type type, string name, int genericParameterCount, Type[] types)
		{
			MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.GetField | BindingFlags.SetField | BindingFlags.GetProperty | BindingFlags.SetProperty);
			foreach (MethodInfo methodInfo in methods)
			{
				if (methodInfo.IsGenericMethod && methodInfo.ContainsGenericParameters && methodInfo.Name == name && HasMatchingParameterTypes(genericParameterCount, types, methodInfo.GetParameters()))
				{
					return methodInfo;
				}
			}
			return null;
		}

		private static bool HasMatchingParameterTypes(int genericParameterCount, Type[] types, ParameterInfo[] parameters)
		{
			if (parameters.Length < genericParameterCount || parameters.Length != types.Length)
			{
				return false;
			}
			int num = 0;
			for (int i = 0; i < parameters.Length; i++)
			{
				if (parameters[i].ParameterType.IsGenericParameter)
				{
					num++;
				}
				else if (types[i] != parameters[i].ParameterType)
				{
					return false;
				}
			}
			if (num != genericParameterCount)
			{
				return false;
			}
			return true;
		}
	}
}
namespace BuildingPieces.SnapPoints
{
	internal sealed class NamedSnapPoint
	{
		public Vector3 LocalPosition { get; }

		public string Name { get; }

		public NamedSnapPoint(Vector3 localPosition, string name)
		{
			LocalPosition = localPosition;
			Name = name;
		}

		public NamedSnapPoint(float x, float y, float z, string name)
		{
			LocalPosition = new Vector3(x, y, z);
			Name = name;
		}

		public override string ToString()
		{
			return $"{LocalPosition} [{Name}]";
		}
	}
	// Stored on the custom prefab so Unity remaps the references when cloning it.
	// Vanilla scans only tagged children, independently of their active state.
	internal sealed class SupplementalPoints : MonoBehaviour
	{
		public List<Transform> Points = new();
	}

	internal static class SnapPointManager
	{
		private static readonly Dictionary<string, Vector3> Corners = new Dictionary<string, Vector3>
		{
			{
				"$hud_snappoint_bottom $hud_snappoint_corner 1",
				new Vector3(-1f, -1f, -1f)
			},
			{
				"$hud_snappoint_bottom $hud_snappoint_corner 2",
				new Vector3(-1f, -1f, 1f)
			},
			{
				"$hud_snappoint_bottom $hud_snappoint_corner 3",
				new Vector3(1f, -1f, 1f)
			},
			{
				"$hud_snappoint_bottom $hud_snappoint_corner 4",
				new Vector3(1f, -1f, -1f)
			},
			{
				"$hud_snappoint_top $hud_snappoint_corner 1",
				new Vector3(-1f, 1f, -1f)
			},
			{
				"$hud_snappoint_top $hud_snappoint_corner 2",
				new Vector3(-1f, 1f, 1f)
			},
			{
				"$hud_snappoint_top $hud_snappoint_corner 3",
				new Vector3(1f, 1f, 1f)
			},
			{
				"$hud_snappoint_top $hud_snappoint_corner 4",
				new Vector3(1f, 1f, -1f)
			}
		};

		private static readonly LayerMask PieceLayer = LayerMask.NameToLayer("piece");

		private static readonly LayerMask NonSolidPieceLayer = LayerMask.NameToLayer("piece_nonsolid");

		internal static void AddSnapPoints(GameObject gameObject, IEnumerable<Vector3> points, string prefix = "Extra", int startNumber = 1)
		{
			AddSnapPoints(gameObject, CreateNamedSnapPoints(points, prefix, startNumber));
		}

		internal static void AddSnapPoints(GameObject gameObject, NamedSnapPoint[] namedSnapPoints)
		{
			foreach (NamedSnapPoint namedSnapPoint in namedSnapPoints)
			{
				AddSnapPointInternal(namedSnapPoint.LocalPosition, gameObject, namedSnapPoint.Name);
			}
		}

		internal static void AddSnapPoints(GameObject gameObject, IEnumerable<NamedSnapPoint> namedSnapPoints)
		{
			foreach (NamedSnapPoint namedSnapPoint in namedSnapPoints)
			{
				AddSnapPointInternal(namedSnapPoint.LocalPosition, gameObject, namedSnapPoint.Name);
			}
		}

		internal static void AddSnapPointToOrigin(GameObject gameObject)
		{
			AddSnapPointInternal(Vector3.zero, gameObject, "Origin");
		}

		internal static void AddSnapPointsToBoxColliderCorners(GameObject gameObject, BoxCollider boxCollider)
		{
			if (!gameObject || boxCollider == null)
			{
				return;
			}
			List<NamedSnapPoint> list = new List<NamedSnapPoint>();
			Vector3 b = boxCollider.size / 2f;
			foreach (KeyValuePair<string, Vector3> corner in Corners)
			{
				list.Add(new NamedSnapPoint(boxCollider.center + Vector3.Scale(corner.Value, b), corner.Key));
			}
			AddSnapPoints(gameObject, list);
		}

		internal static void AddSnapPointsToMeshCorners(GameObject gameObject, string meshName)
		{
			if (!gameObject.TryGetMesh(meshName, out var mesh))
			{
				return;
			}
			List<NamedSnapPoint> list = new List<NamedSnapPoint>();
			Bounds bounds = mesh.bounds;
			foreach (KeyValuePair<string, Vector3> corner in Corners)
			{
				list.Add(new NamedSnapPoint(bounds.center + Vector3.Scale(corner.Value, bounds.extents), corner.Key));
			}
			AddSnapPoints(gameObject, list);
		}

		internal static void FixPieceLayers(GameObject gameObject, bool solid = true)
		{
			Collider[] componentsInChildren = gameObject.GetComponentsInChildren<Collider>();
			foreach (Collider collider in componentsInChildren)
			{
				if (solid)
				{
					collider.gameObject.layer = PieceLayer;
				}
				else
				{
					collider.gameObject.layer = NonSolidPieceLayer;
				}
			}
		}

		private static void AddSnapPointInternal(Vector3 pos, GameObject prefab, string snapPointName)
		{
			GameObject gameObject = new GameObject(snapPointName);
			gameObject.transform.parent = prefab.transform;
			gameObject.transform.localPosition = pos;
			if (!prefab.TryGetComponent<SupplementalPoints>(out var custom))
				custom = prefab.AddComponent<SupplementalPoints>();
			custom.Points.Add(gameObject.transform);
			gameObject.SetActive(value: false);
		}

		private static NamedSnapPoint[] CreateNamedSnapPoints(Vector3[] positions, string prefix = "Extra", int startNumber = 1)
		{
			NamedSnapPoint[] array = new NamedSnapPoint[positions.Length];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = new NamedSnapPoint(positions[i], $"{prefix} {startNumber + i}");
			}
			return array;
		}

		private static NamedSnapPoint[] CreateNamedSnapPoints(IEnumerable<Vector3> positions, string prefix = "Extra", int startNumber = 1)
		{
			NamedSnapPoint[] array = new NamedSnapPoint[positions.Count()];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = new NamedSnapPoint(positions.ElementAt(i), $"{prefix} {startNumber + i}");
			}
			return array;
		}
	}
	internal static class SnapPointNames
	{
		public const string TOP = "$hud_snappoint_top";

		public const string BOTTOM = "$hud_snappoint_bottom";

		public const string CENTER = "$hud_snappoint_center";

		public const string CORNER = "$hud_snappoint_corner";

		public const string EDGE = "$hud_snappoint_edge";

		public const string MID = "$hud_snappoint_mid";

		public const string INNER = "$hud_snappoint_inner";

		public const string FRONT = "Front";

		public const string BACK = "Back";

		public const string LEFT = "Left";

		public const string RIGHT = "Right";

		public const string OUTER = "Outer";

		public const string SNAPPOINT = "Snappoint";

		public const string ORIGIN = "Origin";

		public const string EXTRA = "Extra";

		public const string TAG = "snappoint";

		public const string DEFAULT_NAME = "_snappoint";
	}
}
