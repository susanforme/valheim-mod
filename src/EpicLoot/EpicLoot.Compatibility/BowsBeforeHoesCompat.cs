using System;
using System.Reflection;
using BepInEx.Bootstrap;
using EpicLoot.ShardStones;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.Compatibility;

public static class BowsBeforeHoesCompat
{
	public const string PluginGuid = "Azumatt.BowsBeforeHoes";

	private const string ApiType = "BowsBeforeHoes.API";

	private const string QuiverGuiType = "BowsBeforeHoes.QuiverFunctionality.QuiverContainerGui";

	private const BindingFlags AnyStatic = BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	private static Func<ItemDrop.ItemData, bool> _isQuiver;

	private static Func<string> _openPrompt;

	public static void Initialize(Harmony harmony)
	{
		if (!Chainloader.PluginInfos.TryGetValue("Azumatt.BowsBeforeHoes", out var value) || value.Instance == null)
		{
			return;
		}
		string text = value.Metadata.Version.ToString();
		try
		{
			Assembly assembly = value.Instance.GetType().Assembly;
			_isQuiver = Bind<Func<ItemDrop.ItemData, bool>>(assembly, "BowsBeforeHoes.API", "IsQuiver");
			bool flag = Patch(harmony, assembly, "BowsBeforeHoes.QuiverFunctionality.QuiverContainerGui+OpenFromUseKey", "Prefix", "OpenerPrefix");
			bool flag2 = Patch(harmony, assembly, "BowsBeforeHoes.QuiverFunctionality.QuiverContainerGui+ShowOpenPrompt", "Prefix", "TooltipPrefix");
			if (flag2)
			{
				_openPrompt = Bind<Func<string>>(assembly, "BowsBeforeHoes.QuiverFunctionality.QuiverContainerGui", "OpenPrompt");
			}
			if (_isQuiver == null && !flag && !flag2)
			{
				EpicLoot.Log("BowsBeforeHoes " + text + " found; it opens no quivers of its own, so there is nothing to patch.");
				return;
			}
			if (((_isQuiver != null) & flag & flag2) && _openPrompt != null)
			{
				EpicLoot.Log("BowsBeforeHoes " + text + " found; its quiver opener and tooltip now make way for shard slots.");
				return;
			}
			EpicLoot.LogWarningForce("BowsBeforeHoes " + text + " found, but only part of it could be patched (quiver check: " + Found(_isQuiver != null) + ", quiver opener: " + Found(flag) + ", quiver tooltip: " + Found(flag2 && _openPrompt != null) + "). Shard slots on its quivers may not open.");
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarningForce("Could not patch BowsBeforeHoes " + text + ": " + ex.Message);
		}
	}

	public static bool IsQuiver(ItemDrop.ItemData item)
	{
		if (_isQuiver == null || item == null)
		{
			return false;
		}
		try
		{
			return _isQuiver(item);
		}
		catch (Exception ex)
		{
			_isQuiver = null;
			EpicLoot.LogWarningForce("BowsBeforeHoes' quiver check threw and is no longer used: " + ex.Message);
			return false;
		}
	}

	public static string GetOpenPrompt(ItemDrop.ItemData item)
	{
		if (_openPrompt == null || !IsQuiver(item))
		{
			return null;
		}
		try
		{
			return _openPrompt();
		}
		catch (Exception ex)
		{
			_openPrompt = null;
			EpicLoot.LogWarningForce("BowsBeforeHoes' quiver prompt threw and is no longer shown: " + ex.Message);
			return null;
		}
	}

	[UsedImplicitly]
	private static bool OpenerPrefix()
	{
		if (!InventoryGui.IsVisible())
		{
			return true;
		}
		if (!InventoryPromptHost.IsOpen)
		{
			return !SocketOverlayInput.IsShardSlotPress(InventoryGui.instance);
		}
		return false;
	}

	[UsedImplicitly]
	private static bool TooltipPrefix(ref bool __result)
	{
		if (ItemTooltip.IsOverridden)
		{
			return true;
		}
		__result = true;
		return false;
	}

	private static string Found(bool found)
	{
		if (!found)
		{
			return "not found";
		}
		return "patched";
	}

	private static MethodInfo FindMethod(Assembly assembly, string typeName, string methodName)
	{
		return assembly.GetType(typeName, throwOnError: false)?.GetMethod(methodName, BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
	}

	private static T Bind<T>(Assembly assembly, string typeName, string methodName) where T : Delegate
	{
		MethodInfo methodInfo = FindMethod(assembly, typeName, methodName);
		if (!(methodInfo == null))
		{
			return Delegate.CreateDelegate(typeof(T), methodInfo, throwOnBindFailure: false) as T;
		}
		return null;
	}

	private static bool Patch(Harmony harmony, Assembly assembly, string typeName, string methodName, string prefix)
	{
		MethodInfo methodInfo = FindMethod(assembly, typeName, methodName);
		if (methodInfo == null)
		{
			return false;
		}
		try
		{
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(BowsBeforeHoesCompat), prefix));
			return true;
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarningForce("Could not patch BowsBeforeHoes' " + typeName + "." + methodName + ": " + ex.Message);
			return false;
		}
	}
}
