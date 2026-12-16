using System;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class Chamber : MonoBehaviour
{
	private const float Half = 4f;

	public bool Falls;

	public float Speed;

	public bool DrainOnLeave;

	internal FloodVolume Flood;

	private void Awake()
	{
		try
		{
			Build();
		}
		catch (Exception ex)
		{
			Host.Log.LogError("IT dung chamber: " + ex);
		}
	}

	private void Build()
	{
		if (ZNetScene.instance == null)
		{
			return;
		}
		for (int i = -3; i <= 3; i += 2)
		{
			for (int j = -3; j <= 3; j += 2)
			{
				Scenery.Piece("stone_floor_2x2", transform, new Vector3(i, -0.5f, j), Quaternion.identity);
			}
		}
		float[] array = new float[3] { -1f, 1f, 3f };
		for (int k = 0; k < array.Length; k++)
		{
			float num = array[k];
			Scenery.Piece("stone_wall_4x2", transform, new Vector3(-2f, num, 4.5f), Quaternion.identity);
			Scenery.Piece("stone_wall_4x2", transform, new Vector3(2f, num, 4.5f), Quaternion.identity);
			float[] array2;
			if (k != 1)
			{
				Scenery.Piece("stone_wall_4x2", transform, new Vector3(-2f, num, -4.5f), Quaternion.identity);
				Scenery.Piece("stone_wall_4x2", transform, new Vector3(2f, num, -4.5f), Quaternion.identity);
			}
			else
			{
				array2 = new float[2] { -3f, 3f };
				foreach (float x in array2)
				{
					Scenery.Piece("stone_wall_2x1", transform, new Vector3(x, num - 0.5f, -4.5f), Quaternion.identity);
					Scenery.Piece("stone_wall_2x1", transform, new Vector3(x, num + 0.5f, -4.5f), Quaternion.identity);
				}
			}
			Quaternion localRotation = Quaternion.Euler(0f, 90f, 0f);
			array2 = new float[2] { -4.5f, 4.5f };
			foreach (float x2 in array2)
			{
				Scenery.Piece("stone_wall_4x2", transform, new Vector3(x2, num, -3f), localRotation);
				Scenery.Piece("stone_wall_4x2", transform, new Vector3(x2, num, 1f), localRotation);
				Scenery.Piece("stone_wall_2x1", transform, new Vector3(x2, num - 0.5f, 4f), localRotation);
				Scenery.Piece("stone_wall_2x1", transform, new Vector3(x2, num + 0.5f, 4f), localRotation);
			}
		}
		GameObject gameObject = new GameObject("Flood");
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		Flood = gameObject.AddComponent<FloodVolume>();
		Flood.Width = 8f;
		Flood.Length = 8f;
		Flood.Height = 4f;
		Flood.Origin = Vector3.zero;
		if (!Falls)
		{
			FloodLever.Make(transform, new Vector3(3.85f, 1.3f, 0f), Quaternion.Euler(0f, -90f, 0f), Flood);
			FloodPlate.Make(transform, new Vector3(0f, 0f, -7.5f), Flood, 1f, 0f);
			return;
		}
		WallFall.Make(transform, 0f, Flood, DrainOnLeave);
		FloodPlate.Make(transform, new Vector3(-2.5f, 0f, -2.5f), Flood, 0.85f, 0f, latch: true, Speed);
		if (!DrainOnLeave)
		{
			FloodLever.Make(transform, new Vector3(3.85f, 1.3f, 0f), Quaternion.Euler(0f, -90f, 0f), Flood);
		}
	}
}
