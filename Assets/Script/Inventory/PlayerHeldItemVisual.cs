using UnityEngine;
using Fusion;
using Outbreak.Inventory;

namespace Outbreak.Visual
{
    /// <summary>
    /// Quản lý hiển thị mô hình 3D của vật phẩm trên tay nhân vật (ItemHoldPoint)
    /// và thực hiện các hoạt ảnh thủ tục (Procedural Animation):
    /// - Đứng yên (Idle Breathing & Bobbing)
    /// - Di chuyển (Walk / Run Sway & Arm swing)
    /// - Sử dụng (Use Item / Injection action)
    /// </summary>
    public class PlayerHeldItemVisual : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private InventoryManager inventoryManager;
        [SerializeField] private PlayerController playerController;

        [Header("Character Body Transforms")]
        public Transform rootModelTransform;
        public Transform bodyTransform;
        public Transform headTransform;
        public Transform leftArmTransform;
        public Transform rightArmTransform;
        public Transform itemHoldPoint;

        [Header("Animation Settings")]
        [SerializeField] private float idleBobSpeed = 2.4f;
        [SerializeField] private float idleBobAmount = 0.025f;
        [SerializeField] private float walkSwingSpeed = 8f;
        [SerializeField] private float walkSwingAngle = 16f;
        [SerializeField] private float sprintSwingMultiplier = 1.35f;

        // Trạng thái slot hiện tại
        private int _lastSlotIndex = -1;
        private string _lastItemId = "";
        private GameObject _currentHeldInstance;

        // Lưu góc ban đầu của các bộ phận
        private Vector3 _origBodyPos;
        private Quaternion _origBodyRot;
        private Quaternion _origLeftArmRot;
        private Quaternion _origRightArmRot;
        private Vector3 _origRightArmPos;
        private Vector3 _origHeadPos;

        // Trạng thái hoạt ảnh Use Item
        private float _useAnimTimer = 0f;
        private const float USE_ANIM_DURATION = 0.5f;
        private bool _isUsing = false;

        private void Awake()
        {
            if (inventoryManager == null)
                inventoryManager = GetComponentInParent<InventoryManager>();
            if (playerController == null)
                playerController = GetComponentInParent<PlayerController>();

            EnsureModelReferences();
            CacheOriginalTransforms();
        }

        public void EnsureModelReferences()
        {
            if (rootModelTransform == null)
            {
                Transform docModel = transform.Find("DoctorModel");
                if (docModel != null)
                {
                    rootModelTransform = docModel;
                    bodyTransform = docModel.Find("Torso");
                    headTransform = docModel.Find("HeadRoot");
                    leftArmTransform = docModel.Find("LeftArm");
                    rightArmTransform = docModel.Find("RightArm");
                    if (rightArmTransform != null)
                    {
                        itemHoldPoint = rightArmTransform.Find("ItemHoldPoint");
                    }
                }
            }

            // Fallback nếu chưa có socket tay cầm
            if (itemHoldPoint == null)
            {
                Transform existing = transform.Find("ItemHoldPoint");
                if (existing != null)
                {
                    itemHoldPoint = existing;
                }
                else
                {
                    GameObject hp = new GameObject("ItemHoldPoint");
                    hp.transform.SetParent(rightArmTransform != null ? rightArmTransform : transform, false);
                    hp.transform.localPosition = new Vector3(0.35f, -0.3f, 0.35f);
                    itemHoldPoint = hp.transform;
                }
            }
        }

        public void CacheOriginalTransforms()
        {
            if (bodyTransform != null)
            {
                _origBodyPos = bodyTransform.localPosition;
                _origBodyRot = bodyTransform.localRotation;
            }
            if (headTransform != null)
            {
                _origHeadPos = headTransform.localPosition;
            }
            if (leftArmTransform != null)
            {
                _origLeftArmRot = leftArmTransform.localRotation;
            }
            if (rightArmTransform != null)
            {
                _origRightArmRot = rightArmTransform.localRotation;
                _origRightArmPos = rightArmTransform.localPosition;
            }
        }

        private void LateUpdate()
        {
            UpdateHeldItemInstance();
            UpdateAnimations();
        }

        /// <summary>
        /// Đồng bộ mô hình 3D trên tay theo ô Toolbar đang chọn
        /// </summary>
        private void UpdateHeldItemInstance()
        {
            if (inventoryManager == null || itemHoldPoint == null) return;

            int currentSlot = inventoryManager.SelectedSlotIndex;
            string currentId = "";

            if (currentSlot >= 0 && currentSlot < InventoryManager.INVENTORY_SIZE)
            {
                var item = inventoryManager.Items[currentSlot];
                if (!item.IsEmpty)
                {
                    currentId = item.ItemId.ToString();
                }
            }

            // Nếu thay đổi slot hoặc thay đổi item
            if (currentSlot != _lastSlotIndex || currentId != _lastItemId)
            {
                _lastSlotIndex = currentSlot;
                _lastItemId = currentId;
                SpawnHeldItemModel(currentId);
            }
        }

        private void SpawnHeldItemModel(string itemId)
        {
            if (_currentHeldInstance != null)
            {
                Destroy(_currentHeldInstance);
                _currentHeldInstance = null;
            }

            if (string.IsNullOrEmpty(itemId) || inventoryManager.itemDatabase == null)
                return;

            ItemData data = inventoryManager.itemDatabase.GetById(itemId);
            if (data == null || data.dropPrefab == null)
                return;

            // Instantiate prefab 3D để làm visual
            _currentHeldInstance = Instantiate(data.dropPrefab.gameObject, itemHoldPoint);
            _currentHeldInstance.name = $"HeldItem_{itemId}";

            // Vô hiệu hóa toàn bộ logic mạng, vật lý và collider trên bản visual
            CleanVisualObject(_currentHeldInstance);

            // Tùy chỉnh vị trí, góc xoay và tỉ lệ cho từng loại item cầm trên tay
            ApplyItemTransformConfig(itemId, _currentHeldInstance);
        }

        private void CleanVisualObject(GameObject go)
        {
            // Tắt/xóa toàn bộ Collider
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
            {
                Destroy(col);
            }

            // Tắt Rigidbody
            var rb = go.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                Destroy(rb);
            }

            // Tắt NetworkObject và các script mạng
            foreach (var netComp in go.GetComponentsInChildren<NetworkBehaviour>(true))
            {
                Destroy(netComp);
            }
            var netObj = go.GetComponent<NetworkObject>();
            if (netObj != null)
            {
                Destroy(netObj);
            }

            // Đưa về layer Default
            go.layer = LayerMask.NameToLayer("Default");
            foreach (Transform child in go.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = LayerMask.NameToLayer("Default");
            }
        }

        private void ApplyItemTransformConfig(string itemId, GameObject instance)
        {
            string id = itemId.ToLower();

            if (id.Contains("vaccine"))
            {
                // Ống tiêm Vaccine: cầm gọn dọc lòng bàn tay, mũi kim hướng về trước
                instance.transform.localPosition = new Vector3(0.02f, 0.05f, 0.08f);
                instance.transform.localRotation = Quaternion.Euler(15f, -10f, -25f);
                instance.transform.localScale = Vector3.one * 0.75f;
            }
            else if (id.Contains("medkit"))
            {
                // Hộp cứu thương: cầm quai xách bên hông tay
                instance.transform.localPosition = new Vector3(0.04f, -0.08f, 0.05f);
                instance.transform.localRotation = Quaternion.Euler(0f, 90f, -10f);
                instance.transform.localScale = Vector3.one * 0.55f;
            }
            else if (id.Contains("adrenaline"))
            {
                // Ống tiêm Adrenaline: cầm dựng đứng trong tay
                instance.transform.localPosition = new Vector3(0.02f, 0.06f, 0.06f);
                instance.transform.localRotation = Quaternion.Euler(20f, 0f, -15f);
                instance.transform.localScale = Vector3.one * 0.75f;
            }
            else if (id.Contains("core"))
            {
                // Lõi năng lượng: cầm trước lòng bàn tay
                instance.transform.localPosition = new Vector3(0.03f, 0.02f, 0.08f);
                instance.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                instance.transform.localScale = Vector3.one * 0.6f;
            }
            else if (id.Contains("key"))
            {
                // Chìa khóa: cầm giữa ngón tay
                instance.transform.localPosition = new Vector3(0.02f, 0.03f, 0.07f);
                instance.transform.localRotation = Quaternion.Euler(45f, -20f, 30f);
                instance.transform.localScale = Vector3.one * 0.85f;
            }
            else
            {
                instance.transform.localPosition = new Vector3(0.02f, 0.02f, 0.05f);
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one * 0.7f;
            }
        }

        /// <summary>
        /// Kích hoạt hoạt ảnh dùng thuốc / sơ cứu
        /// </summary>
        public void TriggerUseAnimation()
        {
            _isUsing = true;
            _useAnimTimer = USE_ANIM_DURATION;
        }

        /// <summary>
        /// Cập nhật các chuyển động thủ tục (Idle, Walk, Sprint, Use)
        /// </summary>
        private void UpdateAnimations()
        {
            float dt = Time.deltaTime;
            float time = Time.time;

            // Kiểm tra trạng thái di chuyển từ PlayerController hoặc CharacterController
            bool isMoving = false;
            bool isSprinting = false;

            var cc = GetComponentInParent<CharacterController>();
            if (cc != null)
            {
                Vector3 horizontalVel = new Vector3(cc.velocity.x, 0f, cc.velocity.z);
                float speed = horizontalVel.magnitude;
                isMoving = speed > 0.2f;
                isSprinting = speed > 13f;
            }

            // 1. Hoạt ảnh Use Item (Ưu tiên cao nhất cho tay phải)
            if (_isUsing)
            {
                _useAnimTimer -= dt;
                float progress = 1f - Mathf.Clamp01(_useAnimTimer / USE_ANIM_DURATION);

                // Đường cong hoạt ảnh: Nâng tay lên ngực (0-0.4), chích/dùng (0.4-0.7), hạ tay xuống (0.7-1.0)
                float armRaise = Mathf.Sin(progress * Mathf.PI);
                float armThrust = Mathf.Sin(progress * Mathf.PI * 2f) * 0.04f;

                if (rightArmTransform != null)
                {
                    Quaternion targetRot = _origRightArmRot * Quaternion.Euler(-55f * armRaise, -25f * armRaise, 20f * armRaise);
                    rightArmTransform.localRotation = targetRot;
                    rightArmTransform.localPosition = _origRightArmPos + new Vector3(0f, 0.08f * armRaise, 0.12f * armRaise + armThrust);
                }

                if (_useAnimTimer <= 0f)
                {
                    _isUsing = false;
                }
            }

            // 2. Chuyển động khi Di chuyển (Walk / Run)
            if (isMoving && !_isUsing)
            {
                float freq = walkSwingSpeed * (isSprinting ? sprintSwingMultiplier : 1f);
                float wave = Mathf.Sin(time * freq);
                float doubleWave = Mathf.Sin(time * freq * 2f);

                // Vung 2 cánh tay đối xứng
                float swingAngle = walkSwingAngle * (isSprinting ? 1.4f : 1f);

                if (leftArmTransform != null)
                {
                    leftArmTransform.localRotation = _origLeftArmRot * Quaternion.Euler(wave * swingAngle, 0f, 0f);
                }

                if (rightArmTransform != null)
                {
                    // Tay phải cầm item thì vung nhẹ hơn để giữ item ổn định
                    float rightSwing = _currentHeldInstance != null ? swingAngle * 0.45f : swingAngle;
                    rightArmTransform.localRotation = _origRightArmRot * Quaternion.Euler(-wave * rightSwing, 0f, 0f);
                    rightArmTransform.localPosition = _origRightArmPos + new Vector3(0f, Mathf.Abs(doubleWave) * 0.02f, 0f);
                }

                // Thân người nhún nhảy theo bước chân (Chibi waddle)
                if (bodyTransform != null)
                {
                    float bobY = Mathf.Abs(doubleWave) * 0.035f;
                    float tiltZ = -wave * 2.5f; // Lắc nhẹ sang 2 bên
                    bodyTransform.localPosition = _origBodyPos + new Vector3(0f, bobY, 0f);
                    bodyTransform.localRotation = _origBodyRot * Quaternion.Euler(0f, 0f, tiltZ);
                }

                if (headTransform != null)
                {
                    headTransform.localPosition = _origHeadPos + new Vector3(0f, Mathf.Abs(doubleWave) * 0.015f, 0f);
                }
            }
            // 3. Chuyển động khi Đứng yên (Idle Breathing)
            else if (!isMoving && !_isUsing)
            {
                float breath = Mathf.Sin(time * idleBobSpeed);
                float breathPos = breath * idleBobAmount;

                if (bodyTransform != null)
                {
                    bodyTransform.localPosition = Vector3.Lerp(bodyTransform.localPosition, _origBodyPos + new Vector3(0f, breathPos * 0.4f, 0f), dt * 8f);
                    bodyTransform.localRotation = Quaternion.Slerp(bodyTransform.localRotation, _origBodyRot * Quaternion.Euler(breath * 0.8f, 0f, 0f), dt * 8f);
                }

                if (headTransform != null)
                {
                    headTransform.localPosition = Vector3.Lerp(headTransform.localPosition, _origHeadPos + new Vector3(0f, breathPos * 0.6f, 0f), dt * 8f);
                }

                if (leftArmTransform != null)
                {
                    leftArmTransform.localRotation = Quaternion.Slerp(leftArmTransform.localRotation, _origLeftArmRot * Quaternion.Euler(breath * 1.5f, 0f, 0f), dt * 8f);
                }

                if (rightArmTransform != null)
                {
                    rightArmTransform.localRotation = Quaternion.Slerp(rightArmTransform.localRotation, _origRightArmRot * Quaternion.Euler(breath * 2f, 0f, breath * 1.2f), dt * 8f);
                    rightArmTransform.localPosition = Vector3.Lerp(rightArmTransform.localPosition, _origRightArmPos + new Vector3(0f, breathPos * 0.3f, 0f), dt * 8f);
                }
            }
        }
    }
}
