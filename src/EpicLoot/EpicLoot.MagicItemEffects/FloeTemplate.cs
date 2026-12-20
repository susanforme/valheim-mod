using UnityEngine;

namespace EpicLoot.MagicItemEffects;

internal static class FloeTemplate
{
	private static GameObject _template;

	private static bool _missingLogged;

	public static float HalfWidth { get; private set; } = 4f;

	public static float Top { get; private set; } = 0.35f;

	public static Vector3 Center { get; private set; }

	public static GameObject Get()
	{
		if (_template != null)
		{
			return _template;
		}
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("ice1") : null);
		if (gameObject == null)
		{
			if (!_missingLogged)
			{
				_missingLogged = true;
				EpicLoot.LogWarning("[Frostwalker] could not find the 'ice1' prefab; the ice will not be drawn.");
			}
			return null;
		}
		bool activeSelf = gameObject.activeSelf;
		gameObject.SetActive(value: false);
		GameObject gameObject2 = Object.Instantiate(gameObject);
		gameObject.SetActive(activeSelf);
		gameObject2.name = "EL_FrostwalkerFloeTemplate";
		Object.DontDestroyOnLoad(gameObject2);
		StripToVisual(gameObject2);
		Measure(gameObject2);
		_template = gameObject2;
		return _template;
	}

	private static void StripToVisual(GameObject template)
	{
		MonoBehaviour[] componentsInChildren = template.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
		for (int num = componentsInChildren.Length - 1; num >= 0; num--)
		{
			if (!(componentsInChildren[num] is ZNetView))
			{
				Object.DestroyImmediate(componentsInChildren[num]);
			}
		}
		ZNetView[] componentsInChildren2 = template.GetComponentsInChildren<ZNetView>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren2[i]);
		}
		Joint[] componentsInChildren3 = template.GetComponentsInChildren<Joint>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren3[i]);
		}
		Collider[] componentsInChildren4 = template.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren4.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren4[i]);
		}
		Rigidbody[] componentsInChildren5 = template.GetComponentsInChildren<Rigidbody>(includeInactive: true);
		for (int i = 0; i < componentsInChildren5.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren5[i]);
		}
	}

	private static void Measure(GameObject template)
	{
		Transform transform = template.transform;
		bool flag = false;
		Bounds bounds = default;
		MeshFilter[] componentsInChildren = template.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if (meshFilter.sharedMesh == null)
			{
				continue;
			}
			Bounds bounds2 = meshFilter.sharedMesh.bounds;
			Matrix4x4 matrix4x = transform.worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
			for (int j = 0; j < 8; j++)
			{
				Vector3 b = new Vector3(((j & 1) == 0) ? (-1f) : 1f, ((j & 2) == 0) ? (-1f) : 1f, ((j & 4) == 0) ? (-1f) : 1f);
				Vector3 vector = matrix4x.MultiplyPoint3x4(bounds2.center + Vector3.Scale(bounds2.extents, b));
				if (flag)
				{
					bounds.Encapsulate(vector);
					continue;
				}
				bounds = new Bounds(vector, Vector3.zero);
				flag = true;
			}
		}
		if (!flag)
		{
			EpicLoot.LogWarning("[Frostwalker] 'ice1' has no mesh to measure; using default floe dimensions.");
			return;
		}
		HalfWidth = Mathf.Max(0.1f, Mathf.Min(bounds.extents.x, bounds.extents.z));
		Top = bounds.max.y;
		Center = new Vector3(bounds.center.x, 0f, bounds.center.z);
	}
}
