using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.Terrain.Caves.Voxels;

internal partial class VoxelZone
{
	public void CollectFloatingIslands(Vector3 point, float radius, List<Bounds> boxes, ref int samples)
	{
		CarveOp operation = new CarveOp
		{
			Type = 0,
			Shape = 1,
			Point = point,
			Radius = radius
		};
		if (!ComputeOpBounds(operation, 0, NX - 1, 0, NZ - 1, ownedOnly: true, out var minX, out var minY, out var minZ, out var maxX, out var maxY, out var maxZ))
		{
			return;
		}
		_pruneWidth = maxX - minX + 1;
		_pruneHeight = maxY - minY + 1;
		_pruneDepth = maxZ - minZ + 1;
		_pruneMinimumX = minX;
		_pruneMinimumY = minY;
		_pruneMinimumZ = minZ;
		long num = (long)_pruneWidth * (long)_pruneHeight * _pruneDepth;
		if (num < 8 || num > 40000)
		{
			return;
		}
		if (_pruneLabels.Length < num)
		{
			_pruneLabels = new int[num];
		}
		Array.Clear(_pruneLabels, 0, (int)num);
		_currentIslandLabel = 0;
		for (int i = minY; i <= maxY; i++)
		{
			for (int j = minZ; j <= maxZ; j++)
			{
				for (int k = minX; k <= maxX; k++)
				{
					int num2 = ((i - minY) * _pruneDepth + (j - minZ)) * _pruneWidth + (k - minX);
					if (_pruneLabels[num2] == 0 && Owned(k, i, j) > 0f)
					{
						_currentIslandLabel++;
						if (FloodIsland(num2))
						{
							samples += PruneIslandCells.Count;
							EmitBoxes(boxes);
						}
					}
				}
			}
		}
	}

	private bool FloodIsland(int seedIndex)
	{
		bool flag = false;
		PruneIslandCells.Clear();
		PruneCellStack.Clear();
		PruneCellStack.Push(seedIndex);
		_pruneLabels[seedIndex] = _currentIslandLabel;
		while (PruneCellStack.Count > 0)
		{
			int num = PruneCellStack.Pop();
			PruneIslandCells.Add(num);
			int num2 = num % _pruneWidth;
			int num3 = num / _pruneWidth % _pruneDepth;
			int num4 = num / (_pruneWidth * _pruneDepth);
			if (num2 == 0 || num3 == 0 || num4 == 0 || num2 == _pruneWidth - 1 || num3 == _pruneDepth - 1 || num4 == _pruneHeight - 1)
			{
				flag = true;
			}
			PushSolid(num2 - 1, num4, num3);
			PushSolid(num2 + 1, num4, num3);
			PushSolid(num2, num4 - 1, num3);
			PushSolid(num2, num4 + 1, num3);
			PushSolid(num2, num4, num3 - 1);
			PushSolid(num2, num4, num3 + 1);
		}
		return !flag;
	}

	private void PushSolid(int localX, int localY, int localZ)
	{
		if (localX >= 0 && localY >= 0 && localZ >= 0 && localX < _pruneWidth && localY < _pruneHeight && localZ < _pruneDepth)
		{
			int num = (localY * _pruneDepth + localZ) * _pruneWidth + localX;
			if (_pruneLabels[num] == 0 && Owned(_pruneMinimumX + localX, _pruneMinimumY + localY, _pruneMinimumZ + localZ) > 0f)
			{
				_pruneLabels[num] = _currentIslandLabel;
				PruneCellStack.Push(num);
			}
		}
	}

	private void EmitBoxes(List<Bounds> boxes)
	{
		int num = int.MaxValue;
		int num2 = int.MaxValue;
		int num3 = int.MaxValue;
		int num4 = int.MinValue;
		int num5 = int.MinValue;
		int num6 = int.MinValue;
		foreach (int pruneIslandCell in PruneIslandCells)
		{
			int num7 = pruneIslandCell % _pruneWidth;
			int num8 = pruneIslandCell / _pruneWidth % _pruneDepth;
			int num9 = pruneIslandCell / (_pruneWidth * _pruneDepth);
			if (num7 < num)
			{
				num = num7;
			}
			if (num9 < num2)
			{
				num2 = num9;
			}
			if (num8 < num3)
			{
				num3 = num8;
			}
			if (num7 > num4)
			{
				num4 = num7;
			}
			if (num9 > num5)
			{
				num5 = num9;
			}
			if (num8 > num6)
			{
				num6 = num8;
			}
		}
		SplitClean(num, num2, num3, num4, num5, num6, boxes, 8);
	}

	private void SplitClean(int minimumLocalX, int minimumLocalY, int minimumLocalZ, int maximumLocalX, int maximumLocalY, int maximumLocalZ, List<Bounds> boxes, int remainingBoxBudget)
	{
		while (Foreign(minimumLocalX, minimumLocalY, minimumLocalZ, maximumLocalX, maximumLocalY, maximumLocalZ))
		{
			int num = maximumLocalX - minimumLocalX;
			int num2 = maximumLocalY - minimumLocalY;
			int num3 = maximumLocalZ - minimumLocalZ;
			if (remainingBoxBudget < 2 || (num | num2 | num3) == 0)
			{
				return;
			}
			int num4 = remainingBoxBudget / 2;
			if (num >= num2 && num >= num3)
			{
				int num5 = minimumLocalX + num / 2;
				SplitClean(minimumLocalX, minimumLocalY, minimumLocalZ, num5, maximumLocalY, maximumLocalZ, boxes, num4);
				minimumLocalX = num5 + 1;
			}
			else if (num2 >= num3)
			{
				int num6 = minimumLocalY + num2 / 2;
				SplitClean(minimumLocalX, minimumLocalY, minimumLocalZ, maximumLocalX, num6, maximumLocalZ, boxes, num4);
				minimumLocalY = num6 + 1;
			}
			else
			{
				int num7 = minimumLocalZ + num3 / 2;
				SplitClean(minimumLocalX, minimumLocalY, minimumLocalZ, maximumLocalX, maximumLocalY, num7, boxes, num4);
				minimumLocalZ = num7 + 1;
			}
			remainingBoxBudget = num4;
		}
		Vector3 vector = new Vector3(Origin.x + (float)(_pruneMinimumX + minimumLocalX) * HorizontalSpacing, Origin.y + (float)(_pruneMinimumY + minimumLocalY) * 1f, Origin.z + (float)(_pruneMinimumZ + minimumLocalZ) * HorizontalSpacing);
		Vector3 vector2 = new Vector3(Origin.x + (float)(_pruneMinimumX + maximumLocalX) * HorizontalSpacing, Origin.y + (float)(_pruneMinimumY + maximumLocalY) * 1f, Origin.z + (float)(_pruneMinimumZ + maximumLocalZ) * HorizontalSpacing);
		Bounds item = new Bounds((vector + vector2) * 0.5f, vector2 - vector);
		item.Expand(1f);
		boxes.Add(item);
	}

	private bool Foreign(int minimumLocalX, int minimumLocalY, int minimumLocalZ, int maximumLocalX, int maximumLocalY, int maximumLocalZ)
	{
		for (int i = minimumLocalY; i <= maximumLocalY; i++)
		{
			for (int j = minimumLocalZ; j <= maximumLocalZ; j++)
			{
				for (int k = minimumLocalX; k <= maximumLocalX; k++)
				{
					if (_pruneLabels[(i * _pruneDepth + j) * _pruneWidth + k] != _currentIslandLabel && Owned(_pruneMinimumX + k, _pruneMinimumY + i, _pruneMinimumZ + j) > 0f)
					{
						return true;
					}
				}
			}
		}
		return false;
	}
}
