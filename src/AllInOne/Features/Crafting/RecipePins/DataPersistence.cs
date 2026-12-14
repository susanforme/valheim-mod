// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx;

namespace AllInOne.RecipePins;

internal class DataPersistence
{
	public void SavePins()
	{
		try
		{
			PinModule instance = PinModule.Instance;
			if (!PinModule.Enabled || instance == null || !instance.IsPinDataLoaded)
			{
				DebugLogger.Warning("Save refused - the pins in memory are not the current character's loaded pins, or the mod is disabled");
				return;
			}
			string savePath = GetSavePath();
			if (string.IsNullOrEmpty(savePath))
			{
				DebugLogger.Warning("Cannot save - save path is invalid");
				return;
			}
			RecipeManager recipeManager = PinModule.Instance?.RecipeMgr;
			if (recipeManager == null)
			{
				DebugLogger.Warning("Cannot save - RecipeMgr is null");
				return;
			}
			List<string> list = new List<string>();
			HashSet<string> hashSet = new HashSet<string>();
			foreach (string item in recipeManager.PinnedRecipeOrder)
			{
				int value3;
				if (!hashSet.Add(item))
				{
					DebugLogger.Warning("Skipping duplicate pin order entry while saving: " + item);
				}
				else if (item.StartsWith("GROUP:"))
				{
					string text = item.Substring(6);
					if (!recipeManager.PinGroups.TryGetValue(text, out var value))
					{
						continue;
					}
					List<string> list2 = new List<string>();
					foreach (string memberRecipeKey in value.MemberRecipeKeys)
					{
						int value2;
						int num = ((!value.MemberCounts.TryGetValue(memberRecipeKey, out value2)) ? 1 : value2);
						list2.Add($"{EscapeSaveValue(memberRecipeKey)}:{num}");
					}
					string text2 = string.Join(",", list2);
					list.Add("GROUP:" + EscapeSaveValue(text) + "|" + text2);
					DebugLogger.Verbose($"Saved group: {text} with {value.MemberRecipeKeys.Count} members");
				}
				else if (recipeManager.PinnedRecipes.TryGetValue(item, out value3))
				{
					list.Add($"{EscapeSaveValue(item)}:{value3}");
				}
			}
			if (SaveFileMatches(savePath, list))
			{
				DebugLogger.Log($"Save skipped - {list.Count} entries unchanged on disk: {savePath}");
				return;
			}
			WriteAllLinesAtomically(savePath, list);
			int count = recipeManager.PinGroups.Count;
			DebugLogger.Log(string.Format("Saved {0} entries ({1} pins, {2} groups) to: {3}", new object[4]
			{
				list.Count,
				list.Count - count,
				count,
				savePath
			}));
		}
		catch (Exception ex)
		{
			DebugLogger.Error("Failed to save pins", ex);
		}
	}

	public bool LoadPins()
	{
		string savePath = GetSavePath(importLegacy: true);
		if (string.IsNullOrEmpty(savePath))
		{
			DebugLogger.Warning("Cannot load - save path is invalid");
			return false;
		}
		RecipeManager recipeManager = PinModule.Instance?.RecipeMgr;
		if (recipeManager == null)
		{
			DebugLogger.Warning("Cannot load - RecipeMgr is null");
			return false;
		}
		if (!File.Exists(savePath))
		{
			DebugLogger.Log("No save file found at: " + savePath);
			return true;
		}
		try
		{
			string[] array = File.ReadAllLines(savePath);
			Dictionary<string, int> dictionary = new Dictionary<string, int>();
			Dictionary<string, PinGroupData> dictionary2 = new Dictionary<string, PinGroupData>();
			List<string> list = new List<string>();
			HashSet<string> hashSet = new HashSet<string>();
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			string[] array2 = array;
			foreach (string text in array2)
			{
				if (string.IsNullOrWhiteSpace(text))
				{
					continue;
				}
				if (text.StartsWith("GROUP:"))
				{
					string text2 = text.Substring(6);
					int num4 = FindGroupSeparator(text2);
					if (num4 > 0 && num4 < text2.Length - 1)
					{
						string text3 = UnescapeSaveValue(text2.Substring(0, num4).Trim());
						string[] array3 = text2.Substring(num4 + 1).Trim().Split(new char[1] { ',' });
						if (!string.IsNullOrEmpty(text3) && array3.Length >= 2)
						{
							PinGroupData pinGroupData = new PinGroupData
							{
								GroupName = text3
							};
							string[] array4 = array3;
							for (int j = 0; j < array4.Length; j++)
							{
								string text4 = array4[j].Trim();
								if (string.IsNullOrEmpty(text4))
								{
									continue;
								}
								int num5 = text4.LastIndexOf(':');
								if (num5 > 0 && num5 < text4.Length - 1)
								{
									string text5 = UnescapeSaveValue(text4.Substring(0, num5));
									int result = 1;
									int.TryParse(text4.Substring(num5 + 1), out result);
									if (result < 1)
									{
										result = 1;
									}
									pinGroupData.MemberRecipeKeys.Add(text5);
									pinGroupData.MemberCounts[text5] = result;
								}
								else
								{
									string text6 = UnescapeSaveValue(text4);
									pinGroupData.MemberRecipeKeys.Add(text6);
									pinGroupData.MemberCounts[text6] = 1;
								}
							}
							if (pinGroupData.MemberRecipeKeys.Count >= 2)
							{
								string item = "GROUP:" + text3;
								if (!hashSet.Add(item))
								{
									DebugLogger.Warning("Duplicate group entry in save file, keeping first order position and latest data: " + text3);
									num3++;
								}
								else
								{
									list.Add(item);
								}
								dictionary2[text3] = pinGroupData;
								num2++;
								DebugLogger.Verbose($"Loaded group: {text3} with {pinGroupData.MemberRecipeKeys.Count} members");
							}
							else
							{
								DebugLogger.Warning("Group '" + text3 + "' has less than 2 members, skipping");
								num3++;
							}
						}
						else
						{
							DebugLogger.Warning("Invalid group format: " + text);
							num3++;
						}
					}
					else
					{
						DebugLogger.Warning("Invalid group line (missing pipe): " + text);
						num3++;
					}
					continue;
				}
				int num6 = text.LastIndexOf(':');
				if (num6 > 0 && num6 < text.Length - 1)
				{
					string text7 = UnescapeSaveValue(text.Substring(0, num6).Trim());
					if (int.TryParse(text.Substring(num6 + 1).Trim(), out var result2))
					{
						if (!hashSet.Add(text7))
						{
							DebugLogger.Warning("Duplicate pin entry in save file, keeping first order position and latest count: " + text7);
							num3++;
						}
						else
						{
							list.Add(text7);
						}
						dictionary[text7] = result2;
						num++;
					}
					else
					{
						DebugLogger.Warning("Invalid count value in save file: " + text);
						num3++;
					}
				}
				else
				{
					string text8 = UnescapeSaveValue(text.Trim());
					if (!hashSet.Add(text8))
					{
						DebugLogger.Warning("Duplicate legacy pin entry in save file, keeping first order position and latest count: " + text8);
						num3++;
					}
					else
					{
						list.Add(text8);
					}
					dictionary[text8] = 1;
					num++;
				}
			}
			recipeManager.PinnedRecipes.Clear();
			recipeManager.PinGroups.Clear();
			recipeManager.PinnedRecipeOrder.Clear();
			foreach (KeyValuePair<string, int> item2 in dictionary)
			{
				recipeManager.PinnedRecipes[item2.Key] = item2.Value;
			}
			foreach (KeyValuePair<string, PinGroupData> item3 in dictionary2)
			{
				recipeManager.PinGroups[item3.Key] = item3.Value;
			}
			recipeManager.PinnedRecipeOrder.AddRange(list);
			// Old characters may have used a higher display limit. Keep every imported project.
			DebugLogger.Log(string.Format("Loaded {0} pins and {1} groups from: {2} (Errors: {3})", new object[4] { num, num2, savePath, num3 }));
			return true;
		}
		catch (Exception ex)
		{
			DebugLogger.Error("Failed to load pins", ex);
			return false;
		}
	}

	private static bool SaveFileMatches(string savePath, List<string> lines)
	{
		try
		{
			if (!File.Exists(savePath))
			{
				return false;
			}
			string[] array = File.ReadAllLines(savePath);
			if (array.Length != lines.Count)
			{
				return false;
			}
			for (int i = 0; i < array.Length; i++)
			{
				if (!string.Equals(array[i], lines[i], StringComparison.Ordinal))
				{
					return false;
				}
			}
			return true;
		}
		catch (Exception ex)
		{
			DebugLogger.Warning("Could not compare the save with the file on disk, writing it: " + ex.Message);
			return false;
		}
	}

	private void WriteAllLinesAtomically(string savePath, List<string> lines)
	{
		string? directoryName = Path.GetDirectoryName(savePath);
		if (string.IsNullOrEmpty(directoryName))
		{
			throw new IOException("Invalid save directory for path: " + savePath);
		}
		string fileName = Path.GetFileName(savePath);
		string text = Path.Combine(directoryName, $"{fileName}.{Guid.NewGuid():N}.tmp");
		string destinationBackupFileName = savePath + ".bak";
		try
		{
			File.WriteAllLines(text, lines);
			if (File.Exists(savePath))
			{
				File.Replace(text, savePath, destinationBackupFileName, ignoreMetadataErrors: true);
			}
			else
			{
				File.Move(text, savePath);
			}
		}
		catch
		{
			try
			{
				if (File.Exists(text))
				{
					File.Delete(text);
				}
			}
			catch (Exception ex)
			{
				DebugLogger.Warning("Failed to delete temp save file '" + text + "': " + ex.Message);
			}
			throw;
		}
	}

	private static int FindGroupSeparator(string groupContent)
	{
		int num = groupContent.LastIndexOf('|');
		if (num >= 0)
		{
			return num;
		}
		return -1;
	}

	private static string EscapeSaveValue(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return string.Empty;
		}
		return value.Replace("%", "%25").Replace("|", "%7C").Replace(",", "%2C")
			.Replace("\r", "%0D")
			.Replace("\n", "%0A");
	}

	private static string UnescapeSaveValue(string value)
	{
		if (string.IsNullOrEmpty(value) || value.IndexOf('%') < 0)
		{
			return value;
		}
		StringBuilder stringBuilder = new StringBuilder(value.Length);
		for (int i = 0; i < value.Length; i++)
		{
			if (value[i] == '%' && i + 2 < value.Length && IsHexDigit(value[i + 1]) && IsHexDigit(value[i + 2]))
			{
				string value2 = value.Substring(i + 1, 2);
				stringBuilder.Append((char)Convert.ToInt32(value2, 16));
				i += 2;
			}
			else
			{
				stringBuilder.Append(value[i]);
			}
		}
		return stringBuilder.ToString();
	}

	private static bool IsHexDigit(char c)
	{
		if ((c < '0' || c > '9') && (c < 'a' || c > 'f'))
		{
			if (c >= 'A')
			{
				return c <= 'F';
			}
			return false;
		}
		return true;
	}

	private string GetSavePath(bool importLegacy = false)
	{
		var player = Player.m_localPlayer;
		if (!player || player.GetPlayerID() == 0) return null;
		try
		{
			var directory = Path.Combine(Paths.ConfigPath, AllInOnePlugin.PluginName, "RecipePins");
			Directory.CreateDirectory(directory);
			var path = Path.Combine(directory, player.GetPlayerID() + ".txt");
			if (importLegacy && !File.Exists(path))
			{
				var name = player.GetPlayerName();
				foreach (var invalid in Path.GetInvalidFileNameChars()) name = name.Replace(invalid, '_');
				var legacy = Path.Combine(Paths.ConfigPath, "RecipePinner_Data", name + ".txt");
				if (File.Exists(legacy)) File.Copy(legacy, path, overwrite: false);
			}
			return path;
		}
		catch (Exception error)
		{
			DebugLogger.Error(Loc.T("DataPersistence.Could_not_open_recipe_pin_file"), error);
			return null;
		}
	}
}
