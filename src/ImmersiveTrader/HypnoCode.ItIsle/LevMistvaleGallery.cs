using System;
using System.Collections.Generic;
using System.IO;

namespace HypnoCode.ItIsle;

internal static class LevMistvaleGallery
{
	private static readonly HashSet<string> GalleryRecords = LoadGalleryRecords();

	private static HashSet<string> LoadGalleryRecords()
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		using Stream stream = typeof(LevMistvaleGallery).Assembly.GetManifestResourceStream("ImmersiveTrader.Dens.mistvale-gallery-records.txt");
		using StreamReader streamReader = new StreamReader(stream);
		string item;
		while ((item = streamReader.ReadLine()) != null)
		{
			hashSet.Add(item);
		}
		return hashSet;
	}

	internal static string Clean(string template)
	{
		string[] array = template.Split('\n');
		if (!Array.Exists(array, (string line) => line.TrimEnd('\r') == "seed;101399"))
		{
			return template;
		}
		string[] array2 = Array.FindAll(array, (string line) => !GalleryRecords.Contains(line.TrimEnd('\r')));
		if (array2.Length != array.Length)
		{
			return string.Join("\n", array2);
		}
		return template;
	}
}
