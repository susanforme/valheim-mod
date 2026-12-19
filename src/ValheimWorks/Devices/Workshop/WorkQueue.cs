using System;
using System.Collections.Generic;
using System.IO;

namespace ValheimWorks;

// Each lot represents complete batches paid for at enqueue time. Changing Selected
// never changes a queued recipe, including the species and quality of a fish.
internal sealed class WorkQueue
{
    internal readonly struct Lot(string id, int count, bool marked)
    {
        internal readonly string Id = id;
        internal readonly int Count = count;
        internal readonly bool Marked = marked;
    }

    private readonly List<Lot> lots = new();
    internal IReadOnlyList<Lot> Lots => lots;
    internal string Selected = "";
    internal long Started { get; private set; }
    internal int Count { get; private set; }
    internal string Head => Count == 0 ? "" : lots[0].Id;
    internal string ProductRecipe { get; private set; } = "";
    internal int Output { get; private set; }
    internal bool Marked { get; private set; }
    internal readonly int Capacity;

    // Raw deliveries are not paid lots. Only the missing ingredients may be
    // charged to a chest or a player, and only after the entire recipe fits.
    internal readonly Dictionary<string, int> Delivered = new(StringComparer.Ordinal);
    internal bool DeliveryMarked;
    internal int Stored(string name) => Delivered.TryGetValue(name, out int n) ? n : 0;

    internal int Receive(string name, int unit, int amount, bool marked)
    {
        int held = Stored(name);
        if (string.IsNullOrEmpty(name) || name.Length > 128 || unit is <= 0 or > 10000 ||
            amount <= 0 || held == 0 && Delivered.Count >= 32) return 0;
        int accepted = Math.Min(amount, (Capacity - Count) * unit - held);
        if (accepted <= 0) return 0;
        Delivered[name] = held + accepted;
        DeliveryMarked |= marked;
        return accepted;
    }

    internal void Consume(string name, int amount)
    {
        int left = Stored(name) - amount;
        if (left > 0) Delivered[name] = left;
        else Delivered.Remove(name);
        if (Delivered.Count == 0) DeliveryMarked = false;
    }

    internal WorkQueue(WorkKind kind) => Capacity = kind is WorkKind.Fish or WorkKind.Prep ? 20 : 10;

    internal bool Enqueue(string id, bool marked, long now)
    {
        if (Count >= Capacity || string.IsNullOrEmpty(id)) return false;
        if (Count == 0) Started = now;
        int last = lots.Count - 1;
        if (last >= 0 && lots[last].Id == id && lots[last].Marked == marked)
            lots[last] = new Lot(id, lots[last].Count + 1, marked);
        else lots.Add(new Lot(id, 1, marked));
        Count++;
        return true;
    }

    // Coalesce consecutive batches for one outlet stack. The next recipe
    // keeps its elapsed time even when the previous output is awaiting storage.
    internal bool Advance(long now, int seconds, int amount)
    {
        if (Count == 0 || Output > 0 || seconds < 1 || amount is <= 0 or > 10000) return false;
        if (now < Started) { Started = now; return true; }
        int ready = (int)Math.Min((now - Started) / seconds, Count);
        if (ready <= 0) return false;
        ProductRecipe = Head;
        while (ready > 0 && Head == ProductRecipe)
        {
            var lot = lots[0];
            int n = Math.Min(ready, lot.Count);
            if (n == lot.Count) lots.RemoveAt(0);
            else lots[0] = new Lot(lot.Id, lot.Count - n, lot.Marked);
            Output += n * amount;
            Marked |= lot.Marked;
            Count -= n;
            ready -= n;
            Started = Count == 0 ? 0 : Started + n * seconds;
        }
        return true;
    }

    internal void Drain()
    {
        Output = 0;
        Marked = false;
        ProductRecipe = "";
    }

    internal byte[] Save()
    {
        using var bytes = new MemoryStream(96);
        using var writer = new BinaryWriter(bytes);
        writer.Write((byte)(Delivered.Count == 0 ? 1 : 2));
        writer.Write(Selected);
        writer.Write(Started);
        writer.Write(ProductRecipe);
        writer.Write(Output);
        writer.Write(Marked);
        writer.Write((byte)lots.Count);
        foreach (var lot in lots)
        {
            writer.Write(lot.Id);
            writer.Write((byte)lot.Count);
            writer.Write(lot.Marked);
        }
        if (Delivered.Count > 0)
        {
            writer.Write(DeliveryMarked);
            writer.Write((byte)Delivered.Count);
            foreach (var entry in Delivered)
            {
                writer.Write(entry.Key);
                writer.Write(entry.Value);
            }
        }
        return bytes.ToArray();
    }

    internal static WorkQueue Read(WorkKind kind, byte[] data)
    {
        var result = new WorkQueue(kind);
        if (data == null) return result;
        if (data.Length is < 1 or > 8192) return null;
        try
        {
            using var reader = new BinaryReader(new MemoryStream(data, false));
            int version = reader.ReadByte();
            if (version is not (1 or 2)) return null;
            result.Selected = reader.ReadString();
            result.Started = reader.ReadInt64();
            result.ProductRecipe = reader.ReadString();
            result.Output = reader.ReadInt32();
            result.Marked = reader.ReadBoolean();
            int n = reader.ReadByte();
            if (n > result.Capacity || result.Started < 0 || result.Output < 0 ||
                result.Output > result.Capacity * 10000 || (result.Output == 0) != (result.ProductRecipe.Length == 0)) return null;
            for (int i = 0; i < n; i++)
            {
                var lot = new Lot(reader.ReadString(), reader.ReadByte(), reader.ReadBoolean());
                if (lot.Id.Length == 0 || lot.Count == 0 || lot.Count > result.Capacity - result.Count) return null;
                result.lots.Add(lot);
                result.Count += lot.Count;
            }
            if (version == 2)
            {
                result.DeliveryMarked = reader.ReadBoolean();
                int size = reader.ReadByte();
                if (size is < 1 or > 32) return null;
                for (int i = 0; i < size; i++)
                {
                    string name = reader.ReadString();
                    int amount = reader.ReadInt32();
                    if (name.Length is < 1 or > 128 || amount is <= 0 or > 200000 || result.Delivered.ContainsKey(name)) return null;
                    result.Delivered.Add(name, amount);
                }
            }
            return reader.BaseStream.Position == data.Length ? result : null;
        }
        catch (Exception e) when (e is IOException or FormatException or ArgumentException) { return null; }
    }
}
