using UnityEngine;

namespace PlanBuild.Plans;

public class StopPlanCrystalStatusEffect : MonoBehaviour
{
	public void Awake()
	{
		if (!AllInOne.Settings.Dedicated && TryGetComponent<ZNetView>(out var view) && view.IsValid() && view.IsOwner())
		{
			PlanCrystalPrefab.ShowRealTextures = false;
			PlanManager.UpdateAllPlanPieceTextures();
		}
	}
}
