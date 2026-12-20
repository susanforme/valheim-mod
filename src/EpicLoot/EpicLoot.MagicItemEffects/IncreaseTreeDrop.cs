using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class IncreaseTreeDrop : IncreaseDrop
{
	[HarmonyPatch(typeof(TreeBase), "RPC_Damage")]
	public static class IncreaseTreeDrop_TreeBase_RPC_Damage_Patch
	{
		private static void Prefix(HitData hit)
		{
			_fellingBonus = Instance.BonusOf(hit.GetAttacker());
		}

		private static void Postfix(TreeBase __instance, HitData hit)
		{
			if (hit != null && !__instance.gameObject.activeSelf)
			{
				Vector3 position = __instance.transform.position + Vector3.up * __instance.m_spawnYOffset;
				Instance.Grant(hit.GetAttacker(), __instance.m_dropWhenDestroyed, position);
			}
		}

		private static void Finalizer()
		{
			_fellingBonus = 0f;
		}
	}

	[HarmonyPatch(typeof(TreeLog), "Destroy")]
	public static class IncreaseTreeDrop_TreeLog_Destroy_Patch
	{
		private static void Prefix(TreeLog __instance, HitData hitData, bool cheatedTool)
		{
			Character character = hitData?.GetAttacker();
			ZDO zDO = __instance.m_nview.GetZDO();
			float num = ((character != null) ? Instance.BonusOf(character) : (zDO?.GetFloat(FelledBonusKey) ?? 0f));
			Transform transform = __instance.transform;
			Vector3 position = transform.position + transform.up * Random.Range(0f - __instance.m_spawnDistance, __instance.m_spawnDistance) + Vector3.up * 0.3f;
			Instance.Grant(num, cheatedTool, __instance.m_dropWhenDestroyed, position, hitData);
			_fellingBonus = num;
		}

		private static void Finalizer()
		{
			_fellingBonus = 0f;
		}
	}

	[HarmonyPatch(typeof(TreeLog), "Awake")]
	public static class IncreaseTreeDrop_TreeLog_Awake_Patch
	{
		private static void Postfix(TreeLog __instance)
		{
			if (_fellingBonus > 0f && __instance.m_nview != null)
			{
				__instance.m_nview.GetZDO()?.Set(FelledBonusKey, _fellingBonus);
			}
		}
	}

	[HarmonyPatch(typeof(Destructible), "Destroy")]
	public static class IncreaseTreeDrop_Destructible_Destroy_Patch
	{
		private static void Prefix(Destructible __instance, HitData hit)
		{
			if (hit != null && __instance.GetDestructibleType() == DestructibleType.Tree)
			{
				DropOnDestroyed component = __instance.gameObject.GetComponent<DropOnDestroyed>();
				if (component != null)
				{
					Instance.Grant(hit.GetAttacker(), component.m_dropWhenDestroyed, IncreaseDrop.GroundedDropPosition(component));
				}
			}
		}
	}

	private static readonly int FelledBonusKey;

	private static float _fellingBonus;

	public static IncreaseTreeDrop Instance { get; private set; }

	static IncreaseTreeDrop()
	{
		FelledBonusKey = "el-tree-felled".GetStableHashCode();
		Instance = new IncreaseTreeDrop
		{
			MagicEffect = MagicEffectType.IncreaseTreeDrop,
			ZDOVar = "el-tree",
			LegacyValueScale = 10f,
			FillerItem = "Wood",
			BetterItems = new HashSet<string> { "Blackwood", "ElderBark", "FineWood", "Frostwood", "RoundLog", "YggdrasilWood" }
		};
	}
}
