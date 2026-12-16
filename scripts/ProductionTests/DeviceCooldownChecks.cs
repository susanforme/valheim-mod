namespace AllInOne.Stations;

// The linked DeviceCooldown.cs resolves this clock only in the test assembly.
sealed class Stopwatch
{
    internal static long Now;
    private long started;
    internal bool IsRunning { get; private set; }
    internal long ElapsedMilliseconds => Now - started;
    internal void Restart()
    {
        started = Now;
        IsRunning = true;
    }
}

static class DeviceCooldownChecks
{
    private static void Check(bool condition, string problem)
    {
        if (!condition) throw new InvalidOperationException(problem);
    }

    internal static void Run()
    {
        var view = new ZNetView();
        Settings.StationRules = true;
        Settings.Ready = false;
        Check(!DeviceSupply.CanRun(view), "Device ran before rule sync.");
        Settings.Ready = true;
        Settings.StationRules = false;
        Check(!DeviceSupply.CanRun(view), "Device ran while station rules were disabled.");
        Settings.StationRules = true;
        view.Valid = false;
        Check(!DeviceSupply.CanRun(view) && !DeviceSupply.CanRun(null), "Missing or invalid device accepted.");
        view.Valid = true;
        view.Owner = false;
        Check(!DeviceSupply.CanRun(view), "Remote-owned device accepted.");
        view.Owner = true;
        Check(DeviceSupply.CanRun(view), "Owner blocked after handoff.");

        int calls = 0;
        void Scan(Station station)
        {
            calls++;
            Stopwatch.Now += 25;
        }
        foreach (Station device in new Station[] { new Fireplace(), new CookingStation(), new Smelter(), new Fermenter() })
        {
            calls = 0;
            Stopwatch.Now = 0;
            DeviceSupply.SupplyWhenDue(device, Scan);
            Stopwatch.Now = 999;
            DeviceSupply.SupplyWhenDue(device, Scan);
            Check(calls == 1, "Early or missing initial supply.");
            Stopwatch.Now = 1000;
            DeviceSupply.SupplyWhenDue(device, Scan);
            if (device is Fermenter)
            {
                Check(calls == 1, "Fermenter ignored scan duration.");
                Stopwatch.Now = 1025;
                DeviceSupply.SupplyWhenDue(device, Scan);
                Check(calls == 1, "Fermenter restarted at 1000 ms.");
                Stopwatch.Now = 1026;
                DeviceSupply.SupplyWhenDue(device, Scan);
            }
            Check(calls == 2, "Wrong supply boundary.");
            DeviceSupply.SupplyWhenDue(new Fireplace { gameObject = device.gameObject }, Scan);
            Check(calls == 2, "Second component bypassed device cooldown.");
            DeviceSupply.SupplyWhenDue(new Fireplace(), Scan);
            Check(calls == 3, "Distinct devices shared a timer.");
            DeviceSupply.ResetCooldowns();
            DeviceSupply.SupplyWhenDue(device, Scan);
            Check(calls == 4, "Device cooldown leaked across sessions.");
        }
        DeviceSupply.ResetCooldowns();
        Settings.Ready = false;
        Console.WriteLine("Device authority, per-object cooldown, scan boundaries and session reset passed.");
    }
}
