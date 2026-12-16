using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.Terrain.Caves.Voxels;

internal partial class VoxelZone
{
	private class Chunk
	{
		public GameObject GameObject;

		public MeshCollider Collider;
		public MeshFilter Filter;
		public MeshRenderer Renderer;

		public Mesh? Baking;

		public Task? Bake;
	}

	private readonly struct OrphanedBake(Task bake, Mesh mesh)
	{
		public readonly Task Bake = bake;

		public readonly Mesh Mesh = mesh;
	}

	public const int ChunkSize = 16;

	public const float DensityRange = 8f;

	private const float GridHeadroom = 6f;

	private const float SkinBelow = 32f;

	private const float GridFloorMargin = 2f;

	private const float GrowthHeadroom = 32f;

	public Heightmap SourceHeightmap;

	public float[]? Density;

	public int NX;

	public int NY;

	public int NZ;

	public Vector3 Origin;

	public float HorizontalSpacing = 1f;

	public const float VerticalSpacing = 1f;

	private const int OwnedMinimum = 1;

	private int _ownedMaximumX;

	private int _ownedMaximumZ;

	private readonly VoxelZone?[] _neighbors = new VoxelZone[9];

	private int _zoneStride;

	public readonly List<CarveOp> Operations = new();

	public readonly HashSet<CarveOp.Key> AppliedKeys = new HashSet<CarveOp.Key>();

	private float _zoneMinimumX;

	private float _zoneMinimumZ;

	private float _zoneSize;

	private float[] _columnMinHeight;

	private float[] _columnMaxHeight;

	private float[] _heights;

	private int _heightsChecksum;

	private Color32[]? _paintColors;

	private readonly List<Color32> _paintColorsScratch = new();

	private readonly List<Vector3> _vanillaNormals = new();

	private static readonly int[] HighSide = new int[3] { 5, 7, 8 };

	private bool _paintChanged;

	private bool _renderMeshRebuilt;

	private const float FillDensityCap = 4f;

	private const float PlaneOpBand = 4.5f;

	private static float[] _smoothTargets = Array.Empty<float>();

	private static float[] _smoothFloors = Array.Empty<float>();

	private const int PruneMaxSamples = 40000;

	private const int MaxBoxesPerIsland = 8;

	private static int[] _pruneLabels = Array.Empty<int>();

	private static readonly Stack<int> PruneCellStack = new();

	private static readonly List<int> PruneIslandCells = new();

	private int _pruneWidth;

	private int _pruneHeight;

	private int _pruneDepth;

	private int _pruneMinimumX;

	private int _pruneMinimumY;

	private int _pruneMinimumZ;

	private int _currentIslandLabel;

	public GameObject? Root;

	private static readonly List<OrphanedBake> OrphanedBakes = new();

	private readonly HashSet<Vector3Int> _baking = new();

	private readonly HashSet<Vector3Int> _dirty = new();

	private readonly HashSet<Vector3Int> _meshed = new();

	private readonly Dictionary<Vector3Int, Chunk> _chunks = new();

	private readonly HashSet<Vector3Int> _carvedChunks = new();

	private readonly List<Vector3Int> _pumpList = new();

	private readonly List<Vector3Int> _staleChunks = new();

	private readonly HashSet<Vector3Int> _opChunks = new();

	private static readonly long PumpTicks = FrameBudget.Ticks(3);
	private static readonly long RushTicks = FrameBudget.Ticks(8);

	private const MeshColliderCookingOptions Cooking = MeshColliderCookingOptions.CookForFasterSimulation | MeshColliderCookingOptions.EnableMeshCleaning | MeshColliderCookingOptions.WeldColocatedVertices | MeshColliderCookingOptions.UseFastMidphase;

	private bool _rush;

	private Material? _material;

	private MaterialPropertyBlock? _rendererProperties;

	private ShadowCastingMode _shadowMode = ShadowCastingMode.On;

	private bool _receiveShadows = true;

	private LightProbeUsage _lightProbes;

	private ReflectionProbeUsage _reflectionProbes;

	private bool _needTangents;

	private readonly List<Vector4> _vanillaTangents = new();

	private static readonly List<Vector4> TangentScratch = new();

	private int _layer;

	private int _chunksX;

	private int _chunksY;

	private int _chunksZ;

	private bool _swapPending;

	private PerformanceMetrics.Timer _swapTimer;

	private long _meshTicks;

	private int _meshFrames;

	private readonly List<Rigidbody> _frozenBodies = new();

	private const int SwapNowLimit = 12;

	private const int FewDigs = 8;

	private const float BorderNormalBlend = 2f;

	private static readonly int LodHideDistanceId = Shader.PropertyToID("_LodHideDistance");

	private const float MaxLift = 4f;

	private const float BiomeFadeStart = 1.5f;

	private const float BiomeFadeEnd = 4f;

	private static readonly Color32 Earth = new Color32(byte.MaxValue, 0, 0, 0);

	private const int PaintedBiome = 24;

	public bool HasNeighborPX => _neighbors[5] != null;

	public bool HasNeighborNX => _neighbors[3] != null;

	public bool HasNeighborPZ => _neighbors[7] != null;

	public bool HasNeighborNZ => _neighbors[1] != null;

	public bool HasCarvedGeometry
	{
		get
		{
			if (Operations.Count > 0)
			{
				return true;
			}
			VoxelZone[] neighbors = _neighbors;
			foreach (VoxelZone voxelZone in neighbors)
			{
				if (voxelZone != null)
				{
					List<CarveOp> operations = voxelZone.Operations;
					if (operations != null && operations.Count > 0)
					{
						return true;
					}
				}
			}
			return false;
		}
	}

	public bool SurfaceIsModified { get; private set; }

	public bool WritesLowX { get; private set; }

	public bool WritesLowZ { get; private set; }

	public bool IsActive
	{
		get
		{
			if (Root != null)
			{
				return !_swapPending;
			}
			return false;
		}
	}

	public bool IsSwapPending
	{
		get
		{
			if (Root != null)
			{
				return _swapPending;
			}
			return false;
		}
	}

	// A completed, untouched prewarm intentionally keeps the vanilla surface
	// active until the first edit. It need not be sorted on every idle frame.
	internal bool NeedsPump => _dirty.Count != 0 || _baking.Count != 0 ||
		(_swapPending && (_frozenBodies.Count != 0 || HasCarvedGeometry));

	public int DirtyChunkCount => _dirty.Count;

	private bool IsQueryable
	{
		get
		{
			if (_heights != null && Root != null)
			{
				return !_swapPending;
			}
			return false;
		}
	}

	private float GridTop => Origin.y + (float)(NY - 1) * 1f;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public float D(int gridX, int gridY, int gridZ)
	{
		if (gridX >= 1 && gridX <= _ownedMaximumX && gridZ >= 1 && gridZ <= _ownedMaximumZ)
		{
			return Owned(gridX, gridY, gridZ);
		}
		return Foreign(gridX, gridY, gridZ);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private float Owned(int gridX, int gridY, int gridZ)
	{
		float[] density = Density;
		if (density == null)
		{
			return SurfaceDensity(_heights[gridZ * NX + gridX], gridY);
		}
		return density[(gridY * NZ + gridZ) * NX + gridX];
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private float SurfaceDensity(float height, int gridY)
	{
		return Mathf.Clamp(height - (Origin.y + (float)gridY * 1f), -8f, 8f);
	}

	private void EnsureDensity(float[]? reusable = null)
	{
		if (Density != null)
		{
			return;
		}
		float[] array = reusable ?? new float[NX * NY * NZ];
		for (int i = 0; i < NY; i++)
		{
			float num = Origin.y + (float)i * 1f;
			for (int j = 0; j < NZ; j++)
			{
				int num2 = j * NX;
				int num3 = (i * NZ + j) * NX;
				for (int k = 0; k < NX; k++)
				{
					array[num3 + k] = Mathf.Clamp(_heights[num2 + k] - num, -8f, 8f);
				}
			}
		}
		Density = array;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public float H(int gridX, int gridZ)
	{
		if (gridX >= 1 && gridX <= _ownedMaximumX && gridZ >= 1 && gridZ <= _ownedMaximumZ)
		{
			return _heights[gridZ * NX + gridX];
		}
		return ForeignHeight(gridX, gridZ);
	}

	private VoxelZone? OwnerOf(int gridX, int gridZ, out int ownerX, out int ownerZ)
	{
		int num = ((gridX < 1) ? (-1) : ((gridX > _ownedMaximumX) ? 1 : 0));
		int num2 = ((gridZ < 1) ? (-1) : ((gridZ > _ownedMaximumZ) ? 1 : 0));
		VoxelZone voxelZone = _neighbors[(num2 + 1) * 3 + (num + 1)];
		ownerX = gridX - num * _zoneStride;
		ownerZ = gridZ - num2 * _zoneStride;
		if (voxelZone != null && voxelZone._heights != null && voxelZone._zoneStride == _zoneStride && ownerX >= 1 && ownerX <= voxelZone._ownedMaximumX && ownerZ >= 1 && ownerZ <= voxelZone._ownedMaximumZ)
		{
			return voxelZone;
		}
		return null;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private float ForeignHeight(int gridX, int gridZ)
	{
		VoxelZone voxelZone = OwnerOf(gridX, gridZ, out var ownerX, out var ownerZ);
		if (voxelZone != null)
		{
			return voxelZone._heights[ownerZ * voxelZone.NX + ownerX];
		}
		return _heights[Mathf.Clamp(gridZ, 0, NZ - 1) * NX + Mathf.Clamp(gridX, 0, NX - 1)];
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private float Foreign(int gridX, int gridY, int gridZ)
	{
		VoxelZone voxelZone = OwnerOf(gridX, gridZ, out var ownerX, out var ownerZ);
		if (voxelZone != null)
		{
			int num = gridY + Mathf.RoundToInt(Origin.y - voxelZone.Origin.y);
			if (num >= 0 && num < voxelZone.NY)
			{
				return voxelZone.Owned(ownerX, num, ownerZ);
			}
		}
		int num2 = Mathf.Clamp(gridX, 0, NX - 1);
		int num3 = Mathf.Clamp(gridZ, 0, NZ - 1);
		return SurfaceDensity(_heights[num3 * NX + num2], gridY);
	}
}
