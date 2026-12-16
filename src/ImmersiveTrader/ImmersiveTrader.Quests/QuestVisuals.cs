using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HypnoCode.Dungeons;
using ImmersiveTrader.Components;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Quests;

internal static class QuestVisuals
{
	private static Texture2D bloodTexture;

	private static Material bloodMaterial;

	private static readonly Dictionary<string, string> Titles = new Dictionary<string, string>
	{
		{
			"deer",
			Tr.N("Fallen stag")
		},
		{
			"satchel",
			Tr.T("Buried satchel")
		},
		{
			"sign",
			Tr.T("Clan sign")
		},
		{
			"hide",
			Tr.T("Torn hide")
		},
		{
			"toy",
			Tr.T("Something chewed")
		},
		{
			"home",
			Tr.T("Remains of a home")
		},
		{
			"figurine",
			Tr.T("Old clan grounds")
		},
		{
			"bait spot",
			Tr.T("Rudy's hunting stake")
		},
		{
			"tombstone",
			Tr.T("Encek's death totem")
		},
		{
			"banner",
			Tr.T("Encek's war banner")
		},
		{
			"tablet",
			Tr.T("Stone tablet")
		},
		{
			"tarbook",
			Tr.T("Ragnar's book")
		},
		{
			"cultivator",
			Tr.T("Old cultivator")
		},
		{
			"stove",
			Tr.T("Furnace")
		},
		{
			"tyrronbanner",
			Tr.T("Tyrron's war banner")
		},
		{
			"note",
			Tr.T("Old letter")
		},
		{
			"blackfur",
			Tr.T("Something caught on the rock")
		},
		{
			"library",
			Tr.T("Cultists' wardrobe")
		},
		{
			"nest",
			Tr.T("Drake nest")
		},
		{
			"woodstack",
			Tr.T("Hrothgar's firewood")
		},
		{
			"moonshine",
			Tr.T("Ragnar's table")
		},
		{
			"waymarker",
			Tr.T("Marker stone")
		},
		{
			"stash",
			Tr.T("Hidden stash")
		},
		{
			"refuse",
			Tr.T("Pile of refuse")
		},
		{
			"diarystone",
			Tr.T("Old diary")
		},
		{
			"paws",
			Tr.T("Paw prints")
		}
	};

	private const float DeerFall = 0.6f;

	private const float TraceLift = 0.02f;

	internal const string NecklaceName = "necklace";

	private static readonly string[] BogStumpNames = new string[2] { "BogWitch_Stump2 (4)", "BogWitch_Stump1 (4)" };

	private static readonly int[] BogToadstools = new int[18]
	{
		22, 9, 5, 8, 18, 6, 20, 7, 17, 21,
		16, 19, 10, 13, 11, 14, 15, 12
	};

	private static Material pukeStain;

	private static Material rimSource;

	private static readonly float[] RimWidth = new float[4] { 0.006f, 0.014f, 0.022f, 0.03f };

	private static readonly float[] RimAlpha = new float[4] { 0.9f, 0.16f, 0.1f, 0.06f };

	private static readonly int[] RimCopies = new int[4] { 8, 6, 6, 6 };

	private static readonly float[] RimThin = new float[4] { 0.003f, 0.006f, 0.009f, 0.012f };

	internal static readonly Color Moonshine = new Color(0.45f, 0.38f, 1f);

	internal static readonly Color MoonshineDeep = new Color(0.12f, 0.07f, 0.38f);

	private static Mesh sackMesh;

	private static Mesh ropeMesh;

	private static Material sackMat;

	private static Material ropeMat;

	private static Mesh clothMesh;

	private static Material clothMat;

	private static Texture2D haloTex;

	private static Texture2D beamTex;

	private static Mesh pawMesh;

	private static Material pawMaterial;

	private static readonly Color PawGlow = new Color(1f, 0.82f, 0.45f);

	private static Mesh pawRimMesh;

	private static Material pawRimMaterial;

	internal static GameObject FindPrefab(string name)
	{
		try
		{
			GameObject prefab = PrefabManager.Instance.GetPrefab(name);
			if ((bool)prefab)
			{
				return prefab;
			}
		}
		catch (Exception)
		{
		}
		try
		{
			GameObject gameObject = (ZNetScene.instance ? ZNetScene.instance.GetPrefab(name) : null);
			if ((bool)gameObject)
			{
				return gameObject;
			}
		}
		catch (Exception)
		{
		}
		try
		{
			return ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(name) : null;
		}
		catch (Exception)
		{
			return null;
		}
	}

	internal static string TitleOf(string look)
	{
		if (look == null || !Titles.TryGetValue(look, out string value))
		{
			return Tr.T("Rudy's hunting stake");
		}
		return value;
	}

	private static Material Mat(Color c)
	{
		Material material = new Material(Shader.Find("Standard") ?? Shader.Find("Sprites/Default"))
		{
			color = c
		};
		if (material.HasProperty("_Glossiness"))
		{
			material.SetFloat("_Glossiness", 0.1f);
		}
		return material;
	}

	private static GameObject Part(GameObject root, PrimitiveType type, Vector3 local, Vector3 scale, Vector3 euler, Color color)
	{
		GameObject gameObject = GameObject.CreatePrimitive(type);
		UnityEngine.Object.DestroyImmediate(gameObject.GetComponent<Collider>());
		gameObject.transform.SetParent(root.transform, worldPositionStays: false);
		gameObject.transform.localPosition = local;
		gameObject.transform.localScale = scale;
		gameObject.transform.localEulerAngles = euler;
		gameObject.GetComponent<Renderer>().sharedMaterial = Mat(color);
		return gameObject;
	}

	private static void RealBlood(GameObject root, float radius, int count)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = (instance ? (instance.GetPrefab("blood_decal") ?? instance.GetPrefab("blood_Decal")) : null);
		if (!gameObject)
		{
			return;
		}
		for (int i = 0; i < count; i++)
		{
			Vector2 vector = UnityEngine.Random.insideUnitCircle * radius;
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, root.transform);
			gameObject2.transform.localPosition = new Vector3(vector.x, 0.05f, vector.y);
			ParticleSystem[] componentsInChildren = gameObject2.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			foreach (ParticleSystem obj in componentsInChildren)
			{
				ParticleSystem.MainModule main = obj.main;
				main.startLifetime = 3600f;
				main.loop = false;
				obj.Clear();
				obj.Play();
			}
		}
	}

	private static bool Mound(GameObject root, Vector3 at, float scale, float flat)
	{
		if (!FromPrefab(root, "mudpile", scale, at))
		{
			return false;
		}
		Transform transform = root.transform.Find("model mudpile");
		if ((bool)transform)
		{
			transform.localScale = new Vector3(1f, flat, 1f);
		}
		return true;
	}

	internal static void Dust(Vector3 at)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = (instance ? instance.GetPrefab("fx_footstep_grass_land") : null);
		if ((bool)gameObject)
		{
			UnityEngine.Object.Instantiate(gameObject, at + Vector3.up * 0.1f, Quaternion.identity).transform.localScale = Vector3.one * 0.5f;
		}
	}

	private static void Blood(GameObject root, float radius, int count)
	{
		count = Mathf.Clamp(count, 3, 12);
		if (bloodMaterial == null)
		{
			Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default") ?? Shader.Find("Standard");
			if (shader == null)
			{
				return;
			}
			if (bloodTexture == null)
			{
				bloodTexture = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false);
				for (int i = 0; i < 64; i++)
				{
					for (int j = 0; j < 64; j++)
					{
						float num = Vector2.Distance(new Vector2(j, i), new Vector2(31.5f, 31.5f)) / 31.5f;
						float num2 = Mathf.PerlinNoise((float)j * 0.17f, (float)i * 0.17f);
						float num3 = Mathf.Clamp01((1f - num) * 1.6f + (num2 - 0.5f) * 0.8f);
						bloodTexture.SetPixel(j, i, new Color(0.35f, 0.02f, 0.02f, (num3 > 0.2f) ? Mathf.Min(0.9f, num3) : 0f));
					}
				}
				bloodTexture.Apply();
			}
			bloodMaterial = new Material(shader)
			{
				mainTexture = bloodTexture
			};
		}
		for (int k = 0; k < count; k++)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
			UnityEngine.Object.DestroyImmediate(gameObject.GetComponent<Collider>());
			gameObject.transform.SetParent(root.transform, worldPositionStays: false);
			Vector2 vector = UnityEngine.Random.insideUnitCircle * radius;
			gameObject.transform.localPosition = new Vector3(vector.x, 0.04f + (float)k * 0.003f, vector.y);
			gameObject.transform.localRotation = Quaternion.Euler(90f, UnityEngine.Random.Range(0f, 360f), 0f);
			gameObject.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.8f, 1.9f);
			gameObject.GetComponent<Renderer>().sharedMaterial = bloodMaterial;
		}
	}

	private static bool DeerCorpse(GameObject root)
	{
		GameObject gameObject = FindPrefab("deer_ragdoll");
		if (!gameObject)
		{
			Plugin.Instance.LoggerGarden("Quest stag: the game has no deer_ragdoll.");
			return false;
		}
		GameObject gameObject2 = new GameObject("deer body");
		gameObject2.SetActive(value: false);
		GameObject gameObject3 = null;
		bool forceDisableInit = ZNetView.m_forceDisableInit;
		ZNetView.m_forceDisableInit = true;
		try
		{
			gameObject3 = UnityEngine.Object.Instantiate(gameObject, gameObject2.transform);
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest stag: " + ex.Message);
		}
		finally
		{
			ZNetView.m_forceDisableInit = forceDisableInit;
		}
		if (!gameObject3)
		{
			UnityEngine.Object.Destroy(gameObject2);
			return false;
		}
		Ragdoll component = gameObject3.GetComponent<Ragdoll>();
		if ((bool)component)
		{
			UnityEngine.Object.DestroyImmediate(component);
		}
		ZNetView component2 = gameObject3.GetComponent<ZNetView>();
		if ((bool)component2)
		{
			UnityEngine.Object.DestroyImmediate(component2);
		}
		LODGroup component3 = gameObject3.GetComponent<LODGroup>();
		if ((bool)component3)
		{
			UnityEngine.Object.DestroyImmediate(component3);
		}
		Transform transform = gameObject3.transform.Find("CG");
		Rigidbody[] componentsInChildren = gameObject3.GetComponentsInChildren<Rigidbody>(includeInactive: true);
		if (!transform || componentsInChildren.Length == 0)
		{
			UnityEngine.Object.Destroy(gameObject2);
			Plugin.Instance.LoggerGarden("Quest stag: deer_ragdoll is not built as expected.");
			return false;
		}
		DeerAntlers(gameObject3);
		SkinnedMeshRenderer[] componentsInChildren2 = gameObject3.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].updateWhenOffscreen = true;
		}
		Quaternion quaternion = Quaternion.Euler(0f, (float)QuestFind.LotOf("rudy_02_broken_trail/deer").NextDouble() * 360f, 0f) * Quaternion.Euler(0f, 0f, 90f);
		Vector3 position = root.transform.position;
		float num = position.y;
		Vector3[] array = new Vector3[5]
		{
			Vector3.zero,
			Vector3.forward,
			Vector3.back,
			Vector3.left,
			Vector3.right
		};
		for (int i = 0; i < array.Length; i++)
		{
			Vector3 vector = array[i];
			num = Mathf.Max(num, QuestGroundRing.OnTop(position.x + vector.x, position.z + vector.z));
		}
		gameObject2.transform.SetParent(root.transform, worldPositionStays: false);
		gameObject2.transform.SetPositionAndRotation(new Vector3(position.x, num + 0.6f, position.z) - quaternion * transform.localPosition, quaternion);
		gameObject3.transform.localPosition = Vector3.zero;
		gameObject3.transform.localRotation = Quaternion.identity;
		Rigidbody[] array2 = componentsInChildren;
		foreach (Rigidbody obj in array2)
		{
			obj.isKinematic = false;
			obj.maxDepenetrationVelocity = 1f;
		}
		gameObject2.SetActive(value: true);
		gameObject2.AddComponent<QuestBodyRest>().Bodies = componentsInChildren;
		return true;
	}

	private static void DeerAntlers(GameObject body)
	{
		GameObject gameObject = FindPrefab("Deer");
		Transform transform = (gameObject ? gameObject.GetComponentsInChildren<Transform>(includeInactive: true).FirstOrDefault((Transform t) => t.name == "Antlers 05") : null);
		Transform transform2 = body.GetComponentsInChildren<Transform>(includeInactive: true).FirstOrDefault((Transform t) => t.name == "Head");
		MeshFilter meshFilter = (transform ? transform.GetComponent<MeshFilter>() : null);
		MeshRenderer meshRenderer = (transform ? transform.GetComponent<MeshRenderer>() : null);
		if (!transform2 || !meshFilter || !meshFilter.sharedMesh || !meshRenderer)
		{
			Plugin.Instance.LoggerGarden("Quest stag: the antlers of the deer's model were not found.");
			return;
		}
		GameObject gameObject2 = new GameObject("antlers");
		gameObject2.layer = transform2.gameObject.layer;
		gameObject2.transform.SetParent(transform2, worldPositionStays: false);
		gameObject2.transform.localPosition = transform.localPosition;
		gameObject2.transform.localRotation = transform.localRotation;
		gameObject2.transform.localScale = transform.localScale;
		gameObject2.AddComponent<MeshFilter>().sharedMesh = meshFilter.sharedMesh;
		gameObject2.AddComponent<MeshRenderer>().sharedMaterials = meshRenderer.sharedMaterials;
		gameObject2.AddComponent<BoxCollider>();
	}

	private static void LayLong(GameObject root, Vector3 at, float yaw, float half, float side)
	{
		if (root.transform.childCount != 0)
		{
			Transform child = root.transform.GetChild(root.transform.childCount - 1);
			Vector3 vector = root.transform.position + at;
			Vector3 vector2 = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
			Vector3 vector3 = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
			Vector3 vector4 = vector + vector2 * half;
			Vector3 vector5 = vector - vector2 * half;
			Vector3 vector6 = vector + vector3 * side;
			Vector3 vector7 = vector - vector3 * side;
			vector4.y = Top(vector4);
			vector5.y = Top(vector5);
			vector6.y = Top(vector6);
			vector7.y = Top(vector7);
			vector.y = Mathf.Min(Top(vector), (vector4.y + vector5.y) * 0.5f) + 0.02f;
			Vector3 normalized = (vector4 - vector5).normalized;
			Vector3 vector8 = Vector3.Cross(normalized, (vector6 - vector7).normalized);
			if (vector8.y < 0f)
			{
				vector8 = -vector8;
			}
			child.SetPositionAndRotation(vector, Quaternion.LookRotation(normalized, vector8));
		}
		static float Top(Vector3 v)
		{
			return QuestGroundRing.OnSnow(v.x, v.z);
		}
	}

	private static void LayOnGround(GameObject root, Vector3 at)
	{
		if (root.transform.childCount != 0)
		{
			Transform child = root.transform.GetChild(root.transform.childCount - 1);
			Vector3 position = root.transform.position + at;
			position.y = QuestGroundRing.OnSnow(position.x, position.z) + 0.02f;
			Vector3 normalized = new Vector3(QuestGroundRing.OnSnow(position.x - 0.4f, position.z) - QuestGroundRing.OnSnow(position.x + 0.4f, position.z), 0.8f, QuestGroundRing.OnSnow(position.x, position.z - 0.4f) - QuestGroundRing.OnSnow(position.x, position.z + 0.4f)).normalized;
			child.SetPositionAndRotation(position, Quaternion.FromToRotation(Vector3.up, normalized) * Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
		}
	}

	internal static bool FromLocation(GameObject root, string locationName, string[] skip)
	{
		try
		{
			ZoneSystem.ZoneLocation zoneLocation = ZoneManager.Instance.GetZoneLocation(locationName);
			if (zoneLocation == null)
			{
				return false;
			}
			zoneLocation.m_prefab.Load();
			GameObject asset = zoneLocation.m_prefab.Asset;
			if (!asset)
			{
				return false;
			}
			GameObject gameObject = new GameObject("model " + locationName);
			gameObject.transform.SetParent(root.transform, worldPositionStays: false);
			int num = 0;
			foreach (Transform child in asset.transform)
			{
				if (!skip.Any((string s) => child.name.StartsWith(s, StringComparison.OrdinalIgnoreCase)))
				{
					GameObject gameObject2 = new GameObject(child.name);
					gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
					gameObject2.transform.localPosition = child.localPosition;
					gameObject2.transform.localRotation = child.localRotation;
					if (QuestItems.CopyMeshes(child.gameObject, gameObject2.transform, 1f))
					{
						num++;
					}
					else
					{
						UnityEngine.Object.Destroy(gameObject2);
					}
				}
			}
			if (num == 0)
			{
				UnityEngine.Object.Destroy(gameObject);
				return false;
			}
			Renderer[] array = (from r in gameObject.GetComponentsInChildren<Renderer>(includeInactive: true)
				where !(r is ParticleSystemRenderer)
				select r).ToArray();
			if (array.Length != 0)
			{
				Bounds bounds = array[0].bounds;
				Renderer[] array2 = array;
				foreach (Renderer renderer in array2)
				{
					bounds.Encapsulate(renderer.bounds);
				}
				Plugin.Instance.LoggerGarden("Scenery location " + locationName + ": " + num + " parts, " + bounds.size.x.ToString("F1") + " x " + bounds.size.y.ToString("F1") + " x " + bounds.size.z.ToString("F1") + " m");
			}
			return true;
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Scenery location " + locationName + " failed: " + ex.Message);
			return false;
		}
	}

	internal static bool FromPrefab(GameObject root, string prefabName, float scale, Vector3 lift)
	{
		GameObject gameObject = FindPrefab(prefabName);
		if (!gameObject)
		{
			return false;
		}
		GameObject gameObject2 = new GameObject("model " + prefabName);
		gameObject2.transform.SetParent(root.transform, worldPositionStays: false);
		gameObject2.transform.localPosition = lift;
		if (QuestItems.CopyMeshes(gameObject, gameObject2.transform, scale))
		{
			Renderer[] array = (from r in gameObject2.GetComponentsInChildren<Renderer>(includeInactive: true)
				where !(r is ParticleSystemRenderer)
				select r).ToArray();
			if (array.Length != 0)
			{
				Bounds bounds = array[0].bounds;
				Renderer[] array2 = array;
				foreach (Renderer renderer in array2)
				{
					bounds.Encapsulate(renderer.bounds);
				}
				float num2 = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
				Plugin.Instance.LoggerGarden("Scenery prefab " + prefabName + ": " + bounds.size.x.ToString("F1") + " x " + bounds.size.y.ToString("F1") + " x " + bounds.size.z.ToString("F1") + " m (scale " + scale + ")");
				if (num2 > 5f)
				{
					gameObject2.transform.localScale *= 5f / num2;
					Plugin.Instance.LoggerGarden("Scenery prefab " + prefabName + " was " + num2.ToString("F1") + " m: scaled down to 5 m.");
				}
			}
			return true;
		}
		UnityEngine.Object.Destroy(gameObject2);
		return false;
	}

	private static bool Refuse(GameObject root)
	{
		GameObject gameObject = BogStumps(root);
		if (!gameObject)
		{
			return false;
		}
		SettleStumps(root, gameObject);
		Color green = new Color(0.5f, 0.95f, 0.3f);
		List<GameObject> list = new List<GameObject> { gameObject };
		GameObject gameObject2 = Ribs(root, 1.47f, new Vector3(-1.25f, 0f, 0.1f), UnityEngine.Random.Range(0f, 360f));
		if ((bool)gameObject2)
		{
			Settle(root, gameObject2);
			list.Add(gameObject2);
		}
		if (FromPrefab(root, "Charred_Skull", 1f, Vector3.zero))
		{
			GameObject gameObject3 = Last(root);
			SetDown(root, gameObject3, new Vector3(-0.75f, 0f, -0.95f));
			Settle(root, gameObject3);
			list.Add(gameObject3);
		}
		List<GameObject> list2 = CryptBones(root);
		foreach (GameObject item in list2)
		{
			Settle(root, item);
		}
		list.AddRange(list2);
		if (FromPrefab(root, "BarkaBranch", 0.5f, Vector3.zero))
		{
			GameObject holder = Last(root);
			SetDown(root, holder, new Vector3(-0.5f, 0f, 1.45f));
			Settle(root, holder);
		}
		Vector3 at = StumpTop(root, gameObject, "BogWitch_Stump1") ?? new Vector3(0.1f, 0.66f, 0.35f);
		Necklace(root, at, 0.03f, 0.06f, green);
		Vector3 vector = StumpTop(root, gameObject, "BogWitch_Stump2") ?? new Vector3(-0.1f, 0.79f, -0.35f);
		PukeStain(root, vector + Vector3.up * 0.02f, 0.5f, onGround: false);
		PukeStain(root, new Vector3(0.15f, 0f, -1.35f), 1.2f, onGround: true);
		Rim(root, list, new Color(0.45f, 1f, 0.3f));
		return true;
	}

	private static void Necklace(GameObject root, Vector3 at, float lift, float ball, Color green)
	{
		GameObject gameObject = new GameObject("necklace");
		gameObject.transform.SetParent(root.transform, worldPositionStays: false);
		gameObject.transform.localPosition = at;
		if (FromPrefab(gameObject, "SilverNecklace", 1.3f, Vector3.up * lift))
		{
			GameObject gameObject2 = Last(gameObject);
			Tint(gameObject2, new Color(0.45f, 0.7f, 0.25f), new Color(0.12f, 0.3f, 0.05f));
			gameObject2.transform.localRotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
		}
		else
		{
			Part(gameObject, PrimitiveType.Sphere, Vector3.up * ball, new Vector3(0.3f, 0.12f, 0.3f), Vector3.zero, new Color(0.4f, 0.58f, 0.25f));
		}
		Glow(gameObject, green, Vector3.up * 0.4f, 4f, 0.7f);
		Beacon(gameObject, green, 1.6f, 4.5f, 0.32f);
	}

	private static GameObject Last(GameObject root)
	{
		return root.transform.GetChild(root.transform.childCount - 1).gameObject;
	}

	private static void FaceOpen(GameObject root, string what)
	{
		int mask = LayerMask.GetMask("piece", "static_solid", "Default", "Default_small", "terrain");
		Vector3 origin = root.transform.position + Vector3.up;
		float[] array = new float[16];
		for (int i = 0; i < 16; i++)
		{
			array[i] = (Physics.Raycast(origin, Quaternion.Euler(0f, (float)i * 360f / 16f, 0f) * Vector3.forward, out var hitInfo, 12f, mask, QueryTriggerInteraction.Ignore) ? hitInfo.distance : 12f);
		}
		int num = 0;
		float num2 = -1f;
		for (int j = 0; j < 16; j++)
		{
			float num3 = array[j] + 0.5f * (array[(j + 1) % 16] + array[(j + 16 - 1) % 16]);
			if (num3 > num2)
			{
				num2 = num3;
				num = j;
			}
		}
		root.transform.rotation = Quaternion.Euler(0f, (float)num * 360f / 16f, 0f);
		ImmersiveTrader.Plugin.Log.Check("Quest scenery " + what + ": its front is turned " + ((float)num * 360f / 16f).ToString("F0") + " degrees, to the most open side (" + array[num].ToString("F1") + " m free there, " + array[(num + 8) % 16].ToString("F1") + " m behind it).");
	}

	private static bool Box(GameObject thing, out Bounds b)
	{
		b = default;
		Renderer[] array = (from r in thing.GetComponentsInChildren<Renderer>(includeInactive: true)
			where !(r is ParticleSystemRenderer)
			select r).ToArray();
		if (array.Length == 0)
		{
			return false;
		}
		b = array[0].bounds;
		Renderer[] array2 = array;
		foreach (Renderer renderer in array2)
		{
			b.Encapsulate(renderer.bounds);
		}
		return true;
	}

	private static float GroundUnder(GameObject root, float x, float z)
	{
		float y = root.transform.position.y;
		if (ZoneSystem.instance == null)
		{
			return y;
		}
		float num = QuestGroundRing.OnTop(x, z);
		if (num > y + 3f)
		{
			num = QuestGroundRing.GroundAt(x, z);
		}
		return Mathf.Clamp(num, y - 3f, y + 3f);
	}

	private static Vector3 Lean(GameObject root, Vector3 p)
	{
		float num = GroundUnder(root, p.x + 0.25f, p.z) - GroundUnder(root, p.x - 0.25f, p.z);
		Vector3 normalized = new Vector3(z: (0f - (GroundUnder(root, p.x, p.z + 0.25f) - GroundUnder(root, p.x, p.z - 0.25f))) / 0.5f, x: (0f - num) / 0.5f, y: 1f).normalized;
		float num2 = Vector3.Angle(Vector3.up, normalized);
		if (!(num2 > 35f))
		{
			return normalized;
		}
		return Vector3.Slerp(Vector3.up, normalized, 35f / num2).normalized;
	}

	private static void Settle(GameObject root, GameObject holder)
	{
		if (Box(holder, out var b))
		{
			Vector3 vector = new Vector3(b.center.x, b.min.y, b.center.z);
			Quaternion quaternion = Quaternion.FromToRotation(Vector3.up, Lean(root, vector));
			Vector3 vector2 = new Vector3(vector.x, GroundUnder(root, vector.x, vector.z) + 0.02f, vector.z);
			Vector3 position = holder.transform.position;
			holder.transform.rotation = quaternion * holder.transform.rotation;
			holder.transform.position = vector2 + quaternion * (position - vector);
		}
	}

	private static void SettleStumps(GameObject root, GameObject stumps)
	{
		List<Transform> list = new List<Transform>();
		List<Transform> list2 = new List<Transform>();
		Dictionary<Transform, Bounds> box = new Dictionary<Transform, Bounds>();
		foreach (Transform item in stumps.transform)
		{
			if (Box(item.gameObject, out var b))
			{
				box[item] = b;
				if (Array.IndexOf(BogStumpNames, item.name) >= 0)
				{
					list.Add(item);
				}
				else
				{
					list2.Add(item);
				}
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		float num = list.Min((Transform t) => box[t].min.y);
		Dictionary<Transform, Transform> dictionary = new Dictionary<Transform, Transform>();
		foreach (Transform m in list2)
		{
			if (!(box[m].min.y <= num + 0.12f))
			{
				dictionary[m] = list.OrderBy((Transform t) => QuestObjectives.Flat(box[t].center, box[m].center)).First();
			}
		}
		foreach (Transform item2 in list)
		{
			Bounds bounds = box[item2];
			float num2 = Mathf.Max(bounds.extents.x, bounds.extents.z);
			float num3 = GroundUnder(root, bounds.center.x, bounds.center.z);
			for (int num4 = 0; num4 < 8; num4++)
			{
				float f = (float)num4 * MathF.PI / 4f;
				num3 = Mathf.Min(num3, GroundUnder(root, bounds.center.x + Mathf.Cos(f) * num2, bounds.center.z + Mathf.Sin(f) * num2));
			}
			Vector3 vector = Vector3.up * (num3 - bounds.min.y);
			item2.position += vector;
			foreach (KeyValuePair<Transform, Transform> item3 in dictionary)
			{
				if (item3.Value == item2)
				{
					item3.Key.position += vector;
				}
			}
		}
		int num5 = 0;
		foreach (Transform item4 in list2)
		{
			if (!dictionary.ContainsKey(item4))
			{
				Bounds bounds2 = box[item4];
				item4.position += Vector3.up * (GroundUnder(root, bounds2.center.x, bounds2.center.z) - 0.01f - bounds2.min.y);
				num5++;
			}
		}
		Plugin.Instance.LoggerGarden("Scenery Bog Witch stumps on the ground: " + list.Count + " stumps, " + dictionary.Count + " toadstools on them, " + num5 + " on the ground.");
	}

	private static void SetDown(GameObject root, GameObject holder, Vector3 at)
	{
		Renderer[] array = (from r in holder.GetComponentsInChildren<Renderer>(includeInactive: true)
			where !(r is ParticleSystemRenderer)
			select r).ToArray();
		if (array.Length != 0)
		{
			Bounds bounds = array[0].bounds;
			Renderer[] array2 = array;
			foreach (Renderer renderer in array2)
			{
				bounds.Encapsulate(renderer.bounds);
			}
			Vector3 position = root.transform.position;
			holder.transform.position += new Vector3(position.x + at.x - bounds.center.x, position.y + 0.02f - bounds.min.y, position.z + at.z - bounds.center.z);
		}
	}

	private static GameObject BogStumps(GameObject root)
	{
		try
		{
			ZoneSystem.ZoneLocation zoneLocation = ZoneManager.Instance.GetZoneLocation("BogWitch_Camp");
			if (zoneLocation == null)
			{
				return null;
			}
			zoneLocation.m_prefab.Load();
			GameObject asset = zoneLocation.m_prefab.Asset;
			if (!asset)
			{
				return null;
			}
			Transform transform = asset.transform.Find("Hut");
			if (!transform)
			{
				return null;
			}
			Transform transform2 = transform.Find(BogStumpNames[0]);
			Transform transform3 = transform.Find(BogStumpNames[1]);
			if (!transform2 || !transform3)
			{
				return null;
			}
			HashSet<string> hashSet = new HashSet<string>(BogStumpNames);
			int[] bogToadstools = BogToadstools;
			foreach (int num in bogToadstools)
			{
				hashSet.Add("bzerkermushroom (" + num + ")");
			}
			Vector3 vector = (transform2.position + transform3.position) * 0.5f;
			vector.y = Mathf.Min(transform2.position.y, transform3.position.y);
			Quaternion quaternion = Quaternion.Inverse(asset.transform.rotation);
			GameObject gameObject = new GameObject("model bog witch stumps");
			gameObject.transform.SetParent(root.transform, worldPositionStays: false);
			int num2 = 0;
			foreach (Transform item in transform)
			{
				if (hashSet.Contains(item.name))
				{
					GameObject gameObject2 = new GameObject(item.name);
					gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
					gameObject2.transform.localPosition = quaternion * (item.position - vector);
					gameObject2.transform.localRotation = quaternion * item.rotation;
					if (QuestItems.CopyMeshes(item.gameObject, gameObject2.transform, 1f))
					{
						num2++;
					}
					else
					{
						UnityEngine.Object.Destroy(gameObject2);
					}
				}
			}
			Plugin.Instance.LoggerGarden("Scenery Bog Witch stumps: " + num2 + " of " + hashSet.Count + " parts.");
			if (gameObject.transform.Find(BogStumpNames[0]) == null || gameObject.transform.Find(BogStumpNames[1]) == null)
			{
				UnityEngine.Object.Destroy(gameObject);
				return null;
			}
			return gameObject;
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Scenery Bog Witch stumps failed: " + ex.Message);
			return null;
		}
	}

	private static Vector3? StumpTop(GameObject root, GameObject stumps, string name)
	{
		foreach (Transform item in stumps.transform)
		{
			if (!item.name.StartsWith(name, StringComparison.Ordinal))
			{
				continue;
			}
			Renderer[] componentsInChildren = item.GetComponentsInChildren<Renderer>(includeInactive: true);
			if (componentsInChildren.Length != 0)
			{
				Bounds bounds = componentsInChildren[0].bounds;
				Renderer[] array = componentsInChildren;
				foreach (Renderer renderer in array)
				{
					bounds.Encapsulate(renderer.bounds);
				}
				return root.transform.InverseTransformPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
			}
		}
		return null;
	}

	private static List<GameObject> CryptBones(GameObject root)
	{
		List<GameObject> list = new List<GameObject>();
		GameObject gameObject = FindPrefab("Pickable_MeatPile");
		if (!gameObject)
		{
			return list;
		}
		Vector3[] array = new Vector3[2]
		{
			new Vector3(1.05f, 0f, -0.35f),
			new Vector3(1.2f, 0f, 0.75f)
		};
		MeshFilter[] componentsInChildren = gameObject.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if (list.Count >= array.Length)
			{
				break;
			}
			if (meshFilter.name.StartsWith("fi_vil_combs_props_bonepile", StringComparison.Ordinal) && (bool)meshFilter.sharedMesh)
			{
				MeshRenderer component = meshFilter.GetComponent<MeshRenderer>();
				if ((bool)component)
				{
					GameObject gameObject2 = new GameObject("crypt bones");
					gameObject2.transform.SetParent(root.transform, worldPositionStays: false);
					GameObject gameObject3 = new GameObject(meshFilter.name);
					gameObject3.transform.SetParent(gameObject2.transform, worldPositionStays: false);
					gameObject3.transform.localRotation = Quaternion.Inverse(gameObject.transform.rotation) * meshFilter.transform.rotation;
					gameObject3.transform.localScale = meshFilter.transform.lossyScale;
					gameObject3.AddComponent<MeshFilter>().sharedMesh = meshFilter.sharedMesh;
					gameObject3.AddComponent<MeshRenderer>().sharedMaterials = component.sharedMaterials;
					SetDown(root, gameObject2, array[list.Count]);
					list.Add(gameObject2);
				}
			}
		}
		return list;
	}

	private static void PukeStain(GameObject root, Vector3 at, float size, bool onGround)
	{
		GameObject gameObject = FindPrefab("fx_Puke");
		Transform transform = (gameObject ? gameObject.transform.Find("flow_global/blob_splat") : null);
		ParticleSystemRenderer particleSystemRenderer = (transform ? transform.GetComponent<ParticleSystemRenderer>() : null);
		if (!particleSystemRenderer || !particleSystemRenderer.sharedMaterial)
		{
			Plugin.Instance.LoggerGarden("Scenery: the game's fx_Puke (blob_splat) is missing, no vomit stain.");
			return;
		}
		if (!pukeStain)
		{
			pukeStain = new Material(particleSystemRenderer.sharedMaterial)
			{
				name = "IT puke stain"
			};
			if (pukeStain.HasProperty("_Cull"))
			{
				pukeStain.SetFloat("_Cull", 0f);
			}
		}
		Color a = new Color(0.2f, 0.08f, 0.0486f);
		Color b = new Color(0.0603f, 0.2f, 0.0508f);
		ParticleSystem component = transform.GetComponent<ParticleSystem>();
		if ((bool)component)
		{
			ParticleSystem.MinMaxGradient startColor = component.main.startColor;
			if (startColor.mode == ParticleSystemGradientMode.TwoColors)
			{
				a = startColor.colorMin;
				b = startColor.colorMax;
			}
		}
		Vector3 position = root.transform.position;
		System.Random random = new System.Random((Mathf.RoundToInt(position.x) * 73856093) ^ (Mathf.RoundToInt(position.z) * 19349663) ^ (onGround ? 17 : 29));
		Color color = Color.Lerp(a, b, (float)random.NextDouble());
		color.a = 1f;
		Quaternion quaternion = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
		Vector3 vector = root.transform.TransformPoint(at);
		if (onGround)
		{
			vector.y = GroundUnder(root, vector.x, vector.z) + 0.03f;
		}
		GameObject gameObject2 = new GameObject("puke stain");
		gameObject2.transform.SetParent(root.transform, worldPositionStays: false);
		gameObject2.transform.position = vector;
		gameObject2.transform.rotation = Quaternion.identity;
		int num = ((!onGround) ? 1 : 8);
		Vector3[] array = new Vector3[(num + 1) * (num + 1)];
		Vector2[] array2 = new Vector2[array.Length];
		Color[] array3 = new Color[array.Length];
		for (int i = 0; i <= num; i++)
		{
			for (int j = 0; j <= num; j++)
			{
				int num2 = i * (num + 1) + j;
				float num3 = (float)j / (float)num;
				float num4 = (float)i / (float)num;
				Vector3 vector2 = vector + quaternion * new Vector3((num3 - 0.5f) * size, 0f, (num4 - 0.5f) * size);
				if (onGround)
				{
					vector2.y = GroundUnder(root, vector2.x, vector2.z) + 0.03f;
				}
				array[num2] = vector2 - vector;
				array2[num2] = new Vector2(num3, num4);
				array3[num2] = color;
			}
		}
		int[] array4 = new int[num * num * 6];
		int num5 = 0;
		for (int k = 0; k < num; k++)
		{
			for (int l = 0; l < num; l++)
			{
				int num6 = k * (num + 1) + l;
				array4[num5++] = num6;
				array4[num5++] = num6 + num + 1;
				array4[num5++] = num6 + 1;
				array4[num5++] = num6 + 1;
				array4[num5++] = num6 + num + 1;
				array4[num5++] = num6 + num + 2;
			}
		}
		Mesh mesh = new Mesh
		{
			name = "IT puke stain",
			vertices = array,
			uv = array2,
			triangles = array4,
			colors = array3
		};
		mesh.RecalculateNormals();
		mesh.RecalculateTangents();
		mesh.RecalculateBounds();
		gameObject2.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer meshRenderer = gameObject2.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = pukeStain;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		Plugin.Instance.LoggerGarden("Scenery puke stain: " + size.ToString("F1", CultureInfo.InvariantCulture) + " m " + (onGround ? "on the ground" : "on the stump") + ".");
	}

	private static Material RimSource()
	{
		if ((bool)rimSource)
		{
			return rimSource;
		}
		string[][] array = new string[4][]
		{
			new string[2] { "TrophySurtling", "embers" },
			new string[2] { "Torch", "embers" },
			new string[2] { "SwordIronFire", "gnista" },
			new string[2] { "TorchMist", "gnista" }
		};
		foreach (string[] array2 in array)
		{
			GameObject gameObject = FindPrefab(array2[0]);
			if (!gameObject)
			{
				continue;
			}
			ParticleSystemRenderer[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystemRenderer>(includeInactive: true);
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				Material sharedMaterial = componentsInChildren[j].sharedMaterial;
				if ((bool)sharedMaterial && sharedMaterial.name.StartsWith(array2[1], StringComparison.Ordinal) && (bool)sharedMaterial.shader && sharedMaterial.shader.name == "Particles/Standard Unlit2")
				{
					rimSource = sharedMaterial;
					return sharedMaterial;
				}
			}
		}
		return null;
	}

	private static void Rim(GameObject root, List<GameObject> things, Color color, float[] widths = null, int queue = 0)
	{
		Material material = RimSource();
		if (!material)
		{
			Plugin.Instance.LoggerGarden("Scenery: no material of the game for the rim of light (Particles/Standard Unlit2), no rim.");
			return;
		}
		widths = widths ?? RimWidth;
		Material[] array = new Material[RimWidth.Length];
		for (int i = 0; i < array.Length; i++)
		{
			Material material2 = new Material(material)
			{
				name = "IT quest rim " + i
			};
			material2.DisableKeyword("_FADING_ON");
			material2.DisableKeyword("SOFTPARTICLES_ON");
			material2.DisableKeyword("_EMISSION");
			material2.DisableKeyword("_ALPHATEST_ON");
			material2.DisableKeyword("_ALPHAPREMULTIPLY_ON");
			material2.DisableKeyword("_ALPHAMODULATE_ON");
			material2.DisableKeyword("_COLOROVERLAY_ON");
			material2.DisableKeyword("_COLORCOLOR_ON");
			material2.DisableKeyword("_COLORADDSUBDIFF_ON");
			material2.EnableKeyword("_ALPHABLEND_ON");
			material2.SetFloat("_SoftParticlesEnabled", 0f);
			material2.SetFloat("_CameraFadingEnabled", 0f);
			material2.SetFloat("_Cull", 1f);
			material2.SetFloat("_ZWrite", 0f);
			material2.SetFloat("_BlendOp", 0f);
			material2.SetFloat("_SrcBlend", 5f);
			material2.SetFloat("_DstBlend", 10f);
			material2.SetTexture("_MainTex", Texture2D.whiteTexture);
			material2.SetColor("_Color", new Color(color.r, color.g, color.b, RimAlpha[i]));
			if (queue > 0)
			{
				material2.renderQueue = queue;
			}
			array[i] = material2;
		}
		QuestRim questRim = root.AddComponent<QuestRim>();
		int num = 0;
		foreach (GameObject thing in things)
		{
			MeshFilter[] componentsInChildren = thing.GetComponentsInChildren<MeshFilter>(includeInactive: true);
			foreach (MeshFilter meshFilter in componentsInChildren)
			{
				if (!meshFilter.sharedMesh || !meshFilter.GetComponent<MeshRenderer>())
				{
					continue;
				}
				num++;
				for (int k = 0; k < array.Length; k++)
				{
					Material[] sharedMaterials = Enumerable.Repeat(array[k], Mathf.Max(1, meshFilter.sharedMesh.subMeshCount)).ToArray();
					for (int l = 0; l < RimCopies[k]; l++)
					{
						GameObject gameObject = new GameObject("rim")
						{
							layer = meshFilter.gameObject.layer
						};
						gameObject.transform.SetParent(meshFilter.transform, worldPositionStays: false);
						gameObject.AddComponent<MeshFilter>().sharedMesh = meshFilter.sharedMesh;
						MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
						meshRenderer.sharedMaterials = sharedMaterials;
						meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
						meshRenderer.receiveShadows = false;
						meshRenderer.lightProbeUsage = LightProbeUsage.Off;
						meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
						float f = ((float)l + (float)(k % 2) * 0.5f) * MathF.PI * 2f / (float)RimCopies[k];
						questRim.Add(gameObject.transform, meshFilter.transform, new Vector2(Mathf.Cos(f), Mathf.Sin(f)) * widths[k]);
					}
				}
			}
		}
		Plugin.Instance.LoggerGarden("Scenery rim of light: " + num + " meshes.");
	}

	internal static void Glow(GameObject root, Color color, Vector3 at, float range = 3.2f, float intensity = 0.55f)
	{
		GameObject gameObject = new GameObject("glow");
		gameObject.transform.SetParent(root.transform, worldPositionStays: false);
		gameObject.transform.localPosition = at;
		Light light = gameObject.AddComponent<Light>();
		light.type = LightType.Point;
		light.color = color;
		light.range = range;
		light.intensity = intensity;
		light.shadows = LightShadows.None;
	}

	internal static void ItemGlow(GameObject root, Color color, float lift = 0.3f)
	{
		Glow(root, color, new Vector3(0f, lift, 0f), 3f, 0.4f);
		Beacon(root, color, 1.1f, 3.5f, 0.22f);
	}

	internal static float PrefabHeight(string prefabName, float fallback)
	{
		GameObject gameObject = FindPrefab(prefabName);
		if (!gameObject)
		{
			return fallback;
		}
		float num = float.MaxValue;
		float num2 = float.MinValue;
		MeshFilter[] componentsInChildren = gameObject.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			Mesh sharedMesh = meshFilter.sharedMesh;
			if ((bool)sharedMesh)
			{
				Bounds bounds = sharedMesh.bounds;
				for (int j = 0; j < 8; j++)
				{
					Vector3 position = bounds.center + Vector3.Scale(bounds.extents, new Vector3(((j & 1) == 0) ? (-1f) : 1f, ((j & 2) == 0) ? (-1f) : 1f, ((j & 4) == 0) ? (-1f) : 1f));
					float y = gameObject.transform.InverseTransformPoint(meshFilter.transform.TransformPoint(position)).y;
					num = Mathf.Min(num, y);
					num2 = Mathf.Max(num2, y);
				}
			}
		}
		float num3 = num2 - num;
		if (!(num3 > 0.02f) || !(num3 < 3f))
		{
			return fallback;
		}
		return num3;
	}

	internal static void Warm(GameObject root)
	{
		Renderer[] componentsInChildren = root.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer obj in componentsInChildren)
		{
			Material[] sharedMaterials = obj.sharedMaterials.Select((Material m) =>
			{
				if (!m)
				{
					return m;
				}
				Material material = new Material(m);
				if (material.HasProperty("_Color"))
				{
					material.SetColor("_Color", Color.Lerp(material.GetColor("_Color"), new Color(0.95f, 0.75f, 0.4f), 0.65f));
				}
				if (material.HasProperty("_EmissionColor"))
				{
					material.SetColor("_EmissionColor", new Color(0.55f, 0.38f, 0.14f));
				}
				return material;
			}).ToArray();
			obj.sharedMaterials = sharedMaterials;
		}
	}

	private static void Bottle(GameObject root, float top)
	{
		if (FromPrefab(root, "BarleyWine", 1.7f, new Vector3(0f, top, 0f)))
		{
			Tint(root.transform.GetChild(root.transform.childCount - 1).gameObject, Moonshine, MoonshineDeep);
		}
		else
		{
			Part(root, PrimitiveType.Cylinder, new Vector3(0f, top + 0.12f, 0f), new Vector3(0.12f, 0.14f, 0.12f), Vector3.zero, Moonshine);
		}
		Glow(root, Moonshine, new Vector3(0f, top + 0.35f, 0f), 3f, 0.5f);
	}

	internal static Texture2D Gild(Texture2D source, Color tint)
	{
		Color[] pixels = source.GetPixels();
		float num = 0f;
		int num2 = 0;
		Color[] array = pixels;
		for (int i = 0; i < array.Length; i++)
		{
			Color color = array[i];
			if (color.a > 0.5f)
			{
				num += color.r * 0.3f + color.g * 0.59f + color.b * 0.11f;
				num2++;
			}
		}
		float num3 = ((num2 > 0 && num > 0f) ? (0.62f * (float)num2 / num) : 1f);
		for (int j = 0; j < pixels.Length; j++)
		{
			Color color2 = pixels[j];
			float num4 = Mathf.Min(1.35f, (color2.r * 0.3f + color2.g * 0.59f + color2.b * 0.11f) * num3);
			pixels[j] = new Color(Mathf.Clamp01(num4 * tint.r), Mathf.Clamp01(num4 * tint.g), Mathf.Clamp01(num4 * tint.b), color2.a);
		}
		Texture2D texture2D = new Texture2D(source.width, source.height, TextureFormat.RGBA32, source.mipmapCount > 1);
		texture2D.name = "IT gilded " + source.name;
		texture2D.filterMode = source.filterMode;
		texture2D.wrapMode = source.wrapMode;
		texture2D.SetPixels(pixels);
		texture2D.Apply();
		return texture2D;
	}

	internal static void Gild(GameObject model, Color tint)
	{
		if (IconSizing.NoGpu)
		{
			return;
		}
		Renderer[] componentsInChildren = model.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer obj in componentsInChildren)
		{
			obj.sharedMaterials = obj.sharedMaterials.Select((Material m) =>
			{
				Texture2D texture2D = (m ? (m.mainTexture as Texture2D) : null);
				return (!texture2D || !texture2D.isReadable) ? m : new Material(m)
				{
					name = m.name + " gilded",
					mainTexture = Gild(texture2D, tint)
				};
			}).ToArray();
		}
	}

	internal static void Tint(GameObject root, Color tint, Color emission)
	{
		Renderer[] componentsInChildren = root.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			if (renderer is ParticleSystemRenderer)
			{
				continue;
			}
			Material[] sharedMaterials = renderer.sharedMaterials.Select((Material m) =>
			{
				if (!m)
				{
					return m;
				}
				Material material = new Material(m);
				if (material.HasProperty("_Color"))
				{
					material.SetColor("_Color", Color.Lerp(material.GetColor("_Color"), tint, 0.7f));
				}
				if (material.HasProperty("_EmissionColor"))
				{
					material.SetColor("_EmissionColor", emission);
				}
				return material;
			}).ToArray();
			renderer.sharedMaterials = sharedMaterials;
		}
		Light[] componentsInChildren2 = root.GetComponentsInChildren<Light>(includeInactive: true);
		foreach (Light obj in componentsInChildren2)
		{
			obj.color = Color.Lerp(obj.color, tint, 0.6f);
		}
	}

	internal static Sprite TearIcon(Sprite source)
	{
		if (IconSizing.NoGpu)
		{
			return source;
		}
		try
		{
			Rect textureRect = source.textureRect;
			int num = (int)textureRect.width;
			int num2 = (int)textureRect.height;
			RenderTexture temporary = RenderTexture.GetTemporary(source.texture.width, source.texture.height, 0, RenderTextureFormat.ARGB32);
			Graphics.Blit(source.texture, temporary);
			RenderTexture active = RenderTexture.active;
			RenderTexture.active = temporary;
			Texture2D texture2D = new Texture2D(num, num2, TextureFormat.RGBA32, mipChain: false);
			texture2D.ReadPixels(new Rect(textureRect.x, textureRect.y, num, num2), 0, 0);
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
			Color[] pixels = texture2D.GetPixels();
			bool[] array = new bool[pixels.Length];
			int num3 = num;
			int num4 = 0;
			int num5 = num2;
			int num6 = 0;
			for (int i = 0; i < num2; i++)
			{
				for (int j = 0; j < num; j++)
				{
					if (array[i * num + j] = pixels[i * num + j].a > 0.12f)
					{
						num3 = Mathf.Min(num3, j);
						num4 = Mathf.Max(num4, j);
						num5 = Mathf.Min(num5, i);
						num6 = Mathf.Max(num6, i);
					}
				}
			}
			if (num4 <= num3 || num6 <= num5)
			{
				return source;
			}
			float num7 = num4 - num3;
			float num8 = num6 - num5;
			System.Random random = new System.Random(23);
			List<Vector3> list = new List<Vector3>();
			for (int k = 0; k < 4; k++)
			{
				list.Add(new Vector3((float)num3 + num7 * (0.25f + 0.5f * (float)random.NextDouble()), (float)num5 + num8 * (0.25f + 0.5f * (float)random.NextDouble()), num7 * (0.06f + 0.07f * (float)random.NextDouble())));
			}
			Vector2 a = new Vector2((float)num3 + num7 * 0.78f, num5);
			Vector2 b = new Vector2((float)num3 + num7 * 0.55f, (float)num5 + num8 * 0.5f);
			Vector2 a2 = new Vector2(num3, (float)num5 + num8 * 0.35f);
			Vector2 b2 = new Vector2((float)num3 + num7 * 0.42f, (float)num5 + num8 * 0.46f);
			float num9 = Mathf.Max(1.2f, num7 * 0.03f);
			Color[] array2 = (Color[])pixels.Clone();
			for (int l = 0; l < num2; l++)
			{
				for (int m = 0; m < num; m++)
				{
					int num10 = l * num + m;
					if (!array[num10])
					{
						continue;
					}
					bool flag = false;
					Vector2 vector = new Vector2(m, l);
					foreach (Vector3 item in list)
					{
						if (Vector2.Distance(vector, new Vector2(item.x, item.y)) < item.z)
						{
							flag = true;
							break;
						}
					}
					if (!flag && (DistSeg(vector, a, b) < num9 || DistSeg(vector, a2, b2) < num9))
					{
						flag = true;
					}
					if (!flag)
					{
						int num11 = int.MaxValue;
						for (int n = -3; n <= 3; n++)
						{
							if (num11 <= 1)
							{
								break;
							}
							for (int num12 = -3; num12 <= 3; num12++)
							{
								int num13 = m + num12;
								int num14 = l + n;
								if (num13 < 0 || num14 < 0 || num13 >= num || num14 >= num2 || !array[num14 * num + num13])
								{
									num11 = Mathf.Min(num11, Mathf.Max(Mathf.Abs(num12), Mathf.Abs(n)));
								}
							}
						}
						float num15 = Hash(m, l);
						if (num11 <= 1 && num15 < 0.55f)
						{
							flag = true;
						}
						else if (num11 == 2 && num15 < 0.3f)
						{
							flag = true;
						}
						else if (num11 == 3 && num15 < 0.12f)
						{
							flag = true;
						}
					}
					if (flag)
					{
						Color color = array2[num10];
						color.a = 0f;
						array2[num10] = color;
					}
				}
			}
			texture2D.SetPixels(array2);
			texture2D.Apply();
			return Sprite.Create(texture2D, new Rect(0f, 0f, num, num2), new Vector2(0.5f, 0.5f), source.pixelsPerUnit);
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Torn hide icon failed: " + ex.Message);
			return source;
		}
		static float DistSeg(Vector2 p, Vector2 vector4, Vector2 vector3)
		{
			Vector2 vector2 = vector3 - vector4;
			float num16 = Mathf.Clamp01(Vector2.Dot(p - vector4, vector2) / vector2.sqrMagnitude);
			return (p - (vector4 + vector2 * num16)).magnitude;
		}
		static float Hash(int x, int y)
		{
			int num16 = (x * 73856093) ^ (y * 19349663);
			return (float)(uint)(((num16 ^ (num16 >>> 13)) * 1274126177) & 0xFFFF) / 65535f;
		}
	}

	internal static Sprite TintIcon(Sprite source, Color tint)
	{
		if (IconSizing.NoGpu)
		{
			return source;
		}
		try
		{
			Rect textureRect = source.textureRect;
			int num = (int)textureRect.width;
			int num2 = (int)textureRect.height;
			RenderTexture temporary = RenderTexture.GetTemporary(source.texture.width, source.texture.height, 0, RenderTextureFormat.ARGB32);
			Graphics.Blit(source.texture, temporary);
			RenderTexture active = RenderTexture.active;
			RenderTexture.active = temporary;
			Texture2D texture2D = new Texture2D(num, num2, TextureFormat.RGBA32, mipChain: false);
			texture2D.ReadPixels(new Rect(textureRect.x, textureRect.y, num, num2), 0, 0);
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
			Color[] pixels = texture2D.GetPixels();
			for (int i = 0; i < pixels.Length; i++)
			{
				Color color = pixels[i];
				if (!(color.a < 0.02f))
				{
					float num3 = color.r * 0.3f + color.g * 0.59f + color.b * 0.11f;
					pixels[i] = new Color(Mathf.Min(1f, num3 * 1.25f * tint.r + 0.04f), Mathf.Min(1f, num3 * 1.25f * tint.g + 0.04f), Mathf.Min(1f, num3 * 1.25f * tint.b + 0.02f), color.a);
				}
			}
			texture2D.SetPixels(pixels);
			texture2D.Apply();
			return Sprite.Create(texture2D, new Rect(0f, 0f, num, num2), new Vector2(0.5f, 0.5f), source.pixelsPerUnit);
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest icon tint failed: " + ex.Message);
			return source;
		}
	}

	internal static Sprite WarmIcon(Sprite source)
	{
		if (IconSizing.NoGpu)
		{
			return source;
		}
		try
		{
			Rect textureRect = source.textureRect;
			int num = (int)textureRect.width;
			int num2 = (int)textureRect.height;
			RenderTexture temporary = RenderTexture.GetTemporary(source.texture.width, source.texture.height, 0, RenderTextureFormat.ARGB32);
			Graphics.Blit(source.texture, temporary);
			RenderTexture active = RenderTexture.active;
			RenderTexture.active = temporary;
			Texture2D texture2D = new Texture2D(num, num2, TextureFormat.RGBA32, mipChain: false);
			texture2D.ReadPixels(new Rect(textureRect.x, textureRect.y, num, num2), 0, 0);
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
			Color[] pixels = texture2D.GetPixels();
			for (int i = 0; i < pixels.Length; i++)
			{
				Color color = pixels[i];
				if (!(color.a < 0.02f))
				{
					float num3 = color.r * 0.3f + color.g * 0.59f + color.b * 0.11f;
					pixels[i] = new Color(Mathf.Min(1f, num3 * 1.15f + 0.05f), Mathf.Min(1f, num3 * 0.9f + 0.03f), num3 * 0.5f, color.a);
				}
			}
			texture2D.SetPixels(pixels);
			texture2D.Apply();
			return Sprite.Create(texture2D, new Rect(0f, 0f, num, num2), new Vector2(0.5f, 0.5f), source.pixelsPerUnit);
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest icon tint failed: " + ex.Message);
			return source;
		}
	}

	private static Texture2D BurlapTexture()
	{
		Texture2D texture2D = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: true)
		{
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Bilinear
		};
		for (int i = 0; i < 128; i++)
		{
			for (int j = 0; j < 128; j++)
			{
				float num = (((j / 3 + i / 3) % 2 == 0) ? 1f : 0.86f);
				float num2 = ((j % 3 == 0 || i % 3 == 0) ? 0.92f : 1f);
				float num3 = 0.88f + 0.22f * Mathf.PerlinNoise((float)j * 0.045f, (float)i * 0.045f) + 0.1f * Mathf.PerlinNoise((float)j * 0.2f, (float)i * 0.2f);
				float num4 = ((Mathf.PerlinNoise((float)j * 0.03f + 40f, (float)i * 0.03f + 40f) > 0.72f) ? 0.78f : 1f);
				float num5 = num * num2 * num3 * num4;
				texture2D.SetPixel(j, i, new Color(0.8f * num5, 0.64f * num5, 0.4f * num5, 1f));
			}
		}
		texture2D.Apply();
		return texture2D;
	}

	private static Mesh BuildSackMesh()
	{
		List<Vector3> list = new List<Vector3>();
		List<Vector2> list2 = new List<Vector2>();
		List<int> list3 = new List<int>();
		Func<float, float> func = (float u) =>
		{
			if (u <= 0.62f)
			{
				return 0.5f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(u / 0.62f) * MathF.PI * 0.5f), 0.75f);
			}
			if (u <= 0.8f)
			{
				float num15 = (u - 0.62f) / 0.18f;
				return Mathf.Lerp(0.5f, 0.105f, 0.5f - 0.5f * Mathf.Cos(num15 * MathF.PI));
			}
			float num16 = (u - 0.8f) / 0.2f;
			return Mathf.Lerp(0.105f, 0.23f, num16 * num16);
		};
		for (int num = 0; num <= 34; num++)
		{
			float num2 = (float)num / 34f;
			float num3 = func(num2);
			for (int num4 = 0; num4 <= 44; num4++)
			{
				float num5 = (float)num4 / 44f * MathF.PI * 2f;
				float num6 = 1f + 0.05f * Mathf.Sin(num5 * 5f + num2 * 6f) + 0.035f * Mathf.Sin(num5 * 9f - num2 * 11f) + 0.06f * (Mathf.PerlinNoise(num2 * 5f, num5 * 1.4f) - 0.5f);
				float num7 = ((num2 < 0.62f) ? (1f + 0.05f * Mathf.Sin(num5 + 0.5f)) : 1f);
				float num8 = num3 * num6 * num7 * ((num2 > 0.8f) ? (1f + 0.15f * Mathf.Sin(num5 * 7f + num2 * 30f)) : 1f);
				list.Add(new Vector3(Mathf.Cos(num5) * num8, num2, Mathf.Sin(num5) * num8));
				list2.Add(new Vector2((float)num4 / 44f * 2f, num2 * 2f));
			}
		}
		for (int num9 = 0; num9 < 34; num9++)
		{
			for (int num10 = 0; num10 < 44; num10++)
			{
				int num11 = num9 * 45 + num10;
				int num12 = num11 + 44 + 1;
				list3.Add(num11);
				list3.Add(num12);
				list3.Add(num11 + 1);
				list3.Add(num11 + 1);
				list3.Add(num12);
				list3.Add(num12 + 1);
			}
		}
		int count = list.Count;
		list.Add(new Vector3(0f, 0.96f, 0f));
		list2.Add(new Vector2(0.5f, 1.9f));
		int num13 = 1530;
		for (int num14 = 0; num14 < 44; num14++)
		{
			list3.Add(count);
			list3.Add(num13 + num14 + 1);
			list3.Add(num13 + num14);
		}
		Mesh mesh = new Mesh();
		mesh.name = "IT sack";
		mesh.SetVertices(list);
		mesh.SetUVs(0, list2);
		mesh.SetTriangles(list3, 0);
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
		return mesh;
	}

	private static void Tube(List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> path, float radius, int sides)
	{
		int count = v.Count;
		for (int i = 0; i < path.Count; i++)
		{
			Vector3 normalized = ((i < path.Count - 1) ? (path[i + 1] - path[i]) : (path[i] - path[i - 1])).normalized;
			Vector3 vector = Vector3.Cross(normalized, Vector3.up);
			if (vector.sqrMagnitude < 0.01f)
			{
				vector = Vector3.Cross(normalized, Vector3.right);
			}
			vector.Normalize();
			Vector3 vector2 = Vector3.Cross(vector, normalized);
			float num = ((i == path.Count - 1) ? 0.55f : 1f);
			for (int j = 0; j <= sides; j++)
			{
				float f = (float)j / (float)sides * MathF.PI * 2f;
				v.Add(path[i] + (vector * Mathf.Cos(f) + vector2 * Mathf.Sin(f)) * radius * num);
				uv.Add(new Vector2((float)j / (float)sides, (float)i * 0.3f));
			}
		}
		for (int k = 0; k < path.Count - 1; k++)
		{
			for (int l = 0; l < sides; l++)
			{
				int num2 = count + k * (sides + 1) + l;
				int num3 = num2 + sides + 1;
				t.Add(num2);
				t.Add(num3);
				t.Add(num2 + 1);
				t.Add(num2 + 1);
				t.Add(num3);
				t.Add(num3 + 1);
			}
		}
	}

	private static Mesh BuildRopeMesh()
	{
		List<Vector3> list = new List<Vector3>();
		List<int> list2 = new List<int>();
		List<Vector2> list3 = new List<Vector2>();
		for (int i = 0; i < 2; i++)
		{
			List<Vector3> list4 = new List<Vector3>();
			float num = 0.745f + (float)i * 0.035f;
			float num2 = 0.142f - (float)i * 0.004f;
			for (int j = 0; j <= 24; j++)
			{
				float num3 = (float)j / 24f * MathF.PI * 2f;
				list4.Add(new Vector3(Mathf.Cos(num3) * num2, num + 0.006f * Mathf.Sin(num3 * 2f), Mathf.Sin(num3) * num2));
			}
			Tube(list, list2, list3, list4, 0.022f, 6);
		}
		Vector3 vector = new Vector3(0f, 0.76f, 0.15f);
		Tube(list, list2, list3, new List<Vector3>
		{
			vector + new Vector3(-0.03f, 0.02f, 0f),
			vector + new Vector3(0.03f, -0.02f, 0.015f),
			vector + new Vector3(0f, 0.03f, 0.02f)
		}, 0.035f, 6);
		Tube(list, list2, list3, new List<Vector3>
		{
			vector,
			vector + new Vector3(0.04f, -0.1f, 0.06f),
			vector + new Vector3(0.12f, -0.2f, 0.13f),
			vector + new Vector3(0.14f, -0.3f, 0.2f),
			vector + new Vector3(0.2f, -0.36f, 0.24f)
		}, 0.017f, 5);
		Tube(list, list2, list3, new List<Vector3>
		{
			vector,
			vector + new Vector3(-0.05f, -0.09f, 0.07f),
			vector + new Vector3(-0.1f, -0.2f, 0.1f),
			vector + new Vector3(-0.2f, -0.27f, 0.16f),
			vector + new Vector3(-0.22f, -0.37f, 0.19f)
		}, 0.017f, 5);
		Mesh mesh = new Mesh();
		mesh.name = "IT sack rope";
		mesh.SetVertices(list);
		mesh.SetUVs(0, list3);
		mesh.SetTriangles(list2, 0);
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
		return mesh;
	}

	internal static void Sack(GameObject root, Vector3 at, float scale)
	{
		if (sackMesh == null)
		{
			sackMesh = BuildSackMesh();
			ropeMesh = BuildRopeMesh();
			Shader shader = Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
			sackMat = new Material(shader)
			{
				mainTexture = BurlapTexture(),
				color = Color.white
			};
			if (sackMat.HasProperty("_Glossiness"))
			{
				sackMat.SetFloat("_Glossiness", 0.04f);
			}
			if (sackMat.HasProperty("_Metallic"))
			{
				sackMat.SetFloat("_Metallic", 0f);
			}
			ropeMat = new Material(shader)
			{
				color = new Color(0.42f, 0.29f, 0.15f)
			};
			if (ropeMat.HasProperty("_Glossiness"))
			{
				ropeMat.SetFloat("_Glossiness", 0.1f);
			}
		}
		GameObject gameObject = new GameObject("sack");
		gameObject.transform.SetParent(root.transform, worldPositionStays: false);
		gameObject.transform.localPosition = at;
		gameObject.transform.localScale = Vector3.one * scale;
		gameObject.transform.localRotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(-4f, 4f));
		gameObject.AddComponent<MeshFilter>().sharedMesh = sackMesh;
		gameObject.AddComponent<MeshRenderer>().sharedMaterial = sackMat;
		GameObject gameObject2 = new GameObject("rope");
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.AddComponent<MeshFilter>().sharedMesh = ropeMesh;
		gameObject2.AddComponent<MeshRenderer>().sharedMaterial = ropeMat;
	}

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
			gameObject = new GameObject("IT icon model");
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
			gameObject2 = new GameObject("IT icon camera");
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
			gameObject3 = new GameObject("IT icon key");
			Light light = gameObject3.AddComponent<Light>();
			light.type = LightType.Directional;
			light.cullingMask = 1073741824;
			light.color = new Color(1f, 0.93f, 0.82f);
			light.intensity = 1.15f;
			gameObject3.transform.rotation = Quaternion.Euler(40f, yaw - 35f, 0f);
			gameObject4 = new GameObject("IT icon fill");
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
			Plugin.Instance.LoggerGarden("Quest icon render failed: " + ex.Message);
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

	private static Texture2D BannerTexture()
	{
		Texture2D texture2D = new Texture2D(128, 192, TextureFormat.RGBA32, mipChain: true)
		{
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Bilinear
		};
		for (int i = 0; i < 192; i++)
		{
			for (int j = 0; j < 128; j++)
			{
				float num = (float)j / 127f;
				float num2 = 1f - (float)i / 191f;
				float num3 = (((j / 2 + i / 2) % 2 == 0) ? 1f : 0.9f);
				float num4 = 0.82f + 0.3f * Mathf.PerlinNoise((float)j * 0.05f, (float)i * 0.05f) + 0.12f * Mathf.PerlinNoise((float)j * 0.22f, (float)i * 0.22f);
				float num5 = ((Mathf.PerlinNoise((float)j * 0.035f + 9f, (float)i * 0.035f + 9f) > 0.68f) ? 0.72f : 1f);
				float num6 = 1f - 0.35f * Mathf.Pow(1f - num2, 3f) * Mathf.PerlinNoise((float)j * 0.12f, (float)i * 0.12f);
				float num7 = num3 * num4 * num5 * num6;
				Color color = new Color(0.66f * num7, 0.07f * num7, 0.06f * num7, 1f);
				bool num8 = num < 0.075f || num > 0.925f || num2 > 0.965f || num2 < 0.03f;
				bool flag = (num > 0.105f && num < 0.12f) || (num > 0.88f && num < 0.895f) || (num2 > 0.935f && num2 < 0.95f);
				if (num8)
				{
					color = new Color(0.82f * num7, 0.62f * num7, 0.2f * num7, 1f);
				}
				else if (flag)
				{
					color = new Color(0.2f * num7, 0.03f * num7, 0.03f * num7, 1f);
				}
				float num9 = (num - 0.5f) * 128f;
				float num10 = (num2 - 0.5f) * 192f;
				float num11 = Mathf.Sqrt(num9 * num9 + num10 * num10);
				bool flag2 = Mathf.Abs(num11 - 30f) < 2.6f;
				float num12 = Mathf.Abs(num9 - num10) / 1.414f;
				float num13 = Mathf.Abs(num9 + num10) / 1.414f;
				bool flag3 = ((num12 < 2.2f || num13 < 2.2f) && num11 < 27f) || num11 < 6f || ((!(Mathf.Abs(num9) < 2f) || !(Mathf.Abs(num10) < 22f) || !(Mathf.Abs(num10) > -1f)) && false);
				bool num14 = Mathf.Abs(num9 - num10) < 1.5f && num11 > 15f && num11 < 17f;
				if (flag2 | flag3)
				{
					color = new Color(0.9f * num7, 0.84f * num7, 0.7f * num7, 1f);
				}
				if (num14)
				{
					color = new Color(0.9f * num7, 0.84f * num7, 0.7f * num7, 1f);
				}
				texture2D.SetPixel(j, i, color);
			}
		}
		texture2D.Apply();
		return texture2D;
	}

	private static Mesh BuildClothMesh(float w, float h)
	{
		List<Vector3> list = new List<Vector3>();
		List<Vector2> list2 = new List<Vector2>();
		for (int i = 0; i <= 26; i++)
		{
			for (int j = 0; j <= 14; j++)
			{
				float num = (float)j / 14f;
				float num2 = (float)i / 26f;
				float num3 = 0.3f * h * (1f - Mathf.Abs(2f * num - 1f));
				float num4 = ((num2 > 0.85f) ? ((Mathf.PerlinNoise(num * 9f, 3f) - 0.4f) * 0.07f * ((num2 - 0.85f) / 0.15f)) : 0f);
				float y = (0f - num2) * (h - num3 * num2) + num4 * h;
				float x = (num - 0.5f) * w * (1f - 0.04f * num2);
				float z = (0.035f * Mathf.Sin(num2 * 7f + num * 4f) + 0.025f * Mathf.Sin(num * 11f + num2 * 3f)) * (0.3f + num2);
				list.Add(new Vector3(x, y, z));
				list2.Add(new Vector2(num, 1f - num2));
			}
		}
		List<Vector3> list3 = new List<Vector3>(list);
		list3.AddRange(list);
		List<Vector2> list4 = new List<Vector2>(list2);
		list4.AddRange(list2);
		List<int> list5 = new List<int>();
		int num5 = 15;
		int count = list.Count;
		for (int k = 0; k < 26; k++)
		{
			for (int l = 0; l < 14; l++)
			{
				int num6 = k * num5 + l;
				int num7 = num6 + 1;
				int num8 = num6 + num5;
				int num9 = num8 + 1;
				list5.Add(num6);
				list5.Add(num7);
				list5.Add(num8);
				list5.Add(num7);
				list5.Add(num9);
				list5.Add(num8);
				list5.Add(count + num6);
				list5.Add(count + num8);
				list5.Add(count + num7);
				list5.Add(count + num7);
				list5.Add(count + num8);
				list5.Add(count + num9);
			}
		}
		Mesh mesh = new Mesh();
		mesh.name = "IT cloth";
		mesh.SetVertices(list3);
		mesh.SetUVs(0, list4);
		mesh.SetTriangles(list5, 0);
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
		return mesh;
	}

	internal static GameObject Cloth(GameObject root, Vector3 at, float w, float h)
	{
		if (clothMat == null)
		{
			clothMat = new Material(Shader.Find("Standard") ?? Shader.Find("Sprites/Default"))
			{
				mainTexture = BannerTexture(),
				color = Color.white
			};
			if (clothMat.HasProperty("_Glossiness"))
			{
				clothMat.SetFloat("_Glossiness", 0.03f);
			}
			if (clothMat.HasProperty("_Metallic"))
			{
				clothMat.SetFloat("_Metallic", 0f);
			}
		}
		GameObject gameObject = new GameObject("cloth");
		gameObject.transform.SetParent(root.transform, worldPositionStays: false);
		gameObject.transform.localPosition = at;
		gameObject.AddComponent<MeshFilter>().sharedMesh = BuildClothMesh(w, h);
		gameObject.AddComponent<MeshRenderer>().sharedMaterial = clothMat;
		return gameObject;
	}

	internal static void Banner(GameObject root, Vector3 at, float scale)
	{
		GameObject gameObject = new GameObject("war banner");
		gameObject.transform.SetParent(root.transform, worldPositionStays: false);
		gameObject.transform.localPosition = at;
		gameObject.transform.localScale = Vector3.one * scale;
		Color color = new Color(0.2f, 0.13f, 0.08f);
		Color color2 = new Color(0.16f, 0.16f, 0.17f);
		Color color3 = new Color(0.7f, 0.55f, 0.2f);
		Part(gameObject, PrimitiveType.Cylinder, new Vector3(0f, 1.15f, 0f), new Vector3(0.07f, 1.15f, 0.07f), Vector3.zero, color);
		Part(gameObject, PrimitiveType.Cylinder, new Vector3(0f, 2.02f, 0f), new Vector3(0.05f, 0.56f, 0.05f), new Vector3(0f, 0f, 90f), color);
		Part(gameObject, PrimitiveType.Sphere, new Vector3(-0.58f, 2.02f, 0f), new Vector3(0.09f, 0.09f, 0.09f), Vector3.zero, color2);
		Part(gameObject, PrimitiveType.Sphere, new Vector3(0.58f, 2.02f, 0f), new Vector3(0.09f, 0.09f, 0.09f), Vector3.zero, color2);
		Part(gameObject, PrimitiveType.Sphere, new Vector3(0f, 2.34f, 0f), new Vector3(0.11f, 0.11f, 0.11f), Vector3.zero, color2);
		Part(gameObject, PrimitiveType.Cylinder, new Vector3(0f, 2.5f, 0f), new Vector3(0.025f, 0.14f, 0.025f), Vector3.zero, color2);
		Part(gameObject, PrimitiveType.Cylinder, new Vector3(0f, 2.2f, 0f), new Vector3(0.09f, 0.025f, 0.09f), Vector3.zero, color3);
		for (int i = -1; i <= 1; i += 2)
		{
			Part(gameObject, PrimitiveType.Cylinder, new Vector3((float)i * 0.5f, 1.93f, 0f), new Vector3(0.015f, 0.09f, 0.015f), Vector3.zero, color3);
			Part(gameObject, PrimitiveType.Sphere, new Vector3((float)i * 0.5f, 1.82f, 0f), new Vector3(0.045f, 0.06f, 0.045f), Vector3.zero, color3);
		}
		Cloth(gameObject, new Vector3(0f, 2f, 0.045f), 0.95f, 1.45f);
	}

	internal static void Beacon(GameObject root, Color color, float height, float range, float strength = 1f)
	{
		if (haloTex == null)
		{
			haloTex = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false)
			{
				wrapMode = TextureWrapMode.Clamp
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
				wrapMode = TextureWrapMode.Clamp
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
		QuestBeacon pulse;
		GameObject holder;
		if (!(shader == null))
		{
			pulse = root.AddComponent<QuestBeacon>();
			pulse.Phase = UnityEngine.Random.value * 6f;
			holder = new GameObject("beacon up");
			holder.transform.SetParent(root.transform, worldPositionStays: false);
			pulse.Up = holder.transform;
			for (int m = 0; m < 2; m++)
			{
				Quad(beamTex, new Vector3(0f, height * 0.5f, 0f), new Vector3(0f, (float)m * 90f, 0f), new Vector3(1.1f, height, 1f), 0.55f * strength);
			}
			for (int n = 0; n < 3; n++)
			{
				Quad(haloTex, new Vector3(0f, 0.55f, 0f), new Vector3((n == 2) ? 90f : 0f, (n == 1) ? 90f : 0f, 0f), new Vector3(2.4f, 2.4f, 1f), 0.7f * strength);
			}
			GameObject gameObject = new GameObject("beacon light");
			gameObject.transform.SetParent(holder.transform, worldPositionStays: false);
			gameObject.transform.localPosition = new Vector3(0f, 0.9f, 0f);
			Light light = gameObject.AddComponent<Light>();
			light.type = LightType.Point;
			light.color = color;
			light.range = range;
			light.intensity = 2.2f * strength;
			pulse.Base = 2.2f * strength;
			light.shadows = LightShadows.None;
			pulse.Lamp = light;
		}
		GameObject Quad(Texture2D tex, Vector3 at, Vector3 euler, Vector3 scale, float alpha)
		{
			GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Quad);
			UnityEngine.Object.DestroyImmediate(gameObject2.GetComponent<Collider>());
			gameObject2.transform.SetParent(holder.transform, worldPositionStays: false);
			gameObject2.transform.localPosition = at;
			gameObject2.transform.localEulerAngles = euler;
			gameObject2.transform.localScale = scale;
			Material material = new Material(shader)
			{
				mainTexture = tex,
				color = new Color(color.r, color.g, color.b, alpha)
			};
			gameObject2.GetComponent<Renderer>().sharedMaterial = material;
			pulse.Add(material, material.color);
			return gameObject2;
		}
	}

	private static bool BloodVfx(GameObject root, float radius, int count)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = (instance ? instance.GetPrefab("vfx_BloodHit") : null);
		if (!gameObject)
		{
			return false;
		}
		bool result = false;
		for (int i = 0; i < count; i++)
		{
			Vector2 vector = UnityEngine.Random.insideUnitCircle * radius;
			ZNetView.m_forceDisableInit = true;
			GameObject go;
			try
			{
				go = UnityEngine.Object.Instantiate(gameObject, root.transform);
			}
			finally
			{
				ZNetView.m_forceDisableInit = false;
			}
			go.transform.localPosition = new Vector3(vector.x, 0.06f, vector.y);
			go.transform.localRotation = Quaternion.Euler(-90f, UnityEngine.Random.Range(0f, 360f), 0f);
			Transform[] array = (from x in go.GetComponentsInChildren<Transform>(includeInactive: true)
				where x != go.transform && (x.name.StartsWith("wetsplsh") || x.name.StartsWith("skinflakes") || x.name.StartsWith("blob_splat"))
				select x).ToArray();
			for (int num = 0; num < array.Length; num++)
			{
				UnityEngine.Object.Destroy(array[num].gameObject);
			}
			Component[] array2 = (from x in go.GetComponentsInChildren<Component>(includeInactive: true)
				where x is MonoBehaviour || x.GetType().Name == "AudioSource" || x is Light
				select x).ToArray();
			for (int num = 0; num < array2.Length; num++)
			{
				UnityEngine.Object.Destroy(array2[num]);
			}
			ParticleSystem[] componentsInChildren = go.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			foreach (ParticleSystem obj in componentsInChildren)
			{
				ParticleSystem.MainModule main = obj.main;
				main.loop = false;
				main.stopAction = ParticleSystemStopAction.None;
				obj.Clear();
				obj.Play();
				result = true;
			}
			go.AddComponent<RnrBloodReplay>();
		}
		return result;
	}

	private static GameObject PieceState(GameObject root, string prefabName, string state, Vector3 pos, Vector3 euler, float fit = 0f)
	{
		GameObject gameObject = FindPrefab(prefabName);
		if (!gameObject)
		{
			return null;
		}
		Transform transform = null;
		foreach (Transform item in gameObject.transform)
		{
			if (string.Equals(item.name, state, StringComparison.OrdinalIgnoreCase))
			{
				transform = item;
				break;
			}
		}
		if (transform == null)
		{
			Plugin.Instance.LoggerGarden("Scenery piece " + prefabName + ": no child '" + state + "'");
			return null;
		}
		GameObject gameObject2 = new GameObject("piece " + prefabName + " " + state);
		gameObject2.transform.SetParent(root.transform, worldPositionStays: false);
		if (!QuestItems.CopyMeshes(transform.gameObject, gameObject2.transform, 1f))
		{
			UnityEngine.Object.Destroy(gameObject2);
			Plugin.Instance.LoggerGarden("Scenery piece " + prefabName + "/" + state + ": no meshes");
			return null;
		}
		gameObject2.transform.localPosition = Vector3.zero;
		gameObject2.transform.localRotation = Quaternion.identity;
		Renderer[] array = (from r in gameObject2.GetComponentsInChildren<Renderer>(includeInactive: true)
			where !(r is ParticleSystemRenderer)
			select r).ToArray();
		if (array.Length != 0)
		{
			Bounds bounds = array[0].bounds;
			Renderer[] array2 = array;
			foreach (Renderer renderer in array2)
			{
				bounds.Encapsulate(renderer.bounds);
			}
			float num2 = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
			Plugin.Instance.LoggerGarden("Scenery piece " + prefabName + "/" + state + ": " + bounds.size.x.ToString("F2") + " x " + bounds.size.y.ToString("F2") + " x " + bounds.size.z.ToString("F2") + " m");
			if (fit > 0f && num2 > 0.01f)
			{
				gameObject2.transform.localScale = Vector3.one * (fit / num2);
			}
			else if (num2 > 5f)
			{
				gameObject2.transform.localScale = Vector3.one * (5f / num2);
			}
		}
		gameObject2.transform.localPosition = pos;
		gameObject2.transform.localEulerAngles = euler;
		return gameObject2;
	}

	private static GameObject Ribs(GameObject root, float fit, Vector3 at, float yaw, float lift = 0f)
	{
		GameObject gameObject = FindPrefab("skeleton_ribcage");
		if (!gameObject)
		{
			return null;
		}
		GameObject holder = new GameObject("ribcage");
		holder.transform.SetParent(root.transform, worldPositionStays: false);
		if (!QuestItems.CopyMeshes(gameObject, holder.transform, 1f))
		{
			UnityEngine.Object.Destroy(holder);
			return null;
		}
		holder.transform.localPosition = Vector3.zero;
		Vector3 size = B().size;
		Plugin.Instance.LoggerGarden("Scenery ribcage: " + size.x.ToString("F2") + " x " + size.y.ToString("F2") + " x " + size.z.ToString("F2") + " m");
		float x = ((size.y > Mathf.Max(size.x, size.z) * 1.1f) ? (-90f) : 0f);
		holder.transform.localRotation = Quaternion.Euler(x, yaw, 0f);
		Vector3 size2 = B().size;
		float num = Mathf.Max(size2.x, size2.y, size2.z);
		if (num > 0.01f)
		{
			holder.transform.localScale = Vector3.one * (fit / num);
		}
		Bounds bounds = B();
		Vector3 position = root.transform.position;
		holder.transform.position += new Vector3(position.x + at.x - bounds.center.x, position.y + 0.02f + lift - bounds.min.y, position.z + at.z - bounds.center.z);
		return holder;
		Bounds B()
		{
			Renderer[] array = (from r in holder.GetComponentsInChildren<Renderer>(includeInactive: true)
				where !(r is ParticleSystemRenderer)
				select r).ToArray();
			Bounds bounds2 = array[0].bounds;
			Renderer[] array2 = array;
			foreach (Renderer renderer in array2)
			{
				bounds2.Encapsulate(renderer.bounds);
			}
			return bounds2;
		}
	}

	internal static void Tatter(GameObject holder)
	{
		Mesh original = GardenVisual.MeshOf("tornhide");
		MeshFilter[] componentsInChildren = holder.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if (!meshFilter.sharedMesh)
			{
				continue;
			}
			Mesh mesh = UnityEngine.Object.Instantiate(original);
			mesh.name = "hide01 torn";
			mesh.RecalculateNormals();
			mesh.RecalculateTangents();
			meshFilter.sharedMesh = mesh;
			MeshRenderer[] components = meshFilter.GetComponents<MeshRenderer>();
			foreach (MeshRenderer obj in components)
			{
				obj.sharedMaterials = obj.sharedMaterials.Select((Material m) =>
				{
					if (!m)
					{
						return m;
					}
					Material material = new Material(m);
					if (material.HasProperty("_Color"))
					{
						material.SetColor("_Color", Color.Lerp(material.GetColor("_Color"), new Color(0.5f, 0.45f, 0.42f), 0.35f));
					}
					return material;
				}).ToArray();
			}
		}
	}

	private static Mesh PawMesh()
	{
		if (pawMesh != null)
		{
			return pawMesh;
		}
		List<Vector3> v = new List<Vector3>();
		List<int> t = new List<int>();
		Blob(0f, -0.18f, 0.34f, 0.28f, 0f, 7);
		Blob(-0.4f, 0.2f, 0.11f, 0.17f, 0.45f, 6);
		Blob(-0.14f, 0.4f, 0.11f, 0.18f, 0.15f, 6);
		Blob(0.14f, 0.4f, 0.11f, 0.18f, -0.15f, 6);
		Blob(0.4f, 0.2f, 0.11f, 0.17f, -0.45f, 6);
		pawMesh = new Mesh
		{
			name = "IT paw"
		};
		pawMesh.SetVertices(v);
		pawMesh.SetTriangles(t, 0);
		pawMesh.RecalculateNormals();
		pawMesh.RecalculateBounds();
		return pawMesh;
		void Blob(float cx, float cz, float rx, float rz, float rot, int n)
		{
			int count = v.Count;
			v.Add(new Vector3(cx, 0f, cz));
			float num = Mathf.Cos(rot);
			float num2 = Mathf.Sin(rot);
			for (int i = 0; i < n; i++)
			{
				float f = (float)i * MathF.PI * 2f / (float)n;
				float num3 = Mathf.Cos(f) * rx;
				float num4 = Mathf.Sin(f) * rz;
				v.Add(new Vector3(cx + num3 * num - num4 * num2, 0f, cz + num3 * num2 + num4 * num));
			}
			for (int j = 0; j < n; j++)
			{
				t.Add(count);
				t.Add(count + 1 + (j + 1) % n);
				t.Add(count + 1 + j);
			}
		}
	}

	private static Mesh PawRimMesh()
	{
		if (pawRimMesh != null)
		{
			return pawRimMesh;
		}
		List<Vector3> v = new List<Vector3>();
		List<int> t = new List<int>();
		Band(0f, -0.18f, 0.34f, 0.28f, 0f, 14);
		Band(-0.4f, 0.2f, 0.11f, 0.17f, 0.45f, 10);
		Band(-0.14f, 0.4f, 0.11f, 0.18f, 0.15f, 10);
		Band(0.14f, 0.4f, 0.11f, 0.18f, -0.15f, 10);
		Band(0.4f, 0.2f, 0.11f, 0.17f, -0.45f, 10);
		pawRimMesh = new Mesh
		{
			name = "IT paw rim"
		};
		pawRimMesh.SetVertices(v);
		pawRimMesh.SetTriangles(t, 0);
		pawRimMesh.RecalculateNormals();
		pawRimMesh.RecalculateBounds();
		return pawRimMesh;
		void Band(float cx, float cz, float rx, float rz, float rot, int n)
		{
			int count = v.Count;
			float num = Mathf.Cos(rot);
			float num2 = Mathf.Sin(rot);
			for (int i = 0; i < n; i++)
			{
				float f = (float)i * MathF.PI * 2f / (float)n;
				for (int j = 0; j < 2; j++)
				{
					float num3 = Mathf.Cos(f) * (rx + (float)j * 0.12f);
					float num4 = Mathf.Sin(f) * (rz + (float)j * 0.12f);
					v.Add(new Vector3(cx + num3 * num - num4 * num2, 0f, cz + num3 * num2 + num4 * num));
				}
			}
			for (int k = 0; k < n; k++)
			{
				int num5 = count + k * 2;
				int num6 = count + (k + 1) % n * 2;
				t.Add(num5);
				t.Add(num6 + 1);
				t.Add(num5 + 1);
				t.Add(num5);
				t.Add(num6);
				t.Add(num6 + 1);
			}
		}
	}

	private static Material PawRimMaterial()
	{
		if (pawRimMaterial == null)
		{
			pawRimMaterial = new Material(Shader.Find("Sprites/Default"))
			{
				color = PawGlow
			};
		}
		return pawRimMaterial;
	}

	private static Material PawMaterial()
	{
		if (pawMaterial == null)
		{
			pawMaterial = new Material(Shader.Find("Sprites/Default"))
			{
				color = new Color(0.27f, 0.17f, 0.095f, 1f)
			};
		}
		return pawMaterial;
	}

	internal static void RestOnGround(Transform t, float groundY)
	{
		Renderer[] array = (from r in t.GetComponentsInChildren<Renderer>(includeInactive: true)
			where !(r is ParticleSystemRenderer) && !(r is TrailRenderer) && !(r is LineRenderer)
			select r).ToArray();
		if (array.Length != 0)
		{
			Bounds bounds = array[0].bounds;
			Renderer[] array2 = array;
			foreach (Renderer renderer in array2)
			{
				bounds.Encapsulate(renderer.bounds);
			}
			float num2 = groundY - bounds.min.y;
			if (Mathf.Abs(num2) > 0.02f && Mathf.Abs(num2) < 3f)
			{
				t.position += Vector3.up * num2;
			}
		}
	}

	internal static void Aglow(GameObject root)
	{
		Glow(root, new Color(1f, 0.82f, 0.45f), new Vector3(0f, 0.9f, 0f), 6f, 0.8f);
		Beacon(root, new Color(1f, 0.82f, 0.45f), 2.5f, 6f, 0.45f);
	}

	internal static GameObject Build(string look, Vector3 pos)
	{
		bool flag = look == "campglow" || look == "homeglow";
		if (flag)
		{
			look = look.Substring(0, look.Length - 4);
		}
		GameObject root = new GameObject("IT quest scenery " + look);
		root.transform.position = pos;
		root.AddComponent<QuestScenery>().Look = look ?? "";
		Color color = new Color(0.86f, 0.82f, 0.7f);
		Color color2 = new Color(0.35f, 0.22f, 0.1f);
		Color color3 = new Color(0.45f, 0.45f, 0.45f);
		Color color4 = new Color(0.25f, 0.17f, 0.1f);
		try
		{
			switch (look)
			{
			case "note":
				GardenVisual.PlaceModel(root, "scroll", 0.3f, new Vector3(0f, UnityEngine.Random.Range(0f, 360f), 0f), new Vector3(0f, 0.06f, 0f));
				Beacon(root, new Color(1f, 0.9f, 0.55f), 3f, 8f, 0.3f);
				break;
			case "cultivator":
				if (!FromPrefab(root, "Cultivator", 1.3f, new Vector3(0f, 0.3f, 0f)))
				{
					Part(root, PrimitiveType.Cylinder, new Vector3(0.05f, 0.7f, 0.05f), new Vector3(0f, 0.5f, 0f), new Vector3(70f, 0f, 0f), color2);
					Part(root, PrimitiveType.Cube, new Vector3(0.5f, 0.06f, 0.08f), new Vector3(0f, 0.12f, 0.45f), Vector3.zero, new Color(0.3f, 0.3f, 0.32f));
				}
				Glow(root, new Color(0.85f, 0.6f, 0.35f), new Vector3(0f, 0.8f, 0f), 3.5f, 0.5f);
				Beacon(root, new Color(0.85f, 0.6f, 0.35f), 1.6f, 4f, 0.3f);
				break;
			case "tarbook":
				GardenVisual.PlaceModel(root, "book", 0.2f, new Vector3(-90f, UnityEngine.Random.Range(0f, 360f), 0f), new Vector3(0f, 0.08f, 0f));
				Glow(root, new Color(0.95f, 0.72f, 0.4f), new Vector3(0f, 0.6f, 0f), 5f, 0.9f);
				Beacon(root, new Color(0.95f, 0.72f, 0.4f), 3.2f, 7f, 0.5f);
				break;
			case "sapcollector":
				if (!FromPrefab(root, "piece_sapcollector", 1f, Vector3.zero))
				{
					Part(root, PrimitiveType.Cylinder, new Vector3(0.3f, 0.4f, 0.3f), new Vector3(0f, 0.2f, 0f), Vector3.zero, color2);
				}
				break;
			case "caravanwagon":
			{
				GameObject gameObject7 = BlueprintLibrary.Instantiate("trader-wagon", root.transform, out string report);
				if (gameObject7 != null)
				{
					gameObject7.transform.localPosition = Vector3.zero;
					gameObject7.transform.localRotation = Quaternion.identity;
					Transform transform2 = gameObject7.transform.Find("ImmersiveTrader_Board_trader_wagon_destructable");
					if (transform2 != null)
					{
						Renderer[] array6 = (from r in transform2.GetComponentsInChildren<Renderer>()
							where !(r is ParticleSystemRenderer)
							select r).ToArray();
						if (array6.Length != 0)
						{
							Bounds bounds2 = array6[0].bounds;
							Renderer[] array4 = array6;
							foreach (Renderer renderer2 in array4)
							{
								bounds2.Encapsulate(renderer2.bounds);
							}
							Vector3 vector3 = root.transform.InverseTransformPoint(bounds2.center);
							gameObject7.transform.localPosition = new Vector3(0f - vector3.x, 0f, 0f - vector3.z);
						}
					}
					RestOnGround(gameObject7.transform, pos.y);
					gameObject7.AddComponent<CrateSettler>();
				}
				else
				{
					Plugin.Instance.LoggerGarden("Caravan wagon: the camp wagon could not be built (" + report + "), the bare wagon instead.");
					if (!FromPrefab(root, "trader_wagon_destructable", 1f, Vector3.zero))
					{
						Part(root, PrimitiveType.Cube, new Vector3(1.2f, 0.8f, 2f), new Vector3(0f, 0.4f, 0f), Vector3.zero, color2);
					}
				}
				break;
			}
			case "misttorch":
			{
				GameObject gameObject6 = TraderNoticeBoard.SpawnVisual("piece_groundtorch_mist", root.transform);
				if (gameObject6 != null)
				{
					gameObject6.transform.localPosition = Vector3.zero;
					gameObject6.transform.localRotation = Quaternion.identity;
					RestOnGround(gameObject6.transform, pos.y);
					ParticleSystemForceField[] componentsInChildren = gameObject6.GetComponentsInChildren<ParticleSystemForceField>(includeInactive: true);
					foreach (ParticleSystemForceField particleSystemForceField in componentsInChildren)
					{
						if (!particleSystemForceField.GetComponent<Demister>())
						{
							particleSystemForceField.gameObject.AddComponent<Demister>();
						}
					}
				}
				else if (!FromPrefab(root, "piece_groundtorch_mist", 1f, Vector3.zero))
				{
					Part(root, PrimitiveType.Cylinder, new Vector3(0.06f, 0.6f, 0.06f), new Vector3(0f, 0.6f, 0f), Vector3.zero, color2);
				}
				Glow(root, new Color(0.6f, 0.85f, 1f), new Vector3(0f, 1.4f, 0f), 5f, 0.6f);
				root.AddComponent<CaravanTorch>();
				break;
			}
			case "beacon":
				if (!FromPrefab(root, "piece_groundtorch_wood", 1f, Vector3.zero))
				{
					Part(root, PrimitiveType.Cylinder, new Vector3(0.08f, 0.5f, 0.08f), new Vector3(0f, 0.25f, 0f), Vector3.zero, color2);
				}
				break;
			case "beaconlit":
				if (!FromPrefab(root, "piece_bonfire", 1f, Vector3.zero))
				{
					Part(root, PrimitiveType.Cylinder, new Vector3(0.5f, 0.3f, 0.5f), new Vector3(0f, 0.15f, 0f), Vector3.zero, color2);
				}
				if ((bool)root.GetComponentInChildren<MeshFilter>(includeInactive: true))
				{
					root.AddComponent<SkullFire>().Colours = new Color[3]
					{
						new Color(1f, 0.75f, 0.25f),
						new Color(1f, 0.45f, 0.1f),
						new Color(0.5f, 0.08f, 0.03f)
					};
				}
				Glow(root, new Color(1f, 0.55f, 0.2f), new Vector3(0f, 0.6f, 0f), 3.5f, 0.6f);
				break;
			case "runetablet":
				if (!FromPrefab(root, "RuneStone_Mistlands", 1f, Vector3.zero))
				{
					Part(root, PrimitiveType.Cube, new Vector3(0.45f, 0.5f, 0.07f), new Vector3(0f, 0.3f, 0f), new Vector3(0f, 0f, 8f), color3);
				}
				Glow(root, new Color(0.55f, 0.75f, 1f), new Vector3(0f, 0.8f, 0f), 4f);
				Beacon(root, new Color(0.55f, 0.75f, 1f), 1.8f, 5.5f, 0.35f);
				break;
			case "stove":
				Part(root, PrimitiveType.Cylinder, new Vector3(1.4f, 0.55f, 1.4f), new Vector3(0f, 0.55f, 0f), Vector3.zero, color3);
				Part(root, PrimitiveType.Cube, new Vector3(0.6f, 0.5f, 0.3f), new Vector3(0f, 0.4f, 0.7f), Vector3.zero, new Color(0.04f, 0.03f, 0.03f));
				break;
			case "stash":
				Mound(root, new Vector3(0f, -0.1f, 0f), 0.6f, 0.4f);
				if (!FromPrefab(root, "piece_chest_wood", 1f, new Vector3(0.2f, 0f, 0.1f)))
				{
					Part(root, PrimitiveType.Cube, new Vector3(0.2f, 0.3f, 0.1f), new Vector3(0.9f, 0.55f, 0.6f), new Vector3(0f, 20f, 0f), new Color(0.4f, 0.27f, 0.14f));
					Part(root, PrimitiveType.Cube, new Vector3(0.2f, 0.62f, 0.1f), new Vector3(0.95f, 0.12f, 0.65f), new Vector3(0f, 20f, 0f), new Color(0.3f, 0.2f, 0.1f));
				}
				Glow(root, new Color(0.6f, 0.9f, 0.4f), new Vector3(0.2f, 0.9f, 0.1f), 4f, 0.5f);
				break;
			case "refuse":
				if (!Refuse(root))
				{
					if (!Mound(root, new Vector3(0f, -0.1f, 0f), 1.1f, 0.55f))
					{
						Part(root, PrimitiveType.Sphere, new Vector3(0f, 0.2f, 0f), new Vector3(2.4f, 0.9f, 2.4f), Vector3.zero, color4);
					}
					Ribs(root, 1.47f, new Vector3(0.55f, 0f, -0.2f), UnityEngine.Random.Range(0f, 360f), 0.28f);
					FromPrefab(root, "BarkaBranch", 0.5f, new Vector3(-0.5f, 0.4f, 0.3f));
					FromPrefab(root, "Charred_Skull", 1f, new Vector3(-0.2f, 0.55f, -0.5f));
					Necklace(root, new Vector3(0.3f, 0.5f, 0.4f), 0f, 0f, new Color(0.5f, 0.95f, 0.3f));
				}
				break;
			case "diarystone":
				GardenVisual.PlaceModel(root, "book", 0.28f, new Vector3(90f, UnityEngine.Random.Range(0f, 360f), 0f), new Vector3(0f, 0.18f, 0f));
				Glow(root, new Color(0.95f, 0.85f, 0.55f), new Vector3(0f, 0.7f, 0f), 4f, 0.6f);
				Beacon(root, new Color(0.95f, 0.85f, 0.55f), 2.2f, 6f, 0.35f);
				break;
			case "tombstone":
				if (!FromPrefab(root, "Player_tombstone", 1f, Vector3.zero))
				{
					Part(root, PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(0.8f, 1f, 0.2f), Vector3.zero, color3);
					Part(root, PrimitiveType.Cube, new Vector3(0f, 0.05f, 0.2f), new Vector3(1.2f, 0.1f, 1.2f), Vector3.zero, color4);
				}
				Glow(root, new Color(0.6f, 0.8f, 0.7f), new Vector3(0f, 1f, 0.3f), 4f, 0.5f);
				break;
			case "tablet":
				if (FromPrefab(root, "RuneStone_Bonemass", 1f, Vector3.zero))
				{
					Last(root).transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
				}
				else
				{
					Part(root, PrimitiveType.Cube, new Vector3(0f, 1f, 0f), new Vector3(1.1f, 2f, 0.3f), new Vector3(0f, 0f, 3f), color3);
				}
				Glow(root, new Color(0.55f, 0.95f, 0.6f), new Vector3(0f, 1.6f, 0.5f), 5f, 0.8f);
				FaceOpen(root, "tablet");
				break;
			case "deer":
				if (!DeerCorpse(root))
				{
					Part(root, PrimitiveType.Capsule, new Vector3(0f, 0.5f, 0f), new Vector3(0.7f, 1.1f, 0.7f), new Vector3(0f, 0f, 90f), new Color(0.4f, 0.28f, 0.16f));
				}
				QuestBlood.Lay(root);
				break;
			case "satchel":
				GardenVisual.PlaceModel(root, "satchel", 0.34f, new Vector3(-78f, UnityEngine.Random.Range(0f, 360f), 0f), new Vector3(0f, 0.17f, 0f));
				Glow(root, new Color(0.8f, 0.55f, 0.28f), new Vector3(0f, 0.4f, 0f), 3f, 0.5f);
				Beacon(root, new Color(0.8f, 0.55f, 0.28f), 1.4f, 4f, 0.3f);
				break;
			case "sign":
				GardenVisual.PlaceModel(root, "clansign", 0.5625f, new Vector3(-90f, UnityEngine.Random.Range(0f, 360f), 0f), new Vector3(0f, 0.06f, 0f));
				Beacon(root, new Color(0.62f, 0.34f, 1f), 2.2f, 7f, 0.7f);
				break;
			case "hide":
				if (FromPrefab(root, "TrollHide", 1f, new Vector3(0f, 0.08f, 0f)))
				{
					Tatter(root.transform.GetChild(root.transform.childCount - 1).gameObject);
				}
				else
				{
					Part(root, PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), new Vector3(1.1f, 0.05f, 0.8f), new Vector3(0f, 25f, 0f), new Color(0.5f, 0.38f, 0.25f));
					Part(root, PrimitiveType.Cube, new Vector3(0.3f, 0.1f, 0.2f), new Vector3(0.5f, 0.06f, 0.4f), new Vector3(0f, -30f, 5f), new Color(0.45f, 0.33f, 0.2f));
				}
				Glow(root, new Color(0.45f, 0.7f, 1f), new Vector3(0f, 0.6f, 0f), 4f, 0.6f);
				Beacon(root, new Color(0.45f, 0.7f, 1f), 2.4f, 6f, 0.5f);
				break;
			case "toy":
				if (!FromPrefab(root, "GoblinTotem", 1.4f, new Vector3(0f, 0.2f, 0f)))
				{
					Part(root, PrimitiveType.Sphere, new Vector3(0f, 0.12f, 0f), new Vector3(0.3f, 0.22f, 0.3f), Vector3.zero, new Color(0.55f, 0.3f, 0.3f));
					Part(root, PrimitiveType.Sphere, new Vector3(0.12f, 0.2f, 0.05f), new Vector3(0.15f, 0.15f, 0.15f), Vector3.zero, new Color(0.5f, 0.28f, 0.28f));
				}
				Glow(root, new Color(1f, 0.82f, 0.45f), new Vector3(0f, 0.7f, 0f), 5f, 0.8f);
				Beacon(root, new Color(1f, 0.82f, 0.45f), 2f, 5f, 0.4f);
				break;
			case "home":
			{
				System.Random rn = new System.Random(UnityEngine.Random.Range(0, 99999));
				Func<float, float, float> F = (float a, float b) => a + (float)rn.NextDouble() * (b - a);
				Func<Vector3> func = () => new Vector3(F(-1.1f, 1.1f), F(-0.12f, 0.32f), F(-1.1f, 1.1f));
				Func<float, Vector3> func2 = (float m) => new Vector3(F(0f - m, m), F(0f, 360f), F(0f - m, m));
				Color tint = new Color(0.58f, 0.8f, 0.46f);
				Color tint2 = new Color(0.3f, 0.24f, 0.2f);
				int num = 0;
				for (int num2 = 0; num2 < 8; num2++)
				{
					GameObject gameObject2 = PieceState(root, (num2 == 7) ? "stone_wall_2x1" : "stone_wall_1x1", (num2 % 2 == 0) ? "broken" : "worn", func(), func2(34f));
					if (gameObject2 != null)
					{
						num++;
						if (num2 % 3 != 2)
						{
							Tint(gameObject2, tint, Color.black);
						}
					}
				}
				for (int num3 = 0; num3 < 4; num3++)
				{
					GameObject gameObject3 = PieceState(root, "wood_floor_1x1", (num3 == 0) ? "worn" : "broken", func() + Vector3.up * 0.05f, func2(38f));
					if (gameObject3 != null)
					{
						num++;
						if (num3 % 2 == 1)
						{
							Tint(gameObject3, tint2, Color.black);
						}
					}
				}
				for (int num4 = 0; num4 < 2; num4++)
				{
					GameObject gameObject4 = PieceState(root, "wood_beam", "broken", func(), func2(30f));
					if (gameObject4 != null)
					{
						num++;
						if (num4 == 1)
						{
							Tint(gameObject4, tint2, Color.black);
						}
					}
				}
				for (int num5 = 0; num5 < 2; num5++)
				{
					GameObject gameObject5 = PieceState(root, "wood_pole", "WornBroken", func(), func2(40f));
					if (gameObject5 != null)
					{
						num++;
						Tint(gameObject5, tint2, Color.black);
					}
				}
				for (int num6 = 0; num6 < 3; num6++)
				{
					if (PieceState(root, "Pickable_Branch", "model", func() + Vector3.up * 0.08f, new Vector3(F(-12f, 12f), F(0f, 360f), F(-12f, 12f)), F(1.1f, 1.6f)) != null)
					{
						num++;
					}
				}
				if (num < 6)
				{
					GardenVisual.PlaceModel(root, "pile", 1f, new Vector3(0f, F(0f, 360f), 0f), new Vector3(0f, 0.07f, 0f));
				}
				break;
			}
			case "figurine":
				root.transform.position += new Vector3(1.9f, 0f, -0.5f);
				if (ZoneSystem.instance != null)
				{
					Vector3 position = root.transform.position;
					root.transform.position = new Vector3(position.x, ZoneSystem.instance.GetGroundHeight(position), position.z);
				}
				GardenVisual.PlaceModel(root, "figurine", 0.6f, new Vector3(0f, UnityEngine.Random.Range(0f, 360f), 0f), Vector3.zero);
				Glow(root, new Color(1f, 0.82f, 0.45f), new Vector3(0f, 0.5f, 0f), 4f, 0.6f);
				Beacon(root, new Color(1f, 0.82f, 0.45f), 2f, 5f, 0.4f);
				break;
			case "dug":
				if (!Mound(root, new Vector3(0f, -0.05f, 0f), 0.4f, 0.4f))
				{
					Part(root, PrimitiveType.Sphere, new Vector3(0f, 0f, 0f), new Vector3(1.1f, 0.3f, 1.1f), Vector3.zero, color4);
				}
				break;
			case "ring":
				QuestGroundRing.Make(root.transform, pos, 5f);
				break;
			case "mark":
				QuestGroundRing.Make(root.transform, pos, 1f);
				break;
			case "paws":
			case "pawsglow":
			{
				bool flag3 = look == "pawsglow";
				float num16 = UnityEngine.Random.Range(0f, 360f);
				List<Vector3> list = new List<Vector3>();
				List<float> list2 = new List<float>();
				Vector3 zero = Vector3.zero;
				for (int num17 = 0; num17 < 7; num17++)
				{
					num16 += UnityEngine.Random.Range(-17f, 17f);
					Quaternion quaternion = Quaternion.Euler(0f, num16, 0f);
					zero += quaternion * Vector3.forward * UnityEngine.Random.Range(0.4f, 0.66f);
					float num18 = ((num17 % 2 == 0) ? (-1f) : 1f) * UnityEngine.Random.Range(0.05f, 0.22f);
					list.Add(zero + quaternion * Vector3.right * num18);
					list2.Add(num16 + UnityEngine.Random.Range(-16f, 16f));
				}
				Vector3 vector6 = zero * 0.5f;
				for (int num19 = 0; num19 < list.Count; num19++)
				{
					GameObject gameObject8 = new GameObject("paw");
					gameObject8.transform.SetParent(root.transform, worldPositionStays: false);
					gameObject8.transform.localPosition = list[num19] - vector6;
					Vector3 position2 = gameObject8.transform.position;
					if (ZoneSystem.instance != null)
					{
						gameObject8.transform.position = new Vector3(position2.x, ZoneSystem.instance.GetGroundHeight(position2) + 0.03f, position2.z);
					}
					gameObject8.transform.localRotation = Quaternion.Euler(0f, list2[num19], 0f);
					gameObject8.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.19f, 0.27f);
					gameObject8.AddComponent<MeshFilter>().sharedMesh = PawMesh();
					gameObject8.AddComponent<MeshRenderer>().sharedMaterial = PawMaterial();
					if (flag3)
					{
						GameObject gameObject9 = new GameObject("rim");
						gameObject9.transform.SetParent(gameObject8.transform, worldPositionStays: false);
						gameObject9.transform.localPosition = new Vector3(0f, 0.02f, 0f);
						gameObject9.AddComponent<MeshFilter>().sharedMesh = PawRimMesh();
						gameObject9.AddComponent<MeshRenderer>().sharedMaterial = PawRimMaterial();
						float y = gameObject8.transform.localScale.y;
						Beacon(gameObject8, PawGlow, 0.9f / y, 1.6f, 0.3f);
					}
				}
				break;
			}
			case "bones":
				if (!FromPrefab(root, "skeleton_ribcage", 0.8f, Vector3.zero))
				{
					for (int num12 = 0; num12 < 4; num12++)
					{
						Part(root, PrimitiveType.Capsule, new Vector3(UnityEngine.Random.Range(-0.8f, 0.8f), 0.06f, UnityEngine.Random.Range(-0.8f, 0.8f)), new Vector3(0.07f, 0.35f, 0.07f), new Vector3(90f, UnityEngine.Random.Range(0f, 180f), 0f), color);
					}
				}
				break;
			case "stag":
			{
				QuestBlood.Lay(root);
				for (int num11 = 0; num11 < 3; num11++)
				{
					Vector3 vector4 = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f));
					if (FromPrefab(root, "Pickable_Branch", 1f, vector4))
					{
						LayOnGround(root, vector4);
					}
					else
					{
						Part(root, PrimitiveType.Cylinder, vector4 + Vector3.up * 0.12f, new Vector3(0.06f, 0.6f, 0.06f), new Vector3(80f, UnityEngine.Random.Range(0f, 180f), 0f), color2);
					}
				}
				Vector3 vector5 = new Vector3(1.1f, 0f, 0.4f);
				if (FromPrefab(root, "HardAntler", 1f, vector5))
				{
					LayOnGround(root, vector5);
				}
				else
				{
					Part(root, PrimitiveType.Capsule, vector5 + Vector3.up * 0.12f, new Vector3(0.05f, 0.5f, 0.05f), new Vector3(85f, 30f, 20f), color);
				}
				break;
			}
			case "fenristrace":
			{
				QuestBlood.Lay(root, solid: true);
				int laid = 0;
				void Put(string prefab, float scale, Vector3 at)
				{
					if (!FromPrefab(root, prefab, scale, at)) return;
					LayOnGround(root, at);
					laid++;
				}
				Put("BoneFragments", 1f, new Vector3(-0.35f, 0f, 0.25f));
				Put("BoneFragments", 1f, new Vector3(0.3f, 0f, -0.4f));
				Put("WolfHairBundle", 1f, new Vector3(0.45f, 0f, 0.35f));
				Put("WolfClaw", 0.5f, new Vector3(-0.3f, 0f, -0.35f));
				ImmersiveTrader.Plugin.Log.Check("Quest scenery fenristrace: blood with its red rim and light, and " + laid + " of 4 things (2 bone heaps, Fenris hair, wolf claw at half size) without a rim of their own, at " + pos.ToString("F1") + ".");
				break;
			}
			case "blackfur":
			{
				QuestBlood.Lay(root, solid: true);
				float num7 = UnityEngine.Random.Range(0f, 360f);
				Quaternion lieTurn = Quaternion.Euler(0f, num7, 0f);
				bool flag2 = FromPrefab(root, "Pickable_ForestCryptRemains04", 1f, Vector3.zero);
				if (flag2)
				{
					LayLong(root, Vector3.zero, num7, 1.2f, 0.4f);
				}
				int beside = 0;
				void Beside(string prefab, Vector3 offset)
				{
					offset = lieTurn * offset;
					if (!FromPrefab(root, prefab, 1f, offset)) return;
					LayOnGround(root, offset);
					beside++;
				}
				Beside("WolfHairBundle", new Vector3(0.95f, 0f, -0.2f));
				Beside("BoneFragments", new Vector3(-0.95f, 0f, 0.7f));
				Beside("BoneFragments", new Vector3(0.85f, 0f, 1.1f));
				int num8 = 0;
				Vector3[] array5 = new Vector3[3]
				{
					new Vector3(-0.8f, 0f, -0.35f),
					new Vector3(-1.05f, 0f, -0.7f),
					new Vector3(0.75f, 0f, -1.05f)
				};
				foreach (Vector3 vector in array5)
				{
					Vector3 vector2 = lieTurn * vector;
					if (!FromPrefab(root, "WolfFang", 1f, vector2))
					{
						continue;
					}
					foreach (Transform item in Last(root).transform)
					{
						item.localPosition = new Vector3(0f, 0.055f, 0f);
						item.localRotation = Quaternion.Euler(0f, 0f, 90f);
					}
					LayOnGround(root, vector2);
					num8++;
				}
				Beacon(root, new Color(0.75f, 0.8f, 1f), 2.5f, 6f, 0.3f);
				ImmersiveTrader.Plugin.Log.Check("Quest scenery blackfur: blood of the traces with its red rim and light, the lying skeleton " + (flag2 ? "yes" : "NO (the game's prefab was not found)") + ", " + beside + " of 3 things beside it (Fenris hair, 2 bone heaps) and " + num8 + " of 3 wolf fangs, at " + pos.ToString("F1") + ".");
				break;
			}
			case "library":
			{
				if (FromPrefab(root, "prop_chest_warderobe", 1f, Vector3.zero) || FromPrefab(root, "piece_chest_warderobe", 1f, Vector3.zero))
				{
					Glow(root, new Color(0.6f, 0.8f, 1f), new Vector3(0f, 1.2f, 0.4f), 4f, 0.6f);
					Beacon(root, new Color(0.6f, 0.8f, 1f), 2.5f, 7f, 0.35f);
					break;
				}
				float[] array = new float[2] { -0.75f, 0.75f };
				foreach (float x2 in array)
				{
					Part(root, PrimitiveType.Cube, new Vector3(x2, 0.9f, 0f), new Vector3(0.08f, 1.8f, 0.35f), Vector3.zero, color2);
				}
				array = new float[3] { 0.25f, 0.85f, 1.45f };
				foreach (float y2 in array)
				{
					Part(root, PrimitiveType.Cube, new Vector3(0f, y2, 0f), new Vector3(1.5f, 0.06f, 0.35f), Vector3.zero, color2);
				}
				Color[] array7 = new Color[4]
				{
					new Color(0.35f, 0.1f, 0.1f),
					new Color(0.12f, 0.2f, 0.35f),
					new Color(0.2f, 0.28f, 0.14f),
					new Color(0.3f, 0.25f, 0.15f)
				};
				for (int num20 = 0; num20 < 9; num20++)
				{
					Part(root, PrimitiveType.Cube, new Vector3(-0.6f + (float)(num20 % 5) * 0.28f, ((num20 < 5) ? 0.85f : 1.45f) + 0.19f, 0f), new Vector3(0.09f, 0.32f, 0.24f), new Vector3(0f, 0f, UnityEngine.Random.Range(-8f, 8f)), array7[num20 % array7.Length]);
				}
				GardenVisual.PlaceModel(root, "scroll", 0.25f, new Vector3(0f, 35f, 0f), new Vector3(0.1f, 0.34f, 0.02f));
				Beacon(root, new Color(0.6f, 0.8f, 1f), 2.5f, 7f, 0.35f);
				break;
			}
			case "nest":
				if (!FromLocation(root, "DrakeNest01", new string[3] { "loot", "flatten", "Dirt" }))
				{
					for (int num13 = 0; num13 < 16; num13++)
					{
						float num14 = (float)num13 * MathF.PI * 2f / 16f;
						Part(root, PrimitiveType.Capsule, new Vector3(Mathf.Cos(num14) * 1.25f, 0.14f + (float)(num13 % 3) * 0.07f, Mathf.Sin(num14) * 1.25f), new Vector3(0.09f, 0.55f, 0.09f), new Vector3(90f, (0f - num14) * 57.29578f + UnityEngine.Random.Range(-25f, 25f), 0f), color2);
					}
					for (int num15 = 0; num15 < 4; num15++)
					{
						Part(root, PrimitiveType.Capsule, new Vector3(UnityEngine.Random.Range(-0.7f, 0.7f), 0.06f, UnityEngine.Random.Range(-0.7f, 0.7f)), new Vector3(0.05f, 0.22f, 0.05f), new Vector3(90f, UnityEngine.Random.Range(0f, 180f), 0f), color);
					}
				}
				Beacon(root, new Color(0.6f, 0.9f, 1f), 3f, 8f, 0.35f);
				break;
			case "egg":
				if (!FromPrefab(root, "DragonEgg", 1f, new Vector3(0f, 0.25f, 0f)))
				{
					Part(root, PrimitiveType.Sphere, new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.8f, 0.6f), Vector3.zero, new Color(0.5f, 0.75f, 0.85f));
				}
				Glow(root, new Color(0.5f, 0.9f, 1f), new Vector3(0f, 0.6f, 0f), 5f, 0.8f);
				break;
			case "waymarker":
				if (!FromPrefab(root, (UnityEngine.Random.value < 0.5f) ? "marker01" : "marker02", 1f, Vector3.zero))
				{
					for (int num10 = 0; num10 < 4; num10++)
					{
						Part(root, PrimitiveType.Sphere, new Vector3(0f, 0.2f + (float)num10 * 0.33f, 0f), new Vector3(0.7f - (float)num10 * 0.13f, 0.36f, 0.7f - (float)num10 * 0.13f), new Vector3(0f, (float)num10 * 40f, 0f), color3);
					}
				}
				break;
			case "woodstack":
				if (!FromPrefab(root, "wood_core_stack", 1f, Vector3.zero))
				{
					for (int num9 = 0; num9 < 6; num9++)
					{
						Part(root, PrimitiveType.Capsule, new Vector3(0f, 0.2f + (float)(num9 / 3) * 0.38f, -0.4f + (float)(num9 % 3) * 0.4f), new Vector3(0.36f, 1f, 0.36f), new Vector3(0f, 0f, 90f), color2);
					}
				}
				Beacon(root, new Color(1f, 0.8f, 0.5f), 2.5f, 6f, 0.3f);
				break;
			case "moonshine":
			{
				if (!FromPrefab(root, "piece_table", 1f, Vector3.zero))
				{
					Part(root, PrimitiveType.Cube, new Vector3(0f, 0.85f, 0f), new Vector3(1.6f, 0.08f, 0.9f), Vector3.zero, color2);
					float[] array = new float[2] { -0.7f, 0.7f };
					foreach (float x in array)
					{
						float[] array2 = new float[2] { -0.35f, 0.35f };
						foreach (float z in array2)
						{
							Part(root, PrimitiveType.Cube, new Vector3(x, 0.42f, z), new Vector3(0.09f, 0.85f, 0.09f), Vector3.zero, color2);
						}
					}
				}
				float top = 0.85f;
				Renderer[] array3 = (from r in root.GetComponentsInChildren<Renderer>(includeInactive: true)
					where !(r is ParticleSystemRenderer)
					select r).ToArray();
				if (array3.Length != 0)
				{
					Bounds bounds = array3[0].bounds;
					Renderer[] array4 = array3;
					foreach (Renderer renderer in array4)
					{
						bounds.Encapsulate(renderer.bounds);
					}
					top = Mathf.Max(0.5f, bounds.max.y - root.transform.position.y);
				}
				Bottle(root, top);
				break;
			}
			case "moonshine bottle":
				Bottle(root, 0f);
				break;
			case "carcass":
			{
				Blood(root, 1.8f, 5);
				GameObject gameObject = new GameObject("blood light");
				gameObject.transform.SetParent(root.transform, worldPositionStays: false);
				gameObject.transform.localScale = Vector3.one * 0.23f;
				Beacon(gameObject, new Color(1f, 0.25f, 0.15f), 3.9130433f, 3.5f, 0.3f);
				if (!(Ribs(root, 1.47f, Vector3.zero, UnityEngine.Random.Range(0f, 360f)) != null))
				{
					for (int j = 0; j < 3; j++)
					{
						Part(root, PrimitiveType.Capsule, new Vector3(UnityEngine.Random.Range(-1f, 1f), 0.06f, UnityEngine.Random.Range(-1f, 1f)), new Vector3(0.06f, 0.3f, 0.06f), new Vector3(90f, UnityEngine.Random.Range(0f, 180f), 0f), color);
					}
				}
				break;
			}
			case "camp":
				if (!FromPrefab(root, "fire_pit", 1f, Vector3.zero))
				{
					for (int i = 0; i < 7; i++)
					{
						float f = (float)i * MathF.PI * 2f / 7f;
						Part(root, PrimitiveType.Sphere, new Vector3(Mathf.Cos(f) * 0.9f, 0.12f, Mathf.Sin(f) * 0.9f), new Vector3(0.3f, 0.22f, 0.3f), Vector3.zero, color3);
					}
				}
				break;
			case "bait":
				Part(root, PrimitiveType.Sphere, new Vector3(0f, 0.08f, 0f), new Vector3(0.18f, 0.12f, 0.18f), Vector3.zero, new Color(0.12f, 0.1f, 0.08f));
				break;
			default:
				GardenVisual.PlaceModel(root, "marker", 1f, Vector3.zero, new Vector3(0f, 1f, 0f));
				Glow(root, new Color(1f, 0.28f, 0.16f), new Vector3(0f, 1.5f, 0.4f), 7f, 0.7f);
				Beacon(root, new Color(1f, 0.25f, 0.15f), 3f, 5f, 0.35f);
				break;
			}
			if (flag)
			{
				Aglow(root);
			}
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest scenery '" + look + "' could not be finished (" + ex.GetType().Name + ": " + ex.Message + "); what was built stays.");
		}
		return root;
	}
}
