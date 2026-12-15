using System;
using DreadRifts.Core;

namespace DreadRifts.Runtime;

[Serializable]
public sealed class PendingRunTransfer
{
	public string Run = "";
	public Transfer Transfer;
}
