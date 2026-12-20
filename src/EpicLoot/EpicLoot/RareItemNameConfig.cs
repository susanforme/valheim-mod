using System;
using System.Collections.Generic;

namespace EpicLoot;

[Serializable]
public class RareItemNameConfig
{
	public List<string> GenericPrefixes = new List<string>();

	public List<string> GenericSuffixes = new List<string>();
}
