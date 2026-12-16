using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Quests.Wyrm;

internal sealed class EncounterSite
{
	internal enum Stage
	{
		Waiting,
		Gathering,
		Boiling,
		Fight,
		Done
	}

	internal Vector3 Center;

	internal float TriggerRadius = 15f;

	internal QuestDef Quest;

	internal int Step;

	internal Stage State;

	internal float Timer;

	internal bool Preview;

	internal Shoal Fish;

	internal Boil Bubbles;

	internal readonly List<Character> Monsters = new List<Character>();

	internal readonly List<ZDOID> MonsterIds = new List<ZDOID>();

	internal readonly List<float> LastDistance = new List<float>();

	internal readonly List<bool> Judged = new List<bool>();

	internal readonly List<float> GoneAt = new List<float>();

	internal readonly List<GameObject> Prefabs = new List<GameObject>();

	internal readonly List<Vector3> Offsets = new List<Vector3>();

	internal int Replaced;

	internal bool Missed;

	internal int Expected;

	internal int Key;

	internal bool KeepSurvivors;

	internal bool Restored;

	internal float WaterLevel()
	{
		return Floating.GetLiquidLevel(Center);
	}
}
