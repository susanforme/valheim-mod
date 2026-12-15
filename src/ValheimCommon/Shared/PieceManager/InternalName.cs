using System;

namespace ValheimCommon.PieceManager;

public class InternalName : Attribute
{
	public readonly string internalName;
	public InternalName(string internalName)
	{
		this.internalName = internalName;
	}
}
