using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.SkillFeatures.Grid;

static class PlantingTests
{
    internal static void Run()
    {
        var player = Player.m_localPlayer;
        var piece = new Piece();
        AllInOne.Settings.Ready = true;
        PlantGrid.AfterRoot(player, piece);
        Check(0);
        PlantGrid.AfterDebit(player, new Piece.Requirement[1], true);
        Check(0);
        PlantGrid.AfterDebit(player, piece.m_resources, false);
        Check(0);
        PlantGrid.AfterRoot(player, piece);
        PlantGrid.EndPlacement();
        PlantGrid.AfterDebit(player, piece.m_resources, true);
        Check(0);
        PlantGrid.AfterRoot(player, piece);
        PlantGrid.AfterDebit(player, piece.m_resources, true);
        PlantGrid.AfterDebit(player, piece.m_resources, true);
        Check(1);
        AllInOne.CraftFromContainers.Paid = true;
        PlantGrid.AfterRoot(player, piece);
        PlantGrid.AfterDebit(player, piece.m_resources, false);
        Check(2);
        player.m_noPlacementCost = true;
        PlantGrid.AfterRoot(player, piece);
        Check(3);
        player.Teleporting = true;
        PlantGrid.AfterRoot(player, piece);
        player.Teleporting = false;
        player.Owner = false;
        PlantGrid.AfterRoot(player, piece);
        player.Owner = true;
        AllInOne.Planting.ModContext.config.ModActive = true;
        PlantGrid.AfterRoot(player, piece);
        AllInOne.Planting.ModContext.config.ModActive = false;
        AllInOne.Settings.Ready = false;
        PlantGrid.AfterRoot(player, piece);
        Check(3);
        AllInOne.Settings.Ready = true;
        var positions = new List<(Vector3, Quaternion)>(new (Vector3, Quaternion)[33]);
        var batch = PlantGrid.PlantBatch(player, piece, positions, false, 0);
        if (!batch.MoveNext() || PlantGrid.Plants != 0 || AllInOne.CraftFromContainers.Requests != 32)
            throw new Exception("Must wait for first authorization");
        if (!batch.MoveNext() || PlantGrid.Plants != 32 || AllInOne.CraftFromContainers.Requests != 33)
            throw new Exception("Must authorize second batch separately");
        player.Owner = false;
        if (batch.MoveNext() || PlantGrid.Plants != 32 || AllInOne.CraftFromContainers.Cancels != 1)
            throw new Exception("Ownership lost during authorization");
        player.Owner = true;
        batch = PlantGrid.PlantBatch(player, piece, positions, false, 0);
        batch.MoveNext();
        PlantGrid.ResetPayment();
        if (batch.MoveNext() || PlantGrid.Plants != 32) throw new Exception("Old session resumed");
        Console.WriteLine("Planting root payment, duplicate debit, grid priority and ownership passed.");
    }
    static void Check(int expected)
    {
        if (PlantGrid.Calls != expected) throw new Exception($"Expected {expected} planting batches, got {PlantGrid.Calls}");
    }
}
static partial class PlantGrid
{
    internal static int Calls, Plants;
    internal static bool TryPlant(Player player, Piece piece, Vector3 position, Quaternion rotation, int placed)
    {
        Plants++;
        return true;
    }
    internal static void PlantGhostsWithCosts(Player player, Piece piece, bool free) => Calls++;
}
class Piece
{
    public class Requirement {}
    public Requirement[] m_resources = new Requirement[1];
    public int FreeBuildKey() => 1;
    public static implicit operator bool(Piece piece) => piece != null;
}
class Player
{
    public static Player m_localPlayer = new();
    public bool m_noPlacementCost, Owner = true;
    public ItemDrop.ItemData GetRightItem() => null;
    public bool IsOwner() => Owner;
    public bool Teleporting;
    public bool IsTeleporting() => Teleporting;
    public bool IsDead() => false;
    public static implicit operator bool(Player player) => player != null;
}
class ZoneSystem
{
    public static ZoneSystem instance = new();
    public bool GetGlobalKey(int key) => false;
}
