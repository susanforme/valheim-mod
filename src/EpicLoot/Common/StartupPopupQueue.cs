using System;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace Common;

internal class StartupPopupQueue : MonoBehaviour
{
	private sealed class Entry
	{
		internal string Key;

		internal int Order;

		internal long Sequence;

		internal Func<bool> TryOpen;

		internal Func<bool> IsOpen;
	}

	internal const string QueueObjectName = "ModStartupPopupQueue";

	internal const string QueueTypeName = "StartupPopupQueue";

	internal const string PanelGuardTypeName = "ConfigUIInputGuard";

	internal const int ContractVersion = 1;

	private const float FirstPopupDelay = 1f;

	private const float BetweenPopupsDelay = 0.5f;

	private readonly List<Entry> pending = new List<Entry>();

	private readonly List<MonoBehaviour> componentBuffer = new List<MonoBehaviour>();

	private Entry current;

	private long nextSequence;

	private float readySince = -1f;

	private bool shownThisVisit;

	private FejdStartup visit;

	public int QueueVersion => 1;

	public bool Enqueue(string key, int order, Func<bool> tryOpen, Func<bool> isOpen)
	{
		if (string.IsNullOrEmpty(key) || tryOpen == null || isOpen == null)
		{
			return false;
		}
		if (current != null && string.Equals(current.Key, key, StringComparison.Ordinal))
		{
			return false;
		}
		Entry entry = FindPending(key);
		if (entry != null)
		{
			entry.Order = order;
			entry.TryOpen = tryOpen;
			entry.IsOpen = isOpen;
			return true;
		}
		pending.Add(new Entry
		{
			Key = key,
			Order = order,
			Sequence = nextSequence++,
			TryOpen = tryOpen,
			IsOpen = isOpen
		});
		return true;
	}

	public void Cancel(string key)
	{
		Entry entry = FindPending(key);
		if (entry != null)
		{
			pending.Remove(entry);
		}
	}

	public bool IsQueued(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return false;
		}
		if (current != null && string.Equals(current.Key, key, StringComparison.Ordinal))
		{
			return true;
		}
		return FindPending(key) != null;
	}

	public void Update()
	{
		if (current == null && pending.Count == 0)
		{
			return;
		}
		FejdStartup instance = FejdStartup.instance;
		if (instance == null)
		{
			current = null;
			readySince = -1f;
			return;
		}
		if (instance != visit)
		{
			visit = instance;
			shownThisVisit = false;
			readySince = -1f;
		}
		if (current != null)
		{
			if (StillOpen(current))
			{
				return;
			}
			current = null;
			readySince = -1f;
		}
		if (pending.Count == 0)
		{
			return;
		}
		if (!MainMenuReady(instance))
		{
			readySince = -1f;
			return;
		}
		float unscaledTime = Time.unscaledTime;
		if (readySince < 0f)
		{
			readySince = unscaledTime;
		}
		else
		{
			if (unscaledTime - readySince < (shownThisVisit ? 0.5f : 1f))
			{
				return;
			}
			while (pending.Count > 0)
			{
				Entry entry = TakeFirst();
				if (TryOpen(entry))
				{
					current = entry;
					shownThisVisit = true;
					readySince = -1f;
					break;
				}
			}
		}
	}

	private bool MainMenuReady(FejdStartup startup)
	{
		if (!CinematicsManager.IsStartedPlaying() && startup.m_mainMenu != null && startup.m_mainMenu.activeInHierarchy && startup.m_menuList != null && startup.m_menuList.activeInHierarchy && (startup.m_connectionFailedPanel == null || !startup.m_connectionFailedPanel.activeInHierarchy) && !UnifiedPopup.IsVisible() && GUIManager.CustomGUIFront != null)
		{
			return !KitPanelOpen();
		}
		return false;
	}

	private bool KitPanelOpen()
	{
		Transform transform = GUIManager.CustomGUIFront.transform;
		for (int i = 0; i < transform.childCount; i++)
		{
			Transform child = transform.GetChild(i);
			if (!child.gameObject.activeSelf)
			{
				continue;
			}
			child.GetComponents(componentBuffer);
			foreach (MonoBehaviour item in componentBuffer)
			{
				if (item != null && item.GetType().Name == "ConfigUIInputGuard")
				{
					return true;
				}
			}
		}
		return false;
	}

	private Entry FindPending(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return null;
		}
		foreach (Entry item in pending)
		{
			if (string.Equals(item.Key, key, StringComparison.Ordinal))
			{
				return item;
			}
		}
		return null;
	}

	private Entry TakeFirst()
	{
		Entry entry = pending[0];
		foreach (Entry item in pending)
		{
			if (item.Order < entry.Order || (item.Order == entry.Order && item.Sequence < entry.Sequence))
			{
				entry = item;
			}
		}
		pending.Remove(entry);
		return entry;
	}

	private static bool TryOpen(Entry entry)
	{
		bool flag = false;
		try
		{
			flag = entry.TryOpen();
		}
		catch (Exception arg)
		{
			ModLogger.LogError($"The startup popup '{entry.Key}' failed to open: {arg}");
		}
		if (flag)
		{
			return true;
		}
		return StillOpen(entry);
	}

	private static bool StillOpen(Entry entry)
	{
		try
		{
			return entry.IsOpen();
		}
		catch (Exception ex)
		{
			ModLogger.LogWarning("Could not tell whether the startup popup '" + entry.Key + "' is still open, treating it as closed: " + ex.Message);
			return false;
		}
	}
}
