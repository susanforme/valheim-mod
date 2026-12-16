using System;

namespace HypnoCode.Dungeons;

[Serializable]
public class CrRig
{
	public string Mode;

	public string Model;

	public string Donor;

	public string Skin;

	public string Texture;

	public float Stand = 1.95f;

	public float DonorStand = 1.95f;

	public float SpeedExponent = 0.5f;

	public float Scale
	{
		get
		{
			if (!(DonorStand > 0f))
			{
				return 1f;
			}
			return Stand / DonorStand;
		}
	}
}
