using UnityEngine;
using static ValheimWorks.DeviceArt;

namespace ValheimWorks;

public sealed class FoundryVisuals : MonoBehaviour
{
    public Transform Crucible;
    public GameObject Copper, Tin, Embers, Stream, Melt, Detail, Far;
    private static AudioClip loadClip, castClip;
    private AudioSource speaker;
    private int previousStock = -1;
    private bool Near => Player.m_localPlayer &&
        (transform.position - Player.m_localPlayer.transform.position).sqrMagnitude <= 32 * 32;
    private float elapsed;
    private long lastPour = -1;

    // Only called during prefab registration. Unity clones the references, not the mesh data.
    internal static void Build(GameObject root, Smelter smelter)
    {
        var art = root.AddComponent<FoundryVisuals>();
        art.enabled = false;
        loadClip = Sound(smelter.m_oreAddedEffects);
        castClip = Sound(smelter.m_produceEffects);
        (art.Detail, art.Far) = DeviceArt.Load(root, "foundry.mesh", (name, child) =>
        {
            switch (name)
            {
                case "pot":
                    art.Crucible = child.transform;
                    art.Crucible.localPosition = new Vector3(0, 1.52f, 0);
                    return;
                case "melt":
                    child.transform.SetParent(art.Crucible, false);
                    art.Melt = child;
                    break;
                case "copper": art.Copper = child; break;
                case "tin": art.Tin = child; break;
                case "embers": art.Embers = child; break;
                case "stream": art.Stream = child; break;
                default: return;
            }
            child.SetActive(false);
        });
    }

    private void Play(AudioClip clip)
    {
        if (!clip) return;
        if (!speaker) speaker = Speaker(Detail);
        speaker.PlayOneShot(clip, .55f);
    }

    private void ShowDistant()
    {
        if (enabled)
        {
            enabled = false;
            Crucible.localRotation = Quaternion.identity;
            Set(Stream, false);
        }
        Set(Detail, false);
        Set(Far, true);
    }

    internal void Show(Batch batch, long now)
    {
        int stock = batch.Copper + batch.Tin;
        bool added = previousStock >= 0 && stock > previousStock;
        previousStock = stock;
        if (!Near) { ShowDistant(); return; }
        Set(Far, false);
        Set(Detail, true);
        if (added) Play(loadClip);
        Set(Copper, batch.Copper > 0);
        Set(Tin, batch.Tin > 0);
        Set(Embers, batch.Working);
        Set(Melt, batch.Working);
        if (enabled || !batch.Working || batch.Started == lastPour || batch.Started + Plugin.Seconds > now + 1) return;
        lastPour = batch.Started;
        elapsed = 0;
        enabled = true;
    }

    private void Update()
    {
        if (!Near) { ShowDistant(); return; }
        elapsed += Time.deltaTime;
        float tilt = Mathf.Clamp01(Mathf.Min(elapsed, 1.25f - elapsed) * 3.5f);
        Crucible.localRotation = Quaternion.Euler(-34 * tilt, 0, 0);
        if (tilt > .8f && !Stream.activeSelf) Play(castClip);
        Set(Stream, tilt > .8f);
        if (elapsed >= 1.25f) enabled = false;
    }
}
