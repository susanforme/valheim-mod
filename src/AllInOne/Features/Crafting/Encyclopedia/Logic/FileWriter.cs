using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace VNEI.Logic;

public static class FileWriter
{
	private const string FileName = "VNEI.indexed.items";

	private const string MissingType = "missing-type";

	public static void PrintSimpleTextFile(List<Item> items)
	{
		string exportLocation = ExportPaths.GetExportLocation("VNEI.indexed.items.txt");
		Log.LogInfo("Writing indexed items to file " + exportLocation);
		File.WriteAllLines(exportLocation, items.Select((Item item) => item.PrintItem()).ToArray());
	}

	public static void PrintCSVFile(List<Item> items, string separator)
	{
		string exportLocation = ExportPaths.GetExportLocation("VNEI.indexed.items.csv");
		Log.LogInfo("Writing indexed items to file " + exportLocation);
		string text = Item.PrintCSVHeader(separator);
		string[] second = items.Select((Item item) => EncapsulateFields(item.PrintItemCSV(separator), separator)).ToArray();
		File.WriteAllLines(exportLocation, new string[1] { text }.Concat(second).ToArray());
	}

	private static string EncapsulateFields(string csvLine, string separator)
	{
		string[] source = csvLine.Split(new string[1] { separator }, StringSplitOptions.None);
		IEnumerable<string> values = source.Select((string field) => "\"" + field.Replace("\"", "\"\"") + "\"");
		return string.Join(separator, values);
	}

	public static void PrintCLLCItemConfigYaml(List<Item> items, List<string> itemNamesFilterExcluded, List<string> modNamesFilterExcluded, List<string> modNamesFilterInclude)
	{
		string exportLocation = ExportPaths.GetExportLocation("VNEI.indexed.items.yml");
		Log.LogInfo("Writing indexed items to file " + exportLocation);
		Log.LogInfo("Excluding items via match terms '" + string.Join(",", itemNamesFilterExcluded) + "' and mods with names matching '" + string.Join(",", modNamesFilterExcluded) + "'");
		if (modNamesFilterInclude.Count > 0)
		{
			Log.LogInfo("Including items from mods with names matching '" + string.Join(",", modNamesFilterInclude) + "'");
		}
		ISerializer serializer = new SerializerBuilder().WithNamingConvention(CamelCaseNamingConvention.Instance).Build();
		List<(string, string, string)> source = (from item in FilterInvalidItems(items, itemNamesFilterExcluded, modNamesFilterExcluded, modNamesFilterInclude)
			select (item.prefab.TryGetComponent<ItemDrop>(out var component) ? component.m_itemData.m_shared.m_itemType.ToString() : item.itemType.ToString(), internalName: item.internalName, item.GetModName())).ToList();
		Dictionary<string, List<string>> groups = (from @group in source.GroupBy<(string, string, string), string>(delegate((string itemType, string internalName, string modName) item)
			{
				string result;
				if (!(item.modName != string.Empty))
				{
					(result, _, _) = item;
				}
				else
				{
					result = item.itemType + "_" + CleanModName(item.modName);
				}
				return result;
			})
			where @group.Key != "missing-type"
			select @group).ToDictionary((IGrouping<string, (string itemType, string internalName, string modName)> group) => group.Key, (IGrouping<string, (string itemType, string internalName, string modName)> group) => group.Select(((string itemType, string internalName, string modName) groupedItem) => groupedItem.internalName).ToList());
		string contents = serializer.Serialize(new AllGroups(groups));
		File.WriteAllText(exportLocation, contents);
	}

	private static List<Item> FilterInvalidItems(List<Item> items, List<string> itemNamesFilterExcluded, List<string> modNamesFilterExcluded, List<string> modNamesFilterInclude)
	{
		return (from item in items
			where item.prefab != null
			where itemNamesFilterExcluded.All((string filterExclude) => !item.internalName.Contains(filterExclude))
			select item).FilterExcludeMod(modNamesFilterExcluded).FilterIncludeMod(modNamesFilterInclude).ToList();
	}

	private static IEnumerable<Item> FilterExcludeMod(this IEnumerable<Item> items, List<string> modNamesFilterExcluded)
	{
		return items.Where((Item item) => modNamesFilterExcluded.All((string filterExclude) => !item.GetModName().Contains(filterExclude))).ToList();
	}

	private static IEnumerable<Item> FilterIncludeMod(this IEnumerable<Item> items, List<string> modNamesFilterInclude)
	{
		if (modNamesFilterInclude.Count == 0)
		{
			return items;
		}
		return items.Where((Item item) => modNamesFilterInclude.Any((string filterInclude) => item.GetModName().Contains(filterInclude))).ToList();
	}

	private static string CleanModName(string modNameOriginal)
	{
		return Regex.Replace(modNameOriginal, "[^\\w]+", "_");
	}
}
