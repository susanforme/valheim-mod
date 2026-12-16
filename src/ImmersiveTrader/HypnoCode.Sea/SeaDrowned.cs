using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Sea;

internal sealed class SeaDrowned
{
	private sealed class Aim
	{
		internal Transform Bone;

		internal Transform Child;

		internal Vector3 Dir;

		internal Quaternion Rest;

		internal bool World;
	}

	private sealed class ChainAt
	{
		internal Transform T;

		internal Transform Anchor;

		internal bool Up;
	}

	internal int Index;

	internal GameObject Root;

	private Transform body;

	private Transform rope;

	private Transform glow;

	private readonly List<Aim> limbs = new List<Aim>();

	private Aim head;

	private Transform toeL;

	private Transform toeR;

	private Transform eyeL;

	private Transform eyeR;

	private ChainAt upChain;

	private ChainAt downChain;

	private float phase;

	private float depth;

	private float yaw;

	private Vector3 spot;

	private readonly List<Transform> high = new List<Transform>();

	private readonly List<Renderer> rends = new List<Renderer>();

	private readonly List<Transform> faderChains = new List<Transform>();

	private bool big;

	private float pitch = 22f;

	private const float HideUnder = 1f;

	private static readonly Color Tint = new Color(0.03f, 0.035f, 0.03f);

	private static readonly Color BoneTint = new Color(0.035f, 0.04f, 0.035f);

	private static readonly Color Cold = new Color(0.25f, 1f, 0.35f);

	private static Material ropeMaterial;

	private static GameObject holder;

	private readonly List<Renderer> glowing = new List<Renderer>();

	private readonly List<Color> glowColour = new List<Color>();

	private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

	private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

	private static readonly Dictionary<int, Mesh> chainMeshes = new Dictionary<int, Mesh>();

	private static readonly HashSet<string> posed = new HashSet<string>();

	internal bool Lit
	{
		set
		{
			if (glow != null)
			{
				Light component = glow.GetComponent<Light>();
				if (component != null)
				{
					component.enabled = value;
				}
			}
		}
	}

	private static string[] BoneNames(string[] map, string side)
	{
		string[] array = new string[map.Length];
		for (int i = 0; i < map.Length; i++)
		{
			array[i] = map[i].Replace("{S}", side).Replace("{s}", (side == "Left") ? "l" : "r");
		}
		return array;
	}

	internal static SeaDrowned Make(Transform parent, int index, Vector3 world, float depth, int seed, string kind = null)
	{
		ZNetScene instance = ZNetScene.instance;
		System.Random random = new System.Random(seed);
		bool flag = kind == null && index % 2 == 1;
		Transform transform = null;
		string[] array;
		if (instance != null)
		{
			if (kind == null)
			{
				array = ((!flag) ? new string[1] { "Draugr" } : new string[4] { "Skeleton_Poison", "Skeleton_Hildir", "Skeleton", "Draugr" });
			}
			else
			{
				array = new string[1] { kind };
			}
			foreach (string text in array)
			{
				GameObject prefab = instance.GetPrefab(text);
				transform = ((prefab != null) ? prefab.transform.Find("Visual") : null);
				if (transform != null)
				{
					flag = flag && text != "Draugr";
					break;
				}
			}
		}
		if (transform == null)
		{
			return null;
		}
		if (holder == null)
		{
			holder = new GameObject("IT drowned holder");
			holder.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(holder);
		}
		SeaDrowned seaDrowned = new SeaDrowned
		{
			Index = index,
			phase = (float)random.NextDouble() * 20f,
			depth = depth,
			yaw = (float)random.NextDouble() * 360f,
			spot = world
		};
		GameObject gameObject = UnityEngine.Object.Instantiate(transform.gameObject, holder.transform);
		for (int j = 0; j < 4; j++)
		{
			MonoBehaviour[] componentsInChildren = gameObject.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
			if (componentsInChildren.Length == 0)
			{
				break;
			}
			MonoBehaviour[] array2 = componentsInChildren;
			foreach (MonoBehaviour monoBehaviour in array2)
			{
				if (monoBehaviour != null)
				{
					UnityEngine.Object.DestroyImmediate(monoBehaviour);
				}
			}
		}
		Joint[] componentsInChildren2 = gameObject.GetComponentsInChildren<Joint>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
		}
		Rigidbody[] componentsInChildren3 = gameObject.GetComponentsInChildren<Rigidbody>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren3[i]);
		}
		Collider[] componentsInChildren4 = gameObject.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren4.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren4[i]);
		}
		AudioSource[] componentsInChildren5 = gameObject.GetComponentsInChildren<AudioSource>(includeInactive: true);
		for (int i = 0; i < componentsInChildren5.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren5[i]);
		}
		Animator[] componentsInChildren6 = gameObject.GetComponentsInChildren<Animator>(includeInactive: true);
		for (int i = 0; i < componentsInChildren6.Length; i++)
		{
			componentsInChildren6[i].enabled = false;
		}
		seaDrowned.Root = new GameObject("IT drowned " + index);
		seaDrowned.Root.transform.SetParent(parent, worldPositionStays: false);
		seaDrowned.Root.transform.position = new Vector3(world.x, SeaWater.Surface(world) - depth, world.z);
		seaDrowned.body = new GameObject("Body").transform;
		seaDrowned.body.SetParent(seaDrowned.Root.transform, worldPositionStays: false);
		gameObject.transform.SetParent(seaDrowned.body, worldPositionStays: false);
		gameObject.transform.localPosition = Vector3.zero;
		gameObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
		if (flag)
		{
			gameObject.transform.localScale = Vector3.one * 1.25f;
		}
		Renderer[] componentsInChildren7 = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren7)
		{
			if (!(renderer is SkinnedMeshRenderer) && !(renderer is MeshRenderer))
			{
				renderer.enabled = false;
				continue;
			}
			Material material = (renderer.sharedMaterial = new Material(renderer.sharedMaterial));
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			if (material.HasProperty(Emission))
			{
				Color color = material.GetColor(Emission);
				material.EnableKeyword("_EMISSION");
				seaDrowned.glowing.Add(renderer);
				seaDrowned.glowColour.Add((color.maxColorComponent > 0f || renderer.name.IndexOf("eye", StringComparison.OrdinalIgnoreCase) >= 0) ? (Cold * 3.2f) : (Cold * 0.2f));
			}
		}
		bool flag2 = true;
		bool flag3 = (seaDrowned.big = kind != null);
		seaDrowned.pitch = ((kind == "Fader") ? 70f : 22f);
		string[] map = ((!(kind == "GoblinBrute")) ? new string[8] { "{S}Arm", "{S}ForeArm", "{S}Hand", "{S}Hand_end", "{S}UpLeg", "{S}Leg", "{S}Foot", "{S}Foot_end" } : new string[8] { "Upperarm.{s}", "Lowerarm.{s}", "Hand.{s}", "", "uppoerleg.{s}", "lowerleg.{s}", "foot.{s}", "" });
		string[] array3 = BoneNames(map, "Left");
		string[] array4 = BoneNames(map, "Right");
		array = new string[2] { "Left", "Right" };
		foreach (string obj in array)
		{
			float num = ((obj == "Left") ? (-1f) : 1f);
			bool flag4 = obj == "Left" == flag2;
			string[] array5 = ((obj == "Left") ? array3 : array4);
			float num2 = (flag3 ? 1.8f : 1f);
			seaDrowned.Limb(gameObject.transform, array5[0], array5[1], flag4 ? new Vector3(0.3f * num, 1f, 0.1f) : new Vector3(0.42f * num * num2, -1f, 0.25f), flag4);
			seaDrowned.Limb(gameObject.transform, array5[1], array5[2], flag4 ? new Vector3(0.2f * num, 1f, 0.25f) : new Vector3(0.3f * num * num2, -1f, 0.6f), flag4);
			seaDrowned.Limb(gameObject.transform, array5[2], array5[3], flag4 ? new Vector3(0.1f * num, 1f, 0.2f) : new Vector3(0.25f * num * num2, -0.9f, 0.6f), flag4);
			seaDrowned.Limb(gameObject.transform, array5[4], array5[5], new Vector3(-0.07f * num, -1f, 0f));
			seaDrowned.Limb(gameObject.transform, array5[5], array5[6], new Vector3(-0.03f * num, -1f, 0f));
			seaDrowned.Limb(gameObject.transform, array5[6], array5[7], new Vector3(0f, -1f, 0.3f));
		}
		if (kind != null)
		{
			if (!posed.Contains(kind))
			{
				posed.Add(kind);
				SeaLog.Info("hanging " + kind + ": " + seaDrowned.limbs.Count + " of the 12 pose bones found (arms, hands, legs, feet).");
			}
			if (kind == "Fader")
			{
				seaDrowned.SpreadWings(gameObject.transform);
			}
		}
		Transform transform2 = Find(gameObject.transform, "Head");
		Transform transform3 = Find(gameObject.transform, "Head_end");
		if (transform3 == null && transform2 != null)
		{
			foreach (Transform item in transform2)
			{
				if (!item.name.StartsWith("eye", StringComparison.Ordinal))
				{
					transform3 = item;
					break;
				}
			}
		}
		if (transform2 != null && transform3 != null && (kind == null || Find(gameObject.transform, "Head_end") != null))
		{
			seaDrowned.head = new Aim
			{
				Bone = transform2,
				Child = transform3,
				Rest = transform2.localRotation,
				Dir = Vector3.up
			};
		}
		seaDrowned.eyeL = Find(gameObject.transform, "eye_l");
		seaDrowned.eyeR = Find(gameObject.transform, "eye_r");
		seaDrowned.toeL = Find(gameObject.transform, array3[7]) ?? Find(gameObject.transform, array3[6]);
		seaDrowned.toeR = Find(gameObject.transform, array4[7]) ?? Find(gameObject.transform, array4[6]);
		if (seaDrowned.toeL != null && seaDrowned.toeR != null)
		{
			seaDrowned.rope = Chain(seaDrowned.Root.transform, 7f);
		}
		if (kind == "Fader")
		{
			for (int k = 0; k < 4; k++)
			{
				seaDrowned.faderChains.Add(Chain(seaDrowned.Root.transform, 9f));
			}
		}
		Transform[] array6 = new Transform[6]
		{
			transform2,
			transform3,
			Find(gameObject.transform, array3[2]),
			Find(gameObject.transform, array4[2]),
			Find(gameObject.transform, array3[3]),
			Find(gameObject.transform, array4[3])
		};
		foreach (Transform transform5 in array6)
		{
			if (transform5 != null)
			{
				seaDrowned.high.Add(transform5);
			}
		}
		if (flag3)
		{
			componentsInChildren7 = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
			foreach (Renderer renderer2 in componentsInChildren7)
			{
				if (renderer2.enabled && (renderer2 is SkinnedMeshRenderer || renderer2 is MeshRenderer))
				{
					seaDrowned.rends.Add(renderer2);
					SkinnedMeshRenderer skinnedMeshRenderer = renderer2 as SkinnedMeshRenderer;
					if (skinnedMeshRenderer != null)
					{
						skinnedMeshRenderer.updateWhenOffscreen = true;
					}
				}
			}
		}
		seaDrowned.glow = Glow(seaDrowned.Root.transform, flag3);
		gameObject.SetActive(value: true);
		seaDrowned.Tick();
		return seaDrowned;
	}

	private static Transform Chain(Transform parent, float length)
	{
		GameObject gameObject = new GameObject("Chain");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.AddComponent<MeshFilter>().sharedMesh = ChainMesh(length);
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		if (ropeMaterial == null)
		{
			ropeMaterial = new Material(Shader.Find("Custom/Creature") ?? Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Standard"))
			{
				name = "IT drowned chain",
				color = new Color(0.1f, 0.1f, 0.11f)
			};
		}
		meshRenderer.sharedMaterial = ropeMaterial;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		return gameObject.transform;
	}

	private static Mesh ChainMesh(float length)
	{
		int key = Mathf.RoundToInt(length * 10f);
		if (chainMeshes.TryGetValue(key, out var value) && value != null)
		{
			return value;
		}
		int num = Mathf.Max(2, Mathf.RoundToInt(length / 0.13f));
		List<Vector3> list = new List<Vector3>();
		List<int> list2 = new List<int>();
		for (int i = 0; i < num; i++)
		{
			float num2 = (float)i * 0.13f + 0.08449999f;
			bool flag = (i & 1) == 1;
			int count = list.Count;
			for (int j = 0; j < 10; j++)
			{
				float f = (float)j / 10f * MathF.PI * 2f;
				Vector3 vector = new Vector3(Mathf.Cos(f) * 0.065f, Mathf.Sin(f) * 0.065f * 1.3f, 0f);
				Vector3 normalized = new Vector3(Mathf.Cos(f), Mathf.Sin(f) * 1.3f, 0f).normalized;
				for (int k = 0; k < 6; k++)
				{
					float f2 = (float)k / 6f * MathF.PI * 2f;
					Vector3 vector2 = vector + normalized * (Mathf.Cos(f2) * 0.017f) + Vector3.forward * (Mathf.Sin(f2) * 0.017f);
					if (flag)
					{
						vector2 = new Vector3(vector2.z, vector2.y, vector2.x);
					}
					list.Add(new Vector3(vector2.x, vector2.y + num2, vector2.z));
				}
			}
			for (int l = 0; l < 10; l++)
			{
				for (int m = 0; m < 6; m++)
				{
					int item = count + l * 6 + m;
					int item2 = count + l * 6 + (m + 1) % 6;
					int item3 = count + (l + 1) % 10 * 6 + m;
					int item4 = count + (l + 1) % 10 * 6 + (m + 1) % 6;
					list2.Add(item);
					list2.Add(item3);
					list2.Add(item2);
					list2.Add(item2);
					list2.Add(item3);
					list2.Add(item4);
				}
			}
		}
		value = new Mesh
		{
			name = "IT chain" + key
		};
		value.SetVertices(list);
		value.SetTriangles(list2, 0);
		value.RecalculateNormals();
		value.RecalculateBounds();
		chainMeshes[key] = value;
		return value;
	}

	private static Transform Rope(Transform parent)
	{
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
		UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
		gameObject.name = "Rope";
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localScale = new Vector3(0.07f, 12f, 0.07f);
		if (ropeMaterial == null)
		{
			ropeMaterial = new Material(Shader.Find("Custom/Creature") ?? Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Standard"))
			{
				name = "IT drowned rope",
				color = new Color(0.12f, 0.1f, 0.07f)
			};
		}
		MeshRenderer component = gameObject.GetComponent<MeshRenderer>();
		component.sharedMaterial = ropeMaterial;
		component.shadowCastingMode = ShadowCastingMode.Off;
		return gameObject.transform;
	}

	private static Transform Glow(Transform parent, bool big = false)
	{
		GameObject gameObject = new GameObject("Glow");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		Light light = gameObject.AddComponent<Light>();
		light.type = LightType.Point;
		light.color = Cold;
		light.range = (big ? 18f : 8f);
		light.intensity = (big ? 8f : 6f);
		light.shadows = LightShadows.None;
		light.enabled = false;
		int num = -1;
		string[] array = new string[3] { "Water", "water", "WaterVolume" };
		for (int i = 0; i < array.Length; i++)
		{
			int num2 = LayerMask.NameToLayer(array[i]);
			if (num2 >= 0)
			{
				num &= ~(1 << num2);
			}
		}
		light.cullingMask = num;
		return gameObject.transform;
	}

	private void SpreadWings(Transform root)
	{
		StringBuilder stringBuilder = new StringBuilder();
		Vector3 vector = body.InverseTransformDirection(root.TransformDirection(Vector3.right));
		vector.y = 0f;
		vector = ((vector.sqrMagnitude < 1E-06f) ? Vector3.right : vector.normalized);
		Transform[] componentsInChildren = root.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			string text = transform.name.ToLowerInvariant();
			if (text.IndexOf("wing", StringComparison.Ordinal) < 0 || (!text.EndsWith(".l", StringComparison.Ordinal) && !text.EndsWith(".r", StringComparison.Ordinal)))
			{
				continue;
			}
			stringBuilder.Append(transform.name).Append(' ');
			float f = Vector3.Dot(body.InverseTransformDirection(transform.position - body.position), vector);
			if (Mathf.Abs(f) < 0.05f)
			{
				f = (text.EndsWith(".r", StringComparison.Ordinal) ? 1f : (-1f));
			}
			Vector3 normalized = (vector * Mathf.Sign(f) + Vector3.up * 0.25f).normalized;
			Transform transform2 = transform;
			for (int j = 0; j < 12; j++)
			{
				if (!(transform2 != null))
				{
					break;
				}
				Transform transform3 = null;
				foreach (Transform item in transform2)
				{
					if (item.name.IndexOf("wing", StringComparison.OrdinalIgnoreCase) >= 0 && !item.name.StartsWith("eye", StringComparison.Ordinal))
					{
						transform3 = item;
						break;
					}
				}
				if (transform3 == null)
				{
					break;
				}
				limbs.Add(new Aim
				{
					Bone = transform2,
					Child = transform3,
					Dir = normalized,
					Rest = transform2.localRotation,
					World = false
				});
				high.Add(transform3);
				transform2 = transform3;
			}
		}
		SeaLog.Info("Fader's wing roots: " + ((stringBuilder.Length > 0) ? stringBuilder.ToString().Trim() : "none found (no bone named wing)") + ".");
	}

	private void Limb(Transform root, string bone, string child, Vector3 dir, bool world = false)
	{
		Transform transform = Find(root, bone);
		Transform transform2 = Find(root, child);
		if (!(transform == null) && !(transform2 == null))
		{
			limbs.Add(new Aim
			{
				Bone = transform,
				Child = transform2,
				Dir = dir.normalized,
				Rest = transform.localRotation,
				World = world
			});
		}
	}

	private static Transform Find(Transform root, string name)
	{
		Transform[] componentsInChildren = root.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			if (transform.name == name)
			{
				return transform;
			}
		}
		return null;
	}

	internal void Tick()
	{
		if (Root == null)
		{
			return;
		}
		float num = Time.time + phase;
		float num2 = 0.25f * Mathf.Sin(num * 0.6f);
		float num3 = 4f * Mathf.Sin(num * 0.3f);
		float num4 = SeaWater.Surface(spot);
		Root.transform.position = new Vector3(spot.x, num4 - depth + num2, spot.z);
		body.localRotation = Quaternion.Euler(pitch + num3 * 0.5f, yaw + num3, num3 * 0.7f);
		foreach (Aim limb in limbs)
		{
			limb.Bone.localRotation = limb.Rest;
		}
		if (head != null)
		{
			head.Bone.localRotation = head.Rest;
		}
		foreach (Aim limb2 in limbs)
		{
			Point(limb2, limb2.World ? (Quaternion.Euler(0f, body.eulerAngles.y, 0f) * limb2.Dir) : body.TransformDirection(limb2.Dir));
		}
		if (head != null)
		{
			Vector3 vector = ((eyeL != null && eyeR != null) ? ((eyeL.position + eyeR.position) * 0.5f - head.Bone.position) : (-body.forward));
			vector.y = 0f;
			vector = ((vector.sqrMagnitude < 1E-06f) ? (-body.forward) : vector.normalized);
			Point(head, big ? (Vector3.up * 0.8f - vector * 0.6f) : (Vector3.up * 0.34f - vector * 0.94f));
			if (eyeL != null && eyeR != null)
			{
				Vector3 vector2 = (eyeL.position + eyeR.position) * 0.5f - head.Bone.position;
				if (vector2.sqrMagnitude > 1E-06f && vector2.normalized.y < 0.3f)
				{
					Point(head, Vector3.up * 0.34f + vector * 0.94f);
				}
			}
		}
		float num5 = float.MinValue;
		foreach (Transform item in high)
		{
			if (item != null && item.position.y > num5)
			{
				num5 = item.position.y;
			}
		}
		foreach (Renderer rend in rends)
		{
			if (rend != null && rend.bounds.max.y > num5)
			{
				num5 = rend.bounds.max.y;
			}
		}
		if (num5 > float.MinValue && num5 > num4 - 1f)
		{
			Root.transform.position += Vector3.down * (num5 - (num4 - 1f));
		}
		if (faderChains.Count > 0 && rends.Count > 0)
		{
			Bounds bounds = default;
			bool flag = false;
			foreach (Renderer rend2 in rends)
			{
				if (rend2 != null)
				{
					if (!flag)
					{
						bounds = rend2.bounds;
						flag = true;
					}
					else
					{
						bounds.Encapsulate(rend2.bounds);
					}
				}
			}
			if (flag)
			{
				for (int i = 0; i < faderChains.Count; i++)
				{
					faderChains[i].position = new Vector3(bounds.center.x + (((i & 1) == 0) ? (-1f) : 1f) * bounds.extents.x * 0.22f, bounds.min.y + 0.4f, bounds.center.z + (((i & 2) == 0) ? (-1f) : 1f) * bounds.extents.z * 0.22f);
					faderChains[i].rotation = Quaternion.Euler(180f, 0f, 0f);
				}
			}
		}
		if (rope != null && toeL != null && toeR != null)
		{
			Vector3 toDirection = Quaternion.Euler(2f * Mathf.Sin(num * 0.4f), 0f, 2f * Mathf.Cos(num * 0.33f)) * Vector3.down;
			rope.position = (toeL.position + toeR.position) * 0.5f;
			rope.rotation = Quaternion.FromToRotation(Vector3.up, toDirection);
		}
		if (glow != null)
		{
			glow.position = body.position + Vector3.up * 0.8f;
		}
		for (int j = 0; j < glowing.Count; j++)
		{
			if (!(glowing[j] == null))
			{
				glowing[j].GetPropertyBlock(block);
				block.SetColor(Emission, glowColour[j]);
				glowing[j].SetPropertyBlock(block);
			}
		}
	}

	private static void Point(Aim a, Vector3 want)
	{
		Vector3 fromDirection = a.Child.position - a.Bone.position;
		if (!(fromDirection.sqrMagnitude < 1E-08f))
		{
			a.Bone.rotation = Quaternion.FromToRotation(fromDirection, want) * a.Bone.rotation;
		}
	}

	internal void Destroy()
	{
		if (Root != null)
		{
			UnityEngine.Object.Destroy(Root);
		}
	}
}
