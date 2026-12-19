using System;

namespace AllInOne.Display;

// Loss is in tenths of a percent. A missing estimate is a gap, never 0% or 100%.
internal struct SteamSamples
{
	private int count, reports;
	private long latency;
	private double loss;

	internal void Add(int ping, float local, float remote)
	{
		// ZSteamSocket zeroes every field if its call fails.
		if (ping < 0 || ping == 0 && local == 0 && remote == 0) return;
		latency += ping;
		count++;
		// Delivery observed by the remote peer describes our outgoing traffic.
		if (!(remote >= 0 && remote <= 1)) return;
		loss += 1d - remote;
		reports++;
	}

	internal int Ping => count == 0 ? -1 : (int)(latency / count);
	internal int Loss => reports == 0 ? -1 : (int)Math.Round(1000 * loss / reports);
}

internal struct PartyCounters
{
	private ulong sent, dropped;
	private bool started;

	internal int Sample(ulong totalSent, ulong totalDropped)
	{
		int result = -1;
		if (started && totalSent > sent && totalDropped >= dropped)
		{
			ulong packets = totalSent - sent;
			ulong missing = totalDropped - dropped;
			// Loss reports can lag behind sends, especially after a stall.
			if (missing <= packets) result = (int)Math.Round(1000d * missing / packets);
		}
		sent = totalSent;
		dropped = totalDropped;
		started = true;
		return result;
	}
}

internal sealed class LossHistory
{
	internal const int Capacity = 30;
	private readonly int[] samples = new int[Capacity];
	private int next, count, streak;

	internal int this[int column] => column < Capacity - count ? -1 : samples[(next + column) % Capacity];

	internal bool Push(int loss)
	{
		if (count > 0 && samples[(next + Capacity - 1) % Capacity] == loss)
		{
			if (streak == Capacity) return false;
			streak++;
		}
		else streak = 1;
		samples[next] = loss;
		next = (next + 1) % Capacity;
		if (count < Capacity) count++;
		return true;
	}

	internal void Clear() => next = count = streak = 0;
}
