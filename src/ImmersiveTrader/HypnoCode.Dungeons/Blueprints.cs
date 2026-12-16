using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class Blueprints
{
	private static Dictionary<string, RoomTemplateFile> templates;

	internal static int Revision;

	internal static string Folder => Host.TemplatesWhere;

	internal static void Reload()
	{
		templates = new Dictionary<string, RoomTemplateFile>(StringComparer.OrdinalIgnoreCase);
		Revision++;
		foreach (KeyValuePair<string, string[]> item in Host.Templates())
		{
			try
			{
				RoomTemplateFile roomTemplateFile = Parse(item.Key, item.Value);
				templates[roomTemplateFile.Name] = roomTemplateFile;
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("IT dung template " + item.Key + ": " + ex.Message);
			}
		}
		Host.Log.LogInfo("IT dung: " + templates.Count + " room template(s) in " + Folder + ".");
	}

	internal static RoomTemplateFile Find(string name)
	{
		if (templates == null)
		{
			Reload();
		}
		if (!templates.TryGetValue(name, out var value))
		{
			return null;
		}
		return value;
	}

	internal static IEnumerable<RoomTemplateFile> All()
	{
		if (templates == null)
		{
			Reload();
		}
		return templates.Values;
	}

	private static float Number(string text)
	{
		return float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
	}

	private static RoomTemplateFile Parse(string name, string[] lines)
	{
		RoomTemplateFile roomTemplateFile = new RoomTemplateFile
		{
			Name = name,
			Path = name
		};
		bool flag = false;
		for (int i = 0; i < lines.Length; i++)
		{
			string text = lines[i].Trim();
			if (text.Length == 0)
			{
				continue;
			}
			if (text.StartsWith("#", StringComparison.Ordinal))
			{
				flag = text.StartsWith("#Pieces", StringComparison.OrdinalIgnoreCase);
			}
			else
			{
				if (!flag)
				{
					continue;
				}
				string[] array = text.Split(';');
				if (array.Length >= 9)
				{
					TemplateObject templateObject = new TemplateObject
					{
						Prefab = array[0],
						Position = new Vector3(Number(array[2]), Number(array[3]), Number(array[4])),
						Rotation = new Quaternion(Number(array[5]), Number(array[6]), Number(array[7]), Number(array[8])),
						Info = ((array.Length > 9) ? array[9] : "")
					};
					if (array.Length >= 13 && float.TryParse(array[10], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && float.TryParse(array[11], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) && float.TryParse(array[12], NumberStyles.Float, CultureInfo.InvariantCulture, out var result3))
					{
						templateObject.Scale = new Vector3(result, result2, result3);
					}
					roomTemplateFile.Objects.Add(templateObject);
				}
			}
		}
		return roomTemplateFile;
	}
}
