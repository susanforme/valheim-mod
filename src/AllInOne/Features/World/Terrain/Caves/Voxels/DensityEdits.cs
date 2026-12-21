using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using AllInOne.CommunityPatch;

namespace AllInOne.Terrain.Caves.Voxels;

internal partial class VoxelZone
{
	private static float OpFloorY(CarveOp operation)
	{
		if (!operation.IsCarve)
		{
			return float.MaxValue;
		}
		float num = operation.Point.y - operation.Reach - 3f;
		if (!float.IsNegativeInfinity(operation.FloorHeight))
		{
			return Mathf.Max(num, operation.FloorHeight - 3f);
		}
		return num;
	}

	public bool ApplyOp(CarveOp operation)
	{
		if (!AppliedKeys.Add(operation.DedupKey))
		{
			return false;
		}
		Operations.Add(operation);
		if (OpFloorY(operation) < Origin.y + 2f)
		{
			ForceRebuild();
			return true;
		}
		CarveDensity(operation, markDirty: true);
		TerrainDomain.SurfaceChanged(SourceHeightmap);
		return true;
	}

	public bool WouldChange(CarveOp operation)
	{
		return ApplyOpDensity(operation, 0, NX - 1, 0, NZ - 1, dryRun: true);
	}

	private void CarveDensity(CarveOp operation, bool markDirty, List<ReplayRange> plan = null)
	{
		// The ghost ring only receives dirty marks. Intersect the same bounds
		// with the owned columns for density writes and low-edge propagation.
		if (!ComputeOpBounds(operation, 0, NX - 1, 0, NZ - 1, false,
			out int x, out int y, out int z, out int endX, out int endY, out int endZ)) return;
		int firstX = Math.Max(x, 1), lastX = Math.Min(endX, _ownedMaximumX);
		int firstZ = Math.Max(z, 1), lastZ = Math.Min(endZ, _ownedMaximumZ);
		if (firstX <= lastX && firstZ <= lastZ)
		{
			if (plan == null) ApplySamples(operation, firstX, y, firstZ, lastX, endY, lastZ, false);
			else plan.Add(new ReplayRange(operation, firstX, y, firstZ, lastX, endY, lastZ));
			WritesLowX |= firstX <= 2;
			WritesLowZ |= firstZ <= 2;
		}
		MarkSampleRange(_carvedChunks, x, y, z, endX, endY, endZ);
		if (markDirty) MarkSampleRange(_dirty, x, y, z, endX, endY, endZ);
	}

	// Each X/Z column depends only on its previous layers, including the
	// floor search for smooth/raise. One worker owns every layer of a row
	// for the entire replay, in save order. Only the main thread marks meshes.
	private readonly struct ReplayRange(CarveOp op, int x, int y, int z, int endX, int endY, int endZ)
	{
		internal void Apply(VoxelZone zone, int worker, int stride)
		{
			int row = z + (worker + stride - z % stride) % stride;
			if (row <= endZ) zone.ApplySamples(op, x, y, row, endX, endY, endZ, false, stride);
		}
	}

	private bool ReplayStripes()
	{
		if (Operations.Count < 128 || CaveWork.ReplayFailed || !Rules.TerrainJobs.Active() || !CpuWork.TryEnter())
			return false;
		try
		{
			var plan = new List<ReplayRange>(Operations.Count);
			foreach (var op in Operations) CarveDensity(op, false, plan);
			if (plan.Count == 0) return true;
			// Workers never allocate a grid or touch the shared column list.
			bool sparse = Density == null;
			EnsureDensity();
			try
			{
				CpuWork.Run(CpuWork.Limit, worker =>
				{
					foreach (var range in plan) range.Apply(this, worker, CpuWork.Limit);
				});
			}
			catch (Exception)
			{
				// Parallel.For has joined all stripes. Restore the pristine grid
				// before reapplying the complete, potentially non-idempotent log.
				CaveWork.ReplayFailed = true;
				Density = null;
				Array.Clear(_changes, 0, _changes.Length);
				CpuWork.ReportFailure("VoxelZone.ReplayDensity");
				return false;
			}
			for (int column = 0; column < _changes.Length; column++)
				if (_changes[column]) _surfaceColumns.Add(column);
			if (sparse && _surfaceColumns.Count == 0) Density = null;
			return true;
		}
		finally { CpuWork.Leave(); }
	}

	internal static float OpExtentXZ(CarveOp operation)
	{
		if (operation.Type == 3)
		{
			return operation.Reach;
		}
		if (!operation.IsBox)
		{
			return operation.Radius;
		}
		return Mathf.Max(operation.Direction.x, operation.Direction.z);
	}

	private bool ReachesGridColumns(CarveOp operation)
	{
		float num = OpExtentXZ(operation);
		float num2 = operation.Point.x - (_zoneMinimumX - HorizontalSpacing);
		float num3 = operation.Point.z - (_zoneMinimumZ - HorizontalSpacing);
		if (Mathf.FloorToInt((num2 - num) / HorizontalSpacing) - 1 <= NX - 1 && Mathf.CeilToInt((num2 + num) / HorizontalSpacing) + 1 >= 0 && Mathf.FloorToInt((num3 - num) / HorizontalSpacing) - 1 <= NZ - 1)
		{
			return Mathf.CeilToInt((num3 + num) / HorizontalSpacing) + 1 >= 0;
		}
		return false;
	}

	private bool ComputeOpBounds(CarveOp operation, int minimumColumnX, int maximumColumnX, int minimumColumnZ, int maximumColumnZ, bool ownedOnly, out int minX, out int minY, out int minZ, out int maxX, out int maxY, out int maxZ)
	{
		float radius = operation.Radius;
		float num = OpExtentXZ(operation);
		float num2 = (operation.IsPlane ? 4.5f : radius);
		if (operation.IsBox)
		{
			num2 = operation.Direction.y;
		}
		if (operation.Type == 5)
		{
			num2 = Mathf.Max(num2, Mathf.Abs(operation.Depth) + 1.5f);
		}
		if (operation.Type == 3)
		{
			num2 = operation.Reach;
		}
		int b = (ownedOnly ? 1 : 0);
		int b2 = (ownedOnly ? _ownedMaximumX : (NX - 1));
		int b3 = (ownedOnly ? 1 : 0);
		int b4 = (ownedOnly ? _ownedMaximumZ : (NZ - 1));
		Vector3 vector = operation.Point - Origin;
		minX = Mathf.Max(Mathf.Max(minimumColumnX, b), Mathf.FloorToInt((vector.x - num) / HorizontalSpacing) - 1);
		maxX = Mathf.Min(Mathf.Min(maximumColumnX, b2), Mathf.CeilToInt((vector.x + num) / HorizontalSpacing) + 1);
		minY = Mathf.Max((operation.Type != 1) ? 2 : 0, Mathf.FloorToInt((vector.y - num2) / 1f) - 1);
		maxY = Mathf.Min(NY - 1, Mathf.CeilToInt((vector.y + num2) / 1f) + 1);
		minZ = Mathf.Max(Mathf.Max(minimumColumnZ, b3), Mathf.FloorToInt((vector.z - num) / HorizontalSpacing) - 1);
		maxZ = Mathf.Min(Mathf.Min(maximumColumnZ, b4), Mathf.CeilToInt((vector.z + num) / HorizontalSpacing) + 1);
		if (minX <= maxX && minY <= maxY)
		{
			return minZ <= maxZ;
		}
		return false;
	}

	private bool ApplyOpDensity(CarveOp operation, int minimumColumnX, int maximumColumnX, int minimumColumnZ, int maximumColumnZ, bool dryRun)
	{
		return ComputeOpBounds(operation, minimumColumnX, maximumColumnX, minimumColumnZ, maximumColumnZ, true,
			out int x, out int y, out int z, out int endX, out int endY, out int endZ) &&
			ApplySamples(operation, x, y, z, endX, endY, endZ, dryRun);
	}

	private bool ApplySamples(CarveOp operation, int minX, int minY, int minZ, int maxX, int maxY, int maxZ, bool dryRun, int stride = 1)
	{
		float radius = operation.Radius;
		Vector3 vector = Vector3.down;
		Vector3 rhs = Vector3.right;
		Vector3 rhs2 = Vector3.forward;
		if (operation.Type == 3)
		{
			vector = ((operation.Direction.sqrMagnitude > 0.01f) ? operation.Direction.normalized : Vector3.down);
			rhs = Vector3.Cross(vector, Vector3.up);
			if (rhs.sqrMagnitude < 0.0001f)
			{
				rhs = Vector3.Cross(vector, Vector3.forward);
			}
			rhs.Normalize();
			rhs2 = Vector3.Cross(vector, rhs);
		}
		int num = maxX - minX + 1;
		if (operation.IsPlane)
		{
			PrepareFloorColumns(operation, minX, maxX, minZ, maxZ, minY, maxY, stride);
		}
		bool isCarve = operation.IsCarve;
		bool flag = false;
		bool result = false;
		for (int i = minY; i <= maxY; i++)
		{
			float num2 = Origin.y + (float)i * 1f;
			if (num2 < operation.FloorHeight && (isCarve ||
				operation.Type == (byte)VoxelOpType.Raise && operation.Depth > 0f)) continue;
			for (int j = minZ; j <= maxZ; j += stride)
			{
				float num3 = Origin.z + (float)j * HorizontalSpacing;
				int num4 = (i * NZ + j) * NX;
				for (int k = minX; k <= maxX; k++)
				{
					float num5 = Origin.x + (float)k * HorizontalSpacing;
					int num6 = num4 + k;
					float num7 = Owned(k, i, j);
					float num8 = num7;
					switch ((VoxelOpType)operation.Type)
					{
					case VoxelOpType.Carve:
					{
						float num12 = (operation.IsBox ? BoxDistance(operation, num5, num2, num3) : (ShapeDistance(operation, num5, num2, num3) - radius));
						if (num12 < num7)
						{
							num8 = num12;
						}
						break;
					}
					case VoxelOpType.Fill:
					{
						float num20 = radius - ShapeDistance(operation, num5, num2, num3);
						if (num20 > num7)
						{
							num8 = num20;
						}
						break;
					}
					case VoxelOpType.Flatten:
					{
						int num25 = (j - minZ) * num + (k - minX);
						if (float.IsNaN(_smoothTargets[num25]))
						{
							break;
						}
						float num26 = operation.Point.y - num2;
						if (num2 <= operation.Point.y)
						{
							float num27 = Mathf.Min(num26, 4f);
							if (num27 > num7)
							{
								num8 = num27;
							}
						}
						else if (num2 <= _smoothFloors[num25] + 1f && num26 < num7)
						{
							num8 = num26;
						}
						break;
					}
					case VoxelOpType.Raise:
					{
						int num21 = (j - minZ) * num + (k - minX);
						float num22 = _smoothTargets[num21];
						if (float.IsNaN(num22))
						{
							break;
						}
						if (operation.Depth < 0f)
						{
							float num23 = num22 - num2;
							if (num2 > num22 - 1f && num2 <= _smoothFloors[num21] + 1f && num23 < num7)
							{
								num8 = num23;
							}
						}
						else if (!(num2 > num22))
						{
							float num24 = Mathf.Min(num22 - num2, 4f);
							if (num24 > num7)
							{
								num8 = num24;
							}
						}
						break;
					}
					case VoxelOpType.Scoop:
					{
						Vector3 vector2 = new Vector3(num5, num2, num3) - operation.Point;
						float num13 = Vector3.Dot(vector2, vector);
						Vector3 lhs = vector2 - num13 * vector;
						float num16;
						if (operation.IsCube)
						{
							float a = Mathf.Abs(Vector3.Dot(lhs, rhs));
							float b = Mathf.Abs(Vector3.Dot(lhs, rhs2));
							float num14 = Mathf.Abs(num13) / operation.Depth;
							float num15 = Mathf.Max(a, b) / radius;
							num16 = ((num14 >= num15) ? ((num14 - 1f) * operation.Depth) : ((num15 - 1f) * radius));
						}
						else
						{
							float num17 = num13 / operation.Depth;
							float num18 = lhs.magnitude / radius;
							float num19 = Mathf.Sqrt(num17 * num17 + num18 * num18);
							num16 = ((num19 > 0.0001f) ? ((num19 - 1f) * vector2.magnitude / num19) : (0f - Mathf.Min(operation.Depth, radius)));
						}
						if (num16 < num7)
						{
							num8 = num16;
						}
						break;
					}
					case VoxelOpType.Smooth:
					{
						int num9 = (j - minZ) * num + (k - minX);
						float num10 = _smoothTargets[num9];
						if (float.IsNaN(num10))
						{
							break;
						}
						if (num2 <= num10)
						{
							float num11 = Mathf.Min(num10 - num2, 4f);
							if (num11 > num7)
							{
								num8 = num11;
							}
						}
						else if (num2 <= _smoothFloors[num9] + 1f && num10 - num2 < num7)
						{
							num8 = num10 - num2;
						}
						break;
					}
					}
					if (num8 == num7)
					{
						continue;
					}
					result = true;
					if (num7 > 0f != num8 > 0f)
					{
						flag = true;
					}
					if (dryRun)
					{
						if (!isCarve | flag)
						{
							return true;
						}
					}
					else
					{
						if (stride == 1) EnsureDensity();
						Density[num6] = num8;
						int column = j * NX + k;
						if (!_changes[column])
						{
							_changes[column] = true;
							if (stride == 1) _surfaceColumns.Add(column);
						}
					}
				}
			}
		}
		if (!isCarve)
		{
			return result;
		}
		return flag;
	}

	private void PrepareFloorColumns(CarveOp operation, int minX, int maxX, int minZ, int maxZ, int minY, int maxY, int stride)
	{
		int num = maxX - minX + 1;
		int num2 = num * (maxZ - minZ + 1);
		if (_smoothTargets == null || _smoothTargets.Length < num2)
		{
			_smoothTargets = new float[num2];
			_smoothFloors = new float[num2];
		}
		float radius = operation.Radius;
		bool isCube = operation.IsCube;
		int num3 = Mathf.FloorToInt((operation.Point.x - Origin.x) / HorizontalSpacing + 0.5f);
		int num4 = Mathf.FloorToInt((operation.Point.z - Origin.z) / HorizontalSpacing + 0.5f);
		float num5 = radius / HorizontalSpacing;
		int num6 = Mathf.CeilToInt(num5);
		for (int i = minZ; i <= maxZ; i += stride)
		{
			for (int j = minX; j <= maxX; j++)
			{
				int num7 = (i - minZ) * num + (j - minX);
				int num8 = j - num3;
				int num9 = i - num4;
				float num10;
				if (isCube)
				{
					if (Mathf.Abs(num8) > num6 || Mathf.Abs(num9) > num6)
					{
						SkipColumn(num7);
						continue;
					}
					num10 = 0f;
				}
				else
				{
					float num11 = Mathf.Sqrt(num8 * num8 + num9 * num9);
					if (num11 > num5)
					{
						SkipColumn(num7);
						continue;
					}
					num10 = num11 / num5;
				}
				float num12 = float.NaN;
				float num13 = float.MaxValue;
				for (int k = minY; k < maxY; k++)
				{
					float num14 = D(j, k, i);
					float num15 = D(j, k + 1, i);
					if (num14 > 0f && num15 <= 0f)
					{
						float num16 = Origin.y + ((float)k + num14 / (num14 - num15)) * 1f;
						float num17 = Mathf.Abs(num16 - operation.Point.y);
						if (num17 < num13)
						{
							num13 = num17;
							num12 = num16;
						}
					}
				}
				_smoothFloors[num7] = num12;
				switch ((VoxelOpType)operation.Type)
				{
				case VoxelOpType.Flatten:
					_smoothTargets[num7] = operation.Point.y;
					break;
				case VoxelOpType.Raise:
				{
					if (float.IsNaN(num12))
					{
						_smoothTargets[num7] = float.NaN;
						break;
					}
					float num20 = operation.Depth * ((isCube || operation.Power <= 0f) ? 1f : Mathf.Pow(1f - num10, operation.Power));
					float num21 = operation.Point.y + num20;
					if (operation.Depth < 0f)
					{
						_smoothTargets[num7] = ((num21 > num12) ? float.NaN : num21);
					}
					else
					{
						_smoothTargets[num7] = ((num21 < num12) ? float.NaN : Mathf.Min(num21, num12 + num20));
					}
					break;
				}
				default:
				{
					if (float.IsNaN(num12))
					{
						_smoothTargets[num7] = float.NaN;
						break;
					}
					float power = operation.Power;
					float num18 = ((power > 0f && power != 3f) ? Mathf.Pow(num10, operation.Power) : (num10 * num10 * num10));
					float num19 = Mathf.Lerp(num12, operation.Point.y, 1f - num18);
					_smoothTargets[num7] = num12 + Mathf.Clamp(num19 - num12, -1f, 1f);
					break;
				}
				}
			}
		}
	}

	private static void SkipColumn(int columnIndex)
	{
		_smoothTargets[columnIndex] = float.NaN;
		_smoothFloors[columnIndex] = float.NaN;
	}

	private static float BoxDistance(in CarveOp operation, float worldX, float worldY, float worldZ)
	{
		float a = Mathf.Abs(worldX - operation.Point.x) - operation.Direction.x;
		float a2 = Mathf.Abs(worldY - operation.Point.y) - operation.Direction.y;
		float b = Mathf.Abs(worldZ - operation.Point.z) - operation.Direction.z;
		return Mathf.Max(a, Mathf.Max(a2, b));
	}

	private static float ShapeDistance(in CarveOp operation, float worldX, float worldY, float worldZ)
	{
		float num = worldX - operation.Point.x;
		float num2 = worldY - operation.Point.y;
		float num3 = worldZ - operation.Point.z;
		if (!operation.IsCube)
		{
			return Mathf.Sqrt(num * num + num2 * num2 + num3 * num3);
		}
		return Mathf.Max(Mathf.Abs(num), Mathf.Max(Mathf.Abs(num2), Mathf.Abs(num3)));
	}
}
