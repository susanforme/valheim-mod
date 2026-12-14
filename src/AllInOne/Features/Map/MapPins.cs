// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class MapPins
{
	private static bool _done;

	private static FieldInfo _pinsField;

	private static Minimap _importMap;

	private static readonly HashSet<Minimap.PinData> Imported = new HashSet<Minimap.PinData>();

	internal static string FilePath => DataPaths.MapPins;

	internal static bool IsImported(Minimap.PinData pin)
	{
		return Imported.Contains(pin);
	}

	internal static void ProtectImportedPin(Minimap.PinData pin)
	{
		if (pin != null && pin.m_save)
		{
			Imported.Add(pin);
			pin.m_pos = new Vector3(pin.m_pos.x, 0f, pin.m_pos.z);
		}
	}

	internal static void Reset()
	{
		_done = false;
		Imported.Clear();
	}

	internal static void Poll()
	{
		if (_importMap != Minimap.instance)
		{
			_importMap = Minimap.instance;
			Reset();
		}
		if (Minimap.instance == null || Player.m_localPlayer == null)
		{
			_done = false;
		}
		else if (!_done)
		{
			_done = true;
			try
			{
				Import();
			}
			catch (Exception ex)
			{
				AllInOnePlugin.Log.LogWarning("Could not read location list: " + ex.Message);
			}
		}
	}

	private static void Import()
	{
		string filePath = File.Exists(FilePath) ? FilePath : DataPaths.LegacyMapPins;
		if (!File.Exists(filePath))
		{
			return;
		}
		HashSet<string> hashSet = new HashSet<string>();
		if (_pinsField == null)
		{
			_pinsField = AccessTools.Field(typeof(Minimap), "m_pins");
		}
		List<Minimap.PinData> list = ((_pinsField == null) ? null : (_pinsField.GetValue(Minimap.instance) as List<Minimap.PinData>));
		if (list != null)
		{
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i].m_save && !string.IsNullOrEmpty(list[i].m_name))
				{
					hashSet.Add(list[i].m_name);
				}
			}
		}
		int num = 0;
		string[] array = File.ReadAllLines(filePath);
		for (int j = 0; j < array.Length; j++)
		{
			string text = array[j].Trim();
			if (text.Length == 0 || text[0] == '#')
			{
				continue;
			}
			string[] array2 = text.Split(new char[1] { ',' });
			if (array2.Length < 3 || !float.TryParse(array2[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !float.TryParse(array2[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) || float.IsNaN(result) || float.IsInfinity(result) || float.IsNaN(result2) || float.IsInfinity(result2))
			{
				continue;
			}
			int num2 = array2.Length;
			int icon = 3;
			if (array2.Length >= 4 && int.TryParse(array2[array2.Length - 1].Trim(), out var result3))
			{
				icon = result3;
				num2 = array2.Length - 1;
			}
			string text2 = string.Join(",", array2, 2, num2 - 2).Trim();
			if (text2.Length == 0)
			{
				continue;
			}
			Minimap.PinType pinType = IconType(icon);
			if (hashSet.Contains(text2))
			{
				if (list == null)
				{
					continue;
				}
				foreach (Minimap.PinData item in list)
				{
					if (item.m_save && item.m_name == text2 && item.m_type == pinType && new Vector2(item.m_pos.x - result, item.m_pos.z - result2).sqrMagnitude < 1f)
					{
						ProtectImportedPin(item);
					}
				}
			}
			else
			{
				ProtectImportedPin(Minimap.instance.AddPin(new Vector3(result, 0f, result2), pinType, text2, save: true, isChecked: false, 0L));
				hashSet.Add(text2);
				num++;
			}
		}
		if (num > 0)
		{
			AllInOnePlugin.Log.LogInfo("Pinned " + num + " locations from the list.");
			Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft, Loc.T("pins_added", num));
		}
	}

	internal static bool HasPin(string name, Vector3 pos)
	{
		if (Minimap.instance == null)
		{
			return false;
		}
		if (_pinsField == null)
		{
			_pinsField = AccessTools.Field(typeof(Minimap), "m_pins");
		}
		if (_pinsField == null)
		{
			return false;
		}
		if (!(_pinsField.GetValue(Minimap.instance) is List<Minimap.PinData> list))
		{
			return false;
		}
		for (int i = 0; i < list.Count; i++)
		{
			Minimap.PinData pinData = list[i];
			if (pinData != null && !(pinData.m_name != name))
			{
				float num = pinData.m_pos.x - pos.x;
				float num2 = pinData.m_pos.z - pos.z;
				if (num * num + num2 * num2 < 4f)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static Minimap.PinType IconType(int icon)
	{
		return icon switch
		{
			0 => Minimap.PinType.Icon0,
			1 => Minimap.PinType.Icon1,
			2 => Minimap.PinType.Icon2,
			4 => Minimap.PinType.Icon4,
			6 => Minimap.PinType.Icon4,
			_ => Minimap.PinType.Icon3,
		};
	}
}
