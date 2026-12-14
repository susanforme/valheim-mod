namespace AllInOne.SkillFeatures;

// Bounded replay protection for grants from the current server. Nearby players
// receive only a subset of the server's sequence, so gaps are expected.
internal sealed class BreedingWindow
{
	private long highest;
	private ulong seen;

	internal bool Accept(long sequence)
	{
		if (sequence <= 0) return false;
		if (sequence > highest)
		{
			long gap = sequence - highest;
			seen = gap >= 64 ? 0 : seen << (int)gap;
			highest = sequence;
		}
		long age = highest - sequence;
		if (age >= 64) return false;
		ulong bit = 1UL << (int)age;
		if ((seen & bit) != 0) return false;
		seen |= bit;
		return true;
	}

	internal void Reset()
	{
		highest = 0;
		seen = 0;
	}
}
