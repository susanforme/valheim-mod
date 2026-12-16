using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class MonsterInfo
{
	public string Prefab = "";

	public string Name = "";

	public float Health;

	public string Weak = "";

	public string Resists = "";

	public readonly List<string> Attacks = new List<string>();

	public string Found = "";

	public readonly List<DropInfo> Drops = new List<DropInfo>();

	public Sprite? Fallback;

	public bool FromPrefab;
}
