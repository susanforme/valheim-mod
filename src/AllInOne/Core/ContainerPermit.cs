namespace AllInOne;

// A reply applies only to the requested ownership epoch. An object can change
// hands and return to the same peer before the late update commits the action.
internal struct ContainerPermit(int token, int chestRevision, int actorRevision, float deadline)
{
	internal int Token { get; } = token;
	internal bool Granted { get; private set; }

	internal bool Approve(int reply)
	{
		if (reply == 0 || reply != Token || Granted) return false;
		return Granted = true;
	}

	internal bool Valid(int currentChest, int currentActor, float now) =>
		Granted && now < deadline && currentChest == chestRevision && currentActor == actorRevision;
}
