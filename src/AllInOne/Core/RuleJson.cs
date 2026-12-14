using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AllInOne;

internal static class RuleJson
{
	// A single line for BepInEx. Unity's Json.NET lacks the one-argument overload.
	internal static string Compact(JObject rules) =>
		rules.ToString(Formatting.None, Array.Empty<JsonConverter>());
}
