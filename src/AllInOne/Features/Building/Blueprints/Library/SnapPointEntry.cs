using System.Globalization;
using UnityEngine;

namespace PlanBuild.Blueprints;

public class SnapPointEntry
{
	public string line;

	public float posX;

	public float posY;

	public float posZ;

	public SnapPointEntry(string line)
	{
		this.line = line;
		string[] array = line.Split(new char[1] { ';' });
		posX = InvariantFloat(array[0]);
		posY = InvariantFloat(array[1]);
		posZ = InvariantFloat(array[2]);
	}

	public SnapPointEntry(Vector3 pos)
	{
		line = string.Join(";", new string[3]
		{
			InvariantString(pos.x),
			InvariantString(pos.y),
			InvariantString(pos.z)
		});
		posX = pos.x;
		posY = pos.y;
		posZ = pos.z;
	}

	public Vector3 GetPosition()
	{
		return new Vector3(posX, posY, posZ);
	}

	public SnapPointEntry Mirrored()
	{
		return new SnapPointEntry(BlueprintMirror.MirrorPosition(GetPosition()));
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
