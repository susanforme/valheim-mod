using SlotSettings = ExtraSlots.ExtraSlots;
using System;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

internal static class PlantEasilyCompat
{
	public const string GUID = "advize.PlantEasily";

	public static Assembly assembly;

	public static bool isEnabled;

	private static Func<bool> _overrideGamepadInput;

	public static bool DisableGamepadInput => _overrideGamepadInput != null && _overrideGamepadInput();

	public static void CheckForCompatibility()
	{
		isEnabled = Chainloader.PluginInfos.TryGetValue("advize.PlantEasily", out var value);
		if (!isEnabled)
		{
			return;
		}
		if ((object)assembly == null)
		{
			assembly = Assembly.GetAssembly(value.Instance.GetType());
		}
		Type type = assembly.GetType("Advize_PlantEasily.InputPatches");
		if (!(type == null))
		{
			PropertyInfo propertyInfo = AccessTools.Property(type, "OverrideGamepadInput");
			if (propertyInfo != null)
			{
				_overrideGamepadInput = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), propertyInfo.GetGetMethod(nonPublic: true));
				SlotSettings.LogInfo("PlantEasily gamepad compatibility enabled");
			}
			MethodInfo methodInfo = AccessTools.Method(typeof(HotkeyBar), "Update");
			if (methodInfo != null)
			{
				SlotSettings.instance.harmony.Unpatch(methodInfo, HarmonyPatchType.Prefix, "advize.PlantEasily");
				SlotSettings.LogInfo("Advize_PlantEasily.InputPatches:Prefix for HotkeyBar.Update was unpatched to prevent double selection.");
			}
		}
	}
}
