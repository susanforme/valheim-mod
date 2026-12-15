using System.Collections.Generic;
internal static class SSU_State
{
	private static readonly Dictionary<int, bool> _secondaryDrawActive = new Dictionary<int, bool>();
	private static int Key(Player p)
	{
		if (!p)
		{
			return 0;
		}
		return p.GetInstanceID();
	}

	public static bool IsSecondaryDrawActive(Player p)
	{
		int key = Key(p);
		bool value;
		return _secondaryDrawActive.TryGetValue(key, out value) & value;
	}

	public static void SetSecondaryDrawActive(Player p, bool active)
	{
		int key = Key(p);
		if (active)
		{
			_secondaryDrawActive[key] = true;
		}
		else
		{
			_secondaryDrawActive.Remove(key);
		}
	}
}
