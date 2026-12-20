using System;
using System.Collections.Generic;

namespace EpicLoot.QuickConfig;

internal sealed class ServerSaveResult
{
	internal readonly HashSet<string> Written = new HashSet<string>(StringComparer.Ordinal);

	internal readonly List<string> Notes = new List<string>();

	internal readonly List<string> Failures = new List<string>();

	internal bool Rewritten;
}
