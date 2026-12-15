using System.Collections.Generic;
using System.Linq;

namespace DreadRifts.Core;

public sealed class PartyCircle
{
	public const long CountdownMs = 3000L;
	public const float Radius = 3f;
	private string token = "";
	private string roster = "";
	private readonly HashSet<long> armed = new HashSet<long>();
	private bool fired;
	public long EndsAtMs { get; private set; }
	public static CircleAction Action(RunState run)
	{
		if (run != null && run.HasCheckpoint)
		{
			ArenaSite arenaSite = ArenaSites.Current(run);
			if (arenaSite != null && arenaSite.Ready)
			{
				if (run.Phase != RunPhase.Ready && run.Phase != RunPhase.Failed)
				{
					if (run.Phase != RunPhase.Intermission || !NextLevelCircle.HasNext(run))
					{
						return CircleAction.None;
					}
					return CircleAction.Advance;
				}
				return CircleAction.Start;
			}
		}
		return CircleAction.None;
	}

	public static string Token(RunState run)
	{
		if (Action(run) != CircleAction.None)
		{
			string text = NextLevelCircle.Encounter(run);
			int phase = (int)run.Phase;
			return text + ":" + phase;
		}
		return "";
	}

	public static Position Center(RunState run)
	{
		if (Action(run) != CircleAction.None)
		{
			if (Action(run) != CircleAction.Start)
			{
				return ArenaSites.Current(run)?.Altar;
			}
			return ArenaSites.Current(run)?.ReadyCircle;
		}
		return null;
	}

	public static bool Contains(RunState run, Position position)
	{
		Position position2 = Center(run);
		if (position2 == null || position == null)
		{
			return false;
		}
		float num = position.X - position2.X;
		float num2 = position.Y - position2.Y;
		float num3 = position.Z - position2.Z;
		if (num * num + num3 * num3 <= 9f && num2 >= -0.5f)
		{
			return num2 <= 3f;
		}
		return false;
	}

	public CircleAction Update(RunState run, IEnumerable<CirclePresence> observations, long now, bool enabled)
	{
		string text = Token(run);
		if (token != text)
		{
			token = text;
			roster = "";
			armed.Clear();
			EndsAtMs = 0L;
			fired = false;
		}
		Member[] array = (from m in run.Members
			where m.Present && m.Connected
			orderby m.PlayerId
			select m).ToArray();
		string text2 = string.Join(",", array.Select((Member m) => m.PlayerId + ":" + m.Dead));
		if (text2 != roster)
		{
			roster = text2;
			EndsAtMs = 0L;
		}
		Dictionary<long, CirclePresence> dictionary = observations.ToDictionary((CirclePresence p) => p.PlayerId);
		foreach (Member member in run.Members)
		{
			member.Ready = false;
			if (text.Length == 0 || !member.Present || !member.Connected || member.Dead || !dictionary.TryGetValue(member.PlayerId, out var value) || value.Position == null)
			{
				armed.Remove(member.PlayerId);
				continue;
			}
			bool flag = Contains(run, value.Position);
			if (!flag)
			{
				armed.Add(member.PlayerId);
			}
			member.Ready = flag && armed.Contains(member.PlayerId) && value.Eligible;
		}
		if (!enabled || text.Length == 0 || array.Length == 0 || array.Any((Member m) => !m.Ready))
		{
			EndsAtMs = 0L;
		}
		else if (!fired && EndsAtMs == 0L)
		{
			EndsAtMs = checked(now + 3000);
		}
		run.CircleEndsAtMs = EndsAtMs;
		if (fired || EndsAtMs == 0L || now < EndsAtMs)
		{
			return CircleAction.None;
		}
		fired = true;
		return Action(run);
	}
}
