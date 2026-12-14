using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using UnityEngine;
using UnityEngine.Rendering;

namespace Common;

public static class Utils
{
	private static MethodInfo _loadImageMethod;

	public static void PrintObject(object o)
	{
		if (o == null)
		{
			Debug.Log("null");
		}
		else
		{
			Debug.Log(o?.ToString() + ":\n" + GetObjectString(o, "  "));
		}
	}

	public static string GetObjectString(object obj, string indent)
	{
		string text = "";
		Type type = obj.GetType();
		IEnumerable<FieldInfo> enumerable = from f in type.GetFields()
			where f.IsPublic
			select f;
		foreach (FieldInfo item in enumerable)
		{
			object value = item.GetValue(obj);
			string text2 = ((value == null) ? "null" : value.ToString());
			text = text + "\n" + indent + item.Name + ": " + text2;
		}
		return text;
	}

	private static bool LoadImageCompat(Texture2D tex, byte[] data)
	{
		try
		{
			if (_loadImageMethod == null)
			{
				Type type = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule");
				if (type == null)
				{
					Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
					foreach (Assembly assembly in assemblies)
					{
						if (assembly.GetName().Name == "UnityEngine.ImageConversionModule")
						{
							type = assembly.GetType("UnityEngine.ImageConversion");
							if (type != null)
							{
								break;
							}
						}
					}
				}
				if (type == null)
				{
					return false;
				}
				_loadImageMethod = type.GetMethod("LoadImage", new Type[2]
				{
					typeof(Texture2D),
					typeof(byte[])
				});
			}
			if (_loadImageMethod == null)
			{
				return false;
			}
			return (bool)_loadImageMethod.Invoke(null, new object[2] { tex, data });
		}
		catch
		{
			return false;
		}
	}

	public static Sprite LoadSpriteFromFile(string spritePath)
	{
		spritePath = Path.Combine(Paths.PluginPath, spritePath);
		if (File.Exists(spritePath))
		{
			byte[] data = File.ReadAllBytes(spritePath);
			Texture2D texture2D = new Texture2D(20, 20);
			if (LoadImageCompat(texture2D, data))
			{
				return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), default(Vector2), 100f);
			}
		}
		return null;
	}

	public static Sprite LoadSpriteFromFile(string modFolder, string iconName)
	{
		string spritePath = Path.Combine(modFolder, iconName);
		return LoadSpriteFromFile(spritePath);
	}

	public static bool IsServer()
	{
		return ZNet.instance.IsServer() || ZNet.instance.IsDedicated() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;
	}
}
