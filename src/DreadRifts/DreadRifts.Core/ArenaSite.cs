using System;
using System.Collections.Generic;

namespace DreadRifts.Core;

[Serializable]
public sealed class ArenaSite
{
	public Position ReadyCircle;
	public int LayoutVersion = 1;
	public int Stage;
	public int Biome;
	public int TerrainVersion;
	public Position Origin = new Position();
	public Position Checkpoint = new Position();
	public Position Altar = new Position();
	public List<Position> Floors = new List<Position>();
	public List<Position> Services = new List<Position>();
	public bool Ready;
	public string Id = "";
}
