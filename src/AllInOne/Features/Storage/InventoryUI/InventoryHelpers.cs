// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using AllInOne;

namespace AllInOne.Storage;

public static class Helper
{
	internal static void Log(object data) => AllInOnePlugin.Log.LogDebug("AllInOne / Quick Stack: " + data);
	internal static void LogO(object data) => AllInOnePlugin.Log.LogWarning("AllInOne / Quick Stack: " + data);

	internal static int CompareSlotOrder(Vector2i a, Vector2i b)
	{
		int num = -a.y.CompareTo(b.y);
		if (StorageSettings.GeneralConfig.UseTopDownLogicForEverything.Value)
		{
			num *= -1;
		}
		return (num != 0) ? num : a.x.CompareTo(b.x);
	}

	public static Sprite LoadSprite(string path, Rect size, Vector2? pivot = null, int units = 100)
	{
		if (!pivot.HasValue)
		{
			pivot = new Vector2(0.5f, 0.5f);
		}
		Assembly executingAssembly = Assembly.GetExecutingAssembly();
		using Stream manifestResourceStream = executingAssembly.GetManifestResourceStream(path);
		Texture2D texture2D = new Texture2D((int)size.width, (int)size.height, TextureFormat.RGBA32, mipChain: false, linear: true);
		using MemoryStream memoryStream = new MemoryStream();
		manifestResourceStream.CopyTo(memoryStream);
		if (!UiImages.LoadImage(texture2D, memoryStream.ToArray()))
			throw new InvalidDataException($"Cannot decode AllInOne stack image {path}");
		texture2D.Apply();
		return Sprite.Create(texture2D, size, pivot.Value, units);
	}
}
