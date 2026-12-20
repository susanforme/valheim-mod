using System;
using System.Collections.Generic;

namespace EpicLoot.Patching;

[Serializable]
public class PatchFile
{
	public int Priority = 500;

	public string TargetFile = "";

	public string Author = "";

	public bool RequireAll;

	public List<Patch> Patches;
}
