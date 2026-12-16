using System;
using System.Collections.Generic;
using AllInOne.Terrain.Caves.Util;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.Terrain.Caves.Digging;

internal class DigProjector : MonoBehaviour
{
	public float Radius = 1.6f;

	public bool Square;

	public Color Tint = Color.white;

	public Color EdgeTint = Color.white;

	public float Width = 0.06f;

	public bool ShowFill = true;

	public bool ShowOutline = true;

	public bool ShowImpact = true;

	public float ImpactSize = 0.14f;

	public float CenterAlpha = 0.1f;

	public float EdgeAlpha = 0.42f;

	public Vector3 Normal = Vector3.up;

	private const int Samples = 48;

	private const int Rings = 5;

	private const float SurfaceOffset = 0.08f;

	private const float CameraBias = 0.12f;

	private static readonly float[] RingScale = new float[5] { 0.22f, 0.44f, 0.66f, 0.84f, 1f };

	private LineRenderer? _line;

	private MeshRenderer? _fillRenderer;

	private Mesh? _fillMesh;

	private MeshRenderer? _impactRenderer;

	private Mesh? _impactMesh;

	private int _mask;

	private readonly Vector3[] _rim = new Vector3[48];

	private readonly Vector3[] _ring = new Vector3[48];

	private readonly bool[] _valid = new bool[48];

	private readonly Vector3[] _vertices = new Vector3[241];

	private readonly Vector2[] _uv = new Vector2[241];

	private readonly Color[] _colors = new Color[241];

	private int[] _triangles = Array.Empty<int>();

	private static readonly string[] TrustedShaders = new string[6] { "Sprites/Default", "Custom/Decal", "Custom/ParticleDecal", "Custom/AlphaParticle", "Particles/Standard Unlit", "Unlit/Transparent" };

	private static Texture2D? _radial;

	private static Texture2D? _boxed;

	private static float _bakedCenter = -1f;

	private static float _bakedEdge = -1f;

	private static Camera? _camera;

	private static readonly List<Vector3> ImpactVertices = new();

	private static readonly List<int> ImpactTriangles = new();

	public string MaterialSource { get; private set; } = Loc.T("cave.none");

	private Material? NewMaterial()
	{
		string[] trustedShaders = TrustedShaders;
		foreach (string materialSource in trustedShaders)
		{
			Shader shader = ShaderLibrary.Find(materialSource);
			if (!(shader == null) && shader.isSupported)
			{
				MaterialSource = materialSource;
				return new Material(shader)
				{
					renderQueue = 3100
				};
			}
		}
		return null;
	}

	public bool Bind(GameObject? segmentPrefab, int mask)
	{
		_mask = mask;
		Material material = NewMaterial();
		Renderer renderer = ((segmentPrefab != null) ? segmentPrefab.GetComponentInChildren<Renderer>(includeInactive: true) : null);
		if (material == null && (renderer == null || renderer.sharedMaterial == null))
		{
			return false;
		}
		if (material == null)
		{
			MaterialSource = Loc.T("cave.preview.borrowed", renderer.sharedMaterial.shader.name);
			material = new Material(renderer.sharedMaterial);
		}
		_line = gameObject.AddComponent<LineRenderer>();
		_line.material = new Material(material);
		_line.useWorldSpace = true;
		_line.loop = true;
		_line.alignment = LineAlignment.View;
		_line.textureMode = LineTextureMode.Stretch;
		_line.numCapVertices = 2;
		_line.numCornerVertices = 2;
		_line.shadowCastingMode = ShadowCastingMode.Off;
		_line.receiveShadows = false;
		_line.positionCount = 48;
		BuildFill(material);
		BuildImpact(material);
		return true;
	}

	private void BuildFill(Material source)
	{
		GameObject gameObject = new GameObject("Fill");
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		_fillMesh = new Mesh
		{
			name = "HearthBelow_DigFill"
		};
		_fillMesh.MarkDynamic();
		gameObject.AddComponent<MeshFilter>().sharedMesh = _fillMesh;
		_fillRenderer = gameObject.AddComponent<MeshRenderer>();
		_fillRenderer.material = new Material(source);
		_fillRenderer.shadowCastingMode = ShadowCastingMode.Off;
		_fillRenderer.receiveShadows = false;
		List<int> list = new();
		for (int i = 0; i < 48; i++)
		{
			int num = (i + 1) % 48;
			list.Add(0);
			list.Add(1 + i);
			list.Add(1 + num);
		}
		for (int j = 0; j < 4; j++)
		{
			int num2 = 1 + j * 48;
			int num3 = 1 + (j + 1) * 48;
			for (int k = 0; k < 48; k++)
			{
				int num4 = (k + 1) % 48;
				list.Add(num2 + k);
				list.Add(num3 + k);
				list.Add(num3 + num4);
				list.Add(num2 + k);
				list.Add(num3 + num4);
				list.Add(num2 + num4);
			}
		}
		_triangles = list.ToArray();
	}

	private Texture2D GradientTexture(bool square)
	{
		if (!Mathf.Approximately(_bakedCenter, CenterAlpha) || !Mathf.Approximately(_bakedEdge, EdgeAlpha))
		{
			if (_radial != null)
			{
				UnityEngine.Object.Destroy(_radial);
			}
			if (_boxed != null)
			{
				UnityEngine.Object.Destroy(_boxed);
			}
			_radial = null;
			_boxed = null;
			_bakedCenter = CenterAlpha;
			_bakedEdge = EdgeAlpha;
		}
		if (square && _boxed != null)
		{
			return _boxed;
		}
		if (!square && _radial != null)
		{
			return _radial;
		}
		Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false)
		{
			wrapMode = TextureWrapMode.Clamp
		};
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				float num = ((float)j + 0.5f) / 64f * 2f - 1f;
				float num2 = ((float)i + 0.5f) / 64f * 2f - 1f;
				float num3 = (square ? Mathf.Max(Mathf.Abs(num), Mathf.Abs(num2)) : Mathf.Sqrt(num * num + num2 * num2));
				float a = ((num3 > 1f) ? 0f : Mathf.Lerp(CenterAlpha, EdgeAlpha, Mathf.SmoothStep(0f, 1f, num3)));
				texture2D.SetPixel(j, i, new Color(1f, 1f, 1f, a));
			}
		}
		texture2D.Apply();
		if (square)
		{
			_boxed = texture2D;
		}
		else
		{
			_radial = texture2D;
		}
		return texture2D;
	}

	private void Basis(Vector3 normal, out Vector3 right, out Vector3 up)
	{
		if (Mathf.Abs(normal.y) > 0.7f)
		{
			right = Vector3.right;
			up = Vector3.forward;
			return;
		}
		right = Vector3.Cross(Vector3.up, normal).normalized;
		if (right.sqrMagnitude < 1E-06f)
		{
			right = Vector3.right;
		}
		up = Vector3.Cross(normal, right).normalized;
	}

	private Vector2 OutlinePoint(float progress)
	{
		if (!Square)
		{
			float f = progress * (float)Math.PI * 2f;
			return new Vector2(Mathf.Sin(f), Mathf.Cos(f));
		}
		float num = progress * 4f;
		float num2 = (num - Mathf.Floor(num)) * 2f - 1f;
		return ((int)num) switch
		{
			0 => new Vector2(num2, 1f),
			1 => new Vector2(1f, 0f - num2),
			2 => new Vector2(0f - num2, -1f),
			_ => new Vector2(-1f, num2),
		};
	}

	private sealed class Ring
	{
		internal Vector3 Center, Normal, Right, Up;
		internal bool Square, Result;
		internal float Probe, Radius, Deadline;
		internal readonly Vector3[] Vertices = new Vector3[Samples];
		internal readonly bool[] Valid = new bool[Samples];
	}

	// Rings are owned by this projector and are discarded with the HUD.
	private readonly Dictionary<float, Ring> _fits = new(Rings);

	private bool ConformRing(Vector3 center, Vector3 normal, Vector3 right, Vector3 up, float scale, float probe)
	{
		if (!CaveSettings.ReusePreview.Value)
			return FitRing(center, normal, right, up, scale, probe);
		if (!_fits.TryGetValue(scale, out var ring)) _fits[scale] = ring = new Ring();
		if (Time.unscaledTime < ring.Deadline && ring.Center == center && ring.Normal == normal &&
			ring.Right == right && ring.Up == up && ring.Probe == probe && ring.Radius == Radius && ring.Square == Square)
		{
			ring.Vertices.CopyTo(_ring, 0);
			ring.Valid.CopyTo(_valid, 0);
			return ring.Result;
		}
		ring.Result = FitRing(center, normal, right, up, scale, probe);
		_ring.CopyTo(ring.Vertices, 0);
		_valid.CopyTo(ring.Valid, 0);
		ring.Center = center;
		ring.Normal = normal;
		ring.Right = right;
		ring.Up = up;
		ring.Probe = probe;
		ring.Radius = Radius;
		ring.Square = Square;
		ring.Deadline = Time.unscaledTime + 0.2f;
		return ring.Result;
	}

	private bool FitRing(Vector3 center, Vector3 normal, Vector3 right, Vector3 up, float scale, float probe)
	{
		float num = Mathf.Max(0.5f, Radius * 0.75f);
		int num2 = 0;
		for (int i = 0; i < 48; i++)
		{
			Vector2 vector = OutlinePoint((float)i / 48f) * (Radius * scale);
			Vector3 vector2 = center + right * vector.x + up * vector.y;
			_ring[i] = vector2;
			_valid[i] = Physics.Raycast(vector2 + normal * probe, -normal, out var hitInfo, probe * 2f, _mask) && (hitInfo.point - vector2).sqrMagnitude <= num * num;
			if (_valid[i])
			{
				_ring[i] = hitInfo.point;
				num2++;
			}
		}
		return num2 * 3 >= 48;
	}

	private Vector3 Lift(Vector3 point, Vector3 normal)
	{
		point += normal * 0.08f;
		if (_camera == null)
		{
			_camera = Camera.main;
		}
		if (_camera == null)
		{
			return point;
		}
		Vector3 vector = _camera.transform.position - point;
		if (!(vector.sqrMagnitude > 1E-06f))
		{
			return point;
		}
		return point + vector.normalized * 0.12f;
	}

	private void LateUpdate()
	{
		if (_line == null)
		{
			return;
		}
		Vector3 normal = ((Normal.sqrMagnitude > 1E-06f) ? Normal.normalized : Vector3.up);
		Basis(normal, out var right, out var up);
		Vector3 position = transform.position;
		float probe = Mathf.Max(1.5f, Radius);
		bool flag = ShowFill && _fillRenderer != null && _fillMesh != null;
		for (int i = ((!flag) ? 4 : 0); i < 5; i++)
		{
			if (!ConformRing(position, normal, right, up, RingScale[i], probe) && i == 4)
			{
				Hide();
				return;
			}
			if (i == 4)
			{
				for (int j = 0; j < 48; j++)
				{
					_rim[j] = Lift(_ring[j], normal);
				}
			}
			if (flag)
			{
				for (int k = 0; k < 48; k++)
				{
					int num = 1 + i * 48 + k;
					_vertices[num] = Lift(_ring[k], normal) - position;
					Vector2 vector = OutlinePoint((float)k / 48f) * RingScale[i];
					_uv[num] = new Vector2(0.5f + vector.x * 0.5f, 0.5f + vector.y * 0.5f);
					_colors[num] = Color.white;
				}
			}
		}
		if (_line.enabled != ShowOutline)
		{
			_line.enabled = ShowOutline;
		}
		if (ShowOutline)
		{
			_line.SetPositions(_rim);
			_line.widthMultiplier = Width;
			LineRenderer? line = _line;
			Color startColor = (_line.endColor = EdgeTint);
			line.startColor = startColor;
			_line.material.color = Color.white;
		}
		UpdateImpact(normal, right, up);
		if (_fillRenderer != null && _fillRenderer.enabled != flag)
		{
			_fillRenderer.enabled = flag;
		}
		if (flag)
		{
			_vertices[0] = Lift(position, normal) - position;
			_uv[0] = new Vector2(0.5f, 0.5f);
			_colors[0] = Color.white;
			_fillMesh.Clear();
			_fillMesh.vertices = _vertices;
			_fillMesh.uv = _uv;
			_fillMesh.colors = _colors;
			_fillMesh.triangles = _triangles;
			_fillMesh.RecalculateBounds();
			_fillRenderer.material.mainTexture = GradientTexture(Square);
			_fillRenderer.material.color = Tint;
		}
	}

	private void Hide()
	{
		if (_line != null && _line.enabled)
		{
			_line.enabled = false;
		}
		if (_fillRenderer != null && _fillRenderer.enabled)
		{
			_fillRenderer.enabled = false;
		}
		if (_impactRenderer != null && _impactRenderer.enabled)
		{
			_impactRenderer.enabled = false;
		}
	}

	private void BuildImpact(Material source)
	{
		GameObject gameObject = new GameObject("Impact");
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		_impactMesh = new Mesh
		{
			name = "HearthBelow_DigImpact"
		};
		_impactMesh.MarkDynamic();
		gameObject.AddComponent<MeshFilter>().sharedMesh = _impactMesh;
		_impactRenderer = gameObject.AddComponent<MeshRenderer>();
		_impactRenderer.material = new Material(source);
		_impactRenderer.shadowCastingMode = ShadowCastingMode.Off;
		_impactRenderer.receiveShadows = false;
	}

	private void UpdateImpact(Vector3 normal, Vector3 right, Vector3 up)
	{
		if (_impactRenderer == null || _impactMesh == null)
		{
			return;
		}
		if (_impactRenderer.enabled != ShowImpact)
		{
			_impactRenderer.enabled = ShowImpact;
		}
		if (ShowImpact)
		{
			float num = Mathf.Max(0.04f, ImpactSize);
			ImpactVertices.Clear();
			ImpactTriangles.Clear();
			Vector3 vector = normal * 0.099999994f;
			Disc(right, up, vector, 0f, num * 0.28f, 14);
			Disc(right, up, vector, num * 0.62f, num * 0.82f, 26);
			for (int i = 0; i < 4; i++)
			{
				float num2 = (float)i * (float)Math.PI * 0.5f;
				Vector3 vector2 = right * Mathf.Sin(num2) + up * Mathf.Cos(num2);
				Vector3 vector3 = right * Mathf.Sin(num2 + (float)Math.PI / 2f) + up * Mathf.Cos(num2 + (float)Math.PI / 2f);
				Vector3 vector4 = vector2 * (num * 0.92f) + vector;
				Vector3 vector5 = vector2 * (num * 1.3f) + vector;
				float num3 = num * 0.06f;
				int count = ImpactVertices.Count;
				ImpactVertices.Add(vector4 - vector3 * num3);
				ImpactVertices.Add(vector4 + vector3 * num3);
				ImpactVertices.Add(vector5 + vector3 * num3);
				ImpactVertices.Add(vector5 - vector3 * num3);
				ImpactTriangles.Add(count);
				ImpactTriangles.Add(count + 1);
				ImpactTriangles.Add(count + 2);
				ImpactTriangles.Add(count);
				ImpactTriangles.Add(count + 2);
				ImpactTriangles.Add(count + 3);
			}
			_impactMesh.Clear();
			_impactMesh.SetVertices(ImpactVertices);
			_impactMesh.SetTriangles(ImpactTriangles, 0);
			_impactMesh.RecalculateBounds();
			_impactRenderer.material.color = EdgeTint;
		}
	}

	private static void Disc(Vector3 right, Vector3 up, Vector3 lift, float inner, float outer, int segments)
	{
		int count = ImpactVertices.Count;
		for (int i = 0; i < segments; i++)
		{
			float f = (float)i / (float)segments * (float)Math.PI * 2f;
			Vector3 vector = right * Mathf.Sin(f) + up * Mathf.Cos(f);
			ImpactVertices.Add(vector * inner + lift);
			ImpactVertices.Add(vector * outer + lift);
		}
		for (int j = 0; j < segments; j++)
		{
			int num = count + j * 2;
			int num2 = count + (j + 1) % segments * 2;
			ImpactTriangles.Add(num);
			ImpactTriangles.Add(num + 1);
			ImpactTriangles.Add(num2 + 1);
			ImpactTriangles.Add(num);
			ImpactTriangles.Add(num2 + 1);
			ImpactTriangles.Add(num2);
		}
	}
}
