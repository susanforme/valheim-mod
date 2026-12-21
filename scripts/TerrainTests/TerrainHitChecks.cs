using System.Reflection;
using UnityEngine;
using AllInOne.Terrain.Caves.Voxels;
using AllInOne.TerrainTools;
using Swing = AllInOne.Terrain.Caves.Patches.Attack_SpawnOnHitTerrain_Patch;
using Awake = AllInOne.Terrain.Caves.Patches.TerrainOp_Awake_Patch;
using TileEdit = AllInOne.Terrain.Caves.Patches.TerrainComp_InternalDoOperation_Patch;

internal static class TerrainHitChecks
{
	static object Patch(Type type, string name, params object[] args) =>
		type.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);

	internal static void Run()
	{
		var player = Player.m_localPlayer;
		var pick = player.Equipped = new ItemDrop.ItemData();
		var monster = new Character();
		VoxelWorld.Carved = true;

		bool Hit(Character actor, ItemDrop.ItemData weapon, Action spawn)
		{
			object[] args = { Vector3.up, weapon?.m_shared.m_spawnOnHitTerrain, actor, 0f, weapon, null, false, null };
			try
			{
				if (!(bool)Patch(typeof(Swing), "AllInOne_BeginTerrainHit", args)) return false;
				spawn();
				return true;
			}
			finally { Patch(typeof(Swing), "AllInOne_EndTerrainHit", args[7]); }
		}

		void Spawn() => Patch(typeof(Awake), "AllInOne_ApplyTerrainHit", new TerrainOp());
		void Check(int permits, int digs, int grades)
		{
			if ((VoxelWorld.Permits, VoxelWorld.Digs, VoxelWorld.Grades) != (permits, digs, grades) ||
				Swing.Current.HasValue || TerrainOperationRpc.Sender.HasValue) throw new Exception("Incorrect terrain hit routing");
		}

		for (int i = 0; i < 50; ++i)
		{
			if (!Hit(monster, pick, Spawn) || !Hit(new Player(), pick, Spawn) || !Hit(null, null, Spawn) ||
				!Hit(player, new ItemDrop.ItemData { Dig = false }, Spawn)) throw new Exception("Combat was blocked");
		}
		Check(0, 0, 0);
		if (Hit(player, pick, Spawn)) throw new Exception("Unapproved swing");
		Check(1, 0, 0);
		VoxelWorld.Approved = true;
		Hit(player, pick, () => { Hit(monster, pick, Spawn); Spawn(); });
		Check(2, 1, 0);
		if (pick.m_durability != 9) throw new Exception("Incorrect dig durability");

		object[] rpc = { 77L, null };
		Patch(typeof(TerrainOperationRpc), "AllInOne_BeginOperation", rpc);
		object[] tile = { Vector3.up, new TerrainOp.Settings() };
		Patch(typeof(TileEdit), "AllInOne_ApplyCaveTerrain", tile);
		if (((TerrainOp.Settings)tile[1]).m_raise) throw new Exception("Height replay on cave floor");
		Patch(typeof(TerrainOperationRpc), "AllInOne_EndOperation", rpc[1]);
		Check(2, 1, 0);
		Spawn();
		Check(2, 1, 1);
		var raise = new TerrainOp { m_settings = { m_raiseDelta = 1, m_raiseRadius = 3, m_square = true } };
		VoxelWorld.Carved = false;
		Patch(typeof(Awake), "AllInOne_ApplyTerrainHit", raise);
		if (!raise.m_settings.m_raise) throw new Exception("Surface raise intercepted");
		Check(2, 1, 1);
		VoxelWorld.Carved = true;
		Patch(typeof(Awake), "AllInOne_ApplyTerrainHit", raise);
		if (raise.m_settings.m_raise) throw new Exception("Cave raise leaked into heightmap");
		Patch(typeof(TerrainOperationRpc), "AllInOne_BeginOperation", rpc);
		Patch(typeof(TileEdit), "AllInOne_ApplyCaveTerrain", Vector3.up, raise.m_settings);
		Patch(typeof(TerrainOperationRpc), "AllInOne_EndOperation", rpc[1]);
		Check(2, 1, 2);
		Console.WriteLine("Combat, nested hits, dig permits and tile owner replay passed.");
	}
}
