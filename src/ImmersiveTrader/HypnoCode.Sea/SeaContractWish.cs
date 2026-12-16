using UnityEngine;

namespace HypnoCode.Sea;

internal sealed class SeaContractWish
{
	internal string Key = "";

	internal long Owner;

	internal Vector3 Target;

	internal Vector3 From;

	internal SeaKind Kind;

	internal bool Storm;

	internal bool Discharges;

	internal bool Fog;

	internal bool Drowned;

	internal bool Fader;

	internal bool Barrel;

	internal int Tier = 1;

	internal int Island;

	internal int[] Ships = new int[0];

	internal bool AsDrawn;

	internal bool Wave;

	internal int Crates;

	internal ZPackage Write()
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write(Key);
		zPackage.Write(Owner);
		zPackage.Write(Target);
		zPackage.Write(From);
		zPackage.Write((int)Kind);
		zPackage.Write(Storm);
		zPackage.Write(Discharges);
		zPackage.Write(Fog);
		zPackage.Write(Drowned);
		zPackage.Write(Fader);
		zPackage.Write(Barrel);
		zPackage.Write(Tier);
		zPackage.Write(Ships.Length);
		int[] ships = Ships;
		foreach (int data in ships)
		{
			zPackage.Write(data);
		}
		zPackage.Write(Island);
		zPackage.Write(AsDrawn);
		zPackage.Write(Wave);
		zPackage.Write(Crates);
		return zPackage;
	}

	internal static SeaContractWish Read(ZPackage p)
	{
		SeaContractWish seaContractWish = new SeaContractWish
		{
			Key = p.ReadString(),
			Owner = p.ReadLong(),
			Target = p.ReadVector3(),
			From = p.ReadVector3(),
			Kind = (SeaKind)p.ReadInt()
		};
		seaContractWish.Storm = p.ReadBool();
		seaContractWish.Discharges = p.ReadBool();
		seaContractWish.Fog = p.ReadBool();
		seaContractWish.Drowned = p.ReadBool();
		seaContractWish.Fader = p.ReadBool();
		seaContractWish.Barrel = p.ReadBool();
		seaContractWish.Tier = p.ReadInt();
		int num = Mathf.Clamp(p.ReadInt(), 0, 2);
		seaContractWish.Ships = new int[num];
		for (int i = 0; i < num; i++)
		{
			seaContractWish.Ships[i] = p.ReadInt();
		}
		seaContractWish.Island = p.ReadInt();
		if (p.GetPos() < p.Size())
		{
			seaContractWish.AsDrawn = p.ReadBool();
			seaContractWish.Wave = p.ReadBool();
			seaContractWish.Crates = Mathf.Clamp(p.ReadInt(), 0, 8);
		}
		return seaContractWish;
	}
}
