using System;

namespace EpicLoot.Config;

[Serializable]
public class ConfigVersionEntry
{
	public string Version = "";

	public string SourceHash = "";

	public string WrittenHash = "";

	public string Variant = "";

	public string DeclinedSourceHash = "";

	public string DeclinedVersion = "";
}
