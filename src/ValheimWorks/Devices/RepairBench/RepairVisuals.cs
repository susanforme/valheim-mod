using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace ValheimWorks;

internal sealed class RepairVisuals : MonoBehaviour
{
    [SerializeField] private GameObject detail, far;
    [SerializeField] private AudioClip strike;
    [SerializeField] private AudioSource sample;
    private static Material sparksMaterial;
    private ParticleSystem sparks;
    private AudioSource speaker;
    private bool Near => Player.m_localPlayer &&
        (Player.m_localPlayer.transform.position - transform.position).sqrMagnitude <= 32 * 32;

    internal static void Build(GameObject root)
    {
        var art = root.AddComponent<RepairVisuals>();
        (art.detail, art.far) = DeviceArt.Load(root, "repair.mesh", (_, _) => { });
        // Borrow only the game's metal hammer clip and mixer route. Instantiating
        // its effect prefab would also create a second networked effect.
        var hammer = PrefabManager.Instance.GetPrefab("sfx_build_hammer_metal");
        if (hammer)
        {
            art.sample = hammer.GetComponentInChildren<AudioSource>(true);
            var sfx = hammer.GetComponentInChildren<ZSFX>(true);
            if (sfx && sfx.m_audioClips is { Length: > 0 }) art.strike = sfx.m_audioClips[0];
            if (!art.strike && art.sample) art.strike = art.sample.clip;
        }
        if (!art.strike)
        {
            var forge = PrefabManager.Instance.GetPrefab("forge");
            if (forge && forge.TryGetComponent(out CraftingStation station))
                art.strike = DeviceArt.Sound(station.m_repairItemDoneEffects);
        }
        if (!art.strike) Debug.LogWarning("ValheimWorks: no metal hammer or forge repair clip found.");
        var shader = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
        if (shader && !sparksMaterial)
        {
            sparksMaterial = new Material(shader) { name = "VW_RepairSparks" };
            if (sparksMaterial.HasProperty("_SrcBlend"))
                sparksMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (sparksMaterial.HasProperty("_DstBlend"))
                sparksMaterial.SetInt("_DstBlend", (int)BlendMode.One);
            if (sparksMaterial.HasProperty("_ZWrite")) sparksMaterial.SetInt("_ZWrite", 0);
            sparksMaterial.renderQueue = (int)RenderQueue.Transparent;
        }
    }

    private void Start()
    {
        if (!GetComponent<ZNetView>().IsValid()) return;
        Refresh();
        InvokeRepeating(nameof(Refresh), Random.Range(.1f, .9f), 1f);
    }

    private void Refresh()
    {
        bool near = Near;
        DeviceArt.Set(detail, near);
        DeviceArt.Set(far, !near);
        if (near) return;
        if (speaker && speaker.isPlaying) speaker.Stop();
        if (sparks && sparks.isPlaying) sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    internal void Strike()
    {
        if (!Near) return;
        if (!speaker) MakeImpact();
        if (strike) speaker.PlayOneShot(strike);
        if (sparks) sparks.Emit(19);
    }

    // Lazy, one reusable emitter at the top of the anvil. No idle emission or light.
    private void MakeImpact()
    {
        var hit = new GameObject("Hammer strike");
        hit.SetActive(false);
        hit.transform.SetParent(transform, false);
        hit.transform.localPosition = new Vector3(-.29f, 1.278f, .105f);
        hit.transform.localRotation = Quaternion.Euler(-90, 0, 0);
        speaker = DeviceArt.Speaker(hit);
        if (sample && sample.outputAudioMixerGroup) speaker.outputAudioMixerGroup = sample.outputAudioMixerGroup;
        if (sparksMaterial)
        {
            sparks = hit.AddComponent<ParticleSystem>();
            var main = sparks.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.25f, 3.1f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(.18f, .42f);
            main.startSize = new ParticleSystem.MinMaxCurve(.014f, .031f);
            main.gravityModifier = 1.35f;
            var emission = sparks.emission;
            emission.enabled = false;
            var shape = sparks.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = .045f;
            shape.angle = 67;
            var color = sparks.colorOverLifetime;
            var glow = new Gradient();
            glow.SetKeys(new[] { new GradientColorKey(new Color(1, .95f, .58f), 0),
                new GradientColorKey(new Color(1, .52f, .06f), .4f), new GradientColorKey(new Color(1, .14f, 0), 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .55f), new GradientAlphaKey(0, 1) });
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(glow);
            var renderer = sparks.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = sparksMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.7f;
            renderer.velocityScale = .022f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
        hit.SetActive(true);
    }
}
