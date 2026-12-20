using UnityEngine;

namespace EpicLoot.LootBeams;

public class LootBeam : MonoBehaviour
{
	internal ItemRarity? BeamRarity;

	internal GameObject OwnEffect;

	internal GameObject Beam;

	internal Color BeamColor;

	internal float DistanceSq;

	private void OnEnable()
	{
		LootBeamManager.Register(this);
	}

	private void OnDisable()
	{
		LootBeamManager.Unregister(this);
	}
}
