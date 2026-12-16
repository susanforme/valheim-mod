using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace HypnoCode.ItemKit;

internal static class Textures
{
	private static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

	private static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

	internal static Texture2D Get(string file, bool linear, string filter)
	{
		if (string.IsNullOrEmpty(file))
		{
			return null;
		}
		string key = file + "|" + linear + "|" + filter;
		if (cache.TryGetValue(key, out var value))
		{
			return value;
		}
		byte[] array = Kit.Raw(file);
		if (array == null)
		{
			Kit.Warn("the texture " + file + " is not in the mod");
			cache[key] = null;
			return null;
		}
		try
		{
			value = (file.EndsWith(".dxt", StringComparison.OrdinalIgnoreCase) ? Dxt(array, file, linear) : Png(array, file, linear, filter));
		}
		catch (Exception ex)
		{
			Kit.Warn("the texture " + file + " failed: " + ex.Message);
			value = null;
		}
		cache[key] = value;
		return value;
	}

	private static Texture2D Png(byte[] raw, string file, bool linear, string filter)
	{
		bool flag = string.Equals(filter, "point", StringComparison.OrdinalIgnoreCase);
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, !flag, linear)
		{
			name = Kit.Name + " " + file,
			wrapMode = TextureWrapMode.Clamp,
			filterMode = ((!flag) ? FilterMode.Trilinear : FilterMode.Point),
			anisoLevel = ((!flag) ? 4 : 0)
		};
		texture2D.LoadImage(raw, markNonReadable: false);
		return texture2D;
	}

	private static Texture2D Dxt(byte[] raw, string file, bool linear)
	{
		using GZipStream gZipStream = new GZipStream(new MemoryStream(raw), CompressionMode.Decompress);
		using BinaryReader binaryReader = new BinaryReader(gZipStream);
		if (Encoding.ASCII.GetString(binaryReader.ReadBytes(8)) != "TDDXT001")
		{
			throw new InvalidDataException("not a DXT texture");
		}
		int num = binaryReader.ReadInt32();
		int width = binaryReader.ReadInt32();
		int height = binaryReader.ReadInt32();
		int num2 = binaryReader.ReadInt32();
		MemoryStream memoryStream = new MemoryStream();
		gZipStream.CopyTo(memoryStream);
		Texture2D texture2D = new Texture2D(width, height, (num == 1) ? TextureFormat.DXT1 : TextureFormat.DXT5, num2 > 1, linear);
		texture2D.name = Kit.Name + " " + file;
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.filterMode = FilterMode.Trilinear;
		texture2D.anisoLevel = 4;
		texture2D.LoadRawTextureData(memoryStream.ToArray());
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return texture2D;
	}

	internal static Sprite Icon(string file)
	{
		if (string.IsNullOrEmpty(file))
		{
			return null;
		}
		if (icons.TryGetValue(file, out var value))
		{
			return value;
		}
		byte[] array = Kit.Raw(file);
		if (array == null)
		{
			Kit.Warn("the icon " + file + " is not in the mod");
			icons[file] = null;
			return null;
		}
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false)
		{
			name = Kit.Name + " " + file
		};
		texture2D.LoadImage(array);
		value = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f);
		icons[file] = value;
		return value;
	}
}
