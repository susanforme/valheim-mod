using HarmonyLib;

namespace BetterArchery;

[HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
public static class ObjectDB_CopyOtherDB_Patch
{
	public static void Postfix()
	{
		BetterArchery.TryRegisterItems();
		BetterArchery.TryRegisterRecipes();
	}
}
