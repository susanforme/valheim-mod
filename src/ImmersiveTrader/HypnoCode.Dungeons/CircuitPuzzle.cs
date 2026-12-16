using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class CircuitPuzzle : MonoBehaviour
{
	internal RoomState State;

	internal string Id = "cb";

	internal RuneBoardSpot Spot;

	internal Dictionary<string, Mover> Movers;

	private const int Cells = 9;

	internal static readonly string[] Tiles = new string[9] { "tl", "tm", "tr", "ml", "c", "mr", "bl", "bm", "br" };

	private static readonly Color Dim = new Color(0.86f, 0.9f, 0.95f, 1f);

	private static readonly int[][] Pairs = new int[12][]
	{
		new int[3] { 0, 1, 0 },
		new int[3] { 1, 2, 0 },
		new int[3] { 3, 4, 0 },
		new int[3] { 4, 5, 0 },
		new int[3] { 6, 7, 0 },
		new int[3] { 7, 8, 0 },
		new int[3] { 0, 3, 1 },
		new int[3] { 3, 6, 1 },
		new int[3] { 1, 4, 1 },
		new int[3] { 4, 7, 1 },
		new int[3] { 2, 5, 1 },
		new int[3] { 5, 8, 1 }
	};

	private const float Face = 0.78f;

	private const float Pitch = 1f;

	private const float WallZ = -0.3f;

	private const float FlashSeconds = 1.5f;

	private Color bright = new Color(0.2f, 0.78f, 1f, 1f);

	private readonly GameObject[] linkQuads = new GameObject[12];

	private readonly Material[] linkMarks = new Material[12];

	private readonly Transform[] pictureQuads = new Transform[9];

	internal static float Lift = 0.03f;

	private readonly float[] linkLevel = new float[12];

	private readonly int[] arrangement = new int[9];

	private readonly Transform[] blocks = new Transform[9];

	private readonly Material[] marks = new Material[9];

	private readonly float[] right = new float[9];

	private readonly List<Texture2D> textures = new List<Texture2D>();

	private Transform board;

	private Light lamp;

	private bool built;

	private bool flashed;

	private float flash;

	private bool Solved => State.GetLong(K("d"), 0L) != 0;

	private static void Palette(string name, out Color bright, out Color lampColour)
	{
		string text = (name ?? "").ToLowerInvariant();
		if (!(text == "red"))
		{
			if (text == "green")
			{
				bright = new Color(0.3f, 1f, 0.42f, 1f);
				lampColour = new Color(0.4f, 1f, 0.5f);
			}
			else
			{
				bright = new Color(0.2f, 0.78f, 1f, 1f);
				lampColour = new Color(0.35f, 0.7f, 1f);
			}
		}
		else
		{
			bright = new Color(1f, 0.28f, 0.2f, 1f);
			lampColour = new Color(1f, 0.35f, 0.25f);
		}
	}

	private string K(string what)
	{
		return State.K(Id, what);
	}

	private void Update()
	{
		if (State == null || !State.Valid || Spot == null)
		{
			return;
		}
		if (!built)
		{
			if (!Read())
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
				board = null;
				Host.Log.LogWarning("IT dung circuit " + Id + ": " + ex);
			}
		}
		Read();
		if (!(board == null))
		{
			Animate();
		}
	}

	private bool Read()
	{
		return RunePuzzle.ParseInto(State.GetString(K("b")), arrangement);
	}

	private static int InPlace(int[] a)
	{
		int num = 0;
		for (int i = 0; i < 9; i++)
		{
			if (a[i] == i)
			{
				num++;
			}
		}
		return num;
	}

	private void Generate()
	{
		int[] a = RunePuzzle.Shuffled();
		for (int i = 0; i < 400; i++)
		{
			if (InPlace(a) <= 2)
			{
				break;
			}
			a = RunePuzzle.Shuffled();
		}
		State.Set(K("b"), RunePuzzle.Join(a));
		Host.Log.LogInfo("IT dung circuit " + Id + ": the board is mixed as " + RunePuzzle.Join(a) + ".");
	}

	private static Vector3 CellPos(int cell)
	{
		return new Vector3((float)(1 - cell % 3) * 1f, (float)(1 - cell / 3) * 1f, -0.15f);
	}

	private static Texture2D Load(string tile)
	{
		using Stream stream = typeof(CircuitPuzzle).Assembly.GetManifestResourceStream("ImmersiveTrader.Dungeons.assets.circuit_" + tile + ".png");
		if (stream == null)
		{
			return null;
		}
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true)
		{
			name = "IT dung circuit " + tile,
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Trilinear,
			anisoLevel = 4
		};
		texture2D.LoadImage(memoryStream.ToArray());
		return texture2D;
	}

	private void Build()
	{
		Transform parent = ((base.transform.parent != null) ? base.transform.parent : base.transform);
		if (Spot.With.Length > 0 && Movers != null && Movers.TryGetValue(Spot.With, out var value))
		{
			parent = value.transform;
		}
		Texture2D[] array = new Texture2D[9];
		for (int i = 0; i < 9; i++)
		{
			array[i] = Load(Tiles[i]);
			if (array[i] == null)
			{
				Host.Log.LogWarning("IT dung circuit " + Id + ": the picture of the piece " + Tiles[i] + " is not in the DLL, the board is not made.");
				return;
			}
			textures.Add(array[i]);
		}
		Palette(Spot.Colour, out bright, out var lampColour);
		Texture2D texture2D = Load("link");
		if (texture2D == null)
		{
			Host.Log.LogWarning("IT dung circuit " + Id + ": the picture of the link is not in the DLL, the seams will not glow.");
		}
		else
		{
			textures.Add(texture2D);
		}
		Material marble = RunePuzzle.Marble();
		Shader shader = Shader.Find("Sprites/Default");
		Transform transform = new GameObject("CircuitBoard").transform;
		transform.SetParent(parent, worldPositionStays: false);
		transform.localPosition = Spot.Position;
		transform.localRotation = Spot.Rotation;
		float num = 1.9f;
		float num2 = 0f - Spot.Drop - 0.2f;
		float num3 = Mathf.Max(0.6f, Spot.Depth);
		if (Spot.Backing)
		{
			RunePuzzle.MakeSlab(transform, new Vector3(3.6f, num - num2, num3), new Vector3(0f, (num + num2) / 2f, -0.3f - num3 / 2f), marble);
		}
		for (int j = 0; j < 9; j++)
		{
			int cell = Array.IndexOf(arrangement, j);
			GameObject gameObject = RunePuzzle.MakeBlock(transform, "Block" + Tiles[j], CellPos(cell), marble);
			blocks[j] = gameObject.transform;
			GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Quad);
			UnityEngine.Object.Destroy(gameObject2.GetComponent<Collider>());
			gameObject2.name = "Circuit";
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
			gameObject2.transform.localPosition = new Vector3(0f, 0f, Lift);
			pictureQuads[j] = gameObject2.transform;
			gameObject2.transform.localScale = new Vector3(0.78f, 0.78f, 1f);
			Material material = new Material(shader)
			{
				mainTexture = array[j],
				color = Dim,
				name = "IT dung circuit block"
			};
			gameObject2.GetComponent<Renderer>().sharedMaterial = material;
			marks[j] = material;
			int held = j;
			Use.On(gameObject, Host.T("Circuit block"), () => HoverText(held), (Humanoid user) =>
			{
				Press(held, user);
				return true;
			});
		}
		if (texture2D != null)
		{
			for (int num4 = 0; num4 < Pairs.Length; num4++)
			{
				GameObject gameObject3 = GameObject.CreatePrimitive(PrimitiveType.Quad);
				UnityEngine.Object.Destroy(gameObject3.GetComponent<Collider>());
				gameObject3.name = "CircuitLink";
				gameObject3.transform.SetParent(transform, worldPositionStays: false);
				Vector3 vector = (CellPos(Pairs[num4][0]) + CellPos(Pairs[num4][1])) / 2f;
				gameObject3.transform.localPosition = new Vector3(vector.x, vector.y, -0.28f);
				gameObject3.transform.localRotation = Quaternion.Euler(0f, 180f, (Pairs[num4][2] == 1) ? 90f : 0f);
				gameObject3.transform.localScale = new Vector3(0.352f, 0.22f, 1f);
				Material material2 = new Material(shader)
				{
					mainTexture = texture2D,
					color = new Color(bright.r, bright.g, bright.b, 0f),
					name = "IT dung circuit link"
				};
				gameObject3.GetComponent<Renderer>().sharedMaterial = material2;
				gameObject3.SetActive(value: false);
				linkQuads[num4] = gameObject3;
				linkMarks[num4] = material2;
			}
		}
		lamp = new GameObject("CircuitLight").AddComponent<Light>();
		lamp.transform.SetParent(transform, worldPositionStays: false);
		lamp.transform.localPosition = new Vector3(0f, 0.6f, 2.2f);
		lamp.type = LightType.Point;
		lamp.color = lampColour;
		lamp.range = 9f;
		lamp.intensity = 0f;
		lamp.shadows = LightShadows.None;
		board = transform;
	}

	private string HoverText(int piece)
	{
		if (Solved)
		{
			return "";
		}
		int num = State.GetInt(K("s")) - 1;
		int num2 = Array.IndexOf(arrangement, piece);
		if (num < 0)
		{
			return Host.T("Take the block");
		}
		if (num == num2)
		{
			return Host.T("Put the block down");
		}
		if (!RunePuzzle.Adjacent(num, num2))
		{
			return Host.T("Only a neighbour can be swapped");
		}
		return Host.T("Swap with the block you hold");
	}

	private void Press(int piece, Humanoid user)
	{
		if (Solved)
		{
			return;
		}
		Vector3 position = ((blocks[piece] != null) ? blocks[piece].position : transform.position);
		int num = Array.IndexOf(arrangement, piece);
		int num2 = State.GetInt(K("s")) - 1;
		if (num2 < 0)
		{
			State.Set(K("s"), num + 1);
			Fx.Play("sfx_rock_hit", position, Quaternion.identity, 2f);
			return;
		}
		if (num2 == num)
		{
			State.Set(K("s"), 0);
			return;
		}
		if (!RunePuzzle.Adjacent(num2, num))
		{
			user.Message(MessageHud.MessageType.Center, Host.T("Only neighbouring blocks can be swapped."));
			return;
		}
		int[] array = (int[])arrangement.Clone();
		int num3 = array[num2];
		array[num2] = array[num];
		array[num] = num3;
		State.Set(K("b"), RunePuzzle.Join(array));
		State.Set(K("s"), 0);
		Fx.Play("sfx_rock_hit", position, Quaternion.identity, 2f);
		if (InPlace(array) == 9)
		{
			State.Set(K("d"), RoomState.Now());
			if (Spot != null && !string.IsNullOrEmpty(Spot.Open))
			{
				Mover.OpenSpec(Spot.Open, Movers);
			}
		}
	}

	private void Animate()
	{
		float deltaTime = Time.deltaTime;
		float num = 0.85f + 0.15f * Mathf.Sin(Time.time * 3f);
		bool solved = Solved;
		int num2 = (solved ? (-1) : (State.GetInt(K("s")) - 1));
		float num3 = 0f;
		for (int i = 0; i < 9; i++)
		{
			Transform transform = blocks[i];
			if (!(transform == null))
			{
				if (pictureQuads[i] != null)
				{
					pictureQuads[i].localPosition = new Vector3(0f, 0f, Lift);
				}
				int num4 = Array.IndexOf(arrangement, i);
				Vector3 target = CellPos(num4) + ((num4 == num2) ? new Vector3(0f, 0f, 0.22f) : Vector3.zero);
				transform.localPosition = Vector3.MoveTowards(transform.localPosition, target, 5f * deltaTime);
				right[i] = Mathf.MoveTowards(right[i], (num4 == i) ? 1f : 0f, deltaTime / 0.35f);
				num3 += right[i];
				Color a = Color.Lerp(Dim, new Color(bright.r * num, bright.g * num, bright.b * num, 1f), right[i]);
				if (num4 == num2)
				{
					a = Color.Lerp(a, new Color(0.8f, 0.95f, 1f, 1f), 0.85f);
				}
				marks[i].color = Color.Lerp(a, Color.white, flash * 0.75f);
			}
		}
		for (int j = 0; j < Pairs.Length; j++)
		{
			GameObject gameObject = linkQuads[j];
			if (!(gameObject == null))
			{
				bool flag = arrangement[Pairs[j][0]] == Pairs[j][0] && arrangement[Pairs[j][1]] == Pairs[j][1];
				if (Pairs[j][0] == num2 || Pairs[j][1] == num2)
				{
					flag = false;
				}
				linkLevel[j] = Mathf.MoveTowards(linkLevel[j], flag ? 1f : 0f, deltaTime / 0.25f);
				bool flag2 = linkLevel[j] > 0.01f;
				if (gameObject.activeSelf != flag2)
				{
					gameObject.SetActive(flag2);
				}
				if (flag2)
				{
					Color color = Color.Lerp(bright, Color.white, flash * 0.75f);
					linkMarks[j].color = new Color(color.r, color.g, color.b, linkLevel[j] * Mathf.Clamp01(0.8f + 0.2f * num + flash));
				}
			}
		}
		if (solved && !flashed)
		{
			flashed = true;
			if (RoomState.Since(State.GetLong(K("d"), 0L)) < 6.0)
			{
				Flash();
			}
		}
		else if (!solved)
		{
			flashed = false;
		}
		flash = Mathf.MoveTowards(flash, 0f, deltaTime / 1.5f);
		if (lamp != null)
		{
			lamp.intensity = num3 / 9f * 1.4f * num + flash * 7f;
		}
	}

	private void Flash()
	{
		Vector3 position = board.TransformPoint(new Vector3(0f, 0f, 0.6f));
		Fx.Play("fx_lightningweapon_hit", position, Quaternion.identity, 4f, 2f);
		Fx.Play("sfx_weapons_lightning_impact", position, Quaternion.identity, 4f);
		flash = 1f;
	}

	private void OnDestroy()
	{
		Material[] array = marks;
		foreach (Material material in array)
		{
			if (material != null)
			{
				UnityEngine.Object.Destroy(material);
			}
		}
		array = linkMarks;
		foreach (Material material2 in array)
		{
			if (material2 != null)
			{
				UnityEngine.Object.Destroy(material2);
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
