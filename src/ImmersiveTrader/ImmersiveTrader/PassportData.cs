using System.Collections.Generic;

namespace ImmersiveTrader;

internal sealed class PassportData
{
	internal string Tag = "";

	internal long PlayerId;

	internal long Issued;

	internal List<PassportEntry> Entries = new List<PassportEntry>();

	internal string Payload = "";

	internal string MacMain = "";

	internal string MacWorld = "";
}
