using System;

namespace DreadRifts.Runtime;

[Serializable]
public sealed class ItemReceipt
{
	public string World = "";
	public string Run = "";
	public string Id = "";
	public bool Completed;
}
