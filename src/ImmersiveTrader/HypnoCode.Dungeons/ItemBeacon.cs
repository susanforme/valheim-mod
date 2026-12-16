using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class ItemBeacon : MonoBehaviour
{
	private static Texture2D haloTex;

	private static Texture2D beamTex;

	public float Phase;

	public float Base = 1f;

	public Light Lamp;

	private readonly List<Material> materials = new List<Material>();

	private readonly List<Color> colors = new List<Color>();

	internal static void Add(GameObject root, Color color, float height, float range, float strength)
	{
		if (haloTex == null)
		{
			haloTex = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false)
			{
				wrapMode = TextureWrapMode.Clamp,
				name = "IT dung halo"
			};
			for (int i = 0; i < 64; i++)
			{
				for (int j = 0; j < 64; j++)
				{
					float num = Vector2.Distance(new Vector2(j, i), new Vector2(31.5f, 31.5f)) / 31.5f;
					haloTex.SetPixel(j, i, new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - num), 2f)));
				}
			}
			haloTex.Apply();
			beamTex = new Texture2D(16, 128, TextureFormat.RGBA32, mipChain: false)
			{
				wrapMode = TextureWrapMode.Clamp,
				name = "IT dung beam"
			};
			for (int k = 0; k < 128; k++)
			{
				for (int l = 0; l < 16; l++)
				{
					float num2 = Mathf.Abs((float)l / 15f * 2f - 1f);
					float num3 = (float)k / 127f;
					beamTex.SetPixel(l, k, new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - num2), 1.6f) * Mathf.Pow(1f - num3, 1.2f) * ((num3 < 0.04f) ? (num3 / 0.04f) : 1f)));
				}
			}
			beamTex.Apply();
		}
		Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
		if (!(shader == null))
		{
			ItemBeacon itemBeacon = root.AddComponent<ItemBeacon>();
			itemBeacon.Phase = Random.value * 6f;
			for (int m = 0; m < 2; m++)
			{
				itemBeacon.Quad(shader, beamTex, color, new Vector3(0f, height * 0.5f, 0f), new Vector3(0f, (float)m * 90f, 0f), new Vector3(1.1f, height, 1f), 0.55f * strength);
			}
			for (int n = 0; n < 3; n++)
			{
				itemBeacon.Quad(shader, haloTex, color, new Vector3(0f, 0.55f, 0f), new Vector3((n == 2) ? 90f : 0f, (n == 1) ? 90f : 0f, 0f), new Vector3(2.4f, 2.4f, 1f), 0.7f * strength);
			}
			GameObject gameObject = new GameObject("beacon light");
			gameObject.transform.SetParent(root.transform, worldPositionStays: false);
			gameObject.transform.localPosition = new Vector3(0f, 0.9f, 0f);
			Light light = gameObject.AddComponent<Light>();
			light.type = LightType.Point;
			light.color = color;
			light.range = range;
			light.intensity = 2.2f * strength;
			light.shadows = LightShadows.None;
			itemBeacon.Base = 2.2f * strength;
			itemBeacon.Lamp = light;
		}
	}

	private void Quad(Shader shader, Texture2D tex, Color color, Vector3 at, Vector3 euler, Vector3 scale, float alpha)
	{
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
		Object.DestroyImmediate(gameObject.GetComponent<Collider>());
		gameObject.name = "IT dung glow quad";
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		gameObject.transform.localPosition = at;
		gameObject.transform.localEulerAngles = euler;
		gameObject.transform.localScale = scale;
		Material sharedMaterial = new Material(shader)
		{
			mainTexture = tex,
			color = new Color(color.r, color.g, color.b, alpha)
		};
		gameObject.GetComponent<Renderer>().sharedMaterial = sharedMaterial;
	}

	private void Start()
	{
		Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			if (!(renderer.gameObject.name != "IT dung glow quad"))
			{
				Material material = renderer.material;
				materials.Add(material);
				colors.Add(material.color);
			}
		}
	}

	private void OnDestroy()
	{
		foreach (Material material in materials)
		{
			if (material != null)
			{
				Object.Destroy(material);
			}
		}
	}

	private void Update()
	{
		float num = 0.75f + 0.25f * Mathf.Sin(Time.time * 2f + Phase);
		for (int i = 0; i < materials.Count; i++)
		{
			if (!(materials[i] == null))
			{
				Color color = colors[i];
				materials[i].color = new Color(color.r, color.g, color.b, color.a * num);
			}
		}
		if (Lamp != null)
		{
			Lamp.intensity = Base * num;
		}
	}
}
