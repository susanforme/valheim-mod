using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal sealed class PondWater : MonoBehaviour
{
	internal sealed class TerrainGuard
	{
		internal TerrainComp Comp;

		internal readonly List<int> Heights = new List<int>();

		internal readonly List<float> Levels = new List<float>();

		internal readonly List<float> Smooths = new List<float>();

		internal readonly List<bool> Modified = new List<bool>();

		internal readonly List<int> Paints = new List<int>();

		internal readonly List<Color> Colours = new List<Color>();

		internal readonly List<bool> Painted = new List<bool>();
	}

	[HarmonyPatch(typeof(Game), "Start")]
	private static class Game_Start_Patch
	{
		private static void Prefix()
		{
			ZRoutedRpc.instance?.Register<ZPackage>(NetworkProtocol.HoePondProtected, (sender, packet) =>
			{
				if (!Settings.Dedicated && LandscapeTools.Enabled && packet?.Size() == 4 && NetworkProtocol.TryReadHeader(packet)) ShowProtected();
			});
		}
	}

	[HarmonyPatch(typeof(TerrainComp), "RPC_ApplyOperation")]
	private static class TerrainComp_RPC_ApplyOperation_Patch
	{
		private static void Prefix(long sender)
		{
			_operationSender = sender;
		}

		private static void Finalizer()
		{
			_operationSender = 0L;
		}
	}

	[HarmonyPatch(typeof(TerrainComp), "InternalDoOperation")]
	private static class TerrainComp_InternalDoOperation_Patch
	{
		private static void Prefix(TerrainComp __instance, out TerrainGuard __state)
		{
			__state = Guard(__instance);
		}

		private static void Postfix(TerrainGuard __state)
		{
			if (Restore(__state))
			{
				TellProtected(_operationSender);
			}
		}
	}

	[HarmonyPatch(typeof(ZNetScene), "OnZDODestroyed")]
	private static class ZNetScene_OnZDODestroyed_Patch
	{
		private static void Prefix(ZNetScene __instance, ZDO zdo)
		{
			ZNetView zNetView = __instance.FindInstance(zdo);
			PondWater pondWater = ((zNetView != null) ? zNetView.GetComponent<PondWater>() : null);
			if (pondWater != null)
			{
				TerrainUndo.Forget(pondWater.transform.position, pondWater.m_reach);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
	private static class Player_UpdatePlacementGhost_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static void Postfix(Player __instance, GameObject ___m_placementGhost)
		{
			PondWater pondWater = ((__instance == Player.m_localPlayer) ? GhostPond(___m_placementGhost) : null);
			if (pondWater != null && pondWater.Blocked() != null)
			{
				___m_placementGhost.GetComponent<Piece>().SetInvalidPlacementHeightlight(enabled: true);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "TryPlacePiece")]
	private static class Player_TryPlacePiece_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static bool Prefix(Player __instance, GameObject ___m_placementGhost, ref bool __result)
		{
			PondWater pondWater = GhostPond(___m_placementGhost);
			string text = ((pondWater != null) ? pondWater.Blocked() : null);
			if (text == null)
			{
				return true;
			}
			__instance.Message(MessageHud.MessageType.Center, text);
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Piece), "SetCreator")]
	private static class Piece_SetCreator_Patch
	{
		private static void Postfix(Piece __instance)
		{
			PondWater component = __instance.GetComponent<PondWater>();
			if (component != null)
			{
				component.MarkPlaced();
			}
		}
	}

	internal const string PiecePrefix = "mm_place_pond_";

	private const string WaterMarkerName = "pond_water_01";

	private const string LevelMarkerName = "water_level";

	private const string VanillaLiquidName = "WaterLiquid";

	private const float FlatFraction = 0.35f;

	private const float Freeboard = 0.01f;

	private const float LiquidMargin = 2f;

	private const float TerrainTimeout = 30f;

	private const float TerrainPoll = 0.5f;

	private const int StateNone = 0;

	private const int StatePlaced = 1;

	private const int StateDug = 2;

	private static readonly int StateHash = SaveKeys.HoePondState.GetStableHashCode();

	private static readonly int LevelHash = SaveKeys.HoePondLevel.GetStableHashCode();

	private static readonly int FishStartHash = SaveKeys.HoePondFishStart.GetStableHashCode();

	private static readonly int UndoHash = SaveKeys.HoePondUndo.GetStableHashCode();

	private const int UndoVersion = 1;

	private static readonly int AddSnowId = Shader.PropertyToID("_AddSnow");

	private static readonly AccessTools.FieldRef<LiquidVolume, List<float>> Depths = AccessTools.FieldRefAccess<LiquidVolume, List<float>>("m_depths");

	private static readonly AccessTools.FieldRef<LiquidVolume, object> MeshDataLock = AccessTools.FieldRefAccess<LiquidVolume, object>("m_meshDataLock");

	public GameObject m_liquidPrefab;

	public float[] m_inner;

	public float[] m_outer;

	public float m_radius = 4f;

	public float m_reach = 5f;

	private const int ProfileSteps = 72;

	private const float PondGap = 1f;

	private ZNetView _nview;

	private Transform _marker;

	private Transform _levelMarker;

	private bool _started;

	private bool _building;

	private GameObject _water;

	private static readonly List<PondWater> Loaded = new List<PondWater>();

	private const float ProtectedMessageInterval = 0.5f;

	private const string ProtectedRpc = NetworkProtocol.HoePondProtected;

	private static float _protectedMessageAt = -1f;

	private static long _operationSender;

	private static readonly int BlockerMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid");

	private LiquidVolume LiquidTemplate
	{
		get
		{
			if (!(m_liquidPrefab != null))
			{
				return null;
			}
			return m_liquidPrefab.GetComponent<LiquidVolume>();
		}
	}

	private Vector3 WaterPosition => base.transform.position;

	internal static void Setup(GameObject prefab)
	{
		Transform transform = FindChild(prefab.transform, "pond_water_01");
		if (transform == null)
		{
			AllInOnePlugin.Log.LogWarning("Pond \"" + prefab.name + "\" has no \"pond_water_01\" child; it will not dig or fill.");
			return;
		}
		GameObject prefab2 = PrefabManager.Cache.GetPrefab<GameObject>("WaterLiquid");
		if (prefab2 == null || prefab2.GetComponent<LiquidVolume>() == null)
		{
			AllInOnePlugin.Log.LogWarning("Could not find the vanilla \"WaterLiquid\" prefab; ponds will dig but not fill.");
		}
		PondWater pondWater = prefab.GetComponent<PondWater>();
		if (pondWater == null)
		{
			pondWater = prefab.AddComponent<PondWater>();
		}
		pondWater.m_reach = Reach(prefab);
		if (Profiles(prefab, out pondWater.m_inner, out pondWater.m_outer))
		{
			pondWater.m_radius = Mathf.Max(pondWater.m_inner);
			pondWater.m_reach = Mathf.Max(pondWater.m_outer);
		}
		else
		{
			pondWater.m_inner = (pondWater.m_outer = null);
			pondWater.m_radius = pondWater.m_reach * 0.8f;
		}
		if (FindChild(prefab.transform, "water_level") == null)
		{
			AllInOnePlugin.Log.LogWarning("Pond \"" + prefab.name + "\" has no \"water_level\" child; its water will settle just under the ground around it.");
		}
		if (prefab2 != null && prefab2.GetComponent<LiquidVolume>() != null)
		{
			pondWater.m_liquidPrefab = CreateLiquidPrefab(prefab, transform, prefab2, pondWater.m_reach);
		}
		if (!Settings.Dedicated) PondFish.Prefab();
	}

	private static float Reach(GameObject prefab)
	{
		float num = 0f;
		MeshFilter[] componentsInChildren = prefab.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if (meshFilter.sharedMesh != null)
			{
				num = Mathf.Max(num, HorizontalReach(prefab.transform, meshFilter.transform, meshFilter.sharedMesh.bounds));
			}
		}
		if (!(num > 0f))
		{
			return 4f;
		}
		return num;
	}

	private static bool Profiles(GameObject prefab, out float[] inner, out float[] outer)
	{
		inner = new float[72];
		outer = new float[72];
		for (int i = 0; i < 72; i++)
		{
			inner[i] = float.MaxValue;
		}
		MeshFilter[] componentsInChildren = prefab.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			Mesh sharedMesh = meshFilter.sharedMesh;
			if (sharedMesh == null)
			{
				continue;
			}
			if (!sharedMesh.isReadable)
			{
				return false;
			}
			Vector3[] vertices = sharedMesh.vertices;
			foreach (Vector3 position in vertices)
			{
				Vector3 vector = prefab.transform.InverseTransformPoint(meshFilter.transform.TransformPoint(position));
				float magnitude = new Vector2(vector.x, vector.z).magnitude;
				if (!(magnitude < 0.5f))
				{
					int num = Mathf.FloorToInt(Turn(vector.x, vector.z) * 72f) % 72;
					inner[num] = Mathf.Min(inner[num], magnitude);
					outer[num] = Mathf.Max(outer[num], magnitude);
				}
			}
		}
		bool[] array = new bool[72];
		bool flag = false;
		for (int l = 0; l < 72; l++)
		{
			array[l] = inner[l] < float.MaxValue;
			flag |= array[l];
		}
		if (!flag)
		{
			return false;
		}
		for (int m = 0; m < 72; m++)
		{
			if (!array[m])
			{
				int n;
				for (n = 1; !array[(m - n + 72) % 72]; n++)
				{
				}
				int num2;
				for (num2 = 1; !array[(m + num2) % 72]; num2++)
				{
				}
				int num3 = (m - n + 72) % 72;
				int num4 = (m + num2) % 72;
				float t = (float)n / (float)(n + num2);
				inner[m] = Mathf.Lerp(inner[num3], inner[num4], t);
				outer[m] = Mathf.Lerp(outer[num3], outer[num4], t);
			}
		}
		return true;
	}

	private static float Turn(float x, float z)
	{
		float num = Mathf.Atan2(z, x) / ((float)Math.PI * 2f);
		if (!(num < 0f))
		{
			return num;
		}
		return num + 1f;
	}

	private float Edge(float[] profile, float fallback, Vector3 offset)
	{
		if (profile == null || profile.Length != 72)
		{
			return fallback;
		}
		Vector3 vector = base.transform.InverseTransformDirection(new Vector3(offset.x, 0f, offset.z));
		float num = Turn(vector.x, vector.z) * 72f - 0.5f;
		int num2 = Mathf.FloorToInt(num);
		float t = num - (float)num2;
		return Mathf.Lerp(profile[(num2 + 72) % 72], profile[(num2 + 1) % 72], t);
	}

	internal float InnerEdge(Vector3 offset)
	{
		return Edge(m_inner, m_radius, offset);
	}

	private float OuterEdge(Vector3 offset)
	{
		return Edge(m_outer, m_reach, offset);
	}

	private static float Across(Vector3 offset)
	{
		return new Vector2(offset.x, offset.z).magnitude;
	}

	private static GameObject CreateLiquidPrefab(GameObject pondPrefab, Transform marker, GameObject vanilla, float reach)
	{
		string text = pondPrefab.name.Replace("mm_place_", "mm_") + "_water";
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab(text, vanilla);
		if (gameObject == null)
		{
			return null;
		}
		ZNetView[] components = gameObject.GetComponents<ZNetView>();
		for (int i = 0; i < components.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components[i]);
		}
		WearNTear[] components2 = gameObject.GetComponents<WearNTear>();
		for (int i = 0; i < components2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components2[i]);
		}
		Piece[] components3 = gameObject.GetComponents<Piece>();
		for (int i = 0; i < components3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components3[i]);
		}
		float f = Mathf.Max(0f, pondPrefab.transform.InverseTransformPoint(marker.position).y * -1f);
		LiquidVolume component = gameObject.GetComponent<LiquidVolume>();
		component.m_liquidType = LiquidType.Water;
		component.m_scale = 1f;
		component.m_width = Mathf.CeilToInt(reach + 2f) * 2;
		component.m_maxDepth = Mathf.Ceil(f) + 3f;
		component.m_initialVolume = 0f;
		component.m_groundLayer = LayerMask.GetMask("terrain");
		FitTrigger(gameObject, component, reach);
		WithoutSnow(gameObject);
		return gameObject;
	}

	private static void FitTrigger(GameObject liquid, LiquidVolume volume, float reach)
	{
		float num = Mathf.Min(reach * 2f, (float)volume.m_width * volume.m_scale);
		BoxCollider[] componentsInChildren = liquid.GetComponentsInChildren<BoxCollider>(includeInactive: true);
		foreach (BoxCollider boxCollider in componentsInChildren)
		{
			if (boxCollider.isTrigger)
			{
				boxCollider.center = Vector3.zero;
				boxCollider.size = new Vector3(num, volume.m_maxDepth * 2f, num);
			}
		}
	}

	private static float HorizontalReach(Transform root, Transform child, Bounds bounds)
	{
		float num = 0f;
		for (int i = 0; i < 8; i++)
		{
			Vector3 position = bounds.center + Vector3.Scale(bounds.extents, new Vector3(((i & 1) == 0) ? (-1f) : 1f, ((i & 2) == 0) ? (-1f) : 1f, ((i & 4) == 0) ? (-1f) : 1f));
			Vector3 vector = root.InverseTransformPoint(child.TransformPoint(position));
			num = Mathf.Max(num, new Vector2(vector.x, vector.z).magnitude);
		}
		return num;
	}

	private static void WithoutSnow(GameObject prefab)
	{
		Renderer[] componentsInChildren = prefab.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			Material[] sharedMaterials = renderer.sharedMaterials;
			bool flag = false;
			for (int j = 0; j < sharedMaterials.Length; j++)
			{
				if (sharedMaterials[j] != null && sharedMaterials[j].HasProperty(AddSnowId) && sharedMaterials[j].GetFloat(AddSnowId) != 0f)
				{
					sharedMaterials[j] = new Material(sharedMaterials[j])
					{
						name = sharedMaterials[j].name + " (no snow)"
					};
					sharedMaterials[j].SetFloat(AddSnowId, 0f);
					flag = true;
				}
			}
			if (flag)
			{
				renderer.sharedMaterials = sharedMaterials;
			}
		}
	}

	private static Transform FindChild(Transform root, string name)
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

	private void Awake()
	{
		_nview = GetComponent<ZNetView>();
		_marker = FindChild(base.transform, "pond_water_01");
		_levelMarker = FindChild(base.transform, "water_level");
		WearNTear component = GetComponent<WearNTear>();
		if (component != null)
		{
			component.m_onDestroyed = (Action)Delegate.Combine(component.m_onDestroyed, new Action(RestoreTerrain));
		}
	}

	private void Start()
	{
		_started = true;
		if (_nview != null && _nview.IsValid())
		{
			Loaded.Add(this);
		}
		ResumeBuild();
	}

	private void OnDestroy()
	{
		Loaded.Remove(this);
	}

	internal static bool TryGetWaterLevel(Vector3 point, out float level)
	{
		foreach (PondWater item in Loaded)
		{
			if (!(item == null) && !(item._marker == null) && !(item._nview == null) && item._nview.IsValid() && item._nview.GetZDO().GetInt(StateHash) >= 2)
			{
				Vector3 offset = point - item.transform.position;
				if (Across(offset) <= item.InnerEdge(offset))
				{
					level = item._nview.GetZDO().GetFloat(LevelHash);
					return true;
				}
			}
		}
		level = 0f;
		return false;
	}

	private void MarkPlaced()
	{
		if (LandscapeTools.Enabled && _nview && _nview.IsValid() && _nview.IsOwner() && _nview.GetZDO().GetInt(StateHash) == 0)
		{
			_nview.GetZDO().Set(StateHash, 1);
			if (_started)
			{
				ResumeBuild();
			}
		}
	}

	private void ResumeBuild()
	{
		if (!_building && !(_water != null) && !(_marker == null) && !(_nview == null) && _nview.IsValid() && _nview.GetZDO().GetInt(StateHash) >= 1)
		{
			StartCoroutine(Build());
		}
	}

	private IEnumerator Build()
	{
		_building = true;
		yield return null;
		float[] previous = null;
		float giveUp = Time.time + 30f;
		while (_nview.IsValid() && Time.time < giveUp)
		{
			ZDO zDO = _nview.GetZDO();
			if (zDO.GetInt(StateHash) == 1)
			{
				if (_nview.IsOwner())
				{
					zDO.Set(LevelHash, WaterLevel());
					zDO.Set(FishStartHash, (long)(ZNet.instance.GetTimeSeconds() * 1000.0));
					zDO.Set(UndoHash, Dig());
					zDO.Set(StateHash, 2);
				}
				yield return new WaitForSeconds(0.5f);
				continue;
			}
			if (ZNet.instance != null && ZNet.instance.IsDedicated())
			{
				break;
			}
			float level = zDO.GetFloat(LevelHash);
			float[] array = SampleGround();
			if (array != null && previous != null && Settled(previous, array) && IsDug(array, level))
			{
				Fill(array, level);
				break;
			}
			previous = array;
			yield return new WaitForSeconds(0.5f);
		}
		_building = false;
	}

	private float WaterLevel()
	{
		Vector3 position = base.transform.position;
		float a = ((_levelMarker != null) ? _levelMarker.position.y : (base.transform.position.y - 0.01f));
		float num = float.MaxValue;
		for (int i = 0; i < 72; i++)
		{
			float f = (float)i * (float)Math.PI * 2f / 72f;
			Vector3 vector = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
			Vector3 p = position + vector * InnerEdge(vector);
			if (ZoneSystem.instance.GetGroundHeight(p, out var height))
			{
				num = Mathf.Min(num, height);
			}
		}
		return Mathf.Max(Mathf.Min(a, num - 0.01f), _marker.position.y);
	}

	private byte[] Dig()
	{
		Vector3 position = base.transform.position;
		float y = _marker.position.y;
		float radius = m_radius;
		float min = LandscapeTools.Min();
		float max = LandscapeTools.Max();
		List<ZPackage> list = new List<ZPackage>();
		foreach (Heightmap allHeightmap in Heightmap.GetAllHeightmaps())
		{
			if (allHeightmap == null || allHeightmap.IsDistantLod)
			{
				continue;
			}
			Vector3 position2 = allHeightmap.transform.position;
			float num = (float)allHeightmap.m_width * allHeightmap.m_scale * 0.5f;
			if (position2.x + num < position.x - radius || position2.x - num > position.x + radius || position2.z + num < position.z - radius || position2.z - num > position.z + radius)
			{
				continue;
			}
			TerrainComp andCreateTerrainCompiler = allHeightmap.GetAndCreateTerrainCompiler();
			if (andCreateTerrainCompiler == null || !Terrain_Comp.Initialized(andCreateTerrainCompiler))
			{
				continue;
			}
			ZNetView zNetView = Terrain_Comp.NView(andCreateTerrainCompiler);
			if (zNetView == null || !zNetView.IsValid())
			{
				continue;
			}
			if (!zNetView.IsOwner())
			{
				zNetView.ClaimOwnership();
			}
			if (!zNetView.IsValid() || !zNetView.IsOwner()) continue;
			float[] array = Terrain_Comp.LevelDelta(andCreateTerrainCompiler);
			float[] array2 = Terrain_Comp.SmoothDelta(andCreateTerrainCompiler);
			bool[] array3 = Terrain_Comp.ModifiedHeight(andCreateTerrainCompiler);
			bool[] array4 = Terrain_Comp.ModifiedPaint(andCreateTerrainCompiler);
			Color[] array5 = Terrain_Comp.PaintMask(andCreateTerrainCompiler);
			int num2 = Terrain_Comp.Width(andCreateTerrainCompiler) + 1;
			int num3 = allHeightmap.m_width / 2;
			ZPackage zPackage = new ZPackage();
			int num4 = 0;
			ZPackage zPackage2 = new ZPackage();
			int num5 = 0;
			allHeightmap.WorldToVertex(new Vector3(position.x - radius, 0f, position.z - radius), out var x, out var y2);
			allHeightmap.WorldToVertex(new Vector3(position.x + radius, 0f, position.z + radius), out var x2, out var y3);
			for (int i = Mathf.Max(y2, 0); i <= Mathf.Min(y3, num2 - 1); i++)
			{
				for (int j = Mathf.Max(x, 0); j <= Mathf.Min(x2, num2 - 1); j++)
				{
					Vector3 offset = new Vector3(position2.x + (float)(j - num3) * allHeightmap.m_scale - position.x, 0f, position2.z + (float)(i - num3) * allHeightmap.m_scale - position.z);
					float num6 = InnerEdge(offset);
					float num7 = Across(offset) / num6;
					if (!(num7 > 1f))
					{
						int num8 = i * num2 + j;
						float height = allHeightmap.GetHeight(j, i);
						float num9 = y - position2.y;
						float num10 = ((num7 <= 0.35f) ? num9 : Mathf.Lerp(num9, height, Mathf.SmoothStep(0f, 1f, (num7 - 0.35f) / 0.65f)));
						if (num10 < height - 0.005f)
						{
							zPackage.Write(num8);
							zPackage.Write(array[num8]);
							zPackage.Write(array2[num8]);
							zPackage.Write(array3[num8]);
							num4++;
							array[num8] = Mathf.Clamp(array[num8] + (num10 - height) + array2[num8], min, max);
							array2[num8] = 0f;
							array3[num8] = true;
						}
					}
				}
			}
			allHeightmap.WorldToVertexMask(new Vector3(position.x - radius, 0f, position.z - radius), out x, out y2);
			allHeightmap.WorldToVertexMask(new Vector3(position.x + radius, 0f, position.z + radius), out x2, out y3);
			for (int k = Mathf.Max(y2, 0); k <= Mathf.Min(y3, num2 - 1); k++)
			{
				for (int l = Mathf.Max(x, 0); l <= Mathf.Min(x2, num2 - 1); l++)
				{
					int num11 = k * num2 + l;
					Vector3 offset2 = new Vector3(position2.x + ((float)(l - num3) - 0.5f) * allHeightmap.m_scale - position.x, 0f, position2.z + ((float)(k - num3) - 0.5f) * allHeightmap.m_scale - position.z);
					if (!(Across(offset2) > InnerEdge(offset2)) && num11 < array5.Length)
					{
						zPackage2.Write(num11);
						zPackage2.Write(array5[num11].r);
						zPackage2.Write(array5[num11].g);
						zPackage2.Write(array5[num11].b);
						zPackage2.Write(array5[num11].a);
						zPackage2.Write(array4[num11]);
						num5++;
						Color color = (array4[num11] ? array5[num11] : allHeightmap.GetPaintMask(l, k));
						Color paintMaskDirt = Heightmap.m_paintMaskDirt;
						array5[num11] = new Color(paintMaskDirt.r, paintMaskDirt.g, paintMaskDirt.b, color.a);
						array4[num11] = true;
					}
				}
			}
			Terrain_Comp.Save(andCreateTerrainCompiler);
			allHeightmap.Poke();
			ZPackage zPackage3 = new ZPackage();
			zPackage3.Write(position2);
			zPackage3.Write(num4);
			zPackage3.Write(zPackage);
			zPackage3.Write(num5);
			zPackage3.Write(zPackage2);
			list.Add(zPackage3);
		}
		if (ClutterSystem.instance != null)
		{
			ClutterSystem.instance.ResetGrass(position, radius);
		}
		ZPackage zPackage4 = new ZPackage();
		zPackage4.Write(1);
		zPackage4.Write(list.Count);
		foreach (ZPackage item in list)
		{
			zPackage4.Write(item);
		}
		return zPackage4.GetArray();
	}

	private void RestoreTerrain()
	{
		byte[] array = ((_nview != null && _nview.IsValid()) ? _nview.GetZDO().GetByteArray(UndoHash) : null);
		if (array != null && RestoreGround(array, "a removed pond"))
		{
			if (ClutterSystem.instance != null)
			{
				ClutterSystem.instance.ResetGrass(base.transform.position, m_radius);
			}
			TerrainUndo.Forget(base.transform.position, m_reach);
		}
	}

	internal static bool RestoreGround(byte[] data, string what, bool guardPonds = false)
	{
		ZPackage zPackage = new ZPackage(data);
		if (zPackage.ReadInt() != 1)
		{
			return false;
		}
		int num = zPackage.ReadInt();
		for (int i = 0; i < num; i++)
		{
			ZPackage zPackage2 = zPackage.ReadPackage();
			Vector3 vector = zPackage2.ReadVector3();
			Heightmap heightmap = Heightmap.FindHeightmap(vector);
			TerrainComp terrainComp = ((heightmap != null) ? heightmap.GetAndCreateTerrainCompiler() : null);
			ZNetView zNetView = ((terrainComp != null && Terrain_Comp.Initialized(terrainComp)) ? Terrain_Comp.NView(terrainComp) : null);
			if (zNetView == null || !zNetView.IsValid())
			{
				string[] obj = new string[5] { "Could not put back the terrain under ", what, " at ", null, null };
				Vector3 vector2 = vector;
				obj[3] = vector2.ToString();
				obj[4] = "; that part of the ground isn't loaded.";
				AllInOnePlugin.Log.LogWarning(string.Concat(obj));
				continue;
			}
			if (!zNetView.IsOwner())
			{
				zNetView.ClaimOwnership();
			}
			if (!zNetView.IsValid() || !zNetView.IsOwner()) continue;
			TerrainGuard terrainGuard = (guardPonds ? Guard(terrainComp) : null);
			float[] array = Terrain_Comp.LevelDelta(terrainComp);
			float[] array2 = Terrain_Comp.SmoothDelta(terrainComp);
			bool[] array3 = Terrain_Comp.ModifiedHeight(terrainComp);
			int num2 = zPackage2.ReadInt();
			ZPackage zPackage3 = zPackage2.ReadPackage();
			for (int j = 0; j < num2; j++)
			{
				int num3 = zPackage3.ReadInt();
				float num4 = zPackage3.ReadSingle();
				float num5 = zPackage3.ReadSingle();
				bool flag = zPackage3.ReadBool();
				if (num3 >= 0 && num3 < array.Length)
				{
					array[num3] = num4;
					array2[num3] = num5;
					array3[num3] = flag;
				}
			}
			bool[] array4 = Terrain_Comp.ModifiedPaint(terrainComp);
			Color[] array5 = Terrain_Comp.PaintMask(terrainComp);
			int num6 = zPackage2.ReadInt();
			ZPackage zPackage4 = zPackage2.ReadPackage();
			for (int k = 0; k < num6; k++)
			{
				int num7 = zPackage4.ReadInt();
				Color color = new Color(zPackage4.ReadSingle(), zPackage4.ReadSingle(), zPackage4.ReadSingle(), zPackage4.ReadSingle());
				bool flag2 = zPackage4.ReadBool();
				if (num7 >= 0 && num7 < array5.Length)
				{
					array5[num7] = color;
					array4[num7] = flag2;
				}
			}
			if (terrainGuard != null && Restore(terrainGuard))
			{
				ShowProtected();
			}
			Terrain_Comp.Save(terrainComp);
			heightmap.Poke();
		}
		return true;
	}

	internal static TerrainGuard Guard(TerrainComp comp)
	{
		Heightmap heightmap = ((comp != null && Terrain_Comp.Initialized(comp)) ? Terrain_Comp.Hmap(comp) : null);
		if (heightmap == null)
		{
			return null;
		}
		TerrainGuard guard = null;
		foreach (PondWater item in Loaded)
		{
			if (item != null && item._nview != null && item._nview.IsValid())
			{
				item.AddToGuard(comp, heightmap, ref guard);
			}
		}
		return guard;
	}

	internal static bool Restore(TerrainGuard guard)
	{
		int restoredHeights;
		return Restore(guard, out restoredHeights);
	}

	internal static bool Restore(TerrainGuard guard, out int restoredHeights)
	{
		restoredHeights = 0;
		if (guard == null || guard.Comp == null || !Terrain_Comp.Initialized(guard.Comp))
		{
			return false;
		}
		bool flag = false;
		float[] array = Terrain_Comp.LevelDelta(guard.Comp);
		float[] array2 = Terrain_Comp.SmoothDelta(guard.Comp);
		bool[] array3 = Terrain_Comp.ModifiedHeight(guard.Comp);
		for (int i = 0; i < guard.Heights.Count; i++)
		{
			int num = guard.Heights[i];
			if (array[num] != guard.Levels[i] || array2[num] != guard.Smooths[i] || array3[num] != guard.Modified[i])
			{
				flag = true;
				restoredHeights++;
			}
			array[num] = guard.Levels[i];
			array2[num] = guard.Smooths[i];
			array3[num] = guard.Modified[i];
		}
		Color[] array4 = Terrain_Comp.PaintMask(guard.Comp);
		bool[] array5 = Terrain_Comp.ModifiedPaint(guard.Comp);
		for (int j = 0; j < guard.Paints.Count; j++)
		{
			int num2 = guard.Paints[j];
			flag |= array4[num2] != guard.Colours[j] || array5[num2] != guard.Painted[j];
			array4[num2] = guard.Colours[j];
			array5[num2] = guard.Painted[j];
		}
		return flag;
	}

	internal static void ShowProtected()
	{
		if (!(Player.m_localPlayer == null) && (!(_protectedMessageAt >= 0f) || !(Time.time - _protectedMessageAt < 0.5f)))
		{
			_protectedMessageAt = Time.time;
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$mm_pond_protected");
		}
	}

	private static void TellProtected(long peer)
	{
		if (peer == ZDOMan.GetSessionID())
		{
			ShowProtected();
		}
		else if (peer != 0L && ZRoutedRpc.instance != null)
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(peer, NetworkProtocol.HoePondProtected, NetworkProtocol.CreatePacket());
		}
	}

	private void AddToGuard(TerrainComp comp, Heightmap heightmap, ref TerrainGuard guard)
	{
		Vector3 position = base.transform.position;
		Vector3 position2 = heightmap.transform.position;
		float reach = m_reach;
		int num = Terrain_Comp.Width(comp) + 1;
		int num2 = heightmap.m_width / 2;
		float[] array = Terrain_Comp.LevelDelta(comp);
		float[] array2 = Terrain_Comp.SmoothDelta(comp);
		bool[] array3 = Terrain_Comp.ModifiedHeight(comp);
		Color[] array4 = Terrain_Comp.PaintMask(comp);
		bool[] array5 = Terrain_Comp.ModifiedPaint(comp);
		heightmap.WorldToVertex(new Vector3(position.x - reach, 0f, position.z - reach), out var x, out var y);
		heightmap.WorldToVertex(new Vector3(position.x + reach, 0f, position.z + reach), out var x2, out var y2);
		for (int i = Mathf.Max(y, 0); i <= Mathf.Min(y2, num - 1); i++)
		{
			for (int j = Mathf.Max(x, 0); j <= Mathf.Min(x2, num - 1); j++)
			{
				Vector3 offset = new Vector3(position2.x + (float)(j - num2) * heightmap.m_scale - position.x, 0f, position2.z + (float)(i - num2) * heightmap.m_scale - position.z);
				if (!(Across(offset) > OuterEdge(offset)))
				{
					int num3 = i * num + j;
					guard = guard ?? new TerrainGuard
					{
						Comp = comp
					};
					guard.Heights.Add(num3);
					guard.Levels.Add(array[num3]);
					guard.Smooths.Add(array2[num3]);
					guard.Modified.Add(array3[num3]);
				}
			}
		}
		heightmap.WorldToVertexMask(new Vector3(position.x - reach, 0f, position.z - reach), out x, out y);
		heightmap.WorldToVertexMask(new Vector3(position.x + reach, 0f, position.z + reach), out x2, out y2);
		for (int k = Mathf.Max(y, 0); k <= Mathf.Min(y2, num - 1); k++)
		{
			for (int l = Mathf.Max(x, 0); l <= Mathf.Min(x2, num - 1); l++)
			{
				int num4 = k * num + l;
				Vector3 offset2 = new Vector3(position2.x + ((float)(l - num2) - 0.5f) * heightmap.m_scale - position.x, 0f, position2.z + ((float)(k - num2) - 0.5f) * heightmap.m_scale - position.z);
				if (!(Across(offset2) > OuterEdge(offset2)) && num4 < array4.Length)
				{
					guard = guard ?? new TerrainGuard
					{
						Comp = comp
					};
					guard.Paints.Add(num4);
					guard.Colours.Add(array4[num4]);
					guard.Painted.Add(array5[num4]);
				}
			}
		}
	}

	private float[] SampleGround()
	{
		LiquidVolume liquidTemplate = LiquidTemplate;
		if (liquidTemplate == null)
		{
			return null;
		}
		Vector3 waterPosition = WaterPosition;
		int num = liquidTemplate.m_width + 1;
		float num2 = (float)liquidTemplate.m_width * liquidTemplate.m_scale * -0.5f;
		float y = waterPosition.y + liquidTemplate.m_maxDepth;
		int value = liquidTemplate.m_groundLayer.value;
		float[] array = new float[num * num];
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				int num3 = i * num + j;
				array[num3] = float.NaN;
				Vector3 vector = new Vector3(waterPosition.x + num2 + (float)j * liquidTemplate.m_scale, y, waterPosition.z + num2 + (float)i * liquidTemplate.m_scale);
				if (j != 0 && i != 0 && j != num - 1 && i != num - 1 && !(Across(vector - waterPosition) > InnerEdge(vector - waterPosition)))
				{
					if (!Physics.Raycast(vector, Vector3.down, out var hitInfo, liquidTemplate.m_maxDepth * 2f, value))
					{
						return null;
					}
					array[num3] = hitInfo.point.y;
				}
			}
		}
		return array;
	}

	private static bool Settled(float[] previous, float[] ground)
	{
		for (int i = 0; i < ground.Length; i++)
		{
			if (!float.IsNaN(ground[i]) && Mathf.Abs(ground[i] - previous[i]) > 0.01f)
			{
				return false;
			}
		}
		return true;
	}

	private bool IsDug(float[] ground, float level)
	{
		int num = LiquidTemplate.m_width + 1;
		float num2 = ground[num / 2 * num + num / 2];
		if (!float.IsNaN(num2))
		{
			return num2 < level - 0.1f;
		}
		return false;
	}

	private void Fill(float[] ground, float level)
	{
		_water = UnityEngine.Object.Instantiate(m_liquidPrefab, WaterPosition, Quaternion.identity, base.transform);
		LiquidVolume component = _water.GetComponent<LiquidVolume>();
		lock (MeshDataLock(component))
		{
			List<float> list = Depths(component);
			for (int i = 0; i < ground.Length && i < list.Count; i++)
			{
				list[i] = ((!float.IsNaN(ground[i]) && ground[i] < level) ? (level - ground[i]) : 0f);
			}
		}
		ZDO zDO = _nview.GetZDO();
		PondFish.Spawn(this, level, _marker.position.y, zDO.m_uid.GetHashCode(), (double)zDO.GetLong(FishStartHash, 0L) / 1000.0);
	}

	private string Blocked()
	{
		List<Piece> list = new List<Piece>();
		Piece.GetAllPiecesInRadius(base.transform.position, m_reach * 2f + 1f + 10f, list);
		foreach (Piece item in list)
		{
			PondWater component = item.GetComponent<PondWater>();
			if (!(component == null) && !(component == this))
			{
				Vector3 vector = component.transform.position - base.transform.position;
				if (Across(vector) < OuterEdge(vector) + component.OuterEdge(-vector) + 1f)
				{
					return "$msg_needspace";
				}
			}
		}
		Vector3 position = base.transform.position;
		Collider[] array = Physics.OverlapCapsule(position + Vector3.down * 2f, position + Vector3.up * 3f, m_reach, BlockerMask);
		foreach (Collider collider in array)
		{
			if (collider.transform.IsChildOf(base.transform))
			{
				continue;
			}
			Vector3 offset = collider.bounds.ClosestPoint(position) - position;
			if (!(Across(offset) > OuterEdge(offset)))
			{
				string text = Blocker(collider);
				if (text != null)
				{
					return text;
				}
			}
		}
		return null;
	}

	private static string Blocker(Collider collider)
	{
		if (collider.GetComponentInParent<TreeBase>() != null || collider.GetComponentInParent<TreeLog>() != null)
		{
			return "$mm_pond_blocked_tree";
		}
		Destructible componentInParent = collider.GetComponentInParent<Destructible>();
		if (componentInParent != null && componentInParent.m_destructibleType == DestructibleType.Tree)
		{
			return "$mm_pond_blocked_tree";
		}
		if (collider.GetComponentInParent<MineRock>() != null || collider.GetComponentInParent<MineRock5>() != null)
		{
			return "$mm_pond_blocked_rock";
		}
		if (collider.GetComponentInParent<Pickable>() != null)
		{
			return null;
		}
		Piece componentInParent2 = collider.GetComponentInParent<Piece>();
		string text = Utils.GetPrefabName((componentInParent2 != null) ? componentInParent2.gameObject : ((collider.attachedRigidbody != null) ? collider.attachedRigidbody.gameObject : collider.transform.root.gameObject)).ToLowerInvariant();
		if (componentInParent2 != null)
		{
			if (!text.StartsWith("mm_place_") || text.StartsWith("mm_place_pond_"))
			{
				return null;
			}
			return "$mm_pond_blocked_rock";
		}
		if (!text.Contains("rock") && !text.Contains("stone") && !text.Contains("boulder"))
		{
			return null;
		}
		return "$mm_pond_blocked_rock";
	}

	private static PondWater GhostPond(GameObject ghost)
	{
		if (!(ghost != null) || !ghost.activeInHierarchy)
		{
			return null;
		}
		return ghost.GetComponent<PondWater>();
	}
}
