using System;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

internal static class SenealTabs
{
	private const string ApiGuid = "seneaL.valheim.api";

	private static bool done;

	internal static void Ensure()
	{
		if (done)
		{
			return;
		}
		if (ImmersiveTrader.Plugin.SeneaLQuestLogTab != null && !ImmersiveTrader.Plugin.SeneaLQuestLogTab.Value)
		{
			done = true;
			return;
		}
		try
		{
			if (!Chainloader.PluginInfos.ContainsKey("seneaL.valheim.api"))
			{
				return;
			}
		}
		catch
		{
			return;
		}
		done = true;
		try
		{
			AddTab();
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest Log tab could not be added to SeneaL UI: " + ex.Message);
		}
	}

	private static void AddTab()
	{
		Type type = AccessTools.TypeByName("SeneaL.API.Api");
		Type type2 = AccessTools.TypeByName("SeneaL.API.CharacterTabs");
		MethodInfo methodInfo = ((type != null) ? AccessTools.Method(type, "Has", new Type[1] { typeof(string) }) : null);
		MethodInfo methodInfo2 = ((type2 != null) ? AccessTools.Method(type2, "Add", new Type[4]
		{
			typeof(string),
			typeof(string),
			typeof(Func<string>),
			typeof(Action)
		}) : null);
		if (methodInfo == null || methodInfo2 == null || !(bool)methodInfo.Invoke(null, new object[1] { "tabs" }))
		{
			Plugin.Instance.LoggerGarden("Quest Log tab: this SeneaL API has no character tabs; the Quest Log key (J) still works.");
			return;
		}
		object obj = methodInfo2.Invoke(null, new object[4]
		{
			"p0kahontazz.immersivetrader",
			"questlog",
			(Func<string>)(() => "Quest Log"),
			new Action(QuestLogButton.Open)
		});
		if (obj != null)
		{
			Set(obj, "IconName", "scroll");
			Set(obj, "Order", 50);
			Set(obj, "Active", (Func<bool>)(() => QuestWindow.IsOpen));
			Set(obj, "Tip", (Func<string>)(() => "Your quests and contracts"));
			Plugin.Instance.LoggerGarden("Quest Log tab: added to the SeneaL UI character screen.");
		}
	}

	private static void Set(object tab, string name, object value)
	{
		PropertyInfo propertyInfo = AccessTools.Property(tab.GetType(), name);
		if (propertyInfo != null && propertyInfo.CanWrite)
		{
			propertyInfo.SetValue(tab, value, null);
		}
	}
}
