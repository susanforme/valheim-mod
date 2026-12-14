// Optional bridge endpoints used by Azumatt Recycle_N_Reclaim 1.4.5.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;

namespace AllInOne.Reclaim;

internal sealed class ItemAmount
{
	public string Item { get; set; }
	public int Amount { get; set; }
}

internal static class EpicLoot
{
	private static readonly Type Api = Type.GetType("EpicLoot.API, EpicLoot", false);
	private static readonly MethodInfo Rarity = Api?.GetMethod("TryGetRarity");
	private static readonly MethodInfo Magic = Api?.GetMethod("IsMagicItem");
	private static readonly MethodInfo Costs = Api?.GetMethod("GetEnchantCostsJson");
	private static readonly MethodInfo Display = Api?.GetMethod("GetItemDisplayName");
	private static readonly MethodInfo Decorated = Api?.GetMethod("GetItemDecoratedName", new[] { typeof(ItemDrop.ItemData), typeof(string) });
	private static readonly MethodInfo Icon = Api?.GetMethod("ApplyMagicItemBackgroundToIcon", new[] { typeof(GameObject), typeof(ItemDrop.ItemData) });

	internal static bool IsLoaded() => Api?.GetMethod("GetApiVersion")?.Invoke(null, null) is int version && version > 0;
	internal static bool IsMagicItem(this ItemDrop.ItemData item) => Magic?.Invoke(null, new object[] { item }) is true;
	internal static bool TryGetRarity(this ItemDrop.ItemData item, out int rarity)
	{
		object[] args = { item, 0 };
		bool found = Rarity?.Invoke(null, args) is true;
		rarity = (int)args[1];
		return found;
	}
	internal static string GetDisplayName(this ItemDrop.ItemData item) =>
		Display?.Invoke(null, new object[] { item }) as string ?? item.m_shared.m_name;
	internal static string GetDecoratedName(this ItemDrop.ItemData item, string color) =>
		Decorated?.Invoke(null, new object[] { item, color }) as string ?? item.m_shared.m_name;
	internal static void ApplyMagicItemBackgroundToIcon(GameObject icon, ItemDrop.ItemData item) =>
		Icon?.Invoke(null, new object[] { icon, item });
	internal static List<ItemAmount> GetEnchantCosts(this ItemDrop.ItemData item, int rarity) =>
		JsonConvert.DeserializeObject<List<ItemAmount>>(Costs?.Invoke(null, new object[] { item, rarity }) as string ?? "[]") ?? new();
}

internal static class Jewels
{
	internal sealed class GemInfo(string name) { public readonly string gemPrefab = name; }
	private static readonly Type Api = AppDomain.CurrentDomain.GetAssemblies()
		.FirstOrDefault(a => string.Equals(a.GetName().Name, "Jewelcrafting", StringComparison.OrdinalIgnoreCase))?.GetType("Jewelcrafting.API");
	private static readonly MethodInfo Get = Api?.GetMethod("GetGems", new[] { typeof(ItemDrop.ItemData) });
	internal static bool IsLoaded() => Get != null;
	internal static List<GemInfo> GetGems(ItemDrop.ItemData item)
	{
		var result = new List<GemInfo>();
		if (Get?.Invoke(null, new object[] { item }) is IEnumerable gems)
			foreach (var gem in gems)
				if (gem?.GetType().GetField("gemPrefab")?.GetValue(gem) is string name)
					result.Add(new GemInfo(name));
		return result;
	}
}

internal class WorkbenchTabData
{
	internal GameObject TabButtonGO, ItemInfoGO;
}

internal static class AugaBridge
{
	private static readonly Type Api = Type.GetType("Auga.API, Auga", false);
	internal static bool IsLoaded() => Api != null;
	private static object Call(string name, params object[] args) => Api.GetMethod(name)?.Invoke(null, args);
	internal static bool Workbench_HasWorkbenchTab(string name) => Call("Workbench_HasWorkbenchTab", name) is true;
	private static WorkbenchTabData Tab(string method, string id, Sprite icon, string title, Action<int> select)
	{
		var data = Call(method, id, icon, title, select);
		GameObject Field(string name) => (GameObject)data.GetType().GetField(name).GetValue(data);
		return new WorkbenchTabData { TabButtonGO = Field("TabButtonGO"), ItemInfoGO = Field("ItemInfoGO") };
	}
	internal static WorkbenchTabData Workbench_AddWorkbenchTab(string id, Sprite icon, string title, Action<int> select) =>
		Tab("Workbench_AddWorkbenchTab", id, icon, title, select);
	internal static WorkbenchTabData Workbench_AddVanillaWorkbenchTab(string id, Sprite icon, string title, Action<int> select) =>
		Tab("Workbench_AddVanillaWorkbenchTab", id, icon, title, select);
	internal static void ComplexTooltip_AddDivider(GameObject go) => Call("ComplexTooltip_AddDivider", go);
	internal static GameObject ComplexTooltip_AddTwoColumnTextBox(GameObject go) => (GameObject)Call("ComplexTooltip_AddTwoColumnTextBox", go);
	internal static void ComplexTooltip_EnableDescription(GameObject go, bool enabled) => Call("ComplexTooltip_EnableDescription", go, enabled);
	internal static void ComplexTooltip_SetItem(GameObject go, ItemDrop.ItemData item) => Call("ComplexTooltip_SetItem", go, item);
	internal static void TooltipTextBox_AddLine(GameObject go, object label, bool localize, bool overwrite) =>
		Api.GetMethod("TooltipTextBox_AddLine", new[] { typeof(GameObject), typeof(object), typeof(bool), typeof(bool) })
			?.Invoke(null, new[] { go, label, localize, overwrite });
}
