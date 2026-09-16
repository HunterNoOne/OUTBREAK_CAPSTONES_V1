using UnityEngine;

namespace Outbreak.Visual
{
    /// <summary>
    /// Tạo hiệu ứng Trail Renderer (vệt trắng mờ ảo theo quỹ đạo bay) cho vật phẩm bị ném/thả.
    /// Tự động cấu hình dải lụa mờ dần (Alpha 0.65 -> 0) và tự ngắt emitting khi vật phẩm chạm đất.
    /// </summary>
    public class ItemThrowTrail : MonoBehaviour
    {
        private TrailRenderer _trail;
        private Rigidbody _rb;
        private float _aliveTimer = 0f;
        private bool _hasStoppedEmitting = false;

        private static Material _sharedTrailMaterial;

        public static void Attach(GameObject target)
        {
            if (target == null) return;
            if (target.GetComponent<ItemThrowTrail>() == null)
            {
                target.AddComponent<ItemThrowTrail>();
            }
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            SetupTrailRenderer();
        }

        private void SetupTrailRenderer()
        {
            _trail = GetComponent<TrailRenderer>();
            if (_trail == null)
            {
                _trail = gameObject.AddComponent<TrailRenderer>();
            }

            // 1. Cấu hình thời gian tồn tại của vệt (0.45s mượt mà, không giật nấc)
            _trail.time = 0.45f;
            _trail.minVertexDistance = 0.02f;
            _trail.autodestruct = false;
            _trail.emitting = true;

            // 2. Độ dày vuốt nhọn về phía đuôi (0.07m ở đầu -> 0m ở đuôi)
            _trail.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.07f),
                new Keyframe(0.35f, 0.05f),
                new Keyframe(1f, 0f)
            );

            // 3. Màu sắc & Độ trong suốt: Trắng mờ phai dần về trong suốt
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(0.65f, 0f),
                    new GradientAlphaKey(0.35f, 0.4f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            _trail.colorGradient = gradient;

            // 4. Gán Material Unlit/Transparent tương thích 100% với HDRP
            _trail.material = GetOrCreateTrailMaterial();
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trail.receiveShadows = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Warmup()
        {
            GetOrCreateTrailMaterial();
        }

        private static Material GetOrCreateTrailMaterial()
        {
            if (_sharedTrailMaterial != null) return _sharedTrailMaterial;

            Shader shader = Shader.Find("HDRP/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Color");

            _sharedTrailMaterial = new Material(shader);
            _sharedTrailMaterial.name = "Mat_Item_ThrowTrail_Runtime";

            // Cấu hình Transparent / Alpha Blend cho HDRP Shader
            if (_sharedTrailMaterial.HasProperty("_SurfaceType"))
                _sharedTrailMaterial.SetFloat("_SurfaceType", 1f); // 1 = Transparent
            if (_sharedTrailMaterial.HasProperty("_BlendMode"))
                _sharedTrailMaterial.SetFloat("_BlendMode", 0f);   // 0 = Alpha

            if (_sharedTrailMaterial.HasProperty("_UnlitColor"))
                _sharedTrailMaterial.SetColor("_UnlitColor", Color.white);
            if (_sharedTrailMaterial.HasProperty("_BaseColor"))
                _sharedTrailMaterial.SetColor("_BaseColor", Color.white);
            if (_sharedTrailMaterial.HasProperty("_Color"))
                _sharedTrailMaterial.SetColor("_Color", Color.white);

            return _sharedTrailMaterial;
        }

        private void Update()
        {
            _aliveTimer += Time.deltaTime;

            if (_rb == null) return;

            // Khi vật phẩm đã bay được tối thiểu 0.15s và vận tốc giảm xuống dưới 0.35m/s (đã đáp đất / dừng)
            if (_aliveTimer > 0.15f && !_hasStoppedEmitting)
            {
                if (_rb.linearVelocity.sqrMagnitude < 0.15f)
                {
                    _hasStoppedEmitting = true;
                    if (_trail != null)
                    {
                        _trail.emitting = false;
                    }
                }
            }

            // Sau khi ngừng phát vệt và toàn bộ vệt đã tan biến hết (sau time ~ 0.5s)
            if (_hasStoppedEmitting && _aliveTimer > 0.8f)
            {
                Destroy(this);
            }
        }
    }
}
