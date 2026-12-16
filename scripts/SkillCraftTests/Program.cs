using System;
using AllInOne.SkillFeatures;

static void Check(bool pass, string message)
{
    if (!pass) throw new InvalidOperationException(message);
}

Check(CraftRewardRules.Yield(1, 50, 5, true) == 0, "Single-output recipe must honor safe yield.");
Check(CraftRewardRules.Yield(2, 1, 4, false) == 0, "Never clone non-stackable gear.");
Check(CraftRewardRules.Yield(3, 50, 4, true) == 1, "Safe yield is capped per operation.");
Check(CraftRewardRules.Yield(3, 50, 4, false) == 4, "Configured yield without safety cap.");
Check(CraftRewardRules.Refund(20, 3, 2, false) == 3, "Mastery and regular refunds cannot add twice.");
Check(CraftRewardRules.Refund(20, 0, 2, true) == 0, "Discounted gear never receives Material Mastery.");
Check(CraftRewardRules.Refund(20, 1, 2, false) == 2, "Keep the stronger refund.");
Check(CraftRewardRules.Refund(1, 12, 3, false) == 1, "Refund cannot exceed the cost.");
Check(CraftRewardRules.Refund(0, 1, 2, false) == 0, "No-cost crafts cannot trigger a refund.");
var payment = new CraftPayment<int>();
var recipe = new[] { 10, 4 };
var luckyCraft = new[] { 0, recipe[1] };
foreach (bool containers in new[] { false, true })
{
    payment.Record(luckyCraft, !containers, containers);
    var paid = payment.Take();
    Check(CraftRewardRules.Refund(paid[0], 5, 2, false) == 0 && paid[1] == 4 && recipe[0] == 10,
        "LuckyCraft exempts only the free ingredient without changing the recipe.");
    Check(payment.Take() == null, "The same payment cannot grant another refund.");
}
payment.Record(recipe, true, false);
payment.Record(luckyCraft, false, false);
Check(payment.Take() == null, "A cancelled or failed payment cannot reuse an earlier debit.");
var streak = new CookingStreak();
float batch = streak.Earn(2, 1, 10, 4, 4, .1f, 1);
streak.Reset();
float queue = 0;
for (int i = 0; i < 4; i++) queue += streak.Earn(2, 1, 10, 1, 1, .1f, 1);
Check(Math.Abs(batch - queue) < .0001f && Math.Abs(batch - 4.6f) < .0001f, "Batch XP must equal separate crafts.");
Check(streak.Earn(2, 2, 10, 0, 1, .1f, 1) == 0 && streak.Count == 4, "Cancelled craft cannot advance a streak.");
Check(streak.Earn(2, 14, 10, 1, 1, .1f, 1) == 1, "Expired streak.");
Check(streak.Earn(3, 15, 10, 1, 1, .1f, 1) == 1, "Different player.");
streak.Reset();
Check(streak.Earn(3, 16, 10, 1, 1, .1f, 1) == 1, "Different world.");
Check(CraftRewardRules.CookTime(10, 1, .1f, .2f, false) == 9f, "Apply cooking speed after station speed.");
Check(CraftRewardRules.CookTime(10, 1, .1f, .2f, true) == 21f, "Burn grace extends the safe period separately.");
Check(CraftRewardRules.CookTime(10, 0, .1f, .2f, true) == 20f, "No skill matches vanilla burn threshold.");
Check(CraftRewardRules.CookTime(10, float.NaN, .1f, .2f, false) == 10f, "Reject invalid levels.");
Check(CraftRewardRules.CookTime(10, 12, .1f, .2f, false) == 9f, "Clamp remote skill factors.");
Console.WriteLine("Skill crafting reward tests passed.");
