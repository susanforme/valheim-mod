using System.Collections.Generic;
using System.IO;
using BepInEx;

namespace VNEI.Logic;

public class FavouritesSave
{
	public const string favouritesFileName = "Anonymous.AllInOne.Encyclopedia.favourites.txt";

	public static string GetFavouritesFilePath()
	{
		return Path.Combine(Paths.ConfigPath, favouritesFileName);
	}

	public static void Load()
	{
		string favouritesFilePath = GetFavouritesFilePath();
		if (!File.Exists(favouritesFilePath))
			favouritesFilePath = Path.Combine(Paths.ConfigPath, "com.maxsch.valheim.vnei.favourites.txt");
		if (!File.Exists(favouritesFilePath)) return;
		using StreamReader streamReader = File.OpenText(favouritesFilePath);
		while (!streamReader.EndOfStream)
		{
			string text = streamReader.ReadLine();
			if (!string.IsNullOrEmpty(text))
			{
				Item item = Indexing.GetItem(text);
				if (item != null)
				{
					item.isFavorite = true;
				}
			}
		}
	}

	public static void Save()
	{
		using StreamWriter streamWriter = File.CreateText(GetFavouritesFilePath());
		foreach (KeyValuePair<string, Item> activeItem in Indexing.GetActiveItems())
		{
			if (activeItem.Value.isFavorite)
			{
				streamWriter.WriteLine(activeItem.Value.internalName);
			}
		}
	}
}
