using System.Globalization;
using System.Text;
using SimpleJson;
using UnityEngine;

namespace PlanBuild.Blueprints;

public class PieceEntry
{
	public string line;

	public string name;

	public string category;

	public float posX;

	public float posY;

	public float posZ;

	public float rotX;

	public float rotY;

	public float rotZ;

	public float rotW;

	public string additionalInfo;

	public float scaleX;

	public float scaleY;

	public float scaleZ;

	public static PieceEntry FromBlueprint(string line)
	{
		if (line.IndexOf(',') > -1)
		{
			line = line.Replace(',', '.');
		}
		string[] array = line.Split(new char[1] { ';' });
		string text = array[0];
		string text2 = array[1];
		float x = InvariantFloat(array[2]);
		float y = InvariantFloat(array[3]);
		float z = InvariantFloat(array[4]);
		float x2 = InvariantFloat(array[5]);
		float y2 = InvariantFloat(array[6]);
		float z2 = InvariantFloat(array[7]);
		float w = InvariantFloat(array[8]);
		Vector3 pos = new Vector3(x, y, z);
		Quaternion normalized = new Quaternion(x2, y2, z2, w).normalized;
		string text3 = array[9];
		if (string.IsNullOrEmpty(text3) || text3.Equals("\"\""))
		{
			text3 = null;
		}
		else
		{
			try
			{
				text3 = global::SimpleJson.SimpleJson.DeserializeObject<string>(text3);
			}
			catch
			{
				text3 = array[9];
			}
		}
		Vector3 scale = Vector3.one;
		if (array.Length > 10)
		{
			float x3 = InvariantFloat(array[10]);
			float y3 = InvariantFloat(array[11]);
			float z3 = InvariantFloat(array[12]);
			scale = new Vector3(x3, y3, z3);
		}
		return new PieceEntry(text, text2, pos, normalized, text3, scale);
	}

	public static PieceEntry FromVBuild(string line)
	{
		if (line.IndexOf(',') > -1)
		{
			line = line.Replace(',', '.');
		}
		string[] array = line.Split(new char[1] { ' ' });
		string text = array[0];
		float x = InvariantFloat(array[1]);
		float y = InvariantFloat(array[2]);
		float z = InvariantFloat(array[3]);
		float w = InvariantFloat(array[4]);
		float x2 = InvariantFloat(array[5]);
		float y2 = InvariantFloat(array[6]);
		float z2 = InvariantFloat(array[7]);
		string text2 = "Building";
		Quaternion normalized = new Quaternion(x, y, z, w).normalized;
		Vector3 pos = new Vector3(x2, y2, z2);
		string empty = string.Empty;
		return new PieceEntry(text, text2, pos, normalized, empty, Vector3.one);
	}

	public PieceEntry(string name, string category, Vector3 pos, Quaternion rot, string additionalInfo, Vector3 scale)
	{
		this.name = name.Split(new char[1] { '(' })[0];
		this.category = category;
		posX = pos.x;
		posY = pos.y;
		posZ = pos.z;
		rotX = rot.x;
		rotY = rot.y;
		rotZ = rot.z;
		rotW = rot.w;
		this.additionalInfo = additionalInfo;
		if (!string.IsNullOrEmpty(this.additionalInfo))
		{
			this.additionalInfo = string.Concat(this.additionalInfo.Split(new char[1] { ';' }));
		}
		scaleX = scale.x;
		scaleY = scale.y;
		scaleZ = scale.z;
		line = string.Join(";", new string[13]
		{
			this.name,
			this.category,
			InvariantString(posX),
			InvariantString(posY),
			InvariantString(posZ),
			InvariantString(rotX),
			InvariantString(rotY),
			InvariantString(rotZ),
			InvariantString(rotW),
			global::SimpleJson.SimpleJson.SerializeObject(additionalInfo),
			InvariantString(scaleX),
			InvariantString(scaleY),
			InvariantString(scaleZ)
		});
	}

	public Vector3 GetPosition()
	{
		return new Vector3(posX, posY, posZ);
	}

	public Quaternion GetRotation()
	{
		return new Quaternion(rotX, rotY, rotZ, rotW);
	}

	public Vector3 GetScale()
	{
		return new Vector3(scaleX, scaleY, scaleZ);
	}

	public PieceEntry Mirrored(int correction)
	{
		return new PieceEntry(name, category, BlueprintMirror.MirrorPosition(GetPosition()), BlueprintMirror.MirrorRotation(GetRotation(), correction), additionalInfo ?? string.Empty, BlueprintMirror.MirrorScale(GetScale(), correction));
	}

	internal static float InvariantFloat(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return 0f;
		}
		return float.Parse(s, NumberStyles.Any, NumberFormatInfo.InvariantInfo);
	}

	internal static string InvariantString(float f)
	{
		return f.ToString(NumberFormatInfo.InvariantInfo);
	}

	internal static int InvariantInt(string s)
	{
		StringBuilder stringBuilder = new StringBuilder(s?.Length ?? 0);
		string text = s ?? string.Empty;
		foreach (char c in text)
		{
			if (c != '\u200e' && c != '\u200f' && c != '\u061c')
			{
				stringBuilder.Append((c == '−') ? '-' : c);
			}
		}
		return int.Parse(stringBuilder.ToString().Trim(), NumberStyles.Integer, NumberFormatInfo.InvariantInfo);
	}
}
