using HarmonyLib;

namespace EpicLoot.Adventure;

internal static class BountyTargetComponent
{
	[HarmonyPatch(typeof(Humanoid), "Start")]
	public static class Humanoid_Start_Patch
	{
		public static void Postfix(Humanoid __instance)
		{
			StartBountyTarget(__instance);
		}
	}

	[HarmonyPatch(typeof(Character), "Start")]
	public static class Character_Start_Patch
	{
		public static void Postfix(Character __instance)
		{
			StartBountyTarget(__instance);
		}
	}

	public const string BountyIDKey = "BountyID";

	public const string BountyDataKey = "BountyData";

	public const string BountyTargetKey = "BountyTarget";

	public const string MonsterIDKey = "MonsterID";

	public const string IsAddKey = "IsAdd";

	public const string BountyTargetNameKey = "BountyTargetName";

	private static void StartBountyTarget(Character instance)
	{
		ZDO zDO = ((instance.m_nview != null) ? instance.m_nview.GetZDO() : null);
		if (zDO != null && zDO.IsValid())
		{
			if (!string.IsNullOrEmpty(zDO.GetString("BountyTarget")))
			{
				EpicLoot.LogWarning("Destroying old bounty target: " + instance.name);
				zDO.SetOwner(ZDOMan.GetSessionID());
				instance.m_nview.Destroy();
			}
			else if (!instance.gameObject.GetComponent<BountyTarget>() && !string.IsNullOrEmpty(zDO.GetString("BountyID")))
			{
				instance.gameObject.AddComponent<BountyTarget>();
			}
		}
	}
}
