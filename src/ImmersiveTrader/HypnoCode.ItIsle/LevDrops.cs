using HarmonyLib;

namespace HypnoCode.ItIsle;

internal static class LevDrops
{
	[HarmonyPatch(typeof(ItemDrop), "Awake")]
	internal static class Float
	{
		private static void Postfix(ItemDrop __instance)
		{
			ZNetView component = __instance.GetComponent<ZNetView>();
			ZDO zDO = ((component != null && component.IsValid()) ? component.GetZDO() : null);
			if (zDO != null)
			{
				if (Breaking)
				{
					zDO.Set("it_lev_float", value: true);
				}
				if (zDO.GetBool("it_lev_float") && __instance.GetComponent<Floating>() == null)
				{
					__instance.gameObject.AddComponent<Floating>();
				}
			}
		}
	}

	internal static bool Breaking;

	private const string Key = "it_lev_float";
}
