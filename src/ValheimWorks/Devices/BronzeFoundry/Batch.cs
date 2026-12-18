using System;

namespace ValheimWorks;

// One ZDO long per furnace. Inputs remain in the hoppers until a batch finishes.
// Low bits: 6 copper, 5 tin, 5 bronze, 1 provenance flag. High bits: game-network seconds.
internal struct Batch
{
    internal const int CopperMax = 40, TinMax = 20, OutputMax = 20;
    internal int Copper, Tin, Bronze;
    internal bool Marked;
    internal long Started;
    internal readonly int Available => Math.Min(Copper / 2, Tin);
    internal readonly bool Working => Available > 0 && Bronze < OutputMax;
    internal readonly int NeedCopper => Math.Max(0, 2 - Copper);
    internal readonly int NeedTin => Math.Max(0, 1 - Tin);

    // Old saves may have independently filled hoppers. Top up to ONE more complete batch.
    internal readonly (int Copper, int Tin) NextCharge =>
        (Math.Max(0, 2 * (Available + 1) - Copper), Math.Max(0, Available + 1 - Tin));

    internal readonly long Pack() => (Started << 17) | (uint)(Copper | Tin << 6 | Bronze << 11 | (Marked ? 65536 : 0));

    internal static Batch Read(long data) => new()
    {
        Copper = (int)(data & 63), Tin = (int)(data >> 6 & 31),
        Bronze = (int)(data >> 11 & 31), Marked = (data & 65536) != 0, Started = data >> 17
    };

    internal bool Add(int copper, int tin, bool marked, long now)
    {
        if (copper < 0 || tin < 0 || copper > CopperMax - Copper || tin > TinMax - Tin ||
            (copper == 0 && tin == 0)) return false;
        bool wasWorking = Working;
        Copper += copper;
        Tin += tin;
        Marked |= marked;
        if (!wasWorking && Working) Started = now;
        return true;
    }

    internal void Advance(long now, int seconds)
    {
        if (!Working) return;
        if (now < Started) { Started = now; return; }
        int n = (int)Math.Min(Math.Min(Available, OutputMax - Bronze), (now - Started) / seconds);
        if (n == 0) return;
        Copper -= n * 2;
        Tin -= n;
        Bronze += n;
        Started = Working ? Started + n * seconds : 0;
    }

    internal void Drain(long now)
    {
        bool stalled = !Working;
        Bronze = 0;
        if (stalled && Working) Started = now;
        if (Copper == 0 && Tin == 0) Marked = false;
    }
}
