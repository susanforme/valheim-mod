using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader;

internal static class TraderLocationDirectory
{
	private static Dictionary<string, Vector3> _fromServer = new Dictionary<string, Vector3>(StringComparer.OrdinalIgnoreCase);

	internal static bool HasServerList => _fromServer.Count > 0;

	internal static void SetFromServer(Dictionary<string, Vector3> camps)
	{
		_fromServer = camps;
	}

	internal static Dictionary<string, Vector3> FromWorld()
	{
		Dictionary<string, Vector3> dictionary = new Dictionary<string, Vector3>(StringComparer.OrdinalIgnoreCase);
		if (ZoneSystem.instance == null)
		{
			return dictionary;
		}
		foreach (ZoneSystem.LocationInstance value in ZoneSystem.instance.m_locationInstances.Values)
		{
			string text = value.m_location?.m_prefabName ?? string.Empty;
			int num = text.IndexOf("ImmersiveTrader_Location_", StringComparison.OrdinalIgnoreCase);
			if (num >= 0)
			{
				string text2 = text.Substring(num + "ImmersiveTrader_Location_".Length);
				int num2 = text2.IndexOf('(');
				if (num2 >= 0)
				{
					text2 = text2.Substring(0, num2);
				}
				dictionary[text2.Trim()] = value.m_position;
			}
		}
		return dictionary;
	}

	internal static bool TryGet(string traderId, out Vector3 position)
	{
		if (FromWorld().TryGetValue(traderId, out position))
		{
			return true;
		}
		return _fromServer.TryGetValue(traderId, out position);
	}

	internal static Dictionary<string, Vector3> Known()
	{
		Dictionary<string, Vector3> dictionary = FromWorld();
		foreach (KeyValuePair<string, Vector3> item in _fromServer)
		{
			if (!dictionary.ContainsKey(item.Key))
			{
				dictionary[item.Key] = item.Value;
			}
		}
		return dictionary;
	}
}
