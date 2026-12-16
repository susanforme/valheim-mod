using System.Collections.Generic;

namespace ImmersiveTrader.Quests;

internal sealed class QuestDef
{
	public string Id;

	public string TraderId;

	private string title;
	public string Title { get => Tr.T(title); set => title = value; }

	private string description;
	public string Description { get => Tr.T(description); set => description = value; }

	public string PreReqId;

	private string lockedText;
	public string LockedText { get => Tr.T(lockedText); set => lockedText = value; }

	public int MinReputation;

	private string progressText;
	public string ProgressText { get => Tr.T(progressText); set => progressText = value; }

	private string completeText;
	public string CompleteText { get => Tr.T(completeText); set => completeText = value; }

	public bool LostSaid;

	private string lostText;
	public string LostText { get => Tr.T(lostText); set => lostText = value; }

	private string lostEndText;
	public string LostEndText { get => Tr.T(lostEndText); set => lostEndText = value; }

	public Dictionary<string, string> CompleteVariants = new Dictionary<string, string>();

	private string introVariant;
	public string IntroVariant { get => Tr.T(introVariant); set => introVariant = value; }

	public List<RewardDef> GiveOnAccept = new List<RewardDef>();

	public List<string> Requirements = new List<string>();

	public List<ObjectiveDef> Objectives = new List<ObjectiveDef>();

	public List<RewardDef> Rewards = new List<RewardDef>();
}
