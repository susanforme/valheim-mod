using System;
using HarmonyLib;

namespace HypnoCode.Dummy;

[HarmonyPatch(typeof(BaseAI), "IsEnemy", new Type[]
{
	typeof(Character),
	typeof(Character)
})]
internal static class EnemyPatch
{
	private static void Postfix(Character a, Character b, ref bool __result)
	{
		if (__result)
		{
			TrainingDummyBase trainingDummyBase = null;
			if (a != null)
			{
				trainingDummyBase = a.GetComponent<TrainingDummyBase>();
			}
			if (trainingDummyBase == null && b != null)
			{
				trainingDummyBase = b.GetComponent<TrainingDummyBase>();
			}
			if (!(trainingDummyBase == null))
			{
				__result = Training.Swinging(trainingDummyBase);
			}
		}
	}
}
