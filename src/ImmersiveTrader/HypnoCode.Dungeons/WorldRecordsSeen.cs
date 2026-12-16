using HarmonyLib;

namespace HypnoCode.Dungeons;

[HarmonyPatch(typeof(ZDOMan), "AddIfPortal")]
internal static class WorldRecordsSeen
{
	private static void Postfix(ZDO zdo, int prefabHash)
	{
		WorldRecords.Saw(zdo, prefabHash);
	}
}
