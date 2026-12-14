using HarmonyLib;

namespace BetterArchery;

[HarmonyPatch(typeof(ObjectDB), "Awake")]
public static class ObjectDB_Awake_Patch
{
	public static void Postfix()
	{
		BetterArchery.TryRegisterItems();
		BetterArchery.TryRegisterRecipes();
	}
}
