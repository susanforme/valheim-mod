using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using UnityEngine;

namespace Common;

public class ConfigFileReloader : MonoBehaviour
{
	public sealed class WatchedFile
	{
		internal DateTime AppliedWriteTimeUtc;

		internal long AppliedLength = -1L;

		internal DateTime SeenWriteTimeUtc;

		internal long SeenLength = -1L;

		internal bool ChangePending;

		internal DateTime PendingWriteTimeUtc;

		internal long PendingLength;

		internal float PendingSettledAt;

		internal bool SkipLogged;

		public string Path { get; }

		public Func<bool> Reload { get; }

		public bool ReloadOnConnectedClient { get; }

		internal WatchedFile(string path, Func<bool> reload, bool reloadOnConnectedClient)
		{
			Path = path;
			Reload = reload;
			ReloadOnConnectedClient = reloadOnConnectedClient;
		}
	}

	private const float QuietPeriodSeconds = 0.5f;

	private const float PollIntervalSeconds = 2f;

	private static ConfigFileReloader instance;

	private static volatile bool checkRequested;

	private readonly List<WatchedFile> files = new List<WatchedFile>();

	private float nextCheck;

	public static void Begin(ConfigFile config, string configFilePath)
	{
		Watch(configFilePath, () => ReloadConfigFile(config));
	}

	public static WatchedFile Watch(string path, Func<bool> reload, bool reloadOnConnectedClient = false)
	{
		ConfigFileReloader configFileReloader = EnsureInstance();
		WatchedFile watchedFile = new WatchedFile(path, reload, reloadOnConnectedClient);
		WatchedFile watchedFile2 = watchedFile;
		(DateTime, long) tuple = Stat(path);
		watchedFile.AppliedWriteTimeUtc = tuple.Item1;
		watchedFile2.AppliedLength = tuple.Item2;
		watchedFile.SeenWriteTimeUtc = watchedFile.AppliedWriteTimeUtc;
		watchedFile.SeenLength = watchedFile.AppliedLength;
		int num = configFileReloader.IndexOf(path);
		if (num >= 0)
		{
			configFileReloader.files[num] = watchedFile;
		}
		else
		{
			configFileReloader.files.Add(watchedFile);
		}
		return watchedFile;
	}

	public static void MarkApplied(string path)
	{
		WatchedFile watchedFile = Find(path);
		if (watchedFile != null)
		{
			WatchedFile watchedFile2 = watchedFile;
			(DateTime, long) tuple = Stat(path);
			watchedFile2.AppliedWriteTimeUtc = tuple.Item1;
			watchedFile.AppliedLength = tuple.Item2;
			watchedFile.SeenWriteTimeUtc = watchedFile.AppliedWriteTimeUtc;
			watchedFile.SeenLength = watchedFile.AppliedLength;
			watchedFile.ChangePending = false;
			watchedFile.SkipLogged = false;
		}
	}

	public static void MarkDirty(string path)
	{
		WatchedFile watchedFile = Find(path);
		if (watchedFile != null)
		{
			watchedFile.AppliedWriteTimeUtc = default;
			watchedFile.AppliedLength = -1L;
			watchedFile.ChangePending = false;
			watchedFile.SkipLogged = false;
		}
	}

	public static void CheckSoon()
	{
		checkRequested = true;
	}

	internal static bool OwnsConfigOnDisk()
	{
		if (!(ZNet.instance == null))
		{
			return ZNet.instance.IsServer();
		}
		return true;
	}

	private static ConfigFileReloader EnsureInstance()
	{
		if (instance != null)
		{
			return instance;
		}
		GameObject gameObject = new GameObject("ConfigFileReloader (" + ModContext.PluginGuid + ")");
		UnityEngine.Object.DontDestroyOnLoad(gameObject);
		instance = gameObject.AddComponent<ConfigFileReloader>();
		instance.nextCheck = Time.realtimeSinceStartup + 2f;
		return instance;
	}

	private static WatchedFile Find(string path)
	{
		if (instance == null)
		{
			return null;
		}
		int num = instance.IndexOf(path);
		if (num < 0)
		{
			return null;
		}
		return instance.files[num];
	}

	private int IndexOf(string path)
	{
		for (int i = 0; i < files.Count; i++)
		{
			if (string.Equals(files[i].Path, path, StringComparison.OrdinalIgnoreCase))
			{
				return i;
			}
		}
		return -1;
	}

	private void Update()
	{
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (checkRequested)
		{
			checkRequested = false;
			nextCheck = realtimeSinceStartup;
		}
		if (realtimeSinceStartup < nextCheck)
		{
			return;
		}
		bool flag = OwnsConfigOnDisk();
		bool flag2 = false;
		List<WatchedFile> list = null;
		foreach (WatchedFile file in files)
		{
			(DateTime WriteTimeUtc, long Length) tuple = Stat(file.Path);
			DateTime item = tuple.WriteTimeUtc;
			long item2 = tuple.Length;
			bool flag3 = item != file.SeenWriteTimeUtc || item2 != file.SeenLength;
			file.SeenWriteTimeUtc = item;
			file.SeenLength = item2;
			if (item2 < 0)
			{
				file.ChangePending = false;
			}
			else if (item == file.AppliedWriteTimeUtc && item2 == file.AppliedLength)
			{
				file.ChangePending = false;
			}
			else if (!flag && !file.ReloadOnConnectedClient)
			{
				file.ChangePending = false;
				if (flag3 && !file.SkipLogged)
				{
					ModLogger.LogInfo("Config file " + file.Path + " changed on disk, but this client is connected to a server whose copy is in effect; the edit is applied after disconnecting.");
					file.SkipLogged = true;
				}
			}
			else if (file.ChangePending && item == file.PendingWriteTimeUtc && item2 == file.PendingLength)
			{
				if (realtimeSinceStartup >= file.PendingSettledAt)
				{
					(list ?? (list = new List<WatchedFile>())).Add(file);
				}
				else
				{
					flag2 = true;
				}
			}
			else
			{
				file.ChangePending = true;
				file.PendingWriteTimeUtc = item;
				file.PendingLength = item2;
				file.PendingSettledAt = realtimeSinceStartup + 0.5f;
				flag2 = true;
			}
		}
		if (flag2)
		{
			nextCheck = realtimeSinceStartup + 0.5f;
			return;
		}
		nextCheck = realtimeSinceStartup + 2f;
		if (list == null)
		{
			return;
		}
		foreach (WatchedFile item3 in list)
		{
			Reload(item3);
		}
	}

	private static void Reload(WatchedFile file)
	{
		var (dateTime, num) = Stat(file.Path);
		ModLogger.LogInfo((file.AppliedLength < 0) ? ("Reading config file " + file.Path + " from disk.") : ("Config file " + file.Path + " changed on disk, reloading it."));
		try
		{
			file.Reload();
		}
		catch (Exception ex)
		{
			ModLogger.LogWarning("There was an issue loading " + Path.GetFileName(file.Path) + ".\n" + ex.Message);
		}
		(DateTime WriteTimeUtc, long Length) tuple2 = Stat(file.Path);
		DateTime item = tuple2.WriteTimeUtc;
		long item2 = tuple2.Length;
		file.ChangePending = false;
		file.SkipLogged = false;
		file.SeenWriteTimeUtc = item;
		file.SeenLength = item2;
		if (item == dateTime && item2 == num)
		{
			file.AppliedWriteTimeUtc = item;
			file.AppliedLength = item2;
		}
	}

	private static bool ReloadConfigFile(ConfigFile config)
	{
		bool saveOnConfigSet = config.SaveOnConfigSet;
		try
		{
			config.SaveOnConfigSet = false;
			config.Reload();
			return true;
		}
		finally
		{
			config.SaveOnConfigSet = saveOnConfigSet;
		}
	}

	private static (DateTime WriteTimeUtc, long Length) Stat(string path)
	{
		try
		{
			FileInfo fileInfo = new FileInfo(path);
			return fileInfo.Exists ? (WriteTimeUtc: fileInfo.LastWriteTimeUtc, Length: fileInfo.Length) : (WriteTimeUtc: default, Length: -1L);
		}
		catch (Exception)
		{
			return (WriteTimeUtc: default, Length: -1L);
		}
	}
}
