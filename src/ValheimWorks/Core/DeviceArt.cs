using System;
using System.Globalization;
using System.IO;
using Jotunn.Managers;
using UnityEngine;
using ValheimCommon;

namespace ValheimWorks;

// All meshes and shared materials are prepared once, while assembling the client prefab.
// No material instances, mesh decoding or prefab searches run in the production loop.
internal static class DeviceArt
{
    private static Material wood, stone, atlas, fire;

    private static Material Surface(string name)
    {
        var prefab = PrefabManager.Instance.GetPrefab(name);
        if (!prefab) return null;
        foreach (var renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mat = renderer.sharedMaterial;
            if (mat && mat.shader && mat.shader.isSupported && mat.renderQueue <= 2500 &&
                !mat.IsKeywordEnabled("_ALPHATEST_ON") && mat.mainTexture) return mat;
        }
        return null;
    }

    private static void Materials()
    {
        if (atlas && fire) return;
        wood = Surface("wood_beam_2") ?? Surface("wood_wall");
        stone = Surface("stone_floor") ?? Surface("stone_wall_4x2");
        var shader = Shader.Find("Standard");
        if (!shader) shader = (wood ? wood : stone ? stone : Surface("smelter")).shader;
        atlas = new Material(shader) { name = "VW_OakAndStone", mainTexture = Assets.Load("oak.png") };
        if (atlas.HasProperty("_Glossiness")) atlas.SetFloat("_Glossiness", .08f);
        fire = new Material(atlas) { name = "VW_Molten" };
        if (fire.HasProperty("_EmissionColor"))
        {
            fire.EnableKeyword("_EMISSION");
            fire.SetColor("_EmissionColor", new Color(1.3f, .28f, .025f));
        }
    }

    internal static (GameObject Detail, GameObject Far) Load(GameObject root, string resource, Action<string, GameObject> bind)
    {
        Materials();
        var detail = new GameObject("Detail") { layer = root.layer };
        detail.transform.SetParent(root.transform, false);
        GameObject far = null;
        using var stream = EmbeddedFiles.Open(typeof(Plugin).Assembly, resource);
        using var input = new BinaryReader(stream);
        if (input.ReadInt32() != 1) throw new InvalidDataException(resource);
        int parts = input.ReadInt32();
        for (int i = 0; i < parts; i++)
        {
            // Moving groups have local vertices and an optional pivot named part@x,y,z.
            string name = input.ReadString();
            int marker = name.IndexOf('@');
            Vector3 origin = Vector3.zero;
            if (marker >= 0)
            {
                var xyz = name.Substring(marker + 1).Split(',');
                origin = new Vector3(float.Parse(xyz[0], CultureInfo.InvariantCulture),
                    float.Parse(xyz[1], CultureInfo.InvariantCulture), float.Parse(xyz[2], CultureInfo.InvariantCulture));
                name = name.Substring(0, marker);
            }
            var child = new GameObject(name) { layer = root.layer };
            child.transform.SetParent(name == "far" ? root.transform : detail.transform, false);
            child.transform.localPosition = origin;
            Material native = name == "wood" ? wood : name == "stone" ? stone : null;
            // The native material can use a large atlas. Crop a low-resolution patch instead of
            // repeating its entire texture on every face. Leave vanilla textures and samplers untouched.
            var texture = native ? native.mainTexture : null;
            var pixels = texture ? new Vector2(1f / texture.width, 1f / texture.height) : Vector2.zero;
            int count = input.ReadInt32();
            var points = new Vector3[count];
            var uv = new Vector2[count];
            for (int j = 0; j < count; j++)
            {
                points[j] = new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                var coords = new Vector2(input.ReadSingle(), input.ReadSingle());
                uv[j] = native ? new Vector2(.5f + (coords.x * 8 % 1 - .5f) * 32 * pixels.x,
                    .5f + (coords.y * 4 % 1 - .5f) * 32 * pixels.y) : coords;
            }
            var triangles = new int[input.ReadInt32()];
            for (int j = 0; j < triangles.Length; j++) triangles[j] = input.ReadUInt16();
            var mesh = new Mesh { name = "VW_" + name, vertices = points, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (native) mesh.RecalculateTangents();
            mesh.UploadMeshData(true);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial = native ? native :
                name is "stream" or "embers" or "melt" ? fire : atlas;
            if (name == "far")
            {
                far = child;
                child.SetActive(false);
            }
            else bind(name, child);
        }
        if (!far) throw new InvalidDataException(resource + " missing far mesh");
        return (detail, far);
    }

    // Extract the audio only. Spawning an entire effect prefab could create lights or network objects.
    internal static AudioClip Sound(EffectList effects)
    {
        if (effects?.m_effectPrefabs == null) return null;
        foreach (var effect in effects.m_effectPrefabs)
        {
            if (!effect.m_enabled || !effect.m_prefab) continue;
            var sound = effect.m_prefab.GetComponentInChildren<ZSFX>(true);
            if (sound && sound.m_audioClips is { Length: > 0 }) return sound.m_audioClips[0];
            var source = effect.m_prefab.GetComponentInChildren<AudioSource>(true);
            if (source && source.clip) return source.clip;
        }
        return null;
    }

    internal static AudioSource Speaker(GameObject parent)
    {
        var source = parent.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1;
        source.minDistance = 2;
        source.maxDistance = 25;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.dopplerLevel = 0;
        if (AudioMan.instance) source.outputAudioMixerGroup = AudioMan.instance.m_ambientMixer;
        return source;
    }

    internal static void Set(GameObject obj, bool visible)
    {
        if (obj.activeSelf != visible) obj.SetActive(visible);
    }
}
