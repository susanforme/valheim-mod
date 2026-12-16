using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

internal sealed class SeaEvent
{
	internal int Index;

	internal bool Storm;

	internal SeaKind Kind;

	internal Vector3 Pos;

	internal float Yaw;

	internal bool Discharges;

	internal bool Drowned;

	internal bool Fader;

	internal bool Fog;

	internal bool Keeper;

	internal int Pirates;

	internal int Tier;

	internal bool Ended;

	internal double Start;

	internal double EndedAt;

	internal double WaveAt;

	internal bool Forced;

	internal bool WaveDone;

	internal ZDOID Ship = ZDOID.None;

	internal SeaContractWish Contract;

	internal SeaDen Den;

	internal ZDOID IslandId = ZDOID.None;

	internal Vector3 Course;

	internal readonly HashSet<long> Locked = new HashSet<long>();

	internal readonly List<ZDOID> Parts = new List<ZDOID>();

	internal float Born;

	internal float Over;

	internal Vector3 Along => Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;

	internal Vector3 Across => Quaternion.Euler(0f, Yaw, 0f) * Vector3.right;

	internal float Strength
	{
		get
		{
			float num = Mathf.Clamp01((Time.time - Born) / 20f);
			if (!Ended)
			{
				return num;
			}
			return num * Mathf.Clamp01(1f - (Time.time - Over) / 20f);
		}
	}

	public override string ToString()
	{
		return "event #" + Index + " (" + (Storm ? "storm" : "calm") + ", " + Kind.ToString().ToLowerInvariant() + ((Kind == SeaKind.Pirates) ? (" " + SeaRules.PirateSetNames[Pirates]) : "") + ", tier " + Tier + ((!Storm) ? "" : (Discharges ? ", discharges" : ", normal storm")) + (Fog ? ", fog" : "") + (Drowned ? ", the drowned" : "") + (Fader ? " with Fader" : "") + ((Kind != SeaKind.Shoal) ? "" : (Keeper ? ", the fisherman" : ", a wreck")) + ((Den != null) ? (" (island" + Den.Island + ")") : "") + (Ended ? ", over" : "") + ") at " + Pos.x.ToString("0") + ", " + Pos.z.ToString("0");
	}

	internal void Write(ZPackage p, double now)
	{
		p.Write(Index);
		p.Write(Storm);
		p.Write((int)Kind);
		p.Write(Pos);
		p.Write(Yaw);
		p.Write(Discharges);
		p.Write(Drowned);
		p.Write(Fader);
		p.Write(Fog);
		p.Write(Keeper);
		p.Write(Pirates);
		p.Write(Tier);
		p.Write((float)(now - Start));
		p.Write(Ended ? ((float)(now - EndedAt)) : (-1f));
	}

	internal static SeaEvent Read(ZPackage p)
	{
		SeaEvent seaEvent = new SeaEvent
		{
			Index = p.ReadInt(),
			Storm = p.ReadBool(),
			Kind = (SeaKind)p.ReadInt(),
			Pos = p.ReadVector3(),
			Yaw = p.ReadSingle(),
			Discharges = p.ReadBool(),
			Drowned = p.ReadBool(),
			Fader = p.ReadBool(),
			Fog = p.ReadBool(),
			Keeper = p.ReadBool(),
			Pirates = p.ReadInt(),
			Tier = p.ReadInt()
		};
		float num = p.ReadSingle();
		float num2 = p.ReadSingle();
		seaEvent.Born = Time.time - num;
		seaEvent.Ended = num2 >= 0f;
		seaEvent.Over = Time.time - Mathf.Max(0f, num2);
		return seaEvent;
	}
}
