using System.Collections.Generic;
using Fusion;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Outbreak.Minimap
{
    /// <summary>
    /// Vùng nhận diện phòng bằng 3D Trigger Collider.
    /// Hỗ trợ phòng hình dạng phức tạp có nhiều Collider con.
    /// Tự động thông báo cho MinimapController khi Local Player bước vào hoặc rời phòng.
    /// </summary>
    [DisallowMultipleComponent]
    public class RoomZone : MonoBehaviour
    {
        [Header("Thông Tin Phòng")]
        [Tooltip("Mã định danh phòng duy nhất (ví dụ: HUB, GEN_MAIN, WORKSHOP, ...)")]
        [SerializeField] private string roomId = "Room_01";

        [Tooltip("Tên hiển thị của phòng")]
        [SerializeField] private string roomName = "Phòng Mới";

        [Header("Liên Kết UI")]
        [Tooltip("Slot tương ứng trên Minimap UI")]
        [SerializeField] private MinimapRoomSlot targetSlot;

        [Header("Hiển Thị Gizmo (Scene View)")]
        [SerializeField] private Color gizmoColor = new Color(0f, 0.85f, 1f, 0.25f);
        [SerializeField] private Color gizmoWireColor = new Color(0f, 1f, 0.8f, 0.85f);
        [SerializeField] private bool showGizmoLabel = true;

        public string RoomId => roomId;
        public string RoomName => roomName;
        public MinimapRoomSlot TargetSlot { get => targetSlot; set => targetSlot = value; }

        private readonly HashSet<Collider> _localPlayerColliders = new HashSet<Collider>();

        private void Awake()
        {
            var allCols = GetComponentsInChildren<Collider>(true);
            foreach (var col in allCols)
            {
                if (col != null && !col.isTrigger)
                {
                    col.isTrigger = true;
                }
            }
        }

        private void OnEnable()
        {
            if (MinimapController.Instance != null)
            {
                MinimapController.Instance.RegisterRoomZone(this);
            }
        }

        private void OnDisable()
        {
            if (_localPlayerColliders.Count > 0)
            {
                _localPlayerColliders.Clear();
                if (MinimapController.Instance != null)
                {
                    MinimapController.Instance.OnPlayerExitedRoom(this);
                }
            }
            if (MinimapController.Instance != null)
            {
                MinimapController.Instance.UnregisterRoomZone(this);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsLocalPlayer(other)) return;

            bool wasEmpty = _localPlayerColliders.Count == 0;
            _localPlayerColliders.Add(other);

            if (wasEmpty)
            {
                MinimapController.Instance?.OnPlayerEnteredRoom(this);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (!IsLocalPlayer(other)) return;

            if (_localPlayerColliders.Add(other) && _localPlayerColliders.Count == 1)
            {
                MinimapController.Instance?.OnPlayerEnteredRoom(this);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!IsLocalPlayer(other)) return;

            _localPlayerColliders.Remove(other);

            if (_localPlayerColliders.Count == 0)
            {
                MinimapController.Instance?.OnPlayerExitedRoom(this);
            }
        }

        /// <summary>
        /// Kiểm tra xem điểm tọa độ thế giới (Vector3) có nằm trong bất kỳ collider nào của phòng này hay không.
        /// Giúp nhận diện tức thì phòng khi vừa bấm mở bản đồ.
        /// </summary>
        public bool ContainsPoint(Vector3 worldPoint)
        {
            var colliders = GetComponentsInChildren<Collider>();
            foreach (var col in colliders)
            {
                if (col != null && col.enabled)
                {
                    Bounds b = col.bounds;
                    // Cho phép dung sai trục Y rộng (+-6m) vì là bản đồ 2D theo phòng
                    bool xIn = worldPoint.x >= b.min.x && worldPoint.x <= b.max.x;
                    bool zIn = worldPoint.z >= b.min.z && worldPoint.z <= b.max.z;
                    bool yIn = worldPoint.y >= (b.min.y - 6f) && worldPoint.y <= (b.max.y + 6f);
                    if (xIn && zIn && yIn)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Xác định xem Collider có thuộc về Local Player đang điều khiển hay không.
        /// Tuyệt đối không kích hoạt cho remote proxy của người chơi khác.
        /// </summary>
        public static bool IsLocalPlayer(Collider col)
        {
            if (col == null) return false;

            // 1. Kiểm tra NetworkObject nếu game đang chạy Photon Fusion
            var netObj = col.GetComponentInParent<NetworkObject>();
            if (netObj != null && netObj.IsValid)
            {
                // Có InputAuthority -> đây là máy điều khiển nhân vật này
                if (netObj.HasInputAuthority) return true;

                // Nếu là Host và đối tượng không gán InputAuthority riêng
                if (netObj.HasStateAuthority && netObj.Runner != null && netObj.InputAuthority == PlayerRef.None)
                {
                    return true;
                }

                // Nếu là remote proxy của máy khác -> BỎ QUA NGAY LẬP TỨC
                return false;
            }

            // 2. Kiểm tra PlayerController (Fusion Network)
            var pc = col.GetComponentInParent<PlayerController>();
            if (pc != null)
            {
                if (pc.Object != null && pc.Object.IsValid)
                {
                    return pc.HasInputAuthority;
                }
                return NetworkRunner.GetRunnerForGameObject(col.gameObject) == null;
            }

            // 3. Kiểm tra InfectedController
            var ic = col.GetComponentInParent<Outbreak.Infected.InfectedController>();
            if (ic != null)
            {
                if (ic.Object != null && ic.Object.IsValid)
                {
                    return ic.HasInputAuthority;
                }
                return NetworkRunner.GetRunnerForGameObject(col.gameObject) == null;
            }

            // 4. Fallback chỉ dùng khi chạy offline hoàn toàn không có mạng
            if (col.CompareTag("Player") || (col.transform.root != null && col.transform.root.CompareTag("Player")))
            {
                return NetworkRunner.GetRunnerForGameObject(col.gameObject) == null;
            }

            var cc = col.GetComponentInParent<CharacterController>();
            return cc != null && NetworkRunner.GetRunnerForGameObject(col.gameObject) == null;
        }

        public void Configure(string id, string name, MinimapRoomSlot slot)
        {
            roomId = id;
            roomName = name;
            targetSlot = slot;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            var colliders = GetComponentsInChildren<Collider>();
            if (colliders == null || colliders.Length == 0) return;

            foreach (var col in colliders)
            {
                if (col == null || !col.enabled) continue;

                if (col is BoxCollider box)
                {
                    Matrix4x4 oldMatrix = Gizmos.matrix;
                    Gizmos.matrix = box.transform.localToWorldMatrix;
                    Gizmos.color = gizmoColor;
                    Gizmos.DrawCube(box.center, box.size);
                    Gizmos.color = gizmoWireColor;
                    Gizmos.DrawWireCube(box.center, box.size);
                    Gizmos.matrix = oldMatrix;
                }
            }

            if (showGizmoLabel && !string.IsNullOrEmpty(roomName))
            {
                GUIStyle style = new GUIStyle();
                style.normal.textColor = Color.white;
                style.fontSize = 11;
                style.fontStyle = FontStyle.Bold;
                style.alignment = TextAnchor.MiddleCenter;

                Vector3 labelPos = transform.position + Vector3.up * 2f;
                Handles.Label(labelPos, $"[{roomId}]\n{roomName}", style);
            }
        }
#endif
    }
}
