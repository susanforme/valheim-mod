using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Weapons;

internal static class BjornIcons
{
	private const int Layer = 30;

	private const int Resolution = 256;

	private static bool done;

	internal static void Make()
	{
		if (done || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
		{
			return;
		}
		ObjectDB instance = ObjectDB.instance;
		ZNetScene instance2 = ZNetScene.instance;
		if (instance == null || instance2 == null)
		{
			return;
		}
		try
		{
			GameObject itemPrefab = instance.GetItemPrefab(BjornStaff.Variants[0].Id);
			Transform transform = ((itemPrefab != null) ? itemPrefab.transform.Find("attach/shaft") : null);
			GameObject itemPrefab2 = instance.GetItemPrefab("TrophyBjornUndead");
			Transform transform2 = ((itemPrefab2 != null) ? itemPrefab2.transform.Find("attach/default") : null);
			GameObject prefab = instance2.GetPrefab("GrapplingPoint");
			LineRenderer lineRenderer = ((prefab != null) ? prefab.GetComponent<LineRenderer>() : null);
			if (transform == null || transform2 == null || lineRenderer == null || lineRenderer.sharedMaterial == null)
			{
				return;
			}
			Mesh sharedMesh = transform.GetComponent<MeshFilter>().sharedMesh;
			Material sharedMaterial = transform.GetComponent<MeshRenderer>().sharedMaterial;
			Mesh sharedMesh2 = transform2.GetComponent<MeshFilter>().sharedMesh;
			Material sharedMaterial2 = transform2.GetComponent<MeshRenderer>().sharedMaterial;
			if (sharedMesh == null || sharedMesh2 == null)
			{
				return;
			}
			BjornStaff.Variant[] variants = BjornStaff.Variants;
			foreach (BjornStaff.Variant variant in variants)
			{
				GameObject itemPrefab3 = instance.GetItemPrefab(variant.Id);
				ItemDrop itemDrop = ((itemPrefab3 != null) ? itemPrefab3.GetComponent<ItemDrop>() : null);
				if (variant.Kind != "storm" && !(itemDrop == null))
				{
					Sprite sprite = Render(variant.Kind, sharedMesh, sharedMaterial, sharedMesh2, sharedMaterial2, lineRenderer.sharedMaterial);
					if (!(sprite == null))
					{
						itemDrop.m_itemData.m_shared.m_icons = new Sprite[1] { sprite };
					}
				}
			}
			done = true;
			Plugin.Log.LogInfo("Bjorn staffs: the inventory pictures are drawn.");
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Bjorn staff pictures: " + ex.Message);
		}
	}

	private static Color Glow(string kind)
	{
		if (kind == "wisp")
		{
			return new Color(0.45f, 1f, 0.25f);
		}
		if (kind == "storm")
		{
			return new Color(0.6f, 0.78f, 1f);
		}
		return new Color(1f, 0.5f, 0.15f);
	}

	private static Sprite Render(string kind, Mesh shaftMesh, Material shaftMat, Mesh skullMesh, Material skullMat, Material chainSource)
	{
		Vector3 vector = new Vector3(0f, -3000f, 0f);
		GameObject gameObject = new GameObject("TD icon rig");
		gameObject.transform.position = vector;
		GameObject gameObject2 = null;
		RenderTexture renderTexture = null;
		Texture2D texture2D = null;
		Material material = null;
		Material material2 = null;
		try
		{
			float num = shaftMesh.vertices.Max((Vector3 p) => p.z);
			GameObject gameObject3 = new GameObject("tilt");
			gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject3.transform.localRotation = Quaternion.Euler(0f, 0f, -38f);
			GameObject gameObject4 = new GameObject("model");
			gameObject4.transform.SetParent(gameObject3.transform, worldPositionStays: false);
			gameObject4.transform.localPosition = new Vector3(0f, (0f - (num - 0.3f)) * 0.5f, 0f);
			GameObject gameObject5 = new GameObject("shaft");
			gameObject5.transform.SetParent(gameObject4.transform, worldPositionStays: false);
			gameObject5.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
			gameObject5.AddComponent<MeshFilter>().sharedMesh = shaftMesh;
			gameObject5.AddComponent<MeshRenderer>().sharedMaterial = shaftMat;
			Vector3 vector2 = gameObject4.transform.TransformPoint(new Vector3(0f, num, 0f));
			float num2 = 0.23833333f;
			float num3 = 0.4f;
			material2 = new Material(chainSource)
			{
				name = "TD icon chain"
			};
			material2.mainTextureScale = new Vector2(8f, 1f);
			GameObject gameObject6 = new GameObject("chain");
			gameObject6.transform.SetParent(gameObject.transform, worldPositionStays: false);
			LineRenderer lineRenderer = gameObject6.AddComponent<LineRenderer>();
			lineRenderer.useWorldSpace = true;
			lineRenderer.positionCount = 2;
			lineRenderer.widthMultiplier = 0.06f;
			lineRenderer.textureMode = LineTextureMode.Tile;
			lineRenderer.sharedMaterial = material2;
			lineRenderer.SetPosition(0, vector2);
			lineRenderer.SetPosition(1, vector2 + Vector3.down * num2);
			GameObject gameObject7 = new GameObject("skull");
			gameObject7.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject7.AddComponent<MeshFilter>().sharedMesh = skullMesh;
			gameObject7.AddComponent<MeshRenderer>().sharedMaterial = skullMat;
			Bounds bounds = skullMesh.bounds;
			Vector3 vector3 = new Vector3(0f, bounds.max.y - 0.03f, bounds.center.z);
			gameObject7.transform.localScale = Vector3.one * num3;
			gameObject7.transform.position = vector2 + Vector3.down * num2 - vector3 * num3;
			Color color = Glow(kind);
			GameObject gameObject8 = GameObject.CreatePrimitive(PrimitiveType.Quad);
			UnityEngine.Object.Destroy(gameObject8.GetComponent<Collider>());
			gameObject8.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject8.transform.position = gameObject7.transform.position + new Vector3(0f, 0f, 0.25f);
			gameObject8.transform.localScale = Vector3.one * 0.95f;
			texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false);
			for (int num4 = 0; num4 < 64; num4++)
			{
				for (int num5 = 0; num5 < 64; num5++)
				{
					float num6 = Mathf.Clamp01(new Vector2((float)num5 - 31.5f, (float)num4 - 31.5f).magnitude / 32f);
					texture2D.SetPixel(num5, num4, new Color(color.r, color.g, color.b, Mathf.Pow(1f - num6, 2.2f) * 0.85f));
				}
			}
			texture2D.Apply();
			material = new Material(Shader.Find("Sprites/Default"))
			{
				mainTexture = texture2D
			};
			gameObject8.GetComponent<MeshRenderer>().sharedMaterial = material;
			GameObject gameObject9 = new GameObject("key light");
			gameObject9.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject9.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
			Light light = gameObject9.AddComponent<Light>();
			light.type = LightType.Directional;
			light.intensity = 1.3f;
			light.shadows = LightShadows.None;
			light.cullingMask = 1073741824;
			GameObject gameObject10 = new GameObject("tint light");
			gameObject10.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject10.transform.position = gameObject7.transform.position + new Vector3(0f, 0f, -0.6f);
			Light light2 = gameObject10.AddComponent<Light>();
			light2.type = LightType.Point;
			light2.range = 2f;
			light2.intensity = 3.5f;
			light2.color = color;
			light2.cullingMask = 1073741824;
			Transform[] componentsInChildren = gameObject.GetComponentsInChildren<Transform>(includeInactive: true);
			for (int num7 = 0; num7 < componentsInChildren.Length; num7++)
			{
				componentsInChildren[num7].gameObject.layer = 30;
			}
			gameObject2 = new GameObject("icon camera");
			Camera camera = gameObject2.AddComponent<Camera>();
			gameObject2.layer = 30;
			camera.transform.position = vector + new Vector3(0f, 0f, -4f);
			camera.transform.LookAt(vector);
			camera.orthographic = true;
			camera.orthographicSize = 1.1f;
			camera.nearClipPlane = 0.1f;
			camera.farClipPlane = 20f;
			camera.clearFlags = CameraClearFlags.Color;
			camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
			camera.cullingMask = 1073741824;
			camera.allowHDR = false;
			camera.allowMSAA = false;
			RenderTexture renderTexture2 = (camera.targetTexture = new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32));
			renderTexture = renderTexture2;
			camera.Render();
			RenderTexture active = RenderTexture.active;
			RenderTexture.active = renderTexture;
			Texture2D texture2D2 = new Texture2D(256, 256, TextureFormat.RGBA32, mipChain: false);
			texture2D2.ReadPixels(new Rect(0f, 0f, 256f, 256f), 0, 0);
			texture2D2.Apply();
			RenderTexture.active = active;
			texture2D2.name = "TD bjorn icon " + kind;
			return Sprite.Create(texture2D2, new Rect(0f, 0f, 256f, 256f), new Vector2(0.5f, 0.5f));
		}
		finally
		{
			UnityEngine.Object.Destroy(gameObject);
			if (gameObject2 != null)
			{
				UnityEngine.Object.Destroy(gameObject2);
			}
			if (renderTexture != null)
			{
				UnityEngine.Object.Destroy(renderTexture);
			}
			if (texture2D != null)
			{
				UnityEngine.Object.Destroy(texture2D);
			}
			if (material != null)
			{
				UnityEngine.Object.Destroy(material);
			}
			if (material2 != null)
			{
				UnityEngine.Object.Destroy(material2);
			}
		}
	}
}
