using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Quests;

internal static class QuestRite
{
	internal const string Quest = "ylva_05_what_the_mountain_answered";

	internal const string StatuePrefab = "IT_RiteStatue";

	internal const string DrakePrefab = "IT_RiteDrake";

	internal const string HeartPrefab = "IT_RiteHearts";

	internal const int RiteStep = 2;

	internal const float KneelSeconds = 30f;

	internal const float HeartEvery = 2f;

	internal const float DrakeFrom = 40f;

	internal const float DrakeStands = 8f;

	internal const float DrakeHigh = 2.5f;

	internal const float LeaveSeconds = 15f;

	internal const float Lead = 1.5f;

	internal const float MelodySeconds = 83f;

	private const int Version = 2;

	internal const string VersionKey = "it_rite_ver";

	private const string GhostKey = "it_rite_until";

	internal const string CenterKey = "it_rite_center";

	internal const string AngleKey = "it_rite_angle";

	internal const string BornKey = "it_rite_born";

	private static readonly AccessTools.FieldRef<Character, ZNetView> View = AccessTools.FieldRefAccess<Character, ZNetView>("m_nview");

	private static readonly MethodInfo EndEmote = AccessTools.Method(typeof(Player), "StopEmote");

	private static float seenSince = -1f;

	private static QuestRiteStatue altar;

	private static float since;

	private static float nextHearts;

	private static float nextKneel;

	private static bool ownCall;

	private static readonly List<QuestRiteDrake> drakes = new List<QuestRiteDrake>();

	private static float toPlayerAngle;

	private static bool called;

	private static Mesh mesh;

	private static Mesh hull;

	private static Material skin;

	internal static AudioClip Melody;

	private static bool loading;

	internal static long Now => ZNet.instance.GetTime().Ticks;

	internal static bool OwnCall => ownCall;

	internal static bool Old(ZDO zdo)
	{
		return zdo.GetInt("it_rite_ver") < 2;
	}

	internal static void Register()
	{
		GameObject gameObject = PrefabManager.Instance.CreateEmptyPrefab("IT_RiteStatue");
		Component[] components = gameObject.GetComponents<Component>();
		foreach (Component component in components)
		{
			if (component is MeshRenderer || component is MeshFilter || component is Collider)
			{
				UnityEngine.Object.DestroyImmediate(component);
			}
		}
		ZNetView component2 = gameObject.GetComponent<ZNetView>();
		component2.m_persistent = true;
		component2.m_distant = false;
		gameObject.AddComponent<QuestRiteStatue>();
		PrefabManager.Instance.AddPrefab(new CustomPrefab(gameObject, fixReference: false));
		GameObject gameObject2 = PrefabManager.Instance.CreateClonedPrefab("IT_RiteDrake", "Hatchling");
		gameObject2.GetComponent<ZNetView>().m_persistent = false;
		BaseAI component3 = gameObject2.GetComponent<BaseAI>();
		if ((bool)component3)
		{
			component3.enabled = false;
		}
		gameObject2.GetComponent<Character>().m_flying = true;
		gameObject2.GetComponent<Character>().m_aiSkipTarget = true;
		gameObject2.AddComponent<QuestRiteDrake>();
		PrefabManager.Instance.AddPrefab(new CustomPrefab(gameObject2, fixReference: false));
		GameObject gameObject3 = PrefabManager.Instance.CreateClonedPrefab("IT_RiteHearts", "fx_boar_pet");
		ZSFX[] componentsInChildren = gameObject3.GetComponentsInChildren<ZSFX>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		AudioSource[] componentsInChildren2 = gameObject3.GetComponentsInChildren<AudioSource>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
		}
		PrefabManager.Instance.AddPrefab(new CustomPrefab(gameObject3, fixReference: false));
	}

	internal static double Since(long ticks)
	{
		return (ZNet.instance.GetTime() - new DateTime(ticks)).TotalSeconds;
	}

	internal static void Altar(Player player, QuestDef q)
	{
		Vector2? vector = QuestProgress.Vec(q, "site");
		if (!vector.HasValue || !ZNetScene.instance || !ZoneSystem.instance)
		{
			return;
		}
		Vector3 at = new Vector3(vector.Value.x, player.transform.position.y, vector.Value.y);
		if (QuestObjectives.Flat(at, player.transform.position) > 80f || !ZNetScene.instance.IsAreaReady(at))
		{
			seenSince = -1f;
		}
		else
		{
			if (QuestRiteStatue.All.Any((QuestRiteStatue s) => (bool)s && QuestObjectives.Flat(s.transform.position, at) <= 30f))
			{
				return;
			}
			if (seenSince < 0f)
			{
				seenSince = Time.time;
			}
			else
			{
				if (Time.time - seenSince < 3f)
				{
					return;
				}
				seenSince = -1f;
				GameObject prefab = ZNetScene.instance.GetPrefab("IT_RiteStatue");
				if ((bool)prefab)
				{
					float num = float.MaxValue;
					for (int num2 = 0; num2 < 9; num2++)
					{
						Vector3 p = ((num2 == 0) ? at : (at + Quaternion.Euler(0f, (float)num2 * 45f, 0f) * Vector3.forward * 0.8f));
						num = Mathf.Min(num, ZoneSystem.instance.GetGroundHeight(p));
					}
					at.y = num;
					Vector2? vector2 = QuestProgress.Vec(q, "o");
					Vector3 forward = (vector2.HasValue ? new Vector3(vector2.Value.x - at.x, 0f, vector2.Value.y - at.z) : Vector3.forward);
					UnityEngine.Object.Instantiate(prefab, at, (forward.sqrMagnitude > 0.01f) ? Quaternion.LookRotation(forward) : Quaternion.identity).GetComponent<ZNetView>().GetZDO()
						.Set("it_rite_ver", 2);
					ImmersiveTrader.Plugin.Log.Check("Quest " + q.Id + ": the statue stands on the summit at " + at.ToString("F0") + ".");
				}
			}
		}
	}

	internal static bool Held(Character c)
	{
		if ((bool)altar && (bool)c)
		{
			return c == Player.m_localPlayer;
		}
		return false;
	}

	internal static bool CanOffer()
	{
		QuestDef questDef = QuestCatalog.Get("ylva_05_what_the_mountain_answered");
		if (questDef != null && !altar && (bool)Player.m_localPlayer && QuestProgress.GetState(questDef) == QuestState.Active)
		{
			return QuestProgress.Step(questDef) == 2;
		}
		return false;
	}

	internal static void Begin(QuestRiteStatue statue)
	{
		Player localPlayer = Player.m_localPlayer;
		Vector3 position = statue.transform.position;
		Vector3 vector = position - localPlayer.transform.position;
		vector.y = 0f;
		if (vector.sqrMagnitude > 0.01f)
		{
			Quaternion rotation = Quaternion.LookRotation(vector.normalized);
			localPlayer.transform.rotation = rotation;
			Rigidbody component = localPlayer.GetComponent<Rigidbody>();
			if ((bool)component)
			{
				component.rotation = rotation;
			}
		}
		EndEmote?.Invoke(localPlayer, null);
		altar = statue;
		since = Time.time + 1.5f;
		nextHearts = since;
		nextKneel = Time.time + 0.8f;
		toPlayerAngle = Mathf.Atan2(0f - vector.x, 0f - vector.z) * 57.29578f;
		called = false;
		drakes.Clear();
		Ghost(localPlayer, Now + TimeSpan.FromSeconds(32.5).Ticks);
		statue.PlayMusic();
		ImmersiveTrader.Plugin.Log.Check("Quest ylva_05_what_the_mountain_answered: the rite begins at " + position.ToString("F0") + ".");
	}

	private static void CallDrakes(Vector3 at)
	{
		called = true;
		GameObject prefab = ZNetScene.instance.GetPrefab("IT_RiteDrake");
		if ((bool)prefab)
		{
			for (int i = 0; i < 3; i++)
			{
				float num = toPlayerAngle + 60f + (float)i * 120f;
				Vector3 position = at + Quaternion.Euler(0f, num, 0f) * Vector3.forward * 40f + Vector3.up * 12f;
				GameObject gameObject = UnityEngine.Object.Instantiate(prefab, position, Quaternion.Euler(0f, num + 180f, 0f));
				ZDO zDO = gameObject.GetComponent<ZNetView>().GetZDO();
				zDO.Persistent = false;
				zDO.Set("it_rite_center", at);
				zDO.Set("it_rite_angle", num);
				zDO.Set("it_rite_born", Now);
				gameObject.GetComponent<Character>().SetTamed(tamed: true);
				drakes.Add(gameObject.GetComponent<QuestRiteDrake>());
			}
		}
		ImmersiveTrader.Plugin.Log.Check("Quest ylva_05_what_the_mountain_answered: " + drakes.Count + " drakes called.");
	}

	internal static void Tick()
	{
		Player localPlayer = Player.m_localPlayer;
		QuestDef questDef = QuestCatalog.Get("ylva_05_what_the_mountain_answered");
		if (!localPlayer || localPlayer.IsDead() || questDef == null || QuestProgress.GetState(questDef) != QuestState.Active || QuestProgress.Step(questDef) != 2)
		{
			Stop("broken off");
			return;
		}
		if (Time.time >= nextKneel && !localPlayer.InEmote())
		{
			nextKneel = Time.time + 1f;
			ownCall = true;
			try
			{
				localPlayer.StartEmote("kneel");
			}
			finally
			{
				ownCall = false;
			}
		}
		if (!called && Time.time >= since)
		{
			CallDrakes(altar.transform.position);
		}
		if (Time.time >= nextHearts)
		{
			nextHearts = Time.time + 2f;
			Hearts(altar.transform.position + Vector3.up * 2.3f);
			foreach (QuestRiteDrake drake in drakes)
			{
				if ((bool)drake && drake.Standing)
				{
					Hearts(drake.transform.position + Vector3.up * 1.2f);
				}
			}
		}
		if (!(Time.time - since < 30f))
		{
			Stop("done");
			QuestObjectives.Take("IT_MountainSpirit", 1);
			QuestObjectives.Done(questDef);
		}
	}

	internal static void Stop(string how)
	{
		if ((object)altar == null)
		{
			return;
		}
		altar = null;
		Player localPlayer = Player.m_localPlayer;
		if ((bool)localPlayer && !localPlayer.IsDead())
		{
			Ghost(localPlayer, 0L);
			ownCall = true;
			try
			{
				EndEmote?.Invoke(localPlayer, null);
			}
			finally
			{
				ownCall = false;
			}
		}
		ImmersiveTrader.Plugin.Log.Check("Quest ylva_05_what_the_mountain_answered: the rite is " + how + " after " + Mathf.Max(0f, Time.time - since).ToString("F0") + " s of the melody.");
	}

	private static void Ghost(Player player, long until)
	{
		ZNetView zNetView = View(player);
		if ((bool)zNetView && zNetView.IsValid())
		{
			zNetView.GetZDO().Set("it_rite_until", until);
		}
	}

	internal static bool Unseen(Player player)
	{
		ZNetView zNetView = View(player);
		if (!zNetView || !zNetView.IsValid() || !ZNet.instance)
		{
			return false;
		}
		long num = zNetView.GetZDO().GetLong("it_rite_until", 0L);
		if (num != 0L)
		{
			return num > Now;
		}
		return false;
	}

	private static void Hearts(Vector3 at)
	{
		GameObject gameObject = (ZNetScene.instance ? ZNetScene.instance.GetPrefab("IT_RiteHearts") : null);
		if ((bool)gameObject)
		{
			UnityEngine.Object.Instantiate(gameObject, at, Quaternion.identity);
		}
	}

	private static byte[] Bytes(string name)
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ImmersiveTrader.Rite." + name);
		using MemoryStream memoryStream = new MemoryStream();
		if (stream == null)
		{
			throw new FileNotFoundException("missing resource " + name);
		}
		stream.CopyTo(memoryStream);
		byte[] array = memoryStream.ToArray();
		if (array.Length < 3 || array[0] != 31 || array[1] != 139)
		{
			return array;
		}
		using MemoryStream memoryStream2 = new MemoryStream();
		using (GZipStream gZipStream = new GZipStream(new MemoryStream(array), CompressionMode.Decompress))
		{
			gZipStream.CopyTo(memoryStream2);
		}
		return memoryStream2.ToArray();
	}

	private static Texture2D Picture(string name, bool linear)
	{
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true, linear);
		if (!texture2D.LoadImage(Bytes(name)))
		{
			throw new InvalidDataException(name);
		}
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.anisoLevel = 4;
		if (!linear)
		{
			try
			{
				texture2D.Compress(highQuality: false);
				texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			}
			catch (Exception)
			{
			}
		}
		return texture2D;
	}

	private static void Model()
	{
		if ((bool)QuestRite.mesh)
		{
			return;
		}
		BinaryReader r = new BinaryReader(new MemoryStream(Bytes("statue.bin")));
		try
		{
			if (Encoding.ASCII.GetString(r.ReadBytes(8)) != "COAHS100")
			{
				throw new InvalidDataException("statue.bin: bad header");
			}
			int num = r.ReadInt32();
			int n = r.ReadInt32();
			int n2 = r.ReadInt32();
			int n3 = r.ReadInt32();
			Vector3[] vertices = Vectors(num);
			Vector3[] normals = Vectors(num);
			Vector2[] array = new Vector2[num];
			for (int i = 0; i < num; i++)
			{
				array[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
			}
			Mesh mesh = new Mesh
			{
				name = "IT rite statue"
			};
			if (num > 65000)
			{
				mesh.indexFormat = IndexFormat.UInt32;
			}
			mesh.vertices = vertices;
			mesh.normals = normals;
			mesh.uv = array;
			mesh.triangles = Ints(n);
			mesh.RecalculateBounds();
			mesh.RecalculateTangents();
			hull = new Mesh
			{
				name = "IT rite statue collider",
				vertices = Vectors(n2),
				triangles = Ints(n3)
			};
			hull.RecalculateBounds();
			hull.RecalculateNormals();
			QuestRite.mesh = mesh;
		}
		finally
		{
			if (r != null)
			{
				((IDisposable)r).Dispose();
			}
		}
		int[] Ints(int num2)
		{
			int[] array2 = new int[num2];
			for (int j = 0; j < num2; j++)
			{
				array2[j] = r.ReadInt32();
			}
			return array2;
		}
		Vector3[] Vectors(int num2)
		{
			Vector3[] array2 = new Vector3[num2];
			for (int j = 0; j < num2; j++)
			{
				array2[j] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
			}
			return array2;
		}
	}

	private static Material Skin()
	{
		if ((bool)skin)
		{
			return skin;
		}
		Material material = null;
		string[] array = new string[2] { "JotunWarrior", "StoneGolem" };
		foreach (string name in array)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(name);
			if ((bool)prefab)
			{
				SkinnedMeshRenderer[] componentsInChildren = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
				material = (from x in componentsInChildren.Where((SkinnedMeshRenderer x) => x.name == "bodymale").Concat(componentsInChildren)
					select x.sharedMaterial).FirstOrDefault((Material x) => x);
				if ((bool)material)
				{
					break;
				}
			}
		}
		Material material2 = (material ? new Material(material) : new Material(Shader.Find("Standard")));
		material2.name = "IT rite stone";
		material2.mainTexture = Picture("statue.jpg", linear: false);
		material2.color = Color.white;
		if (material2.HasProperty("_BumpMap"))
		{
			material2.SetTexture("_BumpMap", Picture("statue_n.jpg", linear: true));
			if (material2.HasProperty("_BumpScale"))
			{
				material2.SetFloat("_BumpScale", 1f);
			}
			material2.EnableKeyword("_NORMALMAP");
		}
		array = new string[2] { "_MetallicGlossMap", "_EmissionMap" };
		foreach (string name2 in array)
		{
			if (material2.HasProperty(name2))
			{
				material2.SetTexture(name2, null);
			}
		}
		material2.DisableKeyword("_METALLICGLOSSMAP");
		material2.DisableKeyword("_EMISSION");
		array = new string[6] { "_Metallic", "_MetalGloss", "_UseGlossmap", "_Hue", "_Saturation", "_Value" };
		foreach (string name3 in array)
		{
			if (material2.HasProperty(name3))
			{
				material2.SetFloat(name3, 0f);
			}
		}
		array = new string[2] { "_Glossiness", "_GlossMapScale" };
		foreach (string name4 in array)
		{
			if (material2.HasProperty(name4))
			{
				material2.SetFloat(name4, 0.06f);
			}
		}
		if (material2.HasProperty("_EmissionColor"))
		{
			material2.SetColor("_EmissionColor", Color.black);
		}
		return skin = material2;
	}

	internal static void Dress(Transform statue)
	{
		Model();
		int layer = LayerMask.NameToLayer("piece");
		GameObject gameObject = new GameObject("visual");
		gameObject.layer = layer;
		gameObject.transform.SetParent(statue, worldPositionStays: false);
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		gameObject.AddComponent<MeshRenderer>().sharedMaterial = Skin();
		GameObject gameObject2 = new GameObject("collider");
		gameObject2.layer = layer;
		gameObject2.transform.SetParent(statue, worldPositionStays: false);
		gameObject2.AddComponent<MeshCollider>().sharedMesh = hull;
	}

	internal static void LoadMelody(MonoBehaviour on)
	{
		if ((bool)Melody || loading)
		{
			return;
		}
		loading = true;
		try
		{
			string text = Path.Combine(Paths.CachePath, "it_rite_music.mp3");
			Directory.CreateDirectory(Paths.CachePath);
			byte[] array = Bytes("rite_music.mp3");
			if (!File.Exists(text) || new FileInfo(text).Length != array.Length)
			{
				File.WriteAllBytes(text, array);
			}
			on.StartCoroutine(Fetch(text));
		}
		catch (Exception ex)
		{
			ImmersiveTrader.Plugin.Log.Check("The statue's melody is not available: " + ex.Message);
		}
	}

	private static IEnumerator Fetch(string path)
	{
		using UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, AudioType.MPEG);
		yield return request.SendWebRequest();
		if (request.result != UnityWebRequest.Result.Success)
		{
			ImmersiveTrader.Plugin.Log.Check("The statue's melody was not loaded: " + request.error);
			yield break;
		}
		Melody = DownloadHandlerAudioClip.GetContent(request);
		if ((bool)Melody)
		{
			Melody.name = "IT rite melody";
			ImmersiveTrader.Plugin.Log.Check("The statue's melody is loaded, " + Melody.length.ToString("F0") + " s.");
		}
	}

	internal static void LoadStopped()
	{
		if (!Melody)
		{
			loading = false;
		}
	}
}
