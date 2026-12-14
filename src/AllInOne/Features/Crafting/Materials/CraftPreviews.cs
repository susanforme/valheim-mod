using System.Collections.Generic;

namespace AllInOne;

// A recipe list may change at a station switch without changing its length.
internal sealed class RecipeInputs<T> where T : class
{
	private readonly List<T> saved = new();

	internal void Save(List<T> inputs)
	{
		saved.Clear();
		saved.AddRange(inputs);
	}

	internal bool Matches(List<T> inputs)
	{
		if (saved.Count != inputs.Count) return false;
		for (int i = 0; i < inputs.Count; ++i)
			if (!ReferenceEquals(inputs[i], saved[i])) return false;
		return true;
	}

	internal void Clear() => saved.Clear();
}

internal readonly struct ReclaimSnapshot(int stack, int quality, int variant)
{
	internal bool Matches(int count, int tier, int style) =>
		count > 0 && count == stack && tier == quality && style == variant;
}
