using System.Runtime.CompilerServices;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(Container), "Load")]
public static class Container_Load_Patch
{
	private static readonly ConditionalWeakTable<Container, StrongBox<uint>> WalkedRevision = new ConditionalWeakTable<Container, StrongBox<uint>>();

	public static void Postfix(Container __instance)
	{
		StrongBox<uint> value = WalkedRevision.GetValue(__instance, (Container _) => new StrongBox<uint>(uint.MaxValue));
		if (value.Value == __instance.m_lastRevision)
		{
			return;
		}
		value.Value = __instance.m_lastRevision;
		foreach (ItemDrop.ItemData item in __instance.m_inventory.m_inventory)
		{
			item.InitializeCustomData();
		}
	}
}
