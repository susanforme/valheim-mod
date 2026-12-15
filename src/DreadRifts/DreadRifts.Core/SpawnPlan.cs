using System;

namespace DreadRifts.Core;

[Serializable]
public sealed class SpawnPlan
{
	public string Id = "";
	public string Prefab = "";
	public int Level = 1;
	public bool Elite;
	public bool Boss;
}
