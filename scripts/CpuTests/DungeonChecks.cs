// Offline feasibility check only. The game still runs Physics.ComputePenetration.
static class DungeonChecks
{
    readonly record struct Room(double X, double Y, double Z, double Angle)
    {
        internal double Span(double axis) =>
            X * Math.Abs(Math.Cos(Angle - axis)) + Z * Math.Abs(Math.Sin(Angle - axis));
    }

    internal static void Run()
    {
        var random = new System.Random(3421);
        Room Make(double shrink) => new((random.Next(1, 31) - shrink) / 2,
            (random.Next(1, 11) - shrink) / 2, (random.Next(1, 31) - shrink) / 2,
            random.NextDouble() * Math.PI);
        int rejected = 0, overlaps = 0;
        const double quarter = Math.PI / 2;
        for (int i = 0; i < 20000; ++i)
        {
            Room a = Make(0.1), b = Make(0);
            double x = random.NextDouble() * 64 - 32, z = random.NextDouble() * 64 - 32;
            double y = random.NextDouble() * 10 - 5;
            if (i % 5 == 0)
            {
                a = a with { Angle = 0 };
                b = b with { Angle = quarter };
                x = a.X + b.Z + (i % 3 - 1) * 0.00001;
                y = z = 0;
            }

            // Reference SAT on the local axes of both boxes, plus shared vertical.
            bool Separated(double axis) =>
                Math.Abs(x * Math.Cos(axis) + z * Math.Sin(axis)) > a.Span(axis) + b.Span(axis) + 1e-10;
            bool contact = Math.Abs(y) <= a.Y + b.Y && !Separated(a.Angle) && !Separated(b.Angle)
                && !Separated(a.Angle + quarter) && !Separated(b.Angle + quarter);
            if (contact) ++overlaps;

            // Hypothetical world-axis prefilter with a margin for near contact.
            if (Math.Abs(x) > a.Span(0) + b.Span(0) + 0.01 ||
                Math.Abs(z) > a.Span(quarter) + b.Span(quarter) + 0.01 ||
                Math.Abs(y) > a.Y + b.Y + 0.01)
            {
                ++rejected;
                if (contact) throw new Exception("Rejected overlapping room pair " + i);
            }
        }
        if (overlaps == 0 || rejected == 0) throw new Exception("Degenerate room sample");
        System.Console.WriteLine($"Dungeon model: {rejected}/20000 rejected, all {overlaps} contacts retained.");
    }
}
