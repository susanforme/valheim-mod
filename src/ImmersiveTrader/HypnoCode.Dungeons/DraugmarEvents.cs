using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class DraugmarEvents : MonoBehaviour
{
	private Draugmar owner;

	private Draugmar Owner
	{
		get
		{
			if (owner == null)
			{
				owner = GetComponentInParent<Draugmar>();
			}
			return owner;
		}
	}

	public void TdCharge(int step)
	{
		Draugmar draugmar = Owner;
		if (draugmar != null)
		{
			draugmar.OnCharge(step);
		}
	}

	public void TdLeap(int step)
	{
		Draugmar draugmar = Owner;
		if (draugmar != null)
		{
			draugmar.OnLeap(step);
		}
	}
}
