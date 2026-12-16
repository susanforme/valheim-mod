using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader.Armor;

internal static class ArmorSelfCheck
{
	internal static int Pieces;

	internal static int PiecesGood;

	internal static int WeaponCount;

	internal static int WeaponsGood;

	internal static readonly List<string> Wrong = new List<string>();

	internal static bool Failed;

	internal static void Forget()
	{
		Pieces = (PiecesGood = (WeaponCount = (WeaponsGood = 0)));
		Wrong.Clear();
		Failed = false;
	}

	private static string Problem(ObjectDB db, string name, ItemDrop.ItemData.ItemType? slot)
	{
		GameObject itemPrefab = db.GetItemPrefab(name);
		if (itemPrefab == null)
		{
			return "not in the object database";
		}
		ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
		if (component == null || component.m_itemData == null || component.m_itemData.m_shared == null)
		{
			return "no item data";
		}
		ItemDrop.ItemData.SharedData shared = component.m_itemData.m_shared;
		if (shared.m_icons == null || shared.m_icons.Length == 0 || shared.m_icons[0] == null)
		{
			return "no icon";
		}
		if (slot.HasValue && shared.m_itemType != slot.Value)
		{
			return "slot " + shared.m_itemType.ToString() + " instead of " + slot.Value;
		}
		if (ZNetScene.instance != null && ZNetScene.instance.GetPrefab(name) == null)
		{
			return "not in the scene's prefab list";
		}
		if (slot.HasValue)
		{
			SkinnedMeshRenderer[] componentsInChildren = itemPrefab.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
			if (componentsInChildren.Length == 0)
			{
				Transform transform = ((slot.Value == ItemDrop.ItemData.ItemType.Helmet) ? itemPrefab.transform.Find("attach") : null);
				if (!(transform != null) || !transform.GetComponentsInChildren<MeshFilter>(includeInactive: true).Any((MeshFilter f) => f.sharedMesh != null))
				{
					return "no worn model";
				}
				return null;
			}
			SkinnedMeshRenderer[] array = componentsInChildren;
			foreach (SkinnedMeshRenderer skinnedMeshRenderer in array)
			{
				if (skinnedMeshRenderer.sharedMesh == null)
				{
					return "a worn mesh is missing";
				}
				int num2 = skinnedMeshRenderer.sharedMesh.bindposes.Length;
				if (num2 != 53 && num2 != 55)
				{
					return "a worn mesh has " + num2 + " bones (the player has 53)";
				}
			}
		}
		return null;
	}

	private static ItemDrop.ItemData.ItemType Slot(string name, int index)
	{
		return index switch
		{
			1 => ItemDrop.ItemData.ItemType.Chest,
			0 => ItemDrop.ItemData.ItemType.Helmet,
			_ => ItemDrop.ItemData.ItemType.Legs,
		};
	}

	internal static void Run()
	{
		ObjectDB instance = ObjectDB.instance;
		if (instance == null || instance.GetItemPrefab("HelmetBronze") == null)
		{
			return;
		}
		List<string> list = new List<string>();
		List<string> list2 = ArmorRecipes.AllPieces().ToList();
		for (int i = 0; i < list2.Count; i++)
		{
			string text = Problem(instance, list2[i], Slot(list2[i], i % 3));
			if (text != null)
			{
				list.Add(list2[i] + ": " + text);
			}
		}
		Pieces = list2.Count;
		PiecesGood = list2.Count - list.Count;
		Wrong.AddRange(list.Select((string b) => "Armour sets: " + b));
		if (list.Count == 0)
		{
			Plugin.Log.LogDebug($"Armour sets: {list2.Count}/{list2.Count} Good");
		}
		else
		{
			Plugin.Log.LogWarning(string.Format("Armour sets: {0}/{1}: {2}", list2.Count - list.Count, list2.Count, string.Join("; ", list)));
		}
		string[] array = new string[2] { "IT_RimeclawPaws", "IT_BjornStormchain" };
		List<string> list3 = new List<string>();
		string[] array2 = array;
		foreach (string text2 in array2)
		{
			string text3 = Problem(instance, text2, null);
			if (text3 != null)
			{
				list3.Add(text2 + ": " + text3);
			}
		}
		WeaponCount = array.Length;
		WeaponsGood = array.Length - list3.Count;
		Wrong.AddRange(list3.Select((string b) => "Weapons: " + b));
		if (list3.Count == 0)
		{
			Plugin.Log.LogDebug($"Weapons: {array.Length}/{array.Length} Good");
		}
		else
		{
			Plugin.Log.LogWarning(string.Format("Weapons: {0}/{1}: {2}", array.Length - list3.Count, array.Length, string.Join("; ", list3)));
		}
	}

	internal static IEnumerator After(float seconds)
	{
		yield return new WaitForSecondsRealtime(seconds);
		try
		{
			Run();
		}
		catch (Exception ex)
		{
			Failed = true;
			Plugin.Log.LogWarning("Armour sets: the check itself failed: " + ex.Message);
		}
	}
}
