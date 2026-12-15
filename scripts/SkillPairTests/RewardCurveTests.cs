using System;
using AllInOne.SkillFeatures;

internal static class RewardCurveTests
{
    private static void Equal(float expected, float actual, string scenario)
    {
        if (!(Math.Abs(expected - actual) < .00001f))
            throw new Exception($"{scenario}: expected {expected}, got {actual}");
    }

    internal static void Run()
    {
        foreach (var (level, progress) in new[] {
            (-1, 0f), (0, 0f), (1, .04f), (10, .4f), (15, .6f), (24, .96f),
            (25, 1f), (26, 1f), (100, 1f), (140, 1f) })
        {
            foreach (int threshold in new[] { 10, 15, 25 })
            {
                float factor = level / 100f;
                Equal(progress, RewardCurve.Jump(factor, true, 25, threshold, true), "Shared jump cap");
                Equal(progress, RewardCurve.Jump(factor, true, 25, threshold, false), "Normal jump cap");
                Equal(level < threshold ? 0f : Math.Min(1f, factor),
                    RewardCurve.Jump(factor, false, 25, threshold, false), "Original jump gates");
            }
            float speed = RewardCurve.JumpSpeedMultiplier(progress, 125, true);
            Equal(1f + .25f * progress, speed * speed, "Height, not velocity, scales linearly");
            Equal(1f + .25f * progress, RewardCurve.JumpSpeedMultiplier(progress, 125, false), "Legacy velocity");
            Equal(progress * .2f, RewardCurve.Fixed(level, 25, true) * .2f, "20% at 25");
            Equal(level >= 25 ? 1f : 0f, RewardCurve.Fixed(level, 25, false), "Fixed legacy unlock");
        }
        Equal(.5f, RewardCurve.Jump(.25f, true, 50, 10, false), "Custom shared level");
        Equal(.1f, RewardCurve.Jump(.025f, true, 25, 15, false), "Fractional level");
        Equal(1.4f, RewardCurve.Jump(1.4f, false, 25, 10, true), "Legacy uncapped");
        Equal(1f, RewardCurve.Fixed(0, 0, true), "Zero threshold grants full fixed bonus");
        Equal(0f, RewardCurve.Fixed(float.NaN, 25, true), "Invalid level");
        Equal(.4f, RewardCurve.Durability(.10f, 10, 25, true, false, false), "Fixed durability chance");
        Equal(.1f, RewardCurve.Durability(.10f, 10, 25, true, true, false), "No second multiplier");
        Equal(0f, RewardCurve.Durability(.10f, 10, 25, false, true, false), "Legacy durability locked");
        Equal(.5f, RewardCurve.Durability(.50f, 50, 25, false, true, false), "Legacy durability active");
        Equal(1f, RewardCurve.Scaled(1.4f, false), "Normal cap");
        Equal(1.4f, RewardCurve.Scaled(1.4f, true), "Explicit overcap");
        Equal(0f, RewardCurve.Scaled(-.5f, true), "No negative bonuses");

        long start = GC.GetAllocatedBytesForCurrentThread();
        float total = 0;
        for (int i = 0; i < 1_000_000; ++i)
        {
            int level = i % 101;
            total += RewardCurve.JumpSpeedMultiplier(RewardCurve.Jump(level / 100f, true, 25, 10, true), 125, true)
                + RewardCurve.Fixed(level, 25, true) + RewardCurve.Scaled(level / 100f, false);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        if (allocated != 0 || !(total > 0)) throw new Exception($"Reward curve allocation: {allocated} bytes");
        Console.WriteLine("Skill reward curves passed. 1,000,000 iterations, 0 managed bytes allocated.");
    }
}
