using HarmonyLib;

namespace AllInOne.TerrainTools;

// Vanilla sends the original prefab hash, even if TerrainOp.Awake has already
// converted its height changes into cave edits on the initiating player.
[HarmonyPatch(typeof(TerrainComp), "RPC_ApplyOperation")]
internal static class TerrainOperationRpc
{
	internal static long? Sender { get; private set; }

	[HarmonyPrefix]
	private static void AllInOne_BeginOperation(long sender, out long? __state)
	{
		__state = Sender;
		Sender = sender;
	}

	[HarmonyFinalizer]
	private static void AllInOne_EndOperation(long? __state) => Sender = __state;
}
