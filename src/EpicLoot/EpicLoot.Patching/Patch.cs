using System;
using Newtonsoft.Json.Linq;

namespace EpicLoot.Patching;

[Serializable]
public class Patch
{
	public int Priority = -1;

	public string Author = "";

	public string SourceFile = "";

	public string TargetFile = "";

	public string Path = "";

	public PatchAction Action;

	public bool Require;

	public string PropertyName = "";

	public JToken Value;

	public string[] MultiPropertyName;
}
