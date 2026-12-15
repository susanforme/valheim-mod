using DreadRifts.Core;

namespace DreadRifts.Runtime;

internal sealed class RiftSpawnContext
{
	internal string RunId;
	internal string ActorId;
	internal int Stage;
	internal int Floor;
	internal int Attempt;
	internal RunState Resolve()
	{
		if (!Plugin.Instance)
		{
			return null;
		}
		RunState runState = Plugin.Instance.Server.FindRun(RunId) ?? Plugin.Instance.Client.Run;
		if (runState == null || !(runState.Id == RunId) || runState.Stage != Stage || runState.Level != Floor || runState.Attempt != Attempt || !Expedition.IsCombat(runState))
		{
			return null;
		}
		return runState;
	}

	internal static RiftSpawnContext FromActor(Character character)
	{
		RiftActor riftActor = (character ? character.GetComponent<RiftActor>() : null);
		if (!riftActor || !riftActor.View || !riftActor.View.IsValid() || riftActor.RunId.Length == 0)
		{
			return null;
		}
		ZDO zDO = riftActor.View.GetZDO();
		return new RiftSpawnContext
		{
			RunId = riftActor.RunId,
			ActorId = riftActor.ActorId,
			Stage = zDO.GetInt("dr_stage"),
			Floor = zDO.GetInt("dr_floor"),
			Attempt = zDO.GetInt("dr_attempt")
		};
	}
}
