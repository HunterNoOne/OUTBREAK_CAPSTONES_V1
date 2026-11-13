using UnityEngine;
using UnityEngine.Animations.Rigging;
using Fusion;

namespace Outbreak.Player
{
    /// <summary>
    /// Điều khiển hệ thống Animation Rigging (IK) cho nhân vật FPS mới.
    /// Script này sẽ kéo Upper Body (Spine/Head) ngửa/cúi theo Camera Pitch,
    /// đồng thời giữ tay (Right/Left Hand) đúng vị trí vũ khí nếu đang cầm đồ.
    /// </summary>
    public class IKAimController : NetworkBehaviour
    {
        [Header("References")]
        [Tooltip("Transform mục tiêu để Head và Spine ngắm vào")]
        [SerializeField] private Transform _aimTarget;

        [Tooltip("Camera của Player (chỉ dùng cho Local Player)")]
        [SerializeField] private PlayerCamera _playerCamera;
        
        [Header("Rig Layers (Bỏ qua nếu dùng Manual IK)")]
        [SerializeField] private Rig _aimRig;
        [SerializeField] private Rig _handsRig;

        [Header("Manual Spine IK (Bẻ bằng Code)")]
        [Tooltip("Trục xương bẻ lên xuống (Thử X, Y, hoặc Z)")]
        [SerializeField] private Vector3 _spineBendAxis = Vector3.right; // Mặc định là trục X
        [SerializeField] private float _spineBendMultiplier = 1f;
        
        private Transform _spineBone;

        [Header("Aim Settings")]
        [SerializeField] private float _aimDistance = 50f;
        [SerializeField] private float _smoothSpeed = 15f;
        
        [Tooltip("Trọng lượng IK Aim khi bình thường (có thể giảm khi đang chạy)")]
#pragma warning disable CS0414
        [SerializeField] private float _maxAimWeight = 1f;
#pragma warning restore CS0414

        private Vector3 _currentAimPosition;

        // Đồng bộ ngửa/cúi cho các proxy player nhìn thấy
        [Networked] private float NetworkPitch { get; set; }

        public override void Spawned()
        {
            if (_playerCamera == null)
                _playerCamera = GetComponent<PlayerCamera>();

            // Khởi tạo AimTarget nằm ngang
            if (_aimTarget != null)
                _currentAimPosition = transform.position + transform.forward * _aimDistance;

            // Tìm xương ngực tự động
            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null)
            {
                _spineBone = anim.GetBoneTransform(HumanBodyBones.Chest);
                if (_spineBone == null) _spineBone = anim.GetBoneTransform(HumanBodyBones.Spine);
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (HasStateAuthority && _playerCamera != null)
            {
                // Đồng bộ Pitch từ Input để người khác thấy mình ngửa/cúi
                // Lấy Pitch từ input
                if (GetInput(out NetworkInputData input))
                {
                    NetworkPitch = input.Pitch;
                }
            }
        }

        private void LateUpdate()
        {
            if (_aimTarget == null) return;

            Vector3 targetPos;

            // Nếu là Local Player, AimTarget chạy mượt theo Camera thực
            if (HasInputAuthority && _playerCamera != null && _playerCamera.Camera != null)
            {
                Transform camTransform = _playerCamera.Camera.transform;
                targetPos = camTransform.position + camTransform.forward * _aimDistance;
            }
            else
            {
                // Nếu là Remote Player (Proxy), tính AimTarget từ NetworkPitch và Forward của nhân vật
                Quaternion aimRot = Quaternion.Euler(NetworkPitch, transform.eulerAngles.y, 0f);
                targetPos = transform.position + Vector3.up * 1.6f + aimRot * Vector3.forward * _aimDistance;
            }

            // Làm mượt chuyển động của Aim Target
            _currentAimPosition = Vector3.Lerp(_currentAimPosition, targetPos, Time.deltaTime * _smoothSpeed);
            _aimTarget.position = _currentAimPosition;

            // Xử lý bẻ xương bằng Code (Tự động ghi đè Animator)
            if (_spineBone != null)
            {
                float currentPitch = HasInputAuthority && _playerCamera != null ? PlayerCamera.CurrentPitch : NetworkPitch;
                
                // Trục quay: Thay đổi _spineBendAxis trong Inspector nếu gập sai hướng
                _spineBone.Rotate(_spineBendAxis, currentPitch * _spineBendMultiplier, Space.Self);
            }
        }

        private void UpdateIKWeights()
        {
            // Tương lai: Lấy trạng thái từ PlayerController để biết đang Run hay Idle.
            // Nếu đang cầm item -> _handsRig.weight = 1f, ngược lại = 0f.
            // Đoạn này bạn có thể tinh chỉnh sau khi có Animation.
        }
    }
}
