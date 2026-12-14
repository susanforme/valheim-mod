using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal sealed class RiverShape : ITerrainPath, ITerrainShaper
{
	internal sealed class Reach
	{
		public RoadShape Channel;

		public bool Source;

		public bool Mouth;

		public bool Lip;

		public bool Foot;

		public Vector3 LipPoint;

		public Vector3 LipForward;

		public Vector3 FootPoint;

		public float PoolExtra;
	}

	internal sealed class Fall
	{
		public Vector3 Lip;

		public Vector3 Foot;

		public float HalfWidth;

		public float[] Profile;

		public float Height => Lip.y - Foot.y;

		public float Length => RoadShape.Flat(Lip, Foot);
	}

	internal const float Freeboard = 0.3f;

	private const float Crest = 1f;

	private const float OuterRun = 2f;

	private const float StripShare = 0.85f;

	internal const float MinFallHeight = 1f;

	private const float SheetLift = 0.15f;

	private const float NotchClear = 0.3f;

	internal const float ProfileStep = 0.5f;

	private const float PoolShare = 0.3f;

	private const float PoolExtraMax = 2f;

	private readonly List<Reach> reaches = new List<Reach>();

	private readonly List<Fall> falls = new List<Fall>();

	private readonly List<Vector3> points = new List<Vector3>();

	private readonly float minX;

	private readonly float maxX;

	private readonly float minZ;

	private readonly float maxZ;

	public readonly float HalfWidth;

	private readonly float sea;

	private const float SeaMargin = 0.05f;

	public readonly float Bank;

	public readonly float Depth;

	private const float RunInLength = 2.5f;

	public IReadOnlyList<Reach> Reaches => reaches;

	public bool Level { get; }

	public bool Closed { get; }

	public float MaxDig { get; }

	public IReadOnlyList<Fall> Falls => falls;

	public List<Vector3> Points => points;

	public float Length
	{
		get
		{
			float num = 0f;
			foreach (Reach reach in reaches)
			{
				num += reach.Channel.Length;
			}
			foreach (Fall fall in falls)
			{
				num += fall.Length;
			}
			return num;
		}
	}

	public float SlopeDegrees
	{
		get
		{
			float num = 0f;
			foreach (Reach reach in reaches)
			{
				num = Mathf.Max(num, reach.Channel.SlopeDegrees);
			}
			return num;
		}
	}

	public float EstimatedArea
	{
		get
		{
			float num = 0f;
			foreach (Reach reach in reaches)
			{
				num += reach.Channel.EstimatedArea;
			}
			foreach (Fall fall in falls)
			{
				num += fall.Length * (HalfWidth + Bank) * 2f;
			}
			return num;
		}
	}

	public Vector3 Centre
	{
		get
		{
			Vector3 vector = ((points.Count > 0) ? points[points.Count / 2] : Vector3.zero);
			return new Vector3((minX + maxX) * 0.5f, vector.y, (minZ + maxZ) * 0.5f);
		}
	}

	public float Radius => Mathf.Sqrt((maxX - minX) * (maxX - minX) + (maxZ - minZ) * (maxZ - minZ)) * 0.5f;

	public float TotalFall
	{
		get
		{
			if (points.Count < 2)
			{
				return 0f;
			}
			return points[0].y - points[points.Count - 1].y;
		}
	}

	public float StripHalfWidth => HalfWidth + Bank * 0.85f;

	public RiverShape(IList<Vector3> groundPoints, float halfWidth, float bank, float depth, float maxSlope, Func<float, float, float> groundAt, bool level = false, bool closed = false)
	{
		HalfWidth = Mathf.Max(0.5f, halfWidth);
		Bank = Mathf.Max(1f, bank);
		Depth = Mathf.Max(0.5f, depth);
		Level = level;
		Closed = level && closed && groundPoints.Count >= 3;
		sea = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : 30f);
		List<Vector3> list = new List<Vector3>(groundPoints.Count);
		float a = float.MaxValue;
		if (level)
		{
			foreach (Vector3 groundPoint in groundPoints)
			{
				a = Mathf.Min(a, groundPoint.y - Depth - 0.3f);
			}
		}
		foreach (Vector3 groundPoint2 in groundPoints)
		{
			if (!level)
			{
				a = Mathf.Min(a, groundPoint2.y - Depth - 0.3f);
			}
			float num = Mathf.Max(a, sea - Depth);
			list.Add(new Vector3(groundPoint2.x, num, groundPoint2.z));
			MaxDig = Mathf.Max(MaxDig, groundPoint2.y - num);
		}
		float steep = Mathf.Tan(Mathf.Clamp(maxSlope, 1f, 89f) * ((float)Math.PI / 180f));
		List<Vector3> list2 = new List<Vector3>();
		Reach reach = new Reach
		{
			Source = !Closed
		};
		for (int i = 0; i < list.Count; i++)
		{
			list2.Add(list[i]);
			bool flag = i == list.Count - 1;
			bool flag2 = !flag && !level && groundAt != null && IsFall(list[i], list[i + 1], steep);
			if (!flag && !flag2)
			{
				continue;
			}
			Fall fall = null;
			Vector3 vector = list[i];
			Vector3 vector2 = Vector3.forward;
			if (flag2)
			{
				vector2 = list[i + 1] - list[i];
				vector2.y = 0f;
				vector2 = ((vector2.sqrMagnitude > 1E-06f) ? vector2.normalized : Vector3.forward);
				fall = MakeFall(vector, list[i + 1], groundAt);
				float num2 = EdgeDistance(fall);
				if (num2 > 0.5f)
				{
					vector = new Vector3(vector.x + vector2.x * num2, vector.y, vector.z + vector2.z * num2);
					list2.Add(vector);
					fall = MakeFall(vector, list[i + 1], groundAt);
				}
				RunIn(list2, vector, vector2);
			}
			reach.Mouth = flag && !Closed;
			reach.Lip = flag2;
			reach.Channel = new RoadShape(list2, HalfWidth, Bank + 1f + 2f, Closed);
			if (flag2)
			{
				reach.LipPoint = vector;
				reach.LipForward = vector2;
			}
			reaches.Add(reach);
			if (flag2)
			{
				falls.Add(fall);
				reach = new Reach
				{
					Foot = true,
					FootPoint = list[i + 1],
					PoolExtra = Mathf.Min(fall.Height * 0.3f, 2f)
				};
				list2 = new List<Vector3>();
				float num3 = CliffBase(fall);
				if (fall.Length - num3 > 0.75f)
				{
					list2.Add(new Vector3(vector.x + vector2.x * num3, list[i + 1].y, vector.z + vector2.z * num3));
				}
			}
		}
		foreach (Reach reach2 in reaches)
		{
			points.AddRange(reach2.Channel.Points);
		}
		minX = (minZ = float.MaxValue);
		maxX = (maxZ = float.MinValue);
		foreach (Reach reach3 in reaches)
		{
			reach3.Channel.GetBounds(out var boundsMinX, out var boundsMaxX, out var boundsMinZ, out var boundsMaxZ);
			minX = Mathf.Min(minX, boundsMinX);
			maxX = Mathf.Max(maxX, boundsMaxX);
			minZ = Mathf.Min(minZ, boundsMinZ);
			maxZ = Mathf.Max(maxZ, boundsMaxZ);
		}
		float num4 = HalfWidth + Bank;
		foreach (Fall fall2 in falls)
		{
			minX = Mathf.Min(minX, Mathf.Min(fall2.Lip.x, fall2.Foot.x) - num4);
			maxX = Mathf.Max(maxX, Mathf.Max(fall2.Lip.x, fall2.Foot.x) + num4);
			minZ = Mathf.Min(minZ, Mathf.Min(fall2.Lip.z, fall2.Foot.z) - num4);
			maxZ = Mathf.Max(maxZ, Mathf.Max(fall2.Lip.z, fall2.Foot.z) + num4);
		}
	}

	private static void RunIn(List<Vector3> course, Vector3 lip, Vector3 along)
	{
		course.RemoveAt(course.Count - 1);
		while (course.Count > 0 && RoadShape.Flat(course[course.Count - 1], lip) < 3f)
		{
			course.RemoveAt(course.Count - 1);
		}
		if (course.Count > 0)
		{
			course.Add(new Vector3(lip.x - along.x * 2.5f, lip.y, lip.z - along.z * 2.5f));
		}
		course.Add(lip);
	}

	private bool IsFall(Vector3 upper, Vector3 lower, float steep)
	{
		float num = upper.y - lower.y;
		if (num >= 1f)
		{
			return num > RoadShape.Flat(upper, lower) * steep;
		}
		return false;
	}

	private Fall MakeFall(Vector3 lipBed, Vector3 footBed, Func<float, float, float> groundAt)
	{
		Vector3 vector = lipBed + Vector3.up * Depth;
		Vector3 vector2 = footBed + Vector3.up * Depth;
		float num = RoadShape.Flat(vector, vector2);
		int num2 = Mathf.Max(2, Mathf.CeilToInt(num / 0.5f) + 1);
		float[] array = new float[num2];
		float a = vector.y;
		for (int i = 0; i < num2; i++)
		{
			float t = ((num2 > 1) ? ((float)i / (float)(num2 - 1)) : 0f);
			float arg = Mathf.Lerp(vector.x, vector2.x, t);
			float arg2 = Mathf.Lerp(vector.z, vector2.z, t);
			float b = Mathf.Clamp(groundAt(arg, arg2) + 0.15f, vector2.y, vector.y);
			a = (array[i] = Mathf.Min(a, b));
		}
		array[0] = vector.y;
		array[num2 - 1] = vector2.y;
		return new Fall
		{
			Lip = vector,
			Foot = vector2,
			HalfWidth = HalfWidth,
			Profile = array
		};
	}

	private static float CliffBase(Fall made)
	{
		float result = made.Length;
		float num = made.Foot.y + 0.3f + 0.15f + 0.5f;
		int num2 = made.Profile.Length - 1;
		while (num2 >= 0 && !(made.Profile[num2] > num))
		{
			result = Mathf.Min(made.Length, (float)num2 * 0.5f);
			num2--;
		}
		return result;
	}

	private static float EdgeDistance(Fall made)
	{
		for (int i = 1; i < made.Profile.Length; i++)
		{
			if (made.Profile[i] < made.Lip.y - 0.05f)
			{
				return Mathf.Min(made.Length, (float)(i - 1) * 0.5f);
			}
		}
		return 0f;
	}

	public void GetBounds(out float boundsMinX, out float boundsMaxX, out float boundsMinZ, out float boundsMaxZ)
	{
		boundsMinX = minX;
		boundsMaxX = maxX;
		boundsMinZ = minZ;
		boundsMaxZ = maxZ;
	}

	public IEnumerable<Vector3> AccessPoints()
	{
		foreach (Reach reach in reaches)
		{
			foreach (Vector3 item in reach.Channel.AccessPoints())
			{
				yield return item;
			}
		}
		foreach (Fall made in falls)
		{
			yield return made.Lip;
			yield return (made.Lip + made.Foot) * 0.5f;
			yield return made.Foot;
		}
	}

	public List<RiverWater.Run> WaterSurface()
	{
		List<RiverWater.Run> list = new List<RiverWater.Run>(reaches.Count);
		Vector3 vector = Vector3.up * Depth;
		foreach (Reach reach in reaches)
		{
			RiverWater.Run run = new RiverWater.Run
			{
				Source = (reach.Source || reach.Foot),
				Mouth = reach.Mouth,
				CutEnd = reach.Lip,
				EndForward = (reach.Lip ? reach.LipForward : Vector3.zero)
			};
			foreach (Vector3 point in reach.Channel.Points)
			{
				run.Points.Add(point + vector);
			}
			list.Add(run);
		}
		return list;
	}

	public bool Target(float worldX, float worldZ, float currentHeight, out float targetHeight)
	{
		targetHeight = currentHeight;
		bool flag = false;
		float num = float.MaxValue;
		float num2 = float.MinValue;
		foreach (Reach reach in reaches)
		{
			if (ReachTarget(reach, worldX, worldZ, currentHeight, out var targetHeight2))
			{
				flag = true;
				num = Mathf.Min(num, targetHeight2);
				num2 = Mathf.Max(num2, targetHeight2);
			}
		}
		foreach (Fall fall in falls)
		{
			if (NotchTarget(fall, worldX, worldZ, currentHeight, out var targetHeight3))
			{
				flag = true;
				num = Mathf.Min(num, targetHeight3);
				num2 = Mathf.Max(num2, targetHeight3);
			}
		}
		if (!flag)
		{
			return false;
		}
		targetHeight = ((num < currentHeight) ? num : num2);
		return true;
	}

	private bool ReachTarget(Reach part, float worldX, float worldZ, float currentHeight, out float targetHeight)
	{
		if (!ShapeReach(part, worldX, worldZ, currentHeight, out targetHeight, out var waterLevel))
		{
			return false;
		}
		if (waterLevel <= sea + 0.05f && targetHeight > currentHeight)
		{
			targetHeight = currentHeight;
			return false;
		}
		return true;
	}

	private bool ShapeReach(Reach part, float worldX, float worldZ, float currentHeight, out float targetHeight, out float waterLevel)
	{
		targetHeight = currentHeight;
		waterLevel = float.MaxValue;
		if (!part.Channel.Nearest(worldX, worldZ, out var distance, out var height))
		{
			return false;
		}
		waterLevel = height + Depth;
		if (part.Lip && BeyondLip(part, worldX, worldZ))
		{
			return false;
		}
		float num = height + Depth + 0.3f;
		if (part.Foot)
		{
			float magnitude = new Vector2(worldX - part.FootPoint.x, worldZ - part.FootPoint.z).magnitude;
			height -= part.PoolExtra * (1f - Smooth(magnitude / (HalfWidth + 1f)));
		}
		float num2 = distance - HalfWidth;
		if (num2 <= 0f)
		{
			targetHeight = height;
			return true;
		}
		if (num2 <= Bank)
		{
			targetHeight = height + (Mathf.Max(currentHeight, num) - height) * Smooth(num2 / Bank);
			return true;
		}
		if (currentHeight >= num)
		{
			return false;
		}
		num2 -= Bank;
		if (num2 <= 1f)
		{
			targetHeight = num;
			return true;
		}
		num2 -= 1f;
		if (num2 >= 2f)
		{
			return false;
		}
		targetHeight = Mathf.Lerp(num, currentHeight, Smooth(num2 / 2f));
		return true;
	}

	private bool BeyondLip(Reach part, float worldX, float worldZ)
	{
		Vector3 lhs = new Vector3(worldX - part.LipPoint.x, 0f, worldZ - part.LipPoint.z);
		float num = HalfWidth + Bank + 1f + 2f + 1f;
		if (lhs.sqrMagnitude < num * num)
		{
			return Vector3.Dot(lhs, part.LipForward) > 0f;
		}
		return false;
	}

	private bool NotchTarget(Fall made, float worldX, float worldZ, float currentHeight, out float targetHeight)
	{
		targetHeight = currentHeight;
		Vector2 rhs = new Vector2(made.Foot.x - made.Lip.x, made.Foot.z - made.Lip.z);
		float magnitude = rhs.magnitude;
		if (magnitude < 0.01f)
		{
			return false;
		}
		rhs /= magnitude;
		Vector2 lhs = new Vector2(worldX - made.Lip.x, worldZ - made.Lip.z);
		float num = Vector2.Dot(lhs, rhs);
		float num2 = Mathf.Abs(lhs.x * rhs.y - lhs.y * rhs.x);
		float stripHalfWidth = StripHalfWidth;
		if (num < 0f || num > magnitude || num2 > stripHalfWidth + Bank)
		{
			return false;
		}
		float num3 = WaterPathAt(made, num) - 0.3f;
		float num4 = ((num2 <= stripHalfWidth) ? num3 : (num3 + (currentHeight - num3) * Smooth((num2 - stripHalfWidth) / Bank)));
		if (num4 >= currentHeight - 0.005f)
		{
			return false;
		}
		targetHeight = num4;
		return true;
	}

	internal static float WaterPathAt(Fall made, float s)
	{
		float num = made.Lip.y - LaunchBend(made.Height) * s * s;
		return Mathf.Max(num, SheetAt(made, s), made.Foot.y);
	}

	internal static float LaunchBend(float height)
	{
		float num = Mathf.Clamp(2f + height * 0.08f, 2f, 4.5f);
		return 9.81f / (2f * num * num);
	}

	internal static float SheetAt(Fall made, float s)
	{
		float[] profile = made.Profile;
		float num = Mathf.Clamp(s / 0.5f, 0f, profile.Length - 1);
		int num2 = Mathf.Min(Mathf.FloorToInt(num), profile.Length - 2);
		return Mathf.Lerp(profile[num2], profile[num2 + 1], num - (float)num2);
	}

	public bool Sample(float worldX, float worldZ, out float weight, out float surface)
	{
		weight = 0f;
		surface = 0f;
		return false;
	}

	public float PaintWeight(float worldX, float worldZ)
	{
		float num = 0f;
		foreach (Reach reach in reaches)
		{
			if (reach.Channel.Nearest(worldX, worldZ, out var distance, out var _) && (!reach.Lip || !BeyondLip(reach, worldX, worldZ)))
			{
				num = Mathf.Max(num, TerrainPath.Falloff(distance - StripHalfWidth, 1f));
			}
		}
		return num;
	}

	private static float Smooth(float t)
	{
		t = Mathf.Clamp01(t);
		return t * t * (3f - 2f * t);
	}
}
