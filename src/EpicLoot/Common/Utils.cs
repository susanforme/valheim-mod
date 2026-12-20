using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace Common;

public static class Utils
{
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
		foreach (FieldInfo item in from f in obj.GetType().GetFields()
			where f.IsPublic
			select f)
		{
			object value = item.GetValue(obj);
			string text2 = ((value == null) ? "null" : value.ToString());
			text = text + "\n" + indent + item.Name + ": " + text2;
		}
		return text;
	}

	public static string RemoveBetween(string s, string from, string to)
	{
		int num = 0;
		while (num >= 0)
		{
			num = s.IndexOf(from, StringComparison.InvariantCulture);
			if (num < 0)
			{
				break;
			}
			int num2 = s.IndexOf(to, num, StringComparison.InvariantCulture);
			if (num2 < 0)
			{
				break;
			}
			s = s.Remove(num, num2 - num + to.Length);
		}
		return s;
	}

	public static void CopyFields(object originalObject, object cloneObject, Type typeToReflect, BindingFlags bindingFlags = BindingFlags.Instance | BindingFlags.Public)
	{
		FieldInfo[] fields = typeToReflect.GetFields(bindingFlags);
		foreach (FieldInfo obj in fields)
		{
			object value = obj.GetValue(originalObject);
			obj.SetValue(cloneObject, value);
		}
	}

	public static bool IsServer()
	{
		if (!(ZNet.instance != null) || (!ZNet.instance.IsServer() && !ZNet.instance.IsDedicated()))
		{
			return SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;
		}
		return true;
	}
}
