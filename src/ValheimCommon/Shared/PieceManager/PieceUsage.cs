using JetBrains.Annotations;

namespace ValheimCommon.PieceManager;

[PublicAPI]
public class PieceUsage
{
	public Piece.UsageTagFlags Tags;
	public void Add(Piece.UsageTagFlags tag)
	{
		Tags |= tag;
	}

	public void Set(Piece.UsageTagFlags tags)
	{
		Tags = tags;
	}
}
