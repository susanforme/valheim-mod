// Adapted from Azumatt AAA_Crafting 2.1.12. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AzuAntiArthriticCrafting.Compatibility.AzuCraftyBoxes;
using AzuAntiArthriticCrafting.Compatibility.CraftFromContainers;
using AzuAntiArthriticCrafting.Compatibility.OdinsCraftyBoxes;
using AzuAntiArthriticCrafting.Compatibility.TillValhalla;
using AzuAntiArthriticCrafting.Patches;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AzuAntiArthriticCrafting.Utilities
{
	public class AssetLoadTracker
	{
		private static readonly Dictionary<string, string> PrefabToBundleMapping = new Dictionary<string, string>();

		private static readonly Dictionary<string, Assembly> BundleToAssemblyMapping = new Dictionary<string, Assembly>();

		internal static void MapPrefabsToBundles()
		{
			foreach (AssetBundle allLoadedAssetBundle in AssetBundle.GetAllLoadedAssetBundles())
			{
				foreach (string item in from name in allLoadedAssetBundle.GetAllAssetNames()
					where name.EndsWith(".prefab")
					select name)
				{
					string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(item);
					PrefabToBundleMapping[fileNameWithoutExtension] = allLoadedAssetBundle.name;

				}
			}
		}

		internal static void MapBundlesToAssemblies()
		{
			List<Assembly> list = Chainloader.PluginInfos.Where(pair => pair.Value.Instance != null).Select((KeyValuePair<string, PluginInfo> keyValuePair) => keyValuePair.Value.Instance.GetType().Assembly).ToList();
			foreach (string bundleName in PrefabToBundleMapping.Values.Distinct())
			{
				foreach (Assembly item in list)
				{
					try
					{
						if (item.GetManifestResourceNames().Any((string resourceName) => resourceName.EndsWith(bundleName)))
						{
							BundleToAssemblyMapping[bundleName] = item;
							break;
						}
					}
					catch (Exception arg)
					{
						BatchCraftSettings.Log.LogError($"Error while getting manifest resource names for assembly {item.GetName().Name}: {arg}");
					}
				}
			}
		}

		public static Assembly? GetAssemblyForPrefab(string prefabName)
		{
			if (PrefabToBundleMapping.TryGetValue(prefabName, out string value) && BundleToAssemblyMapping.TryGetValue(value, out Assembly value2))
			{
				return value2;
			}
			return null;
		}

		public static string GetBundleForPrefab(string prefabName)
		{
			if (!PrefabToBundleMapping.TryGetValue(prefabName, out string value))
			{
				return "";
			}
			return value;
		}
	}
	public abstract class Utilities
	{

		internal static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();

		public static void AddToUIGroupHandlers(UIGroupHandler newGroup)
		{
			if (!(InventoryGui.instance == null) && !(newGroup == null))
			{
				UIGroupHandler[] uiGroups = InventoryGui.instance.m_uiGroups;
				UIGroupHandler[] array = new UIGroupHandler[uiGroups.Length + 1];
				Array.Copy(uiGroups, array, uiGroups.Length);
				array[uiGroups.Length] = newGroup;
				InventoryGui.instance.m_uiGroups = array;
			}
		}

		public static void AddCompToRequirement(Transform elementRoot, Piece.Requirement requirement)
		{
			NoCostReqHandler component = elementRoot.GetComponent<NoCostReqHandler>();
			if (component == null)
			{
				component = elementRoot.gameObject.AddComponent<NoCostReqHandler>();
				component.m_requirement = requirement;
			}
			else
			{
				component.m_requirement = requirement;
			}
		}

		public static bool OnItemBreak(ItemDrop.ItemData? containerItem)
		{
			AAACraft.Cancel();
			return true;
		}

		internal static void UpdateRequirementLabelsRandy(Transform elementRoot, Piece.Requirement req, int quality)
		{

			TextMeshProUGUI component = elementRoot.transform.Find("res_amount").GetComponent<TextMeshProUGUI>();
			int availableItems = GetAvailableItems(req.m_resItem.m_itemData.m_shared.m_name);
			int num = req.GetAmount(quality) * AAACraft.SelectedAmount;
			ConfigEntry<string> entry;
			if (num <= 0)
			{
				InventoryGui.HideRequirement(elementRoot);
			}
			else if (!(BatchCraftSettings.RandyInstance == null) && BatchCraftSettings.RandyInstance.Config.TryGetEntry("General", "Inventory Amount Format", out entry) && !string.IsNullOrWhiteSpace(entry.Value))
			{
				string text = string.Format(entry.Value, availableItems);
				if (BatchCraftSettings.RandyInstance.Config.TryGetEntry("General", "Inventory Amount Color", out ConfigEntry<string> entry2) && !string.IsNullOrWhiteSpace(entry2.Value))
				{
					text = "<color=" + entry2.Value + ">" + text + "</color>";
				}
				component.text = $"{num} {text}";
				if (availableItems < num)
				{
					component.color = (((double)Mathf.Sin(Time.time * 10f) > 0.0) ? Color.red : Color.white);
				}
				else
				{
					component.color = Color.white;
				}
			}
		}

		public static int GetAvailableItems(string itemName)
		{
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer == null)
			{
				return 0;
			}
			int num = 0;
			if (BatchCraftSettings.CfcLoaded)
			{
				num = GetItemsInCloseContainers(itemName);
			}
			if (localPlayer.NoCostCheat())
			{
				return 999;
			}
			int num2 = localPlayer.GetInventory().CountItems(itemName);
			return num2 + ((!AllInOne.CraftFromContainers.Enabled && AzuCraftyBoxes.AcbExtra > 0) ? (AzuCraftyBoxes.AcbExtra - num2) : num);
		}

		public static int GetItemsInCloseContainers(string itemName)
		{
			int num = 0;
			if (AllInOne.CraftFromContainers.Enabled)
			{
				if (!AllInOne.CraftFromContainers.AllowByKey()) return 0;
				return AllInOne.CraftFromContainers.GetNearbyContainers(Player.m_localPlayer.transform.position)
					.Sum(container => AllInOne.CraftFromContainers.GetPullAmount(container.GetInventory(), itemName, int.MaxValue));
			}
			if (CFCPlugin.IsLoaded())
			{
				ConfigEntry<bool> configEntry = CFCPlugin.ModEnabled();
				if (configEntry != null && configEntry.Value)
				{
					num += BepInExPlugin.GetNearbyContainers(Player.m_localPlayer.transform.position).Sum((Container c) => c.GetInventory().CountItems(itemName));
				}
			}
			if (CraftyBoxesPlugin.IsLoaded() && CraftyBoxesPlugin.ModEnabled().Value)
			{
				num += CraftyBoxes.GetNearbyContainers(Player.m_localPlayer.transform.position).Sum((Container c) => c.GetInventory().CountItems(itemName));
			}
			if (TillValhallaPlugin.IsLoaded() && TillValhallaPlugin.CFCEnabled().Value && TillValhallaPlugin.GetCraftingRange().Value > 0)
			{
				num += TillValhalla.GetNearbyChests(Player.m_localPlayer.gameObject, Math.Min(50, Math.Max(1, TillValhallaPlugin.GetCraftingRange().Value))).Sum((Container c) => c.GetInventory().CountItems(itemName));
			}
			return num + AzuCraftyBoxes.AcbExtra;
		}

		public static void CreatePaginator(InventoryGui inventoryGui)
		{
			GameObject gameObject = null;
			GameObject gameObject2 = null;
			PaginatorPatches.CraftingWindowPaginator = UnityEngine.Object.Instantiate(BatchCraftSettings.Asset?.LoadAsset<GameObject>("Pagination_Horizontal"), inventoryGui.m_crafting.transform);
			if (PaginatorPatches.CraftingWindowPaginator != null)
			{
				PaginatorPatches.CraftingWindowPaginator.GetComponent<RectTransform>().localPosition = new Vector2(-290f, -120f);
				PaginatorPatches.CraftingWindowInputField = PaginatorPatches.CraftingWindowPaginator.GetComponentInChildren<TMP_InputField>();
				if (PaginatorPatches.CraftingWindowInputField.placeholder is TMP_Text placeholder)
					placeholder.text = Localization.instance.Localize("$aaa_search_placeholder");
				PaginatorPatches.CraftingWindowInputField.fontAsset = ((gameObject == null) ? inventoryGui.m_craftButton.transform.Find("Text").GetComponentInChildren<TextMeshProUGUI>().font : TMP_FontAsset.CreateFontAsset(gameObject2.transform.Find("Placeholder").GetComponent<Text>().font));
				AddToUIGroupHandlers(PaginatorPatches.CraftingWindowInputField.gameObject.AddComponent<UIGroupHandler>());
				PaginatorPatches.CraftingWindowInputField.onValueChanged.AddListener(delegate
				{
					if (InventoryGui.instance.m_animator.GetBool(PaginatorPatches.Visible))
					{
						PaginatorPatches.CraftingWindowPage = 1;
						inventoryGui.UpdateCraftingPanel(false);
					}
				});
				PaginatorPatches.MaxPageText = PaginatorPatches.CraftingWindowPaginator.transform.Find("Pagination/Page").GetComponent<TextMeshProUGUI>();
				PaginatorPatches.MaxPageText.font = ((gameObject == null) ? inventoryGui.m_craftButton.transform.Find("Text").GetComponentInChildren<TextMeshProUGUI>().font : gameObject.transform.Find("Label").GetComponentInChildren<TextMeshProUGUI>().font);
				PaginatorPatches.CraftingWindowPaginator.transform.Find("Pagination/PageNext").GetComponent<Image>().enabled = true;
				PaginatorPatches.CraftingWindowPaginator.transform.Find("Pagination/PageNext").GetComponent<Image>().sprite = ((gameObject == null) ? inventoryGui.m_craftButton.GetComponent<Image>().sprite : gameObject.GetComponentInChildren<Image>().sprite);
				PaginatorPatches.CraftingWindowPaginator.transform.Find("Pagination/PageNext").GetComponent<Image>().type = Image.Type.Tiled;
				PaginatorPatches.CraftingWindowPaginator.transform.Find("Pagination/PagePrevious").GetComponent<Image>().enabled = true;
				PaginatorPatches.CraftingWindowPaginator.transform.Find("Pagination/PagePrevious").GetComponent<Image>().sprite = ((gameObject == null) ? inventoryGui.m_craftButton.GetComponent<Image>().sprite : null);
				PaginatorPatches.CraftingWindowPaginator.transform.Find("Pagination/PagePrevious").GetComponent<Image>().type = Image.Type.Tiled;
				Utils.FindChild(PaginatorPatches.CraftingWindowPaginator.transform.Find("Pagination/PageNext"), "Image").gameObject.SetActive(value: true);
				Utils.FindChild(PaginatorPatches.CraftingWindowPaginator.transform.Find("Pagination/PagePrevious"), "Image").gameObject.SetActive(value: true);
				PaginatorPatches.CraftingWindowPaginator.transform.Find("Pagination/PagePrevious").GetComponent<Button>().onClick.AddListener(delegate
				{
					if (PaginatorPatches.CraftingWindowPage > 1)
					{
						RecipeListPerfCache.PageFlipOnly = true;
						PaginatorPatches.CraftingWindowPage--;
						inventoryGui.UpdateCraftingPanel(false);
					}
				});
				PaginatorPatches.CraftingWindowPaginator.transform.Find("Pagination/PageFirst").GetComponent<Button>().onClick.AddListener(delegate
				{
					RecipeListPerfCache.PageFlipOnly = true;
					PaginatorPatches.CraftingWindowPage = 1;
					inventoryGui.UpdateCraftingPanel(false);
				});
				PaginatorPatches.CraftingWindowPaginator.transform.Find("Pagination/PageNext").GetComponent<Button>().onClick.AddListener(delegate
				{
					if (PaginatorPatches.CraftingWindowPage < GetMaxPage())
					{
						RecipeListPerfCache.PageFlipOnly = true;
						PaginatorPatches.CraftingWindowPage++;
						inventoryGui.UpdateCraftingPanel(false);
					}
				});
				PaginatorPatches.CraftingWindowPaginator.transform.Find("Pagination/PageLast").GetComponent<Button>().onClick.AddListener(delegate
				{
					RecipeListPerfCache.PageFlipOnly = true;
					PaginatorPatches.CraftingWindowPage = GetMaxPage();
					inventoryGui.UpdateCraftingPanel(false);
				});
			}
			else
			{
				BatchCraftSettings.Log.LogError("PaginatorPatches.CraftingWindowPaginator is null");
			}
		}

		internal static void OnFilterChanged()
		{
			RecipeListPerfCache.Invalidate();
			PaginatorPatches.CraftingWindowPage = 1;
			InventoryGui.instance?.UpdateCraftingPanel(false);
		}

		internal static int GetPerPage()
		{
			return BatchCraftSettings.Paginator.IsOn() ? RecipeListFixer.PerPage : int.MaxValue;
		}

		internal static int GetMaxPage()
		{
			int recipesCount = PaginatorPatches.InventoryGuiUpdateRecipeListPatch.RecipesCount;
			int perPage = GetPerPage();
			return Math.Max(1, (int)Math.Ceiling((double)recipesCount / Math.Max(1, perPage)));
		}

		internal static Vector2 StringToVector2(string s)
		{
			if (string.IsNullOrEmpty(s))
			{
				throw new ArgumentException("AAA_Crafting Recipe Tracker Position Input string is null or empty.");
			}
			string[] array = s.Substring(1, s.Length - 2).Split(new char[1] { ',' });
			if (array.Length != 2)
			{
				throw new FormatException("AAA_Crafting Recipe Tracker Position Input string was not in a correct format.");
			}
			return new Vector2(float.Parse(array[0]), float.Parse(array[1]));
		}

		public static Sprite FindSpriteByName(string spriteName)
		{
			if (SpriteCache.TryGetValue(spriteName, out Sprite value))
			{
				return value;
			}
			Sprite[] array = Resources.FindObjectsOfTypeAll<Sprite>();
			foreach (Sprite sprite in array)
			{
				if (sprite.name.Equals(spriteName, StringComparison.OrdinalIgnoreCase))
				{
					SpriteCache[spriteName] = sprite;
					return sprite;
				}
			}
			SpriteCache[spriteName] = null;
			return null;
		}

		internal static bool TryGetVariantFromRecipeName(string recipeName, out int variant)
		{
			variant = 0;
			if (string.IsNullOrEmpty(recipeName))
			{
				return false;
			}
			int num = recipeName.LastIndexOf("_var", StringComparison.Ordinal);
			if (num < 0)
			{
				return false;
			}
			int num2 = num + "_var".Length;
			if (num2 >= recipeName.Length)
			{
				return false;
			}
			string text = recipeName.Substring(num2);
			int i;
			for (i = 0; i < text.Length && char.IsDigit(text[i]); i++)
			{
			}
			if (i == 0)
			{
				return false;
			}
			text = text.Substring(0, i);
			if (!int.TryParse(text, out variant))
			{
				return false;
			}
			return true;
		}

		public static int CalculateMaxCraftAmount()
		{
			int num = 999;
			Recipe recipe = InventoryGui.instance.m_selectedRecipe.Recipe;
			if (recipe != null)
			{
				num = int.MaxValue;
				Piece.Requirement[] resources = recipe.m_resources;
				foreach (Piece.Requirement requirement in resources)
				{
					if (requirement == null || requirement.m_resItem == null)
					{
						continue;
					}
					string text = requirement.m_resItem.m_itemData?.m_shared?.m_name;
					if (!string.IsNullOrEmpty(text))
					{
						int availableItems = GetAvailableItems(text);
						int amount = requirement.m_amount;
						if (amount > 0)
						{
							num = Mathf.Min(num, availableItems / amount);
						}
					}
				}
			}
			return Mathf.Clamp(num, 1, 999);
		}

		public static void SetGrid()
		{
			if (InventoryGui.instance == null || InventoryGui.instance.m_crafting == null)
			{
				return;
			}
			Transform transform = InventoryGui.instance.m_recipeElementPrefab.transform;
			if (BatchCraftSettings.VanillaLike.IsOn())
			{
				Transform transform2 = transform.Find("name");
				if (transform2 != null)
				{
					transform2.gameObject.SetActive(value: true);
				}
				RectTransform rectTransform = transform.Find("icon") as RectTransform;
				if (rectTransform != null)
				{
					rectTransform.anchorMin = new Vector2(0f, 0.5f);
					rectTransform.anchorMax = new Vector2(0f, 0.5f);
					rectTransform.pivot = new Vector2(0f, 0.5f);
					rectTransform.anchoredPosition = new Vector2(3f, 0f);
					rectTransform.sizeDelta = new Vector2(35f, 35f);
				}
				RecipeListFixer.CellSize = new Vector2(273f, 40f);
				RecipeListFixer.Spacing = new Vector2(5f, 5f);
				RecipeListFixer.Columns = 1;
				RecipeListFixer.PerPage = 9;
			}
			else
			{
				(Vector2, Vector2, int, int, int, int) gridPreset = BatchCraftSettings.GetGridPreset(BatchCraftSettings.GridSizeOption.Value);
				RecipeListFixer.CellSize = gridPreset.Item1;
				RecipeListFixer.Spacing = gridPreset.Item2;
				RecipeListFixer.Columns = gridPreset.Item3;
				RecipeListFixer.PerPage = gridPreset.Item4;
				RectTransform rectTransform2 = transform.Find("icon") as RectTransform;
				if (rectTransform2 != null)
				{
					rectTransform2.anchorMin = new Vector2(0.5f, 0.5f);
					rectTransform2.anchorMax = new Vector2(0.5f, 0.5f);
					rectTransform2.pivot = new Vector2(0.5f, 0.5f);
					rectTransform2.anchoredPosition = Vector2.zero;
					rectTransform2.sizeDelta = new Vector2(gridPreset.Item5, gridPreset.Item5);
				}
				string[] array = new string[2] { "bkg", "selected" };
				foreach (string n in array)
				{
					RectTransform rectTransform3 = transform.Find(n) as RectTransform;
					if (!(rectTransform3 == null))
					{
						rectTransform3.anchorMin = Vector2.zero;
						rectTransform3.anchorMax = Vector2.one;
						rectTransform3.offsetMin = Vector2.zero;
						rectTransform3.offsetMax = Vector2.zero;
					}
				}
				Transform transform3 = transform.Find("name");
				if (transform3 != null)
				{
					transform3.gameObject.SetActive(value: false);
				}
			}
			if (!PaginatorPatches.CraftingWindowPaginator) return;
			PaginatorPatches.CraftingWindowPaginator.transform.Find("Pagination/PagePrevious").GetComponent<Button>().onClick.Invoke();
			RecipeListFixer.FixRecipeList(InventoryGui.instance);
			PaginatorPatches.CraftingWindowPaginator.transform.Find("Pagination/PageNext").GetComponent<Button>().onClick.Invoke();
		}
	}
}
