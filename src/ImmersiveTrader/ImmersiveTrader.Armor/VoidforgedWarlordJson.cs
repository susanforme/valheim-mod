using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ImmersiveTrader.Armor;

internal static class VoidforgedWarlordJson
{
	public static void Apply(object target, JObject fields, string context)
	{
		foreach (JProperty item in fields.Properties())
		{
			FieldInfo field = target.GetType().GetField(item.Name, BindingFlags.Instance | BindingFlags.Public);
			if (field == null)
			{
				VoidforgedWarlord.Warn(context + ": the game has no field '" + item.Name + "' on " + target.GetType().Name);
				continue;
			}
			try
			{
				field.SetValue(target, Convert(field.FieldType, item.Value));
			}
			catch (Exception ex)
			{
				VoidforgedWarlord.Warn(context + "." + item.Name + ": " + ex.Message);
			}
		}
	}

	private static object Convert(Type t, JToken v)
	{
		if (t.IsEnum)
		{
			if (v.Type != JTokenType.String)
			{
				return Enum.ToObject(t, (int)v);
			}
			return Enum.Parse(t, (string?)v, ignoreCase: true);
		}
		if (t == typeof(bool))
		{
			return (bool)v;
		}
		if (t == typeof(int))
		{
			return (int)v;
		}
		if (t == typeof(float))
		{
			return (float)v;
		}
		if (t == typeof(double))
		{
			return (double)v;
		}
		if (t == typeof(string))
		{
			return (string?)v;
		}
		if (t == typeof(Vector3))
		{
			JArray jArray = (JArray)v;
			return new Vector3((float)jArray[0], (float)jArray[1], (float)jArray[2]);
		}
		if (t == typeof(Color))
		{
			JArray jArray2 = (JArray)v;
			return new Color((float)jArray2[0], (float)jArray2[1], (float)jArray2[2], (jArray2.Count > 3) ? ((float)jArray2[3]) : 1f);
		}
		if (t.IsArray)
		{
			Type elementType = t.GetElementType();
			JArray jArray3 = (JArray)v;
			Array array = Array.CreateInstance(elementType, jArray3.Count);
			for (int i = 0; i < jArray3.Count; i++)
			{
				array.SetValue(Convert(elementType, jArray3[i]), i);
			}
			return array;
		}
		if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>))
		{
			IList list = (IList)Activator.CreateInstance(t);
			{
				foreach (JToken item in (JArray)v)
				{
					list.Add(Convert(t.GetGenericArguments()[0], item));
				}
				return list;
			}
		}
		if (v is JObject fields)
		{
			object obj = Activator.CreateInstance(t);
			Apply(obj, fields, t.Name);
			return obj;
		}
		throw new NotSupportedException("cannot set a " + t.Name + " from json");
	}
}
