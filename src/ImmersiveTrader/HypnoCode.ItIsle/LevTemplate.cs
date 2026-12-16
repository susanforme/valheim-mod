using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using HypnoCode.Dungeons;
using HypnoCode.Sea;
using ImmersiveTrader;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal sealed class LevTemplate
{
	private int Half = 112;

	private const short None = short.MinValue;

	internal int Seed;

	private int shapeVersion;

	internal readonly List<StampPiece> Pieces = new List<StampPiece>();

	internal byte[] Packed;

	private short[] heights;

	private byte[] paint;

	internal float Sunk = 9.4f;

	private int Side => Half * 2 + 1;

	internal bool Old(LevLayout layout)
	{
		return shapeVersion < layout.ShapeVersion;
	}

	internal static LevTemplate Read(LevLayout layout)
	{
		Assembly assembly = typeof(LevTemplate).Assembly;
		string text = "ImmersiveTrader.Dens." + layout.File;
		try
		{
			using Stream stream = ImmersiveTrader.Packed.Open(assembly, text);
			if (stream == null)
			{
				return null;
			}
			MemoryStream memoryStream = new MemoryStream();
			stream.CopyTo(memoryStream);
			return Unpack(Utils.Compress(memoryStream.ToArray()), layout);
		}
		catch (Exception ex)
		{
			Host.Log.LogError("lev castle: the written island " + text + " could not be read: " + ex.Message);
			return null;
		}
	}

	internal static LevTemplate Unpack(byte[] packed, LevLayout layout)
	{
		string text = Encoding.UTF8.GetString(Utils.Decompress(packed));
		if (layout == LevLayout.Mistvale)
		{
			string text2 = LevMistvaleGallery.Clean(text);
			if ((object)text2 != text)
			{
				packed = Utils.Compress(Encoding.UTF8.GetBytes(text2));
			}
			text = text2;
		}
		LevTemplate levTemplate = new LevTemplate
		{
			Packed = packed
		};
		string[] array = text.Split('\n');
		for (int i = 0; i < array.Length; i++)
		{
			string text3 = array[i].Trim();
			if (text3.Length == 0 || text3[0] == '#')
			{
				continue;
			}
			string[] array2 = text3.Split(';');
			if (array2[0] == "seed")
			{
				levTemplate.Seed = int.Parse(array2[1], CultureInfo.InvariantCulture);
			}
			else if (array2[0] == "sunk")
			{
				levTemplate.Sunk = N(array2[1]);
			}
			else if (array2[0] == "shape")
			{
				levTemplate.shapeVersion = int.Parse(array2[1], CultureInfo.InvariantCulture);
			}
			else if (array2[0] == "P" && array2.Length >= 13)
			{
				levTemplate.Pieces.Add(new StampPiece
				{
					Prefab = Host.Id(array2[1]),
					Position = new Vector3(N(array2[2]), N(array2[3]), N(array2[4])),
					Rotation = new Quaternion(N(array2[5]), N(array2[6]), N(array2[7]), N(array2[8])),
					Health = N(array2[9]),
					Scale = new Vector3(N(array2[10]), N(array2[11]), N(array2[12]))
				});
			}
			else if (array2[0] == "H")
			{
				byte[] array3 = Convert.FromBase64String(array2[1]);
				int num = Mathf.RoundToInt(Mathf.Sqrt(array3.Length / 2));
				if (num > 1 && num * num * 2 == array3.Length)
				{
					levTemplate.Half = (num - 1) / 2;
					levTemplate.heights = new short[num * num];
					Buffer.BlockCopy(array3, 0, levTemplate.heights, 0, array3.Length);
				}
			}
			else if (array2[0] == "M")
			{
				byte[] array4 = Convert.FromBase64String(array2[1]);
				levTemplate.paint = ((array4.Length == levTemplate.Side * levTemplate.Side * 4) ? array4 : null);
			}
		}
		return levTemplate;
	}

	private static float N(string s)
	{
		return float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
	}

	private static string T(float v)
	{
		return v.ToString("0.####", CultureInfo.InvariantCulture);
	}

	internal bool Height(float x, float z, out float height)
	{
		height = 0f;
		if (heights == null)
		{
			return false;
		}
		float num = x + (float)Half;
		float num2 = z + (float)Half;
		if (num < 0f || num2 < 0f || num >= (float)(Side - 1) || num2 >= (float)(Side - 1))
		{
			return false;
		}
		int num3 = (int)num;
		int num4 = (int)num2;
		float t = num - (float)num3;
		float t2 = num2 - (float)num4;
		short num5 = heights[num4 * Side + num3];
		short num6 = heights[num4 * Side + num3 + 1];
		short num7 = heights[(num4 + 1) * Side + num3];
		short num8 = heights[(num4 + 1) * Side + num3 + 1];
		if (num5 == short.MinValue || num6 == short.MinValue || num7 == short.MinValue || num8 == short.MinValue)
		{
			return false;
		}
		height = Mathf.Lerp(Mathf.Lerp(num5, num6, t), Mathf.Lerp(num7, num8, t), t2) * 0.01f;
		return true;
	}

	internal bool Paint(float x, float z, out Color color)
	{
		color = default;
		if (paint == null || heights == null)
		{
			return false;
		}
		int num = Mathf.RoundToInt(x + (float)Half);
		int num2 = Mathf.RoundToInt(z + (float)Half);
		if (num < 0 || num2 < 0 || num >= Side || num2 >= Side || heights[num2 * Side + num] == short.MinValue)
		{
			return false;
		}
		int num3 = (num2 * Side + num) * 4;
		color = new Color32(paint[num3], paint[num3 + 1], paint[num3 + 2], paint[num3 + 3]);
		return true;
	}
}
