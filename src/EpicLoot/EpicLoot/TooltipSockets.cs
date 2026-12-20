using System;
using System.Collections.Generic;

namespace EpicLoot;

[Serializable]
public class TooltipSockets
{
	public int Count;

	public int Used;

	public int Open;

	public List<TooltipSocket> Entries = new List<TooltipSocket>();
}
