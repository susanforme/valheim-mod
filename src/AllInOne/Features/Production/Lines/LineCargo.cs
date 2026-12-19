using System;
using System.Collections.Generic;
using System.IO;

namespace AllInOne;

// FIFO of produced goods. Never serialize a peer, Unity instance or localized label.
// A rejected remainder cannot enter routing a second time while waiting for a chest.
internal sealed class LineCargo
{
    // '$' is forbidden in names, so old saved routes remain unambiguous. Never
    // persist runtime ZDOIDs in cargo: resolve links again after a world reload.
    internal const string Graph = "$graph";

    internal sealed class Lot(string item, int amount, bool marked, string target)
    {
        internal readonly string Item = item;
        internal readonly bool Marked = marked;
        internal int Amount = amount;
        internal string Target = target;
    }

    internal readonly List<Lot> Lots = new();
    internal Lot Head => Lots.Count == 0 ? null : Lots[0];

    internal static bool Valid(string text, int limit)
    {
        if (text == null || text.Length > limit || text.Trim() != text) return false;
        for (int i = 0; i < text.Length; ++i)
        {
            char c = text[i];
            if (char.IsSurrogatePair(text, i)) { ++i; continue; }
            if (char.IsSurrogate(c) || c is '<' or '>' or '$' or '\u2028' or '\u2029' || char.IsControl(c) ||
                char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format) return false;
        }
        return true;
    }

    internal bool Add(string item, int count, bool marked, string target)
    {
        if (count is <= 0 or > 1000000 || string.IsNullOrEmpty(item) || item.Length > 128 ||
            target != Graph && !Valid(target, 64)) return false;
        foreach (var lot in Lots)
            if (lot.Item == item && lot.Target == target && lot.Marked == marked && lot.Amount <= 1000000 - count)
            {
                lot.Amount += count;
                return true;
            }
        if (Lots.Count >= 32) return false;
        Lots.Add(new Lot(item, count, marked, target));
        return true;
    }

    internal void Debit(int count)
    {
        if (count <= 0 || Head == null || count > Head.Amount) throw new ArgumentOutOfRangeException(nameof(count));
        Head.Amount -= count;
        if (Head.Amount == 0) Lots.RemoveAt(0);
    }

    internal byte[] Pack()
    {
        if (Lots.Count == 0) return Array.Empty<byte>();
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((byte)Lots.Count);
        foreach (var lot in Lots)
        {
            writer.Write(lot.Item);
            writer.Write(lot.Amount);
            writer.Write(lot.Marked);
            writer.Write(lot.Target);
        }
        return stream.ToArray();
    }

    internal static LineCargo Read(byte[] bytes)
    {
        var cargo = new LineCargo();
        if (bytes == null || bytes.Length == 0) return cargo;
        if (bytes.Length > 24576) return null;
        try
        {
            using var reader = new BinaryReader(new MemoryStream(bytes, false));
            int n = reader.ReadByte();
            if (n is < 1 or > 32) return null;
            for (int i = 0; i < n; ++i)
                if (!cargo.Add(reader.ReadString(), reader.ReadInt32(), reader.ReadBoolean(), reader.ReadString())) return null;
            return reader.BaseStream.Position == bytes.Length ? cargo : null;
        }
        catch (Exception e) when (e is IOException or FormatException or ArgumentException) { return null; }
    }

    internal static bool Prefer(int held, int capacity, float distance, int bestHeld, int bestCapacity, float bestDistance)
    {
        if (held < 0 || held >= capacity) return false;
        if (bestCapacity <= 0) return true;
        long difference = (long)held * bestCapacity - (long)bestHeld * capacity;
        return difference < 0 || difference == 0 && distance < bestDistance;
    }

    // A coalesced lot should not fill one empty destination before its peers.
    // Send at most that destination's share of the projected stock. Re-probe
    // before the next delivery as consumption can change other fill levels.
    internal static int Share(int amount, int held, int limit, long totalHeld, long totalLimit)
    {
        if (amount <= 0 || held < 0 || held >= limit || totalLimit <= 0) return 0;
        double fill = Math.Min(1d, (totalHeld + (double)amount) / totalLimit);
        return Math.Min(amount, Math.Max(1, (int)Math.Ceiling(fill * limit) - held));
    }
}
