using System;
using System.Reflection;
using Jotunn.Managers;
using UnityEngine;

namespace Common;

internal static class ConfigUIStartupPopups
{
	internal const int OrderWelcome = 100;

	internal const int OrderNotice = 200;

	private static Component cachedQueue;

	private static MethodInfo cachedEnqueue;

	private static MethodInfo cachedCancel;

	private static bool loggedOwner;

	internal static bool Enqueue(string key, int order, Func<bool> tryOpen, Func<bool> isOpen)
	{
		if (string.IsNullOrEmpty(key) || tryOpen == null || isOpen == null)
		{
			return false;
		}
		if (GUIManager.IsHeadless())
		{
			return false;
		}
		Component component = Resolve();
		if (component == null)
		{
			return false;
		}
		if (cachedEnqueue == null)
		{
			ModLogger.LogError("The startup popup queue on this machine has no compatible Enqueue method; '" + key + "' will not be shown.");
			return false;
		}
		try
		{
			return (bool)cachedEnqueue.Invoke(component, new object[4] { key, order, tryOpen, isOpen });
		}
		catch (Exception ex)
		{
			ModLogger.LogError("Could not queue the startup popup '" + key + "': " + ex.Message);
			return false;
		}
	}

	internal static void Cancel(string key)
	{
		if (string.IsNullOrEmpty(key) || GUIManager.IsHeadless())
		{
			return;
		}
		Component component = Resolve();
		if (component == null || cachedCancel == null)
		{
			return;
		}
		try
		{
			cachedCancel.Invoke(component, new object[1] { key });
		}
		catch (Exception ex)
		{
			ModLogger.LogWarning("Could not cancel the startup popup '" + key + "': " + ex.Message);
		}
	}

	private static Component Resolve()
	{
		if (cachedQueue != null)
		{
			return cachedQueue;
		}
		cachedEnqueue = null;
		cachedCancel = null;
		GameObject gameObject = null;
		try
		{
			gameObject = GameObject.Find("ModStartupPopupQueue");
		}
		catch (Exception)
		{
		}
		if (gameObject == null)
		{
			try
			{
				gameObject = new GameObject("ModStartupPopupQueue");
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
				gameObject.AddComponent<StartupPopupQueue>();
			}
			catch (Exception ex2)
			{
				ModLogger.LogError("Could not create the startup popup queue: " + ex2.Message);
				return null;
			}
		}
		Component component = null;
		Component[] components = gameObject.GetComponents<Component>();
		foreach (Component component2 in components)
		{
			if (component2 != null && component2.GetType().Name == "StartupPopupQueue")
			{
				component = component2;
				break;
			}
		}
		if (component == null)
		{
			try
			{
				component = gameObject.AddComponent<StartupPopupQueue>();
			}
			catch (Exception ex3)
			{
				ModLogger.LogError("Could not create the startup popup queue: " + ex3.Message);
				return null;
			}
		}
		Type type = component.GetType();
		cachedEnqueue = type.GetMethod("Enqueue", BindingFlags.Instance | BindingFlags.Public, null, new Type[4]
		{
			typeof(string),
			typeof(int),
			typeof(Func<bool>),
			typeof(Func<bool>)
		}, null);
		cachedCancel = type.GetMethod("Cancel", BindingFlags.Instance | BindingFlags.Public, null, new Type[1] { typeof(string) }, null);
		if (!loggedOwner)
		{
			loggedOwner = true;
			int num = 0;
			try
			{
				PropertyInfo property = type.GetProperty("QueueVersion", BindingFlags.Instance | BindingFlags.Public);
				if (property != null)
				{
					num = (int)property.GetValue(component, null);
				}
			}
			catch (Exception)
			{
			}
			ModLogger.LogInfo($"Startup popup queue v{num} owned by " + $"{type.Assembly.GetName().Name}; this mod carries v{1}.");
		}
		cachedQueue = component;
		return cachedQueue;
	}
}
