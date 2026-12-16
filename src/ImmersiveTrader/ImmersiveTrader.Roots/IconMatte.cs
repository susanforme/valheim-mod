using System;

namespace ImmersiveTrader.Roots;

internal static class IconMatte
{
	internal static byte[] Clean(byte[] rgba, int width, int height)
	{
		if (width < 1 || height < 1 || rgba.Length != width * height * 4)
		{
			throw new ArgumentException("Invalid RGBA image");
		}
		byte[] array = (byte[])rgba.Clone();
		for (int i = 0; i < array.Length; i += 4)
		{
			if (array[i + 3] < 128)
			{
				array[i] = 36;
				array[i + 1] = 27;
				array[i + 2] = 21;
				array[i + 3] = 0;
			}
		}
		byte[] array2 = (byte[])array.Clone();
		for (int j = 0; j < height; j++)
		{
			for (int k = 0; k < width; k++)
			{
				int num = (j * width + k) * 4;
				if (array2[num + 3] == 0)
				{
					continue;
				}
				bool flag = false;
				for (int l = -1; l <= 1; l++)
				{
					for (int m = -1; m <= 1; m++)
					{
						int num2 = k + m;
						int num3 = j + l;
						if (num2 < 0 || num3 < 0 || num2 >= width || num3 >= height || array2[(num3 * width + num2) * 4 + 3] == 0)
						{
							flag = true;
						}
					}
				}
				if (flag)
				{
					int num4 = Math.Min(array2[num], Math.Min(array2[num + 1], array2[num + 2]));
					int num5 = Math.Max(array2[num], Math.Max(array2[num + 1], array2[num + 2]));
					if (num4 >= 130 && num5 - num4 <= 65)
					{
						array[num] = 48;
						array[num + 1] = 35;
						array[num + 2] = 26;
					}
					else if (array2[num + 3] < 240)
					{
						array[num] = (byte)Math.Min((int)array[num], 64);
						array[num + 1] = (byte)Math.Min((int)array[num + 1], 48);
						array[num + 2] = (byte)Math.Min((int)array[num + 2], 36);
					}
				}
			}
		}
		return array;
	}
}
