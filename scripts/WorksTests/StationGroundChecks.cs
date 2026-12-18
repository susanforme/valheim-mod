using System.Reflection;
using AllInOne;
using UnityEngine;
using ValheimWorks;

static class StationGroundChecks
{
    public static void Run()
    {
        static void Check(bool ok, string why) { if (!ok) throw new Exception(why); }
        var preview = typeof(StationGroundPlacement);
        var wear = typeof(StationGroundWear);
        static MethodInfo Patch(Type t, string name) => t.GetMethod("AllInOne_" + name, BindingFlags.Static | BindingFlags.NonPublic);
        var ghost = new GameObject();
        var piece = ghost.Piece;
        piece.Scripts = [new Smelter()];
        piece.m_notOnWood = piece.m_groundOnly = true;
        ghost.Wear.Stone = true;
        ghost.Wear.Device.Feet = new(1.38f,.88f);
        Physics.Floor = new WearNTear { Strength = 10, m_piece = new GameObject().Piece };
        Physics.Missing = 0;
        DevicePlacement.GroundOnly = () => StationGround.Enabled;
        WorksAutomation.Footprint = p => p == piece ? ghost.Wear.Device.Feet : default;

        void Place(Player.PlacementStatus expected, Player.PlacementStatus initial = Player.PlacementStatus.Valid)
        {
            Physics.Samples.Clear();
            object[] before = [ghost,null];
            Patch(preview,"PrepareGround").Invoke(null,before);
            if (StationGround.Enabled) Check(!piece.m_notOnWood && !piece.m_groundOnly, "Wood still excluded");
            object[] after = [before[1],initial];
            Patch(preview,"CheckGround").Invoke(null,after);
            after[0] = ghost;
            PatchDevice("CheckFooting", after);
            Patch(preview,"RestoreGround").Invoke(null,[before[1]]);
            Check(piece.m_notOnWood && piece.m_groundOnly, "Ghost flags leaked");
            Check((Player.PlacementStatus)after[1] == expected, "Placement changed unexpectedly");
        }
        static void PatchDevice(string name, object[] args) =>
            typeof(DevicePlacement).GetMethod("ValheimWorks_" + name, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null,args);
        bool Stands(int now, bool vanilla)
        {
            Time.time = now; Time.frameCount++;
            object[] args = [ghost.Wear,vanilla];
            if ((bool)Patch(wear,"StationSupport").Invoke(null,args)) args[1] = vanilla;
            PatchDevice("RecheckSupport",args);
            return (bool)args[1];
        }
        const Player.PlacementStatus valid = Player.PlacementStatus.Valid, invalid = Player.PlacementStatus.Invalid;
        Physics.Floor.Strength = 100;
        Place(invalid); // stone cannot stand on even the strongest regular wood
        Physics.Floor.Strength = 900;
        Place(valid);
        Physics.Floor.Strength = 10;
        AllInOnePlugin.ProductionGroundOnly.Value = true;
        Settings.Ready = false; Place(invalid); Settings.Ready = true;
        Place(valid);
        Check(Physics.Samples.Count == 9 && Physics.Samples.Contains(new(1.38f,.22f,.88f)), "Lost exact footprint");
        foreach (var kind in Enum.GetValues<WorkKind>())
        {
            var layout = DeviceFootprint.For(kind);
            ghost.Wear.Device.Feet = layout.Feet;
            StationGround.Reset();
            Place(valid);
            Check(Physics.Samples.Count == 9 && Physics.Samples.Contains(new(layout.Feet.x,.22f,layout.Feet.y)),
                "Wrong ground-only footprint for " + kind);
            Physics.Missing = 9; Place(valid); Physics.Missing = 0;
            Physics.Hole = p => p.x > .1f; Place(invalid); Physics.Hole = null;
        }
        ghost.Wear.Device.Feet = DeviceFootprint.Foundry.Feet;
        StationGround.Reset();
        Place(Player.PlacementStatus.PrivateZone, Player.PlacementStatus.PrivateZone);
        for (int i=1; i<=9; i++) { Physics.Missing=i; Place(i == 1 ? invalid : valid); }
        Physics.Missing=0;
        Physics.Slope=.6f; Place(invalid); Physics.Slope=1;
        Physics.Clipped=true; Place(invalid);
        Physics.Upward=true; Place(valid); Physics.Upward=Physics.Clipped=false;
        Physics.Seam=true; Physics.Missing=3; Place(valid);
        Physics.Seam=false; Physics.Missing=0;
        var floor = Physics.Floor;
        Physics.Floor = ghost.Wear; Place(invalid); Physics.Floor = floor;
        Check(Stands(0,false) && Stands(8,false), "Weak but complete floor broke a station");
        Physics.Missing=-1;
        Check(Stands(9,true) && !Stands(13,true), "A neighbouring wall replaced the ground");
        Physics.Missing=0;
        Check(Stands(14,false), "Floor not rechecked");
        Physics.Missing=-1;
        Check(Stands(15,false), "Transient miss broke a station");
        ghost.Wear.m_nview.Data.SetOwner(2);
        Check(!Stands(19,false), "Non-owner changed result");
        ghost.Wear.m_nview.Data.SetOwner(1);
        Check(Stands(21,false), "Ownership transfer used stale timer");
        ghost.Wear.m_createTime = 1;
        StationGround.Reset();
        Check(Stands(22,true) && Stands(26,true), "Forced collapse on a legacy wall mount");
        ghost.Wear.m_noSupportWear = false;
        object[] begin = [ghost.Wear,null];
        Patch(wear,"BeginStationWear").Invoke(null,begin);
        Check(!ghost.Wear.m_noSupportWear, "Changed unsupported legacy exemption");
        Physics.Missing=0;
        Time.frameCount++;
        Patch(wear,"BeginStationWear").Invoke(null,begin);
        Check(ghost.Wear.m_noSupportWear, "Ground check skipped on a custom station");
        Patch(wear,"EndStationWear").Invoke(null,begin);
        Check(!ghost.Wear.m_noSupportWear, "Changed permanent wear flag");
        var plan = new GameObject().Piece;
        Physics.Samples.Clear();
        Check(new StationFooting(plan,piece).CanPlace(plan) && Physics.Samples.Contains(new(1.38f,.22f,.88f)), "Plan lost footprint");
        foreach (var type in new MonoBehaviour[] { new Smelter(),new CookingStation(),new Fermenter(),new Fireplace(),
            new CraftingStation(),new Incinerator(),new Beehive(),new Windmill(),new WispSpawner(),new SapCollector(),
            new EpicLoot_UnityLib.EnchantingTable(),new BalrondShipyard.ShipyardStation() })
        {
            var p = new GameObject().Piece;
            p.Scripts = [type];
            Physics.Samples.Clear();
            Check(StationGround.For(p).CanPlace(p) && Physics.Samples.Count == 9, "Missed " + type.GetType());
        }
        var fire = new GameObject { name = "fire_pit" };
        fire.Piece.m_clipEverything = fire.Piece.m_notOnWood = fire.Piece.m_groundOnly = fire.Piece.m_groundPiece = true;
        object[] state = [fire, null];
        Patch(preview,"PrepareGround").Invoke(null,state);
        Check(fire.Piece.m_clipGround && !fire.Piece.m_clipEverything && !fire.Piece.m_groundPiece && !fire.Piece.m_notOnWood, "Campfire still needs terrain");
        Physics.Samples.Clear();
        Check(StationGround.For(fire.Piece).CanPlace(fire.Piece) && Physics.Samples.Contains(new(.28f,.22f,.28f)),
            "Campfire used decorative colliders instead of its base");
        Physics.Missing = -1;
        Check(!StationGround.For(fire.Piece).CanPlace(fire.Piece), "Floating campfire");
        Physics.Missing = 0;
        Patch(preview,"RestoreGround").Invoke(null,[state[1]]);
        Check(fire.Piece.m_groundPiece && fire.Piece.m_notOnWood && fire.Piece.m_groundOnly &&
            !fire.Piece.m_clipGround && fire.Piece.m_clipEverything, "Campfire flags leaked");
        var firePlan = new GameObject { name = "fire_pit_planned" };
        firePlan.Piece.m_groundPiece = firePlan.Piece.m_notOnWood = true;
        PlanBuild.Plans.PlanDB.Instance.Plans[firePlan.name] = fire.Piece;
        object[] planState = [firePlan,null];
        Patch(preview,"PrepareGround").Invoke(null,planState);
        Check(!firePlan.Piece.m_groundPiece && firePlan.Piece.m_clipGround && !firePlan.Piece.m_notOnWood,
            "Plan lost the original campfire placement mode");
        Patch(preview,"RestoreGround").Invoke(null,[planState[1]]);
        Check(firePlan.Piece.m_groundPiece && firePlan.Piece.m_notOnWood, "Plan flags leaked");
        PlanBuild.Plans.PlanDB.Instance.Plans.Clear();
        MoveChecks.Run();
        MoveAuthorityChecks.Run();
        var custom = new GameObject { name="Mod_Mill" }.Piece;
        Check(StationGround.For(custom)==null, "Ordinary piece included");
        AllInOnePlugin.ProductionGroundPrefabs.Value = "Mod_Mill";
        StationGround.Reset();
        Check(StationGround.For(custom)!=null,"Extra prefab not recognized");
        AllInOnePlugin.ProductionGroundPrefabs.Value = "";
        StationGround.Reset();
        Check(StationGround.For(custom)==null,"Server list survived reset");
        custom.m_category = Piece.PieceCategory.Crafting; StationGround.Reset();
        Check(StationGround.For(custom)!=null,"Custom crafting category missed");
        custom.m_usage = Piece.UsageTagFlags.Wall; StationGround.Reset();
        Check(StationGround.For(custom)==null,"Wall classified as a production device");
        AllInOnePlugin.ProductionGroundOnly.Value=false;
        StationGround.Reset();
        Place(invalid);
        DevicePlacement.GroundOnly=null;
        WorksAutomation.Footprint=null;
        Console.WriteLine("Ground mode, original stone limits, station detection, ghost restoration, owner checks and missing floors passed.");
    }
}
