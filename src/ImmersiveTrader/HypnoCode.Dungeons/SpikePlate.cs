using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class SpikePlate : MonoBehaviour
{
	internal RoomState State;

	internal string Id = "plate";

	internal float Damage = 30f;

	internal float SizeX = 1.9f;

	internal float SizeZ = 1.9f;

	private Transform[] tiles;

	private Transform[] spikes;

	private float tileTop;

	private long seen;

	private bool started;

	private bool hurt;

	internal float Wait = 1f;

	private const float Up = 0.2f;

	private const float Stay = 2f;

	private const float Down = 0.5f;

	private const float Rearm = 6f;

	private const float CrossSpeed = 5.3f;

	private const float Tile = 1.6f;

	private const float Pitch = 1.7f;

	private const float Pressed = 0.1f;

	private const float ExactHp = 30f;

	internal const float Raised = 0.12f;

	internal static float WaitFor(float length)
	{
		return Mathf.Max(0.1f, (length + 0.05f) / 5.3f - 0.120000005f);
	}

	private void Start()
	{
		List<Transform> list = new List<Transform>();
		List<Transform> list2 = new List<Transform>();
		int num = Mathf.Max(1, Mathf.FloorToInt((SizeX + 1.7f - 1.6f) / 1.7f));
		int num2 = Mathf.Max(1, Mathf.FloorToInt((SizeZ + 1.7f - 1.6f) / 1.7f));
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num2; j++)
			{
				Vector3 vector = new Vector3(((float)i - (float)(num - 1) / 2f) * 1.7f, 0f, ((float)j - (float)(num2 - 1) / 2f) * 1.7f);
				Transform item = MakeTile(transform, vector, out var top);
				if (list.Count == 0)
				{
					tileTop = top;
				}
				list.Add(item);
				float[] array = new float[2] { -0.4f, 0.4f };
				foreach (float x in array)
				{
					float[] array2 = new float[2] { -0.4f, 0.4f };
					foreach (float z in array2)
					{
						GameObject gameObject = Scenery.Decor("dvergrprops_wood_stake", transform, vector + new Vector3(x, 0.12f, z), Quaternion.identity, new Vector3(0.6f, 0.01f, 0.6f));
						if (gameObject != null)
						{
							list2.Add(gameObject.transform);
						}
					}
				}
			}
		}
		tiles = list.ToArray();
		spikes = list2.ToArray();
	}

	internal static Transform MakeTile(Transform plate, Vector3 at, out float top)
	{
		GameObject gameObject = Scenery.Decor("stone_floor_2x2", plate, at, Quaternion.identity, Vector3.one * 0.8f);
		if (gameObject == null)
		{
			gameObject = Scenery.Box("Tile", plate, at, new Vector3(1.6f, 0.5f, 1.6f), "piece", keepCollider: false);
		}
		float num = float.MinValue;
		Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>();
		foreach (Renderer renderer in componentsInChildren)
		{
			num = Mathf.Max(num, renderer.bounds.max.y);
		}
		top = ((num > float.MinValue) ? (num - plate.position.y) : 0.5f);
		return gameObject.transform;
	}

	private bool Over(Vector3 world, float halfX, float halfZ, float height)
	{
		Vector3 vector = transform.InverseTransformPoint(world);
		if (Mathf.Abs(vector.x) < halfX && Mathf.Abs(vector.z) < halfZ && vector.y > -0.4f)
		{
			return vector.y < height;
		}
		return false;
	}

	private void Update()
	{
		if (State == null || !State.Valid || spikes == null || tiles == null)
		{
			return;
		}
		string key = State.K(Id, "t");
		long num = State.GetLong(key, 0L);
		double num2 = RoomState.Since(num);
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && !localPlayer.IsDead() && num2 > 6.0 && Over(localPlayer.transform.position, SizeX / 2f - 0.05f, SizeZ / 2f - 0.05f, 0.7f))
		{
			State.Set(key, RoomState.Now());
			num = State.GetLong(key, 0L);
			num2 = 0.0;
		}
		if (num != seen)
		{
			seen = num;
			hurt = false;
			if (started && num2 < 1.0)
			{
				Fx.Play("sfx_build_hammer_metal", base.transform.position, Quaternion.identity, 3f);
			}
		}
		started = true;
		float num3 = 0f;
		if (num2 >= (double)Wait && num2 < (double)(Wait + 0.2f))
		{
			num3 = (float)((num2 - (double)Wait) / 0.20000000298023224);
		}
		else if (num2 >= (double)(Wait + 0.2f) && num2 < (double)(Wait + 0.2f + 2f))
		{
			num3 = 1f;
		}
		else if (num2 >= (double)(Wait + 0.2f + 2f) && num2 < (double)(Wait + 0.2f + 2f + 0.5f))
		{
			num3 = 1f - (float)((num2 - (double)Wait - 0.20000000298023224 - 2.0) / 0.5);
		}
		float y = 0.12f - tileTop - ((num2 >= 0.0 && num2 < (double)(Wait + 0.2f + 2f)) ? 0.1f : 0f);
		Transform[] array = tiles;
		foreach (Transform transform in array)
		{
			transform.localPosition = new Vector3(transform.localPosition.x, y, transform.localPosition.z);
		}
		array = spikes;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].localScale = new Vector3(0.6f, Mathf.Max(0.01f, 0.5f * num3), 0.6f);
		}
		if (num3 > 0.6f && !hurt && localPlayer != null && !localPlayer.IsDead() && Over(localPlayer.transform.position, SizeX / 2f + 0.1f, SizeZ / 2f + 0.1f, 1.6f))
		{
			hurt = true;
			ExactDamage.Hit(localPlayer, 30f, localPlayer.transform.position + Vector3.up * 0.3f);
		}
	}
}
