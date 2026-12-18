using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;
using static ValheimWorks.DeviceArt;

namespace ValheimWorks;

public sealed class WorkshopVisuals : MonoBehaviour
{
    // These fields are cloned with the prefab. None of them carry production state.
    [SerializeField] private WorkKind kind;
    [SerializeField] private GameObject detail, far, embers;
    [SerializeField] private Transform stir, liquid, paddle, gear, dough, knife, roller, fillet;
    [SerializeField] private Vector3 liquidOrigin, knifeOrigin, rollerOrigin, filletOrigin;
    [SerializeField] private AudioClip loopClip, accentClip, boardClip;
    [SerializeField] private ParticleSystem steam;
    private AudioSource speaker;
    private float clock, remaining, nextAccent;

    private bool Near => Player.m_localPlayer &&
        (transform.position - Player.m_localPlayer.transform.position).sqrMagnitude <= 32 * 32;

    internal static void Build(GameObject root, WorkKind kind)
    {
        if (GUIManager.IsHeadless()) return;
        var art = root.AddComponent<WorkshopVisuals>();
        art.enabled = false;
        art.kind = kind;
        (art.detail, art.far) = DeviceArt.Load(root, kind.ToString().ToLowerInvariant() + ".mesh", art.Bind);
        art.Audio();
        if (kind == WorkKind.Kettle) art.Steam();
    }

    private void Bind(string name, GameObject part)
    {
        var pivot = part.transform;
        switch (name)
        {
            case "stir": stir = pivot; return;
            case "paddle": paddle = pivot; return;
            case "gear": gear = pivot; return;
            case "knife": knife = pivot; knifeOrigin = pivot.localPosition; return;
            case "roller": roller = pivot; rollerOrigin = pivot.localPosition; return;
            case "liquid": liquid = pivot; liquidOrigin = pivot.localPosition; break;
            case "embers": embers = part; break;
            case "dough": dough = pivot; break;
            case "fillet": fillet = pivot; filletOrigin = pivot.localPosition; break;
            default: return;
        }
        part.SetActive(false);
    }

    // Only read native clips at registration. Do not instantiate the original station
    // or its effects. Optional audio can be absent on modified vanilla prefabs.
    private static AudioClip Loop(string name)
    {
        var prefab = PrefabManager.Instance.GetPrefab(name);
        if (!prefab) return null;
        foreach (var source in prefab.GetComponentsInChildren<AudioSource>(true))
        {
            if (!source.loop) continue;
            if (source.clip) return source.clip;
            if (source.TryGetComponent(out ZSFX sound) && sound.m_audioClips is { Length: > 0 })
                return sound.m_audioClips[0];
        }
        return null;
    }

    private static AudioClip Craft(string name)
    {
        var prefab = PrefabManager.Instance.GetPrefab(name);
        if (!prefab || !prefab.TryGetComponent(out CraftingStation station)) return null;
        return Sound(station.m_craftItemEffects) ?? Sound(station.m_craftItemDoneEffects);
    }

    private void Audio()
    {
        switch (kind)
        {
            case WorkKind.Kettle:
                loopClip = Loop("fire_pit");
                accentClip = Loop("piece_MeadCauldron") ?? Loop("piece_cauldron") ??
                    Loop("fermenter") ?? Craft("piece_MeadCauldron") ?? Craft("piece_cauldron");
                break;
            case WorkKind.Kneader:
                loopClip = Loop("piece_spinningwheel") ?? Loop("windmill");
                accentClip = Craft("piece_preptable") ?? Craft("piece_cauldron");
                break;
            case WorkKind.Prep:
            case WorkKind.Fish:
                if (kind == WorkKind.Prep) loopClip = Loop("piece_spinningwheel");
                var board = PrefabManager.Instance.GetPrefab("wood_floor");
                var knock = board && board.TryGetComponent(out WearNTear wear) ? Sound(wear.m_hitEffect) : null;
                accentClip = Craft("piece_preptable") ?? knock ?? Craft("piece_workbench");
                if (kind == WorkKind.Fish && knock != accentClip) boardClip = knock;
                break;
        }
    }

    // Four small, short-lived billboards. All kettles share the same tiny texture.
    private void Steam()
    {
        var shader = Shader.Find("Sprites/Default");
        if (!shader) return;
        var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 16; y++)
        for (int x = 0; x < 16; x++)
        {
            float dx = x - 7.5f, dy = y - 7.5f;
            texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - (dx * dx + dy * dy) / 60)));
        }
        texture.Apply(false, true);
        var cloud = new GameObject("Steam") { layer = detail.layer };
        cloud.SetActive(false);
        cloud.transform.SetParent(detail.transform, false);
        cloud.transform.localPosition = liquidOrigin + .035f * Vector3.up;
        cloud.transform.localRotation = Quaternion.Euler(-90, 0, 0);
        steam = cloud.AddComponent<ParticleSystem>();
        var main = steam.main;
        main.playOnAwake = false;
        main.loop = true;
        main.maxParticles = 4;
        main.startLifetime = 1.65f;
        main.startSize = new ParticleSystem.MinMaxCurve(.22f, .37f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.32f, .46f);
        main.startColor = new Color(.9f, .92f, .97f, .35f);
        var shape = steam.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 12;
        shape.radius = .37f;
        var emission = steam.emission;
        emission.enabled = true;
        emission.rateOverTime = 2;
        var growth = steam.sizeOverLifetime;
        growth.enabled = true;
        growth.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .5f, 1, 1.5f));
        var fade = steam.colorOverLifetime;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .22f), new GradientAlphaKey(0, 1) });
        fade.enabled = true;
        fade.color = new ParticleSystem.MinMaxGradient(gradient);
        var renderer = cloud.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = new Material(shader) { name = "VW_Steam", mainTexture = texture };
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    internal void Show(bool working, float progress)
    {
        if (!Near) { Distant(); return; }
        Set(far, false);
        Set(detail, true);
        if (!working) { Rest(); return; }
        int duration = WorkshopAssets.Seconds(kind);
        float elapsed = Mathf.Clamp01(progress) * duration;
        if (kind == WorkKind.Fish) remaining = duration - elapsed;
        if (enabled) return;
        if (embers) Set(embers, true);
        if (liquid) Set(liquid.gameObject, true);
        if (dough) Set(dough.gameObject, true);
        if (steam)
        {
            steam.gameObject.SetActive(true);
            steam.Play(false);
        }
        if (loopClip || accentClip)
        {
            if (!speaker)
            {
                speaker = Speaker(detail);
                speaker.volume = .18f;
                speaker.clip = loopClip;
                speaker.loop = loopClip != null;
            }
            if (loopClip) speaker.Play();
        }
        clock = elapsed;
        nextAccent = kind is WorkKind.Prep or WorkKind.Fish
            ? (Mathf.Floor(elapsed / CutPeriod) + 1) * CutPeriod : elapsed;
        enabled = true;
    }

    private void Distant()
    {
        Rest();
        Set(detail, false);
        Set(far, true);
    }

    private void Rest()
    {
        if (!enabled) return;
        enabled = false;
        if (speaker) speaker.Stop();
        if (steam)
        {
            steam.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            steam.gameObject.SetActive(false);
        }
        if (embers) Set(embers, false);
        if (liquid) Set(liquid.gameObject, false);
        if (dough) Set(dough.gameObject, false);
        if (fillet) Set(fillet.gameObject, false);
        if (stir) stir.localRotation = Quaternion.identity;
        if (paddle) paddle.localRotation = gear.localRotation = Quaternion.identity;
        if (knife) knife.localPosition = knifeOrigin;
        if (roller)
        {
            roller.localPosition = rollerOrigin;
            roller.localRotation = Quaternion.identity;
        }
    }

    private const float CutPeriod = .86f;

    private void Update()
    {
        if (!Near) { Distant(); return; }
        float dt = Time.deltaTime;
        clock += dt;
        if (accentClip && clock >= nextAccent)
        {
            speaker.PlayOneShot(accentClip, .85f);
            if (boardClip) speaker.PlayOneShot(boardClip, .4f);
            float spacing = kind is WorkKind.Prep or WorkKind.Fish ? CutPeriod : 2.7f;
            // Skip missed beats after a stall instead of playing a burst of queued sounds.
            nextAccent = (Mathf.Floor(clock / spacing) + Mathf.Max(1, Mathf.Ceil(accentClip.length / spacing))) * spacing;
        }
        switch (kind)
        {
            case WorkKind.Kettle:
                stir.localRotation = Quaternion.Euler(0, clock * 62, 0);
                liquid.localRotation = Quaternion.Euler(0, clock * 27, 0);
                liquid.localPosition = liquidOrigin + Vector3.up * (.013f * Mathf.Sin(clock * 8));
                break;
            case WorkKind.Kneader:
                // Twelve teeth on the drive wheel, eight on the follower.
                paddle.localRotation = Quaternion.Euler(0, clock * 48, 0);
                gear.localRotation = Quaternion.Euler(0, clock * -72, 0);
                dough.localRotation = Quaternion.Euler(0, clock * 9, 0);
                break;
            case WorkKind.Prep:
            case WorkKind.Fish:
                float cycle = clock * Mathf.PI / CutPeriod;
                float lift = Mathf.Sin(cycle);
                knife.localPosition = knifeOrigin + Vector3.up * (.18f * lift * lift);
                if (kind == WorkKind.Prep)
                {
                    float travel = .14f / 1.265f * Mathf.Sin(cycle);
                    roller.localPosition = rollerOrigin + Vector3.forward * travel;
                    roller.localRotation = Quaternion.Euler(travel / (.08f / 1.265f) * Mathf.Rad2Deg, 0, 0);
                }
                else
                {
                    remaining -= dt;
                    bool sliding = remaining > 0 && remaining < .9f;
                    Set(fillet.gameObject, sliding);
                    if (sliding)
                    {
                        float t = 1 - remaining / .9f;
                        fillet.localPosition = filletOrigin + new Vector3(0, -.31f, -.55f) * (t * t);
                    }
                }
                break;
        }
    }
}
