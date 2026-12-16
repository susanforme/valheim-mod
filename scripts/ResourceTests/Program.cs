using System;
using System.Collections.Generic;
using AllInOne;

static void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
}

foreach (float invalid in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
{
    Check(!WorldRange.Finite(invalid) && !WorldRange.Finite((double)invalid) && !WorldRange.Positive(invalid),
        "invalid scalar passed range checks");
    Check(!WorldRange.Finite(invalid, 0, 0) && !WorldRange.Finite(0, invalid, 0) && !WorldRange.Finite(0, 0, invalid),
        "invalid component passed range checks");
}
Check(WorldRange.Finite(-float.MaxValue, float.MaxValue) && WorldRange.Finite(float.MaxValue, float.MaxValue, 0) &&
      WorldRange.Finite(double.MaxValue), "validate components independently without overflow or narrowing");
Check(WorldRange.Positive(float.Epsilon) && !WorldRange.Positive(0) && !WorldRange.Positive(-1),
    "positive range excludes zero and negative values");
Check(WorldRange.Near(3, 4, 0, 5), "boundary must be inclusive");
Check(!WorldRange.Near(3, 4, 0, 4.99f) && !WorldRange.Near(0, 0, 0, -1), "outside or invalid radius");
Check(!WorldRange.Near(float.NaN, 0, 0, 100) && !WorldRange.Near(1, 0, 0, float.PositiveInfinity),
    "non-finite point or radius");
Check(!WorldRange.Near(float.MaxValue, float.MaxValue, 0, float.MaxValue), "float square overflow");
Check(WorldSave.IsLegacyBlueprint("house.vtbp", "vtbp 2"), "old blueprint");
Check(!WorldSave.IsLegacyBlueprint("house.aiobp", "vtbp 2") &&
      !WorldSave.IsLegacyBlueprint("house.vtbp", "vtbp 3"), "unrecognized blueprint must not load");
var smelter = new ZDO();
smelter.Set("vt_hold_prefab", "Iron");
smelter.Set("vt_hold_count", 4);
WorldSave.ImportHold(smelter);
Check(smelter.GetInt(SaveKeys.SmelterCount) == 0, "not owner");
smelter.Owner = true;
WorldSave.ImportHold(smelter);
Check(smelter.GetString(SaveKeys.SmelterPrefab) == "Iron" && smelter.GetInt(SaveKeys.SmelterCount) == 4, "legacy hold");
smelter.Set(SaveKeys.SmelterCount, 0);
smelter.Set(SaveKeys.SmelterPrefab, "");
WorldSave.ImportHold(smelter);
Check(smelter.GetInt(SaveKeys.SmelterCount) == 0 && smelter.GetInt("vt_hold_count") == 4, "duplicate hold or altered source");
var mixed = new ZDO { Owner = true };
mixed.Set("vt_hold_prefab", "Copper");
mixed.Set("vt_hold_count", 5);
mixed.Set(SaveKeys.SmelterPrefab, "Iron");
mixed.Set(SaveKeys.SmelterCount, 3);
WorldSave.ImportHold(mixed);
Check(mixed.GetInt(SaveKeys.SmelterCount) == 3 && mixed.GetString(SaveKeys.SmelterPrefab) == "Iron", "current hold wins");

var batch = new ResourceBatch<object, int, int>();
var station = new object();
var other = new object();
int attempts = 0, accepted = 0, unaffected = 0, errors = 0;
void Feed(object target)
{
    attempts++;
    if (batch.CanAutomate(11)) accepted++;
    if (batch.CanAutomate(12)) unaffected++;
}
void Fail(object _) => throw new InvalidOperationException();
void Error(Exception _) => errors++;
foreach (bool manualFirst in new[] { true, false })
{
    if (manualFirst) batch.Manual(11);
    batch.Defer(station, Feed);
    batch.Defer(station, Feed);
    if (!manualFirst) batch.Manual(11);
    Check(accepted == 0 && attempts == unaffected, "premature automatic commit");
    batch.Flush(Error);
    Check(accepted == 0 && batch.CanAutomate(11), "missed priority or stale claim");
}
Check(attempts == 2 && unaffected == 2, "duplicate work or unrelated chest blocked");
batch.Defer(station, Fail);
batch.Defer(station, Feed);
batch.Defer(other, Feed);
batch.Flush(Error);
Check(errors == 1 && attempts == 4 && accepted == 2, "isolated failures and independent stations");
batch.Manual(11);
batch.Defer(station, Feed);
batch.Reset();
batch.Flush(Error);
Check(batch.CanAutomate(11) && attempts == 4, "session state leaked");

batch.Defer(station, _ => batch.Defer(other, Feed));
batch.Flush(Error);
Check(attempts == 4, "reentrant requests must wait for the next turn");
batch.Flush(Error);
Check(attempts == 5 && accepted == 3, "reentrant request lost");
Check(ResourcePolicy.Range(0, 25) == 25 && ResourcePolicy.Range(2, 25) == 2, "per-station overrides");
Check(ResourcePolicy.Range(float.NaN, 25) == 0 && ResourcePolicy.Range(-1, 25) == 0 &&
      ResourcePolicy.Range(0, float.PositiveInfinity) == 0, "malformed ranges fail closed");
Check(ResourcePolicy.Reserve(null, true) && !ResourcePolicy.Reserve(false, true)
    && ResourcePolicy.Reserve(true, false), "reservation inheritance");

batch.Defer(station, Feed);
batch.Defer(other, Feed);
batch.Flush(Error, (target, _) => target != station);
Check(attempts == 6, "destroyed stations must be skipped");
Console.WriteLine("Resource priority, isolation, reentry, cleanup, inheritance and invalid range checks passed.");

class ZDO
{
    public bool Owner;
    public bool IsOwner() => Owner;
    public bool IsValid() => true;
    private readonly Dictionary<string, object> values = new();
    public void Set(string key, object value) => values[key] = value;
    public bool GetBool(string key) => values.GetValueOrDefault(key) is true;
    public string GetString(string key) => values.GetValueOrDefault(key) as string ?? "";
    public int GetInt(string key, int fallback = 0) => values.GetValueOrDefault(key) is int n ? n : fallback;
}
