using BepInEx.Configuration;
using HypnoCode.Dummy;

namespace ImmersiveTrader.AfkTraining;

internal static class DummyConfig
{
	internal static ConfigEntry<bool> Enabled;

	internal static ConfigEntry<int> MinReputation;

	internal static ConfigEntry<string> ItemMinutes;

	internal static ConfigEntry<float> SegmentMinutes;

	internal static ConfigEntry<float> SkillBonus;

	internal static ConfigEntry<float> LowStamina;

	internal static ConfigEntry<float> ResumeStamina;

	internal static ConfigEntry<float> MaxDistance;

	internal static ConfigEntry<bool> PauseOnMove;

	private const string Section = "TrainingDummy";

	internal static void Bind(ConfigFile config)
	{
		Enabled = FixedSettings.Of("TrainingDummy", "Enabled", value: true);
		MinReputation = FixedSettings.Of("TrainingDummy", "MinReputation", 5);
		ItemMinutes = FixedSettings.Of("TrainingDummy", "Materials", "SurtlingCore=2,Ectoplasm=3,Guck=3,Ruby=4,AmberPearl=4,FlametalNew=5,SilverNecklace=5,Eitr=6,BlackCore=7,MoltenCore=9");
		SegmentMinutes = FixedSettings.Of("TrainingDummy", "SegmentMinutes", 10f);
		SkillBonus = config.Bind("General Settings", "TrainingDummy skill", 1.5f, new ConfigDescription("How much faster a skill rises on the training dummy than in a normal fight (1.5 = 50% more).", new AcceptableValueRange<float>(1f, 5f), ConfigLayout.Attr(80, admin: true)));
		LowStamina = FixedSettings.Of("TrainingDummy", "LowStamina", 0.1f);
		ResumeStamina = FixedSettings.Of("TrainingDummy", "ResumeStamina", 0.7f);
		MaxDistance = FixedSettings.Of("TrainingDummy", "MaxDistance", 3.2f);
		PauseOnMove = FixedSettings.Of("TrainingDummy", "PauseWhenYouMove", value: true);
		DummySettings.Log = Plugin.Log;
		DummySettings.ItemMinutes = ItemMinutes;
		DummySettings.SegmentMinutes = SegmentMinutes;
		DummySettings.SkillBonus = SkillBonus;
		DummySettings.LowStamina = LowStamina;
		DummySettings.ResumeStamina = ResumeStamina;
		DummySettings.PauseOnMove = PauseOnMove;
		DummySettings.Translate = Tr.T;
		DummySettings.Title = Tr.T("Trader Dummy");
		DummySettings.TitleCaps = Tr.T("TRADER DUMMY");
		DummySettings.HoverName = Tr.T("Training Dummy");
		DummySettings.NeedMaterials = Tr.T("Put your own materials into the dummy first (Add Fuel).");
		DummySettings.Stopped = Tr.T("Training stopped. The minutes that are left stay with you.");
		DummySettings.Full = Tr.T("You cannot carry more minutes.");
	}
}
