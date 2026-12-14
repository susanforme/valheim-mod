using System.Globalization;
using UnityEngine;

namespace PlanBuild.Blueprints;

public class TerrainModEntry
{
	public string line;

	public string shape;

	public float posX;

	public float posY;

	public float posZ;

	public float radius;

	public int rotation;

	public float smooth;

	public string paint;

	public TerrainModEntry(string line)
	{
		this.line = line;
		string[] array = line.Split(new char[1] { ';' });
		shape = array[0];
		posX = InvariantFloat(array[1]);
		posY = InvariantFloat(array[2]);
		posZ = InvariantFloat(array[3]);
		radius = InvariantFloat(array[4]);
		rotation = PieceEntry.InvariantInt(array[5]);
		smooth = InvariantFloat(array[6]);
		paint = array[7];
	}

	public TerrainModEntry(string shape, Vector3 pos, float radius, int rotation, float smooth, string paint)
	{
		line = string.Join(";", new string[8]
		{
			shape.ToLowerInvariant(),
			InvariantString(pos.x),
			InvariantString(pos.y),
			InvariantString(pos.z),
			InvariantString(radius),
			rotation.ToString(NumberFormatInfo.InvariantInfo),
			InvariantString(smooth),
			paint
		});
		posX = pos.x;
		posY = pos.y;
		posZ = pos.z;
		this.shape = shape;
		this.radius = radius;
		this.rotation = rotation;
		this.smooth = smooth;
		this.paint = paint;
	}

	public Vector3 GetPosition()
	{
		return new Vector3(posX, posY, posZ);
	}

	public Quaternion GetRotation()
	{
		return Quaternion.Euler(0f, rotation, 0f);
	}

	public TerrainModEntry Mirrored()
	{
		return new TerrainModEntry(shape, BlueprintMirror.MirrorPosition(GetPosition()), radius, BlueprintMirror.MirrorYaw(rotation), smooth, paint);
	}

	internal static string InvariantString(float f)
	{
		return f.ToString(NumberFormatInfo.InvariantInfo);
	}

	internal static float InvariantFloat(string s)
	{
		if (s.StartsWith("-,"))
		{
			s = s.Replace("-,", "-0,");
		}
		else if (s.StartsWith(","))
		{
			s = "0" + s;
		}
		return float.Parse(s, NumberStyles.Float, NumberFormatInfo.InvariantInfo);
	}
}
