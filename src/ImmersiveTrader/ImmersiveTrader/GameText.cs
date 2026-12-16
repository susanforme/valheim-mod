using System;
using System.Reflection;

namespace ImmersiveTrader;

internal static class GameText
{
	private static bool _resolved;

	private static PropertyInfo? _instance;

	private static FieldInfo? _instanceField;

	private static MethodInfo? _localize;

	internal static string Localize(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text ?? string.Empty;
		}
		try
		{
			Resolve();
			if (_localize == null)
			{
				return text;
			}
			object obj = ((_instance != null) ? _instance.GetValue(null) : _instanceField?.GetValue(null));
			return (obj != null) ? ((_localize.Invoke(obj, new object[1] { text }) as string) ?? text) : text;
		}
		catch
		{
			return text;
		}
	}

	private static void Resolve()
	{
		if (_resolved)
		{
			return;
		}
		_resolved = true;
		Type type = null;
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		for (int i = 0; i < assemblies.Length; i++)
		{
			type = assemblies[i].GetType("Localization", throwOnError: false);
			if (type != null)
			{
				break;
			}
		}
		if (!(type == null))
		{
			_instance = type.GetProperty("instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_instanceField = ((_instance == null) ? (type.GetField("instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) ?? type.GetField("m_instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)) : null);
			_localize = type.GetMethod("Localize", BindingFlags.Instance | BindingFlags.Public, null, new Type[1] { typeof(string) }, null);
		}
	}
}
