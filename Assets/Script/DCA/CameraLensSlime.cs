using TMPro;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Game;

/// <summary>
/// Chất nhờn Infected chọi vào một camera an ninh đang chiếu lên TV sảnh.
/// - Lớp nhờn dán sát ống kính camera render: TV sảnh, lưới DCA và màn hình xem đơn đều bị che theo
///   vì chính hình camera ghi lại đã dính nhờn.
/// - Cục nhờn bám bên ngoài model camera để người chơi trong map nhìn thấy và tới lau.
/// - Dòng cảnh báo nhấp nháy trên TV sảnh.
/// </summary>
public class CameraLensSlime : MonoBehaviour
{
    private const float SplatSeconds = 0.22f;
    private const float DripSeconds = 3.5f;
    private const int TextureSize = 256;
    private static readonly Color ExteriorColor = new Color(0.24f, 0.52f, 0.1f);

    private Camera _camera;
    private Transform _physicalCamera;
    private RawImage _worldTV;
    private int _seed;

    private GameObject _lensRoot;
    private Transform _lensSplat;
    private Transform[] _lensDrips;
    private float[] _lensDripLengths;
    private Material _lensSplatMaterial;
    private Material _lensDripMaterial;
    private Texture2D _lensSplatTexture;
    private Texture2D _lensDripTexture;

    private GameObject _exteriorRoot;
    private Transform _exteriorBlob;
    private Transform[] _exteriorDrips;
    private Vector3[] _exteriorDripStarts;
    private Vector3 _exteriorBlobScale;
    private float _exteriorDripLength;
    private Material _exteriorMaterial;

    private GameObject _tvWarning;
    private TextMeshProUGUI _tvWarningText;

    private bool _slimed;
    private float _slimedAt = -100f;

    public bool IsSlimed => _slimed;

    public void Initialize(Camera renderCamera, Transform physicalCamera, RawImage worldTV, int seed)
    {
        _camera = renderCamera;
        _physicalCamera = physicalCamera;
        _worldTV = worldTV;
        _seed = seed;
    }

    /// <summary>Điểm trên mặt ống kính của model camera, nơi cục nhờn bay tới.</summary>
    public Vector3 ImpactPoint
    {
        get
        {
            ComputeExteriorPlacement(out Vector3 point, out _, out _);
            return point;
        }
    }

    public void SetSlimed(bool slimed, bool animate)
    {
        if (slimed == _slimed) return;
        _slimed = slimed;
        _slimedAt = animate ? Time.time : -100f;

        if (slimed)
        {
            EnsureLensSlime();
            EnsureExteriorSlime();
            EnsureTVWarning();
        }

        if (_lensRoot != null) _lensRoot.SetActive(slimed);
        if (_exteriorRoot != null) _exteriorRoot.SetActive(slimed);
        if (_tvWarning != null) _tvWarning.SetActive(slimed);
        if (slimed) Animate();
    }

    private void LateUpdate()
    {
        if (_slimed) Animate();
    }

    private void Animate()
    {
        float age = Time.time - _slimedAt;
        float splat = Mathf.Clamp01(age / SplatSeconds);
        // Văng ra hơi quá cỡ rồi co về, giống cục nhờn bẹp lên kính.
        float splatScale = splat < 1f ? Mathf.Lerp(0.25f, 1.08f, EaseOut(splat)) : Mathf.Lerp(1.08f, 1f, Mathf.Clamp01((age - SplatSeconds) / 0.12f));
        float drip = EaseOut(Mathf.Clamp01((age - SplatSeconds) / DripSeconds));

        if (_lensSplat != null)
            _lensSplat.localScale = new Vector3(splatScale, splatScale, 1f);
        if (_lensDrips != null)
            for (int i = 0; i < _lensDrips.Length; i++)
                _lensDrips[i].localScale = new Vector3(1f, Mathf.Max(0.0001f, _lensDripLengths[i] * drip), 1f);

        if (_exteriorBlob != null)
            _exteriorBlob.localScale = _exteriorBlobScale * splatScale;
        if (_exteriorDrips != null)
        {
            Vector3 down = Vector3.down;
            for (int i = 0; i < _exteriorDrips.Length; i++)
            {
                float length = Mathf.Max(0.001f, _exteriorDripLength * (0.6f + 0.4f * i) * drip);
                _exteriorDrips[i].localScale = new Vector3(0.035f, length, 0.035f);
                _exteriorDrips[i].position = _exteriorDripStarts[i] + down * length * 0.5f;
            }
        }

        if (_tvWarningText != null)
            _tvWarningText.alpha = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 3f));
    }

    private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

    // ── Nhờn dán ống kính (thứ camera thật sự nhìn thấy) ───────────────────

    private void EnsureLensSlime()
    {
        if (_lensRoot != null || _camera == null) return;

        float distance = _camera.nearClipPlane + 0.02f;
        float height = 2f * distance * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        RenderTexture target = _camera.targetTexture;
        float aspect = target != null ? (float)target.width / target.height : _camera.aspect;
        // Dư ra để vẫn phủ kín khi camera chuyển sang xem toàn màn hình với tỉ lệ khác.
        float width = height * Mathf.Max(aspect, 16f / 9f) * 1.15f;
        height *= 1.15f;

        _lensRoot = new GameObject("Slime on lens");
        _lensRoot.layer = 2;
        _lensRoot.transform.SetParent(_camera.transform, false);
        // Camera render trong map có scale ~260: quy đổi mét thật về local để lớp nhờn nằm sát ống kính
        // (near clip tính theo mét thật, không bị scale ảnh hưởng).
        Vector3 parentScale = _camera.transform.lossyScale;
        float sx = Mathf.Max(0.0001f, Mathf.Abs(parentScale.x));
        float sy = Mathf.Max(0.0001f, Mathf.Abs(parentScale.y));
        float sz = Mathf.Max(0.0001f, Mathf.Abs(parentScale.z));
        _lensRoot.transform.localPosition = new Vector3(0f, 0f, distance / sz);
        _lensRoot.transform.localRotation = Quaternion.identity;
        _lensRoot.transform.localScale = new Vector3(width / sx, height / sy, 1f / sz);

        System.Random random = new System.Random(_seed);
        _lensSplatTexture = CreateSplatTexture(random);
        _lensDripTexture = CreateDripTexture();
        _lensSplatMaterial = CreateTexturedMaterial(_lensSplatTexture);
        _lensDripMaterial = CreateTexturedMaterial(_lensDripTexture);

        _lensSplat = CreateQuad("Lens splat", _lensRoot.transform, _lensSplatMaterial).transform;

        int dripCount = 4 + random.Next(0, 3);
        _lensDrips = new Transform[dripCount];
        _lensDripLengths = new float[dripCount];
        for (int i = 0; i < dripCount; i++)
        {
            // Pivot ở đầu giọt: scale Y của pivot làm giọt dài dần xuống dưới.
            GameObject pivot = new GameObject("Lens drip");
            pivot.layer = 2;
            pivot.transform.SetParent(_lensRoot.transform, false);
            float x = Mathf.Lerp(-0.4f, 0.4f, (i + (float)random.NextDouble() * 0.7f) / dripCount);
            float top = Mathf.Lerp(-0.15f, 0.15f, (float)random.NextDouble());
            pivot.transform.localPosition = new Vector3(x, top, -0.002f);

            GameObject quad = CreateQuad("Drip", pivot.transform, _lensDripMaterial);
            float dripWidth = Mathf.Lerp(0.035f, 0.07f, (float)random.NextDouble());
            quad.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            quad.transform.localScale = new Vector3(dripWidth, 1f, 1f);

            _lensDrips[i] = pivot.transform;
            _lensDripLengths[i] = Mathf.Lerp(0.3f, 0.6f, (float)random.NextDouble());
        }
    }

    private static GameObject CreateQuad(string name, Transform parent, Material material)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = name;
        quad.layer = 2; // Ignore Raycast: không cản tia ngắm hay tương tác.
        Collider collider = quad.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        quad.transform.SetParent(parent, false);
        Renderer renderer = quad.GetComponent<Renderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sharedMaterial = material;
        return quad;
    }

    private static Material CreateTexturedMaterial(Texture2D texture)
    {
        Material material = InfectedAbilityVisuals.CreateMaterial(Color.white);
        if (material.HasProperty("_UnlitColorMap")) material.SetTexture("_UnlitColorMap", texture);
        if (material.HasProperty("_BaseColorMap")) material.SetTexture("_BaseColorMap", texture);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
        return material;
    }

    /// <summary>Mảng nhờn lớn che ~90% khung hình, viền loang lổ, mỗi camera một hình khác nhau.</summary>
    private static Texture2D CreateSplatTexture(System.Random random)
    {
        const int blobCount = 7;
        Vector2[] centers = new Vector2[blobCount];
        float[] radii = new float[blobCount];
        for (int i = 0; i < blobCount; i++)
        {
            // Blob đầu luôn ở giữa để tâm khung hình bị che hẳn.
            centers[i] = i == 0
                ? new Vector2(0.5f, 0.52f)
                : new Vector2(Mathf.Lerp(0.15f, 0.85f, (float)random.NextDouble()),
                    Mathf.Lerp(0.2f, 0.85f, (float)random.NextDouble()));
            radii[i] = i == 0 ? 0.42f : Mathf.Lerp(0.18f, 0.32f, (float)random.NextDouble());
        }
        float noiseOffset = (float)random.NextDouble() * 100f;

        Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
        texture.name = "Camera lens slime";
        texture.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[TextureSize * TextureSize];
        for (int y = 0; y < TextureSize; y++)
        for (int x = 0; x < TextureSize; x++)
        {
            Vector2 uv = new Vector2((x + 0.5f) / TextureSize, (y + 0.5f) / TextureSize);
            float edgeNoise = Mathf.PerlinNoise(noiseOffset + uv.x * 9f, noiseOffset + uv.y * 9f);
            float field = 0f;
            for (int i = 0; i < blobCount; i++)
            {
                float d = Vector2.Distance(uv, centers[i]) / (radii[i] * Mathf.Lerp(0.85f, 1.2f, edgeNoise));
                field += Mathf.Max(0f, 1f - d * d);
            }
            float coverage = Mathf.SmoothStep(0.15f, 0.55f, field);
            if (coverage <= 0f) continue;

            // Chỗ dày đục hơn, chỗ mỏng còn lờ mờ thấy hình; vài đốm sáng như nhờn ướt.
            float thickness = Mathf.PerlinNoise(noiseOffset + uv.x * 24f, uv.y * 24f);
            float alpha = coverage * Mathf.Lerp(0.82f, 0.97f, thickness);
            float shine = Mathf.SmoothStep(0.72f, 0.85f, Mathf.PerlinNoise(uv.x * 17f + 3f, noiseOffset + uv.y * 17f));
            Color color = Color.Lerp(new Color(0.2f, 0.36f, 0.1f), new Color(0.36f, 0.6f, 0.16f), thickness);
            color = Color.Lerp(color, new Color(0.7f, 0.9f, 0.45f), shine * 0.6f);
            pixels[y * TextureSize + x] = new Color32(
                (byte)(color.r * 255f), (byte)(color.g * 255f), (byte)(color.b * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    /// <summary>Một vệt chảy dọc, đầu dưới phình tròn như giọt sắp rơi.</summary>
    private static Texture2D CreateDripTexture()
    {
        const int width = 32;
        const int height = 128;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = "Camera lens slime drip";
        texture.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float u = (x + 0.5f) / width - 0.5f;
            float v = (y + 0.5f) / height; // 0 = đáy giọt, 1 = đầu dính vào mảng nhờn
            float halfWidth = Mathf.Lerp(0.22f, 0.36f, v);
            float stream = 1f - Mathf.SmoothStep(halfWidth * 0.7f, halfWidth, Mathf.Abs(u));
            float bulb = 1f - Mathf.SmoothStep(0.35f, 0.5f, new Vector2(u, (v - 0.09f) * 3f).magnitude);
            float alpha = Mathf.Max(stream * Mathf.SmoothStep(0.05f, 0.15f, v), bulb) * 0.92f;
            pixels[y * width + x] = new Color32(72, 128, 40, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    // ── Cục nhờn bám ngoài model camera (người chơi nhìn thấy) ─────────────

    private void ComputeExteriorPlacement(out Vector3 point, out Vector3 direction, out float size)
    {
        direction = _camera != null ? _camera.transform.forward : _physicalCamera != null ? _physicalCamera.forward : Vector3.forward;
        if (_physicalCamera == null)
        {
            point = _camera != null ? _camera.transform.position : transform.position;
            size = 0.2f;
            return;
        }

        bool hasBounds = false;
        Bounds bounds = default;
        foreach (Renderer renderer in _physicalCamera.GetComponentsInChildren<Renderer>())
        {
            if (_exteriorRoot != null && renderer.transform.IsChildOf(_exteriorRoot.transform)) continue;
            if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
            else bounds.Encapsulate(renderer.bounds);
        }

        if (!hasBounds)
        {
            point = _physicalCamera.position + direction * 0.2f;
            size = 0.2f;
            return;
        }

        // Mặt trước của model theo hướng ống kính camera render.
        Vector3 e = bounds.extents;
        float extentAlong = Mathf.Abs(direction.x) * e.x + Mathf.Abs(direction.y) * e.y + Mathf.Abs(direction.z) * e.z;
        point = bounds.center + direction * extentAlong;
        size = Mathf.Clamp(Mathf.Max(e.x, e.y, e.z) * 0.9f, 0.14f, 0.4f);
    }

    private void EnsureExteriorSlime()
    {
        if (_exteriorRoot != null) return;
        ComputeExteriorPlacement(out Vector3 point, out Vector3 direction, out float size);

        _exteriorRoot = new GameObject("Slime on camera lens");
        _exteriorMaterial = InfectedAbilityVisuals.CreateMaterial(ExteriorColor);

        _exteriorBlob = CreateSphere("Slime blob", _exteriorMaterial).transform;
        _exteriorBlob.SetPositionAndRotation(point, Quaternion.LookRotation(direction));
        _exteriorBlobScale = new Vector3(size, size * 0.75f, size * 0.35f);

        Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
        if (right.sqrMagnitude < 0.001f) right = Vector3.right;
        _exteriorDrips = new Transform[2];
        _exteriorDripStarts = new Vector3[2];
        _exteriorDripLength = size * 0.8f;
        for (int i = 0; i < _exteriorDrips.Length; i++)
        {
            _exteriorDrips[i] = CreateSphere("Slime drip", _exteriorMaterial).transform;
            _exteriorDripStarts[i] = point + right * size * (i == 0 ? -0.2f : 0.25f) + Vector3.down * size * 0.25f;
        }
    }

    private GameObject CreateSphere(string name, Material material)
    {
        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name = name;
        sphere.layer = 2; // Ignore Raycast: không cản tương tác lau.
        Collider collider = sphere.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        sphere.transform.SetParent(_exteriorRoot.transform, true);
        Renderer renderer = sphere.GetComponent<Renderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.sharedMaterial = material;
        return sphere;
    }

    // ── Cảnh báo trên TV sảnh ─────────────────────────────────────────────

    private void EnsureTVWarning()
    {
        if (_tvWarning != null || _worldTV == null) return;
        _tvWarning = CreateWarningLabel(_worldTV.rectTransform, out _tvWarningText);
    }

    /// <summary>Dải đen mờ ở đáy màn hình với chữ cảnh báo, dùng chung cho TV sảnh và lưới DCA.</summary>
    public static GameObject CreateWarningLabel(RectTransform parent, out TextMeshProUGUI text)
    {
        GameObject strip = new GameObject("CameraSlimeWarning", typeof(RectTransform), typeof(Image));
        RectTransform rect = strip.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0f, 0.04f);
        rect.anchorMax = new Vector2(1f, 0.2f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        Image background = strip.GetComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.55f);
        background.raycastTarget = false;

        GameObject label = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform labelRect = label.GetComponent<RectTransform>();
        labelRect.SetParent(rect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        text = label.GetComponent<TextMeshProUGUI>();
        text.text = "SIGNAL OBSTRUCTED";
        text.alignment = TextAlignmentOptions.Center;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color(0.62f, 1f, 0.3f);
        text.enableAutoSizing = true;
        text.fontSizeMin = 1f;
        text.fontSizeMax = 200f;
        text.raycastTarget = false;
        strip.SetActive(false);
        return strip;
    }

    private void OnDestroy()
    {
        if (_lensRoot != null) Destroy(_lensRoot);
        if (_exteriorRoot != null) Destroy(_exteriorRoot);
        if (_tvWarning != null) Destroy(_tvWarning);
        if (_lensSplatMaterial != null) Destroy(_lensSplatMaterial);
        if (_lensDripMaterial != null) Destroy(_lensDripMaterial);
        if (_lensSplatTexture != null) Destroy(_lensSplatTexture);
        if (_lensDripTexture != null) Destroy(_lensDripTexture);
        if (_exteriorMaterial != null) Destroy(_exteriorMaterial);
    }
}
