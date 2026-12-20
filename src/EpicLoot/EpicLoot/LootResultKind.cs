using System;

namespace EpicLoot;

[Flags]
internal enum LootResultKind
{
	None = 0,
	Items = 1,
	Shards = 2,
	Unidentified = 4,
	Materials = 8,
	All = Items | Shards | Unidentified | Materials
}
