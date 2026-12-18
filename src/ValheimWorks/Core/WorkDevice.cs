using System;
using UnityEngine;

namespace ValheimWorks;

public abstract class WorkDevice : MonoBehaviour
{
    // Local X/Z offsets of the feet, serialized with the prefab for placement ghosts.
    public Vector2 Feet;
    public BoxCollider[] Volumes;
    internal float UnsupportedSince = -1f;
    internal ushort SupportOwnerRevision;
    internal abstract ZDO Record { get; }
    internal abstract void Commit(Player player, bool option, string recipe, int epoch, ItemDrop.ItemData preferred);
    internal static long Now => ZNet.instance.GetTime().Ticks / TimeSpan.TicksPerSecond;

    internal static void Notify(string token)
    {
        if (Player.m_localPlayer) Player.m_localPlayer.Message(MessageHud.MessageType.Center, token);
    }

    internal void Drop(ItemDrop prefab, int count, bool marked, ZDO z, int quality = 0)
    {
        if (count <= 0) return;
        var item = prefab.m_itemData.Clone();
        item.m_dropPrefab = prefab.gameObject;
        if (quality > 0) item.m_quality = quality;
        item.m_worldLevel = (byte)Game.m_worldLevel;
        // Vanilla CheatUtils.IsCheated is internal. Only revision 2 marks this object.
        item.m_cheated |= (marked || z.GetInt(ZDOVars.s_cheated) == 2) && !PlayerProfile.s_bypassCheatChecks;
        var point = transform.TransformPoint(new Vector3(0, .55f, -(Feet.y + DeviceFootprint.Inset + .38f)));
        while (count > 0)
        {
            int amount = Math.Min(count, Math.Max(1, item.m_shared.m_maxStackSize));
            ItemDrop.DropItem(item, amount, point, transform.rotation);
            count -= amount;
        }
    }
}
