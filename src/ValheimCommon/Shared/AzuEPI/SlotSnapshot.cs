using System.Runtime.CompilerServices;
using JetBrains.Annotations;

namespace AzuEPI;

[PublicAPI]
internal struct SlotSnapshot
{
	public SlotDescriptor Descriptor { get; }
	public bool Occupied { get; }
	public Vector2i GridPos { get; }
	public int LinearGridIndex { get; }
	public SlotSnapshot(SlotDescriptor descriptor, bool occupied, Vector2i gridPos, int linearGridIndex)
	{
		Descriptor = descriptor;
		Occupied = occupied;
		GridPos = gridPos;
		LinearGridIndex = linearGridIndex;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool Validates(ItemDrop.ItemData item)
	{
		return API.SlotValidates(Descriptor.Index, item);
	}
}
