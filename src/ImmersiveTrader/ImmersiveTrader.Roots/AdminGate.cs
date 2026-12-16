using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Roots;

internal static class AdminGate
{
	private static CustomRPC rpc;

	private static bool? answer;

	private static float answered = -1000f;

	private static float asked = -1000f;

	private static ZNet owner;

	private static readonly FieldInfo AdminListField = AccessTools.Field(typeof(ZNet), "m_adminList");

	private static readonly MethodInfo ListContainsId = AccessTools.Method(typeof(ZNet), "ListContainsId");

	internal static void Init()
	{
		rpc = NetworkManager.Instance.AddRPC("IT_RootsAdminCheck", OnServer, OnClient);
	}

	private static string Digits(string text)
	{
		text = (text ?? "").Trim();
		int length = text.Length;
		int num = length;
		while (num > 0 && char.IsDigit(text[num - 1]))
		{
			num--;
		}
		return text.Substring(num, length - num);
	}

	private static IEnumerable<string> Files()
	{
		yield return Path.Combine(Paths.ConfigPath, "admin.txt");
	}

	private static HashSet<string> Ids()
	{
		HashSet<string> hashSet = new HashSet<string>();
		foreach (string item in Files())
		{
			try
			{
				if (!File.Exists(item))
				{
					continue;
				}
				string[] array = File.ReadAllLines(item);
				for (int i = 0; i < array.Length; i++)
				{
					string text = array[i].Trim();
					if (text.Length != 0 && !text.StartsWith("#"))
					{
						string text2 = Digits(text);
						if (text2.Length > 0)
						{
							hashSet.Add(text2);
						}
					}
				}
			}
			catch (Exception ex)
			{
				RootsModule.Log("admin.txt could not be read: " + ex.Message);
			}
		}
		return hashSet;
	}

	private static bool InAdminList(string host)
	{
		try
		{
			object obj = AdminListField?.GetValue(ZNet.instance);
			return obj != null && ListContainsId != null && (bool)ListContainsId.Invoke(ZNet.instance, new object[2] { obj, host });
		}
		catch (Exception ex)
		{
			RootsModule.Log("adminlist.txt check failed: " + ex.Message);
			return false;
		}
	}

	private static IEnumerator OnServer(long sender, ZPackage pkg)
	{
		ZNetPeer zNetPeer = ZNet.instance?.GetPeer(sender);
		string text = ((zNetPeer != null && zNetPeer.m_socket != null) ? zNetPeer.m_socket.GetHostName() : null);
		bool data = text != null && (InAdminList(text) || Ids().Contains(Digits(text)));
		ZPackage zPackage = new ZPackage();
		zPackage.Write(data);
		rpc.SendPackage(sender, zPackage);
		yield break;
	}

	private static IEnumerator OnClient(long sender, ZPackage pkg)
	{
		answer = pkg.ReadBool();
		answered = Time.time;
		yield break;
	}

	internal static bool Allowed(Terminal terminal)
	{
		if (ZNet.instance == null)
		{
			terminal.AddString("Enter a world first.");
			return false;
		}
		if (owner != ZNet.instance)
		{
			owner = ZNet.instance;
			answer = null;
		}
		if (ZNet.instance.IsServer())
		{
			return true;
		}
		if (answer == true && Time.time - answered < 60f)
		{
			return true;
		}
		if (Time.time - asked > 3f && ZNet.instance.GetServerPeer() != null)
		{
			asked = Time.time;
			rpc.SendPackage(ZNet.instance.GetServerPeer().m_uid, new ZPackage());
		}
		terminal.AddString((answer == false && Time.time - answered < 60f) ? "Only admins listed in the server's adminlist.txt may use these commands." : "Checking the admin list... try again in a second.");
		return false;
	}
}
