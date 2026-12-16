using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace HypnoCode.Dummy;

internal static class TrainingItems
{
	private static string raw;

	private static List<KeyValuePair<string, float>> list = new List<KeyValuePair<string, float>>();

	internal static List<KeyValuePair<string, float>> All
	{
		get
		{
			string text = DummySettings.ItemMinutes.Value ?? "";
			if (text != raw)
			{
				raw = text;
				list = new List<KeyValuePair<string, float>>();
				string[] array = text.Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries);
				for (int i = 0; i < array.Length; i++)
				{
					string[] array2 = array[i].Split('=');
					if (array2.Length == 2 && float.TryParse(array2[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && result > 0f)
					{
						list.Add(new KeyValuePair<string, float>(array2[0].Trim(), result));
					}
				}
				list.Sort((KeyValuePair<string, float> a, KeyValuePair<string, float> b) => a.Value.CompareTo(b.Value));
			}
			return list;
		}
	}

	internal static float Capacity => DummySettings.SegmentMinutes.Value * 3f;

	internal static ItemDrop Item(string prefab)
	{
		GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
		if (!(gameObject != null))
		{
			return null;
		}
		return gameObject.GetComponent<ItemDrop>();
	}
}
