using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class CreatureEntry
{
	internal CreatureDef Def;

	internal List<AttackDef> Attacks = new List<AttackDef>();

	internal GameObject Prefab;

	internal string Source;

	internal readonly List<string> Problems = new List<string>();

	internal readonly Dictionary<string, AnimationClip> Clips = new Dictionary<string, AnimationClip>();
}
