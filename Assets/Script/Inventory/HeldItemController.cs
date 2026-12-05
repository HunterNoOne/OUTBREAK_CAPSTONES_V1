using UnityEngine;
using Fusion;

namespace Outbreak.Inventory
{
    public class HeldItemController : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Empty GameObject gắn trên bone tay phải của character model")]
        [SerializeField] public Transform itemHoldPoint;

        [Tooltip("InventoryManager của nhân vật này (tự tìm nếu để trống)")]
        [SerializeField] private InventoryManager inventoryManager;

        [Header("Local Player Visibility")]
        [Tooltip("Nếu bật, ẩn mesh model 3D trên tay đối với góc nhìn Main Camera của Local Player (Survivor / DCA) để tránh che tầm nhìn.")]
        [SerializeField] private bool hideVisualForLocalPlayer = true;

        private GameObject _currentVisual;
        private int _lastSlotIndex = -99;
        private string     _lastItemId    = null;
        private bool       _warnedMissingLocalPlayerLayer;
        private bool       _warnedMissingHoldPoint;
        private string     _lastWarnedMissingItemDataId;

        public bool IsLocalPlayer()
        {
            if (inventoryManager != null && inventoryManager.Object != null && inventoryManager.Object.IsValid)
            {
                return inventoryManager.HasInputAuthority;
            }

            var pc = GetComponent<PlayerController>();
            if (pc == null) pc = GetComponentInParent<PlayerController>();
            if (pc != null && pc.Object != null && pc.Object.IsValid)
            {
                return pc.HasInputAuthority;
            }

            var netObj = GetComponent<NetworkObject>();
            if (netObj == null) netObj = GetComponentInParent<NetworkObject>();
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

            OUTBREAK.Game.PlayerState state = GetPlayerState();
            if (state == null || !state.IsNetworkReady)
                return true;

            if ((state.IsSurvivor || state.IsDCA) && IsVisibleInFirstPerson(_lastItemId))
                return false;

            return state.IsSurvivor || state.IsDCA;
        }

        private static bool IsVisibleInFirstPerson(string itemId)
        {
            return string.Equals(itemId, "item_dca_tablet", System.StringComparison.OrdinalIgnoreCase)
                   || string.Equals(itemId, "item_evac_quiz_tablet", System.StringComparison.OrdinalIgnoreCase)
                   || string.Equals(itemId, "item_walking_stick", System.StringComparison.OrdinalIgnoreCase);
        }

        private OUTBREAK.Game.PlayerState GetPlayerState()
        {
            var state = GetComponent<OUTBREAK.Game.PlayerState>();
            return state != null ? state : GetComponentInParent<OUTBREAK.Game.PlayerState>();
        }

        private void Awake()
        {
            if (inventoryManager == null)
                inventoryManager = GetComponent<InventoryManager>();

            if (inventoryManager == null)
                inventoryManager = GetComponentInParent<InventoryManager>();

            if (inventoryManager == null)
                Debug.LogWarning("[HeldItemController] Không tìm thấy InventoryManager trong parent!", this);

            EnsureHoldPoint();
        }

        private void EnsureHoldPoint()
        {
            if (itemHoldPoint != null) return;

            Transform found = transform.Find("ItemHoldPoint");
            if (found == null)
            {
                foreach (Transform child in GetComponentsInChildren<Transform>(true))
                {
                    if (child.name.Equals("ItemHoldPoint", System.StringComparison.OrdinalIgnoreCase))
                    {
                        found = child;
                        break;
                    }
                }
            }

            if (found == null)
            {
                Animator anim = GetComponentInChildren<Animator>();
                if (anim != null && anim.isHuman)
                {
                    Transform rightHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
                    if (rightHand != null)
                    {
                        GameObject hp = new GameObject("ItemHoldPoint");
                        hp.transform.SetParent(rightHand, false);
                        hp.transform.localPosition = new Vector3(0.025f, 0.03f, 0f);
                        found = hp.transform;
                    }
                }
            }

            if (found != null)
            {
                itemHoldPoint = found;
                _warnedMissingHoldPoint = false;
            }
            else if (!_warnedMissingHoldPoint)
            {
                Debug.LogWarning("[HeldItemController] itemHoldPoint chưa được assign trong Inspector!", this);
                _warnedMissingHoldPoint = true;
            }
        }

        private void LateUpdate()
        {
            EnsureHoldPoint();
            UpdateHeldVisual();
            ApplyLocalHiding();
        }

        private void ApplyLocalHiding()
        {
            if (_currentVisual == null) return;

            bool isLocalToHide = ShouldHideForLocalPlayer();

            if (isLocalToHide)
            {
                int localPlayerLayer = LayerMask.NameToLayer("LocalPlayer");
                if (localPlayerLayer >= 0)
                {
                    SetLayerRecursive(_currentVisual, localPlayerLayer);
                }
                else if (!_warnedMissingLocalPlayerLayer)
                {
                    Debug.LogWarning("[HeldItemController] Layer 'LocalPlayer' không được cấu hình; không thể ẩn held visual trong camera local.", this);
                    _warnedMissingLocalPlayerLayer = true;
                }
            }
            else
            {
                int defaultLayer = LayerMask.NameToLayer("Default");
                if (defaultLayer >= 0)
                {
                    SetLayerRecursive(_currentVisual, defaultLayer);
                }
            }
        }

        private void UpdateHeldVisual()
        {
            OUTBREAK.Game.PlayerState state = GetPlayerState();
            if (state != null && state.IsNetworkReady && state.IsInfected)
            {
                ClearVisual();
                _lastSlotIndex = -99;
                _lastItemId = null;
                return;
            }

            if (inventoryManager == null || !inventoryManager.IsNetworkReady || itemHoldPoint == null)
            {
                ClearVisual();
                _lastSlotIndex = -99;
                _lastItemId = null;
                return;
            }

            int    currentSlot = inventoryManager.SelectedSlotIndex;
            string currentId   = string.Empty;

            if (currentSlot >= 0 && currentSlot < InventoryManager.INVENTORY_SIZE)
            {
                var item = inventoryManager.Items[currentSlot];
                if (!item.IsEmpty)
                    currentId = item.ItemId.ToString();
            }

            if (currentSlot == _lastSlotIndex
                && string.Equals(currentId, _lastItemId, System.StringComparison.OrdinalIgnoreCase))
                return;

            _lastSlotIndex = currentSlot;
            _lastItemId = currentId;

            ClearVisual();

            if (!string.IsNullOrEmpty(currentId))
            {
                ItemData data = inventoryManager.itemDatabase != null
                    ? inventoryManager.itemDatabase.GetById(currentId)
                    : null;

                if (data != null)
                {
                    _lastWarnedMissingItemDataId = null;
                    SpawnVisual(data);
                }
                else if (!string.Equals(
                             currentId,
                             _lastWarnedMissingItemDataId,
                             System.StringComparison.OrdinalIgnoreCase))
                {
                    Debug.LogWarning($"[HeldItemController] Không tìm thấy ItemData cho ItemId '{currentId}'.", this);
                    _lastWarnedMissingItemDataId = currentId;
                }
            }
        }

        private void SpawnVisual(ItemData data)
        {
            GameObject source = ResolveHeldModel(data);
            if (source == null)
            {
                Debug.LogWarning($"[HeldItemController] '{data.itemName}' không có model cầm tay.", this);
                return;
            }

            _currentVisual = Instantiate(source, itemHoldPoint);
            _currentVisual.name = $"HeldVisual_{data.itemId}";
            StripPhysicsAndNetwork(_currentVisual);

            string id = data.itemId.ToLowerInvariant();
            if (id.Contains("plant"))
            {
                PosePlantInHand(_currentVisual);
            }
            else if (id.Contains("seed"))
            {
                _currentVisual.transform.localRotation = Quaternion.Euler(8f, 30f, 0f);
                FitHeldSize(_currentVisual, 0.28f);
            }
            else if (id.Contains("formula") || id.Contains("paper"))
            {
                PoseFormulaPaperInHand(_currentVisual, data);
            }
            else
            {
                _currentVisual.transform.localPosition = data.heldPositionOffset;
                _currentVisual.transform.localRotation = Quaternion.Euler(data.heldRotationOffset);
                _currentVisual.transform.localScale = Vector3.one * data.heldScale;
            }

            ApplyLocalHiding();
        }

        private void PosePlantInHand(GameObject visual)
        {
            if (itemHoldPoint == null) return;
            visual.transform.SetParent(itemHoldPoint, false);

            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            visual.transform.localPosition = Vector3.zero;
            float height = Mathf.Max(CombinedBounds(visual).size.y, 0.001f);
            visual.transform.localScale = Vector3.one * (0.28f / height);
            visual.transform.localRotation = Quaternion.Euler(-18f, 28f, 6f);
            visual.transform.localPosition = new Vector3(0.02f, 0.04f, 0.03f);
        }

        private void PoseFormulaPaperInHand(GameObject visual, ItemData data)
        {
            visual.transform.localPosition = data.heldPositionOffset != Vector3.zero
                ? data.heldPositionOffset
                : new Vector3(0.03f, 0.04f, 0.08f);
            visual.transform.localRotation = Quaternion.Euler(
                data.heldRotationOffset != Vector3.zero
                    ? data.heldRotationOffset
                    : new Vector3(70f, -15f, 10f));
            float scale = data.heldScale > 0.05f ? data.heldScale : 0.9f;
            visual.transform.localScale = Vector3.one * scale;
        }

        private static void FitHeldSize(GameObject visual, float targetHeight)
        {
            visual.transform.localScale = Vector3.one;
            visual.transform.localPosition = Vector3.zero;
            Bounds bounds = CombinedBounds(visual);
            float height = Mathf.Max(bounds.size.y, 0.001f);
            float factor = targetHeight / height;
            visual.transform.localScale = Vector3.one * factor;

            bounds = CombinedBounds(visual);
            Transform parent = visual.transform.parent;
            Vector3 bottom = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            Vector3 localBottom = parent.InverseTransformPoint(bottom);
            visual.transform.localPosition += new Vector3(0.03f, 0.05f, 0.05f) - localBottom;
        }

        private static Bounds CombinedBounds(GameObject visual)
        {
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            Bounds bounds = new Bounds(visual.transform.position, Vector3.one * 0.05f);
            bool found = false;
            foreach (Renderer renderer in renderers)
            {
                if (!found)
                {
                    bounds = renderer.bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }
            return bounds;
        }

        private static GameObject _formulaPaperTemplate;

        private static GameObject ResolveHeldModel(ItemData data)
        {
            if (data == null) return null;
            if (data.equipPrefab != null)
                return data.equipPrefab;
            if (data.dropPrefab != null)
                return data.dropPrefab.gameObject;

            string id = data.itemId.ToLowerInvariant();
            if (id.Contains("formula") || id.Contains("paper"))
                return GetOrCreateFormulaPaperTemplate();
            if (id.Contains("plant_aloe"))
                return Resources.Load<GameObject>("Crafting/HeldPlant_Aloe");
            if (id.Contains("plant_herb"))
                return Resources.Load<GameObject>("Crafting/HeldPlant_Herb");
            if (id.Contains("plant_"))
                return Resources.Load<GameObject>("Crafting/HeldPlant_Mint");
            if (id.Contains("seed"))
                return Resources.Load<GameObject>("Crafting/WheatSeed");
            return null;
        }

        private static GameObject GetOrCreateFormulaPaperTemplate()
        {
            if (_formulaPaperTemplate != null)
                return _formulaPaperTemplate;

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "FormulaPaperHeldTemplate";
            Collider col = go.GetComponent<Collider>();
            if (col != null)
                Object.Destroy(col);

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
            Object.DontDestroyOnLoad(go);
            _formulaPaperTemplate = go;
            return _formulaPaperTemplate;
        }

        private void ClearVisual()
        {
            if (_currentVisual != null)
            {
                Destroy(_currentVisual);
                _currentVisual = null;
            }
        }

        private void StripPhysicsAndNetwork(GameObject go)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                Destroy(col);

            var rb = go.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                Destroy(rb);
            }

            foreach (var nb in go.GetComponentsInChildren<NetworkBehaviour>(true))
                Destroy(nb);

            var netObj = go.GetComponent<NetworkObject>();
            if (netObj != null)
                Destroy(netObj);

            SetLayerRecursive(go, LayerMask.NameToLayer("Default"));
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursive(child.gameObject, layer);
        }

        public void ForceRefresh()
        {
            _lastSlotIndex = -99;
            _lastItemId    = null;
            EnsureHoldPoint();
            UpdateHeldVisual();
            ApplyLocalHiding();
        }
    }
}
