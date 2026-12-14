namespace AllInOne.SkillFeatures;

internal enum SkillRecoveryMode
{
	[AllInOne.LocalizedDescription("extensions.enum.SkillRecoveryMode.Legacy")]
	Legacy,
	[AllInOne.LocalizedDescription("extensions.enum.SkillRecoveryMode.Off")]
	Off,
	[AllInOne.LocalizedDescription("extensions.enum.SkillRecoveryMode.SkillFloors")]
	SkillFloors,
	[AllInOne.LocalizedDescription("extensions.enum.SkillRecoveryMode.CatchUpXp")]
	CatchUpXp
}
