using System.Collections.Generic;
using System.IO;
using System.Linq;
using Jotunn.Entities;
using UnityEngine;

namespace VNEI.Logic;

public class IconExport : ConsoleCommand
{
	public override string Name => "vnei_export_icons";

	public override string Help => Loc.T("IconExport.Exports_icons");

	public override void Run(string[] args)
	{
		if (!Plugin.Active) return;
		List<Item> source = (from tuple in Indexing.GetActiveItems()
			where tuple.Value.IsKnown && (!Plugin.useBlacklist.Value || !tuple.Value.isOnBlacklist)
			select tuple.Value).ToList();
		Log.LogInfo("Exporting icons into " + ExportPaths.GetExportLocation("", "icons"));
		foreach (IGrouping<string, Item> item in from item in source
			group item by item.GetModName())
		{
			if (args.Length >= 1 && !args[0].Split(new char[1] { ',' }).Contains(item.Key))
			{
				continue;
			}
			Log.LogInfo($"Exporting {item.Count()} icons for {item.Key}");
			foreach (Item item2 in item)
			{
				SaveIcon(item2);
			}
		}
	}

	private static void SaveIcon(Item item)
	{
		if (!item.prefab)
		{
			return;
		}
		Sprite icon = item.GetIcon();
		if (!icon)
		{
			Log.LogWarning("No icon for " + item.internalName);
			return;
		}
		string fileName = Path.GetInvalidFileNameChars().Aggregate(item.internalName + ".png", (string current, char c) => current.Replace(c, '_'));
		string text = Path.GetInvalidFileNameChars().Aggregate(item.GetModName(), (string current, char c) => current.Replace(c, '_'));
		if (text == ".." || text == ".") text = "_";
		string exportLocation = ExportPaths.GetExportLocation(fileName, "icons", text);
		int width = icon.texture.width;
		int height = icon.texture.height;
		var texture = new Texture2D((int)icon.rect.width, (int)icon.rect.height);
		var previous = RenderTexture.active;
		var temporary = RenderTexture.GetTemporary(width, height);
		try
		{
			Graphics.Blit(icon.texture, temporary);
			RenderTexture.active = temporary;
			var origin = icon.textureRect.position - icon.textureRectOffset;
			texture.ReadPixels(new Rect((int)origin.x, (int)origin.y, texture.width, texture.height), 0, 0);
			texture.Apply();
			File.WriteAllBytes(exportLocation, AllInOne.UiImages.EncodeToPNG(texture));
		}
		finally
		{
			RenderTexture.active = previous;
			RenderTexture.ReleaseTemporary(temporary);
			Object.Destroy(texture);
		}
	}
}
