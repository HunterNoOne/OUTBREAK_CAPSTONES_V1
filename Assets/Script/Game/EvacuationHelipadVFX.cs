using System.Collections.Generic;
using UnityEngine;

namespace Outbreak.Game
{
    /// <summary>
    /// Quản lý toàn bộ hiệu ứng hình ảnh cho Bãi Đáp Trực Thăng (EvacuationHelipad):
    /// - Trụ sáng Beacon, đèn Spotlight / PointLight.
    /// - Vòng khói pháo sáng (SmokePerimeter) bao quanh chu vi zoneRadius (hoặc customSmokeEffect do người dùng gán).
    /// </summary>
    public class EvacuationHelipadVFX : MonoBehaviour
    {
        [Header("Smoke Perimeter Settings")]
        [Tooltip("Kéo ParticleSystem khói tuỳ chỉnh vào đây nếu muốn thay thế hiệu ứng khói mặc định.")]
        [SerializeField] private ParticleSystem customSmokeEffect;
        [Tooltip("Tuỳ chọn: Kéo Material khói HDRP (ví dụ Soft.mat) nếu muốn ghi đè material mặc định.")]
        [SerializeField] private Material smokeMaterialOverride;
        [SerializeField] private float smokeRateOverTime = 72f;
        [SerializeField] private float smokeMinSize = 2.0f;
        [SerializeField] private float smokeMaxSize = 3.4f;
        [Range(0f, 1f)]
        [SerializeField] private float smokeAlpha = 0.78f;
        [SerializeField] private float smokeNoiseStrength = 0.35f;
        [SerializeField] private float smokeHdrIntensity = 3.0f;

        private int _helipadIndex;
        private float _zoneRadius = 7.0f;
        private bool _initialized;
        private bool _loggedSmokeStart;
        private bool _smokeUsesUnlitFallback;

        private GameObject _externalBeaconVisual;
        private Light _externalBeaconLight;
        private GameObject _externalLandingCircleVisual;

        private GameObject _beaconPillar;
        private Light _beaconSpotlight;
        private Light _beaconPointLight;

        private readonly List<Material> _ownedMaterials = new List<Material>();

        private ParticleSystem _smokePerimeter;
        private Texture2D _smokeTexture;
        private Material _smokeMaterial;

        public void Initialize(
            int helipadIndex,
            float zoneRadius,
            GameObject existingBeacon = null,
            Light existingBeaconLight = null,
            GameObject existingLandingCircle = null)
        {
            _helipadIndex = helipadIndex;
            _zoneRadius = Mathf.Max(0.5f, zoneRadius);
            _externalBeaconVisual = existingBeacon;
            _externalBeaconLight = existingBeaconLight;
            _externalLandingCircleVisual = existingLandingCircle;

            if (_initialized) return;
            _initialized = true;

            BuildOrEnhanceVisuals();
        }

        public void SetActive(bool active)
        {
            if (_externalBeaconVisual != null && _externalBeaconVisual.activeSelf != active)
                _externalBeaconVisual.SetActive(active);

            if (_beaconPillar != null && _beaconPillar.activeSelf != active)
                _beaconPillar.SetActive(active);

            if (_externalBeaconLight != null && _externalBeaconLight.enabled != active)
                _externalBeaconLight.enabled = active;

            if (_beaconSpotlight != null && _beaconSpotlight.enabled != active)
                _beaconSpotlight.enabled = active;

            if (_beaconPointLight != null && _beaconPointLight.enabled != active)
                _beaconPointLight.enabled = active;

            if (_externalLandingCircleVisual != null && _externalLandingCircleVisual.activeSelf != active)
                _externalLandingCircleVisual.SetActive(active);

            ParticleSystem activeSmoke = GetActiveSmokeSystem();
            if (activeSmoke != null)
            {
                if (active)
                {
                    if (!activeSmoke.gameObject.activeSelf)
                        activeSmoke.gameObject.SetActive(true);

                    var psRenderer = activeSmoke.GetComponent<ParticleSystemRenderer>();
                    if (psRenderer != null && !psRenderer.enabled)
                        psRenderer.enabled = true;

                    if (!activeSmoke.isPlaying)
                        activeSmoke.Play();

                    if (!_loggedSmokeStart)
                    {
                        _loggedSmokeStart = true;
                        Material mat = psRenderer != null ? psRenderer.sharedMaterial : null;
                        string shaderName = (mat != null && mat.shader != null) ? mat.shader.name : "null";
                        Debug.Log($"[EvacuationHelipadVFX] SmokePerimeter active={active}, isPlaying={activeSmoke.isPlaying}, shader={shaderName}, pos={activeSmoke.transform.position}", this);
                    }
                }
                else
                {
                    if (activeSmoke.isPlaying || activeSmoke.particleCount > 0)
                        activeSmoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    _loggedSmokeStart = false;
                }
            }
        }

        public void UpdateStateVisuals(bool isContested, bool isVaccineInZone, EvacSubState evacState)
        {
            Color baseColor = _helipadIndex == 0 ? new Color(0f, 0.95f, 1f) : new Color(1f, 0.78f, 0.15f);

            if (isContested)
            {
                // BỊ TRANH CHẤP: Chớp đỏ dồn dập (Red Alert 9Hz)
                bool strobeOn = (Mathf.Sin(Time.time * 18f) > 0f);
                Color alertColor = strobeOn ? new Color(1f, 0.1f, 0.1f) : new Color(0.15f, 0f, 0f);
                ApplyBorderColor(alertColor);

                if (_beaconSpotlight != null)
                {
                    _beaconSpotlight.color = Color.red;
                    _beaconSpotlight.intensity = strobeOn ? 4.5f : 0.5f;
                }
                if (_beaconPointLight != null)
                {
                    _beaconPointLight.color = Color.red;
                    _beaconPointLight.intensity = strobeOn ? 3.0f : 0.2f;
                }
            }
            else if (!isVaccineInZone)
            {
                // VẮC-XIN RƠI NGOÀI BÃI: Chớp cam cảnh báo (4Hz)
                bool strobeOn = (Mathf.Sin(Time.time * 8f) > 0f);
                Color warnColor = strobeOn ? new Color(1f, 0.5f, 0f) : new Color(0.2f, 0.1f, 0f);
                ApplyBorderColor(warnColor);

                if (_beaconSpotlight != null)
                {
                    _beaconSpotlight.color = new Color(1f, 0.6f, 0f);
                    _beaconSpotlight.intensity = strobeOn ? 3.5f : 1f;
                }
                if (_beaconPointLight != null)
                {
                    _beaconPointLight.color = new Color(1f, 0.6f, 0f);
                    _beaconPointLight.intensity = strobeOn ? 2.5f : 0.5f;
                }
            }
            else if (evacState == EvacSubState.BoardingWindow)
            {
                // LÊN TRỰC THĂNG: Chớp xung điện Cyber Cyan nhanh (6Hz)
                bool strobeOn = (Mathf.Sin(Time.time * 12f) > 0f);
                Color boardColor = strobeOn ? Color.white : new Color(0f, 0.95f, 1f);
                ApplyBorderColor(boardColor);

                if (_beaconSpotlight != null)
                {
                    _beaconSpotlight.color = boardColor;
                    _beaconSpotlight.intensity = strobeOn ? 5f : 2f;
                }
                if (_beaconPointLight != null)
                {
                    _beaconPointLight.color = boardColor;
                    _beaconPointLight.intensity = strobeOn ? 3.5f : 1.5f;
                }
            }
            else
            {
                // PHÒNG THỦ AN TOÀN: Sóng Neon mượt mà (Wave pulse)
                float pulse = (Mathf.Sin(Time.time * 4f) + 1f) * 0.5f;
                Color pulseColor = Color.Lerp(baseColor * 0.8f, baseColor * 1.8f, pulse);
                ApplyBorderColor(pulseColor);

                if (_beaconSpotlight != null)
                {
                    _beaconSpotlight.color = baseColor;
                    _beaconSpotlight.intensity = Mathf.Lerp(2.5f, 4.0f, pulse);
                }
                if (_beaconPointLight != null)
                {
                    _beaconPointLight.color = baseColor;
                    _beaconPointLight.intensity = Mathf.Lerp(1.8f, 3.0f, pulse);
                }
            }
        }

        private ParticleSystem GetActiveSmokeSystem()
        {
            return customSmokeEffect != null ? customSmokeEffect : _smokePerimeter;
        }

        private void BuildOrEnhanceVisuals()
        {
            Color themeColor = _helipadIndex == 0 ? new Color(0f, 0.95f, 1f) : new Color(1f, 0.78f, 0.15f);

            // 1. Tìm hoặc tạo Beacon Visual trụ sáng phát quang
            Transform existingBeacon = transform.Find("BeaconVisual");
            if (existingBeacon == null) existingBeacon = transform.Find("Visual");
            if (existingBeacon == null)
            {
                _beaconPillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _beaconPillar.name = "BeaconVisual";
                _beaconPillar.transform.SetParent(transform, false);
                _beaconPillar.transform.localPosition = new Vector3(0f, 3.5f, 0f);
                _beaconPillar.transform.localScale = new Vector3(0.35f, 3.5f, 0.35f);
                var col = _beaconPillar.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }
            else
            {
                _beaconPillar = existingBeacon.gameObject;
            }

            Shader shader = FindLitFallbackShader();
            Material pillarMat = new Material(shader);
            pillarMat.name = $"Helipad_{(_helipadIndex == 0 ? "Alpha" : "Beta")}_PillarMat";
            pillarMat.color = themeColor;
            pillarMat.SetColor("_BaseColor", themeColor);
            pillarMat.SetColor("_EmissionColor", themeColor * 2.5f);
            pillarMat.EnableKeyword("_EMISSION");
            _ownedMaterials.Add(pillarMat);

            var rend = _beaconPillar.GetComponent<Renderer>();
            if (rend != null) rend.sharedMaterial = pillarMat;

            // 2. Đèn Spotlight rọi từ trên cao xuống
            Transform spotTr = transform.Find("Spotlight");
            if (spotTr == null)
            {
                GameObject spotGO = new GameObject("Spotlight");
                spotGO.transform.SetParent(transform, false);
                spotGO.transform.localPosition = new Vector3(0f, 8f, 0f);
                spotGO.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                _beaconSpotlight = spotGO.AddComponent<Light>();
                _beaconSpotlight.type = LightType.Spot;
                _beaconSpotlight.range = 14f;
                _beaconSpotlight.spotAngle = 65f;
                _beaconSpotlight.color = themeColor;
                _beaconSpotlight.intensity = 3.5f;
            }
            else
            {
                _beaconSpotlight = spotTr.GetComponent<Light>();
            }

            // 3. Đèn PointLight phát sáng mặt đất
            Transform pointTr = transform.Find("PointLight");
            if (pointTr == null)
            {
                GameObject pointGO = new GameObject("PointLight");
                pointGO.transform.SetParent(transform, false);
                pointGO.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                _beaconPointLight = pointGO.AddComponent<Light>();
                _beaconPointLight.type = LightType.Point;
                _beaconPointLight.range = 10f;
                _beaconPointLight.color = themeColor;
                _beaconPointLight.intensity = 2.5f;
            }
            else
            {
                _beaconPointLight = pointTr.GetComponent<Light>();
            }

            // 4. Tạo hiệu ứng vòng khói pháo sáng bao quanh chu vi zoneRadius (trừ khi đã gán customSmokeEffect)
            if (customSmokeEffect == null)
            {
                BuildSmokePerimeter(themeColor);
            }
            else
            {
                customSmokeEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void BuildSmokePerimeter(Color themeColor)
        {
            Transform smokeTr = transform.Find("SmokePerimeter");
            GameObject smokeGO;
            if (smokeTr == null)
            {
                smokeGO = new GameObject("SmokePerimeter");
                smokeGO.transform.SetParent(transform, false);
            }
            else
            {
                smokeGO = smokeTr.gameObject;
            }

            smokeGO.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            smokeGO.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            _smokePerimeter = smokeGO.GetComponent<ParticleSystem>();
            if (_smokePerimeter == null)
            {
                _smokePerimeter = smokeGO.AddComponent<ParticleSystem>();
            }

            _smokePerimeter.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            float rate = Mathf.Max(smokeRateOverTime, 64f);
            float minSz = Mathf.Max(smokeMinSize, 1.8f);
            float maxSz = Mathf.Max(smokeMaxSize, minSz + 1.0f);
            float alpha = Mathf.Clamp01(Mathf.Max(smokeAlpha, 0.65f));
            float hdr = Mathf.Max(1f, smokeHdrIntensity);

            var main = _smokePerimeter.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(minSz, maxSz);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 360f * Mathf.Deg2Rad);
            main.startColor = new Color(themeColor.r * hdr, themeColor.g * hdr, themeColor.b * hdr, alpha);
            main.maxParticles = 320;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = _smokePerimeter.emission;
            emission.enabled = true;
            emission.rateOverTime = rate;

            var shape = _smokePerimeter.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = _zoneRadius;
            shape.radiusThickness = 0.08f;

            var colorOverLifetime = _smokePerimeter.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient smokeGrad = new Gradient();
            smokeGrad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.65f, 0.2f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(smokeGrad);

            var sizeOverLifetime = _smokePerimeter.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.7f),
                new Keyframe(1f, 1.45f)
            );
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            var noise = _smokePerimeter.noise;
            noise.enabled = true;
            noise.strength = smokeNoiseStrength;
            noise.frequency = 0.45f;

            if (_smokeTexture == null)
                _smokeTexture = CreateSoftSmokeTexture();
            if (_smokeMaterial == null)
                _smokeMaterial = CreateSmokeMaterial(_smokeTexture, smokeMaterialOverride, out _smokeUsesUnlitFallback);

            var psRenderer = _smokePerimeter.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                psRenderer.enabled = true;
                psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
                psRenderer.sharedMaterial = _smokeMaterial;
                psRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                psRenderer.receiveShadows = false;
            }
        }

        private void ApplyBorderColor(Color col)
        {
            float r = Mathf.Clamp01(col.r);
            float g = Mathf.Clamp01(col.g);
            float b = Mathf.Clamp01(col.b);
            float alpha = Mathf.Clamp01(Mathf.Max(smokeAlpha, 0.65f));
            float hdr = Mathf.Max(1f, smokeHdrIntensity);
            Color hdrSmokeColor = new Color(r * hdr, g * hdr, b * hdr, alpha);

            ParticleSystem activeSmoke = GetActiveSmokeSystem();
            if (activeSmoke != null)
            {
                var main = activeSmoke.main;
                main.startColor = hdrSmokeColor;
            }

            if (_smokeUsesUnlitFallback && _smokeMaterial != null)
            {
                if (_smokeMaterial.HasProperty("_UnlitColor"))
                    _smokeMaterial.SetColor("_UnlitColor", new Color(r, g, b, alpha));
                if (_smokeMaterial.HasProperty("_EmissiveColor"))
                    _smokeMaterial.SetColor("_EmissiveColor", hdrSmokeColor);
            }
        }

        private static Shader FindLitFallbackShader()
        {
            Shader s = Shader.Find("HDRP/Lit");
            if (s != null) return s;
            s = Shader.Find("HDRP/Unlit");
            if (s != null) return s;
            s = Shader.Find("Universal Render Pipeline/Lit");
            if (s != null) return s;
            s = Shader.Find("Standard");
            if (s != null) return s;
            return Shader.Find("Unlit/Color");
        }

        private static Texture2D CreateSoftSmokeTexture()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "HelipadSoftSmokeTex";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float half = (size - 1) * 0.5f;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float t = Mathf.Clamp01(1f - dist);
                    // Smooth falloff from center to 0 at edges so particles billow softly with no square corners
                    float alpha = t * t * (3f - 2f * t);
                    alpha = Mathf.Pow(alpha, 1.35f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Material CreateSmokeMaterial(Texture2D smokeTex, Material overrideMat, out bool usesUnlitFallback)
        {
            usesUnlitFallback = false;

            if (overrideMat != null)
            {
                Material cloned = new Material(overrideMat);
                cloned.name = "HelipadSmokePerimeterMat_Override";
                return cloned;
            }

            // Unity 6 HDRP drops non-HDRP shaders (e.g. Sprites/Default) on 3D ParticleSystemRenderers.
            // Prioritize the project's proven HDRP particle Shader Graph ("Shader Graphs/Particles/InfectedParticle",
            // used by Assets/Effects/Infected/Materials/Soft.mat), which natively reads Particle Vertex Color + Emission + Alpha.
            string[] shaderCandidates =
            {
                "Shader Graphs/Particles/InfectedParticle",
                "HDRP/Unlit",
                "Universal Render Pipeline/Particles/Unlit",
                "Particles/Standard Unlit",
                "Sprites/Default"
            };

            Shader chosen = null;
            for (int i = 0; i < shaderCandidates.Length; i++)
            {
                Shader s = Shader.Find(shaderCandidates[i]);
                if (s != null)
                {
                    chosen = s;
                    break;
                }
            }

            if (chosen == null)
                chosen = Shader.Find("Sprites/Default");

            Material mat = new Material(chosen);
            mat.name = "HelipadSmokePerimeterMat";

            string chosenName = chosen != null ? chosen.name : string.Empty;
            usesUnlitFallback = string.Equals(chosenName, "HDRP/Unlit", System.StringComparison.Ordinal);

            // Bind procedural soft radial smoke texture across all supported property names
            mat.mainTexture = smokeTex;
            if (mat.HasProperty("Texture2D_23DD87FD")) mat.SetTexture("Texture2D_23DD87FD", smokeTex);
            if (mat.HasProperty("_UnlitColorMap")) mat.SetTexture("_UnlitColorMap", smokeTex);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", smokeTex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", smokeTex);

            if (mat.HasProperty("_UnlitColor")) mat.SetColor("_UnlitColor", Color.white);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.white);
            if (mat.HasProperty("_EmissiveColor")) mat.SetColor("_EmissiveColor", Color.white * 2.5f);
            if (mat.HasProperty("_EmissiveExposureWeight")) mat.SetFloat("_EmissiveExposureWeight", 0f);
            if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));

            // Configure exact HDRP Transparent alpha-blending state (matching Assets/Effects/Infected/Materials/Soft.mat)
            mat.SetOverrideTag("RenderType", "Transparent");
            if (mat.HasProperty("_SurfaceType")) mat.SetFloat("_SurfaceType", 1f);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_RenderQueueType")) mat.SetFloat("_RenderQueueType", 4f);
            if (mat.HasProperty("_BlendMode")) mat.SetFloat("_BlendMode", 0f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_AlphaCutoffEnable")) mat.SetFloat("_AlphaCutoffEnable", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_AlphaSrcBlend")) mat.SetFloat("_AlphaSrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_AlphaDstBlend")) mat.SetFloat("_AlphaDstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_TransparentZWrite")) mat.SetFloat("_TransparentZWrite", 0f);
            if (mat.HasProperty("_EnableFogOnTransparent")) mat.SetFloat("_EnableFogOnTransparent", 1f);
            if (mat.HasProperty("_CullMode")) mat.SetFloat("_CullMode", 2f);
            if (mat.HasProperty("_CullModeForward")) mat.SetFloat("_CullModeForward", 2f);

            mat.SetShaderPassEnabled("TransparentDepthPrepass", false);
            mat.SetShaderPassEnabled("TransparentDepthPostpass", false);
            mat.SetShaderPassEnabled("TransparentBackface", false);
            mat.SetShaderPassEnabled("DepthOnly", false);
            mat.SetShaderPassEnabled("MOTIONVECTORS", false);

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ENABLE_FOG_ON_TRANSPARENT");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return mat;
        }

        private void OnDestroy()
        {
            if (_smokeMaterial != null)
            {
                Destroy(_smokeMaterial);
                _smokeMaterial = null;
            }

            if (_smokeTexture != null)
            {
                Destroy(_smokeTexture);
                _smokeTexture = null;
            }

            for (int i = 0; i < _ownedMaterials.Count; i++)
            {
                if (_ownedMaterials[i] != null)
                    Destroy(_ownedMaterials[i]);
            }
            _ownedMaterials.Clear();
        }
    }
}
