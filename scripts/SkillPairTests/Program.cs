using System;
using AllInOne.SkillFeatures;

HaulingTests.Run();
RewardCurveTests.Run();
var rewards = new BreedingWindow();
if (rewards.Accept(0) || !rewards.Accept(1) || rewards.Accept(1) || !rewards.Accept(4) ||
    !rewards.Accept(2) || rewards.Accept(2) || !rewards.Accept(70) || rewards.Accept(3) || rewards.Accept(70))
    throw new Exception("Breeding rewards: replay, late delivery, or expired sequence");
rewards.Reset();
if (!rewards.Accept(1)) throw new Exception("Breeding reward from new server ignored");
int checks = 0;
void Check(bool expected, string scenario)
{
    if (!expected) throw new Exception(scenario);
    checks++;
}

// Jötunn 2.30.3 SkillConfig.Identifier derives saved UIDs from the absolute
// stable hash. Freeze the actual values here, independently of the registry.
foreach (var (identifier, uid, current, step) in new[]
{
    ("midnightsfx.hauling", 924814679, 15006, .1f),
    ("midnightsfx.voyager", 8168726, 15007, .15f),
    ("midnightsfx.animalwhisper", 810230043, 15008, .1f)
})
{
    Check(SkillPairs.LegacyId(current) == uid, identifier);
    Check(SkillPairs.LegacyName(current) == identifier, "canonical identifier");
    Check(Math.Abs(SkillPairs.LegacyAmount(current, 10f) - 10f * step) < .00001, "old XP step");
}
Check(SkillPairs.LegacyId(15005) == 0, "unrelated ID");
Check(SkillPairs.LegacyAmount(15005, 7) == 7, "unrelated XP");
Check(SkillPairs.PreferSource(55, 0, 54, 7), "higher old skill");
Check(!SkillPairs.PreferSource(51, 9, 52, 0), "higher new skill");
Check(SkillPairs.PreferSource(52, 3, 52, 1), "tie-break by progress");
Check(!SkillPairs.PreferSource(52, 3, 52, 3), "idempotent");
Check(!SkillPairs.PreferSource(float.NaN, 0, 1, 9), "invalid level");
Check(!SkillPairs.PreferSource(45, float.PositiveInfinity, 1, 9), "invalid progress");
Check(!SkillPairs.PreferSource(45, -1, 1, 9), "negative progress");
Check(SkillPairs.PreferSource(-5, 1, 0, 0), "negative skills plug-in with empty target");
Check(!SkillPairs.PreferSource(0, 0, -5, 1), "empty alias must not erase negative skill");
foreach (bool core in new[] { false, true })
foreach (bool perks in new[] { false, true })
{
    var policy = new SkillPairPolicy(core, perks);
    Check(policy.Enabled == (core || perks), "either source enables the skill");
    Check((policy.Core ? 1 : 0) + (policy.Fallback ? 1 : 0) == (policy.Enabled ? 1 : 0), "one overlapping reward");
    Check(policy.Perks == perks, "exclusive perks still apply when both are enabled");
}
var progress = new TamingReceipt();
Check(progress.Accept(.25f, .3f, false), "actual tame progress");
Check(!progress.Accept(.25f, .3f, false), "same progress repeated");
Check(!progress.Accept(.1f, .2f, false), "old progress out of order");
Check(!progress.Accept(.1f, .8f, false), "overlapping interval");
Check(!progress.Accept(.3f, .3f, false), "no change");
Check(!progress.Accept(0f, float.NaN, false), "invalid progress");
Check(!progress.Accept(.3f, .8f, true), "premature completion");
Check(progress.Accept(.3f, 1f, true), "completion");
Check(!progress.Accept(.3f, 1f, true), "duplicate completion");
Check(TamingReceipt.Amount(.75f, 1f, true, 16, 5) == 9, "one combined progress and completion award");
Check(TamingReceipt.Amount(.5f, .75f, false, 16, 5) == 4, "normal progress excludes completion");
Console.WriteLine($"{checks} merged skill ID, progress and XP checks passed.");
