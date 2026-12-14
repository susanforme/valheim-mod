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
	internal static bool Logging(StorageSettings.DebugSeverity severity) =>
		StorageSettings.DebugConfig.ShowDebugLogs?.Value is StorageSettings.DebugLevel.Log or StorageSettings.DebugLevel.Warning &&
		severity <= (StorageSettings.DebugConfig.DebugSeverity?.Value ?? StorageSettings.DebugSeverity.Normal);

	internal static void Log(object s, StorageSettings.DebugSeverity debugSeverity = StorageSettings.DebugSeverity.Normal)
	{
		if (Logging(debugSeverity)) LogO(s, StorageSettings.DebugConfig.ShowDebugLogs.Value);
	}

	internal static void LogO(object s, StorageSettings.DebugLevel OverrideLevel = StorageSettings.DebugLevel.Warning)
	{
		string message = "AllInOne / Quick Stack: " + ((s != null) ? s.ToString() : "null");
		switch (OverrideLevel)
		{
		case StorageSettings.DebugLevel.Log:
			UnityEngine.Debug.Log(message);
			break;
		case StorageSettings.DebugLevel.Warning:
			UnityEngine.Debug.LogWarning(message);
			break;
		}
	}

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
