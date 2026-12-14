using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

internal static class ServerManagerCompat
{
	private sealed class DeferredSession
	{
	}

	[HarmonyPatch(typeof(ZNet), "Awake")]
	private static class ZNet_Awake_InitializeServerManagerCompatibility
	{
		[HarmonyPriority(800)]
		private static void Prefix()
		{
			Initialize();
		}
	}

	[HarmonyPatch(typeof(DeferredInventory), "EnsureLoaded")]
	private static class DeferredInventory_EnsureLoaded_ObserveServerManagerStorage
	{
		private static void Prefix(Player player)
		{
			if (player != null && player == Slots.CurrentPlayer && TryGetManagedContext(out var context, out var _, out var _))
			{
				RequiresFullProfile(context, player);
			}
		}
	}

	private sealed class Bindings
	{
		internal readonly FieldInfo Client;

		internal readonly FieldInfo Codec;

		internal readonly MethodInfo ClientActive;

		internal readonly MethodInfo ClientProfile;

		internal readonly MethodInfo ClientBackupOnly;

		internal readonly MethodInfo OfferClientSave;

		internal readonly MethodInfo CaptureProfile;

		internal readonly object InventoryDirtyReason;

		internal readonly object PeriodicFullReason;

		internal readonly FieldInfo HostState;

		internal readonly MethodInfo HostIsActive;

		internal readonly FieldInfo HostProfile;

		internal readonly FieldInfo HostSession;

		internal readonly MethodInfo HostBackupOnly;

		internal readonly FieldInfo HostInventoryDue;

		internal readonly MethodInfo CaptureHostInventory;

		internal readonly MethodInfo ScheduleHostFull;

		internal Bindings(Assembly assembly)
		{
			Type type = RequireType(assembly, "ServerManager.ServerManagerRuntime");
			Type type2 = RequireType(assembly, "ServerManager.ServerManagerRuntime+ClientConnection");
			Type type3 = RequireType(assembly, "ServerManager.ValheimPlayerProfileCodec");
			Type type4 = RequireType(assembly, "ServerManager.ClientCharacterSaveReason");
			Type type5 = RequireType(assembly, "ServerManager.LocalHostCharacterRuntime");
			Type type6 = RequireType(assembly, "ServerManager.LocalHostCharacterRuntime+HostState");
			Type type7 = RequireType(assembly, "ServerManager.CharacterSession");
			if (!type4.IsEnum)
			{
				throw new InvalidOperationException("ServerManager's character save reason is not an enum.");
			}
			InventoryDirtyReason = Enum.Parse(type4, "InventoryDirty");
			PeriodicFullReason = Enum.Parse(type4, "PeriodicFull");
			if (object.Equals(InventoryDirtyReason, PeriodicFullReason))
			{
				throw new InvalidOperationException("ServerManager's inventory and full save reasons must differ.");
			}
			Client = RequireField(type, "_client", type2, isStatic: true);
			Codec = RequireField(type, "_profileCodec", type3, isStatic: true);
			ClientActive = RequireGetter(type2, "ServerCharacterActive", typeof(bool), isStatic: false);
			ClientProfile = RequireGetter(type2, "ManagedProfile", typeof(PlayerProfile), isStatic: false);
			ClientBackupOnly = RequireGetter(type2, "BackupOnly", typeof(bool), isStatic: false);
			OfferClientSave = RequireMethod(type, "OfferClientSave", typeof(ulong), true, type2, typeof(byte[]), type4);
			CaptureProfile = RequireMethod(type3, "CaptureProfileToBytes", typeof(byte[]), false, typeof(PlayerProfile), typeof(Player));
			HostState = RequireField(type5, "_active", type6, isStatic: true);
			HostIsActive = RequireGetter(type5, "IsActive", typeof(bool), isStatic: true);
			HostProfile = RequireField(type6, "ManagedProfile", typeof(PlayerProfile), isStatic: false);
			HostSession = RequireField(type6, "Session", type7, isStatic: false);
			HostBackupOnly = RequireGetter(type7, "BackupOnly", typeof(bool), isStatic: false);
			HostInventoryDue = RequireField(type6, "InventoryDue", typeof(long), isStatic: false);
			if (HostInventoryDue.IsInitOnly)
			{
				throw new InvalidOperationException("ServerManager's host inventory deadline is read-only.");
			}
			CaptureHostInventory = RequireMethod(type5, "CaptureInventory", typeof(void), true, type6, typeof(Player));
			ScheduleHostFull = RequireMethod(type5, "ScheduleFull", typeof(void), true, type6, typeof(long));
		}

		private static BindingFlags Flags(bool isStatic)
		{
			return (BindingFlags)(0x32 | (isStatic ? 8 : 4));
		}

		private static Type RequireType(Assembly assembly, string name)
		{
			return assembly.GetType(name, throwOnError: true);
		}

		private static FieldInfo RequireField(Type type, string name, Type fieldType, bool isStatic)
		{
			FieldInfo field = type.GetField(name, Flags(isStatic));
			if (field == null || field.FieldType != fieldType)
			{
				throw new MissingFieldException(type.FullName, name);
			}
			return field;
		}

		private static MethodInfo RequireGetter(Type type, string name, Type result, bool isStatic)
		{
			MethodInfo methodInfo = type.GetProperty(name, Flags(isStatic))?.GetGetMethod(nonPublic: true);
			if (methodInfo == null || methodInfo.ReturnType != result || methodInfo.IsStatic != isStatic || methodInfo.GetParameters().Length != 0)
			{
				throw new MissingMethodException(type.FullName, "get_" + name);
			}
			return methodInfo;
		}

		private static MethodInfo RequireMethod(Type type, string name, Type result, bool isStatic, params Type[] parameters)
		{
			MethodInfo method = type.GetMethod(name, Flags(isStatic), null, parameters, null);
			if (method == null || method.ReturnType != result || method.ContainsGenericParameters)
			{
				throw new MissingMethodException(type.FullName, name);
			}
			return method;
		}
	}

	internal const string GUID = "sighsorry.ServerManager";

	private static Bindings bindings;

	private static bool initializationAttempted;

	private static readonly ConditionalWeakTable<object, DeferredSession> deferredSessions = new ConditionalWeakTable<object, DeferredSession>();

	internal static bool IsManagedProfile
	{
		get
		{
			object context;
			PlayerProfile profile;
			bool backupOnly;
			return TryGetManagedContext(out context, out profile, out backupOnly);
		}
	}

	internal static bool IsAuthoritativeProfile
	{
		get
		{
			object context;
			PlayerProfile profile;
			bool backupOnly;
			return TryGetManagedContext(out context, out profile, out backupOnly) && !backupOnly;
		}
	}

	private static void Initialize()
	{
		if (initializationAttempted || !Chainloader.PluginInfos.TryGetValue("sighsorry.ServerManager", out var value) || value.Instance == null)
		{
			return;
		}
		initializationAttempted = true;
		Bindings bindings = null;
		MethodInfo methodInfo = null;
		MethodInfo methodInfo2 = null;
		try
		{
			bindings = new Bindings(value.Instance.GetType().Assembly);
			methodInfo = typeof(ServerManagerCompat).GetMethod("BeforeOfferClientSave", BindingFlags.Static | BindingFlags.NonPublic);
			methodInfo2 = typeof(ServerManagerCompat).GetMethod("BeforeHostInventoryCapture", BindingFlags.Static | BindingFlags.NonPublic);
			SlotSettings.instance.harmony.Patch(bindings.OfferClientSave, new HarmonyMethod(methodInfo)
			{
				priority = 0
			});
			SlotSettings.instance.harmony.Patch(bindings.CaptureHostInventory, new HarmonyMethod(methodInfo2)
			{
				priority = 0
			});
			ServerManagerCompat.bindings = bindings;
			SlotSettings.LogInfo($"ServerManager {value.Metadata.Version} compatibility enabled: slot snapshots, authoritative backup guard and deferred inventory saves.");
		}
		catch (Exception arg)
		{
			ServerManagerCompat.bindings = null;
			RemovePatch(bindings?.CaptureHostInventory, methodInfo2);
			RemovePatch(bindings?.OfferClientSave, methodInfo);
			SlotSettings.LogWarning($"ServerManager compatibility could not be enabled. Its character-save API may have changed; do not assume deferred inventory is synchronized safely. {arg}");
		}
	}

	private static void RemovePatch(MethodInfo original, MethodInfo patch)
	{
		if (original == null || patch == null)
		{
			return;
		}
		try
		{
			SlotSettings.instance.harmony.Unpatch(original, patch);
		}
		catch (Exception arg)
		{
			SlotSettings.LogWarning($"ServerManager compatibility patch cleanup failed for {original.Name}: {arg}");
		}
	}

	private static bool TryGetManagedContext(out object context, out PlayerProfile profile, out bool backupOnly)
	{
		context = null;
		profile = null;
		backupOnly = false;
		Bindings bindings = ServerManagerCompat.bindings;
		if (bindings == null || !Game.instance || !ZNet.instance || ZNet.instance.IsDedicated())
		{
			return false;
		}
		if (ZNet.instance.IsServer())
		{
			if (!(bool)Invoke(bindings.HostIsActive, null))
			{
				return false;
			}
			context = bindings.HostState.GetValue(null);
			if (context == null)
			{
				return false;
			}
			profile = bindings.HostProfile.GetValue(context) as PlayerProfile;
			object value = bindings.HostSession.GetValue(context);
			if (value == null)
			{
				return false;
			}
			backupOnly = (bool)Invoke(bindings.HostBackupOnly, value);
		}
		else
		{
			context = bindings.Client.GetValue(null);
			if (context == null || !(bool)Invoke(bindings.ClientActive, context))
			{
				return false;
			}
			profile = Invoke(bindings.ClientProfile, context) as PlayerProfile;
			backupOnly = (bool)Invoke(bindings.ClientBackupOnly, context);
		}
		return profile != null && profile == Game.instance.GetPlayerProfile();
	}

	private static bool RequiresFullProfile(object context, Player player)
	{
		if (player?.m_customData != null && player.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsDeferredInventory, out var value) && !string.IsNullOrEmpty(value) && !deferredSessions.TryGetValue(context, out var value2))
		{
			deferredSessions.Add(context, new DeferredSession());
			SlotSettings.LogInfo("ServerManager deferred inventory detected: using full character snapshots for the rest of this session to keep physical and deferred items together.");
		}
		return deferredSessions.TryGetValue(context, out value2);
	}

	private static void BeforeOfferClientSave(object[] __args)
	{
		Bindings bindings = ServerManagerCompat.bindings;
		if (bindings != null && object.Equals(__args[2], bindings.InventoryDirtyReason))
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null) && TryGetManagedContext(out var context, out var profile, out var _) && context == __args[0] && RequiresFullProfile(context, localPlayer))
			{
				object target = bindings.Codec.GetValue(null) ?? throw new InvalidOperationException("ServerManager's profile codec is unavailable for an atomic deferred-inventory save.");
				byte[] array = (byte[])Invoke(bindings.CaptureProfile, target, profile, localPlayer);
				__args[1] = array;
				__args[2] = bindings.PeriodicFullReason;
			}
		}
	}

	private static bool BeforeHostInventoryCapture(object __0, Player __1)
	{
		Bindings bindings = ServerManagerCompat.bindings;
		if (bindings == null || __1 == null || !TryGetManagedContext(out var context, out var _, out var _) || context != __0 || !RequiresFullProfile(context, __1))
		{
			return true;
		}
		Invoke(bindings.ScheduleHostFull, null, context, Stopwatch.GetTimestamp());
		bindings.HostInventoryDue.SetValue(context, 0L);
		return false;
	}

	private static object Invoke(MethodInfo method, object target, params object[] arguments)
	{
		try
		{
			return method.Invoke(target, arguments);
		}
		catch (TargetInvocationException ex) when (ex.InnerException != null)
		{
			ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
			throw;
		}
	}
}
