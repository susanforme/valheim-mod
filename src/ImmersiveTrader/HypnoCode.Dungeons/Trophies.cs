using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class Trophies
{
	internal static readonly string Frost = Host.Id("TD_TrophyFrostGuardian");

	internal static readonly string Warrior = Host.Id("TD_TrophyWarrior");

	internal static readonly List<GameObject> Prefabs = new List<GameObject>();

	private const float HeadSize = 1.05f;

	private static ZNetScene verified;

	private static Texture2D liftedColour;

	private static Texture2D liftedGlow;

	private static readonly HashSet<Mesh> closed = new HashSet<Mesh>();

	private const float SideZ = 0.15f;

	private static readonly HashSet<Mesh> darkened = new HashSet<Mesh>();

	private static Sprite Icon(string file)
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ImmersiveTrader.Dungeons.assets." + file);
		if (stream == null)
		{
			return null;
		}
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false)
		{
			name = "IT dung " + file
		};
		texture2D.LoadImage(memoryStream.ToArray());
		return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f);
	}

	internal static void Register(ZNetScene scene, GameObject storage)
	{
		Prefabs.Clear();
		Make(scene, storage, Frost, Host.N("Isvard's head"), Host.N("The head of Isvard the Rimeguard. Frost still clings to it, and something circles it in the cold."), "frost_head", "icon_trophy_frost.png", Difficulty.IsvardColours);
		Make(scene, storage, Warrior, Host.N("Draugmar's head"), Host.N("The skull-helm of Draugmar the Hollow Knight. It still burns."), "warrior_head", "icon_trophy_warrior.png", Difficulty.Gradient);
		Items.AddCog(ObjectDB.instance);
	}

	private static void Make(ZNetScene scene, GameObject storage, string id, string title, string text, string mesh, string icon, Color[] fire)
	{
		GameObject prefab = scene.GetPrefab("TrophyGoblinBrute");
		Mesh mesh2 = Models.Mesh(mesh);
		if (prefab == null || prefab.GetComponent<ItemDrop>() == null || mesh2 == null)
		{
			Host.Log.LogWarning("IT dung: no TrophyGoblinBrute or no model " + mesh + ", the trophy " + id + " is not made.");
			return;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject.name = id;
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ItemDrop component2 = prefab.GetComponent<ItemDrop>();
		component.m_itemData = component2.m_itemData.Clone();
		ItemDrop.ItemData.SharedData sharedData = (ItemDrop.ItemData.SharedData)AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(component2.m_itemData.m_shared, null);
		sharedData.m_name = Host.T(title);
		sharedData.m_description = Host.T(text);
		Sprite sprite = Icon(icon);
		if (sprite != null)
		{
			sharedData.m_icons = new Sprite[1] { sprite };
		}
		component.m_itemData.m_shared = sharedData;
		component.m_itemData.m_dropPrefab = gameObject;
		Transform transform = gameObject.transform.Find("attach");
		Transform transform2 = ((transform != null) ? transform.Find("default") : null);
		if (transform2 == null)
		{
			Host.Log.LogWarning("IT dung: the trophy donor has no attach/default, " + id + " is not made.");
			UnityEngine.Object.Destroy(gameObject);
			return;
		}
		MeshFilter component3 = transform2.GetComponent<MeshFilter>();
		MeshRenderer component4 = transform2.GetComponent<MeshRenderer>();
		MeshCollider component5 = transform2.GetComponent<MeshCollider>();
		bool flag = mesh == "warrior_head";
		if (flag)
		{
			DarkenSides(mesh2, mesh);
			CloseHoles(mesh2, mesh);
		}
		component3.sharedMesh = mesh2;
		Material material = new Material(component4.sharedMaterial)
		{
			name = "IT dung " + mesh
		};
		Texture2D glow = null;
		material.SetTexture("_MainTex", flag ? Lift(Models.SmoothTexture(mesh), out glow) : Models.SmoothTexture(mesh));
		material.SetTextureScale("_MainTex", Vector2.one);
		material.SetTextureOffset("_MainTex", Vector2.zero);
		string[] array = new string[6] { "_BumpMap", "_MetallicGlossMap", "_EmissionMap", "_SkinBumpMap", "_ChestTex", "_LegsTex" };
		foreach (string name in array)
		{
			if (material.HasProperty(name))
			{
				material.SetTexture(name, null);
			}
		}
		array = new string[2] { "_Color", "_BaseColor" };
		foreach (string name2 in array)
		{
			if (material.HasProperty(name2))
			{
				material.SetColor(name2, Color.white);
			}
		}
		if (glow != null && material.HasProperty("_EmissionMap"))
		{
			material.SetTexture("_EmissionMap", glow);
			if (material.HasProperty("_EmissionColor"))
			{
				material.SetColor("_EmissionColor", new Color(1.6f, 1.6f, 1.6f, 1f));
			}
			material.EnableKeyword("_EMISSION");
		}
		component4.sharedMaterial = material;
		float num = 1.05f / Mathf.Max(mesh2.bounds.size.x, mesh2.bounds.size.y, mesh2.bounds.size.z);
		Vector3 size = mesh2.bounds.size;
		Vector3 center = mesh2.bounds.center;
		transform2.localRotation = Quaternion.identity;
		transform2.localScale = Vector3.one * num;
		transform2.localPosition = new Vector3(0f - center.x, 0f - center.y, 0f - mesh2.bounds.min.z - 0.05f * size.z) * num;
		if (component5 != null)
		{
			component5.sharedMesh = mesh2;
			component5.convex = true;
		}
		SkullFire skullFire = transform.gameObject.AddComponent<SkullFire>();
		skullFire.Colours = fire;
		if (flag)
		{
			skullFire.Eyes = EyeCentres(mesh2, mesh);
		}
		((Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene))[id.GetStableHashCode()] = gameObject;
		if (!scene.m_prefabs.Contains(gameObject))
		{
			scene.m_prefabs.Add(gameObject);
		}
		Prefabs.Add(gameObject);
		Host.Log.LogInfo("IT dung: the trophy " + id + " is made (" + mesh2.vertexCount + " vertices, " + mesh2.bounds.size.ToString("0.00") + " m).");
	}

	internal static void Colossus(GameObject trophy)
	{
		Transform transform = ((trophy != null) ? trophy.transform.Find("attach") : null);
		if (transform == null)
		{
			Host.Log.LogWarning("IT dung: the Abomination's trophy has no attach, the Colossus's is not made bigger.");
			return;
		}
		transform.localScale *= 1.26f;
		transform.gameObject.AddComponent<SkullFire>().Colours = Difficulty.ColossusColours;
	}

	internal static void Enlarge(GameObject trophy, float scale)
	{
		Transform transform = ((trophy != null) ? trophy.transform.Find("attach") : null);
		if (transform == null)
		{
			Host.Log.LogWarning("IT dung: the trophy has no attach, it is not made bigger.");
			return;
		}
		transform.localScale *= scale;
		ParticleSystem[] componentsInChildren = transform.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		ParticleSystem[] array = componentsInChildren;
		for (int i = 0; i < array.Length; i++)
		{
			ParticleSystem.MainModule main = array[i].main;
			main.scalingMode = ParticleSystemScalingMode.Hierarchy;
		}
		Light[] componentsInChildren2 = transform.GetComponentsInChildren<Light>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].range *= scale;
		}
		if (componentsInChildren.Length == 0)
		{
			transform.gameObject.AddComponent<SkullFire>().Colours = Difficulty.WardenColours;
		}
		Host.Log.LogInfo("IT dung: the trophy " + trophy.name + " is " + scale + " times bigger (" + componentsInChildren.Length + " particle systems of its own go with it" + ((componentsInChildren.Length == 0) ? ", so it burns with SkullFire" : "") + ").");
	}

	internal static void AddDrops(ZNetScene scene)
	{
		string[][] array = new string[2][]
		{
			new string[2]
			{
				Host.Id("TD_FrostGuardian"),
				Frost
			},
			new string[2]
			{
				Host.Id("TD_CryptWarden_Warrior"),
				Warrior
			}
		};
		foreach (string[] array2 in array)
		{
			GameObject prefab = scene.GetPrefab(array2[0]);
			GameObject trophy = scene.GetPrefab(array2[1]);
			if (prefab == null || trophy == null)
			{
				Host.Log.LogWarning("IT dung: no " + array2[0] + " or no " + array2[1] + ", the trophy does not drop.");
				continue;
			}
			CharacterDrop characterDrop = prefab.GetComponent<CharacterDrop>();
			if (characterDrop == null)
			{
				characterDrop = prefab.AddComponent<CharacterDrop>();
			}
			if (characterDrop.m_drops == null)
			{
				characterDrop.m_drops = new List<CharacterDrop.Drop>();
			}
			if (array2[0] == Items.Warrior)
			{
				characterDrop.m_drops.RemoveAll((CharacterDrop.Drop d) => d.m_prefab != trophy);
			}
			if (!characterDrop.m_drops.Exists((CharacterDrop.Drop d) => d.m_prefab == trophy))
			{
				characterDrop.m_drops.Add(new CharacterDrop.Drop
				{
					m_prefab = trophy,
					m_chance = 1f,
					m_amountMin = 1,
					m_amountMax = 1,
					m_levelMultiplier = false
				});
				Host.Log.LogInfo("IT dung: " + array2[0] + " drops " + array2[1] + ".");
			}
		}
		Verify(scene, ObjectDB.instance, final: false);
	}

	internal static void Verify(ZNetScene scene, ObjectDB db, bool final)
	{
		if (scene == null || db == null || verified == scene)
		{
			return;
		}
		List<string> list = new List<string>();
		bool flag = true;
		string[] array = new string[5]
		{
			Items.WardenTrophy,
			Items.MireTrophy,
			Items.WraithTrophy,
			Frost,
			Warrior
		};
		foreach (string text in array)
		{
			GameObject prefab = scene.GetPrefab(text);
			GameObject itemPrefab = db.GetItemPrefab(text);
			ItemDrop itemDrop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
			bool flag2 = Utils.GetPrefabName(text) == text;
			bool flag3 = itemDrop != null && itemDrop.m_itemData.m_dropPrefab == prefab;
			if ((prefab != null && itemPrefab == prefab) & flag2 & flag3)
			{
				list.Add("I" + text);
				continue;
			}
			flag = false;
			list.Add("W" + text + "|" + (prefab != null) + "|" + (itemPrefab == prefab && itemPrefab != null) + "|" + flag2 + "|" + flag3);
		}
		if (!flag && !final)
		{
			return;
		}
		verified = scene;
		foreach (string item in list)
		{
			if (item[0] == 'I')
			{
				Host.Log.LogInfo("IT dung: the trophy " + item.Substring(1) + " is in order (scene, object database, whole name, own drop prefab).");
				continue;
			}
			string[] array2 = item.Substring(1).Split('|');
			Host.Log.LogWarning("IT dung: the trophy " + array2[0] + " is NOT in order: scene " + array2[1] + ", object database " + array2[2] + ", whole name " + array2[3] + ", own drop prefab " + array2[4] + ".");
		}
	}

	private static bool IsRed(Color32 c)
	{
		if (c.r > 76 && (float)(int)c.r > 1.5f * (float)(int)c.g)
		{
			return (float)(int)c.r > 1.5f * (float)(int)c.b;
		}
		return false;
	}

	private static int TexelOf(Vector2 uv, int w, int h)
	{
		int num = Mathf.Min(w - 1, Mathf.FloorToInt(Mathf.Repeat(uv.x, 1f) * (float)w));
		return Mathf.Min(h - 1, Mathf.FloorToInt(Mathf.Repeat(uv.y, 1f) * (float)h)) * w + num;
	}

	private static void DarkenSides(Mesh mesh, string texture)
	{
		if (!darkened.Add(mesh))
		{
			return;
		}
		Texture2D texture2D = Models.SmoothTexture(texture);
		if (texture2D == null)
		{
			return;
		}
		Color32[] pixels = texture2D.GetPixels32();
		int width = texture2D.width;
		int height = texture2D.height;
		List<Vector3> list = new List<Vector3>(mesh.vertices);
		List<Vector3> list2 = new List<Vector3>(mesh.normals);
		List<Vector2> list3 = new List<Vector2>(mesh.uv);
		int[] triangles = mesh.triangles;
		Vector2 item = DarkUv(texture);
		int num = 0;
		for (int i = 0; i + 2 < triangles.Length; i += 3)
		{
			Vector2 uv = (list3[triangles[i]] + list3[triangles[i + 1]] + list3[triangles[i + 2]]) / 3f;
			if (!(((list[triangles[i]] + list[triangles[i + 1]] + list[triangles[i + 2]]) / 3f).z >= 0.15f) && IsRed(pixels[TexelOf(uv, width, height)]))
			{
				for (int j = 0; j < 3; j++)
				{
					int index = triangles[i + j];
					list.Add(list[index]);
					list2.Add(list2[index]);
					list3.Add(item);
					triangles[i + j] = list.Count - 1;
				}
				num++;
			}
		}
		if (num != 0)
		{
			mesh.SetVertices(list);
			mesh.SetNormals(list2);
			mesh.SetUVs(0, list3);
			mesh.SetTriangles(triangles, 0);
			mesh.RecalculateBounds();
			Host.Log.LogInfo("IT dung: the head " + mesh.name + ": " + num + " red faces at the sides drawn dark.");
		}
	}

	private static Vector3[] EyeCentres(Mesh mesh, string texture)
	{
		Texture2D texture2D = Models.SmoothTexture(texture);
		if (texture2D == null)
		{
			return null;
		}
		Color32[] pixels = texture2D.GetPixels32();
		int width = texture2D.width;
		int height = texture2D.height;
		Vector3[] vertices = mesh.vertices;
		Vector2[] uv = mesh.uv;
		int[] triangles = mesh.triangles;
		Vector3 zero = Vector3.zero;
		Vector3 zero2 = Vector3.zero;
		int num = 0;
		int num2 = 0;
		for (int i = 0; i + 2 < triangles.Length; i += 3)
		{
			Vector2 uv2 = (uv[triangles[i]] + uv[triangles[i + 1]] + uv[triangles[i + 2]]) / 3f;
			Vector3 vector = (vertices[triangles[i]] + vertices[triangles[i + 1]] + vertices[triangles[i + 2]]) / 3f;
			if (!(vector.z < 0.15f) && IsRed(pixels[TexelOf(uv2, width, height)]))
			{
				if (vector.x < 0f)
				{
					zero += vector;
					num++;
				}
				else
				{
					zero2 += vector;
					num2++;
				}
			}
		}
		List<Vector3> list = new List<Vector3>();
		if (num > 0)
		{
			list.Add(zero / num);
		}
		if (num2 > 0)
		{
			list.Add(zero2 / num2);
		}
		if (list.Count <= 0)
		{
			return null;
		}
		return list.ToArray();
	}

	private static Texture2D Lift(Texture2D src, out Texture2D glow)
	{
		if (liftedColour != null && liftedGlow != null)
		{
			glow = liftedGlow;
			return liftedColour;
		}
		int width = src.width;
		int height = src.height;
		Color32[] pixels = src.GetPixels32();
		Color32[] array = new Color32[pixels.Length];
		Color32[] array2 = new Color32[pixels.Length];
		for (int i = 0; i < pixels.Length; i++)
		{
			Color32 color = pixels[i];
			if (IsRed(color))
			{
				array[i] = color;
				array2[i] = ((color.r > 110 && (float)(int)color.r > 1.8f * (float)(int)color.g && (float)(int)color.r > 1.8f * (float)(int)color.b) ? color : new Color32(0, 0, 0, byte.MaxValue));
				continue;
			}
			float num = (float)(int)color.r / 255f;
			float num2 = (float)(int)color.g / 255f;
			float num3 = (float)(int)color.b / 255f;
			float num4 = 0.299f * num + 0.587f * num2 + 0.114f * num3;
			num = num4 + (num - num4) * 1.15f;
			num2 = num4 + (num2 - num4) * 1.15f;
			num3 = num4 + (num3 - num4) * 1.15f;
			array[i] = new Color32((byte)(Mathf.Clamp01((num - 0.5f) * 1.25f + 0.54f) * 255f), (byte)(Mathf.Clamp01((num2 - 0.5f) * 1.25f + 0.54f) * 255f), (byte)(Mathf.Clamp01((num3 - 0.5f) * 1.25f + 0.54f) * 255f), byte.MaxValue);
			array2[i] = new Color32(0, 0, 0, byte.MaxValue);
		}
		liftedColour = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: true)
		{
			name = "IT dung warrior head lifted",
			filterMode = FilterMode.Bilinear,
			wrapMode = TextureWrapMode.Clamp,
			anisoLevel = 2
		};
		liftedColour.SetPixels32(array);
		liftedColour.Apply(updateMipmaps: true);
		liftedGlow = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: true)
		{
			name = "IT dung warrior head glow",
			filterMode = FilterMode.Bilinear,
			wrapMode = TextureWrapMode.Clamp
		};
		liftedGlow.SetPixels32(array2);
		liftedGlow.Apply(updateMipmaps: true);
		glow = liftedGlow;
		return liftedColour;
	}

	private static Vector2 DarkUv(string texture)
	{
		Texture2D texture2D = Models.SmoothTexture(texture);
		Vector2 result = new Vector2(0.5f, 0.5f);
		if (texture2D == null)
		{
			return result;
		}
		Color32[] pixels = texture2D.GetPixels32();
		int width = texture2D.width;
		int height = texture2D.height;
		int num = int.MaxValue;
		for (int i = 0; i + 4 <= height; i += 4)
		{
			for (int j = 0; j + 4 <= width; j += 4)
			{
				int num2 = 0;
				for (int k = 0; k < 4; k++)
				{
					for (int l = 0; l < 4; l++)
					{
						Color32 color = pixels[(i + k) * width + j + l];
						num2 += color.r + color.g + color.b;
					}
				}
				if (num2 < num)
				{
					num = num2;
					result = new Vector2(((float)j + 2f) / (float)width, ((float)i + 2f) / (float)height);
				}
			}
		}
		return result;
	}

	private static void Link(Dictionary<int, List<int>> next, int a, int b)
	{
		if (!next.TryGetValue(a, out var value))
		{
			value = (next[a] = new List<int>());
		}
		value.Add(b);
	}

	private static void CloseHoles(Mesh mesh, string texture)
	{
		if (!closed.Add(mesh))
		{
			return;
		}
		Vector3[] vertices = mesh.vertices;
		int[] triangles = mesh.triangles;
		int[] array = new int[vertices.Length];
		List<int> list = new List<int>();
		Dictionary<Vector3Int, int> dictionary = new Dictionary<Vector3Int, int>();
		for (int i = 0; i < vertices.Length; i++)
		{
			Vector3Int key = new Vector3Int(Mathf.RoundToInt(vertices[i].x * 1000f), Mathf.RoundToInt(vertices[i].y * 1000f), Mathf.RoundToInt(vertices[i].z * 1000f));
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = list.Count);
				list.Add(i);
			}
			array[i] = value;
		}
		long num = list.Count;
		HashSet<long> hashSet = new HashSet<long>();
		Dictionary<long, int> dictionary2 = new Dictionary<long, int>();
		for (int j = 0; j + 2 < triangles.Length; j += 3)
		{
			long num2 = array[triangles[j]];
			long num3 = array[triangles[j + 1]];
			long num4 = array[triangles[j + 2]];
			if (num2 == num3 || num3 == num4 || num2 == num4)
			{
				continue;
			}
			long num5 = Math.Min(num2, Math.Min(num3, num4));
			long num6 = Math.Max(num2, Math.Max(num3, num4));
			long num7 = num2 + num3 + num4 - num5 - num6;
			if (hashSet.Add((num5 * num + num7) * num + num6))
			{
				long[][] array2 = new long[3][]
				{
					new long[2] { num2, num3 },
					new long[2] { num3, num4 },
					new long[2] { num4, num2 }
				};
				foreach (long[] array3 in array2)
				{
					long key2 = Math.Min(array3[0], array3[1]) * num + Math.Max(array3[0], array3[1]);
					dictionary2.TryGetValue(key2, out var value2);
					dictionary2[key2] = value2 + 1;
				}
			}
		}
		Dictionary<int, List<int>> dictionary3 = new Dictionary<int, List<int>>();
		foreach (KeyValuePair<long, int> item5 in dictionary2)
		{
			if (item5.Value == 1)
			{
				int num8 = (int)(item5.Key / num);
				int num9 = (int)(item5.Key % num);
				Link(dictionary3, num8, num9);
				Link(dictionary3, num9, num8);
			}
		}
		if (dictionary3.Count == 0)
		{
			return;
		}
		Vector3 center = mesh.bounds.center;
		Vector2 item = DarkUv(texture);
		List<Vector3> list2 = new List<Vector3>();
		List<Vector3> list3 = new List<Vector3>();
		List<Vector2> list4 = new List<Vector2>();
		List<int> list5 = new List<int>();
		HashSet<int> hashSet2 = new HashSet<int>();
		int num10 = 0;
		foreach (int item6 in new List<int>(dictionary3.Keys))
		{
			if (hashSet2.Contains(item6))
			{
				continue;
			}
			List<int> list6 = new List<int>();
			int num11 = -1;
			int num12 = item6;
			while (num12 >= 0 && hashSet2.Add(num12))
			{
				list6.Add(num12);
				int num13 = -1;
				foreach (int item7 in dictionary3[num12])
				{
					if (item7 != num11 && !hashSet2.Contains(item7))
					{
						num13 = item7;
						break;
					}
				}
				num11 = num12;
				num12 = num13;
			}
			if (list6.Count < 3)
			{
				continue;
			}
			num10++;
			Vector3 zero = Vector3.zero;
			foreach (int item8 in list6)
			{
				zero += vertices[list[item8]];
			}
			zero /= (float)list6.Count;
			int num14 = vertices.Length + list2.Count;
			foreach (int item9 in list6)
			{
				Vector3 vector = vertices[list[item9]];
				list2.Add(vector);
				list3.Add((vector - center).normalized);
				list4.Add(item);
			}
			Vector3 vector2 = zero - center;
			list2.Add(zero);
			list3.Add((vector2.sqrMagnitude > 1E-06f) ? vector2.normalized : Vector3.up);
			list4.Add(item);
			int item2 = num14 + list6.Count;
			for (int l = 0; l < list6.Count; l++)
			{
				int item3 = num14 + l;
				int item4 = num14 + (l + 1) % list6.Count;
				list5.Add(item3);
				list5.Add(item4);
				list5.Add(item2);
				list5.Add(item4);
				list5.Add(item3);
				list5.Add(item2);
			}
		}
		if (list2.Count != 0)
		{
			List<Vector3> list7 = new List<Vector3>(vertices);
			list7.AddRange(list2);
			List<Vector3> list8 = new List<Vector3>(mesh.normals);
			list8.AddRange(list3);
			List<Vector2> list9 = new List<Vector2>(mesh.uv);
			list9.AddRange(list4);
			List<int> list10 = new List<int>(triangles);
			list10.AddRange(list5);
			mesh.SetVertices(list7);
			mesh.SetNormals(list8);
			mesh.SetUVs(0, list9);
			mesh.SetTriangles(list10, 0);
			mesh.RecalculateBounds();
			Host.Log.LogInfo("IT dung: the head " + mesh.name + " had " + num10 + " open loop(s), closed with " + list5.Count / 6 + " dark faces.");
		}
	}
}
