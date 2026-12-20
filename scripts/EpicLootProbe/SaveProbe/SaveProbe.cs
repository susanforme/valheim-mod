using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using BepInEx;
using EpicLoot;
using EpicLoot.Magic;
using UnityEngine;

[BepInPlugin("local.tests.epicloot.save", "EpicLootSaveProbe", "1.0.0")]
[BepInDependency("randyknapp.mods.epicloot", "0.16.1")]
public sealed class SaveProbe : BaseUnityPlugin
{
    private static readonly string[] Items = { "SwordIron", "Cultivator", "PickaxeAntler", "PickaxeBronze", "PickaxeIron", "PickaxeBlackMetal" };
    private const string Chest = "piece_chest_wood";
    private const string Marker = "ELSaveProbe";
    private const string Phase = "ELSaveProbePhase";

    private void Update()
    {
        if (!ZNet.instance || !ZNet.instance.IsDedicated() || !ZNet.instance.IsServer() ||
            !ZoneSystem.instance || !ZoneSystem.instance.LocationsGenerated ||
            !ObjectDB.instance || !ZNetScene.instance || LootRoller.Config == null) return;
        enabled = false;
        string phase = Environment.GetEnvironmentVariable("EL_SAVE_PHASE");
        string run = Environment.GetEnvironmentVariable("EL_SAVE_RUN");
        if (phase is not ("legacy" or "upgrade" or "reopen") || !Guid.TryParseExact(run, "N", out _)) return;
        try { Probe(phase, run); }
        catch (Exception ex) { Logger.LogInfo($"EL_SAVE_FAIL {ex}"); }
    }

    private void Probe(string phase, string run)
    {
        // Dedicated server with no peers: persist the same inventory field as Container.Save.
        var inventory = new Inventory("Chest", null, 5, 2);
        ZDO chest;
        if (phase == "legacy")
        {
            foreach (string name in Items)
            {
                var prefab = ObjectDB.instance.GetItemPrefab(name);
                var item = prefab.GetComponent<ItemDrop>().m_itemData.Clone();
                item.m_dropPrefab = prefab;
                item.m_quality = name == "PickaxeAntler" ? 1 : 2;
                item.m_customData[Marker] = run;
                // Same roll and write as the enchanting table, without a local player or UI.
                if (!EpicLoot.EpicLoot.CanBeMagicItem(item))
                    throw new InvalidOperationException($"Cannot enchant {name}");
                item.SaveMagicItem(LootRoller.RollMagicItem(ItemRarity.Rare, item, 0f));
                if (!inventory.AddItem(item))
                    throw new InvalidOperationException($"Cannot store {name}");
            }
            int hash = Chest.GetStableHashCode();
            chest = ZDOMan.instance.CreateNewZDO(new Vector3(1234, 10, 456), hash);
            chest.Persistent = true;
            chest.Type = ZNetScene.instance.GetPrefab(Chest).GetComponent<ZNetView>().m_type;
            chest.SetPrefab(hash);
            chest.Set(Marker, run);
        }
        else
        {
            var chests = new List<ZDO>();
            int index = 0;
            while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(Chest, chests, ref index)) { }
            chest = chests.Single(c => c.GetString(Marker) == run);
            if (chest.GetString(Phase) != (phase == "upgrade" ? "legacy" : "upgrade"))
                throw new InvalidOperationException($"Unexpected chest phase: {chest.GetString(Phase)} during {phase}");
            inventory.Load(new ZPackage(chest.GetByteArray(ZDOVars.s_items)));
        }

        var items = inventory.GetAllItems();
        if (items.Count != Items.Length) throw new InvalidOperationException("Unexpected inventory size");
        foreach (string name in Items)
        {
            var item = items.Single(i => i.m_dropPrefab.name == name);
            var magic = item.GetMagicItem();
            if (item.m_quality != (name == "PickaxeAntler" ? 1 : 2) || item.m_customData[Marker] != run ||
                magic?.Rarity != ItemRarity.Rare || magic.Effects.Count == 0 || item.m_customData.Count < 2)
                throw new InvalidOperationException($"Missing enchantment or custom data on {name}");
            string effects = string.Join(",", magic.Effects.Select(e =>
                e.EffectType + "=" + e.EffectValue.ToString("R", CultureInfo.InvariantCulture)));
            string data = string.Join("\n", item.m_customData.OrderBy(p => p.Key, StringComparer.Ordinal)
                .Select(p => p.Key + "=" + p.Value));
            Logger.LogInfo($"EL_SAVE_ITEM {phase} {name} quality={item.m_quality} rarity={magic.Rarity} " +
                $"effects={effects} data={Convert.ToBase64String(Encoding.UTF8.GetBytes(data))}");
        }

        // Move the iron pickaxe so a stale world cannot pass by returning the original inventory.
        var pick = items.Single(i => i.m_dropPrefab.name == "PickaxeIron");
        var slot = new Vector2i(4, 1);
        if (phase == "reopen")
        {
            if (pick.m_gridPos != slot) throw new InvalidOperationException("Pickaxe move was not persisted");
        }
        else
        {
            if (phase == "upgrade")
            {
                if (inventory.GetItemAt(slot.x, slot.y) != null) throw new InvalidOperationException("Occupied test slot");
                pick.m_gridPos = slot;
            }
            var package = new ZPackage();
            inventory.Save(package);
            chest.Set(ZDOVars.s_items, package.GetArray());
            chest.Set(Phase, phase);
        }
        Logger.LogInfo($"EL_SAVE_OK {phase} count={items.Count}");
    }
}
