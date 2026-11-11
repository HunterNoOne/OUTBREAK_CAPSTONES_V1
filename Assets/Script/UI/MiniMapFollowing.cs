using UnityEngine;

namespace OUTBREAK.UI
{
    /// <summary>
    /// Minimap camera controller following Brackeys Minimap tutorial.
    /// Camera Orthographic chiếu từ trên xuống RenderTexture.
    /// Tự động bám theo Local Player và xoay Marker chỉ hướng trên Canvas.
    /// </summary>
    public class MiniMapFollowing : MonoBehaviour
    {
        [Header("Target & Marker")]
        [Tooltip("Transform của người chơi (để trống sẽ tự động tìm Local Player)")]
        public Transform player;

        [Tooltip("RectTransform của mũi tên/tam giác marker trên Canvas UI")]
        public RectTransform playerMarker;

        [Header("Camera Settings")]
        [Tooltip("Độ cao của Minimap Camera so với nhân vật")]
        public float height = 30f;

        [Tooltip("Nếu tích chọn: Bản đồ xoay theo góc nhìn nhân vật. Nếu bỏ tích: Bản đồ cố định hướng Bắc, Marker xoay.")]
        public bool rotateWithPlayer = false;

        private void Awake()
        {
            // Tự động vô hiệu hóa Camera Minimap cũ nếu có MinimapController mới (kiểu Among Us)
            if (FindFirstObjectByType<Outbreak.Minimap.MinimapController>() != null || Outbreak.Minimap.MinimapController.Instance != null)
            {
                gameObject.SetActive(false);
                enabled = false;
                return;
            }
        }

        private float _searchPlayerTimer = 0f;
        private const float SearchPlayerInterval = 0.5f;

        private void LateUpdate()
        {
            // Tự động tìm Local Player nếu chưa gán (giới hạn tần suất 0.5s/lần để tránh lag CPU)
            if (player == null)
            {
                _searchPlayerTimer -= Time.deltaTime;
                if (_searchPlayerTimer <= 0f)
                {
                    _searchPlayerTimer = SearchPlayerInterval;
                    FindLocalPlayer();
                }
                if (player == null) return;
            }

            // Cập nhật vị trí Camera đi theo Player
            Vector3 targetPos = player.position;
            targetPos.y += height;
            transform.position = targetPos;

            // Xử lý góc quay
            if (rotateWithPlayer)
            {
                // Camera xoay theo hướng nhìn người chơi
                transform.rotation = Quaternion.Euler(90f, player.eulerAngles.y, 0f);

                // Marker trên UI luôn hướng thẳng lên trên
                if (playerMarker != null)
                {
                    playerMarker.localEulerAngles = Vector3.zero;
                }
            }
            else
            {
                // Camera cố định hướng Bắc (nhìn thẳng xuống trục Y)
                transform.rotation = Quaternion.Euler(90f, 0f, 0f);

                // Marker trên Canvas xoay theo hướng người chơi
                if (playerMarker != null)
                {
                    playerMarker.localEulerAngles = new Vector3(0f, 0f, -player.eulerAngles.y);
                }
            }
        }

        private void FindLocalPlayer()
        {
            var controllers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var pc in controllers)
            {
                // Kiểm tra Object hợp lệ trước khi lấy HasInputAuthority để tránh lỗi NullReference trên client
                if (pc != null && pc.Object != null && pc.Object.IsValid && pc.HasInputAuthority)
                {
                    player = pc.transform;
                    break;
                }
            }

            // Fallback: Tìm InfectedController cho Role Infected
            if (player == null)
            {
                var infectedControllers = FindObjectsByType<Outbreak.Infected.InfectedController>(FindObjectsSortMode.None);
                foreach (var ic in infectedControllers)
                {
                    if (ic.HasInputAuthority)
                    {
                        player = ic.transform;
                        Debug.Log($"[MiniMapFollowing] Đã tìm thấy Infected player: {ic.name}", this);
                        break;
                    }
                }
            }

            // Fallback trường hợp test offline (không có network thì mới lấy player đầu tiên)
            if (player == null && controllers.Length > 0)
            {
                var runner = FindAnyObjectByType<Fusion.NetworkRunner>();
                if (runner == null && Fusion.NetworkRunner.Instances.Count > 0)
                {
                    runner = Fusion.NetworkRunner.Instances[0];
                }

                if (runner == null || !runner.IsRunning)
                {
                    player = controllers[0].transform;
                }
            }
        }
    }
}