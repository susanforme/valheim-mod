using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

internal sealed class CoiledVenom : MonoBehaviour
{
	internal static int Count;

	internal ZDOID Attacker;

	internal float DoomThreshold;

	internal bool Tagged;

	internal bool Armed;

	internal float Added;

	internal float Carried;

	internal NineStepsDoom Doom;

	internal bool Doomed => Doom != null;

	[UsedImplicitly]
	private void Awake()
	{
		Count++;
	}

	[UsedImplicitly]
	private void OnDestroy()
	{
		Count--;
	}
}
