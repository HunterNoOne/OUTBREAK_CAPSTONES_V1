using System;
using System.IO;
using System.Linq;
using OUTBREAK.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class InfectedVfxPrefabBuilder
{
    private const string Root = "Assets/Effects/Infected";
    private const string LibraryPath = "Assets/Resources/Effects/InfectedVfxLibrary.asset";
    private const string MapProperty = "Texture2D_23DD87FD";
    private static Material _soft, _dense, _ring;
    private static readonly Color Fever = new Color(1f, 0.26f, 0.055f);
    private static readonly Color Infection = new Color(0.38f, 0.85f, 0.12f);
    private static readonly Color Paralysis = new Color(0.055f, 0.42f, 1f);
    private static readonly Color Outbreak = new Color(1f, 0.12f, 0.035f);


    [MenuItem("Outbreak/Infected/Build Skill VFX Prefabs")]
    public static void Build()
    {
        Directory.CreateDirectory(Root + "/Prefabs");
        Directory.CreateDirectory(Root + "/Materials");
        Directory.CreateDirectory(Root + "/Textures");
        Directory.CreateDirectory("Assets/Resources/Effects");
        AssetDatabase.Refresh();
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Materials/InfectedParticle.shadergraph");
        if (shader == null) throw new InvalidOperationException("Infected HDRP particle Shader Graph is missing.");
        _soft = MaterialAsset("Soft", shader, TextureAsset("Soft", 0));
        _dense = MaterialAsset("Droplet", shader, TextureAsset("Droplet", 1));
        _ring = MaterialAsset("Ring", shader, TextureAsset("Ring", 2));

        InfectedVfxLibrary library = AssetDatabase.LoadAssetAtPath<InfectedVfxLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<InfectedVfxLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }
        library.feverCast = Make("Fever_Cast", root =>
        {
            Particles(root, "Gathering Heat", _soft, Fever, true, 0.55f, 0.14f, 0.24f, 28, 0.035f, 0.015f);
            Particles(root, "Liquid Sparks", _dense, Fever, true, 0.28f, 0.025f, 0.055f, 20, 0.13f, 0.05f);
        });
        library.feverProjectile = Make("Fever_Projectile", root =>
        {
            Particles(root, "Liquid Core", _dense, Fever, true, 0.2f, 0.25f, 0.34f, 36, 0f, 0.025f);
            ParticleSystem trail = Particles(root, "Hot Droplet Wake", _soft, Fever, true, 0.33f,
                0.09f, 0.19f, 36, 0.12f, 0.035f);
            var main = trail.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
        });
        library.feverImpact = Make("Fever_Impact", root =>
        {
            Particles(root, "Splash", _dense, Fever, false, 0.6f, 0.025f, 0.075f, 22, 1.8f, 0.07f);
            Particles(root, "Heat Mist", _soft, Fever, false, 0.8f, 0.3f, 0.55f, 9, 0.4f, 0.12f);
            Ring(root, "Impact Ring", Fever, false, 0.5f, 0.65f);
        });
        library.trailCharge = Make("Trail_Charge", root =>
        {
            Ring(root, "Bio Charge", Infection, true, 0.8f, 1.1f);
            Particles(root, "Rising Spores", _dense, Infection, true, 0.9f, 0.025f, 0.06f, 22, 0.28f, 0.45f);
        });
        library.trailSegment = Make("Trail_Segment", root =>
        {
            ParticleSystem mist = Particles(root, "Biological Mist", _soft,
                new Color(0.25f, 0.62f, 0.055f, 0.5f), false, 3.4f, 0.45f, 0.68f, 0, 0.06f, 0.38f);
            var main = mist.main;
            main.duration = 6f;
            main.maxParticles = 24;
            var emission = mist.emission;
            emission.SetBursts(new ParticleSystem.Burst[0]);
            emission.rateOverTime = 6f;
            mist.transform.localPosition = Vector3.up * 0.16f;
            var shape = mist.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            mist.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem spores = Particles(root, "Settling Spores", _dense, Infection,
                false, 2.8f, 0.015f, 0.03f, 0, 0.055f, 0.45f);
            var sporeMain = spores.main;
            sporeMain.duration = 6f;
            sporeMain.maxParticles = 18;
            var sporeEmission = spores.emission;
            sporeEmission.SetBursts(new ParticleSystem.Burst[0]);
            sporeEmission.rateOverTime = 4f;
            spores.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        });
        library.paralysisScream = Make("Paralysis_Scream", root =>
        {
            Ring(root, "Scream Shockwave", Paralysis, false, 0.65f, 1.5f);
            Particles(root, "Electric Flare", _dense, Paralysis, false, 0.45f, 0.03f, 0.065f, 20, 0.8f, 0.12f);
        });
        library.paralysisHand = Make("Paralysis_Hand", root =>
        {
            Particles(root, "Blue Palm Energy", _soft, Paralysis, true, 0.35f, 0.13f, 0.23f, 22, 0.035f, 0.04f);
            Particles(root, "Charged Sparks", _dense, Paralysis, true, 0.24f, 0.018f, 0.04f, 24, 0.35f, 0.06f);
        });
        library.paralysisImpact = Make("Paralysis_Impact", root =>
        {
            Particles(root, "Electric Contact", _dense, Paralysis, false, 0.45f, 0.02f, 0.05f, 24, 1.25f, 0.045f);
            Ring(root, "Contact Pulse", Paralysis, false, 0.4f, 0.6f);
        });
        library.outbreakCharge = Make("Outbreak_Charge", root =>
        {
            Particles(root, "Mutation Charge", _soft, Outbreak, true, 0.65f, 0.15f, 0.28f, 24, 0.18f, 0.3f);
            Particles(root, "Rage Embers", _dense, Outbreak, true, 0.5f, 0.025f, 0.06f, 24, 0.7f, 0.35f);
        });
        library.outbreakBurst = Make("Outbreak_Burst", root =>
        {
            Ring(root, "Mutation Wave", Outbreak, false, 0.8f, 2.2f);
            Particles(root, "Mutation Flash", _soft, Outbreak, false, 0.5f, 0.3f, 0.6f, 12, 1.1f, 0.2f);
            Particles(root, "Rage Burst", _dense, Outbreak, false, 0.8f, 0.025f, 0.075f, 32, 1.8f, 0.2f);
        });
        library.outbreakAura = Make("Outbreak_Aura", root =>
        {
            Ring(root, "Ground Aura", Outbreak, true, 1f, 1.6f);
            ParticleSystem embers = Particles(root, "Rising Rage", _dense, Outbreak, true, 1.1f,
                0.025f, 0.07f, 32, 0.9f, 0.48f);
            embers.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var shape = embers.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            Particles(root, "Body Haze", _soft, new Color(0.45f, 0.065f, 0.015f, 0.2f),
                true, 0.8f, 0.22f, 0.42f, 12, 0.12f, 0.4f).transform.localPosition = Vector3.up * 0.7f;
        });
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        BindLibrary("Assets/Prefab/Character/InfectedVersion2.prefab", library);
        BindLibrary("Assets/Prefab/Character/Player_V2.prefab", library);
        Validate();
        RenderPreviews();
        Debug.Log("[Infected VFX] Built and validated 11 editable Particle System prefabs; Infected V2 library assigned.");
    }

    private static GameObject Make(string name, Action<Transform> build)
    {
        GameObject root = new GameObject(name, typeof(InfectedVfxInstance));
        root.layer = 2;
        try
        {
            build(root.transform);
            return PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/" + name + ".prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static ParticleSystem Particles(Transform parent, string name, Material material, Color color,
        bool loop, float lifetime, float sizeMin, float sizeMax, float rate, float speed, float radius)
    {
        GameObject node = new GameObject(name, typeof(ParticleSystem));
        node.layer = 2;
        node.transform.SetParent(parent, false);
        ParticleSystem particles = node.GetComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.playOnAwake = false;
        main.loop = loop;
        main.duration = loop ? 1f : 0.2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed);
        main.startColor = color;
        main.maxParticles = loop ? 64 : 40;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.useUnscaledTime = false;
        var emission = particles.emission;
        emission.rateOverTime = loop ? rate : 0f;
        if (!loop) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)rate) });
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius;
        var colors = particles.colorOverLifetime;
        colors.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.12f),
                new GradientAlphaKey(0.45f, 0.65f), new GradientAlphaKey(0f, 1f) });
        colors.color = gradient;
        var sizes = particles.sizeOverLifetime;
        sizes.enabled = true;
        sizes.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 1.2f));
        ParticleSystemRenderer renderer = node.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        particles.useAutoRandomSeed = false;
        particles.randomSeed = (uint)(name.Length * 101 + 47);
        return particles;
    }

    private static void Ring(Transform root, string name, Color color, bool loop, float lifetime, float size)
    {
        ParticleSystem ring = Particles(root, name, _ring, color, loop, lifetime, size, size, loop ? 2f : 1f, 0f, 0.01f);
        ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        var sizes = ring.sizeOverLifetime;
        sizes.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.15f, 1f, 1.4f));
    }

    private static Texture2D TextureAsset(string name, int mode)
    {
        string path = Root + "/Textures/" + name + ".asset";
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture != null) return texture;
        texture = new Texture2D(64, 64, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float nx = (x + 0.5f) / 32f - 1f, ny = (y + 0.5f) / 32f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = mode == 2 ? Mathf.Exp(-Mathf.Pow((r - 0.72f) * 16f, 2f))
                    : Mathf.Pow(Mathf.Clamp01(1f - r), mode == 1 ? 0.65f : 2.2f);
                if (mode == 0) alpha *= 0.7f + Mathf.PerlinNoise(x * 0.11f, y * 0.11f) * 0.3f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        texture.Apply();
        AssetDatabase.CreateAsset(texture, path);
        return texture;
    }

    private static Material MaterialAsset(string name, Shader shader, Texture2D texture)
    {
        string path = Root + "/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
        material.shader = shader;
        material.SetTexture(MapProperty, texture);
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void BindLibrary(string path, InfectedVfxLibrary library)
    {
        if (!File.Exists(path)) return;
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component == null || component.GetType().Name != "InfectedAbilityController") continue;
                SerializedObject serialized = new SerializedObject(component);
                SerializedProperty property = serialized.FindProperty("vfxLibrary");
                if (property == null) continue;
                property.objectReferenceValue = library;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    [MenuItem("Outbreak/Infected/Validate Skill VFX Prefabs")]
    public static void Validate()
    {
        InfectedVfxLibrary library = AssetDatabase.LoadAssetAtPath<InfectedVfxLibrary>(LibraryPath);
        if (library == null) throw new InvalidOperationException("VFX library not built.");
        foreach (var field in typeof(InfectedVfxLibrary).GetFields())
        {
            if (field.FieldType != typeof(GameObject)) continue;
            GameObject prefab = field.GetValue(library) as GameObject;
            if (prefab == null) throw new InvalidOperationException("Missing VFX: " + field.Name);
            if (prefab.GetComponentsInChildren<Collider>(true).Length > 0)
                throw new InvalidOperationException("VFX has a gameplay collider: " + prefab.name);
            ParticleSystem[] particles = prefab.GetComponentsInChildren<ParticleSystem>(true);
            if (particles.Length == 0) throw new InvalidOperationException("Empty VFX: " + prefab.name);
            foreach (ParticleSystem particle in particles)
            {
                Material material = particle.GetComponent<ParticleSystemRenderer>().sharedMaterial;
                if (material == null || material.shader == null || ShaderUtil.ShaderHasError(material.shader))
                    throw new InvalidOperationException("Invalid particle material: " + prefab.name);
                if (particle.main.playOnAwake || particle.collision.enabled)
                    throw new InvalidOperationException("VFX must use manual playback and no collision: " + prefab.name);
            }
        }
        GameObject anchor = new GameObject("VFX lifecycle check");
        anchor.transform.localScale = Vector3.one * 0.01f;
        InfectedVfxInstance hand = InfectedVfxInstance.Spawn(library.paralysisHand, Vector3.zero,
            Quaternion.identity, anchor.transform);
        InfectedVfxInstance trail = InfectedVfxInstance.Spawn(library.trailSegment, Vector3.zero, Quaternion.identity);
        try
        {
            if (Mathf.Abs(hand.transform.lossyScale.x - 1f) > 0.01f)
                throw new InvalidOperationException("Hand VFX inherited model bone scale.");
            trail.SimulateAge(1.5f);
            if (trail.GetComponentsInChildren<ParticleSystem>().Sum(particle => particle.particleCount) == 0)
                throw new InvalidOperationException("Trail particles are empty after age synchronization.");
            hand.StopAndRelease();
            if (hand.transform.parent != null || hand.GetComponentsInChildren<ParticleSystem>().Any(particle => particle.isEmitting))
                throw new InvalidOperationException("Hand VFX did not detach and stop emitting.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(hand.gameObject);
            UnityEngine.Object.DestroyImmediate(trail.gameObject);
            UnityEngine.Object.DestroyImmediate(anchor);
        }
        Debug.Log("[Infected VFX] Validation passed: 11 prefabs, materials, no gameplay colliders; hand scale, stop/detach and trail-age lifecycle checks passed.");
    }

    [MenuItem("Outbreak/Infected/Render Skill VFX Previews")]
    public static void RenderPreviews()
    {
        Directory.CreateDirectory("Artifacts/InfectedVFX");
        InfectedVfxLibrary library = AssetDatabase.LoadAssetAtPath<InfectedVfxLibrary>(LibraryPath);
        if (library == null) return;
        RenderPipelineAsset pipeline = GraphicsSettings.defaultRenderPipeline;
        RenderPipelineAsset quality = QualitySettings.renderPipeline;
        var scene = EditorSceneManager.NewPreviewScene();
        GameObject cameraRoot = new GameObject("VFX preview", typeof(Camera));
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraRoot, scene);
        Camera camera = cameraRoot.GetComponent<Camera>();
        camera.scene = scene;
        camera.transform.position = new Vector3(0f, 1.3f, -3.8f);
        camera.transform.LookAt(Vector3.up * 0.45f);
        camera.orthographic = true;
        camera.orthographicSize = 1.7f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.018f, 0.028f, 0.04f);
        RenderTexture target = new RenderTexture(640, 640, 24);
        camera.targetTexture = target;
        try
        {
            GraphicsSettings.defaultRenderPipeline = null;
            QualitySettings.renderPipeline = null;
            foreach (var field in typeof(InfectedVfxLibrary).GetFields())
            {
                if (field.FieldType != typeof(GameObject)) continue;
                GameObject prefab = field.GetValue(library) as GameObject;
                bool closeup = prefab.name == "Paralysis_Hand" || prefab.name == "Fever_Cast" || prefab.name == "Fever_Projectile";
                camera.orthographicSize = closeup ? 0.45f : 1.7f;
                camera.transform.LookAt(closeup ? Vector3.zero : Vector3.up * 0.45f);
                GameObject instance = UnityEngine.Object.Instantiate(prefab);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(instance, scene);
                var previewMaterials = new System.Collections.Generic.List<Material>();
                try
                {
                    foreach (ParticleSystem particles in instance.GetComponentsInChildren<ParticleSystem>())
                    {
                        var renderer = particles.GetComponent<ParticleSystemRenderer>();
                        Material preview = new Material(Shader.Find("Particles/Standard Unlit"));
                        preview.SetTexture("_MainTex", renderer.sharedMaterial.GetTexture(MapProperty));
                        preview.SetColor("_Color", Color.white);
                        preview.SetFloat("_Mode", 2f);
                        preview.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                        preview.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                        preview.SetInt("_ZWrite", 0);
                        preview.EnableKeyword("_ALPHABLEND_ON");
                        preview.renderQueue = 3000;
                        renderer.sharedMaterial = preview;
                        previewMaterials.Add(preview);
                        particles.Simulate(particles.main.loop ? 0.9f : prefab.name == "Trail_Segment" ? 1.5f : 0.2f, false, true);
                    }
                    camera.Render();
                    Debug.Log("[Infected VFX Preview] " + prefab.name + ": "
                        + instance.GetComponentsInChildren<ParticleSystem>().Sum(particle => particle.particleCount)
                        + " particles rendered.");
                    RenderTexture previous = RenderTexture.active;
                    RenderTexture.active = target;
                    Texture2D png = new Texture2D(640, 640, TextureFormat.RGB24, false);
                    png.ReadPixels(new Rect(0, 0, 640, 640), 0, 0);
                    png.Apply();
                    File.WriteAllBytes("Artifacts/InfectedVFX/" + prefab.name + ".png", png.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(png);
                    RenderTexture.active = previous;
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                    foreach (Material material in previewMaterials) UnityEngine.Object.DestroyImmediate(material);
                }
            }
        }
        finally
        {
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(cameraRoot);
            EditorSceneManager.ClosePreviewScene(scene);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = quality;
        }
    }
}
