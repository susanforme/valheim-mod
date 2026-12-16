using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class Gates
{
	[HarmonyPatch(typeof(Door), "Interact")]
	internal static class InteractPatch
	{
		private static bool Prefix(Door __instance, Humanoid character, ref bool __result)
		{
			try
			{
				if (!Flagged(__instance, out var zdo))
				{
					return true;
				}
				if (zdo.GetBool("itd_locked"))
				{
					character.Message(MessageHud.MessageType.Center, Host.T("It will not move. A lever somewhere opens it."));
					__result = true;
					return false;
				}
				string prefab = zdo.GetString("itd_key");
				ItemDrop.ItemData itemData = Use.Carried(character, prefab);
				if (itemData == null)
				{
					character.Message(MessageHud.MessageType.Center, Host.T("It is locked. You need a key."));
					__result = true;
					return false;
				}
				character.GetInventory().RemoveOneItem(itemData);
				character.Message(MessageHud.MessageType.Center, Host.T("The key turns."));
				zdo.SetOwner(ZDOMan.GetSessionID());
				zdo.Set("itd_key", "");
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("IT dung gate: " + ex.Message);
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Door), "GetHoverText")]
	internal static class HoverPatch
	{
		private static void Postfix(Door __instance, ref string __result)
		{
			try
			{
				if (Flagged(__instance, out var zdo))
				{
					__result = Localization.instance.Localize(__instance.m_name) + "\n[<color=yellow><b>" + Localization.instance.Localize("$KEY_Use") + "</b></color>] " + (zdo.GetBool("itd_locked") ? Host.T("Locked (a lever opens it)") : Host.T("Locked (needs a key)"));
				}
			}
			catch (Exception)
			{
			}
		}
	}

	private const string GateName = "iron_grate";

	internal static void AllowBuilding(ZNetScene scene)
	{
	}

	private static string SidecarPath(string template)
	{
		return Path.Combine(Blueprints.Folder, template + ".gates");
	}

	private static List<KeyValuePair<Vector3, Quaternion>> LoadLines(IEnumerable<string> lines)
	{
		List<KeyValuePair<Vector3, Quaternion>> list = new List<KeyValuePair<Vector3, Quaternion>>();
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		foreach (string line in lines)
		{
			string[] array = line.Trim().Split(';');
			if (array.Length >= 7)
			{
				float[] array2 = new float[7];
				bool flag = true;
				for (int i = 0; i < 7; i++)
				{
					flag &= float.TryParse(array[i], NumberStyles.Float, invariantCulture, out array2[i]);
				}
				if (flag)
				{
					list.Add(new KeyValuePair<Vector3, Quaternion>(new Vector3(array2[0], array2[1], array2[2]), new Quaternion(array2[3], array2[4], array2[5], array2[6])));
				}
			}
		}
		return list;
	}

	internal static List<KeyValuePair<Vector3, Quaternion>> LoadSidecar(string template)
	{
		try
		{
			string[] array = Host.Sidecar(template);
			if (array != null)
			{
				return LoadLines(array);
			}
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("IT dung gates file of " + template + ": " + ex.Message);
		}
		return new List<KeyValuePair<Vector3, Quaternion>>();
	}

	private static IDictionary AllObjects()
	{
		if (ZDOMan.instance == null)
		{
			return null;
		}
		FieldInfo fieldInfo = AccessTools.Field(typeof(ZDOMan), "m_objectsByID");
		if (!(fieldInfo != null))
		{
			return null;
		}
		return fieldInfo.GetValue(ZDOMan.instance) as IDictionary;
	}

	internal static string SaveAll()
	{
		IDictionary dictionary = AllObjects();
		if (dictionary == null)
		{
			return "";
		}
		int stableHashCode = "iron_grate".GetStableHashCode();
		int stableHashCode2 = "itdung_room".GetStableHashCode();
		List<ZDO> list = new List<ZDO>();
		List<ZDO> list2 = new List<ZDO>();
		foreach (DictionaryEntry item in dictionary)
		{
			if (item.Value is ZDO zDO)
			{
				int prefab = zDO.GetPrefab();
				if (prefab == stableHashCode2)
				{
					list2.Add(zDO);
				}
				else if (prefab == stableHashCode && zDO.GetPosition().y > 3000f && zDO.GetLong(ZDOVars.s_creator, 0L) != 0L)
				{
					list.Add(zDO);
				}
			}
		}
		if (list.Count == 0)
		{
			return "";
		}
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		Dictionary<string, List<string>> dictionary2 = new Dictionary<string, List<string>>();
		List<ZDO> list3 = new List<ZDO>();
		int num = 0;
		foreach (ZDO item2 in list)
		{
			ZDO zDO2 = null;
			float num2 = 400f;
			foreach (ZDO item3 in list2)
			{
				float num3 = Vector3.Distance(item3.GetPosition(), item2.GetPosition());
				if (num3 < num2 && item3.GetString("tdr_name").Length > 0)
				{
					num2 = num3;
					zDO2 = item3;
				}
			}
			if (zDO2 == null)
			{
				num++;
				continue;
			}
			string text = zDO2.GetString("tdr_name");
			if (!dictionary2.TryGetValue(text, out var value))
			{
				value = new List<string>();
				string path = SidecarPath(text);
				if (File.Exists(path))
				{
					value.AddRange(File.ReadAllLines(path));
				}
				dictionary2[text] = value;
			}
			Quaternion quaternion = Quaternion.Inverse(zDO2.GetRotation());
			Vector3 b = quaternion * (item2.GetPosition() - zDO2.GetPosition());
			Quaternion quaternion2 = quaternion * item2.GetRotation();
			bool flag = false;
			foreach (KeyValuePair<Vector3, Quaternion> item4 in LoadLines(value))
			{
				if (Vector3.Distance(item4.Key, b) < 0.3f)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				value.Add(string.Join(";", b.x.ToString("0.###", invariantCulture), b.y.ToString("0.###", invariantCulture), b.z.ToString("0.###", invariantCulture), quaternion2.x.ToString("0.#####", invariantCulture), quaternion2.y.ToString("0.#####", invariantCulture), quaternion2.z.ToString("0.#####", invariantCulture), quaternion2.w.ToString("0.#####", invariantCulture)));
			}
			list3.Add(item2);
		}
		string text2 = "";
		foreach (KeyValuePair<string, List<string>> item5 in dictionary2)
		{
			File.WriteAllLines(SidecarPath(item5.Key), item5.Value.ToArray());
			text2 = text2 + ((text2.Length > 0) ? ", " : "") + SidecarPath(item5.Key) + " (" + item5.Value.Count + " in all)";
		}
		foreach (ZDO item6 in list3)
		{
			item6.SetOwner(ZDOMan.GetSessionID());
			ZDOMan.instance.DestroyZDO(item6);
		}
		string text3 = list3.Count + " gate(s) kept in " + text2 + ((num > 0) ? ("; " + num + " stand more than 400 m from any room and were left") : "") + ". They come back with the room (testdung reset, or a new testdung room).";
		Host.Log.LogInfo("IT dung: " + text3);
		return text3;
	}

	internal static void Open(RoomState state, string id)
	{
		if (state.Valid && SwampLeverGates.Pull(state.View.GetZDO(), id))
		{
			return;
		}
		string[] array = state.GetString(state.K(id, "gate")).Split(':');
		if (array.Length != 2 || !long.TryParse(array[0], out var result) || !uint.TryParse(array[1], out var result2) || ZDOMan.instance == null)
		{
			Host.Log.LogWarning("IT dung gate " + id + " is not there.");
			return;
		}
		ZDO zDO = ZDOMan.instance.GetZDO(new ZDOID(result, result2));
		if (zDO == null)
		{
			Host.Log.LogWarning("IT dung gate " + id + " has no object.");
			return;
		}
		zDO.SetOwner(ZDOMan.GetSessionID());
		zDO.Set("itd_locked", value: false);
		zDO.Set(ZDOVars.s_state, 1);
		Host.Log.LogInfo("IT dung gate " + id + ": opened by its lever.");
	}

	internal static int RemoveStale()
	{
		IDictionary dictionary = AllObjects();
		if (dictionary == null)
		{
			return 0;
		}
		int stableHashCode = "dungeon_sunkencrypt_irongate".GetStableHashCode();
		int stableHashCode2 = "iron_grate".GetStableHashCode();
		List<ZDO> list = new List<ZDO>();
		foreach (DictionaryEntry item in dictionary)
		{
			if (item.Value is ZDO zDO && (zDO.GetPrefab() == stableHashCode || zDO.GetPrefab() == stableHashCode2) && zDO.GetPosition().y > 3000f && zDO.GetLong(ZDOVars.s_creator, 0L) == 0L)
			{
				list.Add(zDO);
			}
		}
		foreach (ZDO item2 in list)
		{
			item2.SetOwner(ZDOMan.GetSessionID());
			ZDOMan.instance.DestroyZDO(item2);
		}
		if (list.Count > 0)
		{
			Host.Log.LogInfo("IT dung: " + list.Count + " old iron gate(s) of rooms that are gone were removed.");
		}
		return list.Count;
	}

	private static bool Flagged(Door door, out ZDO zdo)
	{
		zdo = null;
		ZNetView zNetView = ((door != null) ? door.GetComponent<ZNetView>() : null);
		if (zNetView == null || !zNetView.IsValid())
		{
			return false;
		}
		zdo = zNetView.GetZDO();
		if (!zdo.GetBool("itd_locked"))
		{
			return zdo.GetString("itd_key").Length > 0;
		}
		return true;
	}
}
