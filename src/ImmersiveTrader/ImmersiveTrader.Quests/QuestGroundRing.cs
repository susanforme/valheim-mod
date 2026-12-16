using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HypnoCode.Dungeons;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Quests;

internal sealed class QuestGroundRing : MonoBehaviour
{
	private enum With
	{
		Flake,
		Smoke,
		Ribbon,
		Tongue
	}

	private sealed class Layer
	{
		internal With Drawn;

		internal float Rate;

		internal float Size0;

		internal float Size1;

		internal float Life0;

		internal float Life1;

		internal float Up0;

		internal float Up1;

		internal float Along0;

		internal float Along1;

		internal float Lift0;

		internal float Lift1;

		internal float Noise;

		internal float NoiseUp;

		internal float Alpha = 1f;

		internal float Spin;

		internal bool Orbit;

		internal float Trail;

		internal float Width;

		internal float Tall0;

		internal float Tall1;
	}

	private sealed class Live
	{
		internal Layer Layer = Flying[0];

		internal ParticleSystem? System;

		internal ParticleSystem? OnSnow;

		internal float Carry;

		internal bool Tried;

		internal bool TriedOnSnow;
	}

	private sealed class Sheet
	{
		internal readonly Mesh Mesh;

		internal readonly GameObject Go;

		private readonly Vector3[] at = new Vector3[4400];

		private readonly Color[] tint = new Color[4400];

		private int used;

		private int last;

		internal Sheet(Transform parent, string name, Material material)
		{
			Vector2[] array = new Vector2[4400];
			int[] array2 = new int[6600];
			for (int i = 0; i < 1100; i++)
			{
				int num = i * 4;
				int num2 = i * 6;
				array[num] = new Vector2(0f, 0f);
				array[num + 1] = new Vector2(0f, 1f);
				array[num + 2] = new Vector2(1f, 1f);
				array[num + 3] = new Vector2(1f, 0f);
				array2[num2] = num;
				array2[num2 + 1] = num + 1;
				array2[num2 + 2] = num + 2;
				array2[num2 + 3] = num;
				array2[num2 + 4] = num + 2;
				array2[num2 + 5] = num + 3;
			}
			Go = new GameObject(name);
			Go.transform.SetParent(parent, worldPositionStays: false);
			Go.transform.position = Vector3.zero;
			Go.transform.rotation = Quaternion.identity;
			Mesh = new Mesh
			{
				name = "IT quest ring " + name
			};
			Mesh.MarkDynamic();
			Mesh.vertices = at;
			Mesh.uv = array;
			Mesh.colors = tint;
			Mesh.triangles = array2;
			Go.AddComponent<MeshFilter>().sharedMesh = Mesh;
			MeshRenderer meshRenderer = Go.AddComponent<MeshRenderer>();
			meshRenderer.sharedMaterial = material;
			meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			meshRenderer.receiveShadows = false;
		}

		internal void Begin()
		{
			used = 0;
		}

		internal void Add(Vector3 a, Vector3 b, Vector3 side0, Vector3 side1, float wide, Color colour)
		{
			if (used < 1100)
			{
				int num = used++ * 4;
				at[num] = a - side0 * wide;
				at[num + 1] = a + side0 * wide;
				at[num + 2] = b + side1 * wide;
				at[num + 3] = b - side1 * wide;
				tint[num] = (tint[num + 1] = (tint[num + 2] = (tint[num + 3] = colour)));
			}
		}

		internal void Stand(Vector3 a, Vector3 b, float high0, float high1, Color colour)
		{
			if (used < 1100)
			{
				int num = used++ * 4;
				at[num] = a;
				at[num + 1] = a + Vector3.up * high0;
				at[num + 2] = b + Vector3.up * high1;
				at[num + 3] = b;
				tint[num] = (tint[num + 1] = (tint[num + 2] = (tint[num + 3] = colour)));
			}
		}

		internal void End(Bounds bounds)
		{
			for (int i = used * 4; i < last * 4; i++)
			{
				at[i] = Vector3.zero;
			}
			last = used;
			Mesh.vertices = at;
			Mesh.colors = tint;
			Mesh.bounds = bounds;
		}
	}

	internal const float Tall = 0.5f;

	internal const float PreviewRadius = 5f;

	private const float Seen = 150f;

	private const float Reach = 80f;

	private const float LineSway = 0.22f;

	private const float LineHalf = 0.07f;

	private const float LineLap = 5f;

	private const float SheenLap = 8f;

	private const int Room = 1100;

	private const int PhotoSize = 256;

	private const float PhotoEvery = 10f;

	internal static ConfigEntry<bool>? OnGround;

	internal static ConfigEntry<bool>? Effects;

	private static readonly Color Meadows = new Color(0.36f, 0.92f, 0.3f);

	private static readonly Color Forest = new Color(0.16f, 0.74f, 0.38f);

	private static readonly Color Swamp = new Color(0.62f, 0.7f, 0.2f);

	private static readonly Color Mountain = new Color(224f / 255f, 154f / 255f, 58f / 255f);

	private static readonly Color Plains = new Color(1f, 0.8f, 0.22f);

	private static readonly Color Mist = new Color(0.7f, 0.4f, 1f);

	private static readonly Color Ash = new Color(1f, 0.32f, 0.18f);

	private static readonly Color North = new Color(0.35f, 0.65f, 1f);

	private static readonly Color Sand = new Color(1f, 0.86f, 0.42f);

	private static readonly Color Water = new Color(0.35f, 0.85f, 1f);

	private static readonly Color Amber = new Color(224f / 255f, 154f / 255f, 58f / 255f);

	private const float NightShare = 0.65f;

	private const float WallLow = 0.25f;

	private const float WallWave = 1.75f;

	private const float WallPace = 0.5f;

	private const float WallAlpha = 0.6f;

	private static readonly Layer[] Flying = new Layer[4]
	{
		new Layer
		{
			Drawn = With.Ribbon,
			Rate = 0.3f,
			Life0 = 3f,
			Life1 = 4.5f,
			Along0 = 0.4f,
			Along1 = 1f,
			Lift0 = 0.08f,
			Lift1 = 0.4f,
			Noise = 0.08f,
			NoiseUp = 0.22f,
			Alpha = 0.7f,
			Orbit = true,
			Trail = 0.4f,
			Width = 0.07f
		},
		new Layer
		{
			Drawn = With.Flake,
			Rate = 1.8f,
			Size0 = 0.035f,
			Size1 = 0.06f,
			Life0 = 1.6f,
			Life1 = 2.6f,
			Up0 = 0.06f,
			Up1 = 0.14f,
			Along1 = 0.3f,
			Lift0 = 0.03f,
			Lift1 = 0.15f,
			Noise = 0.15f,
			NoiseUp = 0.04f,
			Alpha = 0.9f
		},
		new Layer
		{
			Drawn = With.Smoke,
			Rate = 0.385f,
			Size0 = 0.28f,
			Size1 = 0.42f,
			Life0 = 3f,
			Life1 = 4.5f,
			Along0 = 0.5f,
			Along1 = 1.2f,
			Lift0 = 0.12f,
			Lift1 = 0.32f,
			Noise = 0.1f,
			NoiseUp = 0.2f,
			Alpha = 0.4f,
			Spin = 20f,
			Orbit = true
		},
		new Layer
		{
			Drawn = With.Tongue,
			Rate = 1.6f,
			Size0 = 0.1f,
			Size1 = 0.18f,
			Tall0 = 0.2f,
			Tall1 = 0.5f,
			Life0 = 0.9f,
			Life1 = 1.8f,
			Noise = 0.1f,
			Alpha = 0.8f
		}
	};

	private Vector3 centre;

	private float radius = -1f;

	private int n;

	private float[] ground = new float[0];

	private float[] top = new float[0];

	private float[] surface = new float[0];

	private Color[] raw = new Color[0];

	private Color[] seen = new Color[0];

	private Color[] tint = new Color[0];

	private bool[] snow = new bool[0];

	private bool snowTold;

	private float light = 1f;

	private bool photographed;

	private float nextPhoto;

	private Live[] wall = new Live[0];

	private GameObject? wallRoot;

	private Sheet? lines;

	private Sheet? sheen;

	private Sheet? curtain;

	private bool built;

	private Mesh? lineMesh;

	private MeshRenderer? line;

	private Vector3[] lineVerts = new Vector3[0];

	private Color[] lineCols = new Color[0];

	private int refresh;

	private uint seed = 2463534242u;

	private float now;

	private static QuestGroundRing? focus;

	private static readonly List<QuestGroundRing> rings = new List<QuestGroundRing>();

	private static Texture2D? stripe;

	private static Texture2D? shot;

	private static Material? plainMaterial;

	private static Material? linesMaterial;

	private static Material? sheenMaterial;

	private static Material? curtainMaterial;

	private static bool sheenLooked;

	private static bool photoBroken;

	private static Camera? eye;

	private static RenderTexture? film;

	private static readonly Dictionary<With, Material?> stuff = new Dictionary<With, Material>();

	private static int smokeX = 1;

	private static int smokeY = 1;

	private const float TopReach = 60f;

	private static readonly RaycastHit[] struck = new RaycastHit[32];

	private static readonly Dictionary<int, bool> lies = new Dictionary<int, bool>();

	private static int solids;

	private static Color32[] pixels = new Color32[0];

	private static bool readBackBroken;

	private static readonly Dictionary<With, Material?> covering = new Dictionary<With, Material>();

	private static Texture2D? dot;

	private static Texture2D? tongue;

	private static Texture2D? wallShape;

	private static float Sea
	{
		get
		{
			if (!ZoneSystem.instance)
			{
				return 30f;
			}
			return ZoneSystem.instance.m_waterLevel;
		}
	}

	internal static void Bind(ConfigFile cfg)
	{
		OnGround = cfg.Bind("Visual", "QuestCircleOnGround", defaultValue: true, new ConfigDescription("The search circle of the quest you follow, shown on the ground (with its effects). Only to look at, only on your own screen. Off: no circle on the ground; the circle on the map and the compass stay.", null, ConfigLayout.Attr(48)));
		Effects = cfg.Bind("Visual", "QuestCircleEffect", defaultValue: true, new ConfigDescription("The effects of the search circle on the ground. Off: a plain thin line lies there instead (lighter for a slow computer).", null, ConfigLayout.Attr(47)));
	}

	private static float SceneLight()
	{
		Color ambientLight = RenderSettings.ambientLight;
		Light light = ((EnvMan.instance != null) ? EnvMan.instance.m_dirLight : null);
		if (light != null && light.enabled)
		{
			ambientLight += light.color * (light.intensity * Mathf.Max(0f, Vector3.Dot(Vector3.up, -light.transform.forward)));
		}
		return Mathf.Clamp01((ambientLight.r + ambientLight.g + ambientLight.b) / 3f);
	}

	private static Color Lit(Color colour, float light)
	{
		float num = Mathf.Lerp(0.65f, 1f, light);
		return new Color(colour.r * num, colour.g * num, colour.b * num, colour.a);
	}

	internal static void Focus(Vector3? at, float r)
	{
		if (!at.HasValue || r <= 0f || (OnGround != null && !OnGround.Value))
		{
			if ((bool)focus)
			{
				focus.gameObject.SetActive(value: false);
			}
			return;
		}
		if (!focus)
		{
			focus = new GameObject("IT quest ground ring").AddComponent<QuestGroundRing>();
		}
		focus.gameObject.SetActive(value: true);
		focus.Set(at.Value, r);
	}

	internal static QuestGroundRing Make(Transform parent, Vector3 at, float r)
	{
		GameObject gameObject = new GameObject("IT quest ground ring");
		gameObject.transform.SetParent(parent, worldPositionStays: true);
		QuestGroundRing questGroundRing = gameObject.AddComponent<QuestGroundRing>();
		questGroundRing.Set(at, r);
		return questGroundRing;
	}

	private void OnEnable()
	{
		if (!rings.Contains(this))
		{
			rings.Add(this);
		}
	}

	private void OnDisable()
	{
		rings.Remove(this);
	}

	internal static float GroundAt(float x, float z)
	{
		if ((bool)ZoneSystem.instance && ZoneSystem.instance.GetGroundHeight(new Vector3(x, 0f, z), out var height))
		{
			return height;
		}
		if (WorldGenerator.instance == null)
		{
			return Sea;
		}
		return WorldGenerator.instance.GetHeight(x, z);
	}

	internal static float Surface(float x, float z)
	{
		float num = GroundAt(x, z);
		if (!(num < Sea + 1f))
		{
			return num;
		}
		return Mathf.Max(num, Waves(x, z));
	}

	internal static float OnTop(float x, float z)
	{
		return Top(x, z, GroundAt(x, z));
	}

	internal static float OnSnow(float x, float z)
	{
		float num = GroundAt(x, z);
		float num2 = Top(x, z, num);
		if (!(num2 <= num + 0.001f))
		{
			return num2;
		}
		return num + QuestSnow.Over(x, z);
	}

	private static float Top(float x, float z, float g)
	{
		if (solids == 0)
		{
			solids = LayerMask.GetMask("static_solid", "Default", "Default_small", "piece");
		}
		int num = Physics.RaycastNonAlloc(new Vector3(x, g + 60f, z), Vector3.down, struck, 61f, solids, QueryTriggerInteraction.Ignore);
		float num2 = g;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = struck[i];
			if (!(raycastHit.point.y <= num2) && !(raycastHit.collider == null) && Lies(raycastHit.collider))
			{
				num2 = raycastHit.point.y;
			}
		}
		return num2;
	}

	private static bool Lies(Collider c)
	{
		int instanceID = c.GetInstanceID();
		if (lies.TryGetValue(instanceID, out var value))
		{
			return value;
		}
		if (lies.Count > 4000)
		{
			lies.Clear();
		}
		Transform root = c.transform.root;
		bool flag = c.GetComponentInParent<TreeBase>() != null || c.GetComponentInParent<TreeLog>() != null || c.GetComponentInParent<Character>() != null || c.GetComponentInParent<ItemDrop>() != null || c.GetComponentInParent<Pickable>() != null || c.GetComponentInParent<Plant>() != null || c.GetComponentInParent<Ship>() != null || c.GetComponentInParent<Vagon>() != null || c.GetComponentInParent<QuestScenery>() != null || c.GetComponentInParent<QuestGroundRing>() != null || (root != null && root.name.IndexOf("tree", StringComparison.OrdinalIgnoreCase) >= 0);
		return lies[instanceID] = !flag;
	}

	private static float Waves(float x, float z)
	{
		float liquidLevel = Floating.GetLiquidLevel(new Vector3(x, Sea - 1f, z));
		if (!(liquidLevel > -1000f))
		{
			return Sea;
		}
		return liquidLevel;
	}

	private static Color Kind(float x, float z, float g)
	{
		float sea = Sea;
		if (g < sea - 0.05f)
		{
			return Water;
		}
		Heightmap.Biome biome = ((WorldGenerator.instance == null) ? Heightmap.Biome.Meadows : WorldGenerator.instance.GetBiome(x, z));
		bool flag = false;
		Color color;
		switch (biome)
		{
		case Heightmap.Biome.Meadows:
			color = Meadows;
			flag = true;
			break;
		case Heightmap.Biome.BlackForest:
			color = Forest;
			flag = true;
			break;
		case Heightmap.Biome.Plains:
			color = Plains;
			flag = true;
			break;
		case Heightmap.Biome.Swamp:
			color = Swamp;
			break;
		case Heightmap.Biome.Mountain:
			color = Mountain;
			break;
		case Heightmap.Biome.Mistlands:
			color = Mist;
			break;
		case Heightmap.Biome.AshLands:
			color = Ash;
			break;
		case Heightmap.Biome.DeepNorth:
			color = North;
			break;
		case Heightmap.Biome.Ocean:
			return Sand;
		default:
			color = Meadows;
			break;
		}
		if (!flag)
		{
			return color;
		}
		return Color.Lerp(color, Sand, Mathf.InverseLerp(sea + 2f, sea + 0.5f, g));
	}

	internal void Set(Vector3 at, float r)
	{
		at.y = 0f;
		if (!Mathf.Approximately(r, radius) || n <= 0 || !((at - centre).sqrMagnitude < 0.25f))
		{
			centre = at;
			radius = r;
			float f = MathF.PI * 2f * r;
			n = Mathf.Clamp(Mathf.RoundToInt(f), 24, 600);
			ground = new float[n];
			top = new float[n];
			surface = new float[n];
			raw = new Color[n];
			seen = new Color[n];
			tint = new Color[n];
			snow = new bool[n];
			for (int i = 0; i < n; i++)
			{
				Sample(i);
				surface[i] = top[i];
			}
			snowTold = false;
			photographed = false;
			nextPhoto = Time.time + 0.5f;
			Blend();
			refresh = 0;
			if (wallRoot != null)
			{
				UnityEngine.Object.Destroy(wallRoot);
			}
			wallRoot = null;
			wall = new Live[Flying.Length];
			for (int j = 0; j < Flying.Length; j++)
			{
				wall[j] = new Live
				{
					Layer = Flying[j]
				};
			}
			BuildLine();
		}
	}

	private Vector2 On(float angle)
	{
		return new Vector2(centre.x + Mathf.Sin(angle) * radius, centre.z + Mathf.Cos(angle) * radius);
	}

	private void Sample(int i)
	{
		Vector2 vector = On((float)i * 2f * MathF.PI / (float)n);
		ground[i] = GroundAt(vector.x, vector.y);
		top[i] = Top(vector.x, vector.y, ground[i]);
		float num = QuestSnow.Over(vector.x, vector.y);
		if (top[i] <= ground[i] + 0.001f)
		{
			top[i] += num;
		}
		raw[i] = Kind(vector.x, vector.y, ground[i]);
		snow[i] = ground[i] >= Sea - 0.05f && (num > 0f || (WorldGenerator.instance != null && WorldGenerator.instance.GetBiome(vector.x, vector.y) == Heightmap.Biome.Mountain));
	}

	private void TellSnow()
	{
		if (snowTold)
		{
			return;
		}
		snowTold = true;
		int num = 0;
		for (int i = 0; i < n; i++)
		{
			if (snow[i])
			{
				num++;
			}
		}
		ImmersiveTrader.Plugin.Log.Check("Quest ring at (" + centre.x.ToString("F0") + ", " + centre.z.ToString("F0") + "), radius " + radius.ToString("F0") + " m: " + num + " of " + n + " points lie on snow (muted amber there with a waving wall of light, drawn so that they cover, a flake is a round dot); the light of the scene is " + SceneLight().ToString("F2") + " of 1 now.");
	}

	private void Blend()
	{
		int num = Mathf.Clamp(Mathf.RoundToInt(3f * (float)n / (MathF.PI * 2f * radius)), 1, 6);
		float sea = Sea;
		for (int i = 0; i < n; i++)
		{
			Color clear = Color.clear;
			for (int j = -num; j <= num; j++)
			{
				int num2 = ((i + j) % n + n) % n;
				clear += ((photographed && !snow[num2] && ground[num2] >= sea - 0.05f && seen[num2].a > 0f) ? seen[num2] : raw[num2]);
			}
			tint[i] = clear / (num * 2 + 1);
			tint[i].a = 1f;
		}
	}

	private float SurfaceOn(float angle, out Color colour)
	{
		float num = Mathf.Repeat(angle / (MathF.PI * 2f), 1f) * (float)n;
		int num2 = (int)num % n;
		int num3 = (num2 + 1) % n;
		float t = num - Mathf.Floor(num);
		colour = Color.Lerp(tint[num2], tint[num3], t);
		return Mathf.Lerp(surface[num2], surface[num3], t);
	}

	private bool SnowOn(float angle)
	{
		if (n > 0)
		{
			return snow[(int)(Mathf.Repeat(angle / (MathF.PI * 2f), 1f) * (float)n) % n];
		}
		return false;
	}

	private Vector3 Spot(float angle, out Color colour, float out_ = 0f)
	{
		float y = SurfaceOn(angle, out colour);
		return new Vector3(centre.x + Mathf.Sin(angle) * (radius + out_), y, centre.z + Mathf.Cos(angle) * (radius + out_));
	}

	private float Chance()
	{
		seed ^= seed << 13;
		seed ^= seed >> 17;
		seed ^= seed << 5;
		return (float)(seed & 0xFFFFFF) / 16777216f;
	}

	private float Between(float a, float b)
	{
		return a + (b - a) * Chance();
	}

	private float Laps(float length)
	{
		return Mathf.Max(1, Mathf.RoundToInt(MathF.PI * 2f * radius / length));
	}

	private void Photograph()
	{
		if (photoBroken)
		{
			return;
		}
		List<Renderer> list = new List<Renderer>();
		Light light = null;
		float intensity = 0f;
		bool fog = RenderSettings.fog;
		AmbientMode ambientMode = RenderSettings.ambientMode;
		Color ambientLight = RenderSettings.ambientLight;
		float ambientIntensity = RenderSettings.ambientIntensity;
		try
		{
			if (eye == null)
			{
				eye = new GameObject("IT quest ring eye")
				{
					hideFlags = HideFlags.HideAndDontSave
				}.AddComponent<Camera>();
				eye.enabled = false;
				eye.orthographic = true;
				eye.clearFlags = CameraClearFlags.Color;
				eye.backgroundColor = new Color(0f, 0f, 0f, 0f);
				eye.allowHDR = false;
				eye.allowMSAA = false;
				eye.useOcclusionCulling = false;
				eye.renderingPath = RenderingPath.Forward;
				eye.cullingMask = LayerMask.GetMask("terrain", "piece", "piece_nonsolid", "static_solid", "Default", "Default_small");
				film = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32)
				{
					name = "IT quest ring film"
				};
				shot = new Texture2D(256, 256, TextureFormat.RGBA32, mipChain: false);
				eye.targetTexture = film;
			}
			float num = float.MaxValue;
			float num2 = float.MinValue;
			for (int i = 0; i < n; i++)
			{
				num = Mathf.Min(num, ground[i]);
				num2 = Mathf.Max(num2, top[i]);
			}
			float reach = radius + 2f;
			eye.transform.SetPositionAndRotation(new Vector3(centre.x, num2 + 6f, centre.z), Quaternion.Euler(90f, 0f, 0f));
			eye.orthographicSize = reach;
			eye.aspect = 1f;
			eye.nearClipPlane = 0.3f;
			eye.farClipPlane = num2 - num + 40f;
			foreach (QuestGroundRing ring in rings)
			{
				Renderer[] componentsInChildren = ring.GetComponentsInChildren<Renderer>(includeInactive: false);
				foreach (Renderer renderer in componentsInChildren)
				{
					if (renderer.enabled)
					{
						renderer.enabled = false;
						list.Add(renderer);
					}
				}
			}
			light = ((EnvMan.instance != null) ? EnvMan.instance.m_dirLight : null);
			if (light != null)
			{
				intensity = light.intensity;
				light.intensity = 0f;
			}
			RenderSettings.fog = false;
			RenderSettings.ambientMode = AmbientMode.Flat;
			RenderSettings.ambientLight = Color.white;
			RenderSettings.ambientIntensity = 1f;
			eye.Render();
			if (!readBackBroken && SystemInfo.supportsAsyncGPUReadback)
			{
				int points = n;
				Vector3 middle = centre;
				float across = radius;
				AsyncGPUReadback.Request(film, 0, TextureFormat.RGBA32, (AsyncGPUReadbackRequest answer) =>
				{
					if (!(this == null) && points == n && !(middle != centre) && Mathf.Approximately(across, radius))
					{
						if (answer.hasError)
						{
							readBackBroken = true;
							nextPhoto = Time.time + 0.5f;
						}
						else
						{
							NativeArray<Color32> data = answer.GetData<Color32>();
							if (pixels.Length != data.Length)
							{
								pixels = new Color32[data.Length];
							}
							data.CopyTo(pixels);
							Colours(reach);
							Blend();
						}
					}
				});
			}
			else
			{
				RenderTexture active = RenderTexture.active;
				RenderTexture.active = film;
				shot.ReadPixels(new Rect(0f, 0f, 256f, 256f), 0, 0, recalculateMipMaps: false);
				RenderTexture.active = active;
				pixels = shot.GetPixels32();
				Colours(reach);
			}
		}
		catch (Exception ex)
		{
			photoBroken = true;
			Plugin.Instance.LoggerGarden("Quest ring: the ground under the circle could not be photographed (" + ex.Message + "); the colours go by the kind of ground from now on.");
		}
		finally
		{
			RenderSettings.fog = fog;
			RenderSettings.ambientMode = ambientMode;
			RenderSettings.ambientLight = ambientLight;
			RenderSettings.ambientIntensity = ambientIntensity;
			if (light != null)
			{
				light.intensity = intensity;
			}
			foreach (Renderer item in list)
			{
				if ((bool)item)
				{
					item.enabled = true;
				}
			}
		}
	}

	private void Colours(float reach)
	{
		int num = 0;
		for (int i = 0; i < n; i++)
		{
			Vector2 vector = On((float)i * 2f * MathF.PI / (float)n);
			int num2 = Mathf.RoundToInt(((vector.x - centre.x) / (2f * reach) + 0.5f) * 255f);
			int num3 = Mathf.RoundToInt(((vector.y - centre.z) / (2f * reach) + 0.5f) * 255f);
			float num4 = 0f;
			float num5 = 0f;
			float num6 = 0f;
			int num7 = 0;
			for (int j = -1; j <= 1; j++)
			{
				for (int k = -1; k <= 1; k++)
				{
					int num8 = num2 + k;
					int num9 = num3 + j;
					if (num8 >= 0 && num9 >= 0 && num8 < 256 && num9 < 256)
					{
						Color32 color = pixels[num9 * 256 + num8];
						if (color.r + color.g + color.b >= 6)
						{
							num4 += (float)(int)color.r;
							num5 += (float)(int)color.g;
							num6 += (float)(int)color.b;
							num7++;
						}
					}
				}
			}
			if (num7 == 0)
			{
				seen[i] = Color.clear;
				continue;
			}
			Color.RGBToHSV(new Color(num4 / (float)num7 / 255f, num5 / (float)num7 / 255f, num6 / (float)num7 / 255f), out var H, out var S, out var _);
			seen[i] = Color.HSVToRGB(H, Mathf.Clamp(S * 1.35f, 0f, 0.8f), 0.95f);
			seen[i].a = 1f;
			num++;
		}
		if (!photographed)
		{
			Plugin.Instance.LoggerGarden("Quest ring: the colours of the ground under the circle were read from above (" + num + " of " + n + " points).");
		}
		photographed = num > 0;
	}

	private static Material? Tame(Material? source, string name, float bright, Texture? picture = null)
	{
		if (source == null)
		{
			return null;
		}
		Material material = new Material(source)
		{
			name = "ImmersiveTrader ring " + name
		};
		if (material.HasProperty("_Color"))
		{
			material.SetColor("_Color", new Color(bright, bright, bright, material.GetColor("_Color").a));
		}
		if (material.HasProperty("_EmissionColor"))
		{
			material.SetColor("_EmissionColor", Color.black);
		}
		if (picture != null)
		{
			string[] array = new string[2] { "_MainTex", "_BaseMap" };
			foreach (string text in array)
			{
				if (material.HasProperty(text))
				{
					material.SetTexture(text, picture);
				}
			}
			array = new string[2] { "_MainTex_ST", "_BaseMap_ST" };
			foreach (string text2 in array)
			{
				if (material.HasProperty(text2))
				{
					material.SetVector(text2, new Vector4(1f, 1f, 0f, 0f));
				}
			}
		}
		return material;
	}

	private static Material? Stuff(With what, bool covers)
	{
		if (!covers || what == With.Smoke)
		{
			return Stuff(what);
		}
		if (covering.TryGetValue(what, out Material value))
		{
			object obj = value;
			if (obj == null)
			{
				if (what != With.Flake)
				{
					return Stuff(what);
				}
				obj = null;
			}
			return (Material?)obj;
		}
		Material material = null;
		try
		{
			switch (what)
			{
			case With.Flake:
				material = Tame(Fx.Borrow("vfx_Potion_health_medium", "gnista"), "flake ash", 1f, Dot());
				break;
			case With.Ribbon:
				material = Tame(WeaponKit.Trail(), "ribbon ash", 1f, Stripe());
				break;
			case With.Tongue:
				material = Tame(Fx.Borrow("vfx_Potion_health_medium", "gnista"), "tongue ash", 1f, TongueShape());
				break;
			}
			if (material != null)
			{
				material.SetFloat("_SrcBlend", 5f);
				material.SetFloat("_DstBlend", 10f);
				material.EnableKeyword("_ALPHABLEND_ON");
				material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
				material.DisableKeyword("_ALPHAMODULATE_ON");
				material.DisableKeyword("_EMISSION");
			}
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest ring: the covering material for " + what.ToString() + " could not be made (" + ex.Message + ").");
		}
		covering[what] = material;
		object obj2 = material;
		if (obj2 == null)
		{
			if (what != With.Flake)
			{
				return Stuff(what);
			}
			obj2 = null;
		}
		return (Material?)obj2;
	}

	private static Texture2D Dot()
	{
		if (dot != null)
		{
			return dot;
		}
		dot = new Texture2D(32, 32, TextureFormat.RGBA32, mipChain: true)
		{
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Trilinear,
			name = "ImmersiveTrader ring dot"
		};
		Color32[] array = new Color32[1024];
		for (int i = 0; i < 32; i++)
		{
			for (int j = 0; j < 32; j++)
			{
				float num = Vector2.Distance(new Vector2((float)j + 0.5f, (float)i + 0.5f), new Vector2(16f, 16f)) / 16f;
				array[i * 32 + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)Mathf.RoundToInt(Mathf.Pow(Mathf.Clamp01(1f - num), 1.4f) * 255f));
			}
		}
		dot.SetPixels32(array);
		dot.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		return dot;
	}

	private static Material? Stuff(With what)
	{
		if (stuff.TryGetValue(what, out Material value))
		{
			return value;
		}
		Material material = null;
		try
		{
			switch (what)
			{
			case With.Flake:
				material = Tame(Fx.Borrow("vfx_Potion_health_medium", "gnista"), "flake", 1.2f);
				break;
			case With.Ribbon:
				material = Tame(WeaponKit.Trail(), "ribbon", 1f);
				break;
			case With.Tongue:
				material = Tame(Fx.Borrow("vfx_Potion_health_medium", "gnista"), "tongue", 1.2f, TongueShape());
				break;
			case With.Smoke:
			{
				ParticleSystem particleSystem = Fx.CloneSystem("vfx_Poison", "poison", "smoke_world");
				if (particleSystem != null)
				{
					ParticleSystem.TextureSheetAnimationModule textureSheetAnimation = particleSystem.textureSheetAnimation;
					smokeX = ((!textureSheetAnimation.enabled) ? 1 : textureSheetAnimation.numTilesX);
					smokeY = ((!textureSheetAnimation.enabled) ? 1 : textureSheetAnimation.numTilesY);
					ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
					material = Tame((component != null) ? component.sharedMaterial : null, "smoke", 1f);
					UnityEngine.Object.Destroy(particleSystem.gameObject);
				}
				break;
			}
			}
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest ring: the game's material for " + what.ToString() + " could not be taken (" + ex.Message + ").");
		}
		if (material == null)
		{
			Plugin.Instance.LoggerGarden("Quest ring: the game's material for " + what.ToString() + " was not found; that part of the circle's effect is left out.");
		}
		stuff[what] = material;
		return material;
	}

	private static Texture2D TongueShape()
	{
		if (tongue != null)
		{
			return tongue;
		}
		tongue = new Texture2D(16, 64, TextureFormat.RGBA32, mipChain: true)
		{
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Trilinear,
			name = "ImmersiveTrader ring tongue"
		};
		Color32[] array = new Color32[1024];
		for (int i = 0; i < 64; i++)
		{
			float num = ((float)i + 0.5f) / 64f;
			float num2 = Mathf.Pow(1f - num, 1.2f) * ((num < 0.06f) ? (num / 0.06f) : 1f);
			for (int j = 0; j < 16; j++)
			{
				float num3 = Mathf.Abs(((float)j + 0.5f) / 16f * 2f - 1f);
				array[i * 16 + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)Mathf.RoundToInt(Mathf.Pow(Mathf.Clamp01(1f - num3), 1.6f) * num2 * 255f));
			}
		}
		tongue.SetPixels32(array);
		tongue.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		return tongue;
	}

	private ParticleSystem? Ready(Live live, bool covers)
	{
		Layer layer = live.Layer;
		if (layer.Drawn == With.Smoke)
		{
			covers = false;
		}
		ParticleSystem particleSystem = (covers ? live.OnSnow : live.System);
		if (particleSystem != null)
		{
			return particleSystem;
		}
		if ((covers ? live.TriedOnSnow : live.Tried) || ZNetScene.instance == null)
		{
			return null;
		}
		if (covers)
		{
			live.TriedOnSnow = true;
		}
		else
		{
			live.Tried = true;
		}
		Material material = Stuff(layer.Drawn, covers);
		if (material == null)
		{
			return null;
		}
		if (wallRoot == null)
		{
			wallRoot = new GameObject("flying");
			wallRoot.transform.SetParent(transform, worldPositionStays: false);
			wallRoot.transform.SetPositionAndRotation(new Vector3(centre.x, 0f, centre.z), Quaternion.identity);
		}
		GameObject gameObject = new GameObject(layer.Drawn.ToString() + (covers ? " on snow" : ""));
		gameObject.transform.SetParent(wallRoot.transform, worldPositionStays: false);
		ParticleSystem particleSystem2 = gameObject.AddComponent<ParticleSystem>();
		particleSystem2.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = particleSystem2.main;
		main.loop = true;
		main.duration = 5f;
		main.playOnAwake = false;
		main.prewarm = false;
		main.gravityModifier = 0f;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.scalingMode = ParticleSystemScalingMode.Local;
		main.startSpeed = 0f;
		main.startLifetime = layer.Life1;
		main.startSize = Mathf.Max(layer.Size1, 0.01f);
		main.startColor = Color.white;
		main.startRotation = ((layer.Drawn == With.Ribbon || layer.Tall1 > 0f) ? new ParticleSystem.MinMaxCurve(0f) : new ParticleSystem.MinMaxCurve(0f, MathF.PI * 2f));
		if (layer.Tall1 > 0f)
		{
			main.startSize3D = true;
		}
		main.maxParticles = 1500;
		ParticleSystem.EmissionModule emission = particleSystem2.emission;
		emission.enabled = false;
		ParticleSystem.ShapeModule shape = particleSystem2.shape;
		shape.enabled = false;
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(Color.white, 0f),
			new GradientColorKey(Color.white, 1f)
		}, new GradientAlphaKey[4]
		{
			new GradientAlphaKey(0f, 0f),
			new GradientAlphaKey(1f, 0.2f),
			new GradientAlphaKey(1f, 0.6f),
			new GradientAlphaKey(0f, 1f)
		});
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem2.colorOverLifetime;
		colorOverLifetime.enabled = true;
		colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
		ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particleSystem2.sizeOverLifetime;
		sizeOverLifetime.enabled = layer.Tall1 <= 0f;
		sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.25f, 1f), new Keyframe(1f, 1f)));
		if (layer.Spin > 0f)
		{
			ParticleSystem.RotationOverLifetimeModule rotationOverLifetime = particleSystem2.rotationOverLifetime;
			rotationOverLifetime.enabled = true;
			rotationOverLifetime.z = new ParticleSystem.MinMaxCurve((0f - layer.Spin) * (MathF.PI / 180f), layer.Spin * (MathF.PI / 180f));
		}
		if (layer.Noise > 0f || layer.NoiseUp > 0f)
		{
			ParticleSystem.NoiseModule noise = particleSystem2.noise;
			noise.enabled = true;
			noise.separateAxes = true;
			noise.strengthX = layer.Noise;
			noise.strengthZ = layer.Noise;
			noise.strengthY = layer.NoiseUp;
			noise.frequency = 0.35f;
			noise.scrollSpeed = 0.25f;
			noise.damping = true;
			noise.quality = ParticleSystemNoiseQuality.Medium;
		}
		if (layer.Orbit)
		{
			float num = layer.Along1 / radius;
			ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = particleSystem2.velocityOverLifetime;
			velocityOverLifetime.enabled = true;
			velocityOverLifetime.space = ParticleSystemSimulationSpace.World;
			ParticleSystem.MinMaxCurve radial = (velocityOverLifetime.orbitalZ = (velocityOverLifetime.orbitalX = (velocityOverLifetime.z = (velocityOverLifetime.y = (velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(0f, 0f))))));
			velocityOverLifetime.radial = radial;
			velocityOverLifetime.orbitalY = new ParticleSystem.MinMaxCurve(0f - num, num);
		}
		if (layer.Drawn == With.Smoke && smokeX * smokeY > 1)
		{
			ParticleSystem.TextureSheetAnimationModule textureSheetAnimation = particleSystem2.textureSheetAnimation;
			textureSheetAnimation.enabled = true;
			textureSheetAnimation.mode = ParticleSystemAnimationMode.Grid;
			textureSheetAnimation.numTilesX = smokeX;
			textureSheetAnimation.numTilesY = smokeY;
			textureSheetAnimation.animation = ParticleSystemAnimationType.WholeSheet;
			textureSheetAnimation.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
			textureSheetAnimation.cycleCount = 1;
		}
		ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
		component.minParticleSize = 0f;
		component.maxParticleSize = 0.6f;
		if (layer.Trail > 0f)
		{
			ParticleSystem.TrailModule trails = particleSystem2.trails;
			trails.enabled = true;
			trails.mode = ParticleSystemTrailMode.PerParticle;
			trails.ratio = 1f;
			trails.lifetime = layer.Trail;
			trails.minVertexDistance = 0.04f;
			trails.worldSpace = true;
			trails.dieWithParticles = true;
			trails.textureMode = ParticleSystemTrailTextureMode.Stretch;
			trails.sizeAffectsWidth = false;
			trails.sizeAffectsLifetime = false;
			trails.inheritParticleColor = true;
			trails.widthOverTrail = new ParticleSystem.MinMaxCurve(layer.Width, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));
			Gradient gradient2 = new Gradient();
			gradient2.SetKeys(new GradientColorKey[2]
			{
				new GradientColorKey(Color.white, 0f),
				new GradientColorKey(Color.white, 1f)
			}, new GradientAlphaKey[2]
			{
				new GradientAlphaKey(1f, 0f),
				new GradientAlphaKey(0f, 1f)
			});
			trails.colorOverTrail = new ParticleSystem.MinMaxGradient(gradient2);
			component.renderMode = ParticleSystemRenderMode.None;
			component.trailMaterial = material;
		}
		else
		{
			component.renderMode = ((layer.Tall1 > 0f) ? ParticleSystemRenderMode.VerticalBillboard : ParticleSystemRenderMode.Billboard);
			component.sharedMaterial = material;
		}
		particleSystem2.Play(withChildren: false);
		if (covers)
		{
			live.OnSnow = particleSystem2;
		}
		else
		{
			live.System = particleSystem2;
		}
		return particleSystem2;
	}

	private void Feed(Live live, float at, float half, float dt)
	{
		if (ZNetScene.instance == null)
		{
			return;
		}
		Layer layer = live.Layer;
		float num = Mathf.Min(MathF.PI * 2f, half * 2f) * radius;
		live.Carry += layer.Rate * num * dt;
		int num2 = Mathf.Min((int)live.Carry, 60);
		live.Carry -= (int)live.Carry;
		for (int i = 0; i < num2; i++)
		{
			float num3 = at + Between(0f - half, half);
			Vector3 position = Spot(num3, out var colour);
			bool flag = SnowOn(num3);
			ParticleSystem particleSystem = Ready(live, flag);
			if (!(particleSystem == null))
			{
				if (!particleSystem.isPlaying)
				{
					particleSystem.Play(withChildren: false);
				}
				if (flag)
				{
					colour = Lit(Amber, light);
				}
				position.y += Between(layer.Lift0, layer.Lift1);
				Vector3 velocity = Vector3.up * Between(layer.Up0, layer.Up1);
				if (!layer.Orbit)
				{
					velocity += new Vector3(Mathf.Cos(num3), 0f, 0f - Mathf.Sin(num3)) * (Between(layer.Along0, layer.Along1) * ((Chance() < 0.5f) ? 1f : (-1f)));
				}
				colour.a = layer.Alpha;
				float num4 = ((layer.Tall1 > 0f) ? Mathf.Min(Between(layer.Tall0, layer.Tall1), 0.5f) : 0f);
				if (num4 > 0f)
				{
					position.y += num4 * 0.5f;
				}
				ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
				{
					position = position,
					applyShapeToPosition = false,
					velocity = velocity,
					startLifetime = Between(layer.Life0, layer.Life1),
					startColor = colour
				};
				if (num4 > 0f)
				{
					emitParams.startSize3D = new Vector3(Between(layer.Size0, layer.Size1), num4, 1f);
				}
				else if (layer.Size1 > 0f)
				{
					emitParams.startSize = Between(layer.Size0, layer.Size1);
				}
				particleSystem.Emit(emitParams, 1);
			}
		}
	}

	private static Texture2D Stripe()
	{
		if (stripe != null)
		{
			return stripe;
		}
		stripe = new Texture2D(4, 32, TextureFormat.RGBA32, mipChain: true)
		{
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Trilinear,
			name = "ImmersiveTrader ring stripe"
		};
		Color32[] array = new Color32[128];
		for (int i = 0; i < 32; i++)
		{
			float num = Mathf.Abs(((float)i + 0.5f) / 32f * 2f - 1f);
			byte a = (byte)Mathf.RoundToInt(Mathf.Pow(Mathf.Clamp01(1f - num), 1.4f) * 255f);
			for (int j = 0; j < 4; j++)
			{
				array[i * 4 + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, a);
			}
		}
		stripe.SetPixels32(array);
		stripe.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		return stripe;
	}

	private static Material? Sheen()
	{
		if (sheenLooked)
		{
			return sheenMaterial;
		}
		if (ZNetScene.instance == null)
		{
			return null;
		}
		sheenLooked = true;
		Material material = null;
		try
		{
			material = Fx.Borrow("vfx_Potion_health_medium", "gnista");
		}
		catch (Exception)
		{
		}
		if (material == null)
		{
			Plugin.Instance.LoggerGarden("Quest ring: the game's potion flakes were not found; the lines are drawn without their shine.");
			return null;
		}
		sheenMaterial = Tame(material, "sheen", 1f, Stripe());
		sheenMaterial.renderQueue = 3001;
		if (sheenMaterial.HasProperty("_SoftParticleFadeParams"))
		{
			sheenMaterial.SetVector("_SoftParticleFadeParams", Vector4.zero);
		}
		if (sheenMaterial.HasProperty("_SoftParticlesEnabled"))
		{
			sheenMaterial.SetFloat("_SoftParticlesEnabled", 0f);
		}
		sheenMaterial.DisableKeyword("SOFTPARTICLES_ON");
		sheenMaterial.DisableKeyword("_FADING_ON");
		return sheenMaterial;
	}

	private bool ReadyGround()
	{
		if (built)
		{
			return lines != null;
		}
		if (ZNetScene.instance == null)
		{
			return false;
		}
		built = true;
		if (linesMaterial == null)
		{
			Shader shader = Shader.Find("Sprites/Default");
			if (shader != null)
			{
				linesMaterial = new Material(shader)
				{
					name = "ImmersiveTrader ring lines",
					mainTexture = Stripe()
				};
			}
		}
		if (linesMaterial == null)
		{
			return false;
		}
		lines = new Sheet(transform, "lines", linesMaterial);
		if (curtainMaterial == null)
		{
			curtainMaterial = new Material(linesMaterial.shader)
			{
				name = "ImmersiveTrader ring wall",
				mainTexture = WallShape()
			};
		}
		curtain = new Sheet(transform, "wall", curtainMaterial);
		Material material = Sheen();
		if (material != null)
		{
			sheen = new Sheet(transform, "sheen", material);
		}
		return true;
	}

	private void Lines(float at, float half)
	{
		float num = Mathf.Min(MathF.PI * 2f, half * 2f);
		int num2 = Mathf.Clamp(Mathf.CeilToInt(num * radius / 0.2f), 12, 548);
		float num3 = ((half >= MathF.PI) ? 0f : (at - half));
		float num4 = num / (float)num2;
		float num5 = Laps(5f);
		float num6 = Laps(8f);
		for (int i = 0; i < 2; i++)
		{
			float num7 = ((i == 0) ? 1f : (-1f));
			Vector3 a = Vector3.zero;
			Vector3 side = Vector3.zero;
			Color a2 = Color.white;
			for (int j = 0; j <= num2; j++)
			{
				float num8 = num3 + (float)j * num4;
				Vector3 vector = Spot(num8, out var colour, num7 * 0.22f * Mathf.Sin(num8 * num5 + now * 0.5f));
				vector.y += 0.06f;
				Vector3 vector2 = new Vector3(Mathf.Sin(num8), 0f, Mathf.Cos(num8));
				float num9 = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(num8 * num6 - now * 0.8f + (float)i * 1.7f)), 8f);
				bool flag = SnowOn(num8);
				colour = ((!flag) ? Color.Lerp(colour, Color.white, 0.5f * num9) : Lit(Amber, light));
				colour.a = 0.6f + 0.3f * num9;
				if (j > 0)
				{
					Color colour2 = Color.Lerp(a2, colour, 0.5f);
					lines.Add(a, vector, side, vector2, 0.07f, colour2);
					if (sheen != null && !flag)
					{
						colour2.a = 0.1f + 0.3f * num9;
						sheen.Add(a, vector, side, vector2, 0.154f, colour2);
					}
				}
				a = vector;
				side = vector2;
				a2 = colour;
			}
		}
	}

	private static Texture2D WallShape()
	{
		if (wallShape != null)
		{
			return wallShape;
		}
		wallShape = new Texture2D(4, 64, TextureFormat.RGBA32, mipChain: true)
		{
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Trilinear,
			name = "ImmersiveTrader ring wall"
		};
		Color32[] array = new Color32[256];
		for (int i = 0; i < 64; i++)
		{
			float num = ((float)i + 0.5f) / 64f;
			byte a = (byte)Mathf.RoundToInt(Mathf.Pow(1f - num, 0.9f) * 255f);
			for (int j = 0; j < 4; j++)
			{
				array[i * 4 + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, a);
			}
		}
		wallShape.SetPixels32(array);
		wallShape.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		return wallShape;
	}

	private void Curtain()
	{
		if (curtain == null)
		{
			return;
		}
		int num = Mathf.Clamp(Mathf.CeilToInt(MathF.PI * 2f * radius / 0.25f), 24, 1100);
		float num2 = MathF.PI * 2f / (float)num;
		float num3 = Laps(1.75f);
		float run = now * 0.5f * num3 / radius;
		Color colour = Lit(Amber, light);
		colour.a = 0.6f;
		Vector3 a = Spot(0f, out var colour2);
		float high = High(0f, num3, run);
		for (int i = 1; i <= num; i++)
		{
			float num4 = (float)i * num2;
			Vector3 vector = Spot(num4, out colour2);
			float num5 = High(num4, num3, run);
			if (SnowOn(num4 - num2 * 0.5f))
			{
				curtain.Stand(a, vector, high, num5, colour);
			}
			a = vector;
			high = num5;
		}
	}

	private static float High(float angle, float laps, float run)
	{
		return Mathf.Lerp(0.25f, 0.5f, 0.5f + 0.5f * Mathf.Sin(angle * laps - run));
	}

	private void BuildLine()
	{
		if (lineMesh == null)
		{
			if (plainMaterial == null)
			{
				Shader shader = Shader.Find("Sprites/Default");
				if (shader != null)
				{
					plainMaterial = new Material(shader);
				}
			}
			if (plainMaterial == null)
			{
				return;
			}
			GameObject gameObject = new GameObject("line");
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			gameObject.transform.position = Vector3.zero;
			gameObject.transform.rotation = Quaternion.identity;
			lineMesh = new Mesh
			{
				name = "IT quest ring line"
			};
			lineMesh.MarkDynamic();
			gameObject.AddComponent<MeshFilter>().sharedMesh = lineMesh;
			line = gameObject.AddComponent<MeshRenderer>();
			line.sharedMaterial = plainMaterial;
			line.shadowCastingMode = ShadowCastingMode.Off;
			line.receiveShadows = false;
		}
		lineVerts = new Vector3[n * 2];
		lineCols = new Color[n * 2];
		int[] array = new int[n * 6];
		for (int i = 0; i < n; i++)
		{
			int num = i * 2;
			int num2 = num + 1;
			int num3 = (i + 1) % n * 2;
			int num4 = num3 + 1;
			int num5 = i * 6;
			array[num5] = num;
			array[num5 + 1] = num2;
			array[num5 + 2] = num3;
			array[num5 + 3] = num2;
			array[num5 + 4] = num4;
			array[num5 + 5] = num3;
		}
		lineMesh.Clear();
		lineMesh.vertices = lineVerts;
		lineMesh.colors = lineCols;
		lineMesh.triangles = array;
	}

	private void DrawLine()
	{
		if (!(lineMesh == null))
		{
			for (int i = 0; i < n; i++)
			{
				float f = (float)i * 2f * MathF.PI / (float)n;
				float num = Mathf.Sin(f);
				float num2 = Mathf.Cos(f);
				float y = surface[i] + 0.05f;
				lineVerts[i * 2] = new Vector3(centre.x + num * (radius - 0.07f), y, centre.z + num2 * (radius - 0.07f));
				lineVerts[i * 2 + 1] = new Vector3(centre.x + num * (radius + 0.07f), y, centre.z + num2 * (radius + 0.07f));
				Color color = (snow[i] ? Lit(Amber, light) : tint[i]);
				color.a = 0.7f;
				lineCols[i * 2] = (lineCols[i * 2 + 1] = color);
			}
			lineMesh.vertices = lineVerts;
			lineMesh.colors = lineCols;
			lineMesh.bounds = new Bounds(new Vector3(centre.x, Sea, centre.z), new Vector3(radius * 2f + 4f, 2000f, radius * 2f + 4f));
		}
	}

	private void LateUpdate()
	{
		if (n == 0 || radius <= 0f)
		{
			return;
		}
		Camera mainCamera = Utils.GetMainCamera();
		if (!mainCamera)
		{
			return;
		}
		Vector3 vector = mainCamera.transform.position - centre;
		vector.y = 0f;
		bool flag = Mathf.Abs(vector.magnitude - radius) <= 150f;
		bool flag2 = Effects == null || Effects.Value;
		if (lines != null && lines.Go.activeSelf != (flag & flag2))
		{
			lines.Go.SetActive(flag & flag2);
		}
		if (sheen != null && sheen.Go.activeSelf != (flag & flag2))
		{
			sheen.Go.SetActive(flag & flag2);
		}
		if (curtain != null && curtain.Go.activeSelf != (flag & flag2))
		{
			curtain.Go.SetActive(flag & flag2);
		}
		if (wallRoot != null && wallRoot.activeSelf != (flag & flag2))
		{
			wallRoot.SetActive(flag & flag2);
		}
		if ((bool)line)
		{
			line.enabled = flag && !flag2;
		}
		if (!flag)
		{
			return;
		}
		for (int i = 0; i < 8; i++)
		{
			Sample(refresh);
			if (++refresh >= n)
			{
				refresh = 0;
				Blend();
				TellSnow();
			}
		}
		light = SceneLight();
		float sea = Sea;
		for (int j = 0; j < n; j++)
		{
			if (ground[j] >= sea + 1f)
			{
				surface[j] = top[j];
				continue;
			}
			Vector2 vector2 = On((float)j * 2f * MathF.PI / (float)n);
			surface[j] = Mathf.Max(top[j], Waves(vector2.x, vector2.y));
		}
		if (Time.time >= nextPhoto && ZNetScene.instance != null && ZNetScene.instance.IsAreaReady(new Vector3(centre.x, 0f, centre.z)))
		{
			nextPhoto = Time.time + 10f;
			Photograph();
			Blend();
		}
		if (!flag2)
		{
			DrawLine();
		}
		else if (ReadyGround())
		{
			float at = ((vector.sqrMagnitude > 0.01f) ? Mathf.Atan2(vector.x, vector.z) : 0f);
			float half = Mathf.Min(MathF.PI, 80f / radius);
			now = Time.time;
			lines.Begin();
			sheen?.Begin();
			curtain?.Begin();
			Lines(at, half);
			Curtain();
			Bounds bounds = new Bounds(new Vector3(centre.x, sea, centre.z), new Vector3(radius * 2f + 6f, 2000f, radius * 2f + 6f));
			lines.End(bounds);
			sheen?.End(bounds);
			curtain?.End(bounds);
			float dt = Mathf.Min(Time.deltaTime, 0.1f);
			Live[] array = wall;
			foreach (Live live in array)
			{
				Feed(live, at, half, dt);
			}
		}
	}

	private void OnDestroy()
	{
		rings.Remove(this);
		if (lineMesh != null)
		{
			UnityEngine.Object.Destroy(lineMesh);
		}
		if (lines != null)
		{
			UnityEngine.Object.Destroy(lines.Mesh);
		}
		if (sheen != null)
		{
			UnityEngine.Object.Destroy(sheen.Mesh);
		}
		if (curtain != null)
		{
			UnityEngine.Object.Destroy(curtain.Mesh);
		}
	}
}
