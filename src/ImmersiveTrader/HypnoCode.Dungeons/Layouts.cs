using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HypnoCode.Dungeons;

internal static class Layouts
{
	private static readonly int[] Dx = new int[4] { 0, 1, 0, -1 };

	private static readonly int[] Dz = new int[4] { 1, 0, -1, 0 };

	private static readonly int[] Bit = new int[4] { 1, 2, 4, 8 };

	internal static int Key(int x, int z)
	{
		return (x + 20) * 100 + (z + 20);
	}

	internal static List<Cell> Generate(int seed, int rooms)
	{
		Random random = new Random(seed);
		Dictionary<int, Cell> dictionary = new Dictionary<int, Cell>();
		List<Cell> list = new List<Cell>();
		Cell cell = new Cell
		{
			X = 0,
			Z = 0,
			Kind = "start"
		};
		dictionary[Key(0, 0)] = cell;
		list.Add(cell);
		int num = 0;
		while (list.Count < rooms && num < 1000)
		{
			Cell cell2 = list[random.Next(list.Count)];
			int num2 = random.Next(4);
			int num3 = cell2.X + Dx[num2];
			int num4 = cell2.Z + Dz[num2];
			if (Math.Abs(num3) <= 2 && num4 >= 0 && num4 <= 4 && !dictionary.ContainsKey(Key(num3, num4)))
			{
				Cell cell3 = new Cell
				{
					X = num3,
					Z = num4
				};
				dictionary[Key(num3, num4)] = cell3;
				list.Add(cell3);
				cell2.Doors |= Bit[num2];
				cell3.Doors |= Bit[(num2 + 2) % 4];
			}
			num++;
		}
		foreach (Cell item in list)
		{
			for (int i = 0; i < 2; i++)
			{
				if (dictionary.TryGetValue(Key(item.X + Dx[i], item.Z + Dz[i]), out var value) && (item.Doors & Bit[i]) == 0 && random.NextDouble() < 0.2)
				{
					item.Doors |= Bit[i];
					value.Doors |= Bit[(i + 2) % 4];
				}
			}
		}
		Dictionary<Cell, int> dictionary2 = new Dictionary<Cell, int> { { cell, 0 } };
		Queue<Cell> queue = new Queue<Cell>();
		queue.Enqueue(cell);
		while (queue.Count > 0)
		{
			Cell cell4 = queue.Dequeue();
			for (int j = 0; j < 4; j++)
			{
				if ((cell4.Doors & Bit[j]) != 0 && dictionary.TryGetValue(Key(cell4.X + Dx[j], cell4.Z + Dz[j]), out var value2) && !dictionary2.ContainsKey(value2))
				{
					dictionary2[value2] = dictionary2[cell4] + 1;
					queue.Enqueue(value2);
				}
			}
		}
		Cell cell5 = null;
		int num5 = -1;
		foreach (Cell item2 in list)
		{
			if (item2 != cell && dictionary2.ContainsKey(item2))
			{
				int num6 = dictionary2[item2] * 10 + ((Degree(item2) == 1) ? 5 : 0);
				if (num6 > num5)
				{
					num5 = num6;
					cell5 = item2;
				}
			}
		}
		if (cell5 != null)
		{
			cell5.Kind = "treasure";
		}
		List<Cell> list2 = new List<Cell>();
		foreach (Cell item3 in list)
		{
			if (item3 != cell && item3 != cell5)
			{
				list2.Add(item3);
			}
		}
		Cell cell6 = null;
		List<Cell> list3 = list2.FindAll((Cell c) => Degree(c) >= 2);
		if (list3.Count > 0)
		{
			cell6 = list3[random.Next(list3.Count)];
			cell6.Kind = "flood";
			list2.Remove(cell6);
		}
		if (list2.Count > 0)
		{
			list2[random.Next(list2.Count)].Kind = "lever";
		}
		return list;
	}

	internal static int Degree(Cell cell)
	{
		int num = 0;
		for (int i = 0; i < 4; i++)
		{
			if ((cell.Doors & Bit[i]) != 0)
			{
				num++;
			}
		}
		return num;
	}

	internal static string Serialize(int seed, List<Cell> cells)
	{
		StringBuilder stringBuilder = new StringBuilder("TDG1;").Append(seed.ToString(CultureInfo.InvariantCulture));
		foreach (Cell cell in cells)
		{
			stringBuilder.Append('|').Append(cell.X).Append(';')
				.Append(cell.Z)
				.Append(';')
				.Append(cell.Doors)
				.Append(';')
				.Append(cell.Kind);
		}
		return stringBuilder.ToString();
	}

	internal static List<Cell> Parse(string layout)
	{
		List<Cell> list = new List<Cell>();
		string[] array = layout.Split('|');
		if (array.Length < 2 || !array[0].StartsWith("TDG1;", StringComparison.Ordinal))
		{
			return list;
		}
		for (int i = 1; i < array.Length; i++)
		{
			string[] array2 = array[i].Split(';');
			if (array2.Length != 4 || !int.TryParse(array2[0], out var result) || !int.TryParse(array2[1], out var result2) || !int.TryParse(array2[2], out var result3))
			{
				return new List<Cell>();
			}
			list.Add(new Cell
			{
				X = result,
				Z = result2,
				Doors = result3,
				Kind = array2[3]
			});
		}
		return list;
	}
}
