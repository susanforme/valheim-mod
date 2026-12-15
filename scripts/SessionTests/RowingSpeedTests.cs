using System;
using AllInOne.Sailing;

internal static class RowingSpeedTests
{
	internal static void Run()
	{
		static float Push(float push, float speed, float ratio, float scale = 1, float depth = -1) =>
			RowingSpeed.LimitPush(push, speed, ratio, .05f * scale, .001f / scale, depth, 2);

		static void Check(float expected, float actual)
		{
			if (!(Math.Abs(expected - actual) < .0001f))
				throw new Exception($"Expected rowing impulse {expected}, got {actual}.");
		}

		// Evaluate the vanilla wind and drag equations independently at the best wind angle.
		double dot = 4d / 9;
		double forwardForce = .05 * (1 - .3 * dot) * Math.Sqrt((1 + dot) / 2);
		float full = (float)Math.Sqrt(forwardForce / (.001 * .5));
		foreach (int direction in new[] { 1, -1 })
		{
			float impulse = direction * .2f;
			Check(impulse, Push(impulse, direction * full * 2, 0));
			Check(0, Push(impulse, direction * (full + 1), 1));
			Check(-impulse, Push(-impulse, direction * (full + 1), 1));
			foreach (float ratio in new[] { .5f, 1f, 1.25f, 3f })
			foreach (float scale in new[] { 1f, 1.25f })
			{
				float limit = full * scale * ratio;
				Check(impulse, Push(impulse, 0, ratio, scale));
				Check(.05f * direction, Push(impulse, direction * (limit - .05f), ratio, scale));
				Check(0, Push(impulse, direction * limit, ratio, scale));
			}
		}
		Check(0, Push(.2f, full * .8f, 1, depth: -3));
		Check(0, RowingSpeed.LimitPush(.2f, full, 1, .03f, .001f, -1, 2));
		Check(0, RowingSpeed.LimitPush(.2f, 0, 1, .05f, 0, -1, 2));
		Console.WriteLine("Full sail rowing limits, reverse thrust, hull parameters and speed scaling passed.");
	}
}
