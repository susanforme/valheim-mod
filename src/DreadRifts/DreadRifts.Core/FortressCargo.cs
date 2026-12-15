using System;

namespace DreadRifts.Core;

[Serializable]
public sealed class FortressCargo
{
	public string Key = "";
	public string NetworkId = "";
	public int Prefab;
	public Position Source = new Position();
	public Position Local = new Position();
	public Position Angles = new Position();
}
