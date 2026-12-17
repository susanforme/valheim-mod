// Adapted for AllInOne from Azumatt-AzuAreaRepair. See Modules.md for provenance.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using ConfigSchemaSync = AllInOne.ConfigSchemaSync;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace ServerSync
{

	internal abstract class OwnConfigEntryBase
	{
		public object? LocalBaseValue;

		public bool SynchronizedConfig = true;

		public abstract ConfigEntryBase BaseConfig { get; }
	}

	internal class SyncedConfigEntry<T>(ConfigEntry<T> sourceConfig) : OwnConfigEntryBase
	{
		public readonly ConfigEntry<T> SourceConfig = sourceConfig;

		public override ConfigEntryBase BaseConfig => SourceConfig;

		public T Value
		{
			get
			{
				return SourceConfig.Value;
			}
			set
			{
				SourceConfig.Value = value;
			}
		}

		public void AssignLocalValue(T value)
		{
			if (LocalBaseValue == null)
			{
				Value = value;
			}
			else
			{
				LocalBaseValue = value;
			}
		}
	}
	internal abstract class CustomSyncedValueBase
	{
		public object? LocalBaseValue;

		public readonly string Identifier;

		public readonly Type Type;

		private object? boxedValue;

		protected bool localIsOwner;

		public readonly int Priority;

		public object? BoxedValue
		{
			get
			{
				return boxedValue;
			}
			set
			{
				boxedValue = value;
				this.ValueChanged?.Invoke();
			}
		}

		public event Action? ValueChanged;

		protected CustomSyncedValueBase(ConfigSync configSync, string identifier, Type type, int priority)
		{
			Priority = priority;
			Identifier = identifier;
			Type = type;
			configSync.AddCustomValue(this);
			localIsOwner = configSync.IsSourceOfTruth;
			configSync.SourceOfTruthChanged += delegate(bool truth)
			{
				localIsOwner = truth;
			};
		}
	}

	internal sealed class CustomSyncedValue<T> : CustomSyncedValueBase
	{
		public T Value
		{
			get
			{
				return (T)base.BoxedValue;
			}
			set
			{
				base.BoxedValue = value;
			}
		}

		public CustomSyncedValue(ConfigSync configSync, string identifier, T value = default(T), int priority = 0)
			: base(configSync, identifier, typeof(T), priority)
		{
			Value = value;
		}

		public void AssignLocalValue(T value)
		{
			if (localIsOwner)
			{
				Value = value;
			}
			else
			{
				LocalBaseValue = value;
			}
		}
	}
	internal class ConfigurationManagerAttributes
	{
		internal string Topic;
		internal bool Hidden;
		public bool Browsable => !Hidden && AllInOne.Settings.Visible(Topic);
		public string Category;
		public string DispName;
		public int Order;
		public bool ShowRangeAsPercent;
		public bool? ReadOnly = false;
		public Action<ConfigEntryBase> CustomDrawer = null;
	}

	internal class ConfigSync
	{
		[HarmonyPatch(typeof(ZNet), "Awake")]
		internal static class RegisterRPCPatch
		{
			[HarmonyPostfix]
			private static void Postfix(ZNet __instance)
			{
				if (serverRpc != null) EndSession(true);
				else VersionCheck.ClearClients();
				isServer = __instance.IsServer();
				foreach (var sync in configSyncs)
				{
					sync.InitialSyncDone = isServer;
					sync.IsSourceOfTruth = isServer;
				}
			}
		}

		[HarmonyPatch(typeof(ZNet), "OnNewConnection")]
		private static class RegisterClientRPCPatch
		{
			[HarmonyPostfix]
			private static void Postfix(ZNet __instance, ZNetPeer peer)
			{
				// The initial snapshot is deliberately sent before PeerInfo. Do not
				// require a ready UID here; only the server connection is trusted.
				if (__instance.IsServer() || !peer.m_server || peer.m_rpc == null) return;
				if (serverRpc != null && serverRpc != peer.m_rpc) EndSession(false);
				serverRpc = peer.m_rpc;
				foreach (ConfigSync configSync in configSyncs)
				{
					peer.m_rpc.Register<ZPackage>(configSync.Name + " ConfigSync", configSync.RPC_FromServerConfigSync);
				}
			}
		}

		private class ParsedConfigs
		{
			public readonly Dictionary<OwnConfigEntryBase, object?> configValues = new Dictionary<OwnConfigEntryBase, object>();

			public readonly Dictionary<CustomSyncedValueBase, object?> customValues = new Dictionary<CustomSyncedValueBase, object>();
		}

		[HarmonyPatch(typeof(ZNet), "Shutdown")]
		private class ResetConfigsOnShutdown
		{
			[HarmonyPostfix]
			private static void Postfix(ZNet __instance)
			{
				if (ZNet.instance && !ReferenceEquals(__instance, ZNet.instance)) return;
				EndSession(true);
			}
		}

		internal static void DisconnectServer(ZRpc rpc)
		{
			if (rpc != null && rpc == serverRpc) EndSession(false);
		}

		private static void EndSession(bool offline)
		{
			isServer = false;
			serverRpc = null;
			VersionCheck.ClearClients();
			bool wasProcessing = ProcessingServerUpdate;
			ProcessingServerUpdate = true;
			try
			{
				foreach (ConfigSync sync in configSyncs)
				{
					sync.InitialSyncDone = false;
					sync.beforeSnapshot = null;
					sync.configValueCache.Clear();
					sync.receiveTimeout.Clear();
					sync.resetConfigsFromServer();
					sync.IsSourceOfTruth = offline;
				}
			}
			finally { ProcessingServerUpdate = wasProcessing; }
		}

		[HarmonyPatch(typeof(ZNet), "RPC_PeerInfo")]
		private class SendConfigsAfterLogin
		{
			private class BufferingSocket(ISocket original) : ZPlayFabSocket, ISocket
			{
				public volatile bool finished = false;

				public volatile int versionMatchQueued = -1;

				public readonly List<ZPackage> Package = new List<ZPackage>();

				public readonly ISocket Original = original;

				public new bool IsConnected()
				{
					return Original.IsConnected();
				}

				public new ZPackage Recv()
				{
					return Original.Recv();
				}

				public new int GetSendQueueSize()
				{
					return Original.GetSendQueueSize();
				}

				public new int GetCurrentSendRate()
				{
					return Original.GetCurrentSendRate();
				}

				public new bool IsHost()
				{
					return Original.IsHost();
				}

				public new void Dispose()
				{
					Original.Dispose();
				}

				public new bool GotNewData()
				{
					return Original.GotNewData();
				}

				public new void Close()
				{
					Original.Close();
				}

				public new string GetEndPointString()
				{
					return Original.GetEndPointString();
				}

				public new void GetAndResetStats(out int totalSent, out int totalRecv)
				{
					Original.GetAndResetStats(out totalSent, out totalRecv);
				}

				public new void GetConnectionQuality(out float localQuality, out float remoteQuality, out int ping, out float outByteSec, out float inByteSec)
				{
					Original.GetConnectionQuality(out localQuality, out remoteQuality, out ping, out outByteSec, out inByteSec);
				}

				public new ISocket Accept()
				{
					return Original.Accept();
				}

				public new int GetHostPort()
				{
					return Original.GetHostPort();
				}

				public new bool Flush()
				{
					return Original.Flush();
				}

				public new string GetHostName()
				{
					return Original.GetHostName();
				}

				public new void VersionMatch()
				{
					if (finished)
					{
						Original.VersionMatch();
					}
					else
					{
						versionMatchQueued = Package.Count;
					}
				}

				public new void Send(ZPackage pkg)
				{
					int pos = pkg.GetPos();
					pkg.SetPos(0);
					int num = pkg.ReadInt();
					if ((num == "PeerInfo".GetStableHashCode() || num == "RoutedRPC".GetStableHashCode() || num == "ZDOData".GetStableHashCode()) && !finished)
					{
						ZPackage zPackage = new ZPackage(pkg.GetArray());
						zPackage.SetPos(pos);
						Package.Add(zPackage);
					}
					else
					{
						pkg.SetPos(pos);
						Original.Send(pkg);
					}
				}
			}

			[HarmonyPriority(800)]
			[HarmonyPrefix]
			private static void Prefix(ref Dictionary<Assembly, BufferingSocket>? __state, ZNet __instance, ZRpc rpc)
			{
				if (!__instance.IsServer())
				{
					return;
				}
				BufferingSocket bufferingSocket = new BufferingSocket(rpc.GetSocket());
				AccessTools.DeclaredField(typeof(ZRpc), "m_socket").SetValue(rpc, bufferingSocket);
				if (AccessTools.DeclaredMethod(typeof(ZNet), "GetPeer", new Type[1] { typeof(ZRpc) }).Invoke(__instance, new object[1] { rpc }) is ZNetPeer obj && ZNet.m_onlineBackend != OnlineBackendType.Steamworks)
				{
					FieldInfo fieldInfo = AccessTools.DeclaredField(typeof(ZNetPeer), "m_socket");
					if (fieldInfo.GetValue(obj) is ZPlayFabSocket zPlayFabSocket)
					{
						typeof(ZPlayFabSocket).GetField("m_remotePlayerId").SetValue(bufferingSocket, zPlayFabSocket.m_remotePlayerId);
					}
					fieldInfo.SetValue(obj, bufferingSocket);
				}
				if (__state == null)
				{
					__state = new Dictionary<Assembly, BufferingSocket>();
				}
				__state[Assembly.GetExecutingAssembly()] = bufferingSocket;
			}

			[HarmonyPostfix]
			private static void Postfix(Dictionary<Assembly, BufferingSocket> __state, ZNet __instance, ZRpc rpc, bool __runOriginal)
			{
				if (!__instance.IsServer())
				{
					if (!__runOriginal || serverRpc != rpc || !ReferenceEquals(__instance, ZNet.instance)) return;
					// No timer while the user is typing a password. Once PeerInfo
					// arrives, the server should already have sent its snapshot.
					foreach (var sync in configSyncs)
						if (!sync.InitialSyncDone) sync.receiveTimeout.Wait(Time.unscaledTime);
					return;
				}
				if (__state == null || !__state.TryGetValue(Assembly.GetExecutingAssembly(), out var buffered)) return;
				var peer = AccessTools.DeclaredMethod(typeof(ZNet), "GetPeer", new Type[1] { typeof(ZRpc) }).Invoke(__instance, new object[1] { rpc }) as ZNetPeer;
				if (!ConfigSchemaSync.CanPublish(__instance, ZNet.instance, __runOriginal, peer?.IsReady() == true))
				{
					RestoreSocket();
					return;
				}
				__instance.StartCoroutine(sendAsync());
				void RestoreSocket()
				{
					if (ReferenceEquals(rpc.GetSocket(), buffered))
						AccessTools.DeclaredField(typeof(ZRpc), "m_socket").SetValue(rpc, buffered.Original);
					if (peer != null && ReferenceEquals(peer.m_socket, buffered))
						AccessTools.DeclaredField(typeof(ZNetPeer), "m_socket").SetValue(peer, buffered.Original);
					buffered.finished = true;
				}
				void SendBufferedData()
				{
					RestoreSocket();
					if (!ConfigSchemaSync.CanPublish(__instance, ZNet.instance, isServer, peer.IsReady()) ||
						__instance.HaveStopped || !buffered.Original.IsConnected()) return;
					for (int i = 0; i < buffered.Package.Count; i++)
					{
						if (i == buffered.versionMatchQueued)
						{
							buffered.Original.VersionMatch();
						}
						buffered.Original.Send(buffered.Package[i]);
					}
					if (buffered.Package.Count == buffered.versionMatchQueued)
					{
						buffered.Original.VersionMatch();
					}
				}
				IEnumerator sendAsync()
				{
					foreach (ConfigSync configSync in configSyncs)
					{
						List<PackageEntry> entries = new List<PackageEntry>();
						if (configSync.CurrentVersion != null)
						{
							entries.Add(new PackageEntry
							{
								section = "Internal",
								key = "serverversion",
								type = typeof(string),
								value = configSync.CurrentVersion
							});
						}
						ZPackage package = ConfigsToPackage(configSync.allConfigs.Select((OwnConfigEntryBase c) => c.BaseConfig), configSync.allCustomValues, entries, partial: false);
						yield return __instance.StartCoroutine(configSync.sendZPackage(new List<ZNetPeer> { peer }, package));
					}
					SendBufferedData();
				}
			}
		}

		private class PackageEntry
		{
			public string section = null;

			public string key = null;

			public Type type = null;

			public object? value;
		}

		[HarmonyPatch(typeof(ConfigEntryBase), "GetSerializedValue")]
		private static class PreventSavingServerInfo
		{
			[HarmonyPrefix]
			private static bool Prefix(ConfigEntryBase __instance, ref string __result)
			{
				OwnConfigEntryBase ownConfigEntryBase = configData(__instance);
				if (ownConfigEntryBase == null || isWritableConfig(ownConfigEntryBase))
				{
					return true;
				}
				__result = TomlTypeConverter.ConvertToString(ownConfigEntryBase.LocalBaseValue, __instance.SettingType);
				return false;
			}
		}

		[HarmonyPatch(typeof(ConfigEntryBase), "SetSerializedValue")]
		private static class PreventConfigRereadChangingValues
		{
			[HarmonyPrefix]
			private static bool Prefix(ConfigEntryBase __instance, string value)
			{
				OwnConfigEntryBase ownConfigEntryBase = configData(__instance);
				if (ownConfigEntryBase == null || ownConfigEntryBase.LocalBaseValue == null)
				{
					return true;
				}
				try
				{
					ownConfigEntryBase.LocalBaseValue = TomlTypeConverter.ConvertToValue(value, __instance.SettingType);
				}
				catch (Exception ex)
				{
					AllInOne.AllInOnePlugin.Log.LogWarning($"Config value of setting \"{__instance.Definition}\" could not be parsed and will be ignored. Reason: {ex.Message}; Value: {value}");
				}
				return false;
			}
		}

		private readonly ConfigSchemaSync schema = new();
		private ParsedConfigs? beforeSnapshot;
		private static ZRpc? serverRpc;

		public static bool ProcessingServerUpdate;

		public readonly string Name;

		public string? DisplayName;

		public string? CurrentVersion;

		public string? MinimumRequiredVersion;

		public bool ModRequired = false;

		private bool isSourceOfTruth = true;

		private static readonly HashSet<ConfigSync> configSyncs;

		private readonly HashSet<OwnConfigEntryBase> allConfigs = new HashSet<OwnConfigEntryBase>();

		private HashSet<CustomSyncedValueBase> allCustomValues = new HashSet<CustomSyncedValueBase>();

		private static bool isServer;

		private const byte PARTIAL_CONFIGS = 1;

		private const byte FRAGMENTED_CONFIG = 2;

		private const byte COMPRESSED_CONFIG = 4;

		private readonly Dictionary<long, ConfigSchemaSync.Fragments> configValueCache = new();

		private readonly ConfigSchemaSync.ReceiveTimeout receiveTimeout = new();

		private static long packageCounter;

		// ConfigurationManager can expose the lock, including for remote moderators.
		public bool IsLocked => !IsSourceOfTruth;
		public bool IsAdmin => IsSourceOfTruth;

		public bool IsSourceOfTruth
		{
			get
			{
				return isSourceOfTruth;
			}
			private set
			{
				if (value != isSourceOfTruth)
				{
					isSourceOfTruth = value;
					this.SourceOfTruthChanged?.Invoke(value);
				}
			}
		}

		public bool InitialSyncDone { get; private set; } = false;

		public event Action<bool>? SourceOfTruthChanged;

		static ConfigSync()
		{
			ProcessingServerUpdate = false;
			configSyncs = new HashSet<ConfigSync>();
			packageCounter = 0L;
			RuntimeHelpers.RunClassConstructor(typeof(VersionCheck).TypeHandle);
		}

		public ConfigSync(string name)
		{
			Name = name;
			configSyncs.Add(this);
			new VersionCheck(this);
		}

		public SyncedConfigEntry<T> AddConfigEntry<T>(ConfigEntry<T> configEntry, bool synchronized = true)
		{
			OwnConfigEntryBase ownConfigEntryBase = configData(configEntry);
			SyncedConfigEntry<T> syncedEntry = ownConfigEntryBase as SyncedConfigEntry<T>;
			if (syncedEntry == null)
			{
				syncedEntry = new SyncedConfigEntry<T>(configEntry);
				var tags = configEntry.Description.Tags.Concat(new object[] { syncedEntry }).ToArray();
				typeof(ConfigDescription).GetField("<Tags>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
					.SetValue(configEntry.Description, tags);
				configEntry.SettingChanged += delegate
				{
					if (!ProcessingServerUpdate && syncedEntry.SynchronizedConfig)
					{
						Broadcast(0L, configEntry);
					}
				};
			}
			// Local entries keep their scope tag but never enter the snapshot or session restore loop.
			syncedEntry.SynchronizedConfig = synchronized;
			if (synchronized) allConfigs.Add(syncedEntry);
			else allConfigs.Remove(syncedEntry);
			var id = configEntry.Definition;
			schema.Register(id.Section, id.Key, syncedEntry, configType(configEntry), synchronized);
			return syncedEntry;
		}

		internal void AddCustomValue(CustomSyncedValueBase customValue)
		{
			if (allCustomValues.Select((CustomSyncedValueBase v) => v.Identifier).Concat(new string[1] { "serverversion" }).Contains(customValue.Identifier))
			{
				throw new Exception("Cannot have multiple settings with the same name or with a reserved name (serverversion)");
			}
			schema.Register("Internal", customValue.Identifier, customValue, customValue.Type, true);
			allCustomValues.Add(customValue);
			allCustomValues = new HashSet<CustomSyncedValueBase>(allCustomValues.OrderByDescending((CustomSyncedValueBase v) => v.Priority));
			customValue.ValueChanged += delegate
			{
				if (!ProcessingServerUpdate)
				{
					Broadcast(0L, customValue);
				}
			};
		}

		internal static bool AcceptServer(ZRpc rpc)
		{
			var net = ZNet.instance;
			return !isServer && net && !net.HaveStopped && !net.IsServer() &&
				ConfigSchemaSync.FromServer(rpc, serverRpc, net.GetServerPeer()?.m_rpc) && rpc.IsConnected();
		}

		private void RPC_FromServerConfigSync(ZRpc rpc, ZPackage package)
		{
			if (!AcceptServer(rpc)) return;
			IsSourceOfTruth = false;
			if (HandleConfigSyncRPC(package))
			{
				if (configValueCache.Count == 0) receiveTimeout.Clear();
				InitialSyncDone = true;
			}
		}

		internal void CheckTimeout()
		{
			if (serverRpc != null && receiveTimeout.Expired(Time.unscaledTime)) FailSync(Mismatch());
		}

		private static void FailSync(Exception error)
		{
			AllInOne.AllInOnePlugin.Log.LogError("AllInOne configuration sync failed: " + error.Message);
			var connection = serverRpc;
			EndSession(false);
			if (connection != null && connection.IsConnected()) connection.GetSocket().Close();
			if (Game.instance != null) Game.instance.Logout();
		}

		private bool HandleConfigSyncRPC(ZPackage package)
		{
			try
			{
				if (receiveTimeout.Expired(Time.unscaledTime)) throw Mismatch();
				byte b = package.ReadByte();
				if (b == FRAGMENTED_CONFIG)
				{
					long id = package.ReadLong();
					int index = package.ReadInt();
					int count = package.ReadInt();
					if (!configValueCache.TryGetValue(id, out var fragments))
					{
						configValueCache[id] = fragments = new ConfigSchemaSync.Fragments(count);
						receiveTimeout.Wait(Time.unscaledTime);
					}
					var data = fragments.Add(index, count, package.ReadByteArray());
					if (package.GetPos() != package.Size()) throw Mismatch();
					if (data == null) return false;
					configValueCache.Remove(id);
					package = new ZPackage(data);
					b = package.ReadByte();
				}
				ProcessingServerUpdate = true;
				if (b == COMPRESSED_CONFIG)
				{
					byte[] buffer = package.ReadByteArray();
					if (package.GetPos() != package.Size()) throw Mismatch();
					MemoryStream stream = new MemoryStream(buffer);
					MemoryStream memoryStream = new MemoryStream();
					using (DeflateStream deflateStream = new DeflateStream(stream, CompressionMode.Decompress))
					{
						deflateStream.CopyTo(memoryStream);
					}
					package = new ZPackage(memoryStream.ToArray());
					b = package.ReadByte();
				}
				if (b != 0 && b != PARTIAL_CONFIGS) throw Mismatch();
				bool full = b == 0;
				var received = ReadConfigsFromPackage(package, full);
				// A hot reload may overtake a large fragmented login snapshot. Keep
				// only the latest validated value per key, without enabling gameplay.
				if (!full && !InitialSyncDone)
				{
					receiveTimeout.Wait(Time.unscaledTime);
					Merge(beforeSnapshot ??= new ParsedConfigs(), received);
					return false;
				}
				if (full && beforeSnapshot != null)
				{
					Merge(received, beforeSnapshot);
					beforeSnapshot = null;
				}
				ConfigFile file = AllInOne.Settings.File;
				bool saveChanges = file.SaveOnConfigSet;
				file.SaveOnConfigSet = false;
				try
				{
					foreach (var pair in received.configValues)
					{
						var item = pair.Key;
						if (item.LocalBaseValue == null)
						{
							item.LocalBaseValue = item.BaseConfig.BoxedValue;
							configAttribute<ConfigurationManagerAttributes>(item.BaseConfig).ReadOnly = true;
						}
						item.BaseConfig.BoxedValue = pair.Value;
					}
					foreach (var pair in received.customValues)
					{
						pair.Key.LocalBaseValue ??= pair.Key.BoxedValue;
						pair.Key.BoxedValue = pair.Value;
					}
				}
				finally { file.SaveOnConfigSet = saveChanges; }
				return true;
			}
			catch (Exception error)
			{
				FailSync(error);
				return false;
			}
			finally
			{
				ProcessingServerUpdate = false;
			}
		}

		private static void Merge(ParsedConfigs target, ParsedConfigs delta)
		{
			foreach (var pair in delta.configValues) target.configValues[pair.Key] = pair.Value;
			foreach (var pair in delta.customValues) target.customValues[pair.Key] = pair.Value;
		}

		private static InvalidDataException Mismatch() =>
			new InvalidDataException("Server and client AllInOne settings differ.");

		// Decode the entire packet before changing a single setting. The registry
		// is updated by AddConfigEntry/AddCustomValue, never rebuilt on a delta.
		private ParsedConfigs ReadConfigsFromPackage(ZPackage package, bool full)
		{
			var parsed = new ParsedConfigs();
			bool expectVersion = full && CurrentVersion != null;
			int count = package.ReadInt();
			if (!schema.ValidCount(full, count, expectVersion)) throw Mismatch();
			for (int i = 0; i < count; i++)
			{
				string section = package.ReadString();
				string key = package.ReadString();
				if (!WireTypes.TryGetValue(package.ReadString(), out var wireType)) throw Mismatch();
				if (section == "Internal" && key == "serverversion")
				{
					if (!expectVersion || wireType != typeof(string) || package.ReadString() != CurrentVersion)
						throw Mismatch();
					expectVersion = false;
					continue;
				}
				object entry = schema.Lookup(section, key, wireType);
				if (entry == null) throw Mismatch();
				object value = ReadValueWithTypeFromZPackage(package, wireType);
				if (entry is OwnConfigEntryBase config)
				{
					if (parsed.configValues.ContainsKey(config) || !config.SynchronizedConfig) throw Mismatch();
					var setting = config.BaseConfig;
					if (setting.SettingType.IsEnum) value = Enum.ToObject(setting.SettingType, value);
					if (setting.Description.AcceptableValues?.IsValid(value) == false ||
						value is float f && (float.IsNaN(f) || float.IsInfinity(f))) throw Mismatch();
					parsed.configValues.Add(config, value);
				}
				else if (entry is CustomSyncedValueBase custom && !parsed.customValues.ContainsKey(custom))
					parsed.customValues.Add(custom, value);
				else throw Mismatch();
			}
			if (expectVersion || package.GetPos() != package.Size()) throw Mismatch();
			return parsed;
		}

		private static bool isWritableConfig(OwnConfigEntryBase config) =>
			!config.SynchronizedConfig || config.LocalBaseValue == null;

		private void resetConfigsFromServer()
		{
			ConfigFile file = AllInOne.Settings.File;
			bool saveOnConfigSet = file.SaveOnConfigSet;
			file.SaveOnConfigSet = false;
			try
			{
				foreach (var item in allConfigs)
				{
					if (item.LocalBaseValue == null) continue;
					item.BaseConfig.BoxedValue = item.LocalBaseValue;
					item.LocalBaseValue = null;
					configAttribute<ConfigurationManagerAttributes>(item.BaseConfig).ReadOnly = false;
				}
				foreach (var item in allCustomValues)
				{
					if (item.LocalBaseValue == null) continue;
					item.BoxedValue = item.LocalBaseValue;
					item.LocalBaseValue = null;
				}
			}
			finally { file.SaveOnConfigSet = saveOnConfigSet; }
		}

		private IEnumerator<bool> distributeConfigToPeers(ZNetPeer peer, ZPackage package)
		{
			var origin = ZNet.instance;
			if (!origin || !isServer)
			{
				yield break;
			}
			byte[] data = package.GetArray();
			if (data != null && data.LongLength > ConfigSchemaSync.ChunkSize)
			{
				int fragments = (int)(1 + (data.LongLength - 1) / ConfigSchemaSync.ChunkSize);
				long packageIdentifier = ++packageCounter;
				int fragment = 0;
				while (fragment < fragments)
				{
					foreach (bool item in waitForQueue())
					{
						yield return item;
					}
					if (Connected())
					{
						ZPackage fragmentedPackage = new ZPackage();
						fragmentedPackage.Write(FRAGMENTED_CONFIG);
						fragmentedPackage.Write(packageIdentifier);
						fragmentedPackage.Write(fragment);
						fragmentedPackage.Write(fragments);
						int offset = ConfigSchemaSync.ChunkSize * fragment;
						var chunk = new byte[Math.Min(ConfigSchemaSync.ChunkSize, data.Length - offset)];
						Buffer.BlockCopy(data, offset, chunk, 0, chunk.Length);
						fragmentedPackage.Write(chunk);
						SendPackage(fragmentedPackage);
						if (fragment != fragments - 1)
						{
							yield return true;
						}
						int num = fragment + 1;
						fragment = num;
						continue;
					}
					break;
				}
				yield break;
			}
			foreach (bool item2 in waitForQueue())
			{
				yield return item2;
			}
			if (Connected()) SendPackage(package);
			bool Connected() => origin && ConfigSchemaSync.CanPublish(origin, ZNet.instance, isServer, peer.IsReady()) &&
				!origin.HaveStopped && peer.m_rpc != null &&
				peer.m_socket != null && peer.m_socket.IsConnected();
			void SendPackage(ZPackage pkg) => peer.m_rpc.Invoke(Name + " ConfigSync", pkg);
			IEnumerable<bool> waitForQueue()
			{
				float timeout = Time.unscaledTime + 30f;
				while (Connected() && peer.m_socket.GetSendQueueSize() > 20000)
				{
					if (Time.unscaledTime > timeout)
					{
						AllInOne.AllInOnePlugin.Log.LogInfo($"Disconnecting {peer.m_uid} after 30 seconds config sending timeout");
						peer.m_rpc.Invoke("Error", ZNet.ConnectionStatus.ErrorConnectFailed);
						ZNet.instance.Disconnect(peer);
						break;
					}
					yield return false;
				}
			}
		}

		private IEnumerator sendZPackage(long target, ZPackage package)
		{
			if (!ZNet.instance)
			{
				return Enumerable.Empty<object>().GetEnumerator();
			}
			List<ZNetPeer> list = (List<ZNetPeer>)AccessTools.DeclaredField(typeof(ZRoutedRpc), "m_peers").GetValue(ZRoutedRpc.instance);
			if (target != 0)
			{
				list = list.Where((ZNetPeer p) => p.m_uid == target).ToList();
			}
			return sendZPackage(list, package);
		}

		private IEnumerator sendZPackage(List<ZNetPeer> peers, ZPackage package)
		{
			if (!ZNet.instance)
			{
				yield break;
			}
			byte[] rawData = package.GetArray();
			if (rawData != null && rawData.LongLength > 10000)
			{
				ZPackage compressedPackage = new ZPackage();
				compressedPackage.Write(COMPRESSED_CONFIG);
				MemoryStream output = new MemoryStream();
				using (DeflateStream deflateStream = new DeflateStream(output, System.IO.Compression.CompressionLevel.Optimal))
				{
					deflateStream.Write(rawData, 0, rawData.Length);
				}
				compressedPackage.Write(output.ToArray());
				package = compressedPackage;
			}
			List<IEnumerator<bool>> writers = (from p in peers
				where p.IsReady()
				select distributeConfigToPeers(p, package)).ToList();
			writers.RemoveAll((IEnumerator<bool> writer) => !writer.MoveNext());
			while (writers.Count > 0)
			{
				yield return null;
				writers.RemoveAll((IEnumerator<bool> writer) => !writer.MoveNext());
			}
		}

		private void Broadcast(long target, params ConfigEntryBase[] configs)
		{
			if (isServer)
			{
				ZPackage package = ConfigsToPackage(configs);
				ZNet.instance?.StartCoroutine(sendZPackage(target, package));
			}
		}

		private void Broadcast(long target, params CustomSyncedValueBase[] customValues)
		{
			if (isServer)
			{
				ZPackage package = ConfigsToPackage(null, customValues);
				ZNet.instance?.StartCoroutine(sendZPackage(target, package));
			}
		}

		private static OwnConfigEntryBase? configData(ConfigEntryBase config)
		{
			return config.Description.Tags?.OfType<OwnConfigEntryBase>().SingleOrDefault();
		}

		public static SyncedConfigEntry<T>? ConfigData<T>(ConfigEntry<T> config)
		{
			return config.Description.Tags?.OfType<SyncedConfigEntry<T>>().SingleOrDefault();
		}

		private static T configAttribute<T>(ConfigEntryBase config)
		{
			return config.Description.Tags.OfType<T>().First();
		}

		private static Type configType(ConfigEntryBase config)
		{
			return configType(config.SettingType);
		}

		private static Type configType(Type type)
		{
			return type.IsEnum ? typeof(int) : type;
		}

		private static ZPackage ConfigsToPackage(IEnumerable<ConfigEntryBase>? configs = null, IEnumerable<CustomSyncedValueBase>? customValues = null, IEnumerable<PackageEntry>? packageEntries = null, bool partial = true)
		{
			List<ConfigEntryBase> list = configs?.Where((ConfigEntryBase config) => configData(config).SynchronizedConfig).ToList() ?? new List<ConfigEntryBase>();
			List<CustomSyncedValueBase> list2 = customValues?.ToList() ?? new List<CustomSyncedValueBase>();
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)(partial ? 1 : 0));
			zPackage.Write(list.Count + list2.Count + (packageEntries?.Count() ?? 0));
			foreach (PackageEntry item in packageEntries ?? Array.Empty<PackageEntry>())
			{
				AddEntryToPackage(zPackage, item);
			}
			foreach (CustomSyncedValueBase item2 in list2)
			{
				AddEntryToPackage(zPackage, new PackageEntry
				{
					section = "Internal",
					key = item2.Identifier,
					type = item2.Type,
					value = item2.BoxedValue
				});
			}
			foreach (ConfigEntryBase item3 in list)
			{
				AddEntryToPackage(zPackage, new PackageEntry
				{
					section = item3.Definition.Section,
					key = item3.Definition.Key,
					type = configType(item3),
					value = item3.BoxedValue
				});
			}
			return zPackage;
		}

		private static void AddEntryToPackage(ZPackage package, PackageEntry entry)
		{
			package.Write(entry.section);
			package.Write(entry.key);
			package.Write((entry.value == null) ? "" : GetZPackageTypeString(entry.type));
			AddValueToZPackage(package, entry.value);
		}

		private static string GetZPackageTypeString(Type type)
		{
			return type.AssemblyQualifiedName;
		}

		// Fixed wire schema. Enum values are sent as integers, vectors as individual components.
		// Do not instantiate types supplied by a remote peer.
		private static readonly Dictionary<string, Type> WireTypes = new Type[] { typeof(bool), typeof(int), typeof(float), typeof(string), typeof(uint), typeof(Vector2), typeof(Vector3), typeof(Color) }.ToDictionary(GetZPackageTypeString);

		private static void AddValueToZPackage(ZPackage package, object value)
		{
			switch (value)
			{
				case bool flag: package.Write(flag); break;
				case int number: package.Write(number); break;
				case uint unsigned: package.Write(unchecked((int)unsigned)); break;
				case Vector2 size: package.Write(size.x); package.Write(size.y); break;
				case Vector3 point: package.Write(point.x); package.Write(point.y); package.Write(point.z); break;
				case Color color: package.Write(color.r); package.Write(color.g); package.Write(color.b); package.Write(color.a); break;
				case float amount: package.Write(amount); break;
				case string text: package.Write(text); break;
				case Enum option:
					package.Write(Enum.GetUnderlyingType(option.GetType()) == typeof(uint)
						? unchecked((int)Convert.ToUInt32(option)) : Convert.ToInt32(option));
					break;
				default: throw new InvalidDataException("Unsupported AllInOne setting: " + value?.GetType());
			}
		}

		private static object ReadValueWithTypeFromZPackage(ZPackage package, Type type)
		{
			if (type == typeof(bool)) return package.ReadBool();
			if (type == typeof(int)) return package.ReadInt();
			if (type == typeof(uint)) return unchecked((uint)package.ReadInt());
			if (type == typeof(Vector2)) return new Vector2(package.ReadSingle(), package.ReadSingle());
			if (type == typeof(Vector3)) return new Vector3(package.ReadSingle(), package.ReadSingle(), package.ReadSingle());
			if (type == typeof(Color)) return new Color(package.ReadSingle(), package.ReadSingle(), package.ReadSingle(), package.ReadSingle());
			if (type == typeof(float)) return package.ReadSingle();
			if (type == typeof(string)) return package.ReadString();
			throw new InvalidDataException("Unsupported AllInOne setting type");
		}
	}

	[HarmonyPatch]
	internal class VersionCheck
	{
		private static readonly HashSet<VersionCheck> versionChecks;

		private static readonly Dictionary<string, string> notProcessedNames;

		public string Name;

		private string? displayName;

		private string? currentVersion;

		private string? minimumRequiredVersion;

		public bool ModRequired = true;

		private string? ReceivedCurrentVersion;

		private string? ReceivedMinimumRequiredVersion;

		private readonly ConfigSchemaSync.ClientVersions<ZRpc> ValidatedClients = new();

		internal static void ClearClients()
		{
			foreach (var check in versionChecks) check.ValidatedClients.Clear();
		}

		private ConfigSync? ConfigSync;

		public string DisplayName
		{
			get
			{
				return displayName ?? Name;
			}
			set
			{
				displayName = value;
			}
		}

		public string CurrentVersion
		{
			get
			{
				return currentVersion ?? "0.0.0";
			}
			set
			{
				currentVersion = value;
			}
		}

		public string MinimumRequiredVersion
		{
			get
			{
				return minimumRequiredVersion ?? (ModRequired ? CurrentVersion : "0.0.0");
			}
			set
			{
				minimumRequiredVersion = value;
			}
		}

		private static void PatchServerSync()
		{
			Patches patchInfo = PatchProcessor.GetPatchInfo(AccessTools.DeclaredMethod(typeof(ZNet), "Awake"));
			if (patchInfo != null && patchInfo.Postfixes.Count((Patch p) => p.PatchMethod.DeclaringType == typeof(ConfigSync.RegisterRPCPatch)) > 0)
			{
				return;
			}
			Harmony harmony = new Harmony("org.bepinex.helpers.ServerSync");
			foreach (Type item in from t in typeof(ConfigSync).GetNestedTypes(BindingFlags.NonPublic).Concat(new Type[1] { typeof(VersionCheck) })
				where t.IsClass
				select t)
			{
				harmony.PatchAll(item);
			}
		}

		static VersionCheck()
		{
			versionChecks = new HashSet<VersionCheck>();
			notProcessedNames = new Dictionary<string, string>();
			typeof(ThreadingHelper).GetMethod("StartSyncInvoke").Invoke(ThreadingHelper.Instance, new object[1]
			{
				new Action(PatchServerSync)
			});
		}

		public VersionCheck(string name)
		{
			Name = name;
			ModRequired = true;
			versionChecks.Add(this);
		}

		public VersionCheck(ConfigSync configSync)
		{
			ConfigSync = configSync;
			Name = ConfigSync.Name;
			versionChecks.Add(this);
		}

		public void Initialize()
		{
			ReceivedCurrentVersion = null;
			ReceivedMinimumRequiredVersion = null;
			if (ConfigSync != null)
			{
				Name = ConfigSync.Name;
				DisplayName = ConfigSync.DisplayName;
				CurrentVersion = ConfigSync.CurrentVersion;
				MinimumRequiredVersion = ConfigSync.MinimumRequiredVersion;
				ModRequired = ConfigSync.ModRequired;
			}
		}

		private bool IsVersionOk()
		{
			if (ReceivedMinimumRequiredVersion == null || ReceivedCurrentVersion == null)
			{
				return !ModRequired;
			}
			return ConfigSchemaSync.MeetsVersion(CurrentVersion, ReceivedMinimumRequiredVersion) &&
				ConfigSchemaSync.MeetsVersion(ReceivedCurrentVersion, MinimumRequiredVersion);
		}

		private string ErrorClient()
		{
			if (ReceivedMinimumRequiredVersion == null)
			{
				return Loc.T("server.missing", DisplayName);
			}
			return ConfigSchemaSync.MeetsVersion(CurrentVersion, ReceivedMinimumRequiredVersion)
					? Loc.T("server.newer", DisplayName, ReceivedCurrentVersion, CurrentVersion)
					: Loc.T("server.older", DisplayName, ReceivedMinimumRequiredVersion, CurrentVersion);
		}

		private string ErrorServer(ZRpc rpc)
		{
			return string.Format("Disconnecting {0}. Required version of {1}: {2}.", rpc.GetSocket().GetHostName(), DisplayName, MinimumRequiredVersion);
		}

		private string Error(ZRpc? rpc = null)
		{
			return (rpc == null) ? ErrorClient() : ErrorServer(rpc);
		}

		private static VersionCheck[] GetFailedClient()
		{
			return versionChecks.Where((VersionCheck check) => !check.IsVersionOk()).ToArray();
		}

		private static VersionCheck[] GetFailedServer(ZRpc rpc)
		{
			return versionChecks.Where((VersionCheck check) => check.ModRequired && !check.ValidatedClients.Contains(rpc)).ToArray();
		}

		private static void Logout()
		{
			Game.instance.Logout();
			AccessTools.DeclaredField(typeof(ZNet), "m_connectionStatus").SetValue(null, ZNet.ConnectionStatus.ErrorVersion);
		}

		private static void DisconnectClient(ZRpc rpc)
		{
			rpc.Invoke("Error", 3);
		}

		private static void CheckVersion(ZRpc rpc, ZPackage pkg)
		{
			CheckVersion(rpc, pkg, null);
		}

		private static void CheckVersion(ZRpc rpc, ZPackage pkg, Action<ZRpc, ZPackage>? original)
		{
			string text = pkg.ReadString();
			string text2 = pkg.ReadString();
			string text3 = pkg.ReadString();
			bool flag = false;
			foreach (VersionCheck versionCheck in versionChecks)
			{
				if (text == versionCheck.Name)
				{
					if (!ZNet.instance || ZNet.instance.HaveStopped || !rpc.IsConnected() ||
						(!ZNet.instance.IsServer() && !global::ServerSync.ConfigSync.AcceptServer(rpc))) return;
					AllInOne.AllInOnePlugin.Log.LogInfo("Received " + versionCheck.DisplayName + " version " + text3 + " and minimum version " + text2 + " from the " + (ZNet.instance.IsServer() ? "client" : "server") + ".");
					if (ZNet.instance.IsServer())
					{
						versionCheck.ValidatedClients.Update(rpc, versionCheck.CurrentVersion, versionCheck.MinimumRequiredVersion, text3, text2);
					}
					else
					{
						versionCheck.ReceivedMinimumRequiredVersion = text2;
						versionCheck.ReceivedCurrentVersion = text3;
					}
					flag = true;
				}
			}
			if (flag)
			{
				return;
			}
			pkg.SetPos(0);
			if (original != null)
			{
				original(rpc, pkg);
				if (pkg.GetPos() == 0)
				{
					notProcessedNames[text] = text3;
				}
			}
		}

		[HarmonyPatch(typeof(ZNet), "RPC_PeerInfo")]
		[HarmonyPrefix]
		private static bool RPC_PeerInfo(ZRpc rpc, ZNet __instance)
		{
			VersionCheck[] array = (__instance.IsServer() ? GetFailedServer(rpc) : GetFailedClient());
			if (array.Length == 0)
			{
				return true;
			}
			VersionCheck[] array2 = array;
			foreach (VersionCheck versionCheck in array2)
			{
				AllInOne.AllInOnePlugin.Log.LogWarning(versionCheck.Error(rpc));
			}
			if (__instance.IsServer())
			{
				DisconnectClient(rpc);
			}
			else
			{
				Logout();
			}
			return false;
		}

		[HarmonyPatch(typeof(ZNet), "OnNewConnection")]
		[HarmonyPrefix]
		private static void RegisterAndCheckVersion(ZNetPeer peer, ZNet __instance)
		{
			notProcessedNames.Clear();
			IDictionary dictionary = (IDictionary)typeof(ZRpc).GetField("m_functions", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(peer.m_rpc);
			if (dictionary.Contains("ServerSync VersionCheck".GetStableHashCode()))
			{
				object obj = dictionary["ServerSync VersionCheck".GetStableHashCode()];
				Action<ZRpc, ZPackage> action = (Action<ZRpc, ZPackage>)obj.GetType().GetField("m_action", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(obj);
				peer.m_rpc.Register("ServerSync VersionCheck", delegate(ZRpc rpc, ZPackage pkg)
				{
					CheckVersion(rpc, pkg, action);
				});
			}
			else
			{
				peer.m_rpc.Register<ZPackage>("ServerSync VersionCheck", CheckVersion);
			}
			foreach (VersionCheck versionCheck in versionChecks)
			{
				versionCheck.Initialize();
				if (versionCheck.ModRequired || __instance.IsServer())
				{
					AllInOne.AllInOnePlugin.Log.LogInfo("Sending " + versionCheck.DisplayName + " version " + versionCheck.CurrentVersion + " and minimum version " + versionCheck.MinimumRequiredVersion + " to the " + (__instance.IsServer() ? "client" : "server") + ".");
					ZPackage zPackage = new ZPackage();
					zPackage.Write(versionCheck.Name);
					zPackage.Write(versionCheck.MinimumRequiredVersion);
					zPackage.Write(versionCheck.CurrentVersion);
					peer.m_rpc.Invoke("ServerSync VersionCheck", zPackage);
				}
			}
		}

		[HarmonyPatch(typeof(ZNet), "Disconnect")]
		[HarmonyPrefix]
		private static void RemoveDisconnected(ZNetPeer peer, ZNet __instance)
		{
			if (!__instance.IsServer())
			{
				global::ServerSync.ConfigSync.DisconnectServer(peer.m_rpc);
				return;
			}
			foreach (VersionCheck versionCheck in versionChecks)
			{
				versionCheck.ValidatedClients.Remove(peer.m_rpc);
			}
		}

		[HarmonyPatch(typeof(FejdStartup), "ShowConnectError")]
		[HarmonyPostfix]
		private static void ShowConnectionError(FejdStartup __instance)
		{
			if (!__instance.m_connectionFailedPanel.activeSelf || ZNet.GetConnectionStatus() != ZNet.ConnectionStatus.ErrorVersion)
			{
				return;
			}
			bool flag = false;
			VersionCheck[] failedClient = GetFailedClient();
			if (failedClient.Length != 0)
			{
				string text = string.Join("\n", failedClient.Select((VersionCheck check) => check.Error()));
				TMP_Text connectionFailedError = __instance.m_connectionFailedError;
				connectionFailedError.text = connectionFailedError.text + "\n" + text;
				flag = true;
			}
			foreach (KeyValuePair<string, string> item in notProcessedNames.OrderBy<KeyValuePair<string, string>, string>((KeyValuePair<string, string> kv) => kv.Key))
			{
				if (!__instance.m_connectionFailedError.text.Contains(item.Key))
				{
					TMP_Text connectionFailedError2 = __instance.m_connectionFailedError;
					connectionFailedError2.text += Loc.T("server.required", item.Key, item.Value);
					flag = true;
				}
			}
			if (flag)
			{
				RectTransform component = __instance.m_connectionFailedPanel.transform.Find("Image").GetComponent<RectTransform>();
				Vector2 sizeDelta = component.sizeDelta;
				sizeDelta.x = 675f;
				component.sizeDelta = sizeDelta;
				__instance.m_connectionFailedError.ForceMeshUpdate();
				float num = __instance.m_connectionFailedError.renderedHeight + 105f;
				RectTransform component2 = component.transform.Find("ButtonOk").GetComponent<RectTransform>();
				component2.anchoredPosition = new Vector2(component2.anchoredPosition.x, component2.anchoredPosition.y - (num - component.sizeDelta.y) / 2f);
				sizeDelta = component.sizeDelta;
				sizeDelta.y = num;
				component.sizeDelta = sizeDelta;
			}
		}
	}
}
