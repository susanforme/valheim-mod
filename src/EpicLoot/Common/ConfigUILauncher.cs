using System;
using System.Reflection;
using UnityEngine;

namespace Common;

internal static class ConfigUILauncher
{
	private static Component cachedBroker;

	private static MethodInfo cachedRegister;

	private static MethodInfo cachedUnregister;

	private static bool loggedOwner;

	internal static bool IsAvailable => Resolve() != null;

	internal static void Init()
	{
		Resolve();
	}

	internal static bool Register(string displayName, Action openPanel)
	{
		if (string.IsNullOrEmpty(displayName) || openPanel == null)
		{
			return false;
		}
		Component component = Resolve();
		if (component == null)
		{
			return false;
		}
		if (cachedRegister == null)
		{
			ModLogger.LogError("The QuickConfig launcher on this machine has no compatible Register method; '" + displayName + "' will not appear in it.");
			return false;
		}
		try
		{
			cachedRegister.Invoke(component, new object[2] { displayName, openPanel });
			return true;
		}
		catch (Exception ex)
		{
			ModLogger.LogError("Could not register '" + displayName + "' with the QuickConfig launcher: " + ex.Message);
			return false;
		}
	}

	internal static void Unregister(string displayName)
	{
		if (string.IsNullOrEmpty(displayName))
		{
			return;
		}
		Component component = Resolve();
		if (component == null || cachedUnregister == null)
		{
			return;
		}
		try
		{
			cachedUnregister.Invoke(component, new object[1] { displayName });
		}
		catch (Exception ex)
		{
			ModLogger.LogWarning("Could not unregister '" + displayName + "' from the QuickConfig launcher: " + ex.Message);
		}
	}

	private static Component Resolve()
	{
		if (cachedBroker != null)
		{
			return cachedBroker;
		}
		cachedRegister = null;
		cachedUnregister = null;
		GameObject gameObject = null;
		try
		{
			gameObject = GameObject.Find("ModQuickConfigLauncher");
		}
		catch (Exception)
		{
		}
		if (gameObject == null)
		{
			try
			{
				gameObject = new GameObject("ModQuickConfigLauncher");
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
				gameObject.AddComponent<QuickConfigBroker>();
			}
			catch (Exception ex2)
			{
				ModLogger.LogError("Could not create the QuickConfig launcher: " + ex2.Message);
				return null;
			}
		}
		Component component = null;
		Component[] components = gameObject.GetComponents<Component>();
		foreach (Component component2 in components)
		{
			if (component2 != null && component2.GetType().Name == "QuickConfigBroker")
			{
				component = component2;
				break;
			}
		}
		if (component == null)
		{
			return null;
		}
		Type type = component.GetType();
		cachedRegister = type.GetMethod("Register", BindingFlags.Instance | BindingFlags.Public, null, new Type[2]
		{
			typeof(string),
			typeof(Action)
		}, null);
		cachedUnregister = type.GetMethod("Unregister", BindingFlags.Instance | BindingFlags.Public, null, new Type[1] { typeof(string) }, null);
		if (!loggedOwner)
		{
			loggedOwner = true;
			int num = 1;
			try
			{
				PropertyInfo property = type.GetProperty("BrokerVersion", BindingFlags.Instance | BindingFlags.Public);
				if (property != null)
				{
					num = (int)property.GetValue(component, null);
				}
			}
			catch (Exception)
			{
			}
			ModLogger.LogInfo($"QuickConfig launcher v{num} owned by " + $"{type.Assembly.GetName().Name}; this mod carries v{2}.");
			if (num < 2)
			{
				ModLogger.LogInfo("That copy is older than this one. Registration still works; the launcher UI is whatever the owning mod shipped.");
			}
		}
		cachedBroker = component;
		return cachedBroker;
	}
}
