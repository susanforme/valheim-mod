using System;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader.Roots;

internal static class IconRender
{
	internal static Texture2D RenderIcon(Action<GameObject> build, float yaw, float pitch, int size = 128)
	{
		if (IconSizing.NoGpu)
		{
			return null;
		}
		GameObject gameObject = null;
		GameObject gameObject2 = null;
		GameObject gameObject3 = null;
		GameObject gameObject4 = null;
		RenderTexture renderTexture = null;
		try
		{
			gameObject = new GameObject("RNR icon model");
			build(gameObject);
			Transform[] componentsInChildren = gameObject.GetComponentsInChildren<Transform>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].gameObject.layer = 30;
			}
			Renderer[] componentsInChildren2 = gameObject.GetComponentsInChildren<Renderer>();
			if (componentsInChildren2.Length == 0)
			{
				return null;
			}
			Bounds bounds = componentsInChildren2[0].bounds;
			Renderer[] array = componentsInChildren2;
			foreach (Renderer renderer in array)
			{
				bounds.Encapsulate(renderer.bounds);
			}
			gameObject2 = new GameObject("RNR icon camera");
			Camera camera = gameObject2.AddComponent<Camera>();
			camera.enabled = false;
			camera.clearFlags = CameraClearFlags.Color;
			camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
			camera.cullingMask = 1073741824;
			camera.orthographic = true;
			camera.orthographicSize = bounds.extents.magnitude * 1.02f;
			camera.transform.position = bounds.center + Quaternion.Euler(pitch, yaw, 0f) * Vector3.back * 8f;
			camera.transform.LookAt(bounds.center);
			camera.nearClipPlane = 0.1f;
			camera.farClipPlane = 30f;
			gameObject3 = new GameObject("RNR icon key");
			Light light = gameObject3.AddComponent<Light>();
			light.type = LightType.Directional;
			light.cullingMask = 1073741824;
			light.color = new Color(1f, 0.93f, 0.82f);
			light.intensity = 1.15f;
			gameObject3.transform.rotation = Quaternion.Euler(40f, yaw - 35f, 0f);
			gameObject4 = new GameObject("RNR icon fill");
			Light light2 = gameObject4.AddComponent<Light>();
			light2.type = LightType.Directional;
			light2.cullingMask = 1073741824;
			light2.color = new Color(0.65f, 0.72f, 0.85f);
			light2.intensity = 0.55f;
			gameObject4.transform.rotation = Quaternion.Euler(15f, yaw + 140f, 0f);
			renderTexture = (camera.targetTexture = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32));
			camera.Render();
			RenderTexture active = RenderTexture.active;
			RenderTexture.active = renderTexture;
			Texture2D texture2D = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
			{
				filterMode = FilterMode.Bilinear
			};
			texture2D.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
			texture2D.Apply();
			RenderTexture.active = active;
			return ((float)texture2D.GetPixels32().Count((Color32 p) => p.a > 40) > (float)(size * size) * 0.08f) ? texture2D : null;
		}
		catch (Exception ex)
		{
			RootsModule.Log("Icon render failed: " + ex.Message);
			return null;
		}
		finally
		{
			if (renderTexture != null)
			{
				RenderTexture.ReleaseTemporary(renderTexture);
			}
			GameObject[] array2 = new GameObject[4] { gameObject, gameObject2, gameObject3, gameObject4 };
			foreach (GameObject gameObject5 in array2)
			{
				if ((bool)gameObject5)
				{
					UnityEngine.Object.DestroyImmediate(gameObject5);
				}
			}
		}
	}
}
