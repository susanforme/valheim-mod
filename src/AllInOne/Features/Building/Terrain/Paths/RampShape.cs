using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal readonly struct RampShape : ITerrainPath
{
	public readonly Vector3 Start;

	public readonly Vector3 End;

	public readonly float HalfWidth;

	public readonly float Shoulder;

	public readonly Vector2 Forward;

	public readonly Vector2 Left;

	public float Length { get; }

	public float Width => HalfWidth * 2f;

	public float Rise => End.y - Start.y;

	public float SlopeDegrees
	{
		get
		{
			if (!(Length > 0.0001f))
			{
				return 0f;
			}
			return Mathf.Atan2(Mathf.Abs(Rise), Length) * 57.29578f;
		}
	}

	public Vector3 Centre => ToWorld(Length * 0.5f, 0f);

	public float Radius => Mathf.Sqrt(Length * Length + Width * Width) * 0.5f + Shoulder;

	public float EstimatedArea
	{
		get
		{
			GetBounds(out var minX, out var maxX, out var minZ, out var maxZ);
			return (maxX - minX + 1f) * (maxZ - minZ + 1f);
		}
	}

	public RampShape(Vector3 start, Vector3 end, float halfWidth, float shoulder)
	{
		Start = start;
		End = end;
		HalfWidth = Mathf.Max(0f, halfWidth);
		Shoulder = Mathf.Max(0f, shoulder);
		Vector2 vector = new Vector2(end.x - start.x, end.z - start.z);
		Length = vector.magnitude;
		Forward = ((Length > 0.0001f) ? (vector / Length) : Vector2.up);
		Left = new Vector2(0f - Forward.y, Forward.x);
	}

	public float HeightAt(float along)
	{
		if (!(Length > 0.0001f))
		{
			return Start.y;
		}
		return Mathf.Lerp(Start.y, End.y, Mathf.Clamp01(along / Length));
	}

	public void ToLocal(float worldX, float worldZ, out float along, out float across)
	{
		float num = worldX - Start.x;
		float num2 = worldZ - Start.z;
		along = num * Forward.x + num2 * Forward.y;
		across = num * Left.x + num2 * Left.y;
	}

	public Vector3 ToWorld(float along, float across, float heightOffset = 0f)
	{
		return new Vector3(Start.x + Forward.x * along + Left.x * across, HeightAt(along) + heightOffset, Start.z + Forward.y * along + Left.y * across);
	}

	public bool Sample(float worldX, float worldZ, out float weight, out float surface)
	{
		ToLocal(worldX, worldZ, out var along, out var across);
		weight = TerrainPath.Falloff(DistanceOutside(along, across), Shoulder);
		surface = HeightAt(along);
		return weight > 0f;
	}

	public float PaintWeight(float worldX, float worldZ)
	{
		ToLocal(worldX, worldZ, out var along, out var across);
		return TerrainPath.Falloff(DistanceOutside(along, across), 1f);
	}

	public IEnumerable<Vector3> AccessPoints()
	{
		float reach = HalfWidth + Shoulder;
		for (float along = 0f; along < Length; along += 4f)
		{
			yield return ToWorld(along, 0f);
		}
		yield return End;
		for (int i = 0; i < 4; i++)
		{
			float along2 = (((i & 1) == 0) ? (0f - Shoulder) : (Length + Shoulder));
			float across = (((i & 2) == 0) ? (0f - reach) : reach);
			yield return ToWorld(along2, across);
		}
	}

	private float DistanceOutside(float along, float across)
	{
		float num = ((along < 0f) ? (0f - along) : ((along > Length) ? (along - Length) : 0f));
		float num2 = Mathf.Max(Mathf.Abs(across) - HalfWidth, 0f);
		return Mathf.Sqrt(num * num + num2 * num2);
	}

	public void GetBounds(out float minX, out float maxX, out float minZ, out float maxZ)
	{
		float num = HalfWidth + Shoulder;
		minX = (minZ = float.MaxValue);
		maxX = (maxZ = float.MinValue);
		for (int i = 0; i < 4; i++)
		{
			float along = (((i & 1) == 0) ? (0f - Shoulder) : (Length + Shoulder));
			float across = (((i & 2) == 0) ? (0f - num) : num);
			Vector3 vector = ToWorld(along, across);
			minX = Mathf.Min(minX, vector.x);
			maxX = Mathf.Max(maxX, vector.x);
			minZ = Mathf.Min(minZ, vector.z);
			maxZ = Mathf.Max(maxZ, vector.z);
		}
	}
}
