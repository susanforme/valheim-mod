using System;
using System.Collections.Generic;
using System.IO;

namespace AllInOne;

// Index the registry, not the values: a world switch only invalidates the latter.
// Holds both normal ConfigEntry wrappers and external data entries.
internal sealed class ConfigSchemaSync
{
	private readonly Dictionary<(string Section, string Key), (object Target, Type WireType)> entries = new();
	internal int Count => entries.Count;

	internal void Register(string section, string key, object target, Type wireType, bool synchronized)
	{
		if (synchronized) entries[(section, key)] = (target, wireType);
		else entries.Remove((section, key));
	}

	internal object Lookup(string section, string key, Type wireType) =>
		entries.TryGetValue((section, key), out var item) && item.WireType == wireType ? item.Target : null;

	internal bool ValidCount(bool full, int count, bool versioned) =>
		full ? count == Count + (versioned ? 1 : 0) : count > 0 && count <= Count;

	// Do not allocate an array based on a count in the header. A contiguous
	// buffer is needed only once all the fragments have actually arrived.
	internal sealed class Fragments(int total)
	{
		private readonly Dictionary<int, byte[]> chunks = new();
		private int size;

		internal byte[] Add(int index, int count, byte[] bytes)
		{
			if (total < 2 || count != total || index < 0 || index >= total || chunks.ContainsKey(index) ||
				bytes == null || bytes.Length == 0 || bytes.Length > ChunkSize) throw new InvalidDataException();
			size = checked(size + bytes.Length);
			chunks.Add(index, bytes);
			if (chunks.Count < total) return null;
			var data = new byte[size];
			int offset = 0;
			for (int i = 0; i < total; i++)
			{
				var chunk = chunks[i];
				Buffer.BlockCopy(chunk, 0, data, offset, chunk.Length);
				offset += chunk.Length;
			}
			return data;
		}
	}

	internal const int ChunkSize = 250000;

	// PeerInfo can be canceled by another prefix. A queued sender must also
	// still belong to the world that produced its snapshot.
	internal static bool CanPublish(object origin, object current, bool accepted, bool ready) =>
		origin != null && ReferenceEquals(origin, current) && accepted && ready;

	internal static bool MeetsVersion(string actual, string minimum) =>
		System.Version.TryParse(actual, out var version) && System.Version.TryParse(minimum, out var required) && version >= required;

	// A peer can repeat or amend its version announcement during the handshake.
	// Only the last announcement counts, and a single disconnect revokes it.
	internal sealed class ClientVersions<T>
	{
		private readonly HashSet<T> approved = new();

		internal void Update(T peer, string server, string requiredClient, string client, string requiredServer)
		{
			if (MeetsVersion(server, requiredServer) && MeetsVersion(client, requiredClient))
				approved.Add(peer);
			else approved.Remove(peer);
		}

		internal bool Contains(T peer) => approved.Contains(peer);
		internal void Remove(T peer) => approved.Remove(peer);
		internal void Clear() => approved.Clear();
	}

	// An unfinished snapshot or fragment sequence must expire even if nothing else arrives.
	internal sealed class ReceiveTimeout
	{
		private float? deadline;
		internal void Wait(float now) => deadline ??= now + 60f;
		internal bool Expired(float now) => deadline.HasValue && now >= deadline.Value;
		internal void Clear() => deadline = null;
	}

	// Before PeerInfo, GetServerPeer may not have a ready peer yet. The RPC
	// explicitly marked as the server by OnNewConnection is already known.
	internal static bool FromServer(object sender, object registered, object current) =>
		sender != null && ReferenceEquals(sender, registered) && (current == null || ReferenceEquals(sender, current));
}
