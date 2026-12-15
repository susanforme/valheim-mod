using System.Collections.Generic;
using JetBrains.Annotations;

namespace ValheimCommon.PieceManager;

[PublicAPI]
public class PieceTool
{
	public readonly HashSet<string> Tools = new HashSet<string>();
	public void Add(string tool)
	{
		Tools.Add(tool);
	}
}
