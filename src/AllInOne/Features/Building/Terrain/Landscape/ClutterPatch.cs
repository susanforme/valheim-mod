using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal sealed class ClutterPatch : MonoBehaviour, IPlaced
{
	private struct EraseCircle
	{
		public Vector2 LocalCenter;

		public float Radius;
	}

	private sealed class DrawSet
	{
		public ClutterMesh Source;

		public Matrix4x4[][] Batches;

		public int Total;

		public float Fraction = -1f;
	}

	internal static readonly List<ClutterPatch> All = new List<ClutterPatch>();

	private const string KeyRadius = SaveKeys.HoeClRadius;

	private const string KeySeed = SaveKeys.HoeClSeed;

	private const string KeyCount = SaveKeys.HoeClCount;

	private const string KeyErase = SaveKeys.HoeClErase;

	private static readonly int RiverTagHash = SaveKeys.HoeClRiver.GetStableHashCode();

	private const int MaxInstances = 8192;

	private const int MaxBatch = 1023;

	private const int MaxEraseCircles = 128;

	private const int MaxRetries = 15;

	private const float RetryDelay = 2f;

	private const float TerrainChangeDelay = 1f;

	private const float SyncInterval = 0.5f;

	private static int _drawLayer = -1;

	private static int _ghostCount;

	private ZNetView _znv;

	private ClutterBrush _brush;

	private Collider[] _colliders;

	private bool _collidersEnabled = true;

	private bool _headless;

	private float _radius = 2f;

	private int _seed;

	private int _count;

	private readonly List<EraseCircle> _eraseCircles = new List<EraseCircle>();

	private string _eraseData = string.Empty;

	private ClutterDefinition _definition;

	private List<ClutterInstance> _generated;

	private bool _complete;

	private int _visibleCount;

	private int _retries;

	private float _regenerateAt = -1f;

	private float _nextSync;

	private DrawSet[] _sets;

	private BoundingSphere _bounds;

	private GameObject _visuals;

	private void Awake()
	{
		_znv = GetComponent<ZNetView>();
		_brush = GetComponent<ClutterBrush>();
	}

	private void Start()
	{
		if (_znv == null || !_znv.IsValid())
		{
			base.enabled = false;
			return;
		}
		Track();
		Load();
		_headless = LandscapeTools.IsHeadless() || (ZNet.instance != null && ZNet.instance.IsDedicated());
		if (!_headless)
		{
			_regenerateAt = 0f;
		}
	}

	private void Update()
	{
		if (_headless || _znv == null || !_znv.IsValid())
		{
			return;
		}
		float time = Time.time;
		if (time >= _nextSync)
		{
			_nextSync = time + 0.5f;
			if (SyncErase())
			{
				BuildSets();
			}
		}
		if (_regenerateAt >= 0f && time >= _regenerateAt)
		{
			Regenerate();
		}
	}

	private void LateUpdate()
	{
		if (_sets == null)
		{
			return;
		}
		Camera mainCamera = Utils.GetMainCamera();
		if (mainCamera == null || !Utils.InsideMainCamera(_bounds))
		{
			return;
		}
		if (_drawLayer < 0)
		{
			_drawLayer = Mathf.Max(0, LayerMask.NameToLayer("InstanceRenderer"));
		}
		float v = Mathf.Max(0f, Utils.DistanceXZ(mainCamera.transform.position, base.transform.position) - _radius);
		DrawSet[] sets = _sets;
		foreach (DrawSet drawSet in sets)
		{
			ClutterMesh source = drawSet.Source;
			float num = (source.UseLod ? (1f - Utils.LerpStep(source.LodMin, source.LodMax, v)) : 1f);
			drawSet.Fraction = ((drawSet.Fraction < 0f) ? num : Mathf.MoveTowards(drawSet.Fraction, num, Time.deltaTime));
			int num2 = Mathf.CeilToInt(drawSet.Fraction * (float)drawSet.Total);
			for (int j = 0; j < drawSet.Batches.Length; j++)
			{
				if (num2 <= 0)
				{
					break;
				}
				Matrix4x4[] array = drawSet.Batches[j];
				int num3 = Mathf.Min(array.Length, num2);
				Graphics.DrawMeshInstanced(source.Mesh, 0, source.Material, array, num3, null, source.Shadows, receiveShadows: true, _drawLayer);
				num2 -= num3;
			}
		}
	}

	private void OnDestroy()
	{
		All.Remove(this);
	}

	public void OnPlaced()
	{
		if (!(_brush == null) && !(_znv == null) && _znv.IsValid() && _znv.IsOwner())
		{
			float num = Mathf.Max(0.25f, _brush.CurrentRadius);
			ClutterDefinition definition;
			int value = (ClutterCatalog.TryGet(_brush.PrefabName, out definition) ? ComputeCount(definition, num) : 0);
			ZDO zDO = _znv.GetZDO();
			zDO.Set(SaveKeys.HoeClRadius, num);
			zDO.Set(SaveKeys.HoeClSeed, CreateSeed());
			zDO.Set(SaveKeys.HoeClCount, value);
			zDO.Set(SaveKeys.HoeClErase, string.Empty);
			Track();
			Load();
		}
	}

	private void Track()
	{
		if (!All.Contains(this))
		{
			All.Add(this);
		}
		SetPlacementColliderEnabled(_ghostCount == 0);
	}

	private void Load()
	{
		ZDO zDO = ((_znv != null && _znv.IsValid()) ? _znv.GetZDO() : null);
		if (zDO != null)
		{
			_radius = Mathf.Max(0.25f, zDO.GetFloat(SaveKeys.HoeClRadius, (_brush != null) ? _brush.BaseRadius : 2f));
			_seed = zDO.GetInt(SaveKeys.HoeClSeed);
			if (_seed == 0)
			{
				_seed = PositionSeed();
			}
			_count = Mathf.Max(0, zDO.GetInt(SaveKeys.HoeClCount));
			LoadEraseData(zDO.GetString(SaveKeys.HoeClErase, string.Empty));
		}
	}

	internal static bool Spawn(string prefabName, Vector3 position, float radius, long riverId)
	{
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("mm_clutter_" + prefabName) : null);
		if (gameObject == null || !ClutterCatalog.TryGet(prefabName, out var definition))
		{
			return false;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, position, Quaternion.identity);
		ClutterPatch component = gameObject2.GetComponent<ClutterPatch>();
		ZNetView component2 = gameObject2.GetComponent<ZNetView>();
		if (component == null || component2 == null || !component2.IsValid())
		{
			UnityEngine.Object.Destroy(gameObject2);
			return false;
		}
		ZDO zDO = component2.GetZDO();
		zDO.Set(SaveKeys.HoeClRadius, radius);
		zDO.Set(SaveKeys.HoeClSeed, component.CreateSeed());
		zDO.Set(SaveKeys.HoeClCount, ComputeCount(definition, radius));
		zDO.Set(SaveKeys.HoeClErase, string.Empty);
		zDO.Set(RiverTagHash, riverId);
		return true;
	}

	internal static void RemoveRiverPlants(long riverId, Rect area)
	{
		ClutterPatch[] array = All.ToArray();
		foreach (ClutterPatch clutterPatch in array)
		{
			if (clutterPatch == null || clutterPatch._znv == null || !clutterPatch._znv.IsValid())
			{
				continue;
			}
			Vector3 position = clutterPatch.transform.position;
			if (clutterPatch._znv.GetZDO().GetLong(RiverTagHash, 0L) == riverId && area.Contains(new Vector2(position.x, position.z)))
			{
				if (!clutterPatch._znv.IsOwner())
				{
					clutterPatch._znv.ClaimOwnership();
				}
				clutterPatch._znv.Destroy();
			}
		}
	}

	internal static void RegenerateAll()
	{
		foreach (ClutterPatch item in All)
		{
			if (item != null)
			{
				item._retries = 0;
				item._regenerateAt = 0f;
			}
		}
	}

	internal static void OnTerrainChanged(Vector3 center, float radius)
	{
		foreach (ClutterPatch item in All)
		{
			if (item != null && item._znv != null && item.OverlapsCircle(center, radius))
			{
				item._retries = 0;
				item._regenerateAt = Time.time + 1f;
			}
		}
	}

	internal void DestroyNetworked()
	{
		if (_znv != null && _znv.IsValid() && !_znv.IsOwner())
		{
			_znv.ClaimOwnership();
		}
		if (ZNetScene.instance != null)
		{
			ZNetScene.instance.Destroy(base.gameObject);
		}
		else
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	internal static void AddGhost()
	{
		_ghostCount++;
		SetAllPlacementColliders();
	}

	internal static void RemoveGhost()
	{
		_ghostCount = Mathf.Max(0, _ghostCount - 1);
		SetAllPlacementColliders();
	}

	internal static void SuspendPlacementColliders(bool suspended)
	{
		if (_ghostCount == 0)
		{
			SetAllPlacementColliders(!suspended);
		}
	}

	private static void SetAllPlacementColliders()
	{
		SetAllPlacementColliders(_ghostCount == 0);
	}

	private static void SetAllPlacementColliders(bool enabledState)
	{
		foreach (ClutterPatch item in All)
		{
			if (item != null)
			{
				item.SetPlacementColliderEnabled(enabledState);
			}
		}
	}

	private void SetPlacementColliderEnabled(bool enabledState)
	{
		if (_collidersEnabled == enabledState)
		{
			return;
		}
		_collidersEnabled = enabledState;
		if (_colliders == null)
		{
			_colliders = GetComponents<Collider>();
		}
		Collider[] colliders = _colliders;
		foreach (Collider collider in colliders)
		{
			if (collider != null)
			{
				collider.enabled = enabledState;
			}
		}
	}

	internal bool OverlapsCircle(Vector3 worldCenter, float radius)
	{
		Vector3 vector = base.transform.position - worldCenter;
		vector.y = 0f;
		float num = _radius + Mathf.Max(0f, radius);
		return vector.sqrMagnitude <= num * num;
	}

	internal bool IsInsideCircle(Vector3 worldCenter, float radius)
	{
		Vector3 vector = base.transform.position - worldCenter;
		vector.y = 0f;
		return vector.magnitude + _radius <= radius;
	}

	internal void ApplyEraseCircle(Vector3 worldCenter, float radius)
	{
		if (_znv == null || !_znv.IsValid())
		{
			return;
		}
		if (!_znv.IsOwner())
		{
			_znv.ClaimOwnership();
		}
		ZDO zDO = _znv.GetZDO();
		if (zDO == null || !_znv.IsOwner())
		{
			return;
		}
		SyncErase();
		Vector3 vector = worldCenter - base.transform.position;
		if (AddEraseCircle(new Vector2(vector.x, vector.z), Mathf.Max(0.25f, radius)))
		{
			_eraseData = SerializeEraseCircles();
			zDO.Set(SaveKeys.HoeClErase, _eraseData);
			BuildSets();
			if (_generated != null && _complete && _generated.Count > 0 && _visibleCount == 0)
			{
				DestroyNetworked();
			}
		}
	}

	private bool SyncErase()
	{
		ZDO zDO = ((_znv != null && _znv.IsValid()) ? _znv.GetZDO() : null);
		if (zDO == null)
		{
			return false;
		}
		string text = zDO.GetString(SaveKeys.HoeClErase, string.Empty);
		if (text == _eraseData)
		{
			return false;
		}
		LoadEraseData(text);
		return true;
	}

	private void LoadEraseData(string data)
	{
		_eraseData = data ?? string.Empty;
		_eraseCircles.Clear();
		string[] array = _eraseData.Split(new char[1] { ';' });
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split(new char[1] { ',' });
			if (array2.Length == 3 && float.TryParse(array2[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && float.TryParse(array2[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) && float.TryParse(array2[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result3) && result3 > 0f)
			{
				_eraseCircles.Add(new EraseCircle
				{
					LocalCenter = new Vector2(result, result2),
					Radius = result3
				});
			}
		}
	}

	private bool AddEraseCircle(Vector2 localCenter, float radius)
	{
		foreach (EraseCircle eraseCircle in _eraseCircles)
		{
			if (Vector2.Distance(eraseCircle.LocalCenter, localCenter) + radius <= eraseCircle.Radius)
			{
				return false;
			}
		}
		_eraseCircles.RemoveAll((EraseCircle circle) => Vector2.Distance(circle.LocalCenter, localCenter) + circle.Radius <= radius);
		_eraseCircles.Add(new EraseCircle
		{
			LocalCenter = localCenter,
			Radius = radius
		});
		if (_eraseCircles.Count > 128)
		{
			_eraseCircles.RemoveRange(0, _eraseCircles.Count - 128);
		}
		return true;
	}

	private string SerializeEraseCircles()
	{
		StringBuilder stringBuilder = new StringBuilder(_eraseCircles.Count * 24);
		foreach (EraseCircle eraseCircle in _eraseCircles)
		{
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append(';');
			}
			float x = eraseCircle.LocalCenter.x;
			stringBuilder.Append(x.ToString("R", CultureInfo.InvariantCulture)).Append(',');
			x = eraseCircle.LocalCenter.y;
			stringBuilder.Append(x.ToString("R", CultureInfo.InvariantCulture)).Append(',');
			x = eraseCircle.Radius;
			stringBuilder.Append(x.ToString("R", CultureInfo.InvariantCulture));
		}
		return stringBuilder.ToString();
	}

	private bool IsErased(Vector3 worldPoint)
	{
		if (_eraseCircles.Count == 0)
		{
			return false;
		}
		Vector3 vector = worldPoint - base.transform.position;
		Vector2 vector2 = new Vector2(vector.x, vector.z);
		foreach (EraseCircle eraseCircle in _eraseCircles)
		{
			if ((vector2 - eraseCircle.LocalCenter).sqrMagnitude <= eraseCircle.Radius * eraseCircle.Radius)
			{
				return true;
			}
		}
		return false;
	}

	private void Regenerate()
	{
		_regenerateAt = -1f;
		if (_znv == null || !_znv.IsValid() || _brush == null)
		{
			return;
		}
		if (!ClutterCatalog.TryGet(_brush.PrefabName, out var definition))
		{
			_regenerateAt = Time.time + 2f;
			return;
		}
		_definition = definition;
		if (_count <= 0)
		{
			if (!_znv.IsOwner())
			{
				_regenerateAt = Time.time + 2f;
				return;
			}
			_count = ComputeCount(definition, _radius);
			_znv.GetZDO().Set(SaveKeys.HoeClCount, _count);
		}
		_generated = ClutterScatter.Generate(definition, base.transform.position, _radius, Mathf.Min(_count, 8192), _seed, out _complete);
		if (!_complete && _retries < 15)
		{
			_retries++;
			_regenerateAt = Time.time + 2f;
		}
		BuildSets();
	}

	private void BuildSets()
	{
		_sets = null;
		_visibleCount = 0;
		if (_visuals != null)
		{
			UnityEngine.Object.Destroy(_visuals);
			_visuals = null;
		}
		if (_generated == null || _definition == null)
		{
			return;
		}
		List<ClutterInstance> list = new List<ClutterInstance>(_generated.Count);
		foreach (ClutterInstance item in _generated)
		{
			if (!IsErased(item.Position))
			{
				list.Add(item);
			}
		}
		_visibleCount = list.Count;
		if (list.Count == 0)
		{
			return;
		}
		if (_definition.Visual != null)
		{
			BuildVisuals(list);
			return;
		}
		Vector3 vector = list[0].Position;
		Vector3 vector2 = vector;
		float num = 0f;
		foreach (ClutterInstance item2 in list)
		{
			vector = Vector3.Min(vector, item2.Position);
			vector2 = Vector3.Max(vector2, item2.Position);
			num = Mathf.Max(num, item2.Scale);
		}
		ClutterMesh[] meshes = _definition.Meshes;
		DrawSet[] array = new DrawSet[meshes.Length];
		float num2 = 0f;
		int num3 = (list.Count + 1023 - 1) / 1023;
		for (int i = 0; i < meshes.Length; i++)
		{
			ClutterMesh clutterMesh = meshes[i];
			Matrix4x4[][] array2 = new Matrix4x4[num3][];
			for (int j = 0; j < num3; j++)
			{
				int num4 = j * 1023;
				Matrix4x4[] array3 = new Matrix4x4[Mathf.Min(1023, list.Count - num4)];
				for (int k = 0; k < array3.Length; k++)
				{
					ClutterInstance clutterInstance = list[num4 + k];
					array3[k] = Matrix4x4.TRS(clutterInstance.Position, clutterInstance.Rotation, clutterMesh.Scale * clutterInstance.Scale);
				}
				array2[j] = array3;
			}
			array[i] = new DrawSet
			{
				Source = clutterMesh,
				Batches = array2,
				Total = list.Count
			};
			num2 = Mathf.Max(num2, clutterMesh.Reach);
		}
		Vector3 vector3 = (vector + vector2) * 0.5f;
		_bounds = new BoundingSphere(vector3, Vector3.Distance(vector3, vector2) + num2 * num);
		_sets = array;
	}

	private void BuildVisuals(List<ClutterInstance> visible)
	{
		_visuals = new GameObject("visuals");
		_visuals.transform.SetParent(base.transform, worldPositionStays: false);
		foreach (ClutterInstance item in visible)
		{
			UnityEngine.Object.Instantiate(_definition.Visual, item.Position, item.Rotation, _visuals.transform).transform.localScale = _definition.Visual.transform.localScale * item.Scale;
		}
	}

	private static int ComputeCount(ClutterDefinition definition, float radius)
	{
		ClutterSystem instance = ClutterSystem.instance;
		float num = ((instance != null && instance.m_amountScale > 0f) ? instance.m_amountScale : 1f);
		float num2 = ((instance != null) ? Mathf.Max(0.5f, instance.m_grassPatchSize) : 8f);
		float num3 = (float)Math.PI * radius * radius / (num2 * num2);
		return Mathf.Clamp(Mathf.RoundToInt((float)definition.Amount * num * Mathf.Max(0.01f, LandscapeSettings.clutterDensity.Value) * num3), 1, 8192);
	}

	private int CreateSeed()
	{
		ZDO zDO = ((_znv != null && _znv.IsValid()) ? _znv.GetZDO() : null);
		int num = 17;
		num = num * 31 + (zDO?.m_uid.GetHashCode() ?? Environment.TickCount);
		num = num * 31 + PositionSeed();
		if (num != 0)
		{
			return num;
		}
		return 1;
	}

	private int PositionSeed()
	{
		int num = 17;
		num = num * 31 + ((_brush != null) ? (_brush.PrefabName ?? string.Empty) : string.Empty).GetStableHashCode();
		num = num * 31 + Mathf.RoundToInt(base.transform.position.x * 100f);
		num = num * 31 + Mathf.RoundToInt(base.transform.position.y * 100f);
		num = num * 31 + Mathf.RoundToInt(base.transform.position.z * 100f);
		if (num != 0)
		{
			return num;
		}
		return 1;
	}
}
