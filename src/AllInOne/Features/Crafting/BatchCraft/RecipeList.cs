// Adapted from Azumatt AAA_Crafting 2.1.12. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using AzuAntiArthriticCrafting.Handlers;
using AzuAntiArthriticCrafting.Patches.Filtering;
using AzuAntiArthriticCrafting.RecipeTracking.Favoriting;
using AzuAntiArthriticCrafting.Utilities;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AzuAntiArthriticCrafting.Patches
{
	public class DescriptionExpander
	{
		[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
		[HarmonyAfter(new string[] { "org.bepinex.plugins.jewelcrafting" })]
		[HarmonyPriority(700)]
		public static class InventoryGuiUpdateRecipePatch
		{
			public static void Postfix(InventoryGui __instance)
			{
				TMP_Text recipeDesc = __instance.m_recipeDecription;
				if (recipeDesc == null)
				{
					return;
				}
				bool flag = recipeDesc.GetComponent<ContentSizeFitter>() != null;
				if (!__instance.m_itemCraftType.gameObject.activeInHierarchy)
				{
					__instance.m_itemCraftType.text = "";
				}
				if (flag && (__instance.m_itemCraftType.text.Length <= 0 || !__instance.m_itemCraftType.gameObject.activeInHierarchy))
				{
					GameObject scrollViewGameObject = DescriptionExpander.scrollViewGameObject;
					if (!(scrollViewGameObject == null) && scrollViewGameObject.TryGetComponent<RectTransform>(out var component))
					{
						component.anchorMin = new Vector2(0f, 1.05f);
					}
					return;
				}
				if (flag)
				{
					int length = __instance.m_itemCraftType.text.Length;
					if (length > 0 && length < 50 && __instance.m_itemCraftType.gameObject.activeInHierarchy)
					{
						GameObject scrollViewGameObject2 = DescriptionExpander.scrollViewGameObject;
						if (!(scrollViewGameObject2 == null) && scrollViewGameObject2.TryGetComponent<RectTransform>(out var component2))
						{
							component2.anchorMin = new Vector2(0f, 1.15f);
						}
						return;
					}
				}
				if (flag && __instance.m_itemCraftType.text.Length >= 50 && __instance.m_itemCraftType.gameObject.activeInHierarchy)
				{
					GameObject scrollViewGameObject3 = DescriptionExpander.scrollViewGameObject;
					if (!(scrollViewGameObject3 == null) && scrollViewGameObject3.TryGetComponent<RectTransform>(out var component3))
					{
						component3.anchorMin = new Vector2(0f, 1.25f);
					}
				}
				else
				{
					recipeDesc.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
					RecipeDescTweaks(ref recipeDesc);
					GameObject scrollRectGo = GenScrollView(ref __instance);
					RectTransform vrt = GenViewPort(ref scrollRectGo, ref recipeDesc);
					ScrollRect scrollRect = GenScrollRect(ref scrollRectGo, ref recipeDesc, ref vrt);
					GenScrollBar(ref __instance, ref scrollRectGo, ref scrollRect);
				}
			}
		}

		private static GameObject scrollViewGameObject;

		private static RectTransform? scrollViewGameObjectRt;

		private static GameObject viewport;

		internal static ScrollRect? scrollRect;

		internal static void RecipeDescTweaks(ref TMP_Text? recipeDesc)
		{
			if (recipeDesc != null)
			{
				recipeDesc.enableAutoSizing = true;
				recipeDesc.rectTransform.anchorMin = new Vector2(0f, 1f);
				recipeDesc.rectTransform.anchorMax = new Vector2(1f, 1f);
				recipeDesc.rectTransform.pivot = new Vector2(0f, 1f);
				recipeDesc.textWrappingMode = TextWrappingModes.Normal;
				recipeDesc.rectTransform.anchoredPosition = new Vector2(4f, 4f);
				recipeDesc.raycastTarget = false;
			}
		}

		internal static GameObject GenScrollView(ref InventoryGui __instance)
		{
			scrollViewGameObject = new GameObject("RecipeExpansionScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
			scrollViewGameObject.transform.SetParent(__instance.m_recipeDecription.transform.parent, worldPositionStays: false);
			scrollViewGameObject.transform.SetSiblingIndex(0);
			scrollViewGameObjectRt = scrollViewGameObject.transform as RectTransform;
			if (scrollViewGameObjectRt != null)
			{
				scrollViewGameObjectRt.anchorMin = new Vector2(0f, 1f);
				scrollViewGameObjectRt.anchorMax = new Vector2(0f, 1f);
				scrollViewGameObjectRt.pivot = new Vector2(0f, 1f);
				scrollViewGameObjectRt.anchoredPosition = new Vector2(11f, -45f);
				scrollViewGameObjectRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 240f);
				scrollViewGameObjectRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 325f);
				scrollViewGameObjectRt.anchorMin = new Vector2(0f, 1.21f);
			}
			scrollViewGameObject.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.2f);
			return scrollViewGameObject;
		}

		internal static RectTransform GenViewPort(ref GameObject scrollRectGo, ref TMP_Text? recipeDesc)
		{
			viewport = new GameObject("RecipeExpansionViewport", typeof(RectTransform), typeof(RectMask2D));
			viewport.transform.SetParent(scrollRectGo.transform, worldPositionStays: false);
			RectTransform rectTransform = viewport.transform as RectTransform;
			rectTransform.anchorMin = new Vector2(0f, 0f);
			rectTransform.anchorMax = new Vector2(1f, 1f);
			rectTransform.sizeDelta = new Vector2(0f, 0f);
			recipeDesc?.transform.SetParent(rectTransform, worldPositionStays: false);
			return rectTransform;
		}

		internal static ScrollRect GenScrollRect(ref GameObject scrollRectGo, ref TMP_Text? recipeDesc, ref RectTransform vrt)
		{
			scrollRect = scrollRectGo.GetComponent<ScrollRect>();
			scrollRect.viewport = vrt;
			scrollRect.content = recipeDesc?.rectTransform;
			scrollRect.horizontal = false;
			scrollRect.vertical = true;
			scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
			scrollRect.scrollSensitivity = 800f;
			scrollRect.inertia = true;
			scrollRect.movementType = ScrollRect.MovementType.Clamped;
			scrollRect.onValueChanged.RemoveAllListeners();
			return scrollRect;
		}

		internal static void GenScrollBar(ref InventoryGui __instance, ref GameObject scrollRectGo, ref ScrollRect scrollRect)
		{
			Scrollbar scrollbar = UnityEngine.Object.Instantiate(__instance.m_trophyListScroll, scrollRectGo.transform);
			scrollbar.name = "RecipeExpansionScrollbar";
			RectTransform rectTransform = scrollbar.transform as RectTransform;
			if (rectTransform != null)
			{
				RectTransform component = __instance.m_recipeListScroll.GetComponent<RectTransform>();
				if (component != null)
				{
					rectTransform.anchorMin = component.anchorMin;
					rectTransform.anchorMax = component.anchorMax;
					rectTransform.pivot = component.pivot;
					rectTransform.anchoredPosition = component.anchoredPosition;
					rectTransform.sizeDelta = component.sizeDelta;
				}
			}
			scrollbar.size = 0.4f;
			scrollRect.verticalScrollbar = scrollbar;
		}
	}
	internal static class RecipeListFixer
	{
		internal static Vector2 CellSize = GetInitialCellSize();

		internal static Vector2 Spacing = GetInitialSpacing();

		internal static int Columns = GetInitialColumns();

		internal static int PerPage = GetInitialPerPage();

		private static Vector2 GetInitialCellSize()
		{
			if (BatchCraftSettings.VanillaLike.IsOn())
			{
				return new Vector2(273f, 40f);
			}
			return BatchCraftSettings.GetGridPreset(BatchCraftSettings.GridSizeOption.Value).CellSize;
		}

		private static Vector2 GetInitialSpacing()
		{
			if (BatchCraftSettings.VanillaLike.IsOn())
			{
				return new Vector2(5f, 5f);
			}
			return BatchCraftSettings.GetGridPreset(BatchCraftSettings.GridSizeOption.Value).Spacing;
		}

		private static int GetInitialColumns()
		{
			if (BatchCraftSettings.VanillaLike.IsOn())
			{
				return 1;
			}
			return BatchCraftSettings.GetGridPreset(BatchCraftSettings.GridSizeOption.Value).Columns;
		}

		private static int GetInitialPerPage()
		{
			if (BatchCraftSettings.VanillaLike.IsOn())
			{
				return 9;
			}
			return BatchCraftSettings.GetGridPreset(BatchCraftSettings.GridSizeOption.Value).PerPage;
		}

		public static void FixRecipeList(InventoryGui gui)
		{
			if (!gui || !gui.m_crafting || !gui.m_recipeListRoot)
			{
				return;
			}
			RectTransform recipeListRoot = gui.m_recipeListRoot;
			RectTransform rectTransform = recipeListRoot.parent as RectTransform;
			RectTransform rectTransform2 = (rectTransform ? (rectTransform.parent as RectTransform) : null);
			Scrollbar recipeListScroll = gui.m_recipeListScroll;
			if ((bool)recipeListScroll)
			{
				Image[] componentsInChildren = recipeListScroll.gameObject.GetComponentsInChildren<Image>();
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].enabled = false;
				}
			}
			if ((bool)rectTransform2 && (bool)rectTransform && (bool)recipeListRoot)
			{
				StretchWithPadding(rectTransform, 0f, -30f, 0f, 0f);
				PinTopLeft(recipeListRoot);
				GridLayoutGroup obj = recipeListRoot.GetComponent<GridLayoutGroup>() ?? recipeListRoot.gameObject.AddComponent<GridLayoutGroup>();
				obj.cellSize = CellSize;
				obj.spacing = Spacing;
				obj.startAxis = GridLayoutGroup.Axis.Horizontal;
				obj.childAlignment = TextAnchor.UpperLeft;
				obj.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
				obj.constraintCount = Columns;
				ContentSizeFitter obj2 = recipeListRoot.GetComponent<ContentSizeFitter>() ?? recipeListRoot.gameObject.AddComponent<ContentSizeFitter>();
				obj2.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
				obj2.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
				ScrollRect obj3 = rectTransform.GetComponent<ScrollRect>() ?? rectTransform.gameObject.AddComponent<ScrollRect>();
				obj3.viewport = rectTransform;
				obj3.content = recipeListRoot;
				obj3.horizontal = false;
				obj3.vertical = true;
				obj3.movementType = ScrollRect.MovementType.Clamped;
				obj3.inertia = true;
				obj3.elasticity = 0.1f;
				obj3.scrollSensitivity = 25f;
				obj3.verticalScrollbar = recipeListScroll;
				obj3.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
				obj3.verticalScrollbarSpacing = 0f;
				LayoutRebuilder.ForceRebuildLayoutImmediate(recipeListRoot);
				LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform);
				obj3.normalizedPosition = new Vector2(0f, 1f);
			}
		}

		private static bool ContentFits(RectTransform viewport, RectTransform content)
		{
			float height = viewport.rect.height;
			return LayoutUtility.GetPreferredHeight(content) <= height + 0.5f;
		}

		private static void Stretch(RectTransform rt)
		{
			if ((bool)rt)
			{
				rt.anchorMin = Vector2.zero;
				rt.anchorMax = Vector2.one;
				rt.offsetMin = Vector2.zero;
				rt.offsetMax = Vector2.zero;
				rt.pivot = new Vector2(0.5f, 0.5f);
			}
		}

		private static void StretchWithPadding(RectTransform rt, float left, float right, float bottom, float top)
		{
			if ((bool)rt)
			{
				rt.anchorMin = Vector2.zero;
				rt.anchorMax = Vector2.one;
				rt.pivot = new Vector2(0.5f, 0.5f);
				rt.offsetMin = new Vector2(left, bottom);
				rt.offsetMax = new Vector2(0f - right, 0f - top);
			}
		}

		private static void PinTopLeft(RectTransform rt)
		{
			if ((bool)rt)
			{
				rt.anchorMin = new Vector2(0f, 1f);
				rt.anchorMax = new Vector2(0f, 1f);
				rt.pivot = new Vector2(0f, 1f);
			}
		}
	}
	public static class PaginatorPatches
	{
		[HarmonyPatch(typeof(InventoryGui), "UpdateCraftingPanel")]
		private static class InventoryGuiUpdateCraftingPanelKeepSelectionPatch
		{
			private static void Prefix(InventoryGui __instance, out (bool crafting, int variant) __state)
			{
				_keepSelection = null;
				__state = (crafting: __instance.m_craftTimer >= 0f, variant: __instance.m_selectedVariant);
			}

			private static void Postfix(InventoryGui __instance, (bool crafting, int variant) __state)
			{
				if (!__state.crafting)
				{
					return;
				}
				InventoryGui.RecipeDataPair? keepSelection = _keepSelection;
				if (!keepSelection.HasValue)
				{
					return;
				}
				InventoryGui.RecipeDataPair valueOrDefault = keepSelection.GetValueOrDefault();
				InventoryGui.RecipeDataPair selectedRecipe = __instance.m_selectedRecipe;
				if (selectedRecipe.Recipe == valueOrDefault.Recipe && selectedRecipe.ItemData == valueOrDefault.ItemData)
				{
					return;
				}
				__instance.m_selectedRecipe = valueOrDefault;
				__instance.m_selectedVariant = __state.variant;
				foreach (InventoryGui.RecipeDataPair availableRecipe in __instance.m_availableRecipes)
				{
					availableRecipe.InterfaceElement.transform.Find("selected").gameObject.SetActive(availableRecipe.Recipe == valueOrDefault.Recipe && availableRecipe.ItemData == valueOrDefault.ItemData);
				}
			}
		}

		[HarmonyPatch(typeof(InventoryGui), "Awake")]
		[HarmonyAfter(new string[] { "randyknapp.mods.auga" })]
		private static class InventoryGuiAwakePatch
		{
			[HarmonyPriority(0)]
			private static void Postfix(InventoryGui __instance)
			{
				AzuAntiArthriticCrafting.Utilities.Utilities.CreatePaginator(__instance);
				if (BatchCraftSettings.Paginator.IsOff() && CraftingWindowPaginator != null)
				{
					CraftingWindowPaginator.gameObject.SetActive(value: false);
				}
				RecipeListFixer.FixRecipeList(__instance);
				AdvancedFiltersOverlay.Init(__instance);
			}
		}

		[HarmonyPatch(typeof(Menu), "IsVisible")]
		private static class MenuIsVisiblePatch
		{
			private static void Postfix(ref bool __result)
			{
				if (!(CraftingWindowPaginator == null))
				{
					__result |= CraftingWindowInputField != null && CraftingWindowInputField.isFocused;
				}
			}
		}

		[HarmonyPatch(typeof(InventoryGui), "UpdateRecipeList")]
		internal static class InventoryGui_RemoveVanillaSorting_CodeMatcher
		{
			public static void NoopSortNoArgs<T>(List<T> list)
			{
			}

			public static void NoopSortWithComparison<T>(List<T> list, Comparison<T> comparison)
			{
			}

			[HarmonyTranspiler]
			private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator il)
			{
				List<CodeInstruction> list = new List<CodeInstruction>(instructions);
				MethodInfo operand = AccessTools.Method(typeof(InventoryGui), "InCraftTab");
				FieldInfo objB = AccessTools.Field(typeof(InventoryGui), "m_recipeListRoot");
				MethodInfo objB2 = AccessTools.Method(typeof(RectTransform), "SetSizeWithCurrentAnchors");
				int num = -1;
				for (int i = 0; i + 2 < list.Count; i++)
				{
					if (list[i].opcode == OpCodes.Ldc_I4_0 && (list[i + 1].opcode == OpCodes.Stloc_S || list[i + 1].opcode == OpCodes.Stloc_0 || list[i + 1].opcode == OpCodes.Stloc_1 || list[i + 1].opcode == OpCodes.Stloc_2 || list[i + 1].opcode == OpCodes.Stloc_3) && (list[i + 2].opcode == OpCodes.Br || list[i + 2].opcode == OpCodes.Br_S))
					{
						num = i;
						break;
					}
				}
				int num2 = -1;
				for (int j = 0; j + 4 < list.Count; j++)
				{
					if (list[j].opcode == OpCodes.Ldarg_0 && list[j + 1].opcode == OpCodes.Ldfld && object.Equals(list[j + 1].operand, objB) && (list[j + 2].opcode == OpCodes.Ldc_I4_1 || list[j + 2].opcode == OpCodes.Ldc_I4_0) && (list[j + 4].opcode == OpCodes.Call || list[j + 4].opcode == OpCodes.Callvirt) && object.Equals(list[j + 4].operand, objB2))
					{
						num2 = j;
						break;
					}
				}
				if (num >= 0 && num2 >= 0)
				{
					Label label = il.DefineLabel();
					CodeInstruction codeInstruction = list[num2];
					if (codeInstruction.labels == null)
					{
						codeInstruction.labels = new List<Label>();
					}
					list[num2].labels.Add(label);
					List<CodeInstruction> collection = new List<CodeInstruction>
					{
						new CodeInstruction(OpCodes.Ldarg_0),
						new CodeInstruction(OpCodes.Call, operand),
						new CodeInstruction(OpCodes.Brtrue, label)
					};
					list.InsertRange(num, collection);
				}
				Type type = AccessTools.Inner(typeof(InventoryGui), "RecipeDataPair");
				if (type != null)
				{
					Type type2 = typeof(List<>).MakeGenericType(type);
					Type type3 = typeof(Comparison<>).MakeGenericType(type);
					MethodInfo methodInfo = AccessTools.Method(type2, "Sort", Type.EmptyTypes);
					MethodInfo methodInfo2 = AccessTools.Method(type2, "Sort", new Type[1] { type3 });
					MethodInfo operand2 = AccessTools.Method(typeof(InventoryGui_RemoveVanillaSorting_CodeMatcher), "NoopSortNoArgs").MakeGenericMethod(type);
					MethodInfo operand3 = AccessTools.Method(typeof(InventoryGui_RemoveVanillaSorting_CodeMatcher), "NoopSortWithComparison").MakeGenericMethod(type);
					for (int k = 0; k < list.Count; k++)
					{
						CodeInstruction codeInstruction2 = list[k];
						if ((codeInstruction2.opcode == OpCodes.Callvirt || codeInstruction2.opcode == OpCodes.Call) && codeInstruction2.operand is MethodInfo methodInfo3)
						{
							if (methodInfo3 == methodInfo)
							{
								codeInstruction2.opcode = OpCodes.Call;
								codeInstruction2.operand = operand2;
							}
							else if (methodInfo3 == methodInfo2)
							{
								codeInstruction2.opcode = OpCodes.Call;
								codeInstruction2.operand = operand3;
							}
						}
					}
				}
				return list;
			}
		}

		[HarmonyPatch(typeof(InventoryGui), "UpdateRecipeList")]
		[HarmonyWrapSafe]
		[HarmonyAfter(new string[] { "randyknapp.mods.auga" })]
		internal static class InventoryGuiUpdateRecipeListPatch
		{
			public static int RecipesCount;

			private static bool CraftTabCanCraft(Recipe r)
			{
				Player localPlayer = Player.m_localPlayer;
				if (!localPlayer)
				{
					return false;
				}
				bool flag = (bool)ZoneSystem.instance && ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost);
				return localPlayer.HaveRequirements(r, discover: false, 1) || flag;
			}

			private static int VariantOf(Recipe r)
			{
				if (!AzuAntiArthriticCrafting.Utilities.Utilities.TryGetVariantFromRecipeName(r?.name ?? string.Empty, out var variant))
				{
					return 0;
				}
				return variant;
			}

			private static void Prefix(InventoryGui __instance, ref List<Recipe> recipes)
			{
				if (CraftingWindowPaginator == null || recipes == null)
				{
					return;
				}
				RectTransform recipeListRoot = __instance.m_recipeListRoot;
				if ((bool)recipeListRoot)
				{
					recipeListRoot.offsetMax = Vector2.zero;
				}
				if (BatchCraftSettings.configNoCostLimitRecipesToStation.IsOn())
				{
					Player localPlayer = Player.m_localPlayer;
					if ((bool)localPlayer && (bool)localPlayer.m_currentStation && (ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost) || localPlayer.NoCostCheat()))
					{
						recipes.RemoveAll((Recipe recipe) => !localPlayer.RequiredCraftingStation(recipe, 1, BatchCraftSettings.configNoCostRespectStationLevel.IsOn()));
					}
				}
				if (!__instance.InCraftTab())
				{
					return;
				}
				if ((bool)__instance.m_selectedRecipe.Recipe && __instance.m_selectedRecipe.ItemData == null)
				{
					_keepSelection = __instance.m_selectedRecipe;
				}
				int num = AzuAntiArthriticCrafting.Utilities.Utilities.GetPerPage();
				if (num < 1)
				{
					num = 13;
				}
				string text = ((CraftingWindowInputField != null && !global::MyLittleUI.CraftFilter.IsCraftingFilterEnabled) ? CraftingWindowInputField.text : string.Empty);
				int count = recipes.Count;
				int max;
				if (RecipeListPerfCache.TryConsumeReuse(text, FavoriteManager.favoritesOnly, count))
				{
					List<Recipe> craftSortedFiltered = RecipeListPerfCache.CraftSortedFiltered;
					RecipesCount = craftSortedFiltered.Count;
					max = Math.Max(1, (int)Math.Ceiling((float)RecipesCount / (float)num));
					CraftingWindowPage = Mathf.Clamp(CraftingWindowPage, 1, max);
					int count2 = (CraftingWindowPage - 1) * num;
					recipes = craftSortedFiltered.Skip(count2).Take(num).ToList();
					return;
				}
				var list = recipes.Select((Recipe r) => new
				{
					R = r,
					Can = CraftTabCanCraft(r),
					Name = Localization.instance.Localize(r.m_item.m_itemData.m_shared.m_name),
					Var = VariantOf(r)
				}).ToList();
				list.Sort((a, b) =>
				{
					int num2 = (b.Can ? 1 : 0).CompareTo(a.Can ? 1 : 0);
					if (num2 != 0)
					{
						return num2;
					}
					num2 = StringComparer.CurrentCultureIgnoreCase.Compare(a.Name, b.Name);
					return (num2 != 0) ? num2 : a.Var.CompareTo(b.Var);
				});
				List<InventoryGui.RecipeDataPair> pairs = list.Select(m => new InventoryGui.RecipeDataPair
				{
					Recipe = m.R,
					CanCraft = m.Can
				}).ToList();
				FilterManager.Apply(ref pairs);
				AdvancedFiltersOverlay.Apply(ref pairs);
				HashSet<Recipe> allowed = new HashSet<Recipe>(pairs.Select((InventoryGui.RecipeDataPair p) => p.Recipe));
				recipes = (from m in list
					where allowed.Contains(m.R)
					select m.R).ToList();
				recipes = pairs.Select((InventoryGui.RecipeDataPair p) => p.Recipe).ToList();
				if (!string.IsNullOrWhiteSpace(text))
				{
					if (text.StartsWith("@", StringComparison.Ordinal))
					{
						string modName = text.Substring(1).ToLowerInvariant();
						recipes = recipes.Where(delegate(Recipe x)
						{
							string text3 = x.m_item?.m_itemData?.m_dropPrefab?.name?.ToLowerInvariant();
							if (text3 == null)
							{
								return false;
							}
							Assembly assemblyForPrefab = AllInOne.CommunityPatch.PackAssets.PrefabOwner(text3);
							return assemblyForPrefab != null && assemblyForPrefab.GetName().Name.ToLowerInvariant().Contains(modName);
						}).ToList();
					}
					else if (text.StartsWith("!", StringComparison.Ordinal))
					{
						string text2 = text.Substring(1).ToLowerInvariant();
						string[] terms = text2.Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
						recipes = recipes.Where(delegate(Recipe x)
						{
							string nm = Localization.instance.Localize(x.m_item?.m_itemData?.m_shared?.m_name ?? "").ToLowerInvariant();
							string reqs = string.Join(" ", x.m_resources?.Select((Piece.Requirement rq) => Localization.instance.Localize(rq?.m_resItem?.m_itemData?.m_shared?.m_name ?? "").ToLowerInvariant()) ?? Enumerable.Empty<string>());
							return terms.All((string t) => nm.Contains(t)) || terms.All((string t) => reqs.Contains(t));
						}).ToList();
					}
					else if (FavoriteManager.favoritesOnly)
					{
						recipes = recipes.Where(FavoriteManager.IsFavorite).ToList();
					}
					else
					{
						string search = text.ToLowerInvariant();
						recipes = recipes.Where(delegate(Recipe x)
						{
							string text3 = Localization.instance.Localize(x.m_item?.m_itemData?.m_shared?.m_name ?? "").ToLowerInvariant();
							string text4 = x.m_item?.GetPrefabName(x.m_item.gameObject.name).ToLowerInvariant() ?? "";
							string text5 = Localization.instance.Localize(x.m_item?.m_itemData?.m_shared?.m_description ?? "").ToLowerInvariant();
							return text3.Contains(search) || text4.Contains(search) || text5.Contains(search);
						}).ToList();
					}
				}
				else if (FavoriteManager.favoritesOnly)
				{
					recipes = recipes.Where(FavoriteManager.IsFavorite).ToList();
				}
				RecipesCount = recipes.Count;
				RecipeListPerfCache.Save(text, FavoriteManager.favoritesOnly, 0, count, recipes.ToList());
				max = Math.Max(1, (int)Math.Ceiling((float)RecipesCount / (float)num));
				CraftingWindowPage = Mathf.Clamp(CraftingWindowPage, 1, max);
				int count3 = (CraftingWindowPage - 1) * num;
				recipes = recipes.Skip(count3).Take(num).ToList();
			}

			private static void Postfix(InventoryGui __instance, ref List<Recipe> recipes)
			{
				if (CraftingWindowPaginator == null)
				{
					return;
				}
				RectTransform recipeListRoot = __instance.m_recipeListRoot;
				if (__instance.InCraftTab())
				{
					MaxPageText.text = Localization.instance.Localize($"$aaa_page {CraftingWindowPage}/{AzuAntiArthriticCrafting.Utilities.Utilities.GetMaxPage()}");
					RecipeListFixer.FixRecipeList(__instance);
					LayoutRebuilder.ForceRebuildLayoutImmediate(recipeListRoot);
					for (int i = 0; i < __instance.m_availableRecipes.Count; i++)
					{
						GameObject interfaceElement = __instance.m_availableRecipes[i].InterfaceElement;
						if (!interfaceElement)
						{
							continue;
						}
						RectTransform obj = (RectTransform)interfaceElement.transform;
						obj.gameObject.SetActive(value: true);
						obj.SetSiblingIndex(i);
						if (obj.TryGetComponent<Button>(out var component))
						{
							Navigation navigation = component.navigation;
							navigation.mode = Navigation.Mode.None;
							component.navigation = navigation;
						}
						Image component2 = interfaceElement.transform.Find("icon").GetComponent<Image>();
						if ((ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost) || (Player.m_localPlayer != null && Player.m_localPlayer.NoCostCheat())) && component2.color == new Color(1f, 0f, 1f, 0f))
						{
							component2.color = Color.white;
						}
						RecipeHoverTooltip obj2 = interfaceElement.GetComponent<RecipeHoverTooltip>() ?? interfaceElement.AddComponent<RecipeHoverTooltip>();
						obj2.m_tooltipPrefab = __instance.m_containerGrid.m_elementPrefab.GetComponent<UITooltip>().m_tooltipPrefab;
						string text = Localization.instance.Localize(__instance.m_availableRecipes[i].Recipe.m_item.m_itemData.m_shared.m_name);
						if (__instance.m_availableRecipes[i].Recipe.m_amount > 1)
						{
							text += $" <size=80%>x{__instance.m_availableRecipes[i].Recipe.m_amount}</size>";
							if (BatchCraftSettings.VanillaLike.IsOff())
							{
								RectTransform rectTransform = interfaceElement.transform.Find("QualityLevel") as RectTransform;
								if ((bool)rectTransform)
								{
									rectTransform.gameObject.SetActive(value: true);
									TextMeshProUGUI textMeshProUGUI = rectTransform.GetComponent<TextMeshProUGUI>();
									if (!textMeshProUGUI)
									{
										textMeshProUGUI = rectTransform.gameObject.AddComponent<TextMeshProUGUI>();
									}
									if (!textMeshProUGUI.font)
									{
										textMeshProUGUI.font = InventoryGui.instance?.m_armor?.font ?? __instance.m_craftButton?.GetComponentInChildren<TextMeshProUGUI>()?.font ?? TMP_Settings.defaultFontAsset ?? Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault();
									}
									textMeshProUGUI.enableAutoSizing = false;
									textMeshProUGUI.fontSize = 12f;
									textMeshProUGUI.alignment = TextAlignmentOptions.Center;
									textMeshProUGUI.raycastTarget = false;
									textMeshProUGUI.text = $"x{__instance.m_availableRecipes[i].Recipe.m_amount}";
									rectTransform.anchoredPosition = new Vector2(-20f, -10f);
									rectTransform.sizeDelta = new Vector2(30f, 15f);
								}
							}
						}
						AzuAntiArthriticCrafting.Utilities.Utilities.TryGetVariantFromRecipeName(__instance.m_availableRecipes[i].Recipe.name, out var variant);
						if (variant > 0)
						{
							text += $" <size=80%><color=#BBBBBB>#{variant}</color></size>";
						}
						obj2.m_text = __instance.m_availableRecipes[i].ItemData?.GetTooltip();
						obj2.m_topic = text;
						Transform transform = interfaceElement.transform.Find("name");
						if ((bool)transform)
						{
							transform.GetComponent<TextMeshProUGUI>().text = text;
						}
					}
					HashSet<Transform> hashSet = new HashSet<Transform>();
					for (int j = 0; j < __instance.m_availableRecipes.Count; j++)
					{
						GameObject interfaceElement2 = __instance.m_availableRecipes[j].InterfaceElement;
						if ((bool)interfaceElement2)
						{
							RectTransform rectTransform2 = (RectTransform)interfaceElement2.transform;
							rectTransform2.gameObject.SetActive(value: true);
							rectTransform2.SetSiblingIndex(j);
							hashSet.Add(rectTransform2);
						}
					}
					for (int k = 0; k < recipeListRoot.childCount; k++)
					{
						Transform child = recipeListRoot.GetChild(k);
						if (!hashSet.Contains(child))
						{
							child.gameObject.SetActive(value: false);
						}
					}
					LayoutRebuilder.ForceRebuildLayoutImmediate(recipeListRoot);
					return;
				}
				List<InventoryGui.RecipeDataPair> availableRecipes = __instance.m_availableRecipes;
				if (availableRecipes == null || availableRecipes.Count == 0)
				{
					MaxPageText.text = Localization.instance.Localize("$aaa_page 1/1");
					return;
				}
				InventoryGui.RecipeDataPair value = availableRecipes[Mathf.Clamp(__instance.GetSelectedRecipeIndex(true), 0, availableRecipes.Count - 1)];
				if (value.Recipe == __instance.m_selectedRecipe.Recipe)
				{
					_keepSelection = value;
				}
				List<InventoryGui.RecipeDataPair> list = new List<InventoryGui.RecipeDataPair>(availableRecipes);
				list.Sort(ComparePairs);
				List<InventoryGui.RecipeDataPair> pairs = list.Select((InventoryGui.RecipeDataPair p) => new InventoryGui.RecipeDataPair
				{
					Recipe = p.Recipe,
					ItemData = p.ItemData,
					CanCraft = p.CanCraft,
					InterfaceElement = p.InterfaceElement
				}).ToList();
				FilterManager.Apply(ref pairs);
				AdvancedFiltersOverlay.Apply(ref pairs);
				list = pairs;
				string text2 = ((CraftingWindowInputField != null && !global::MyLittleUI.CraftFilter.IsCraftingFilterEnabled) ? CraftingWindowInputField.text : string.Empty);
				if (!string.IsNullOrWhiteSpace(text2))
				{
					if (text2.StartsWith("@", StringComparison.Ordinal))
					{
						string modName = text2.Substring(1).ToLowerInvariant();
						list = list.Where(delegate(InventoryGui.RecipeDataPair x)
						{
							string text5 = x.Recipe?.m_item?.m_itemData?.m_dropPrefab?.name?.ToLowerInvariant();
							if (text5 == null)
							{
								return false;
							}
							Assembly assemblyForPrefab = AllInOne.CommunityPatch.PackAssets.PrefabOwner(text5);
							return assemblyForPrefab != null && assemblyForPrefab.GetName().Name.ToLowerInvariant().Contains(modName);
						}).ToList();
					}
					else if (text2.StartsWith("!", StringComparison.Ordinal))
					{
						string text3 = text2.Substring(1).ToLowerInvariant();
						string[] terms = text3.Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
						list = list.Where(delegate(InventoryGui.RecipeDataPair x)
						{
							string name = Localization.instance.Localize(x.Recipe?.m_item?.m_itemData?.m_shared?.m_name ?? "").ToLowerInvariant();
							string reqs = string.Join(" ", x.Recipe?.m_resources?.Select((Piece.Requirement rq) => Localization.instance.Localize(rq?.m_resItem?.m_itemData?.m_shared?.m_name ?? "").ToLowerInvariant()) ?? Enumerable.Empty<string>());
							return terms.All((string t) => name.Contains(t)) || terms.All((string t) => reqs.Contains(t));
						}).ToList();
					}
					else if (FavoriteManager.favoritesOnly)
					{
						list = list.Where((InventoryGui.RecipeDataPair p) => FavoriteManager.IsFavorite(p.Recipe)).ToList();
					}
					else
					{
						string search = text2.ToLowerInvariant();
						list = list.Where(delegate(InventoryGui.RecipeDataPair x)
						{
							string text5 = Localization.instance.Localize(x.Recipe?.m_item?.m_itemData?.m_shared?.m_name ?? "").ToLowerInvariant();
							string text6 = x.Recipe?.m_item?.GetPrefabName(x.Recipe.m_item.gameObject.name).ToLowerInvariant() ?? "";
							string text7 = Localization.instance.Localize(x.Recipe?.m_item?.m_itemData?.m_shared?.m_description ?? "").ToLowerInvariant();
							return text5.Contains(search) || text6.Contains(search) || text7.Contains(search);
						}).ToList();
					}
				}
				else if (FavoriteManager.favoritesOnly)
				{
					list = list.Where((InventoryGui.RecipeDataPair p) => FavoriteManager.IsFavorite(p.Recipe)).ToList();
				}
				RecipesCount = list.Count;
				int num = AzuAntiArthriticCrafting.Utilities.Utilities.GetPerPage();
				if (num < 1)
				{
					num = 13;
				}
				int num2 = Math.Max(1, (int)Math.Ceiling((float)RecipesCount / (float)num));
				if (CraftingWindowPage > num2)
				{
					CraftingWindowPage = num2;
				}
				if (CraftingWindowPage < 1)
				{
					CraftingWindowPage = 1;
				}
				int count = (CraftingWindowPage - 1) * num;
				List<InventoryGui.RecipeDataPair> list2 = list.Skip(count).Take(num).ToList();
				HashSet<GameObject> hashSet2 = new HashSet<GameObject>(list2.Select((InventoryGui.RecipeDataPair p) => p.InterfaceElement));
				for (int num3 = recipeListRoot.childCount - 1; num3 >= 0; num3--)
				{
					GameObject gameObject = recipeListRoot.GetChild(num3).gameObject;
					if (!hashSet2.Contains(gameObject))
					{
						gameObject.SetActive(value: false);
					}
				}
				availableRecipes.Clear();
				availableRecipes.AddRange(list2);
				float recipeListSpace = __instance.m_recipeListSpace;
				for (int num4 = 0; num4 < list2.Count; num4++)
				{
					GameObject interfaceElement3 = list2[num4].InterfaceElement;
					if (!interfaceElement3)
					{
						continue;
					}
					RectTransform obj3 = (RectTransform)interfaceElement3.transform;
					interfaceElement3.SetActive(value: true);
					obj3.SetSiblingIndex(num4);
					obj3.anchoredPosition = new Vector2(0f, (float)num4 * (0f - recipeListSpace));
					string text4 = Localization.instance.Localize(list2[num4].Recipe.m_item.m_itemData.m_shared.m_name);
					if (AzuAntiArthriticCrafting.Utilities.Utilities.TryGetVariantFromRecipeName(list2[num4].Recipe.name, out var variant2) && variant2 > 0)
					{
						text4 += $" <size=75%><color=#BBBBBB>#{variant2}</color></size>";
					}
					Transform transform2 = obj3.Find("name");
					if ((bool)transform2)
					{
						TextMeshProUGUI component3 = transform2.GetComponent<TextMeshProUGUI>();
						if ((bool)component3)
						{
							component3.text = text4;
						}
					}
					Transform transform3 = obj3.Find("QualityLevel");
					if ((bool)transform3 && list2[num4].ItemData != null)
					{
						TMP_Text component4 = transform3.GetComponent<TMP_Text>();
						if ((bool)component4)
						{
							component4.text = list2[num4].ItemData.m_quality.ToString();
						}
					}
					if (obj3.TryGetComponent<Button>(out var component5))
					{
						Navigation navigation2 = component5.navigation;
						if (navigation2.mode != Navigation.Mode.None)
						{
							navigation2.mode = Navigation.Mode.None;
							component5.navigation = navigation2;
						}
					}
					RecipeHoverTooltip recipeHoverTooltip = interfaceElement3.GetComponent<RecipeHoverTooltip>() ?? interfaceElement3.AddComponent<RecipeHoverTooltip>();
					recipeHoverTooltip.m_tooltipPrefab = __instance.m_containerGrid.m_elementPrefab.GetComponent<UITooltip>().m_tooltipPrefab;
					recipeHoverTooltip.m_topic = text4;
					if (list2[num4].ItemData != null)
					{
						recipeHoverTooltip.m_text = list2[num4].ItemData.GetTooltip();
					}
				}
				float size = Mathf.Max(__instance.m_recipeListBaseSize, (float)list2.Count * recipeListSpace);
				recipeListRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size);
				MaxPageText.text = Localization.instance.Localize($"$aaa_page {CraftingWindowPage}/{num2}");
				LayoutRebuilder.ForceRebuildLayoutImmediate(recipeListRoot);
				static int ComparePairs(InventoryGui.RecipeDataPair a, InventoryGui.RecipeDataPair b)
				{
					int num5 = (a.CanCraft ? 1 : 0);
					int num6 = (b.CanCraft ? 1 : 0);
					if (num5 != num6)
					{
						return num6.CompareTo(num5);
					}
					string x = Localization.instance.Localize(a.Recipe?.m_item?.m_itemData?.m_shared?.m_name ?? "");
					string y = Localization.instance.Localize(b.Recipe?.m_item?.m_itemData?.m_shared?.m_name ?? "");
					int num7 = StringComparer.CurrentCultureIgnoreCase.Compare(x, y);
					if (num7 != 0)
					{
						return num7;
					}
					int num8 = VariantOf(a.Recipe);
					int num9 = VariantOf(b.Recipe);
					if (num8 != num9)
					{
						return num8.CompareTo(num9);
					}
					int num10 = ((a.ItemData != null) ? a.ItemData.m_quality : 0);
					int value2 = ((b.ItemData != null) ? b.ItemData.m_quality : 0);
					return num10.CompareTo(value2);
				}
			}
		}

		[HarmonyPatch(typeof(InventoryGui), "Update")]
		[HarmonyAfter(new string[] { "randyknapp.mods.auga" })]
		private static class InventoryGuiUpdatePatch
		{
			private static float _nextAllowedFlipTime;

			private static void Postfix(InventoryGui __instance)
			{
				if (CraftingWindowPaginator == null || !InventoryGui.IsVisible())
				{
					return;
				}
				RectTransform rectTransform = (__instance.m_recipeListRoot ? (__instance.m_recipeListRoot.parent as RectTransform) : null);
				if ((bool)rectTransform && RectTransformUtility.RectangleContainsScreenPoint(rectTransform, Input.mousePosition, null) && rectTransform.gameObject.activeInHierarchy && __instance.m_recipeListRoot.gameObject.activeInHierarchy && !(Time.unscaledTime < _nextAllowedFlipTime))
				{
					float axis = Input.GetAxis("Mouse ScrollWheel");
					if (axis > 0f)
					{
						CraftingWindowPaginator.transform.Find("Pagination/PagePrevious").GetComponent<Button>().onClick.Invoke();
						_nextAllowedFlipTime = Time.unscaledTime + 0.1f;
					}
					else if (axis < 0f)
					{
						CraftingWindowPaginator.transform.Find("Pagination/PageNext").GetComponent<Button>().onClick.Invoke();
						_nextAllowedFlipTime = Time.unscaledTime + 0.1f;
					}
					if (BatchCraftSettings.FavoriteToggle.Value.IsKeyDown())
					{
						FavoriteManager.ToggleFavoritesOnlyMode();
						RecipeListPerfCache.Invalidate();
					}
				}
			}
		}

		[HarmonyPatch(typeof(InventoryGui), "Show")]
		[HarmonyAfter(new string[] { "randyknapp.mods.auga" })]
		private static class InventoryGuiShowPatch
		{
			private static void Prefix()
			{
				if (!(CraftingWindowPaginator == null))
				{
					CraftingWindowPage = 1;
					CraftingWindowInputField.text = "";
				}
			}
		}

		internal static GameObject CraftingWindowPaginator = null;

		internal static int CraftingWindowPage = 1;

		internal static TMP_InputField CraftingWindowInputField = null;

		internal static TextMeshProUGUI MaxPageText = null;

		internal static readonly int Visible = Animator.StringToHash("visible");

		private static InventoryGui.RecipeDataPair? _keepSelection;
	}
	internal static class RecipeListPerfCache
	{
		internal static bool PageFlipOnly;

		internal static List<Recipe> CraftSortedFiltered = new List<Recipe>();

		internal static string LastSearch = "";

		internal static bool LastFavOnly;

		internal static int LastFilterHash;

		internal static int LastInputRecipeCount;

		internal static int GetFilterHash()
		{
			try
			{
				PropertyInfo property = typeof(FilterManager).GetProperty("StateVersion", BindingFlags.Static | BindingFlags.Public);
				PropertyInfo property2 = typeof(AdvancedFiltersOverlay).GetProperty("StateVersion", BindingFlags.Static | BindingFlags.Public);
				int num = ((property != null) ? ((int)property.GetValue(null)) : 0);
				int num2 = ((property2 != null) ? ((int)property2.GetValue(null)) : 0);
				return (num * 397) ^ num2;
			}
			catch
			{
				return 0;
			}
		}

		internal static bool TryConsumeReuse(string search, bool fav, int inputCount)
		{
			if (!PageFlipOnly)
			{
				return false;
			}
			PageFlipOnly = false;
			if (inputCount == LastInputRecipeCount && fav == LastFavOnly)
			{
				return string.Equals(search ?? "", LastSearch ?? "", StringComparison.Ordinal);
			}
			return false;
		}

		internal static void Save(string search, bool fav, int filterHash, int inputCount, List<Recipe> full)
		{
			LastSearch = search ?? "";
			LastFavOnly = fav;
			LastFilterHash = filterHash;
			LastInputRecipeCount = inputCount;
			CraftSortedFiltered = full;
			PageFlipOnly = false;
		}

		internal static void Invalidate()
		{
			CraftSortedFiltered.Clear();
			LastInputRecipeCount = -1;
			PageFlipOnly = false;
		}
	}
}
