using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Outbreak.Interaction;

namespace Outbreak.Game
{
    /// <summary>
    /// Quản lý toàn bộ đèn trong map, bật/tắt theo trạng thái máy phát điện (FuelGeneratorInteractable).
    /// - Khi generator chạy → đèn sáng bình thường.
    /// - Khi hết nhiên liệu → đèn tắt, tối hoàn toàn.
    ///
    /// SETUP: Kéo thả các Light GameObject vào danh sách "Zone Lights" trong Inspector.
    /// Hoặc dùng tag "ZoneLight" để tự động tìm.
    /// </summary>
    public class PowerZoneController : MonoBehaviour
    {
        public static PowerZoneController Instance { get; private set; }

        [Header("Zone Lights")]
        [Tooltip("Kéo thả tất cả Light objects trong map vào đây. Hoặc để trống và dùng tag 'ZoneLight'.")]
        [SerializeField] private List<Light> zoneLights = new List<Light>();

        [Header("Settings")]
        [Tooltip("Nếu bật, sẽ BỎ HOÀN TOÀN cơ chế tắt đèn/cúp điện. Đèn trong map luôn sáng bình thường.")]
        [SerializeField] private bool disablePowerOutage = true;
        [Tooltip("Tag để tự động tìm Light nếu danh sách trên trống.")]
        [SerializeField] private string autoFindTag = "ZoneLight";
        [Tooltip("Cường độ đèn khi điện sáng. 0 = giữ nguyên giá trị gốc.")]
        [SerializeField] private float poweredIntensity = 0f;
        [Tooltip("Fade mượt khi bật/tắt đèn (giây). 0 = tắt ngay lập tức.")]
        [SerializeField] private float fadeDuration = 1.5f;

        [Header("Flicker Settings (Khi hết điện)")]
        [Tooltip("Nếu bật, đèn sẽ chớp tắt (flicker) thay vì tắt hoàn toàn khi hết điện.")]
        [SerializeField] private bool flickerWhenUnpowered = true;
        [Tooltip("Cường độ nhỏ nhất khi chớp")]
        [SerializeField] private float flickerMinIntensity = 0.1f;
        [Tooltip("Cường độ lớn nhất khi chớp")]
        [SerializeField] private float flickerMaxIntensity = 0.5f;
        [Tooltip("Tốc độ chớp")]
        [SerializeField] private float flickerSpeed = 10f;

        private float[] _originalIntensities;
        private bool _isPowered = false;
        private float _fadeProgress = 0f;
        private bool _isFading = false;
        private bool _fadeTarget = false;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            // Tự động tìm lights bằng tag nếu danh sách trống
            if (zoneLights.Count == 0 && !string.IsNullOrEmpty(autoFindTag))
            {
                try
                {
                    var tagged = GameObject.FindGameObjectsWithTag(autoFindTag);
                    foreach (var go in tagged)
                    {
                        var l = go.GetComponent<Light>();
                        if (l != null) zoneLights.Add(l);
                    }
                    Debug.Log($"[PowerZone] Tự động tìm thấy {zoneLights.Count} đèn với tag '{autoFindTag}'.");
                }
                catch (UnityException e)
                {
                    Debug.LogError($"[PowerZone] Lỗi: {e.Message}. Bỏ qua việc tìm tự động. Hãy tạo tag '{autoFindTag}' trong Tags and Layers.");
                }
            }

            // Lưu cường độ gốc
            _originalIntensities = new float[zoneLights.Count];
            for (int i = 0; i < zoneLights.Count; i++)
            {
                if (zoneLights[i] != null)
                    _originalIntensities[i] = zoneLights[i].intensity;
            }

            // Nếu bật disablePowerOutage, giữ đèn luôn sáng bình thường
            if (disablePowerOutage)
            {
                ApplyPower(true, instant: true);
                Debug.Log("[PowerZone] Đã bật disablePowerOutage: Đèn luôn sáng bình thường, bỏ cơ chế cúp điện.");
                return;
            }

            // Tắt đèn khi bắt đầu (chưa có điện)
            ApplyPower(false, instant: true);
        }

        private void Update()
        {
            if (disablePowerOutage) return;
            if (_isFading)
            {
                _fadeProgress += Time.deltaTime / Mathf.Max(fadeDuration, 0.01f);
                float t = Mathf.Clamp01(_fadeProgress);

                for (int i = 0; i < zoneLights.Count; i++)
                {
                    if (zoneLights[i] == null) continue;
                    float unpoweredTarget = flickerWhenUnpowered ? flickerMaxIntensity : 0f;
                    float targetIntensity = _fadeTarget ? GetTargetIntensity(i) : unpoweredTarget;
                    float sourceIntensity = _fadeTarget ? unpoweredTarget : GetTargetIntensity(i);
                    zoneLights[i].intensity = Mathf.Lerp(sourceIntensity, targetIntensity, t);
                }

                if (t >= 1f)
                {
                    _isFading = false;
                    _isPowered = _fadeTarget;
                    
                    if (!_fadeTarget && !flickerWhenUnpowered) // Nếu tắt điện và không chớp thì tắt hẳn component
                    {
                        for (int i = 0; i < zoneLights.Count; i++)
                        {
                            if (zoneLights[i] != null) zoneLights[i].enabled = false;
                        }
                    }
                }
            }
            else if (!_isPowered && flickerWhenUnpowered)
            {
                // Xử lý hiệu ứng chớp chớp khi không có điện
                float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, 0f);
                // Tạo hiệu ứng giật: đôi lúc tối hẳn, đôi lúc sáng mờ
                float currentIntensity = noise < 0.4f ? 0f : Mathf.Lerp(flickerMinIntensity, flickerMaxIntensity, noise);
                
                for (int i = 0; i < zoneLights.Count; i++)
                {
                    if (zoneLights[i] != null)
                    {
                        if (!zoneLights[i].enabled) zoneLights[i].enabled = true;
                        zoneLights[i].intensity = currentIntensity;
                    }
                }
            }
        }

        private int _pulseVersion;

        /// <summary>
        /// Nháy tối vài giây khi Infected giật dây. Hết nháy thì trả đèn theo máy phát còn chạy hay không.
        /// </summary>
        public void PulseOutage(float seconds)
        {
            if (!isActiveAndEnabled) return;
            int version = ++_pulseVersion;
            StartCoroutine(PulseOutageRoutine(Mathf.Max(0.5f, seconds), version));
        }

        private IEnumerator PulseOutageRoutine(float seconds, int version)
        {
            SetPower(false);
            yield return new WaitForSeconds(seconds);
            if (version != _pulseVersion) yield break;

            bool restore = false;
            FuelGeneratorInteractable[] generators = FindObjectsByType<FuelGeneratorInteractable>(FindObjectsSortMode.None);
            for (int i = 0; i < generators.Length; i++)
            {
                FuelGeneratorInteractable generator = generators[i];
                if (generator != null && generator.Object != null && generator.Object.IsValid && generator.IsRunning)
                {
                    restore = true;
                    break;
                }
            }

            SetPower(restore);
        }

        /// <summary>
        /// Gọi từ FuelGeneratorInteractable khi trạng thái điện thay đổi.
        /// </summary>
        public void SetPower(bool on)
        {
            if (disablePowerOutage) return;
            if (on == _isPowered && !_isFading) return;

            if (fadeDuration > 0f)
            {
                _fadeTarget = on;
                _fadeProgress = 0f;
                _isFading = true;

                if (on) // Nếu bật điện thì phải bật component lên trước khi fade
                {
                    for (int i = 0; i < zoneLights.Count; i++)
                    {
                        if (zoneLights[i] != null) zoneLights[i].enabled = true;
                    }
                }

                Debug.Log($"[PowerZone] Đang fade {(on ? "sáng" : "tối")} ({zoneLights.Count} đèn)...");
            }
            else
            {
                ApplyPower(on, instant: true);
            }
        }

        private void ApplyPower(bool on, bool instant = false)
        {
            _isPowered = on;
            _isFading = false;

            for (int i = 0; i < zoneLights.Count; i++)
            {
                if (zoneLights[i] == null) continue;
                
                if (on)
                {
                    zoneLights[i].enabled = true;
                    zoneLights[i].intensity = GetTargetIntensity(i);
                }
                else
                {
                    if (flickerWhenUnpowered)
                    {
                        zoneLights[i].enabled = true;
                        // Cường độ chớp chớp sẽ được tính tiếp trong Update()
                    }
                    else
                    {
                        zoneLights[i].intensity = 0f;
                        zoneLights[i].enabled = false;
                    }
                }
            }

            Debug.Log($"[PowerZone] Điện {(on ? "BẬT ✅" : "TẮT ❌")} — {zoneLights.Count} đèn.");
        }

        private float GetTargetIntensity(int index)
        {
            if (poweredIntensity > 0f) return poweredIntensity;
            if (_originalIntensities != null && index < _originalIntensities.Length)
                return _originalIntensities[index];
            return 1f;
        }

        /// <summary>Trạng thái điện hiện tại (để các script khác hỏi).</summary>
        public bool IsPowered => _isPowered;

#if UNITY_EDITOR
        [ContextMenu("Auto Find ZoneLights by Tag")]
        private void EditorAutoFind()
        {
            zoneLights.Clear();
            try
            {
                var tagged = GameObject.FindGameObjectsWithTag(autoFindTag);
                foreach (var go in tagged)
                {
                    var l = go.GetComponent<Light>();
                    if (l != null) zoneLights.Add(l);
                }
                UnityEditor.EditorUtility.SetDirty(this);
                Debug.Log($"[PowerZone] Tìm thấy {zoneLights.Count} đèn với tag '{autoFindTag}'.");
            }
            catch (UnityException e)
            {
                Debug.LogError($"[PowerZone] Lỗi: {e.Message}. Bạn đã tạo tag '{autoFindTag}' trong Unity chưa? (Vào Edit -> Project Settings -> Tags and Layers để tạo tag này trước khi tìm kiếm).");
            }
        }
#endif
    }
}
