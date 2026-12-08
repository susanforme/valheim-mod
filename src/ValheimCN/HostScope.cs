using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;

namespace ValheimCN;

internal static class HostScope
{
	public static long Hits;

	public static long Blocks;

	public static long ObservedBlocks;

	private static readonly object Lk = new object();

	private static readonly List<string> Samples = new List<string>();

	private static readonly List<string> Observed = new List<string>();

	private const int MaxSamples = 12;

	public static string Report()
	{
		if (Hits == 0L && Blocks == 0L && ObservedBlocks == 0L)
		{
			return "点级约束(homes): 本会话无样本";
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("点级约束(homes): 命中 ").Append(Hits).Append(" / 拦截 ")
			.Append(Blocks);
		if (ObservedBlocks > 0)
		{
			stringBuilder.Append(" / ①层观测不符 ").Append(ObservedBlocks).Append("（不否决：字面量宿主≠显示点的固有偏差，2026-10-07 起仅记账）");
		}
		lock (Lk)
		{
			if (Samples.Count > 0)
			{
				stringBuilder.Append("  ── 被拦样本（②层无归属，上限 ").Append(12).Append("）──");
				for (int i = 0; i < Samples.Count; i++)
				{
					stringBuilder.AppendLine().Append("  ").Append(Samples[i]);
				}
			}
			if (Observed.Count > 0)
			{
				stringBuilder.Append("  ── ①层观测样本（上限 ").Append(12).Append("）──");
				for (int j = 0; j < Observed.Count; j++)
				{
					stringBuilder.AppendLine().Append("  ").Append(Observed[j]);
				}
			}
		}
		return stringBuilder.ToString();
	}

	public static bool Matches(string[] homes, string sample = null, bool observeOnly = false)
	{
		if (homes == null || homes.Length == 0)
		{
			return true;
		}
		StackTrace stackTrace;
		try
		{
			stackTrace = new StackTrace(fNeedFileInfo: false);
		}
		catch
		{
			return true;
		}
		for (int i = 0; i < stackTrace.FrameCount; i++)
		{
			MethodBase methodBase = stackTrace.GetFrame(i)?.GetMethod();
			if (methodBase == null)
			{
				continue;
			}
			string text = ((methodBase.DeclaringType != null) ? methodBase.DeclaringType.FullName : "") + "." + methodBase.Name;
			text = text.Replace('/', '+');
			foreach (string text2 in homes)
			{
				if (!string.IsNullOrEmpty(text2))
				{
					int num = text2.IndexOf(':');
					string text3 = ((num >= 0) ? text2.Substring(num + 1) : text2);
					text3 = text3.Replace('/', '+');
					if (text3.Length >= 4 && FrameMatches(text, text3))
					{
						Hits++;
						return true;
					}
				}
			}
		}
		if (observeOnly)
		{
			ObservedBlocks++;
			if (!string.IsNullOrEmpty(sample))
			{
				lock (Lk)
				{
					if (Observed.Count < 12)
					{
						Observed.Add((sample.Length > 90) ? sample.Substring(0, 90) : sample);
					}
				}
				string text4 = FirstHome(homes);
				string text5 = TopFrames(stackTrace);
				if (text4 != null)
				{
					ObservationLog.Append("homesObserved", (text5 == null) ? text4 : (text4 + " ⊕ " + text5), sample);
				}
			}
			return true;
		}
		Blocks++;
		if (!string.IsNullOrEmpty(sample))
		{
			lock (Lk)
			{
				if (Samples.Count < 12)
				{
					Samples.Add((sample.Length > 90) ? sample.Substring(0, 90) : sample);
				}
			}
			string text6 = FirstHome(homes);
			if (text6 != null)
			{
				ObservationLog.Append("homesBlocked", text6, sample);
			}
		}
		return false;
	}

	private static bool FrameMatches(string frame, string home)
	{
		if (string.IsNullOrEmpty(frame) || string.IsNullOrEmpty(home))
		{
			return false;
		}
		if (string.Equals(frame, home, StringComparison.Ordinal))
		{
			return true;
		}
		for (int num = frame.IndexOf(home, StringComparison.Ordinal); num >= 0; num = frame.IndexOf(home, num + 1, StringComparison.Ordinal))
		{
			bool num2 = num == 0 || IsNameBoundary(frame[num - 1]);
			int num3 = num + home.Length;
			if (num2)
			{
				if (num3 >= frame.Length)
				{
					return true;
				}
				if (IsNameBoundary(frame[num3]))
				{
					return true;
				}
				if (IsSynthetic(frame) || IsSynthetic(home))
				{
					if (frame[num3] == '<')
					{
						return true;
					}
					if (frame[num3] == 'b' && frame.Length - num3 >= 3 && frame[num3 + 1] == '_' && frame[num3 + 2] == '_')
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	private static bool IsNameBoundary(char c)
	{
		if (c != '.' && c != '+' && c != '/' && c != '<' && c != '>' && c != '`' && c != ',' && c != '(')
		{
			return c == ')';
		}
		return true;
	}

	private static bool IsSynthetic(string s)
	{
		if (s.IndexOf("b__", StringComparison.Ordinal) < 0)
		{
			return s.IndexOf("<>", StringComparison.Ordinal) >= 0;
		}
		return true;
	}

	private static string TopFrames(StackTrace st)
	{
		if (st == null)
		{
			return null;
		}
		StringBuilder stringBuilder = null;
		int num = 0;
		for (int i = 0; i < st.FrameCount; i++)
		{
			if (num >= 3)
			{
				break;
			}
			MethodBase methodBase = st.GetFrame(i)?.GetMethod();
			if (methodBase == null)
			{
				continue;
			}
			string text = ((methodBase.DeclaringType != null) ? methodBase.DeclaringType.FullName : "") + "." + methodBase.Name;
			if (!text.StartsWith("ValheimCN.", StringComparison.Ordinal) && !text.StartsWith("System.", StringComparison.Ordinal))
			{
				if (stringBuilder == null)
				{
					stringBuilder = new StringBuilder(160);
				}
				else
				{
					stringBuilder.Append(" < ");
				}
				stringBuilder.Append(text.Replace('/', '+'));
				num++;
			}
		}
		return stringBuilder?.ToString();
	}

	private static string FirstHome(string[] homes)
	{
		for (int i = 0; i < homes.Length; i++)
		{
			if (!string.IsNullOrEmpty(homes[i]))
			{
				int num = homes[i].IndexOf(':');
				if (num < 0)
				{
					return homes[i];
				}
				return homes[i].Substring(num + 1);
			}
		}
		return null;
	}
}
