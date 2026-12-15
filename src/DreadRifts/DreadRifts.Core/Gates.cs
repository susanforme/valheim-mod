using System.Collections.Generic;
using System.Linq;

namespace DreadRifts.Core;

public static class Gates
{
	public static GateState Register(WorldState world, string id, Position position)
	{
		Expedition.Require(!string.IsNullOrWhiteSpace(id), "⟦dr_error_002⟧");
		GateState gateState = world.Gates.FirstOrDefault((GateState x) => x.Id == id);
		if (gateState != null)
		{
			return gateState;
		}
		gateState = new GateState
		{
			Id = id,
			Position = position.Copy()
		};
		world.Gates.Add(gateState);
		return gateState;
	}

	public static int ReserveGuardian(GateState gate, long nowMs, long warningDelayMs = 8000L)
	{
		Expedition.Require(!gate.GuardianAlive, "⟦dr_error_003⟧");
		Expedition.Require(nowMs >= gate.RecallAvailableAtMs, "⟦dr_error_004⟧");
		Expedition.Require(warningDelayMs >= 0 && warningDelayMs <= 60000, "⟦dr_error_005⟧");
		checked
		{
			long guardianSpawnAtMs = nowMs + warningDelayMs;
			gate.GuardianGeneration++;
			gate.GuardianAlive = true;
			gate.GuardianNetworkId = "";
			gate.GuardianSpawnAtMs = guardianSpawnAtMs;
			return gate.GuardianGeneration;
		}
	}

	public static void BindGuardian(GateState gate, int generation, string networkId)
	{
		Expedition.Require(gate.GuardianAlive && gate.GuardianGeneration == generation, "⟦dr_error_006⟧");
		Expedition.Require(!string.IsNullOrWhiteSpace(networkId), "⟦dr_error_007⟧");
		Expedition.Require(gate.GuardianNetworkId.Length == 0 || gate.GuardianNetworkId == networkId, "⟦dr_error_008⟧");
		gate.GuardianNetworkId = networkId;
	}

	public static KeyGrant[] DefeatGuardian(GateState gate, int generation, string networkId, Position deathPosition, IEnumerable<NearbyCharacter> nearby, float radius, long nowMs, long recallDelayMs)
	{
		Expedition.Require(radius > 0f && !float.IsNaN(radius) && !float.IsInfinity(radius), "⟦dr_error_009⟧");
		Expedition.Require(recallDelayMs >= 0, "⟦dr_error_010⟧");
		string deathId = gate.Id + ":" + generation;
		if (gate.IssuedGuardianDeaths.Contains(deathId))
		{
			return new KeyGrant[0];
		}
		Expedition.Require(gate.GuardianAlive && gate.GuardianGeneration == generation && gate.GuardianNetworkId.Length != 0 && gate.GuardianNetworkId == networkId, "⟦dr_error_011⟧");
		long recallAvailableAtMs = checked(nowMs + recallDelayMs);
		KeyGrant[] array = (from x in (from x in nearby
				where x.Connected && x.PlayerId != 0L && DistanceSquared(x.Position, deathPosition) <= (double)radius * (double)radius
				select x.PlayerId).Distinct()
			orderby x
			select x).ToArray().Select((long id, int index) => new KeyGrant
		{
			Id = deathId + ":" + index,
			GateId = gate.Id,
			CountedPlayerId = id,
			GuardianGeneration = generation
		}).ToArray();
		gate.IssuedGuardianDeaths.Add(deathId);
		gate.KeyGrants.AddRange(array);
		gate.GuardianAlive = false;
		gate.Unlocked = true;
		gate.RecallAvailableAtMs = recallAvailableAtMs;
		return array;
	}

	public static void ConfirmKeySpawn(GateState gate, string grantId, string networkId)
	{
		KeyGrant keyGrant = gate.KeyGrants.FirstOrDefault((KeyGrant x) => x.Id == grantId);
		Expedition.Require(keyGrant != null && !string.IsNullOrEmpty(networkId), "⟦dr_error_012⟧");
		Expedition.Require(!keyGrant.SpawnConfirmed || keyGrant.DropNetworkId == networkId, "⟦dr_error_013⟧");
		keyGrant.DropNetworkId = networkId;
		keyGrant.SpawnConfirmed = true;
	}

	public static RunState RecoverExpedition(WorldState world, GateState replacement, string runId, long playerId)
	{
		RunState run = world.Runs.FirstOrDefault((RunState x) => x.Id == runId);
		Expedition.Require(run != null, "⟦dr_error_014⟧");
		Expedition.RequireMember(run, playerId);
		Expedition.Require(!Expedition.IsCombat(run), "⟦dr_error_015⟧");
		Expedition.Require(replacement.Unlocked && (replacement.RunId.Length == 0 || replacement.RunId == runId), "⟦dr_error_016⟧");
		GateState gateState = world.Gates.FirstOrDefault((GateState x) => x.Id == run.GateId);
		if (gateState != null && gateState != replacement)
		{
			gateState.RunId = "";
		}
		replacement.RunId = run.Id;
		run.GateId = replacement.Id;
		return run;
	}

	private static double DistanceSquared(Position a, Position b)
	{
		double num = (double)a.X - (double)b.X;
		double num2 = (double)a.Y - (double)b.Y;
		double num3 = (double)a.Z - (double)b.Z;
		return num * num + num2 * num2 + num3 * num3;
	}
}
