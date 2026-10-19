using System;
using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Game.Workflow
{
    /// <summary>
    /// Cảm biến giám sát mối đe dọa (Threat Sensor / Danger Scanner).
    /// Tự động quét tìm quái vật Infected áp sát hoặc Survivor bị tấn công để văng khẩn cấp khỏi Minigame.
    /// Có thể dùng độc lập trong Update() hoặc gắn làm Component trên Canvas Minigame.
    /// </summary>
    public class ThreatSensor : MonoBehaviour
    {
        [Header("Settings")]
        [Tooltip("Bán kính phát hiện Infected áp sát để tự động văng ra ngoài (mét)")]
        [SerializeField] private float dangerRadius = 7.0f;

        [Tooltip("Khoảng thời gian ân hạn sau khi vừa mở (giây), không quét để tránh văng tức thì")]
        [SerializeField] private float initialGracePeriod = 0.8f;

        [Tooltip("Chu kỳ quét định kỳ để tối ưu hiệu năng CPU (giây)")]
        [SerializeField] private float scanInterval = 0.15f;

        [Tooltip("Tự động hiển thị Toast cảnh báo nguy hiểm màu đỏ khi bị quái áp sát")]
        [SerializeField] private bool showToastNotification = true;

        public event Action<string> OnThreatDetected;

        private PlayerController _trackedPlayer;
        private float _graceTimer;
        private float _scanTimer;
        private bool _isMonitoring;

        public float DangerRadius { get => dangerRadius; set => dangerRadius = value; }
        public bool IsMonitoring => _isMonitoring;

        public void StartMonitoring(PlayerController player)
        {
            _trackedPlayer = player;
            _graceTimer = initialGracePeriod;
            _scanTimer = 0f;
            _isMonitoring = true;
        }

        public void StopMonitoring()
        {
            _isMonitoring = false;
            _trackedPlayer = null;
        }

        private void Update()
        {
            if (!_isMonitoring || _trackedPlayer == null) return;

            // Đang trong thời gian ân hạn
            if (_graceTimer > 0f)
            {
                _graceTimer -= Time.deltaTime;
                return;
            }

            // Quét định kỳ
            _scanTimer += Time.deltaTime;
            if (_scanTimer < scanInterval) return;
            _scanTimer = 0f;

            CheckThreats();
        }

        private void CheckThreats()
        {
            if (_trackedPlayer == null) return;

            // 1. Kiểm tra trạng thái bản thân: Nếu bị hạ gục (Incapacitated)
            var state = _trackedPlayer.GetComponent<PlayerState>();
            if (state != null && state.IsIncapacitated)
            {
                TriggerThreat("Người chơi đã bị tấn công hạ gục!");
                return;
            }

            // Nếu người đang chơi minigame là Infected (test scene), bỏ qua quét quái
            if (state != null && state.IsInfected)
            {
                return;
            }

            // 2. Quét tìm bất kỳ Infected nào áp sát trong bán kính dangerRadius
            Vector3 playerPos = _trackedPlayer.transform.position;

#if UNITY_2023_1_OR_NEWER
            var allStates = UnityEngine.Object.FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
#else
            var allStates = UnityEngine.Object.FindObjectsOfType<PlayerState>();
#endif
            foreach (var ps in allStates)
            {
                if (ps == null || !ps.IsInfected || ps.IsIncapacitated) continue;
                if (ps.gameObject == _trackedPlayer.gameObject) continue;

                float dist = Vector3.Distance(ps.transform.position, playerPos);
                if (dist <= dangerRadius)
                {
                    TriggerThreat($"⚠️ CẢNH BÁO: Phát hiện Infected đang áp sát ({dist:F1}m)!");
                    return;
                }
            }
        }

        private void TriggerThreat(string reason)
        {
            _isMonitoring = false;

            if (showToastNotification)
            {
                ItemToastNotificationUI.ShowNotification(reason, Color.red);
            }

            OnThreatDetected?.Invoke(reason);
        }
    }
}
