using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace HypnoCode;

internal static class Admin
{
	private static readonly FieldInfo AdminListField = AccessTools.Field(typeof(ZNet), "m_adminList");

	private static string Bare(string value)
	{
		return value.Substring(value.LastIndexOf('_') + 1).Trim();
	}

	private static bool Listed(IEnumerable<string> admins, string id)
	{
		if (admins == null || string.IsNullOrEmpty(id))
		{
			return false;
		}
		string text = Bare(id);
		if (text.Length == 0)
		{
			return false;
		}
		foreach (string admin in admins)
		{
			if (admin != null && (string.Equals(admin.Trim(), id, StringComparison.OrdinalIgnoreCase) || string.Equals(Bare(admin), text, StringComparison.OrdinalIgnoreCase)))
			{
				return true;
			}
		}
		return false;
	}

	internal static bool IsPeer(long uid)
	{
		ZNet instance = ZNet.instance;
		if (instance == null)
		{
			return false;
		}
		if (uid == ZNet.GetUID())
		{
			return true;
		}
		ZNetPeer peer = instance.GetPeer(uid);
		if (peer == null || peer.m_socket == null)
		{
			return false;
		}
		string hostName = peer.m_socket.GetHostName();
		if (string.IsNullOrEmpty(hostName))
		{
			return false;
		}
		if (instance.IsAdmin(hostName))
		{
			return true;
		}
		SyncedList syncedList = ((AdminListField != null) ? (AdminListField.GetValue(instance) as SyncedList) : null);
		return Listed((syncedList != null) ? syncedList.GetList() : instance.GetAdminList(), hostName);
	}

	internal static bool IsLocal(bool serverSays = false)
	{
		ZNet instance = ZNet.instance;
		if (instance == null)
		{
			return false;
		}
		if (instance.LocalPlayerIsAdminOrHost() | serverSays)
		{
			return true;
		}
		string id;
		try
		{
			id = UserInfo.GetLocalUser().UserId.ToString();
		}
		catch
		{
			return false;
		}
		return Listed(instance.GetAdminList(), id);
	}
}
