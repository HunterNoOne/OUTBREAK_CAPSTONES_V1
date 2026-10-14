using UnityEngine;

namespace Outbreak.Game
{
    /// <summary>
    /// Vùng Sơ Tán cuối trận. Chỉ là dữ liệu hình học — MatchFlowManager (host) hỏi Contains()
    /// mỗi tick để tính tiến độ sơ tán. Vùng luôn tồn tại nhưng chỉ hiện marker khi vào giai đoạn Extraction.
    ///
    /// SETUP: đặt cạnh Cổng Thoát, thêm BoxCollider (isTrigger) bao vùng đứng, kéo vào MatchFlowManager.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ExtractionZone : MonoBehaviour
    {
        [Tooltip("Marker/VFX/đèn hiệu chỉ bật khi giai đoạn Sơ Tán bắt đầu (cột sáng, mũi tên...)")]
        [SerializeField] private GameObject activeVisual;

        private Collider _zone;

        private void Awake()
        {
            _zone = GetComponent<Collider>();
            _zone.isTrigger = true;
            if (activeVisual != null) activeVisual.SetActive(false);
        }

        private void Start()
        {
            if (MatchFlowManager.Instance != null)
                MatchFlowManager.Instance.OnFlowChanged += RefreshVisual;
        }

        private void OnDestroy()
        {
            if (MatchFlowManager.Instance != null)
                MatchFlowManager.Instance.OnFlowChanged -= RefreshVisual;
        }

        private void RefreshVisual()
        {
            if (activeVisual == null || MatchFlowManager.Instance == null) return;
            activeVisual.SetActive(MatchFlowManager.Instance.State == MatchState.Extraction);
        }

        public bool Contains(Vector3 worldPosition)
        {
            if (_zone == null) _zone = GetComponent<Collider>();
            return _zone.bounds.Contains(worldPosition);
        }

        private void OnDrawGizmos()
        {
            Collider c = _zone != null ? _zone : GetComponent<Collider>();
            if (c == null) return;
            Gizmos.color = new Color(0.16f, 0.62f, 0.56f, 0.35f);
            Gizmos.DrawCube(c.bounds.center, c.bounds.size);
        }
    }
}
