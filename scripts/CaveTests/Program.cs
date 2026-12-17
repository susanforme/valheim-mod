using AllInOne;
using AllInOne.Terrain.Caves.Voxels;

static void Require(bool valid, string message)
{
	if (!valid) throw new InvalidDataException(message);
}

// Fixture emitted by HearthBelow 0.7.1 CarveData.Serialize using Valheim 1.0.32.
// Covers all seven operation types plus box geometry and a 64-bit sequence.
var legacy = Convert.FromBase64String(
	"H4sIAAAAAAAEE+JkYGDgYGBg+PP//387mTv3mRggYIE9A8OMAwwMGxwZGA7YMzA0/P/7//9/e6gKRkYGBgHAHFBVKBz89///fweoCpA5AWgqGv6DgCNUBTMjA0MHmgqFgwwMDXYMDA0gG/cxMDjYg1zjBNXBwsDAsAJNR8N/kEsYGRgYnKGqWBkZGE6gqQKZCzJLwAHkLheoSjYGBoYXaCob/jMzMDC4QlUwMDEwsDii+xPZjQCHagcWQAEAAA==");
Require(SaveKeys.CaveOperations == "HearthBelow_VoxelOps" && CarveData.ZdoKey == -489220848, "legacy save key");
Require(CarveData.Read(legacy, out var operations) == CarveDataState.Ok && operations.Count == 8, "legacy operations");
for (int i = 0; i < operations.Count; i++)
{
	var op = operations[i];
	Require(op.Type == i % 7 && op.Shape == (i == 7 ? 2 : i % 2), "type and shape");
	Require(op.Id == i - 4 && op.Sequence == 12345678910L + i, "persistent identity");
	Require(op.Point.x == i + 1.25f && op.Point.y == -4.75f && op.Point.z == 22 && op.Radius == 1.5f, "position and extent");
	Require(op.FloorHeight == (i % 2 == 1 ? -10f : float.NegativeInfinity), "depth limit");
}
Require(operations[3].Depth == .75f && operations[5].Depth == .75f && operations[4].Power == 2.25f, "scoop and grade");
Require(operations[7].IsBox && operations[7].Direction.x == .25f, "unsupported rock removal");
// Compare the raw records because the gzip compressor can change across runtimes.
byte[] raw = Utils.Decompress(legacy);
Require(Utils.Decompress(CarveData.Serialize(operations)).SequenceEqual(raw), "byte-preserving replay");
var keys = operations.Select(x => x.DedupKey).ToHashSet();
Require(keys.Count == 8 && !keys.Add(operations[0].DedupKey), "duplicate operation");
var other = operations[0];
other.Point.x += 1;
Require(keys.Add(other.DedupKey), "id collision at another position");

var oldest = new ZPackage();
oldest.Write(1);
oldest.Write(1);
oldest.Write(-55);
oldest.Write(new UnityEngine.Vector3(1, -2, 3));
oldest.Write(1.5f);
Require(CarveData.Read(Utils.Compress(oldest.GetArray()), out var first) == CarveDataState.Ok &&
	first[0].Id == -55 && first[0].Sequence == 0 && first[0].Type == 0 && float.IsNegativeInfinity(first[0].FloorHeight), "v1 defaults");
Require(CarveData.Read(null, out _) == CarveDataState.Empty, "untouched zone");
Require(CarveData.Read(Utils.Compress(raw[..^1]), out _) == CarveDataState.Unreadable, "truncated operation");
BitConverter.GetBytes(int.MaxValue).CopyTo(raw, 4);
Require(CarveData.Read(Utils.Compress(raw), out _) == CarveDataState.Unreadable, "invalid count");
BitConverter.GetBytes(CarveData.Version + 1).CopyTo(raw, 0);
Require(CarveData.Read(Utils.Compress(raw), out _) == CarveDataState.Unreadable, "future format");
Console.WriteLine("Cave save compatibility passed");

var limit = Enumerable.Repeat(operations[3], 20_000).ToList();
Require(CarveData.Read(CarveData.Serialize(limit), out var loaded) == CarveDataState.Ok && loaded.Count == limit.Count, "largest valid cave payload");
limit.Add(operations[3]);
Require(CarveData.Read(CarveData.Serialize(limit), out _) == CarveDataState.Unreadable, "oversized cave payload");
var forged = Utils.Compress(new byte[1024 * 1024]);
BitConverter.GetBytes(8).CopyTo(forged, forged.Length - 4);
Require(BoundedCompression.GZip(forged, 1024) == null, "forged GZip length");
Require(BoundedCompression.GZip(legacy[..^4], 1_000_008) == null, "truncated GZip footer");
Console.WriteLine("Bounded cave decoding passed");

GroundChecks.Run();
