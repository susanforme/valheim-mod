using UnityEngine;

namespace VNEI.Logic;

public readonly struct Amount
{
	public readonly int min;

	public readonly int max;

	public readonly float chance;

	public static Amount Zero { get; }

	public static Amount One { get; }

	public Amount(int min, int max, float chance = 1f)
	{
		this.min = min;
		this.max = max;
		this.chance = chance;
	}

	public Amount(int amount, float chance = 1f)
	{
		min = amount;
		max = amount;
		this.chance = chance;
	}

	public static bool IsSameMinMax(Amount a, Amount b)
	{
		return a.min == b.min && a.max == b.max;
	}

	public override string ToString()
	{
		int num = Mathf.RoundToInt(chance * 100f);
		string text = "";
		bool flag = false;
		if (num != 100)
		{
			text += $"{num}% ";
			flag = true;
		}
		if (min == max)
		{
			if (!flag || max != 1)
			{
				text += $"{max}x";
			}
		}
		else
		{
			text += $"{min}-{max}x";
		}
		return text;
	}

	public bool Equals(Amount other)
	{
		int result;
		if (min == other.min && max == other.max)
		{
			float num = chance;
			result = (num.Equals(other.chance) ? 1 : 0);
		}
		else
		{
			result = 0;
		}
		return (byte)result != 0;
	}

	public override bool Equals(object obj)
	{
		return obj is Amount other && Equals(other);
	}

	public override int GetHashCode()
	{
		int num = min;
		num = (num * 397) ^ max;
		int num2 = num * 397;
		float num3 = chance;
		return num2 ^ num3.GetHashCode();
	}

	static Amount()
	{
		Zero = new Amount(0, 0, 0f);
		One = new Amount(1);
	}
}
