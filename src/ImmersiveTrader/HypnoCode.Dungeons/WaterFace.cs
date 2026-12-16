using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class WaterFace : MonoBehaviour
{
	internal FloodVolume Flood;

	internal float Width = 2f;

	internal float Height = 3f;

	private Transform quad;

	private MeshRenderer face;

	internal static void Make(Transform parent, Vector3 position, Quaternion rotation, FloodVolume flood, float width, float height)
	{
		GameObject gameObject = new GameObject("WaterFace");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = position;
		gameObject.transform.localRotation = rotation;
		WaterFace waterFace = gameObject.AddComponent<WaterFace>();
		waterFace.Flood = flood;
		waterFace.Width = width;
		waterFace.Height = height;
	}

	private void Start()
	{
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
		Object.Destroy(gameObject.GetComponent<Collider>());
		gameObject.name = "WaterFace quad";
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		quad = gameObject.transform;
		face = gameObject.GetComponent<MeshRenderer>();
		face.enabled = false;
	}

	private void Update()
	{
		if (Flood == null || face == null)
		{
			return;
		}
		float num = Mathf.Min(Height, Flood.SurfaceY - transform.position.y);
		Material surfaceMaterial = Flood.SurfaceMaterial;
		bool flag = num > 0.05f && surfaceMaterial != null;
		if (face.enabled != flag)
		{
			face.enabled = flag;
		}
		if (flag)
		{
			if (face.sharedMaterial != surfaceMaterial)
			{
				face.sharedMaterial = surfaceMaterial;
			}
			quad.localPosition = new Vector3(0f, num / 2f, 0f);
			quad.localScale = new Vector3(Width, num, 1f);
		}
	}
}
