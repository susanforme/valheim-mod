using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class RunePuzzle : MonoBehaviour
{
	private sealed class Board
	{
		internal int Index;

		internal Transform Root;

		internal Transform[] Blocks = new Transform[9];

		internal Material[] Marks = new Material[9];

		internal Light Glow;

		internal GameObject Orb;

		internal float Lit;

		internal float Rise;

		internal float[] Right = new float[9];

		internal bool WasLit;
	}

	internal RoomState State;

	internal string Id = "rb";

	internal string KeyItem = "";

	internal Vector3 Meet;

	internal readonly Dictionary<int, RuneBoardSpot> Spots = new Dictionary<int, RuneBoardSpot>();

	private const int Cells = 9;

	private static readonly string[] Glyphs = new string[9] { "f", "u", "th", "r", "g", "h", "t", "b", "m" };

	private const double Delay = 1.0;

	private const double Fly = 3.2;

	private const double Hold = 1.8;

	private const double KeyAfter = 3.0;

	private const float OrbSize = 3f;

	private const string Flame = "fx_Torch_Blue";

	private static readonly Color Dim = new Color(0.86f, 0.9f, 0.95f, 1f);

	private static readonly Color Bright = new Color(0.2f, 0.78f, 1f, 1f);

	private readonly Board[] boards = new Board[3];

	private readonly int[][] arrangement = new int[3][]
	{
		new int[9],
		new int[9],
		new int[9]
	};

	private readonly List<Texture2D> textures = new List<Texture2D>();

	private bool built;

	private bool merged;

	private bool burst;

	private Vector3 sphereShift;

	private GameObject sphere;

	private Light sphereLight;

	private float nextTry;

	private Transform space;

	private Vector3 MeetWorld => space.TransformPoint(Meet);

	private string K(string what)
	{
		return State.K(Id, what);
	}

	private string ArrangementKey(int n)
	{
		if (n != 0)
		{
			return K("b" + n);
		}
		return K("tar");
	}

	private bool Solved(int n)
	{
		if (n != 0)
		{
			return State.GetLong(K("d" + n), 0L) != 0;
		}
		return true;
	}

	private void Update()
	{
		if (State == null || !State.Valid)
		{
			return;
		}
		if (!built)
		{
			if (!ReadAll())
			{
				if (State.View.IsOwner())
				{
					Generate();
				}
				return;
			}
			built = true;
			try
			{
				Build();
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("IT dung rune boards " + Id + ": " + ex);
			}
		}
		ReadAll();
		if (boards[0] != null)
		{
			Animate();
			Finale();
		}
	}

	private bool ReadAll()
	{
		int[][] array = new int[3][];
		for (int i = 0; i < 3; i++)
		{
			array[i] = new int[9];
			if (!ParseInto(State.GetString(ArrangementKey(i)), array[i]))
			{
				return false;
			}
		}
		for (int j = 0; j < 3; j++)
		{
			Array.Copy(array[j], arrangement[j], 9);
		}
		return true;
	}

	internal static bool ParseInto(string text, int[] into)
	{
		string[] array = text.Split(',');
		if (array.Length != into.Length)
		{
			return false;
		}
		int[] array2 = new int[into.Length];
		for (int i = 0; i < array2.Length; i++)
		{
			if (!int.TryParse(array[i], out array2[i]) || array2[i] < 0 || array2[i] >= 9)
			{
				return false;
			}
			if (Array.IndexOf(array2, array2[i], 0, i) >= 0)
			{
				return false;
			}
		}
		Array.Copy(array2, into, array2.Length);
		return true;
	}

	internal static string Join(int[] a)
	{
		return string.Join(",", Array.ConvertAll(a, (int x) => x.ToString()));
	}

	internal static int[] Shuffled()
	{
		int[] array = new int[9];
		for (int i = 0; i < 9; i++)
		{
			array[i] = i;
		}
		for (int num = 8; num > 0; num--)
		{
			int num2 = UnityEngine.Random.Range(0, num + 1);
			int num3 = array[num];
			array[num] = array[num2];
			array[num2] = num3;
		}
		return array;
	}

	internal static int Same(int[] a, int[] b)
	{
		int num = 0;
		for (int i = 0; i < 9; i++)
		{
			if (a[i] == b[i])
			{
				num++;
			}
		}
		return num;
	}

	private void Generate()
	{
		int[] array = Shuffled();
		int[] a = null;
		int[] array2 = null;
		for (int i = 0; i < 400; i++)
		{
			a = Shuffled();
			array2 = Shuffled();
			if (Same(a, array) <= 2 && Same(array2, array) <= 2 && Same(a, array2) <= 3)
			{
				break;
			}
		}
		State.Set(K("tar"), Join(array));
		State.Set(K("b1"), Join(a));
		State.Set(K("b2"), Join(array2));
		Host.Log.LogInfo("IT dung rune boards " + Id + ": pattern " + Join(array) + "; boards " + Join(a) + " and " + Join(array2) + ".");
	}

	internal static Material Marble()
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab("blackmarble_1x1") : null);
		if (gameObject != null)
		{
			MeshRenderer[] componentsInChildren = gameObject.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
			foreach (MeshRenderer meshRenderer in componentsInChildren)
			{
				if (meshRenderer.sharedMaterial != null)
				{
					return meshRenderer.sharedMaterial;
				}
			}
		}
		Host.Log.LogWarning("IT dung rune boards: no black marble in the game, plain stone is used.");
		return Scenery.Stone();
	}

	private static Bounds ModelBounds(GameObject model, Transform space)
	{
		Bounds result = new Bounds(Vector3.zero, Vector3.zero);
		bool flag = true;
		MeshFilter[] componentsInChildren = model.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if (meshFilter.sharedMesh == null)
			{
				continue;
			}
			Matrix4x4 matrix4x = space.worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
			Bounds bounds = meshFilter.sharedMesh.bounds;
			for (int j = 0; j < 8; j++)
			{
				Vector3 point = bounds.center + Vector3.Scale(bounds.extents, new Vector3(((j & 1) == 0) ? (-1f) : 1f, ((j & 2) == 0) ? (-1f) : 1f, ((j & 4) == 0) ? (-1f) : 1f));
				Vector3 vector = matrix4x.MultiplyPoint3x4(point);
				if (flag)
				{
					result = new Bounds(vector, Vector3.zero);
					flag = false;
				}
				else
				{
					result.Encapsulate(vector);
				}
			}
		}
		return result;
	}

	internal static GameObject MakeBlock(Transform parent, string name, Vector3 at, Material marble)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = at;
		int num = LayerMask.NameToLayer("piece");
		if (num >= 0)
		{
			gameObject.layer = num;
		}
		GameObject gameObject2 = Scenery.Decor("blackmarble_1x1", gameObject.transform, Vector3.zero, Quaternion.identity, Vector3.one);
		Bounds bounds = ((gameObject2 != null) ? ModelBounds(gameObject2, gameObject.transform) : default(Bounds));
		if (gameObject2 == null || bounds.size.sqrMagnitude < 0.0001f)
		{
			if (gameObject2 != null)
			{
				UnityEngine.Object.Destroy(gameObject2);
			}
			Host.Log.LogWarning("IT dung rune boards: no blackmarble_1x1 in the game, a plain box is used.");
			GameObject gameObject3 = Scenery.Box("Model", gameObject.transform, new Vector3(0f, 0f, -0.15f), new Vector3(0.97f, 0.97f, 0.3f), "piece", keepCollider: false);
			if (marble != null)
			{
				gameObject3.GetComponent<MeshRenderer>().sharedMaterial = marble;
			}
		}
		else
		{
			Vector3 size = bounds.size;
			if (size.x < size.z * 0.85f && size.x <= size.y)
			{
				gameObject2.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
			}
			else if (size.y < size.z * 0.85f && size.y < size.x)
			{
				gameObject2.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			}
			bounds = ModelBounds(gameObject2, gameObject.transform);
			gameObject2.transform.localScale = Vector3.one * (0.97f / Mathf.Max(bounds.size.x, bounds.size.y));
			bounds = ModelBounds(gameObject2, gameObject.transform);
			gameObject2.transform.localPosition = new Vector3(0f - bounds.center.x, 0f - bounds.center.y, 0f - bounds.max.z);
		}
		BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
		boxCollider.center = new Vector3(0f, 0f, -0.3f);
		boxCollider.size = new Vector3(0.97f, 0.97f, 0.6f);
		return gameObject;
	}

	private static GameObject FitBox(Transform parent, string prefab, Vector3 centre, Vector3 size)
	{
		GameObject gameObject = Scenery.Decor(prefab, parent, Vector3.zero, Quaternion.identity, Vector3.one);
		if (gameObject == null)
		{
			return null;
		}
		Bounds bounds = ModelBounds(gameObject, parent);
		if (bounds.size.x < 0.001f || bounds.size.y < 0.001f || bounds.size.z < 0.001f)
		{
			UnityEngine.Object.Destroy(gameObject);
			return null;
		}
		gameObject.transform.localScale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
		bounds = ModelBounds(gameObject, parent);
		gameObject.transform.localPosition = centre - bounds.center;
		return gameObject;
	}

	internal static void MakeSlab(Transform root, Vector3 size, Vector3 centre, Material marble)
	{
		GameObject gameObject = new GameObject("Slab");
		gameObject.transform.SetParent(root, worldPositionStays: false);
		gameObject.transform.localPosition = centre;
		int num = LayerMask.NameToLayer("piece");
		if (num >= 0)
		{
			gameObject.layer = num;
		}
		int num2 = Mathf.Max(1, Mathf.RoundToInt(size.x / 1.9f));
		int num3 = Mathf.Max(1, Mathf.CeilToInt(size.y / 2f));
		int num4 = Mathf.Max(1, Mathf.CeilToInt(size.z / 2f));
		Vector3 size2 = new Vector3(size.x / (float)num2, size.y / (float)num3, size.z / (float)num4);
		bool flag = true;
		for (int i = 0; (i < num2) & flag; i++)
		{
			for (int j = 0; (j < num3) & flag; j++)
			{
				for (int k = 0; k < num4; k++)
				{
					if (FitBox(centre: new Vector3(((float)i + 0.5f) * size2.x - size.x / 2f, ((float)j + 0.5f) * size2.y - size.y / 2f, ((float)k + 0.5f) * size2.z - size.z / 2f), parent: gameObject.transform, prefab: "blackmarble_2x2x2", size: size2) == null)
					{
						flag = false;
						break;
					}
				}
			}
		}
		if (!flag)
		{
			Host.Log.LogWarning("IT dung rune boards: no blackmarble_2x2x2 in the game, a plain box is used.");
			foreach (Transform item in gameObject.transform)
			{
				UnityEngine.Object.Destroy(item.gameObject);
			}
			GameObject gameObject2 = Scenery.Box("SlabBox", gameObject.transform, Vector3.zero, size, "piece", keepCollider: false);
			if (marble != null)
			{
				gameObject2.GetComponent<MeshRenderer>().sharedMaterial = marble;
			}
		}
		gameObject.AddComponent<BoxCollider>().size = size;
	}

	private static Vector3 CellPos(int cell)
	{
		return new Vector3(cell % 3 - 1, 1 - cell / 3, -0.15f);
	}

	internal static bool Adjacent(int a, int b)
	{
		return Mathf.Abs(a % 3 - b % 3) + Mathf.Abs(a / 3 - b / 3) == 1;
	}

	private void Build()
	{
		space = ((base.transform.parent != null) ? base.transform.parent : base.transform);
		Material marble = Marble();
		Texture2D[] array = new Texture2D[9];
		for (int i = 0; i < 9; i++)
		{
			array[i] = RuneWall.Glyph(Glyphs[i], 256);
			textures.Add(array[i]);
		}
		Shader shader = Shader.Find("Sprites/Default");
		foreach (KeyValuePair<int, RuneBoardSpot> spot in Spots)
		{
			int key = spot.Key;
			if (key < 0 || key > 2)
			{
				continue;
			}
			Board board = new Board
			{
				Index = key
			};
			Transform transform = new GameObject("RuneBoard" + key).transform;
			transform.SetParent(space, worldPositionStays: false);
			transform.localPosition = spot.Value.Position;
			transform.localRotation = spot.Value.Rotation;
			board.Root = transform;
			float num = 1.9f;
			float num2 = 0f - spot.Value.Drop - 0.2f;
			float num3 = Mathf.Max(0.6f, spot.Value.Depth);
			MakeSlab(transform, new Vector3(3.6f, num - num2, num3), new Vector3(0f, (num + num2) / 2f, -0.3f - num3 / 2f), marble);
			for (int j = 0; j < 9; j++)
			{
				int rune = j;
				int cell = Array.IndexOf(arrangement[key], rune);
				GameObject gameObject = MakeBlock(transform, "Block" + rune, CellPos(cell), marble);
				board.Blocks[rune] = gameObject.transform;
				GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Quad);
				UnityEngine.Object.Destroy(gameObject2.GetComponent<Collider>());
				gameObject2.name = "Rune";
				gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
				gameObject2.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
				gameObject2.transform.localPosition = new Vector3(0f, 0f, 0.04f);
				gameObject2.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
				Material material = new Material(shader)
				{
					mainTexture = array[rune],
					color = Dim,
					name = "IT dung rune block"
				};
				gameObject2.GetComponent<Renderer>().sharedMaterial = material;
				board.Marks[rune] = material;
				if (key > 0)
				{
					int number = key;
					Use.On(gameObject, Host.T("Rune block"), () => HoverText(number, rune), (Humanoid user) =>
					{
						Press(number, rune, user);
						return true;
					});
				}
			}
			Light light = new GameObject("RuneBoardLight").AddComponent<Light>();
			light.transform.SetParent(transform, worldPositionStays: false);
			light.transform.localPosition = new Vector3(0f, 0.6f, 2.2f);
			light.type = LightType.Point;
			light.color = new Color(0.35f, 0.7f, 1f);
			light.range = 9f;
			light.intensity = 0f;
			light.shadows = LightShadows.None;
			board.Glow = light;
			board.Orb = Vfx.Visual("fx_Torch_Blue", transform.TransformPoint(OrbHome()), 3f);
			if (board.Orb != null)
			{
				board.Orb.SetActive(value: false);
			}
			else
			{
				Host.Log.LogWarning("IT dung rune boards: the game has no fx_Torch_Blue for the blue flame.");
			}
			boards[key] = board;
		}
	}

	private static Vector3 OrbHome()
	{
		return new Vector3(0f, 3.3f, 0.3f);
	}

	private string HoverText(int n, int rune)
	{
		if (Solved(n))
		{
			return "";
		}
		int num = State.GetInt(K("s" + n)) - 1;
		int num2 = Array.IndexOf(arrangement[n], rune);
		if (num < 0)
		{
			return Host.T("Take the block");
		}
		if (num == num2)
		{
			return Host.T("Put the block down");
		}
		if (!Adjacent(num, num2))
		{
			return Host.T("Only a neighbour can be swapped");
		}
		return Host.T("Swap with the block you hold");
	}

	private void Press(int n, int rune, Humanoid user)
	{
		if (Solved(n))
		{
			return;
		}
		Vector3 position = ((boards[n] != null && boards[n].Blocks[rune] != null) ? boards[n].Blocks[rune].position : transform.position);
		int num = Array.IndexOf(arrangement[n], rune);
		int num2 = State.GetInt(K("s" + n)) - 1;
		if (num2 < 0)
		{
			State.Set(K("s" + n), num + 1);
			Fx.Play("sfx_rock_hit", position, Quaternion.identity, 2f);
			return;
		}
		if (num2 == num)
		{
			State.Set(K("s" + n), 0);
			return;
		}
		if (!Adjacent(num2, num))
		{
			user.Message(MessageHud.MessageType.Center, Host.T("Only neighbouring blocks can be swapped."));
			return;
		}
		int[] array = (int[])arrangement[n].Clone();
		int num3 = array[num2];
		array[num2] = array[num];
		array[num] = num3;
		State.Set(ArrangementKey(n), Join(array));
		State.Set(K("s" + n), 0);
		Fx.Play("sfx_rock_hit", position, Quaternion.identity, 2f);
		if (Same(array, arrangement[0]) == 9)
		{
			State.Set(K("d" + n), RoomState.Now());
			int n2 = 3 - n;
			if (Solved(n2))
			{
				State.Set(K("fin"), RoomState.Now());
			}
		}
	}

	private void Animate()
	{
		float deltaTime = Time.deltaTime;
		float num = 0.85f + 0.15f * Mathf.Sin(Time.time * 3f);
		double num2 = FinSince();
		for (int i = 0; i < 3; i++)
		{
			Board board = boards[i];
			if (board == null)
			{
				continue;
			}
			int num3 = ((i > 0) ? (State.GetInt(K("s" + i)) - 1) : (-1));
			bool flag = Solved(i);
			board.Rise = Mathf.MoveTowards(board.Rise, flag ? 1f : 0f, deltaTime / 1f);
			for (int j = 0; j < 9; j++)
			{
				Transform transform = board.Blocks[j];
				if (!(transform == null))
				{
					int num4 = Array.IndexOf(arrangement[i], j);
					Vector3 target = CellPos(num4) + ((num4 == num3) ? new Vector3(0f, 0f, 0.22f) : Vector3.zero);
					transform.localPosition = Vector3.MoveTowards(transform.localPosition, target, 5f * deltaTime);
					board.Right[j] = Mathf.MoveTowards(board.Right[j], (arrangement[i][num4] == arrangement[0][num4]) ? 1f : 0f, deltaTime / 0.35f);
					Color color = Color.Lerp(Dim, new Color(Bright.r * num, Bright.g * num, Bright.b, 1f), board.Right[j]);
					if (num4 == num3)
					{
						color = Color.Lerp(color, new Color(0.8f, 0.95f, 1f, 1f), 0.85f);
					}
					board.Marks[j].color = color;
				}
			}
			float num5 = 0f;
			for (int k = 0; k < 9; k++)
			{
				num5 += board.Right[k];
			}
			board.Lit = num5 / 9f;
			if (board.Glow != null)
			{
				board.Glow.intensity = board.Lit * 1.6f * num;
			}
			if (flag && !board.WasLit)
			{
				board.WasLit = true;
				if (i > 0 && RoomState.Since(State.GetLong(K("d" + i), 0L)) < 4.0)
				{
					Fx.Play("sfx_weapons_lightning_enable", board.Root.position, Quaternion.identity, 4f);
				}
			}
			if (!flag)
			{
				board.WasLit = false;
			}
			GameObject orb = board.Orb;
			if (orb == null)
			{
				continue;
			}
			bool flag2 = num2 >= 4.2;
			bool flag3 = board.Rise > 0.02f && !flag2;
			if (orb.activeSelf != flag3)
			{
				orb.SetActive(flag3);
			}
			if (flag3)
			{
				Vector3 vector = board.Root.TransformPoint(OrbHome()) + Vector3.up * (0.12f * Mathf.Sin(Time.time * 1.6f + (float)i * 2.1f));
				Vector3 position = vector;
				if (num2 > 1.0)
				{
					float num6 = Mathf.Clamp01((float)((num2 - 1.0) / 3.2));
					num6 = num6 * num6 * (3f - 2f * num6);
					position = Vector3.Lerp(vector, MeetWorld, num6);
				}
				orb.transform.position = position;
				orb.transform.localScale = Vector3.one * (3f * board.Rise);
			}
		}
	}

	private double FinSince()
	{
		long num = State.GetLong(K("fin"), 0L);
		if (num != 0L)
		{
			return RoomState.Since(num);
		}
		return -1.0;
	}

	private void Finale()
	{
		double num = FinSince();
		if (num < 0.0)
		{
			if (merged || burst)
			{
				merged = false;
				burst = false;
				Wipe();
			}
			return;
		}
		double num2 = 4.2;
		double num3 = num2 + 1.8;
		if (num >= num2 && !merged)
		{
			merged = true;
			if (num < num2 + 3.0)
			{
				Fx.Play("sfx_weapons_lightning_impact", MeetWorld, Quaternion.identity, 4f);
				Fx.Play("fx_lightningweapon_hit", MeetWorld, Quaternion.identity, 4f, 2f);
				Fx.Shake(MeetWorld, 45f, 0.2f);
				sphere = Vfx.Visual("fx_Torch_Blue", MeetWorld, 7f);
				sphereShift = Vector3.zero;
				if (sphere != null)
				{
					sphereLight = new GameObject("SphereLight").AddComponent<Light>();
					sphereLight.transform.SetParent(sphere.transform, worldPositionStays: false);
					sphereLight.type = LightType.Point;
					sphereLight.color = new Color(0.4f, 0.75f, 1f);
					sphereLight.range = 16f;
					sphereLight.intensity = 1.5f;
					sphereLight.shadows = LightShadows.None;
				}
			}
		}
		if (num >= num2 && num < num3 && sphere != null)
		{
			float num4 = (float)((num - num2) / 1.8);
			sphereShift = Vector3.Lerp(sphereShift, SphereCenter() - sphere.transform.position, 0.2f);
			sphere.transform.position = MeetWorld - sphereShift;
			sphere.transform.localScale = Vector3.one * Mathf.Lerp(7f, 13f, num4 * num4) * (1f + 0.05f * Mathf.Sin(Time.time * 18f));
			if (sphereLight != null)
			{
				sphereLight.intensity = Mathf.Lerp(1.5f, 5f, num4);
			}
		}
		if (num >= num3 && !burst)
		{
			burst = true;
			Vector3 meetWorld = MeetWorld;
			if (sphere != null)
			{
				UnityEngine.Object.Destroy(sphere);
				sphere = null;
				sphereLight = null;
			}
			if (num < num3 + 3.0)
			{
				Fx.Play("fx_aspect_death", meetWorld, Quaternion.identity, 8f, 2f);
				Fx.Play("aspect_aoe_explosion", meetWorld, Quaternion.identity, 8f, 1.5f);
				Fx.Play("sfx_eikthyr_death", meetWorld, Quaternion.identity);
				Fx.Shake(meetWorld, 50f, 0.3f);
			}
		}
		if (num >= num2 && State.GetInt(K("key")) == 0 && (State.View.IsOwner() || num > num2 + 6.0) && Time.time >= nextTry)
		{
			MakeKey();
		}
	}

	private Vector3 SphereCenter()
	{
		if (sphere == null)
		{
			return MeetWorld;
		}
		Bounds? bounds = null;
		Renderer[] componentsInChildren = sphere.GetComponentsInChildren<Renderer>();
		foreach (Renderer renderer in componentsInChildren)
		{
			if (renderer.enabled)
			{
				if (!bounds.HasValue)
				{
					bounds = renderer.bounds;
					continue;
				}
				Bounds value = bounds.Value;
				value.Encapsulate(renderer.bounds);
				bounds = value;
			}
		}
		if (!bounds.HasValue || !(bounds.Value.size.sqrMagnitude > 0.25f))
		{
			return MeetWorld;
		}
		return bounds.Value.center;
	}

	private void MakeKey()
	{
		nextTry = Time.time + 2f;
		GameObject gameObject = ((ZNetScene.instance != null && KeyItem.Length > 0) ? ZNetScene.instance.GetPrefab(KeyItem) : null);
		State.Set(K("key"), 1);
		if (gameObject == null)
		{
			Host.Log.LogWarning("IT dung rune boards " + Id + ": no key item \"" + KeyItem + "\" in the game.");
			return;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, MeetWorld, Quaternion.identity);
		Rigidbody component = gameObject2.GetComponent<Rigidbody>();
		if (component != null)
		{
			component.isKinematic = false;
			component.useGravity = true;
			component.velocity = Vector3.down * 3f;
			component.WakeUp();
		}
		ZNetView component2 = gameObject2.GetComponent<ZNetView>();
		if (component2 != null && component2.IsValid())
		{
			component2.GetZDO().Set("td_runekey", 1);
		}
		Host.Log.LogInfo("IT dung rune boards " + Id + ": the key falls from " + MeetWorld.ToString() + ".");
	}

	private void Wipe()
	{
		if (sphere != null)
		{
			UnityEngine.Object.Destroy(sphere);
		}
		sphere = null;
		sphereLight = null;
	}

	private void OnDestroy()
	{
		Wipe();
		Board[] array = boards;
		foreach (Board board in array)
		{
			if (board == null)
			{
				continue;
			}
			if (board.Orb != null)
			{
				UnityEngine.Object.Destroy(board.Orb);
			}
			Material[] marks = board.Marks;
			foreach (Material material in marks)
			{
				if (material != null)
				{
					UnityEngine.Object.Destroy(material);
				}
			}
		}
		foreach (Texture2D texture in textures)
		{
			if (texture != null)
			{
				UnityEngine.Object.Destroy(texture);
			}
		}
	}
}
