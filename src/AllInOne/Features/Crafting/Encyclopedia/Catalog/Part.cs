namespace VNEI.Logic;

public class Part
{
	public readonly Item item;

	public readonly Amount amount;

	public readonly int quality;

	public Part(Item item, Amount amount, int quality)
	{
		this.item = item;
		this.amount = amount;
		this.quality = quality;
	}

	protected bool Equals(Part other)
	{
		return object.Equals(item, other.item) && amount.Equals(other.amount) && quality == other.quality;
	}

	public override bool Equals(object obj)
	{
		if (obj == null)
		{
			return false;
		}
		if (this == obj)
		{
			return true;
		}
		if (obj.GetType() != GetType())
		{
			return false;
		}
		return Equals((Part)obj);
	}

	public override int GetHashCode()
	{
		int num = ((item != null) ? item.GetHashCode() : 0);
		num = (num * 397) ^ amount.GetHashCode();
		return (num * 397) ^ quality;
	}
}
