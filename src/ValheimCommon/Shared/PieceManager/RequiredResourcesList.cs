using System.Collections.Generic;
using JetBrains.Annotations;

namespace ValheimCommon.PieceManager;

[PublicAPI]
public class RequiredResourcesList
{
	public readonly List<Requirement> Requirements = new List<Requirement>();
	public void Add(string item, int amount, bool recover)
	{
		Requirements.Add(new Requirement
		{
			itemName = item,
			amount = amount,
			recover = recover
		});
	}
}
