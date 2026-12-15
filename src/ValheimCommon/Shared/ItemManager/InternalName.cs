using System;

namespace ValheimCommon.ItemManager;

public class InternalName : Attribute
{
	public readonly string internalName;
	public InternalName(string internalName)
	{
		this.internalName = internalName;
	}
}
