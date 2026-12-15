using System;

namespace DreadRifts.Core;

[Serializable]
public sealed class ItemPayload
{
	public string Data = "";
	public string Prefab = "";
	public string DisplayName = "";
	public string Fingerprint = "";
	public int Quantity;
	public ItemPayload Copy()
	{
		return new ItemPayload
		{
			Data = Data,
			Prefab = Prefab,
			DisplayName = DisplayName,
			Fingerprint = Fingerprint,
			Quantity = Quantity
		};
	}

	public void Validate()
	{
		Expedition.Require(Quantity > 0 && !string.IsNullOrWhiteSpace(Prefab) && !string.IsNullOrEmpty(Data) && !string.IsNullOrEmpty(Fingerprint), "⟦dr_error_043⟧");
	}
}
