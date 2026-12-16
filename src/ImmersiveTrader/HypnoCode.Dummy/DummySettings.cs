using System;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace HypnoCode.Dummy;

internal static class DummySettings
{
	internal static ManualLogSource Log;

	internal static ConfigEntry<string> ItemMinutes;

	internal static ConfigEntry<float> SegmentMinutes;

	internal static ConfigEntry<float> SkillBonus;

	internal static ConfigEntry<float> LowStamina;

	internal static ConfigEntry<float> ResumeStamina;

	internal static ConfigEntry<bool> PauseOnMove;

	internal static string Title = "Training Dummy";

	internal static string TitleCaps = "TRAINING DUMMY";

	internal static string HoverName = "Training Dummy";

	internal static string NeedMaterials = "Put materials into the dummy first.";

	internal static string Stopped = "Training stopped. The minutes that are left stay in the dummy.";

	internal static string Full = "The dummy is full.";

	internal static Func<string, string> Translate = (string s) => s;

	internal static string T(string english)
	{
		return Translate(english);
	}

	internal static string F(string english, params object[] args)
	{
		try
		{
			return string.Format(Translate(english), args);
		}
		catch (FormatException)
		{
			return string.Format(english, args);
		}
	}
}
