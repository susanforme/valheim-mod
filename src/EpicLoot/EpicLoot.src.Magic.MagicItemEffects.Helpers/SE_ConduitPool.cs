using EpicLoot.MagicItemEffects.Shards;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public class SE_ConduitPool : StatusEffect
{
	public override string GetIconText()
	{
		return Conduit.GetPoolText();
	}

	public override bool IsDone()
	{
		return !Conduit.IsActive(Player.m_localPlayer);
	}
}
