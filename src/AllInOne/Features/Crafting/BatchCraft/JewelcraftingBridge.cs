using System;
using System.Reflection;
using BepInEx.Bootstrap;

namespace AzuAntiArthriticCrafting.Compatibility;

// Link only when the optional Jewelcrafting API is present. The API stubs in AAA are replaced by
// the corresponding live API methods, so the merged assembly doesn't shadow Jewelcrafting.API.
internal static class JewelcraftingBridge
{
	internal static bool IsLoaded() => Chainloader.PluginInfos.ContainsKey("org.bepinex.plugins.jewelcrafting");

	internal static void Register()
	{
		var api = Chainloader.PluginInfos["org.bepinex.plugins.jewelcrafting"].Instance?.GetType().Assembly.GetType("Jewelcrafting.API");
		var onBreak = api?.GetMethod("OnItemBreak", BindingFlags.Public | BindingFlags.Static);
		if (onBreak == null || onBreak.GetParameters().Length != 1) return;
		var listener = Delegate.CreateDelegate(onBreak.GetParameters()[0].ParameterType,
			typeof(Utilities.Utilities).GetMethod(nameof(Utilities.Utilities.OnItemBreak)), false);
		if (listener != null)
			onBreak.Invoke(null, new object[] { listener });
	}
}
