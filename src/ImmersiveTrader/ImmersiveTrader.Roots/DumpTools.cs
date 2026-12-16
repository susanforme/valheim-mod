using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace ImmersiveTrader.Roots;

internal static class DumpTools
{
	private static class Screen_
	{
		internal static int W => UnityEngine.Screen.width;

		internal static int H => UnityEngine.Screen.height;
	}

	private const int MaxFiles = 600;

	internal const string Help = "it paste <name>|clear | it copyarea <name> <x> <y> <z> [radius] [filter] | it dumpnear [radius] [filter] | it dumploc <location> | it dumpsprites ui | status | items [filter] | sprites <filter> | questitems | screen [seconds]";

	private static readonly List<GameObject> Pasted = new List<GameObject>();

	private static string Root => Path.Combine(Paths.BepInExRootPath, "RnR-dump");

	internal static bool Command(string[] a, Terminal t)
	{
		if (a.Length != 0 && a[0] == "dumploc")
		{
			if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
			{
				t.AddString("No graphics device (dedicated server): nothing to dump.");
				return true;
			}
			if (a.Length < 2)
			{
				t.AddString("it dumploc <location>   e.g. it dumploc GoblinCamp2");
				return true;
			}
			try
			{
				Location_(t, a[1]);
			}
			catch (Exception ex)
			{
				t.AddString("Dump failed: " + ex.Message);
				RootsModule.Log("dumploc: " + ex);
			}
			return true;
		}
		if (a.Length != 0 && a[0] == "paste")
		{
			if (a.Length < 2)
			{
				t.AddString("it paste <name> [distance, default 8]   places a saved copy (RnR-dump/copy-<name>.txt) in front of you;  it paste clear  removes the pasted copies");
				return true;
			}
			float result = 8f;
			if (a.Length > 2 && !float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out result))
			{
				result = 8f;
			}
			try
			{
				Paste(t, a[1], Mathf.Clamp(result, 2f, 60f));
			}
			catch (Exception ex2)
			{
				ZNetView.m_forceDisableInit = false;
				t.AddString("Paste failed: " + ex2.Message);
				RootsModule.Log("paste: " + ex2);
			}
			return true;
		}
		if (a.Length != 0 && a[0] == "copyarea")
		{
			CultureInfo invariantCulture = CultureInfo.InvariantCulture;
			if (a.Length < 5 || !float.TryParse(a[2].Replace(',', '.'), NumberStyles.Float, invariantCulture, out var result2) || !float.TryParse(a[3].Replace(',', '.'), NumberStyles.Float, invariantCulture, out var result3) || !float.TryParse(a[4].Replace(',', '.'), NumberStyles.Float, invariantCulture, out var result4))
			{
				t.AddString("it copyarea <name> <x> <y> <z> [radius 3-60, default 15] [name filter]   (the coordinates are the 'pos' of the console or the map: x east-west, y height, z north-south)");
				return true;
			}
			float result5 = 15f;
			if (a.Length > 5 && !float.TryParse(a[5].Replace(',', '.'), NumberStyles.Float, invariantCulture, out result5))
			{
				t.AddString("radius must be a number");
				return true;
			}
			try
			{
				CopyArea(t, a[1], new Vector3(result2, result3, result4), Mathf.Clamp(result5, 3f, 60f), (a.Length > 6) ? a[6] : "");
			}
			catch (Exception ex3)
			{
				t.AddString("Copy failed: " + ex3.Message);
				RootsModule.Log("copyarea: " + ex3);
			}
			return true;
		}
		if (a.Length != 0 && a[0] == "dumpnear")
		{
			if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
			{
				t.AddString("No graphics device (dedicated server): nothing to dump.");
				return true;
			}
			float result6 = 45f;
			if (a.Length > 1 && !float.TryParse(a[1], out result6))
			{
				t.AddString("it dumpnear [radius 5-120]   (stand in the camp; default 45 m)");
				return true;
			}
			try
			{
				Near(t, Mathf.Clamp(result6, 5f, 120f), (a.Length > 2) ? a[2] : "goblin");
			}
			catch (Exception ex4)
			{
				t.AddString("Dump failed: " + ex4.Message);
				RootsModule.Log("dumpnear: " + ex4);
			}
			return true;
		}
		if (a.Length == 0 || a[0] != "dumpsprites")
		{
			return false;
		}
		if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
		{
			t.AddString("No graphics device (dedicated server): nothing to dump.");
			return true;
		}
		string text = ((a.Length > 1) ? a[1].ToLowerInvariant() : "");
		string text2 = ((a.Length > 2) ? a[2] : "");
		try
		{
			switch (text)
			{
			case "ui":
				Ui(t);
				break;
			case "status":
				Status(t);
				break;
			case "items":
				Items(t, text2);
				break;
			case "sprites":
				if (text2.Length == 0)
				{
					t.AddString("it dumpsprites sprites <filter>");
				}
				else
				{
					Sprites(t, text2);
				}
				break;
			case "screen":
			{
				Screen(t, (a.Length > 2 && float.TryParse(a[2], out var result7)) ? Mathf.Clamp(result7, 0f, 60f) : 5f);
				break;
			}
			default:
				t.AddString("it paste <name>|clear | it copyarea <name> <x> <y> <z> [radius] [filter] | it dumpnear [radius] [filter] | it dumploc <location> | it dumpsprites ui | status | items [filter] | sprites <filter> | questitems | screen [seconds]");
				break;
			}
		}
		catch (Exception ex5)
		{
			t.AddString("Dump failed: " + ex5.Message);
			RootsModule.Log("dumpsprites: " + ex5);
		}
		return true;
	}

	private static string Folder(string name)
	{
		string text = Path.Combine(Root, name);
		Directory.CreateDirectory(text);
		return text;
	}

	private static string Safe(string s)
	{
		char[] invalidFileNameChars = Path.GetInvalidFileNameChars();
		foreach (char oldChar in invalidFileNameChars)
		{
			s = s.Replace(oldChar, '_');
		}
		if (s.Length <= 80)
		{
			return s;
		}
		return s.Substring(0, 80);
	}

	private static bool Save(Sprite s, string folder, HashSet<string> used)
	{
		if (s == null || s.texture == null)
		{
			return false;
		}
		Rect textureRect = s.textureRect;
		int num = (int)textureRect.width;
		int num2 = (int)textureRect.height;
		if (num < 2 || num2 < 2 || num > 4096 || num2 > 4096)
		{
			return false;
		}
		string text = Safe(s.name);
		string text2 = text;
		int num3 = 1;
		while (!used.Add(text2))
		{
			text2 = text + "_" + num3++;
		}
		Texture2D texture = s.texture;
		RenderTexture temporary = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
		RenderTexture active = RenderTexture.active;
		try
		{
			Graphics.Blit(texture, temporary);
			RenderTexture.active = temporary;
			Texture2D texture2D = new Texture2D(num, num2, TextureFormat.RGBA32, mipChain: false);
			texture2D.ReadPixels(new Rect(textureRect.x, textureRect.y, num, num2), 0, 0);
			texture2D.Apply();
			File.WriteAllBytes(Path.Combine(folder, text2 + ".png"), texture2D.EncodeToPNG());
			UnityEngine.Object.Destroy(texture2D);
			return true;
		}
		finally
		{
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
		}
	}

	private static int SaveAll(IEnumerable<Sprite> sprites, string folder)
	{
		HashSet<string> used = new HashSet<string>();
		int num = 0;
		foreach (Sprite item in from x in sprites
			where x != null
			group x by x.GetInstanceID() into g
			select g.First())
		{
			if (num >= 600)
			{
				break;
			}
			try
			{
				if (Save(item, folder, used))
				{
					num++;
				}
			}
			catch (Exception ex)
			{
				RootsModule.Log("dumpsprites " + item.name + ": " + ex.Message);
			}
		}
		return num;
	}

	private static string PathOf(Transform t)
	{
		string text = t.name;
		Transform parent = t.parent;
		while (parent != null)
		{
			text = parent.name + "/" + text;
			parent = parent.parent;
		}
		return text;
	}

	private static void Ui(Terminal t)
	{
		string text = Folder("ui");
		StringBuilder stringBuilder = new StringBuilder();
		List<Sprite> list = new List<Sprite>();
		SortedDictionary<string, int> sortedDictionary = new SortedDictionary<string, int>();
		List<Canvas> list2 = (from c in Resources.FindObjectsOfTypeAll<Canvas>()
			where c.isRootCanvas && c.gameObject.scene.IsValid()
			select c).ToList();
		stringBuilder.AppendLine("Root canvases: " + list2.Count + "  (screen " + Screen_.W + "x" + Screen_.H + ")");
		int num = 0;
		foreach (Canvas item in list2)
		{
			stringBuilder.AppendLine().AppendLine("== CANVAS " + item.name + " mode " + item.renderMode.ToString() + " scale " + item.scaleFactor + " active=" + item.gameObject.activeInHierarchy);
			Graphic[] componentsInChildren = item.GetComponentsInChildren<Graphic>(includeInactive: true);
			foreach (Graphic graphic in componentsInChildren)
			{
				if (num++ > 8000)
				{
					break;
				}
				RectTransform rectTransform = graphic.rectTransform;
				stringBuilder.Append(graphic.gameObject.activeInHierarchy ? "  " : "  (off) ").Append(PathOf(graphic.transform)).Append(" [")
					.Append(graphic.GetType().Name)
					.Append("] size ")
					.Append(Mathf.Round(rectTransform.rect.width))
					.Append('x')
					.Append(Mathf.Round(rectTransform.rect.height))
					.Append(" color ")
					.Append(ColorUtility.ToHtmlStringRGBA(graphic.color));
				if (graphic is Image image && image.sprite != null)
				{
					stringBuilder.Append(" sprite ").Append(image.sprite.name).Append(" ")
						.Append(image.type)
						.Append(" border ")
						.Append(image.sprite.border);
					list.Add(image.sprite);
				}
				else if (graphic is TMP_Text tMP_Text)
				{
					stringBuilder.Append(" font ").Append(tMP_Text.font ? tMP_Text.font.name : "?").Append(" size ")
						.Append(tMP_Text.fontSize)
						.Append(" text \"")
						.Append((tMP_Text.text ?? "").Replace("\n", " ").Replace("\r", ""))
						.Append('"');
					sortedDictionary[tMP_Text.font ? tMP_Text.font.name : "?"] = (sortedDictionary.TryGetValue(tMP_Text.font ? tMP_Text.font.name : "?", out var value) ? value : 0) + 1;
				}
				else if (graphic is Text text2)
				{
					stringBuilder.Append(" font ").Append(text2.font ? text2.font.name : "?").Append(" size ")
						.Append(text2.fontSize)
						.Append(" text \"")
						.Append((text2.text ?? "").Replace("\n", " ").Replace("\r", ""))
						.Append('"');
					sortedDictionary[text2.font ? text2.font.name : "?"] = (sortedDictionary.TryGetValue(text2.font ? text2.font.name : "?", out var value2) ? value2 : 0) + 1;
				}
				stringBuilder.AppendLine();
			}
		}
		stringBuilder.AppendLine().AppendLine("== FONTS");
		foreach (KeyValuePair<string, int> item2 in sortedDictionary)
		{
			stringBuilder.AppendLine("  " + item2.Key + " x" + item2.Value);
		}
		File.WriteAllText(Path.Combine(Root, "ui-hierarchy.txt"), stringBuilder.ToString());
		int num3 = SaveAll(list, text);
		t.AddString("UI dump: hierarchy in " + Path.Combine(Root, "ui-hierarchy.txt") + ", " + num3 + " sprites in " + text);
	}

	private static void Status(Terminal t)
	{
		if (!ObjectDB.instance)
		{
			t.AddString("Enter a world first.");
			return;
		}
		t.AddString("Status effect icons: " + SaveAll(from s in ObjectDB.instance.m_StatusEffects
			where s != null
			select s.m_icon, Folder("status")) + " in " + Folder("status"));
	}

	private static void Items(Terminal t, string filter)
	{
		if (!ObjectDB.instance)
		{
			t.AddString("Enter a world first.");
			return;
		}
		List<Sprite> list = new List<Sprite>();
		foreach (GameObject item in ObjectDB.instance.m_items)
		{
			ItemDrop itemDrop = (item ? item.GetComponent<ItemDrop>() : null);
			if (!(itemDrop == null) && itemDrop.m_itemData.m_shared.m_icons != null && itemDrop.m_itemData.m_shared.m_icons.Length != 0 && (filter.Length <= 0 || item.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0))
			{
				Sprite sprite = itemDrop.m_itemData.m_shared.m_icons[0];
				if (!(sprite == null))
				{
					list.Add(sprite);
				}
			}
		}
		int num = SaveAll(list, Folder("items"));
		t.AddString("Item icons: " + num + " in " + Folder("items") + ((list.Count > 600) ? (" (limited to " + 600 + "; use a filter)") : ""));
	}

	private static void Sprites(Terminal t, string filter)
	{
		List<Sprite> list = (from s in Resources.FindObjectsOfTypeAll<Sprite>()
			where (bool)s && s.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
			select s).ToList();
		int num = SaveAll(list, Folder("sprites_" + Safe(filter)));
		t.AddString("Sprites matching '" + filter + "': " + list.Count + " found, " + num + " saved in " + Folder("sprites_" + Safe(filter)));
	}

	private static Bounds MeshBounds(Renderer r)
	{
		Mesh mesh = null;
		if (r is MeshRenderer)
		{
			MeshFilter component = r.GetComponent<MeshFilter>();
			mesh = (component ? component.sharedMesh : null);
		}
		else if (r is SkinnedMeshRenderer skinnedMeshRenderer)
		{
			mesh = skinnedMeshRenderer.sharedMesh;
		}
		if (mesh == null)
		{
			return new Bounds(r.transform.position, Vector3.zero);
		}
		Bounds bounds = mesh.bounds;
		bool flag = true;
		Bounds result = default;
		for (int i = 0; i < 8; i++)
		{
			Vector3 position = bounds.center + Vector3.Scale(bounds.extents, new Vector3(((i & 1) == 0) ? (-1f) : 1f, ((i & 2) == 0) ? (-1f) : 1f, ((i & 4) == 0) ? (-1f) : 1f));
			Vector3 vector = r.transform.TransformPoint(position);
			if (flag)
			{
				result = new Bounds(vector, Vector3.zero);
				flag = false;
			}
			else
			{
				result.Encapsulate(vector);
			}
		}
		return result;
	}

	private static void Location_(Terminal t, string name)
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null)
		{
			t.AddString("Enter a world first.");
			return;
		}
		ZoneSystem.ZoneLocation zoneLocation = instance.m_locations.FirstOrDefault((ZoneSystem.ZoneLocation l) => l != null && l.m_prefab.IsValid && LocationPrefab.Name(l).Equals(name, StringComparison.OrdinalIgnoreCase));
		if (zoneLocation == null)
		{
			t.AddString("No location '" + name + "'. Similar: " + string.Join(", ", (from l in instance.m_locations
				where l != null && l.m_prefab.IsValid && LocationPrefab.Name(l).IndexOf((name.Length > 4) ? name.Substring(0, 4) : name, StringComparison.OrdinalIgnoreCase) >= 0
				select LocationPrefab.Name(l)).Take(12)));
			return;
		}
		zoneLocation.m_prefab.Load();
		GameObject prefab = zoneLocation.m_prefab.Asset;
		if (prefab == null)
		{
			t.AddString("Could not load " + name + ".");
			return;
		}
		Directory.CreateDirectory(Root);
		string text = Folder("clusters_" + Safe(name));
		StringBuilder sb = new StringBuilder();
		sb.AppendLine("Location " + prefab.name + "  exterior radius " + (prefab.GetComponent<Location>() ? prefab.GetComponent<Location>().m_exteriorRadius : 0f));
		Walk(prefab.transform, 0);
		File.WriteAllText(Path.Combine(Root, "loc-" + Safe(name) + ".txt"), sb.ToString());
		HashSet<Renderer> skip = new HashSet<Renderer>();
		LODGroup[] componentsInChildren = prefab.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int num = 0; num < componentsInChildren.Length; num++)
		{
			LOD[] lODs = componentsInChildren[num].GetLODs();
			for (int num2 = 1; num2 < lODs.Length; num2++)
			{
				Renderer[] renderers = lODs[num2].renderers;
				foreach (Renderer renderer in renderers)
				{
					if ((bool)renderer)
					{
						skip.Add(renderer);
					}
				}
			}
		}
		var items = (from r in prefab.GetComponentsInChildren<Renderer>(includeInactive: true)
			where (bool)r && !skip.Contains(r) && (r is MeshRenderer || r is SkinnedMeshRenderer)
			select new
			{
				r = r,
				b = MeshBounds(r)
			} into x
			where x.b.size.sqrMagnitude > 0f
			select x).ToList();
		if (items.Count == 0)
		{
			Rooms_(t, prefab, name, text);
			return;
		}
		int[] parent = Enumerable.Range(0, items.Count).ToArray();
		for (int num4 = 0; num4 < items.Count; num4++)
		{
			for (int num5 = num4 + 1; num5 < items.Count; num5++)
			{
				Bounds b = items[num4].b;
				b.Expand(0.5f);
				if (b.Intersects(items[num5].b))
				{
					int num6 = Find(num4);
					int num7 = Find(num5);
					if (num6 != num7)
					{
						parent[num6] = num7;
					}
				}
			}
		}
		List<List<int>> list = (from g in Enumerable.Range(0, items.Count).GroupBy(Find)
			select g.ToList() into g
			where g.Count >= 2
			orderby items[g[0]].b.center.x
			select g).ToList();
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("clusters of " + name + " (" + items.Count + " meshes): N  centre(x,y,z)  size(w,h,d)  meshes  names");
		List<Texture2D> list2 = new List<Texture2D>();
		for (int num8 = 0; num8 < list.Count && num8 < 48; num8++)
		{
			List<int> list3 = list[num8];
			Bounds all = items[list3[0]].b;
			foreach (int item in list3)
			{
				all.Encapsulate(items[item].b);
			}
			IEnumerable<string> values = from g in (from i in list3
					group i by (!items[i].r.transform.parent || !(items[i].r.transform.parent != prefab.transform)) ? items[i].r.name : items[i].r.transform.parent.name into g
					orderby g.Count() descending
					select g).Take(5)
				select g.Key + "x" + g.Count();
			stringBuilder.AppendLine(num8 + "  (" + all.center.x.ToString("F1") + "," + all.center.y.ToString("F1") + "," + all.center.z.ToString("F1") + ")  (" + all.size.x.ToString("F1") + "," + all.size.y.ToString("F1") + "," + all.size.z.ToString("F1") + ")  " + list3.Count + "  " + string.Join(", ", values));
			List<Renderer> members = list3.Select((int i) => items[i].r).ToList();
			Vector3 centre = all.center;
			Texture2D texture2D = IconRender.RenderIcon((GameObject g) =>
			{
				foreach (Renderer item2 in members)
				{
					Mesh mesh = ((!(item2 is MeshRenderer)) ? (item2 as SkinnedMeshRenderer).sharedMesh : (item2.GetComponent<MeshFilter>() ? item2.GetComponent<MeshFilter>().sharedMesh : null));
					if ((bool)mesh)
					{
						GameObject gameObject = new GameObject("m");
						gameObject.transform.SetParent(g.transform, worldPositionStays: false);
						gameObject.transform.position = item2.transform.position - new Vector3(centre.x, all.min.y, centre.z);
						gameObject.transform.rotation = item2.transform.rotation;
						gameObject.transform.localScale = item2.transform.lossyScale;
						gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
						gameObject.AddComponent<MeshRenderer>().sharedMaterials = item2.sharedMaterials;
					}
				}
			}, 25f, 22f, 192);
			if (!(texture2D == null))
			{
				File.WriteAllBytes(Path.Combine(text, num8.ToString("00") + ".png"), texture2D.EncodeToPNG());
				list2.Add(texture2D);
			}
		}
		File.WriteAllText(Path.Combine(Root, "loc-" + Safe(name) + "-clusters.txt"), stringBuilder.ToString());
		if (list2.Count > 0)
		{
			int num9 = 6;
			int num10 = (list2.Count + num9 - 1) / num9;
			Texture2D texture2D2 = new Texture2D(num9 * 192, num10 * 192, TextureFormat.RGBA32, mipChain: false);
			texture2D2.SetPixels(Enumerable.Repeat(new Color(0.18f, 0.2f, 0.22f, 1f), num9 * 192 * num10 * 192).ToArray());
			for (int num11 = 0; num11 < list2.Count; num11++)
			{
				Color[] pixels = list2[num11].GetPixels();
				for (int num12 = 0; num12 < pixels.Length; num12++)
				{
					pixels[num12] = Color.Lerp(new Color(0.18f, 0.2f, 0.22f, 1f), pixels[num12], pixels[num12].a);
				}
				texture2D2.SetPixels(num11 % num9 * 192, (num10 - 1 - num11 / num9) * 192, 192, 192, pixels);
			}
			texture2D2.Apply();
			File.WriteAllBytes(Path.Combine(text, "sheet.png"), texture2D2.EncodeToPNG());
			UnityEngine.Object.Destroy(texture2D2);
		}
		t.AddString("Location " + name + ": " + list.Count + " clusters -> " + text + " (sheet.png, one picture per number); tree in loc-" + Safe(name) + ".txt, list in loc-" + Safe(name) + "-clusters.txt");
		int Find(int i)
		{
			while (parent[i] != i)
			{
				parent[i] = parent[parent[i]];
				i = parent[i];
			}
			return i;
		}
		void Walk(Transform tr, int depth)
		{
			int num13 = tr.GetComponents<Renderer>().Length;
			int num14 = tr.GetComponents<Collider>().Length;
			sb.Append(new string(' ', depth * 2)).Append(tr.name).Append("  pos ")
				.Append(tr.localPosition.ToString("F1"))
				.Append(" scale ")
				.Append(tr.localScale.ToString("F1"))
				.Append((num13 > 0) ? ("  R" + num13) : "")
				.Append((num14 > 0) ? ("  C" + num14) : "")
				.Append(tr.GetComponent<ZNetView>() ? "  NET" : "")
				.Append(tr.GetComponent<WearNTear>() ? "  WEAR" : "")
				.Append(tr.GetComponent<Piece>() ? "  PIECE" : "")
				.Append((tr.childCount > 0) ? ("  (" + tr.childCount + " children)") : "")
				.AppendLine();
			if (depth < 5)
			{
				foreach (Transform item3 in tr)
				{
					Walk(item3, depth + 1);
				}
			}
		}
	}

	private static void Rooms_(Terminal t, GameObject prefab, string name, string folder)
	{
		DungeonGenerator componentInChildren = prefab.GetComponentInChildren<DungeonGenerator>(includeInactive: true);
		if (componentInChildren == null)
		{
			t.AddString(name + " has no meshes and no dungeon generator: nothing to show.");
			return;
		}
		Room.Theme theme = componentInChildren.m_themes;
		List<DungeonDB.RoomData> list = (from r in DungeonDB.GetRooms()
			where r != null && r.m_prefab != null && (r.m_theme & theme) != 0
			select r).ToList();
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("rooms of " + name + " (generator theme " + theme.ToString() + ", " + list.Count + " rooms, places " + componentInChildren.m_minRooms + "-" + componentInChildren.m_maxRooms + "): N  prefab  size(cells)  weight  flags  meshes  colliders  net  wear  top parts");
		List<Texture2D> list2 = new List<Texture2D>();
		int num = 0;
		foreach (DungeonDB.RoomData item in list)
		{
			try
			{
				item.m_prefab.Load();
			}
			catch (Exception)
			{
				continue;
			}
			GameObject asset = item.m_prefab.Asset;
			if (asset == null)
			{
				continue;
			}
			Room component = asset.GetComponent<Room>();
			HashSet<Renderer> skip = new HashSet<Renderer>();
			LODGroup[] componentsInChildren = asset.GetComponentsInChildren<LODGroup>(includeInactive: true);
			for (int num2 = 0; num2 < componentsInChildren.Length; num2++)
			{
				LOD[] lODs = componentsInChildren[num2].GetLODs();
				for (int num3 = 1; num3 < lODs.Length; num3++)
				{
					Renderer[] renderers = lODs[num3].renderers;
					foreach (Renderer renderer in renderers)
					{
						if ((bool)renderer)
						{
							skip.Add(renderer);
						}
					}
				}
			}
			List<Renderer> members = (from r in asset.GetComponentsInChildren<Renderer>(includeInactive: true)
				where (bool)r && !skip.Contains(r) && (r is MeshRenderer || r is SkinnedMeshRenderer)
				select r).ToList();
			Bounds bounds = default;
			bool flag = false;
			foreach (Renderer item2 in members)
			{
				Bounds bounds2 = MeshBounds(item2);
				if (!(bounds2.size.sqrMagnitude <= 0f))
				{
					if (!flag)
					{
						bounds = bounds2;
						flag = true;
					}
					else
					{
						bounds.Encapsulate(bounds2);
					}
				}
			}
			IEnumerable<string> values = from g in (from Transform c in asset.transform
					select c.name into x
					group x by x into g
					orderby g.Count() descending
					select g).Take(6)
				select g.Key + "x" + g.Count();
			string text = ((component == null) ? "" : ((component.m_entrance ? "entrance " : "") + (component.m_endCap ? "endcap " : "") + (component.m_divider ? "divider " : "") + (component.m_perimeter ? "perimeter " : "")));
			stringBuilder.AppendLine(num + "  " + asset.name + "  " + ((component != null) ? component.m_size.ToString() : "?") + "  " + ((component != null) ? component.m_weight : 0f) + "  " + text + " " + members.Count + "  " + asset.GetComponentsInChildren<Collider>(includeInactive: true).Length + "  " + asset.GetComponentsInChildren<ZNetView>(includeInactive: true).Length + "  " + asset.GetComponentsInChildren<WearNTear>(includeInactive: true).Length + "  " + string.Join(", ", values));
			if (flag)
			{
				Vector3 centre = bounds.center;
				float low = bounds.min.y;
				Texture2D texture2D = IconRender.RenderIcon((GameObject g) =>
				{
					foreach (Renderer item3 in members)
					{
						Mesh mesh = ((!(item3 is MeshRenderer)) ? (item3 as SkinnedMeshRenderer).sharedMesh : (item3.GetComponent<MeshFilter>() ? item3.GetComponent<MeshFilter>().sharedMesh : null));
						if ((bool)mesh)
						{
							GameObject gameObject = new GameObject("m");
							gameObject.transform.SetParent(g.transform, worldPositionStays: false);
							gameObject.transform.position = item3.transform.position - new Vector3(centre.x, low, centre.z);
							gameObject.transform.rotation = item3.transform.rotation;
							gameObject.transform.localScale = item3.transform.lossyScale;
							gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
							gameObject.AddComponent<MeshRenderer>().sharedMaterials = item3.sharedMaterials;
						}
					}
				}, 35f, 25f, 192);
				if (texture2D != null)
				{
					Directory.CreateDirectory(Path.Combine(folder, "rooms"));
					File.WriteAllBytes(Path.Combine(folder, "rooms", num.ToString("00") + ".png"), texture2D.EncodeToPNG());
					list2.Add(texture2D);
				}
			}
			num++;
		}
		File.WriteAllText(Path.Combine(Root, "loc-" + Safe(name) + "-rooms.txt"), stringBuilder.ToString());
		if (list2.Count > 0)
		{
			int num5 = 6;
			int num6 = (list2.Count + num5 - 1) / num5;
			Texture2D texture2D2 = new Texture2D(num5 * 192, num6 * 192, TextureFormat.RGBA32, mipChain: false);
			texture2D2.SetPixels(Enumerable.Repeat(new Color(0.18f, 0.2f, 0.22f, 1f), num5 * 192 * num6 * 192).ToArray());
			for (int num7 = 0; num7 < list2.Count; num7++)
			{
				Color[] pixels = list2[num7].GetPixels();
				for (int num8 = 0; num8 < pixels.Length; num8++)
				{
					pixels[num8] = Color.Lerp(new Color(0.18f, 0.2f, 0.22f, 1f), pixels[num8], pixels[num8].a);
				}
				texture2D2.SetPixels(num7 % num5 * 192, (num6 - 1 - num7 / num5) * 192, 192, 192, pixels);
			}
			texture2D2.Apply();
			File.WriteAllBytes(Path.Combine(folder, "sheet.png"), texture2D2.EncodeToPNG());
			UnityEngine.Object.Destroy(texture2D2);
		}
		t.AddString(name + " is built from " + list.Count + " rooms (" + theme.ToString() + "): pictures in " + Path.Combine(folder, "rooms") + " and sheet.png; list in loc-" + Safe(name) + "-rooms.txt");
	}

	private static void Near(Terminal t, float radius, string filter)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			t.AddString("Enter a world first.");
			return;
		}
		Vector3 origin = localPlayer.transform.position;
		List<ZNetView> list = (from zNetView2 in UnityEngine.Object.FindObjectsOfType<ZNetView>()
			where (bool)zNetView2 && zNetView2.GetZDO() != null && !zNetView2.GetComponent<Character>() && !zNetView2.GetComponent<Player>() && Vector2.Distance(new Vector2(zNetView2.transform.position.x, zNetView2.transform.position.z), new Vector2(origin.x, origin.z)) <= radius
			select zNetView2).ToList();
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("Networked objects within " + radius + " m of " + origin.ToString("F0") + ": " + list.Count);
		foreach (IGrouping<string, ZNetView> item in from zNetView2 in list
			group zNetView2 by Utils.GetPrefabName(zNetView2.gameObject) into g
			orderby g.Count() descending
			select g)
		{
			ZNetView zNetView = item.OrderBy((ZNetView zNetView2) => (zNetView2.transform.position - origin).sqrMagnitude).First();
			stringBuilder.AppendLine("  " + item.Key + " x" + item.Count() + "  nearest " + (zNetView.transform.position - origin).ToString("F1") + (zNetView.GetComponent<WearNTear>() ? "  WEAR" : "") + (zNetView.GetComponent<Piece>() ? "  PIECE" : "") + "  colliders " + zNetView.GetComponentsInChildren<Collider>(includeInactive: true).Length);
		}
		List<ZNetView> list2 = list.Where((ZNetView zNetView2) => Utils.GetPrefabName(zNetView2.gameObject).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
		var data = (from x in list2.Select((ZNetView v2) =>
			{
				List<Renderer> list6 = new List<Renderer>();
				Bounds? b = BoundsOf(v2, list6);
				return new
				{
					v = v2,
					rs = list6,
					b = b
				};
			})
			where x.b.HasValue
			select x).ToList();
		int[] parent = Enumerable.Range(0, data.Count).ToArray();
		for (int num = 0; num < data.Count; num++)
		{
			for (int num2 = num + 1; num2 < data.Count; num2++)
			{
				Bounds value = data[num].b.Value;
				value.Expand(0.6f);
				if (value.Intersects(data[num2].b.Value))
				{
					int num3 = Find(num);
					int num4 = Find(num2);
					if (num3 != num4)
					{
						parent[num3] = num4;
					}
				}
			}
		}
		List<List<int>> list3 = (from g in Enumerable.Range(0, data.Count).GroupBy(Find)
			select g.ToList() into g
			orderby (data[g[0]].v.transform.position - origin).sqrMagnitude
			select g).ToList();
		string text = Folder("near");
		List<Texture2D> list4 = new List<Texture2D>();
		stringBuilder.AppendLine().AppendLine("Buildings made of '" + filter + "' objects (" + list2.Count + " objects, " + list3.Count + " groups); members: prefab  position  rotation(euler)  scale  relative to the centre of the group, floor level 0");
		for (int num5 = 0; num5 < list3.Count && num5 < 40; num5++)
		{
			List<int> list5 = list3[num5];
			Bounds value2 = data[list5[0]].b.Value;
			foreach (int item2 in list5)
			{
				value2.Encapsulate(data[item2].b.Value);
			}
			stringBuilder.AppendLine().AppendLine("[" + num5 + "] " + list5.Count + " objects, size (" + value2.size.x.ToString("F1") + "," + value2.size.y.ToString("F1") + "," + value2.size.z.ToString("F1") + "), " + (value2.center - origin).ToString("F0") + " from you");
			Vector3 centre = new Vector3(value2.center.x, value2.min.y, value2.center.z);
			foreach (int item3 in list5)
			{
				ZNetView v = data[item3].v;
				Vector3 vector = v.transform.position - centre;
				stringBuilder.AppendLine("   " + Utils.GetPrefabName(v.gameObject) + "  " + vector.ToString("F2") + "  " + v.transform.eulerAngles.ToString("F1") + "  " + v.transform.lossyScale.ToString("F2") + (v.GetComponent<WearNTear>() ? "  WEAR" : ""));
			}
			List<Renderer> members = list5.SelectMany((int i) => data[i].rs).ToList();
			Texture2D texture2D = IconRender.RenderIcon((GameObject g) =>
			{
				foreach (Renderer item4 in members)
				{
					Mesh mesh = ((!(item4 is MeshRenderer)) ? (item4 as SkinnedMeshRenderer).sharedMesh : (item4.GetComponent<MeshFilter>() ? item4.GetComponent<MeshFilter>().sharedMesh : null));
					if ((bool)mesh)
					{
						GameObject gameObject = new GameObject("m");
						gameObject.transform.SetParent(g.transform, worldPositionStays: false);
						gameObject.transform.position = item4.transform.position - centre;
						gameObject.transform.rotation = item4.transform.rotation;
						gameObject.transform.localScale = item4.transform.lossyScale;
						gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
						gameObject.AddComponent<MeshRenderer>().sharedMaterials = item4.sharedMaterials;
					}
				}
			}, 25f, 22f, 192);
			if (texture2D != null)
			{
				File.WriteAllBytes(Path.Combine(text, num5.ToString("00") + ".png"), texture2D.EncodeToPNG());
				list4.Add(texture2D);
			}
			else
			{
				list4.Add(null);
			}
		}
		File.WriteAllText(Path.Combine(Root, "near.txt"), stringBuilder.ToString());
		int num6 = 6;
		int num7 = Math.Max(1, (list4.Count + num6 - 1) / num6);
		Texture2D texture2D2 = new Texture2D(num6 * 192, num7 * 192, TextureFormat.RGBA32, mipChain: false);
		texture2D2.SetPixels(Enumerable.Repeat(new Color(0.18f, 0.2f, 0.22f, 1f), num6 * 192 * num7 * 192).ToArray());
		for (int num8 = 0; num8 < list4.Count; num8++)
		{
			if (!(list4[num8] == null))
			{
				Color[] pixels = list4[num8].GetPixels();
				for (int num9 = 0; num9 < pixels.Length; num9++)
				{
					pixels[num9] = Color.Lerp(new Color(0.18f, 0.2f, 0.22f, 1f), pixels[num9], pixels[num9].a);
				}
				texture2D2.SetPixels(num8 % num6 * 192, (num7 - 1 - num8 / num6) * 192, 192, 192, pixels);
			}
		}
		texture2D2.Apply();
		File.WriteAllBytes(Path.Combine(text, "sheet.png"), texture2D2.EncodeToPNG());
		UnityEngine.Object.Destroy(texture2D2);
		t.AddString("Near " + radius + " m: " + list.Count + " objects, " + list3.Count + " '" + filter + "' groups -> " + Path.Combine(Root, "near.txt") + " and " + text + "\\sheet.png");
		static Bounds? BoundsOf(ZNetView zNetView2, List<Renderer> rends)
		{
			HashSet<Renderer> hashSet = new HashSet<Renderer>();
			LODGroup[] componentsInChildren = zNetView2.GetComponentsInChildren<LODGroup>(includeInactive: true);
			Renderer[] renderers;
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				LOD[] lODs = componentsInChildren[i].GetLODs();
				for (int j = 1; j < lODs.Length; j++)
				{
					renderers = lODs[j].renderers;
					foreach (Renderer renderer in renderers)
					{
						if ((bool)renderer)
						{
							hashSet.Add(renderer);
						}
					}
				}
			}
			Bounds? result = null;
			renderers = zNetView2.GetComponentsInChildren<Renderer>(includeInactive: true);
			foreach (Renderer renderer2 in renderers)
			{
				if ((bool)renderer2 && !hashSet.Contains(renderer2) && (renderer2 is MeshRenderer || renderer2 is SkinnedMeshRenderer))
				{
					rends.Add(renderer2);
					Bounds bounds = MeshBounds(renderer2);
					if (!(bounds.size.sqrMagnitude <= 0f))
					{
						if (!result.HasValue)
						{
							result = bounds;
						}
						else
						{
							Bounds value3 = result.Value;
							value3.Encapsulate(bounds);
							result = value3;
						}
					}
				}
			}
			return result;
		}
		int Find(int i)
		{
			while (parent[i] != i)
			{
				parent[i] = parent[parent[i]];
				i = parent[i];
			}
			return i;
		}
	}

	private static void CopyArea(Terminal t, string name, Vector3 centre, float radius, string filter)
	{
		if (ZDOMan.instance == null || ZNetScene.instance == null || ZoneSystem.instance == null)
		{
			t.AddString("Enter a world first.");
			return;
		}
		List<ZDO> list = new List<ZDO>();
		ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(centre), new SimulationDistance(2, 0, classic: true), list);
		List<(string, ZDO)> list2 = new List<(string, ZDO)>();
		SortedDictionary<string, int> sortedDictionary = new SortedDictionary<string, int>();
		foreach (ZDO item3 in list)
		{
			Vector3 vector = item3.GetPosition() - centre;
			if (new Vector2(vector.x, vector.z).magnitude > radius || Mathf.Abs(vector.y) > radius)
			{
				continue;
			}
			GameObject prefab = ZNetScene.instance.GetPrefab(item3.GetPrefab());
			if (!(prefab == null))
			{
				string name2 = prefab.name;
				if ((bool)prefab.GetComponent<Character>() || (bool)prefab.GetComponent<ItemDrop>() || (bool)prefab.GetComponent<Pickable>() || (bool)prefab.GetComponent<TreeBase>() || (bool)prefab.GetComponent<TreeLog>() || (bool)prefab.GetComponent<LocationProxy>() || name2.StartsWith("_") || (filter.Length > 0 && name2.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0))
				{
					sortedDictionary[name2] = (sortedDictionary.TryGetValue(name2, out var value) ? value : 0) + 1;
				}
				else
				{
					list2.Add((name2, item3));
				}
			}
		}
		if (list2.Count == 0)
		{
			t.AddString("No saved objects within " + radius + " m of " + centre.ToString("F0") + ((sortedDictionary.Count > 0) ? (" (skipped: " + string.Join(", ", sortedDictionary.Keys.Take(8)) + ")") : "") + ". Check the coordinates or enlarge the radius.");
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("# copy " + name + "  centre " + centre.x.ToString("F2", CultureInfo.InvariantCulture) + " " + centre.y.ToString("F2", CultureInfo.InvariantCulture) + " " + centre.z.ToString("F2", CultureInfo.InvariantCulture) + "  radius " + radius + "  parts " + list2.Count);
		stringBuilder.AppendLine("# prefab<TAB>x y z (relative to the centre)<TAB>rotation x y z w<TAB>scale x y z");
		foreach (var item4 in list2.OrderBy(((string prefab, ZDO zdo) x) => x.prefab).ThenBy(((string prefab, ZDO zdo) x) => x.zdo.GetPosition().x))
		{
			string item = item4.Item1;
			ZDO item2 = item4.Item2;
			Vector3 vector2 = item2.GetPosition() - centre;
			Quaternion rotation = item2.GetRotation();
			Vector3 vector3 = item2.GetVec3(ZDOVars.s_scaleHash, Vector3.one);
			if (vector3 == Vector3.zero)
			{
				vector3 = Vector3.one;
			}
			stringBuilder.AppendLine(item + "\t" + F(vector2.x) + " " + F(vector2.y) + " " + F(vector2.z) + "\t" + F(rotation.x) + " " + F(rotation.y) + " " + F(rotation.z) + " " + F(rotation.w) + "\t" + F(vector3.x) + " " + F(vector3.y) + " " + F(vector3.z));
		}
		Directory.CreateDirectory(Root);
		string text = Path.Combine(Root, "copy-" + Safe(name) + ".txt");
		File.WriteAllText(text, stringBuilder.ToString());
		string text2 = string.Join(", ", list2.GroupBy(((string prefab, ZDO zdo) x) => x.prefab).OrderByDescending((IGrouping<string, (string prefab, ZDO zdo)> g) => g.Count()).Take(10)
			.Select((IGrouping<string, (string prefab, ZDO zdo)> g) => g.Key + " x" + g.Count()));
		t.AddString("Saved " + list2.Count + " objects to " + text + ": " + text2 + ((sortedDictionary.Count > 0) ? ("  (left out: creatures, items, plants, trees: " + sortedDictionary.Values.Sum() + ")") : ""));
		static string F(float v)
		{
			return v.ToString("0.###", CultureInfo.InvariantCulture);
		}
	}

	private static void Paste(Terminal t, string name, float distance)
	{
		if (name == "clear")
		{
			foreach (GameObject item in Pasted)
			{
				if ((bool)item)
				{
					UnityEngine.Object.Destroy(item);
				}
			}
			t.AddString("Removed " + Pasted.Count + " pasted copies.");
			Pasted.Clear();
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || !ZNetScene.instance)
		{
			t.AddString("Enter a world first.");
			return;
		}
		string text = Path.Combine(Root, "copy-" + Safe(name) + ".txt");
		if (!File.Exists(text))
		{
			t.AddString("No " + text + " (it copyarea first).");
			return;
		}
		CultureInfo ci = CultureInfo.InvariantCulture;
		Vector3 forward = localPlayer.transform.forward;
		forward.y = 0f;
		forward.Normalize();
		Vector3 vector = localPlayer.transform.position + forward * distance;
		vector.y = ZoneSystem.instance.GetGroundHeight(vector);
		GameObject gameObject = new GameObject("RnR paste " + name);
		gameObject.transform.position = vector;
		gameObject.transform.rotation = Quaternion.LookRotation(-forward);
		int num = 0;
		int num2 = 0;
		HashSet<string> hashSet = new HashSet<string>();
		ZNetView.m_forceDisableInit = true;
		try
		{
			string[] array = File.ReadAllLines(text);
			foreach (string text2 in array)
			{
				if (text2.Length == 0 || text2[0] == '#')
				{
					continue;
				}
				string[] array2 = text2.Split('\t');
				if (array2.Length >= 5)
				{
					GameObject prefab = ZNetScene.instance.GetPrefab(array2[0]);
					if (prefab == null)
					{
						num2++;
						hashSet.Add(array2[0]);
						continue;
					}
					float[] array3 = N(array2[1]);
					float[] array4 = N(array2[2]);
					float[] array5 = N(array2[3]);
					GameObject gameObject2 = UnityEngine.Object.Instantiate(prefab, gameObject.transform, worldPositionStays: false);
					gameObject2.transform.localPosition = new Vector3(array3[0], array3[1], array3[2]);
					gameObject2.transform.localRotation = new Quaternion(array4[0], array4[1], array4[2], array4[3]);
					gameObject2.transform.localScale = new Vector3(array5[0], array5[1], array5[2]);
					num++;
				}
			}
		}
		finally
		{
			ZNetView.m_forceDisableInit = false;
		}
		WearNTear[] componentsInChildren = gameObject.GetComponentsInChildren<WearNTear>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		Destructible[] componentsInChildren2 = gameObject.GetComponentsInChildren<Destructible>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
		}
		Piece[] componentsInChildren3 = gameObject.GetComponentsInChildren<Piece>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren3[i]);
		}
		ZNetView[] componentsInChildren4 = gameObject.GetComponentsInChildren<ZNetView>(includeInactive: true);
		for (int i = 0; i < componentsInChildren4.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren4[i]);
		}
		Bounds? bounds = null;
		Renderer[] componentsInChildren5 = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren5)
		{
			if (renderer is ParticleSystemRenderer)
			{
				continue;
			}
			Bounds bounds2 = MeshBounds(renderer);
			if (!(bounds2.size.sqrMagnitude <= 0f))
			{
				if (!bounds.HasValue)
				{
					bounds = bounds2;
					continue;
				}
				Bounds value = bounds.Value;
				value.Encapsulate(bounds2);
				bounds = value;
			}
		}
		if (bounds.HasValue)
		{
			gameObject.transform.position += Vector3.up * (vector.y - bounds.Value.min.y + 0.02f);
		}
		Pasted.Add(gameObject);
		t.AddString("Pasted " + name + ": " + num + " parts, " + distance.ToString("0") + " m in front of you" + ((num2 > 0) ? ("; unknown prefabs left out: " + string.Join(", ", hashSet)) : "") + ".  it paste clear removes it.");
		float[] N(string s)
		{
			return (from x in s.Split(' ')
				select float.Parse(x, ci)).ToArray();
		}
	}

	private static void Screen(Terminal t, float seconds)
	{
		string text = Path.Combine(Root, "screen-" + DateTime.Now.ToString("HHmmss") + ".png");
		Directory.CreateDirectory(Root);
		RootsModule.Host.StartCoroutine(Shoot(text, seconds));
		t.AddString("Screenshot in " + seconds.ToString("0") + " s: close the console and open what you want to see. File: " + text);
	}

	private static IEnumerator Shoot(string file, float seconds)
	{
		yield return new WaitForSeconds(seconds);
		yield return new WaitForEndOfFrame();
		Texture2D texture2D = new Texture2D(UnityEngine.Screen.width, UnityEngine.Screen.height, TextureFormat.RGB24, mipChain: false);
		texture2D.ReadPixels(new Rect(0f, 0f, texture2D.width, texture2D.height), 0, 0);
		texture2D.Apply();
		File.WriteAllBytes(file, texture2D.EncodeToPNG());
		UnityEngine.Object.Destroy(texture2D);
		RootsModule.Log("Screenshot saved: " + file);
	}
}
