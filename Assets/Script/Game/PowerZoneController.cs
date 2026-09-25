using System.Collections.Generic;
using UnityEngine;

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
        [Tooltip("Tag để tự động tìm Light nếu danh sách trên trống.")]
        [SerializeField] private string autoFindTag = "ZoneLight";
        [Tooltip("Cường độ đèn khi điện sáng. 0 = giữ nguyên giá trị gốc.")]
        [SerializeField] private float poweredIntensity = 0f;
        [Tooltip("Fade mượt khi bật/tắt đèn (giây). 0 = tắt ngay lập tức.")]
        [SerializeField] private float fadeDuration = 1.5f;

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

            // Tắt đèn khi bắt đầu (chưa có điện)
            ApplyPower(false, instant: true);
        }

        private void Update()
        {
            if (!_isFading) return;

            _fadeProgress += Time.deltaTime / Mathf.Max(fadeDuration, 0.01f);
            float t = Mathf.Clamp01(_fadeProgress);

            for (int i = 0; i < zoneLights.Count; i++)
            {
                if (zoneLights[i] == null) continue;
                float targetIntensity = _fadeTarget ? GetTargetIntensity(i) : 0f;
                float sourceIntensity = _fadeTarget ? 0f : GetTargetIntensity(i);
                zoneLights[i].intensity = Mathf.Lerp(sourceIntensity, targetIntensity, t);
            }

            if (t >= 1f)
            {
                _isFading = false;
                _isPowered = _fadeTarget;
                
                if (!_fadeTarget) // Nếu tắt điện thì khi mờ dần xong sẽ tắt hẳn component
                {
                    for (int i = 0; i < zoneLights.Count; i++)
                    {
                        if (zoneLights[i] != null) zoneLights[i].enabled = false;
                    }
                }
            }
        }

        /// <summary>
        /// Gọi từ FuelGeneratorInteractable khi trạng thái điện thay đổi.
        /// </summary>
        public void SetPower(bool on)
        {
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
                zoneLights[i].intensity = on ? GetTargetIntensity(i) : 0f;
                zoneLights[i].enabled = on; // Tắt hẳn để tiết kiệm GPU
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
