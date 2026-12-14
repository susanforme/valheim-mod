// Adapted from Azumatt AAA_Crafting 2.1.12. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AzuAntiArthriticCrafting.Compatibility
{
	public class AugaConsts
	{
		public const string augaCrafting = "_GameMain/LoadingGUI/PixelFix/IngameGui/Inventory_screen/root/RightPanel/TabContent/TabContent_Crafting";

		public const string augaCraftingButton = "_GameMain/LoadingGUI/PixelFix/IngameGui/Inventory_screen/root/RightPanel/TabContent/TabContent_Crafting/RightColumn/CraftButton";

		public const string textInputField = "_GameMain/LoadingGUI/PixelFix/IngameGui/AugaTextInput(Clone)/panel/TextField";
	}
	public class Jewelcrafting : ModCompat
	{
		public static Type ClassType()
		{
			return Type.GetType("Jewelcrafting.GemStones+AddSocketAddingTab, Jewelcrafting");
		}

		public static bool TabOpen()
		{
			if (!JewelcraftingBridge.IsLoaded())
			{
				return false;
			}
			Type type = ClassType();
			if (type == null || InventoryGui.instance == null)
			{
				return false;
			}
			try
			{
				return ModCompat.InvokeMethod<bool>(type, null, "TabOpen", Array.Empty<object>());
			}
			catch
			{
				return false;
			}
		}

		public static void ChangeSocketLocation(InventoryGui gui)
		{
			if (!JewelcraftingBridge.IsLoaded() || !(gui.m_crafting.transform.Find("Decription") is RectTransform rectTransform))
			{
				return;
			}
			RectTransform[] array = new RectTransform[10];
			int num = 0;
			for (int i = 0; i < 10; i++)
			{
				array[i] = rectTransform.Find($"Jewelcrafting Socket {i}") as RectTransform;
				if ((bool)array[i] && array[i].gameObject.activeInHierarchy)
				{
					num++;
				}
			}
			bool flag = num > 5;
			float size = (flag ? 26f : 28f) * 0.8f;
			float num2 = (flag ? 30f : 32f);
			float inset = 315f + (flag ? 0f : 0f);
			for (int j = 0; j < 10; j++)
			{
				RectTransform rectTransform2 = array[j];
				if ((bool)rectTransform2)
				{
					rectTransform2.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, inset, size);
					rectTransform2.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 10f + num2 * (float)j, size);
				}
			}
		}

		public static void ChangeSocketButtonLocation(InventoryGui gui)
		{
			if (JewelcraftingBridge.IsLoaded() && gui.m_crafting.transform.Find("Decription") is RectTransform rectTransform && TabOpen() && rectTransform.Find("UPGRADE(Clone)(Clone)") is RectTransform rectTransform2)
			{
				rectTransform2.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, 445f, rectTransform2.rect.height);
				rectTransform2.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 170f, rectTransform2.rect.width);
			}
		}
	}
	public class ModCompat
	{
		protected static T? InvokeMethod<T>(Type type, object instance, string methodName, object[] parameter)
		{
			return (T)(type.GetMethod(methodName)?.Invoke(instance, parameter));
		}

		protected static T? GetField<T>(Type? type, object instance, string fieldName)
		{
			return (T)(type?.GetField(fieldName)?.GetValue(instance));
		}
	}
	internal static class RnR
	{
		internal static bool InRecycleTab() => AllInOne.ReclaimModule.InRecycleTab;
	}
}
namespace AzuAntiArthriticCrafting.Compatibility.TillValhalla
{
	public class TillValhalla : ModCompat
	{
		public static Type ClassType()
		{
			return Type.GetType("TillValhalla.InventoryAssistant, TillValhalla");
		}

		public static List<Container> GetNearbyChests(GameObject target, float range, bool checkWard = true)
		{
			return ModCompat.InvokeMethod<List<Container>>(ClassType(), null, "GetNearbyChests", new object[3] { target, range, checkWard });
		}

		public static List<Container> GetNearbyChestsWithItem(GameObject target, float range, ItemDrop.ItemData itemInfo, bool checkWard = true)
		{
			return ModCompat.InvokeMethod<List<Container>>(ClassType(), null, "GetNearbyChestsWithItem", new object[4] { target, range, itemInfo, checkWard });
		}
	}
	public class TillValhallaPlugin : ModCompat
	{
		internal const string GUID = "kwilson.TillValhalla";

		private static readonly System.Version MinVersion = new System.Version(2, 4, 6);

		private static Type ClassType()
		{
			Type type = Type.GetType("TillValhalla.Configurations.Sections.CraftingStationConfiguration, TillValhalla");
			if (type == null)
			{
				BatchCraftSettings.Log.LogError("TillValhallaPlugin.ClassType() failed to find type");
			}
			return type;
		}

		public static bool IsLoaded()
		{
			if (Chainloader.PluginInfos.ContainsKey("kwilson.TillValhalla"))
			{
				return Chainloader.PluginInfos["kwilson.TillValhalla"].Metadata.Version >= MinVersion;
			}
			return false;
		}

		public static ConfigEntry<bool>? CFCEnabled()
		{
			ConfigEntry<bool>? field = ModCompat.GetField<ConfigEntry<bool>>(ClassType(), null, "craftFromChests");
			if (field == null)
			{
				BatchCraftSettings.Log.LogError("TillValhallaPlugin.CFCEnabled() failed to find config entry");
			}
			return field;
		}

		public static ConfigEntry<int>? GetCraftingRange()
		{
			ConfigEntry<int>? field = ModCompat.GetField<ConfigEntry<int>>(ClassType(), null, "craftFromChestRange");
			if (field == null)
			{
				BatchCraftSettings.Log.LogError("TillValhallaPlugin.GetCraftingRange() failed to find config entry");
			}
			return field;
		}
	}
}
namespace AzuAntiArthriticCrafting.Compatibility.OdinsCraftyBoxes
{
	public class CraftyBoxes : ModCompat
	{
		public static Type ClassType()
		{
			return Type.GetType("CraftyBoxes.Utils.Functions, CraftyBoxes");
		}

		public static List<Container> GetNearbyContainers(Vector3 point)
		{
			return ModCompat.InvokeMethod<List<Container>>(ClassType(), null, "GetNearbyContainers", new object[1] { point });
		}
	}
	public class CraftyBoxesPlugin : ModCompat
	{
		internal const string GUID = "odinplus.qol.OdinsCraftyBoxes";

		private static readonly System.Version MinVersion = new System.Version(1, 0, 8);

		private static Type ClassType()
		{
			return Type.GetType("CraftyBoxes.CraftyBoxesPlugin, CraftyBoxes");
		}

		public static bool IsLoaded()
		{
			if (Chainloader.PluginInfos.ContainsKey("odinplus.qol.OdinsCraftyBoxes"))
			{
				return Chainloader.PluginInfos["odinplus.qol.OdinsCraftyBoxes"].Metadata.Version >= MinVersion;
			}
			return false;
		}

		public static ConfigEntry<bool>? ModEnabled()
		{
			return ModCompat.GetField<ConfigEntry<bool>>(ClassType(), null, "modEnabled");
		}
	}
}
namespace AzuAntiArthriticCrafting.Compatibility.CraftFromContainers
{
	public class BepInExPlugin : ModCompat
	{
		public static Type ClassType()
		{
			return Type.GetType("CraftFromContainers.BepInExPlugin, CraftFromContainers");
		}

		public static List<Container> GetNearbyContainers(Vector3 point)
		{
			return ModCompat.InvokeMethod<List<Container>>(ClassType(), null, "GetNearbyContainers", new object[1] { point });
		}
	}
	public class CFCPlugin : ModCompat
	{
		internal const string GUID = "aedenthorn.CraftFromContainers";

		private static readonly System.Version MinVersion = new System.Version(3, 1, 2);

		private static Type? ClassType()
		{
			return Type.GetType("CraftFromContainers.BepInExPlugin, CraftFromContainers");
		}

		public static bool IsLoaded()
		{
			if (Chainloader.PluginInfos.ContainsKey("aedenthorn.CraftFromContainers"))
			{
				return Chainloader.PluginInfos["aedenthorn.CraftFromContainers"].Metadata.Version >= MinVersion;
			}
			return false;
		}

		public static ConfigEntry<bool>? ModEnabled()
		{
			if (!(ClassType() != null))
			{
				return null;
			}
			return ModCompat.GetField<ConfigEntry<bool>>(ClassType(), null, "modEnabled");
		}
	}
}
namespace AzuAntiArthriticCrafting.Compatibility.AzuCraftyBoxes
{
	public static class AzuCraftyBoxes
	{
		public static class AcbAmountChecks
		{
			internal static void GetAllItemsPostfix(ref int __result)
			{
				AcbExtra = __result;
			}
		}

		public static int AcbExtra;

		private static MethodInfo? _nearby;

		private static MethodInfo? _begin;

		private static MethodInfo? _total;

		private static MethodInfo? _prevent;

		private static FieldInfo? _range;

		private static FieldInfo? _queryFrame;

		public static PluginInfo? AcbPluginInfo { get; set; }

		public static Assembly? AcbAssembly { get; private set; }

		public static void Init(PluginInfo? pluginInfo)
		{
			AcbPluginInfo = pluginInfo;
			AcbAssembly = pluginInfo?.Instance?.GetType().Assembly;
			var total = AcbAssembly?.GetType("AzuCraftyBoxes.Util.Functions.UiItemBank")?.GetMethod("GetTotalAnyQuality", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (total != null)
				new Harmony(AllInOne.AllInOnePlugin.PluginGuid).Patch(total, postfix: new HarmonyMethod(typeof(AcbAmountChecks), nameof(AcbAmountChecks.GetAllItemsPostfix)));
			Type obj = AcbAssembly?.GetType("AzuCraftyBoxes.Util.Functions.UiItemBank");
			_begin = obj?.GetMethod("Begin", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_total = obj?.GetMethod("GetTotalAnyQuality", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_nearby = AcbAssembly?.GetType("AzuCraftyBoxes.API")?.GetMethod("GetNearbyContainers")?.MakeGenericMethod(typeof(Player));
			_prevent = AcbAssembly?.GetType("AzuCraftyBoxes.Util.Functions.MiscFunctions")?.GetMethod("ShouldPrevent", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_range = AcbAssembly?.GetType("AzuCraftyBoxes.AzuCraftyBoxesPlugin")?.GetField("mRange", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_queryFrame = AcbAssembly?.GetType("AzuCraftyBoxes.Util.Functions.Boxes+QueryFrame")?.GetField("FrameId", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		}

		public static int GetTotal(string sharedName)
		{
			if (_begin == null || _total == null || _nearby == null || _prevent == null || _queryFrame == null || !(_range?.GetValue(null) is ConfigEntry<float> configEntry))
			{
				return -1;
			}
			try
			{
				Player localPlayer = Player.m_localPlayer;
				if ((bool)_prevent.Invoke(null, null))
				{
					return localPlayer.GetInventory().CountItems(sharedName);
				}
				int acbExtra = AcbExtra;
				object value = _queryFrame.GetValue(null);
				_begin.Invoke(null, new object[1] { _nearby.Invoke(null, new object[2] { localPlayer, configEntry.Value }) });
				int result = (int)_total.Invoke(null, new object[1] { sharedName });
				_queryFrame.SetValue(null, value);
				AcbExtra = acbExtra;
				return result;
			}
			catch (Exception arg)
			{
				BatchCraftSettings.Log.LogWarning($"AzuCraftyBoxes tracker counts disabled: {arg}");
				_total = null;
				return -1;
			}
		}
	}
}
