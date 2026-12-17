namespace AllInOne.CommunityPatch;

// A local in CreateObjectsSorted. The game finishes collecting all candidates
// before calling CreateObject. Never carry a prefab decision into the next pass
// or the distant loop, where collection and creation are interleaved.
internal struct NearPrefabScan
{
	private bool initialized, preserve;
	private int present;

	internal bool Skip(ZDO data)
	{
		if (data.Created) return true;
		if (!initialized)
		{
			preserve = Performance.Preserve.Value && ZNet.instance && ZNet.instance.IsServer();
			initialized = true;
		}
		if (!preserve || !data.Persistent) return false;
		int prefab = data.GetPrefab();
		if (prefab == 0 || prefab == present) return false;
		if (!ZNetScene.instance.GetPrefab(prefab)) return true;
		present = prefab;
		return false;
	}
}
