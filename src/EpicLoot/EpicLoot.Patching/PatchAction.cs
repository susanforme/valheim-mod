using System;

namespace EpicLoot.Patching;

[Serializable]
public enum PatchAction
{
	None,
	Add,
	Overwrite,
	Remove,
	Append,
	AppendAll,
	InsertBefore,
	InsertAfter,
	RemoveAll,
	Merge,
	MultiAdd
}
