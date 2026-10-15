using UnityEngine;
using Fusion;
using Outbreak.Inventory;

namespace Outbreak.Visual
{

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

        [Header("Local Player Visibility")]
        [Tooltip("Nếu bật, ẩn mesh model 3D trên tay đối với góc nhìn Main Camera của Local Player (Survivor / DCA) để tránh che tầm nhìn.")]
        [SerializeField] private bool hideVisualForLocalPlayer = true;

        // Trạng thái slot hiện tại
        private int _lastSlotIndex = -1;
        private string _lastItemId = "";
        private GameObject _currentHeldInstance;

        public bool IsLocalPlayer()
        {
            if (inventoryManager != null && inventoryManager.Object != null && inventoryManager.Object.IsValid)
            {
                return inventoryManager.HasInputAuthority;
            }

            if (playerController != null && playerController.Object != null && playerController.Object.IsValid)
            {
                return playerController.HasInputAuthority;
            }

            var netObj = GetComponentInParent<NetworkObject>();
            if (netObj != null && netObj.IsValid)
            {
                return netObj.HasInputAuthority;
            }

            return false;
        }

        public bool ShouldHideForLocalPlayer()
        {
            if (!hideVisualForLocalPlayer) return false;
            if (!IsLocalPlayer()) return false;

            var state = GetComponentInParent<OUTBREAK.Game.PlayerState>();
            if (state == null) state = GetComponent<OUTBREAK.Game.PlayerState>();
            if (state != null && state.IsNetworkReady)
            {
                return state.IsSurvivor || state.IsDCA;
            }

            return true;
        }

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
            ApplyLocalHiding();
        }

        private void ApplyLocalHiding()
        {
            if (_currentHeldInstance == null) return;
            if (ShouldHideForLocalPlayer())
            {
                int localPlayerLayer = LayerMask.NameToLayer("LocalPlayer");
                if (localPlayerLayer >= 0)
                {
                    SetLayerRecursive(_currentHeldInstance, localPlayerLayer);
                }

                var pCam = GetComponent<PlayerCamera>();
                if (pCam == null) pCam = GetComponentInParent<PlayerCamera>();
                if (pCam != null && pCam.Camera != null && localPlayerLayer >= 0)
                {
                    pCam.Camera.cullingMask &= ~(1 << localPlayerLayer);
                }

                foreach (Renderer r in _currentHeldInstance.GetComponentsInChildren<Renderer>(true))
                {
                    r.enabled = true;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
                foreach (Canvas c in _currentHeldInstance.GetComponentsInChildren<Canvas>(true))
                {
                    c.enabled = true;
                }
                foreach (UnityEngine.UI.Graphic g in _currentHeldInstance.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                {
                    g.enabled = true;
                }
            }
            else
            {
                int defaultLayer = LayerMask.NameToLayer("Default");
                if (defaultLayer >= 0)
                {
                    SetLayerRecursive(_currentHeldInstance, defaultLayer);
                }

                foreach (Renderer r in _currentHeldInstance.GetComponentsInChildren<Renderer>(true))
                {
                    r.enabled = true;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
                foreach (Canvas c in _currentHeldInstance.GetComponentsInChildren<Canvas>(true))
                {
                    c.enabled = true;
                }
                foreach (UnityEngine.UI.Graphic g in _currentHeldInstance.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                {
                    g.enabled = true;
                }
            }
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursive(child.gameObject, layer);
        }

        /// <summary>
        /// Đồng bộ mô hình 3D trên tay theo ô Toolbar đang chọn
        /// </summary>
        private void UpdateHeldItemInstance()
        {
            if (inventoryManager == null || !inventoryManager.IsNetworkReady || itemHoldPoint == null) return;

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

            EnsureModelReferences();
            EnsureHandHold();
            if (string.IsNullOrEmpty(itemId) || inventoryManager.itemDatabase == null || itemHoldPoint == null)
                return;

            ItemData data = inventoryManager.itemDatabase.GetById(itemId);
            string id = itemId.ToLower();
            GameObject visualSource = null;
            if (data != null)
            {
                if (data.equipPrefab != null)
                    visualSource = data.equipPrefab;
                else if (data.dropPrefab != null)
                    visualSource = data.dropPrefab.gameObject;
            }
            if (visualSource == null && id.Contains("plant_"))
                visualSource = Resources.Load<GameObject>(HeldPlantResource(id));
            if (visualSource == null && id.Contains("seed"))
                visualSource = Resources.Load<GameObject>("Crafting/WheatSeed");
            if (visualSource == null && id.Contains("seed"))
                visualSource = Resources.Load<GameObject>("Crafting/ExampleSeedPickup");
            if (visualSource == null)
                return;

            _currentHeldInstance = Instantiate(visualSource, itemHoldPoint);
            _currentHeldInstance.name = $"HeldItem_{itemId}";
            CleanVisualObject(_currentHeldInstance);
            MakeHeldVisible(_currentHeldInstance);
            ApplyLocalHiding();
            ApplyItemTransformConfig(itemId, _currentHeldInstance, data);
        }

        private void EnsureHandHold()
        {
            Transform hand = null;
            Animator animator = GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman)
                hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (hand == null)
                hand = FindChildByName(transform, "RightHand");
            if (hand == null)
                hand = FindChildByName(transform, "mixamorig:RightHand");
            if (hand == null) return;
            if (itemHoldPoint != null && itemHoldPoint.parent == hand) return;

            GameObject hold = new GameObject("ItemHoldPoint");
            hold.transform.SetParent(hand, false);
            hold.transform.localPosition = new Vector3(0f, 0.04f, 0.06f);
            hold.transform.localRotation = Quaternion.identity;
            itemHoldPoint = hold.transform;
        }

        private static Transform FindChildByName(Transform root, string boneName)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == boneName || child.name.EndsWith(boneName))
                    return child;
            }
            return null;
        }

        private static string HeldPlantResource(string itemId)
        {
            if (itemId.Contains("aloe")) return "Crafting/HeldPlant_Aloe";
            if (itemId.Contains("herb")) return "Crafting/HeldPlant_Herb";
            return "Crafting/HeldPlant_Mint";
        }

        private static void MakeHeldVisible(GameObject held)
        {
            Shader shader = Shader.Find("HDRP/Lit");
            Texture2D color = Resources.Load<Texture2D>("Crafting/WheatSeed_D");
            foreach (Renderer renderer in held.GetComponentsInChildren<Renderer>(true))
            {
                renderer.enabled = true;
                if (renderer.sharedMaterial != null && renderer.sharedMaterial.shader != null
                    && renderer.sharedMaterial.shader.name != "Hidden/InternalErrorShader")
                    continue;
                if (shader == null) continue;
                Material material = new Material(shader);
                if (color != null && material.HasProperty("_BaseColorMap"))
                    material.SetTexture("_BaseColorMap", color);
                material.color = new Color(0.85f, 0.75f, 0.35f);
                renderer.sharedMaterial = material;
            }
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

        private void ApplyItemTransformConfig(string itemId, GameObject instance, ItemData data = null)
        {
            // 1. Ưu tiên đọc cấu hình tùy biến từ ScriptableObject ItemData nếu được thiết lập
            if (data != null && (data.heldPositionOffset != Vector3.zero || data.heldRotationOffset != Vector3.zero))
            {
                instance.transform.localPosition = data.heldPositionOffset;
                instance.transform.localRotation = Quaternion.Euler(data.heldRotationOffset);
                if (data.heldScale > 0.05f && Mathf.Abs(data.heldScale - 1f) > 0.01f)
                    instance.transform.localScale = Vector3.one * data.heldScale;
                return;
            }

            string id = itemId.ToLower();

            // Cho phép Hộp cứu thương, Hộp y tế rỗng và Vỉ thuốc Paracetamol giữ nguyên 100% vị trí & góc xoay gốc của Model 3D / Prefab
            if (id.Contains("medkit") || id.Contains("medical_case") || id.Contains("paracetamol"))
            {
                if (data != null && data.heldScale > 0.05f && Mathf.Abs(data.heldScale - 1f) > 0.01f)
                {
                    instance.transform.localScale = Vector3.one * data.heldScale;
                }
                return;
            }

            if (id.Contains("stick") || id.Contains("cane"))
            {
                // Cây Gậy: Cầm ở đuôi gậy (chuôi cầm), thân gậy vươn tự nhiên về phía trước
                // Model gậy dài ~1.35m theo trục Y, tâm pivot ở chính giữa (Y=0).
                // Offset Y dương (+0.48m) đưa điểm cầm về sát đuôi gậy.
                instance.transform.localPosition = new Vector3(0.04f, 0.48f, 0.06f);
                instance.transform.localRotation = Quaternion.Euler(75f, 0f, -15f);
                instance.transform.localScale = Vector3.one * (data != null && data.heldScale > 0.05f ? data.heldScale : 0.75f);
            }
            else if (id.Contains("plant_"))
            {
                instance.transform.localPosition = new Vector3(0f, 0.02f, 0.04f);
                instance.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
                instance.transform.localScale = Vector3.one * 0.22f;
            }
            else if (id.Contains("seed"))
            {
                instance.transform.localPosition = new Vector3(0.02f, 0.04f, 0.06f);
                instance.transform.localRotation = Quaternion.Euler(10f, 40f, 0f);
                instance.transform.localScale = Vector3.one * 0.35f;
            }
            else if (id.Contains("vaccine"))
            {
                // Ống tiêm Vaccine: cầm gọn dọc lòng bàn tay, mũi kim hướng về trước
                instance.transform.localPosition = new Vector3(0.02f, 0.05f, 0.08f);
                instance.transform.localRotation = Quaternion.Euler(15f, -10f, -25f);
                instance.transform.localScale = Vector3.one * (data != null && data.heldScale > 0.05f ? data.heldScale : 0.75f);
            }
            else if (id.Contains("adrenaline"))
            {
                // Ống tiêm Adrenaline: cầm dựng đứng trong tay
                instance.transform.localPosition = new Vector3(0.02f, 0.06f, 0.06f);
                instance.transform.localRotation = Quaternion.Euler(20f, 0f, -15f);
                instance.transform.localScale = Vector3.one * (data != null && data.heldScale > 0.05f ? data.heldScale : 0.75f);
            }
            else if (id.Contains("gloves"))
            {
                // Hộp găng tay tiệt trùng: cầm gọn trong lòng bàn tay
                instance.transform.localPosition = new Vector3(0.03f, 0.02f, 0.06f);
                instance.transform.localRotation = Quaternion.Euler(10f, 45f, 0f);
                instance.transform.localScale = Vector3.one * (data != null && data.heldScale > 0.05f ? data.heldScale : 0.6f);
            }
            else if (id.Contains("electric_pistol") || id.Contains("taser"))
            {
                // Súng điện: Cầm giống Đèn Pin (Hold_Pistol), nòng súng hướng thẳng về trước
                instance.transform.localPosition = new Vector3(0.0298f, 0.008f, 0.0023f);
                instance.transform.localRotation = Quaternion.Euler(-114.625f, 90.179f, -85.339f);
                instance.transform.localScale = Vector3.one * (data != null && data.heldScale > 0.05f ? data.heldScale : 0.45f);
            }
            else if (id.Contains("core"))
            {
                // Lõi năng lượng: cầm trước lòng bàn tay
                instance.transform.localPosition = new Vector3(0.03f, 0.02f, 0.08f);
                instance.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                instance.transform.localScale = Vector3.one * (data != null && data.heldScale > 0.05f ? data.heldScale : 0.6f);
            }
            else if (id.Contains("key"))
            {
                // Chìa khóa: cầm giữa ngón tay
                instance.transform.localPosition = new Vector3(0.02f, 0.03f, 0.07f);
                instance.transform.localRotation = Quaternion.Euler(45f, -20f, 30f);
                instance.transform.localScale = Vector3.one * (data != null && data.heldScale > 0.05f ? data.heldScale : 0.85f);
            }
            else if (id.Contains("tool"))
            {
                // Hộp đồ nghề sửa chữa: cầm bên hông tay phải
                instance.transform.localPosition = new Vector3(0.04f, -0.06f, 0.06f);
                instance.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                instance.transform.localScale = Vector3.one * 0.35f;
            }
            else if (id.Contains("glass"))
            {
                // Lớp kính camera an ninh: cầm trước bàn tay
                instance.transform.localPosition = new Vector3(0.02f, 0.03f, 0.06f);
                instance.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
                instance.transform.localScale = Vector3.one * 0.45f;
            }
            else
            {
                instance.transform.localPosition = new Vector3(0.02f, 0.02f, 0.05f);
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one * (data != null && data.heldScale > 0.05f ? data.heldScale : 0.7f);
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
