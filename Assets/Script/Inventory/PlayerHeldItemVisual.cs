using Fusion;
using Outbreak.Inventory;
using UnityEngine;

namespace Outbreak.Visual
{
    public class PlayerHeldItemVisual : MonoBehaviour
    {
        private const float USE_ANIM_DURATION = 0.5f;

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

        private static GameObject _formulaPaperTemplate;

        private int _lastSlotIndex = -1;
        private string _lastItemId = "";
        private GameObject _currentHeldInstance;

        private Vector3 _origBodyPos;
        private Quaternion _origBodyRot;
        private Quaternion _origLeftArmRot;
        private Quaternion _origRightArmRot;
        private Vector3 _origRightArmPos;
        private Vector3 _origHeadPos;

        private float _useAnimTimer = 0f;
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

        private void LateUpdate()
        {
            UpdateHeldItemInstance();
            UpdateAnimations();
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
                        itemHoldPoint = rightArmTransform.Find("ItemHoldPoint");
                }
            }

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
                _origHeadPos = headTransform.localPosition;
            if (leftArmTransform != null)
                _origLeftArmRot = leftArmTransform.localRotation;
            if (rightArmTransform != null)
            {
                _origRightArmRot = rightArmTransform.localRotation;
                _origRightArmPos = rightArmTransform.localPosition;
            }
        }

        public void TriggerUseAnimation()
        {
            _isUsing = true;
            _useAnimTimer = USE_ANIM_DURATION;
        }

        private void UpdateHeldItemInstance()
        {
            if (inventoryManager == null || !inventoryManager.IsNetworkReady || itemHoldPoint == null) return;

            int currentSlot = inventoryManager.SelectedSlotIndex;
            string currentId = "";

            if (currentSlot >= 0 && currentSlot < InventoryManager.INVENTORY_SIZE)
            {
                var item = inventoryManager.Items[currentSlot];
                if (!item.IsEmpty)
                    currentId = item.ItemId.ToString();
            }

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
            GameObject visualSource = ResolveVisualSource(itemId.ToLower(), data);
            if (visualSource == null) return;

            _currentHeldInstance = Instantiate(visualSource, itemHoldPoint);
            _currentHeldInstance.name = $"HeldItem_{itemId}";
            CleanVisualObject(_currentHeldInstance);
            MakeHeldVisible(_currentHeldInstance);
            ApplyItemTransformConfig(itemId, _currentHeldInstance, data);
        }

        private static GameObject ResolveVisualSource(string idLower, ItemData data)
        {
            if (data != null)
            {
                if (data.equipPrefab != null) return data.equipPrefab;
                if (data.dropPrefab != null) return data.dropPrefab.gameObject;
            }
            if (idLower.Contains("formula") || idLower.Contains("paper"))
                return GetOrCreateFormulaPaperTemplate();
            if (idLower.Contains("plant_"))
                return Resources.Load<GameObject>(HeldPlantResource(idLower));
            if (idLower.Contains("seed"))
                return Resources.Load<GameObject>("Crafting/WheatSeed") ?? Resources.Load<GameObject>("Crafting/ExampleSeedPickup");
            return null;
        }

        private void EnsureHandHold()
        {
            Transform hand = null;
            Animator animator = GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman)
                hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (hand == null)
                hand = FindChildByName(transform, "RightHand") ?? FindChildByName(transform, "mixamorig:RightHand");
            if (hand == null || (itemHoldPoint != null && itemHoldPoint.parent == hand)) return;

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

        private static GameObject GetOrCreateFormulaPaperTemplate()
        {
            if (_formulaPaperTemplate != null) return _formulaPaperTemplate;

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "FormulaPaperHeldTemplate";
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            go.transform.localScale = new Vector3(0.16f, 0.22f, 1f);
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("HDRP/Unlit") ?? Shader.Find("HDRP/Lit") ?? Shader.Find("Unlit/Color");
                if (shader != null)
                {
                    Material mat = new Material(shader);
                    Color paper = new Color(0.96f, 0.93f, 0.84f, 1f);
                    if (mat.HasProperty("_UnlitColor")) mat.SetColor("_UnlitColor", paper);
                    else if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", paper);
                    else mat.color = paper;
                    renderer.sharedMaterial = mat;
                }
            }

            go.SetActive(false);
            DontDestroyOnLoad(go);
            _formulaPaperTemplate = go;
            return _formulaPaperTemplate;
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

        private static void CleanVisualObject(GameObject go)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                Destroy(col);

            var rb = go.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                Destroy(rb);
            }

            foreach (var netComp in go.GetComponentsInChildren<NetworkBehaviour>(true))
                Destroy(netComp);

            var netObj = go.GetComponent<NetworkObject>();
            if (netObj != null) Destroy(netObj);

            int defaultLayer = LayerMask.NameToLayer("Default");
            go.layer = defaultLayer;
            foreach (Transform child in go.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = defaultLayer;
        }

        private static void ApplyItemTransformConfig(string itemId, GameObject instance, ItemData data)
        {
            Transform tr = instance.transform;

            if (data != null && (data.heldPositionOffset != Vector3.zero || data.heldRotationOffset != Vector3.zero))
            {
                tr.localPosition = data.heldPositionOffset;
                tr.localRotation = Quaternion.Euler(data.heldRotationOffset);
                if (data.heldScale > 0.05f && Mathf.Abs(data.heldScale - 1f) > 0.01f)
                    tr.localScale = Vector3.one * data.heldScale;
                return;
            }

            string id = itemId.ToLower();

            if (id.Contains("medkit") || id.Contains("medical_case") || id.Contains("paracetamol"))
            {
                if (data != null && data.heldScale > 0.05f && Mathf.Abs(data.heldScale - 1f) > 0.01f)
                    tr.localScale = Vector3.one * data.heldScale;
                return;
            }

            if (id.Contains("formula") || id.Contains("paper"))
                SetLocalPose(tr, new Vector3(0.03f, 0.04f, 0.08f), new Vector3(70f, -15f, 10f), ResolveScale(data, 0.9f));
            else if (id.Contains("stick") || id.Contains("cane"))
                // Stick pivot is centered on a ~1.35m shaft; +0.48m Y aligns the grip at the handle end.
                SetLocalPose(tr, new Vector3(0.04f, 0.48f, 0.06f), new Vector3(75f, 0f, -15f), ResolveScale(data, 0.75f));
            else if (id.Contains("plant_"))
                SetLocalPose(tr, new Vector3(0f, 0.02f, 0.04f), new Vector3(0f, 20f, 0f), 0.22f);
            else if (id.Contains("seed"))
                SetLocalPose(tr, new Vector3(0.02f, 0.04f, 0.06f), new Vector3(10f, 40f, 0f), 0.35f);
            else if (id.Contains("vaccine"))
                SetLocalPose(tr, new Vector3(0.02f, 0.05f, 0.08f), new Vector3(15f, -10f, -25f), ResolveScale(data, 0.75f));
            else if (id.Contains("adrenaline"))
                SetLocalPose(tr, new Vector3(0.02f, 0.06f, 0.06f), new Vector3(20f, 0f, -15f), ResolveScale(data, 0.75f));
            else if (id.Contains("gloves"))
                SetLocalPose(tr, new Vector3(0.03f, 0.02f, 0.06f), new Vector3(10f, 45f, 0f), ResolveScale(data, 0.6f));
            else if (id.Contains("electric_pistol") || id.Contains("taser"))
                SetLocalPose(tr, new Vector3(0.0298f, 0.008f, 0.0023f), new Vector3(-114.625f, 90.179f, -85.339f), ResolveScale(data, 0.45f));
            else if (id.Contains("core"))
                SetLocalPose(tr, new Vector3(0.03f, 0.02f, 0.08f), new Vector3(0f, 45f, 0f), ResolveScale(data, 0.6f));
            else if (id.Contains("key"))
                SetLocalPose(tr, new Vector3(0.02f, 0.03f, 0.07f), new Vector3(45f, -20f, 30f), ResolveScale(data, 0.85f));
            else if (id.Contains("tablet"))
                SetLocalPose(tr, new Vector3(0.04f, 0.02f, 0.14f), new Vector3(45f, -10f, 0f), ResolveScale(data, 1.0f));
            else if (id.Contains("tool"))
                SetLocalPose(tr, new Vector3(0.04f, -0.06f, 0.06f), new Vector3(0f, 90f, 0f), 0.35f);
            else if (id.Contains("glass"))
                SetLocalPose(tr, new Vector3(0.02f, 0.03f, 0.06f), new Vector3(30f, 0f, 0f), 0.45f);
            else
                SetLocalPose(tr, new Vector3(0.02f, 0.02f, 0.05f), Vector3.zero, ResolveScale(data, 0.7f));
        }

        private static void SetLocalPose(Transform tr, Vector3 pos, Vector3 euler, float scale)
        {
            tr.localPosition = pos;
            tr.localRotation = Quaternion.Euler(euler);
            tr.localScale = Vector3.one * scale;
        }

        private static float ResolveScale(ItemData data, float fallback)
        {
            return data != null && data.heldScale > 0.05f ? data.heldScale : fallback;
        }

        private void UpdateAnimations()
        {
            float dt = Time.deltaTime;
            float time = Time.time;

            bool isMoving = false;
            bool isSprinting = false;

            var cc = GetComponentInParent<CharacterController>();
            if (cc != null)
            {
                float speed = new Vector3(cc.velocity.x, 0f, cc.velocity.z).magnitude;
                isMoving = speed > 0.2f;
                isSprinting = speed > 13f;
            }

            if (_isUsing)
            {
                UpdateUseAnimation(dt);
                return;
            }

            if (isMoving)
                UpdateMoveAnimation(time, isSprinting);
            else
                UpdateIdleAnimation(time, dt);
        }

        private void UpdateUseAnimation(float dt)
        {
            _useAnimTimer -= dt;
            float progress = 1f - Mathf.Clamp01(_useAnimTimer / USE_ANIM_DURATION);
            float armRaise = Mathf.Sin(progress * Mathf.PI);
            float armThrust = Mathf.Sin(progress * Mathf.PI * 2f) * 0.04f;

            if (rightArmTransform != null)
            {
                rightArmTransform.localRotation = _origRightArmRot * Quaternion.Euler(-55f * armRaise, -25f * armRaise, 20f * armRaise);
                rightArmTransform.localPosition = _origRightArmPos + new Vector3(0f, 0.08f * armRaise, 0.12f * armRaise + armThrust);
            }

            if (_useAnimTimer <= 0f) _isUsing = false;
        }

        private void UpdateMoveAnimation(float time, bool isSprinting)
        {
            float freq = walkSwingSpeed * (isSprinting ? sprintSwingMultiplier : 1f);
            float wave = Mathf.Sin(time * freq);
            float doubleWave = Mathf.Sin(time * freq * 2f);
            float swingAngle = walkSwingAngle * (isSprinting ? 1.4f : 1f);

            if (leftArmTransform != null)
                leftArmTransform.localRotation = _origLeftArmRot * Quaternion.Euler(wave * swingAngle, 0f, 0f);

            if (rightArmTransform != null)
            {
                float rightSwing = _currentHeldInstance != null ? swingAngle * 0.45f : swingAngle;
                rightArmTransform.localRotation = _origRightArmRot * Quaternion.Euler(-wave * rightSwing, 0f, 0f);
                rightArmTransform.localPosition = _origRightArmPos + new Vector3(0f, Mathf.Abs(doubleWave) * 0.02f, 0f);
            }

            if (bodyTransform != null)
            {
                bodyTransform.localPosition = _origBodyPos + new Vector3(0f, Mathf.Abs(doubleWave) * 0.035f, 0f);
                bodyTransform.localRotation = _origBodyRot * Quaternion.Euler(0f, 0f, -wave * 2.5f);
            }

            if (headTransform != null)
                headTransform.localPosition = _origHeadPos + new Vector3(0f, Mathf.Abs(doubleWave) * 0.015f, 0f);
        }

        private void UpdateIdleAnimation(float time, float dt)
        {
            float breath = Mathf.Sin(time * idleBobSpeed);
            float breathPos = breath * idleBobAmount;

            if (bodyTransform != null)
            {
                bodyTransform.localPosition = Vector3.Lerp(bodyTransform.localPosition, _origBodyPos + new Vector3(0f, breathPos * 0.4f, 0f), dt * 8f);
                bodyTransform.localRotation = Quaternion.Slerp(bodyTransform.localRotation, _origBodyRot * Quaternion.Euler(breath * 0.8f, 0f, 0f), dt * 8f);
            }

            if (headTransform != null)
                headTransform.localPosition = Vector3.Lerp(headTransform.localPosition, _origHeadPos + new Vector3(0f, breathPos * 0.6f, 0f), dt * 8f);

            if (leftArmTransform != null)
                leftArmTransform.localRotation = Quaternion.Slerp(leftArmTransform.localRotation, _origLeftArmRot * Quaternion.Euler(breath * 1.5f, 0f, 0f), dt * 8f);

            if (rightArmTransform != null)
            {
                rightArmTransform.localRotation = Quaternion.Slerp(rightArmTransform.localRotation, _origRightArmRot * Quaternion.Euler(breath * 2f, 0f, breath * 1.2f), dt * 8f);
                rightArmTransform.localPosition = Vector3.Lerp(rightArmTransform.localPosition, _origRightArmPos + new Vector3(0f, breathPos * 0.3f, 0f), dt * 8f);
            }
        }
    }
}
