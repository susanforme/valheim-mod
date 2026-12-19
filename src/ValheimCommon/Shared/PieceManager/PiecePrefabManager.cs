using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimCommon.PieceManager;

public static class PiecePrefabManager
{
	private static readonly List<GameObject> piecePrefabs;
	private static readonly Dictionary<string, Piece.PieceCategory> PieceCategories;
	private static readonly Dictionary<string, Piece.PieceCategory> OtherPieceCategories;
	private static readonly Dictionary<Piece.PieceCategory, string> VanillaLabels;
	internal static bool CategoryRefreshNeeded;
	private static readonly Dictionary<string, Piece.UsageTagFlags> CustomUsageTags;
	private const int FirstCustomTagBit = 20;
	private const int MaxCustomTags = 11;
	private const string GlobalCustomUsageTagsKey = "PieceManager.GlobalCustomUsageTags.v1";
	static PiecePrefabManager()
	{

		piecePrefabs = new List<GameObject>();
		PieceCategories = new Dictionary<string, Piece.PieceCategory>();
		OtherPieceCategories = new Dictionary<string, Piece.PieceCategory>();
		VanillaLabels = new Dictionary<Piece.PieceCategory, string>();
		CustomUsageTags = new Dictionary<string, Piece.UsageTagFlags>();
		Harmony harmony = new Harmony("org.bepinex.helpers.PieceManager");
		harmony.Patch(AccessTools.DeclaredMethod(typeof(FejdStartup), "Awake"), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(BuildPiece), "Patch_FejdStartup")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(FejdStartup), "Awake"), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(BuildPiece), "KickoffQueuedSnapshots")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ObjectDB), "Awake"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PiecePrefabManager), "Patch_ObjectDBInit")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ObjectDB), "Awake"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(BuildPiece), "Patch_ObjectDBInit")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ObjectDB), "CopyOtherDB"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PiecePrefabManager), "Patch_ObjectDBInit")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ZNet), "Awake"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(AdminSyncing), "AdminStatusSync")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ZNetScene), "Awake"), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PiecePrefabManager), "Patch_ZNetSceneAwake")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ZNetScene), "Awake"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PiecePrefabManager), "RefFixPatch_ZNetSceneAwake")));
		harmony.Patch(AccessTools.Constructor(typeof(ByUsagePieceList), new Type[1] { typeof(string) }), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PiecePrefabManager), nameof(ValheimCommon_AddUsageTags))));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(PieceTable), "UpdateAvailable"), null, null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PiecePrefabManager), "UpdateAvailable_Transpiler")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(PieceTable), "UpdateAvailable"), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PiecePrefabManager), "UpdateAvailable_Prefix")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(Player), "SetPlaceMode"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PiecePrefabManager), "Patch_SetPlaceMode")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(Hud), "Awake"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PiecePrefabManager), "Hud_AwakeCreateTabs")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(Hud), "UpdateBuild"), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PiecePrefabManager), "RepositionCatsIfNeeded")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(Hud), "LateUpdate"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PiecePrefabManager), "RepositionCatsIfNeeded")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(Enum), "GetValues"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PiecePrefabManager), "EnumGetValuesPatch")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(Enum), "GetNames"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PiecePrefabManager), "EnumGetNamesPatch")));
	}

	public static AssetBundle RegisterAssetBundle(string assetBundleFileName, string folderName = "assets") =>
		ItemManager.PrefabManager.RegisterAssetBundle(assetBundleFileName, folderName);

	public static IEnumerable<GameObject> FixRefs(AssetBundle assetBundle)
	{
		return assetBundle.LoadAllAssets<GameObject>();
	}

	public static GameObject RegisterPrefab(string assetBundleFileName, string prefabName, string folderName = "assets")
	{
		return RegisterPrefab(RegisterAssetBundle(assetBundleFileName, folderName), prefabName);
	}

	public static GameObject RegisterPrefab(AssetBundle assets, string prefabName)
	{
		if (assets == null)
		{
			Debug.LogError("Failed to load asset bundle. Please make sure to mark all asset bundles as embedded resources.");
			return null;
		}
		GameObject gameObject = assets.LoadAsset<GameObject>(prefabName);
		if (gameObject == null)
		{
			Debug.LogError("Failed to load prefab " + prefabName + " from asset bundle " + assets.name);
			return null;
		}
		piecePrefabs.Add(gameObject);
		return gameObject;
	}

	public static Sprite RegisterSprite(string assetBundleFileName, string prefabName, string folderName = "assets")
	{
		return RegisterSprite(RegisterAssetBundle(assetBundleFileName, folderName), prefabName);
	}

	public static Sprite RegisterSprite(AssetBundle assets, string prefabName)
	{
		return assets.LoadAsset<Sprite>(prefabName);
	}

	private static void EnumGetValuesPatch(Type enumType, ref Array __result)
	{
		if (!(enumType != typeof(Piece.PieceCategory)) && PieceCategories.Count != 0)
		{
			Piece.PieceCategory[] array = new Piece.PieceCategory[__result.Length + PieceCategories.Count];
			__result.CopyTo(array, 0);
			PieceCategories.Values.CopyTo(array, __result.Length);
			__result = array;
		}
	}

	private static void EnumGetNamesPatch(Type enumType, ref string[] __result)
	{
		if (!(enumType != typeof(Piece.PieceCategory)) && PieceCategories.Count != 0)
		{
			__result = __result.AddRangeToArray(PieceCategories.Keys.ToArray());
		}
	}

	public static Dictionary<Piece.PieceCategory, string> GetPieceCategoriesMap()
	{
		Array values = Enum.GetValues(typeof(Piece.PieceCategory));
		string[] names = Enum.GetNames(typeof(Piece.PieceCategory));
		Dictionary<Piece.PieceCategory, string> dictionary = new Dictionary<Piece.PieceCategory, string>();
		for (int i = 0; i < values.Length; i++)
		{
			dictionary[(Piece.PieceCategory)values.GetValue(i)] = names[i];
		}
		return dictionary;
	}

	public static Piece.PieceCategory GetCategory(string name)
	{
		if (Enum.TryParse<Piece.PieceCategory>(name, ignoreCase: true, out var result))
		{
			return result;
		}
		if (PieceCategories.TryGetValue(name, out result))
		{
			return result;
		}
		if (OtherPieceCategories.TryGetValue(name, out result))
		{
			return result;
		}
		Dictionary<Piece.PieceCategory, string> pieceCategoriesMap = GetPieceCategoriesMap();
		foreach (KeyValuePair<Piece.PieceCategory, string> item in pieceCategoriesMap)
		{
			if (item.Value == name)
			{
				result = item.Key;
				OtherPieceCategories[name] = result;
				return result;
			}
		}
		result = (Piece.PieceCategory)(pieceCategoriesMap.Count - 1);
		PieceCategories[name] = result;
		EnsureCategoryToken(name);
		return result;
	}

	public static Piece.UsageTagFlags GetCustomTag(string name)
	{
		if (CustomUsageTags.TryGetValue(name, out var value))
		{
			return value;
		}
		lock (AppDomain.CurrentDomain)
		{
			Dictionary<string, int> dictionary = AppDomain.CurrentDomain.GetData("PieceManager.GlobalCustomUsageTags.v1") as Dictionary<string, int>;
			if (dictionary == null)
			{
				dictionary = new Dictionary<string, int>();
				AppDomain.CurrentDomain.SetData("PieceManager.GlobalCustomUsageTags.v1", dictionary);
			}
			if (dictionary.TryGetValue(name, out var value2))
			{
				value = (Piece.UsageTagFlags)(1 << value2);
			}
			else
			{
				HashSet<int> hashSet = new HashSet<int>(dictionary.Values);
				int num = -1;
				for (int i = 20; i < 31; i++)
				{
					if (!hashSet.Contains(i))
					{
						num = i;
						break;
					}
				}
				if (num == -1)
				{
					Debug.LogWarning("[PieceManager] Out of custom build menu tags, '" + name + "' won't get one");
					return (Piece.UsageTagFlags)0;
				}
				dictionary[name] = num;
				value = (Piece.UsageTagFlags)(1 << num);
			}
		}
		CustomUsageTags[name] = value;
		if (Localization.m_instance != null)
		{
			EnsureCategoryToken(name);
		}
		return value;
	}

	[HarmonyPostfix]
	private static void ValheimCommon_AddUsageTags(ByUsagePieceList __instance)
	{
		if (CustomUsageTags.Count == 0)
		{
			return;
		}
		FieldInfo fieldInfo = AccessTools.Field(typeof(ByUsagePieceList), "m_usageTags");
		FieldInfo fieldInfo2 = AccessTools.Field(typeof(ByUsagePieceList), "m_usageTagDisplayNames");
		Piece.UsageTagFlags[] tags = (Piece.UsageTagFlags[])fieldInfo.GetValue(__instance);
		string[] array = (string[])fieldInfo2.GetValue(__instance);
		List<KeyValuePair<string, Piece.UsageTagFlags>> list = CustomUsageTags.Where((KeyValuePair<string, Piece.UsageTagFlags> entry) => !tags.Contains(entry.Value)).ToList();
		if (list.Count == 0)
		{
			return;
		}
		int num = tags.Length;
		Array.Resize(ref tags, num + list.Count);
		Array.Resize(ref array, num + list.Count);
		foreach (KeyValuePair<string, Piece.UsageTagFlags> item in list)
		{
			tags[num] = item.Value;
			array[num] = "$" + EnsureCategoryToken(item.Key);
			num++;
		}
		fieldInfo.SetValue(__instance, tags);
		fieldInfo2.SetValue(__instance, array);
	}

	public static void RefreshBuildMenu()
	{
		if ((bool)Hud.instance && (bool)Hud.instance.m_buildUi)
		{
			Hud.instance.m_buildUi.m_availablePieceCount = -1;
		}
	}

	internal static void CreateCategoryTabs()
	{
		if ((bool)Hud.instance && Hud.instance.m_pieceCategoryTabs.Length != 0)
		{
			int num = ModifiedMaxCategory();
			for (int i = Hud.instance.m_pieceCategoryTabs.Length; i < num; i++)
			{
				GameObject item = CreateCategoryTab();
				Hud.instance.m_pieceCategoryTabs = Hud.instance.m_pieceCategoryTabs.AddItem(item).ToArray();
			}
			if ((bool)Player.m_localPlayer && (bool)Player.m_localPlayer.m_buildPieces)
			{
				RepositionCategories(Player.m_localPlayer.m_buildPieces);
				Player.m_localPlayer.UpdateAvailablePiecesList();
			}
		}
	}

	private static GameObject CreateCategoryTab()
	{
		GameObject gameObject = Hud.instance.m_pieceCategoryTabs[0];
		GameObject gameObject2 = UnityEngine.Object.Instantiate(Hud.instance.m_pieceCategoryTabs[0], gameObject.transform.parent);
		gameObject2.SetActive(value: false);
		UIInputHandler orAddComponent = gameObject2.GetOrAddComponent<UIInputHandler>();
		orAddComponent.m_onLeftDown = (Action<UIInputHandler>)Delegate.Combine(orAddComponent.m_onLeftDown, new Action<UIInputHandler>(Hud.instance.OnLeftClickCategory));
		TMP_Text[] componentsInChildren = gameObject2.GetComponentsInChildren<TMP_Text>();
		foreach (TMP_Text obj in componentsInChildren)
		{
			obj.rectTransform.offsetMin = new Vector2(3f, 1f);
			obj.rectTransform.offsetMax = new Vector2(-3f, -1f);
			obj.enableAutoSizing = true;
			obj.fontSizeMin = 12f;
			obj.fontSizeMax = 20f;
			obj.lineSpacing = 0.8f;
			obj.textWrappingMode = TextWrappingModes.Normal;
			obj.overflowMode = TextOverflowModes.Truncate;
		}
		return gameObject2;
	}

	private static int ModifiedMaxCategory()
	{
		return Enum.GetValues(typeof(Piece.PieceCategory)).Length - 1;
	}

	private static int GetMaxCategoryOrDefault()
	{
		try
		{
			return (int)Enum.Parse(typeof(Piece.PieceCategory), "Max");
		}
		catch (ArgumentException)
		{
			Debug.LogWarning("Could not find Piece.PieceCategory.Max, using fallback value 9");
			return 9;
		}
	}

	private static List<CodeInstruction> TranspileMaxCategory(IEnumerable<CodeInstruction> instructions, int maxOffset)
	{
		int num = GetMaxCategoryOrDefault() + maxOffset;
		List<CodeInstruction> list = new List<CodeInstruction>();
		foreach (CodeInstruction instruction in instructions)
		{
			if (instruction.LoadsConstant(num))
			{
				list.Add(new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(PiecePrefabManager), "ModifiedMaxCategory")));
				if (maxOffset != 0)
				{
					list.Add(new CodeInstruction(OpCodes.Ldc_I4, maxOffset));
					list.Add(new CodeInstruction(OpCodes.Add));
				}
			}
			else
			{
				list.Add(instruction);
			}
		}
		return list;
	}

	private static IEnumerable<CodeInstruction> UpdateAvailable_Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		return TranspileMaxCategory(instructions, 0);
	}

	private static HashSet<Piece.PieceCategory> CategoriesInPieceTable(PieceTable pieceTable)
	{
		HashSet<Piece.PieceCategory> hashSet = new HashSet<Piece.PieceCategory>();
		foreach (GameObject item in pieceTable.m_pieces.Where((GameObject pieceFab) => pieceFab != null))
		{
			if (item.TryGetComponent<Piece>(out var component))
			{
				hashSet.Add(component.m_category);
			}
		}
		return hashSet;
	}

	private static void RepositionCatsIfNeeded()
	{
		if (CategoryRefreshNeeded)
		{
			CategoryRefreshNeeded = false;
			CreateCategoryTabs();
			RepositionCats();
		}
	}

	private static void RepositionCats()
	{
		if ((bool)Player.m_localPlayer && (bool)Player.m_localPlayer.m_buildPieces)
		{
			RepositionCategories(Player.m_localPlayer.m_buildPieces);
		}
	}

	private static void RepositionCategories(PieceTable pieceTable)
	{
		if (!Hud.instance || Hud.instance.m_pieceCategoryTabs.Length == 0 || !Hud.instance.m_pieceCategoryTabs[0])
		{
			return;
		}
		RectTransform rectTransform = (RectTransform)Hud.instance.m_pieceCategoryTabs[0].transform;
		RectTransform rectTransform2 = (RectTransform)Hud.instance.m_pieceCategoryRoot.transform;
		RectTransform rectTransform3 = (RectTransform)Hud.instance.m_pieceSelectionWindow.transform;
		if (rectTransform.parent.TryGetComponent<HorizontalLayoutGroup>(out var component))
		{
			UnityEngine.Object.DestroyImmediate(component);
		}
		Vector2 size = rectTransform.rect.size;
		GridLayoutGroup gridLayoutGroup = (rectTransform.parent.TryGetComponent<GridLayoutGroup>(out var component2) ? component2 : rectTransform.parent.gameObject.AddComponent<GridLayoutGroup>());
		gridLayoutGroup.cellSize = size;
		gridLayoutGroup.spacing = new Vector2(0f, 1f);
		gridLayoutGroup.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
		gridLayoutGroup.constraintCount = 5;
		gridLayoutGroup.childAlignment = TextAnchor.MiddleCenter;
		HashSet<Piece.PieceCategory> hashSet = CategoriesInPieceTable(pieceTable);
		UpdatePieceTableCategories(pieceTable, hashSet);
		int num = Mathf.Max((int)(rectTransform2.rect.width / size.x), 1);
		int count = pieceTable.m_categories.Count;
		float x = (0f - size.x) * (float)num / 2f + size.x / 2f;
		float y = (size.y + 1f) * Mathf.Floor((float)(count - 1) / (float)num) + 5f;
		new Vector2(x, y);
		int num2 = Mathf.CeilToInt((float)count / (float)num);
		float num3 = (size.y + 1f) * (float)num2;
		RectTransform component3 = rectTransform.parent.GetComponent<RectTransform>();
		component3.anchoredPosition = new Vector2(component3.anchoredPosition.x, num3 / 2f);
		int num4 = 0;
		for (int i = 0; i < Hud.instance.m_pieceCategoryTabs.Length; i++)
		{
			GameObject gameObject = Hud.instance.m_pieceCategoryTabs[i];
			if (gameObject == null)
			{
				continue;
			}
			if (i >= pieceTable.m_categories.Count)
			{
				gameObject.SetActive(value: false);
				continue;
			}
			Piece.PieceCategory item = pieceTable.m_categories[i];
			string text = pieceTable.m_categoryLabels[i];
			if (hashSet.Contains(item))
			{
				num4++;
			}
			gameObject.GetComponentInChildren<TMP_Text>().text = Localization.instance.Localize(text);
		}
		RectTransform rectTransform4 = (RectTransform)(rectTransform3.Find("Bkg2")?.transform);
		if ((bool)rectTransform4)
		{
			float y2 = (size.y + 1f) * (float)Mathf.Max(0, Mathf.FloorToInt((float)(num4 - 1) / (float)num));
			rectTransform4.offsetMax = new Vector2(rectTransform4.offsetMax.x, y2);
		}
		else
		{
			Debug.LogWarning("RefreshCategories: Could not find background image");
		}
		Hud.instance.GetComponentInParent<Localize>()?.RefreshLocalization();
	}

	private static void UpdatePieceTableCategories(PieceTable pieceTable, HashSet<Piece.PieceCategory> visibleCategories)
	{
		for (int i = 0; i < GetMaxCategoryOrDefault(); i++)
		{
			Piece.PieceCategory pieceCategory = (Piece.PieceCategory)i;
			if (visibleCategories.Contains(pieceCategory) && !pieceTable.m_categories.Contains(pieceCategory))
			{
				pieceTable.m_categories.Add(pieceCategory);
				pieceTable.m_categoryLabels.Add(GetVanillaLabel(pieceCategory));
			}
			if (!visibleCategories.Contains(pieceCategory) && pieceTable.m_categories.Contains(pieceCategory))
			{
				int index = pieceTable.m_categories.IndexOf(pieceCategory);
				pieceTable.m_categories.RemoveAt(index);
				pieceTable.m_categoryLabels.RemoveAt(index);
			}
		}
		foreach (KeyValuePair<string, Piece.PieceCategory> pieceCategory2 in PieceCategories)
		{
			string key = pieceCategory2.Key;
			Piece.PieceCategory value = pieceCategory2.Value;
			if (visibleCategories.Contains(value) && !pieceTable.m_categories.Contains(value))
			{
				pieceTable.m_categories.Add(value);
				pieceTable.m_categoryLabels.Add("$" + GetCategoryToken(key));
			}
			if (visibleCategories.Contains(value) && !pieceTable.m_categoryLabels.Contains("$" + GetCategoryToken(key)))
			{
				pieceTable.m_categoryLabels.Add("$" + GetCategoryToken(key));
			}
			if (!visibleCategories.Contains(value) && pieceTable.m_categories.Contains(value))
			{
				int index2 = pieceTable.m_categories.IndexOf(value);
				pieceTable.m_categories.RemoveAt(index2);
				pieceTable.m_categoryLabels.RemoveAt(index2);
			}
		}
	}

	private static string GetVanillaLabel(Piece.PieceCategory category)
	{
		if (!VanillaLabels.ContainsKey(category))
		{
			SearchVanillaLabels();
		}
		if (!VanillaLabels.TryGetValue(category, out var value))
		{
			return string.Empty;
		}
		return value;
	}

	private static void SearchVanillaLabels()
	{
		PieceTable[] array = Resources.FindObjectsOfTypeAll<PieceTable>();
		foreach (PieceTable pieceTable in array)
		{
			for (int j = 0; j < pieceTable.m_categories.Count; j++)
			{
				Piece.PieceCategory key = pieceTable.m_categories[j];
				if (j < pieceTable.m_categoryLabels.Count && !VanillaLabels.ContainsKey(key) && !string.IsNullOrEmpty(pieceTable.m_categoryLabels[j]))
				{
					VanillaLabels[key] = pieceTable.m_categoryLabels[j];
				}
			}
		}
	}

	private static string EnsureCategoryToken(string name)
	{
		// Category names are configuration IDs. Only use them as labels for untranslated custom categories.
		string token = GetCategoryToken(name);
		if (!Localization.instance.m_translations.ContainsKey(token))
			Localization.instance.AddWord(token, name);
		return token;
	}

	private static string GetCategoryToken(string name)
	{
		char[] endChars = Localization.instance.m_endChars;
		string text = string.Concat(name.ToLowerInvariant().Split(endChars));
		return "piecemanager_cat_" + text;
	}

	private static void Patch_SetPlaceMode(Player __instance)
	{
		if ((bool)__instance.m_buildPieces)
		{
			RepositionCategories(__instance.m_buildPieces);
		}
	}

	private static void UpdateAvailable_Prefix(PieceTable __instance)
	{
		int num = ModifiedMaxCategory();
		while (__instance.m_availablePiecesByCategory.Count < num)
		{
			__instance.m_availablePiecesByCategory.Add(new List<Piece>());
		}
		if (__instance.m_selectedPiece.Length < num)
		{
			Array.Resize(ref __instance.m_selectedPiece, num);
		}
		if (__instance.m_lastSelectedPiece.Length < num)
		{
			Array.Resize(ref __instance.m_lastSelectedPiece, num);
		}
	}

	[HarmonyPriority(200)]
	private static void Hud_AwakeCreateTabs()
	{
		CreateCategoryTabs();
	}

	[HarmonyPriority(700)]
	private static void Patch_ZNetSceneAwake(ZNetScene __instance)
	{
		foreach (GameObject piecePrefab in piecePrefabs)
		{
			if (!__instance.m_prefabs.Contains(piecePrefab))
			{
				__instance.m_prefabs.Add(piecePrefab);
			}
		}
	}

	[HarmonyPriority(700)]
	private static void RefFixPatch_ZNetSceneAwake(ZNetScene __instance)
	{
		foreach (GameObject piecePrefab in piecePrefabs)
		{
			if (__instance.m_prefabs.Contains(piecePrefab) && (bool)piecePrefab.GetComponent<StationExtension>())
			{
				piecePrefab.GetComponent<Piece>().m_isUpgrade = true;
				piecePrefab.GetComponent<StationExtension>().m_connectionPrefab = __instance.GetPrefab("piece_workbench_ext3").GetComponent<StationExtension>().m_connectionPrefab;
				piecePrefab.GetComponent<StationExtension>().m_connectionOffset = __instance.GetPrefab("piece_workbench_ext3").GetComponent<StationExtension>().m_connectionOffset;
			}
		}
	}

	[HarmonyPriority(300)]
	private static void Patch_ObjectDBInit(ObjectDB __instance)
	{
		foreach (BuildPiece registeredPiece in BuildPiece.registeredPieces)
		{
			string[] activeTools = registeredPiece.activeTools;
			foreach (string name in activeTools)
			{
				PieceTable pieceTable = __instance.GetItemPrefab(name)?.GetComponent<ItemDrop>().m_itemData.m_shared.m_buildPieces;
				if ((object)pieceTable != null && !pieceTable.m_pieces.Contains(registeredPiece.Prefab))
				{
					pieceTable.m_pieces.Add(registeredPiece.Prefab);
				}
			}
		}
	}
}
