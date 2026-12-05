using Fusion;
using UnityEngine;
using Outbreak.Interaction;
using Outbreak.Game;
using OUTBREAK.Game;
using Outbreak.Infected;

namespace Outbreak.WireTask
{
    [RequireComponent(typeof(GameTaskObject))]
    public class EBoxInteraction : MonoBehaviour, IInteractable, ILocalClientInteractable
    {
        [Header("Wire Task UI")]
        [Tooltip("Kéo WireTaskUI component (trên WireCanvas) vào đây")]
        [SerializeField] private WireTaskUI wireTaskUI;
        [SerializeField] private NetworkSessionMutex sessionMutex;

        [Header("Interaction Settings")]
        [Tooltip("Prompt hiển thị khi người chơi đến gần E-Box")]
        [SerializeField] private string customPrompt = "Rewire Electrical Box";

        [Tooltip("Khoảng cách tối đa để tương tác (metre)")]
        [SerializeField] private float interactionDistance = 3.0f;

        [Header("Cảnh báo hộp bị phá")]
        [Tooltip("Tuỳ chọn: Light đỏ để hắt sáng khi hộp bị phá. Để trống thì chỉ có bóng đèn đỏ tự tạo.")]
        [SerializeField] private Light warningLight;
        [SerializeField] private Color warningColor = new Color(1f, 0.08f, 0.04f, 1f);
        [Tooltip("Đường kính bóng đèn chớp (metre)")]
        [SerializeField, Min(0.01f)] private float warningBulbSize = 0.12f;
        [Tooltip("Số lần chớp mỗi giây")]
        [SerializeField, Min(0.1f)] private float warningBlinkRate = 4f;

        public const float CutHoldSeconds = InfectedSabotage.Duration;

        public InteractType InteractionType
        {
            get
            {
                PlayerState local = PlayerState.FindLocalPlayer();
                return local != null && local.IsInfected ? InteractType.Hold : InteractType.Instant;
            }
        }

        public float HoldDuration => CutHoldSeconds;

        public bool IsFixed => _taskDone;
        public event System.Action<EBoxInteraction, bool> OnEBoxFixedStateChanged;

        private GameTaskObject _taskObj;
        private bool           _taskDone = false;
        private bool           _beingWorked;
        private float          _cutReadyAt;
        private bool           _sabotaged;
        private GameObject     _warningBulb;
        private float          _warningLightIntensity;
        private bool           _hasLocalSession;
        private PlayerRef      _sessionPlayerRef = PlayerRef.None;

        public bool IsSabotaged => _sabotaged;

        private void Awake()
        {
            _taskObj = GetComponent<GameTaskObject>();
            if (sessionMutex == null)
                sessionMutex = GetComponent<NetworkSessionMutex>();
            if (GetComponent<WireTaskManager>() == null)
            {
                gameObject.AddComponent<WireTaskManager>();
            }

            if (warningLight != null)
            {
                _warningLightIntensity = warningLight.intensity;
                warningLight.enabled = false;
            }
        }

        private void OnEnable()
        {
            if (sessionMutex != null)
                sessionMutex.OnLocalSessionLost += HandleLocalSessionLost;
        }

        private void OnDisable()
        {
            if (sessionMutex != null)
                sessionMutex.OnLocalSessionLost -= HandleLocalSessionLost;
            ReleaseLocalSession();
        }

        private void OnDestroy()
        {
            if (sessionMutex != null)
                sessionMutex.OnLocalSessionLost -= HandleLocalSessionLost;
            ReleaseLocalSession();
        }

        public void SetFixedState(bool isFixed)
        {
            if (_taskDone == isFixed) return;
            _taskDone = isFixed;
            OnEBoxFixedStateChanged?.Invoke(this, _taskDone);
        }

        public void SabotageEBox()
        {
            sessionMutex?.ForceRelease();
            SetFixedState(false);
            var myManager = GetComponent<WireTaskManager>();
            if (myManager != null)
            {
                myManager.ResetTask();
            }
            Debug.Log($"<color=#FF5555>[EBoxInteraction] {gameObject.name} đã bị phá hoại!</color>");
        }

        private void Update()
        {
            if (!_sabotaged) return;

            // Chớp kiểu chập điện: nhịp đều + thỉnh thoảng giật tắt ngẫu nhiên
            float t = Time.time * warningBlinkRate;
            bool on = Mathf.Repeat(t, 1f) < 0.55f && Mathf.PerlinNoise(t * 0.7f, 0.37f) > 0.25f;
            if (_warningBulb != null && _warningBulb.activeSelf != on)
                _warningBulb.SetActive(on);
            if (warningLight != null)
            {
                warningLight.enabled = true;
                warningLight.intensity = on ? _warningLightIntensity : _warningLightIntensity * 0.05f;
            }
        }

        // ── IInteractable ─────────────────────────────────────────────────

        public string GetInteractionPrompt(PlayerController player)
        {
            PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out NetworkObject actor, out _, out _);
            if (state != null && state.IsInfected)
            {
                if (!IsListedThisMatch()) return string.Empty;
                if (_sabotaged) return "E-Box sabotaged — awaiting repair";
                if (Time.time < _cutReadyAt)
                    return $"Cut ability cooling down ({Mathf.CeilToInt(_cutReadyAt - Time.time)}s)";
                InfectedSabotage sabotage = actor != null ? actor.GetComponent<InfectedSabotage>() : null;
                if (sabotage != null && sabotage.IsSabotagingTask(_taskObj))
                    return $"Sabotaging... hit {sabotage.CurrentSwing}/{InfectedSabotage.SwingCount} — release [E] to cancel";
                // Chưa đủ gần (ngoài sải tay) → chưa hiện nút phá
                if (actor != null && !InfectedSabotage.IsWithinReach(actor.transform, this))
                    return string.Empty;
                return $"Hold [E] Sabotage E-Box ({InfectedSabotage.SwingCount} hits)";
            }

            if (!_taskDone && sessionMutex != null && sessionMutex.IsOccupiedByOther(ResolvePlayerRef(player)))
                return NetworkSessionMutex.BusyPromptText;

            if (_sabotaged)
                return "[E] Repair Sabotaged E-Box";

            if (_taskDone || (_taskObj != null && _taskObj.IsCompleted))
                return "E-Box Repaired [OK]";

            return $"[E] {customPrompt}";
        }

        public bool CanInteract(PlayerController player)
        {
            if (!PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out NetworkObject actor, out bool stunned, out Vector3 position))
                return false;

            if (state != null && state.IsInfected)
            {
                // Infected phải áp sát trong sải tay mới phá được
                Transform body = actor != null ? actor.transform : null;
                if (body != null ? !InfectedSabotage.IsWithinReach(body, this) : GetDistanceTo(position) > interactionDistance)
                    return false;
                if (state.IsIncapacitated || stunned) return false;
                if (_sabotaged || !IsListedThisMatch()) return false;
                return Time.time >= _cutReadyAt;
            }

            if (GetDistanceTo(position) > interactionDistance) return false;
            if (_taskDone) return false;

            if (sessionMutex != null && sessionMutex.IsOccupiedByOther(ResolvePlayerRef(player)))
                return false;

            // Chỉ Survivor và DCA mới được tương tác.
            if (state != null && state.IsNetworkReady)
            {
                if (!state.IsSurvivor && !state.IsDCA)
                    return false;
            }

            return true;
        }

        // ── ILocalClientInteractable ─────────────────────────────────────
        public void OnLocalInteract(PlayerController player)
        {
            OnInteract(player);
        }

        public void OnInteract(PlayerController player)
        {
            if (!CanInteract(player)) return;

            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out NetworkObject actor, out _, out _)
                && state != null && state.IsInfected && actor != null && actor.IsValid)
            {
                sessionMutex?.ForceRelease();
                if (TaskManager.Instance != null)
                    TaskManager.Instance.RequestEBoxCut(_taskObj, actor);
                else
                    ApplyCutLocal();
                return;
            }

            if (sessionMutex == null)
            {
                OpenWireTaskDirect(player);
                return;
            }

            if (sessionMutex.IsPendingAcquire) return;

            PlayerRef localPlayer = ResolvePlayerRef(player);
            sessionMutex.RequestAcquire(localPlayer, granted =>
            {
                if (!granted)
                {
                    Outbreak.UI.ItemToastNotificationUI.ShowNotification(NetworkSessionMutex.BusyPromptText, Color.yellow);
                    return;
                }

                if (this == null || !isActiveAndEnabled)
                {
                    sessionMutex.Release(localPlayer);
                    return;
                }

                _hasLocalSession = true;
                _sessionPlayerRef = localPlayer;

                if (!OpenWireTaskDirect(player))
                {
                    ReleaseLocalSession();
                }
            });
        }

        private bool OpenWireTaskDirect(PlayerController player)
        {
            if (wireTaskUI == null)
            {
                wireTaskUI = Object.FindFirstObjectByType<WireTaskUI>(FindObjectsInactive.Include);
            }

            if (wireTaskUI == null)
            {
                Debug.LogError("[EBoxInteraction] Không tìm thấy WireTaskUI trong scene! " +
                               "Hãy gán WireTaskUI vào Inspector hoặc đảm bảo WireCanvas có trong scene.");
                return false;
            }

            wireTaskUI.OpenWireTask(player, this, OnWireTaskCompleted);
            Debug.Log($"[EBoxInteraction] Đã mở WireCanvas độc lập cho {gameObject.name}.");
            return true;
        }

        public void OnHoldProgress(PlayerController player, float progress) { /* Instant — không dùng */ }

        public void OnCancelInteract(PlayerController player)
        {
            InfectedSabotage sabotage = GetNetworkSabotage(player);
            if (sabotage != null && sabotage.IsSabotaging)
                sabotage.RequestCancel();
        }

        // ── Infected đập phá (tiến độ do Host đếm trong InfectedSabotage) ─

        /// <summary>InfectedSabotage của Infected đang tương tác, null khi offline / không phải Infected.</summary>
        public InfectedSabotage GetNetworkSabotage(PlayerController player)
        {
            if (TaskManager.Instance == null || TaskManager.Instance.Object == null || !TaskManager.Instance.Object.IsValid)
                return null;
            if (!PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out NetworkObject actor, out _, out _))
                return null;
            if (state == null || !state.IsInfected || actor == null || !actor.IsValid) return null;

            InfectedSabotage sabotage = actor.GetComponent<InfectedSabotage>();
            return sabotage != null && sabotage.Object != null && sabotage.Object.IsValid ? sabotage : null;
        }

        public void BeginSabotage(InfectedSabotage sabotage)
        {
            if (_taskObj == null)
                _taskObj = GetComponent<GameTaskObject>();
            sabotage?.RequestBegin(_taskObj);
        }

        public float SabotageProgress(InfectedSabotage sabotage)
        {
            return sabotage != null && sabotage.IsSabotagingTask(_taskObj) ? sabotage.Progress : 0f;
        }

        // ── Callback khi nhiệm vụ nối dây hoàn thành ─────────────────────

        public void NotifyWireSession(bool open)
        {
            if (!open)
                ReleaseLocalSession();

            if (_taskObj == null)
                _taskObj = GetComponent<GameTaskObject>();
            if (TaskManager.Instance != null)
                TaskManager.Instance.NotifyWireSession(_taskObj, open);
            else
                _beingWorked = open;
        }

        public void SetBeingWorked(bool open)
        {
            _beingWorked = open;
        }

        public void ApplyCutLocal()
        {
            sessionMutex?.ForceRelease();
            SetFixedState(false);
            SetSabotaged(true);
            _cutReadyAt = Time.time + TaskManager.EBoxCutCooldown;
            _beingWorked = false;

            var myManager = GetComponent<WireTaskManager>();
            if (myManager != null)
            {
                myManager.ResetTask();
            }

            if (wireTaskUI == null)
                wireTaskUI = FindFirstObjectByType<WireTaskUI>(FindObjectsInactive.Include);

            if (wireTaskUI != null && wireTaskUI.IsOpen && wireTaskUI.ActiveBox == this)
                wireTaskUI.AbortFromSabotage();
            else if (WireTaskManager.Instance != null && (wireTaskUI == null || !wireTaskUI.IsOpen))
                WireTaskManager.Instance.ResetTask();
        }

        private bool IsListedThisMatch()
        {
            if (_taskObj == null || TaskManager.Instance == null) return true;
            return _taskObj.IsTaskActive || _taskObj.IsCompleted || _beingWorked;
        }

        /// <summary>Bật / tắt trạng thái bị phá (đèn chớp + bảng nối dây rối). Host đồng bộ qua TaskManager.</summary>
        public void SetSabotaged(bool sabotaged)
        {
            if (_sabotaged == sabotaged) return;
            _sabotaged = sabotaged;

            if (sabotaged && _warningBulb == null)
                _warningBulb = CreateWarningBulb();
            if (!sabotaged && _warningBulb != null)
                _warningBulb.SetActive(false);
            if (!sabotaged && warningLight != null)
            {
                warningLight.intensity = _warningLightIntensity;
                warningLight.enabled = false;
            }
        }

        private GameObject CreateWarningBulb()
        {
            GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "SabotageWarningBulb";
            bulb.layer = 2; // Ignore Raycast — không chặn tia tương tác
            Object.Destroy(bulb.GetComponent<Collider>());

            Renderer renderer = bulb.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sharedMaterial = InfectedAbilityVisuals.CreateMaterial(warningColor);

            // Đặt trên nóc hộp, theo bounds của các collider
            Bounds bounds = new Bounds(transform.position, Vector3.zero);
            bool hasBounds = false;
            foreach (Collider c in GetComponentsInChildren<Collider>())
            {
                if (c == null || !c.enabled) continue;
                if (!hasBounds) { bounds = c.bounds; hasBounds = true; }
                else bounds.Encapsulate(c.bounds);
            }

            bulb.transform.SetParent(transform, worldPositionStays: false);
            bulb.transform.position = bounds.center + Vector3.up * (bounds.extents.y + warningBulbSize * 0.6f);
            Vector3 parentScale = transform.lossyScale;
            bulb.transform.localScale = new Vector3(
                warningBulbSize / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                warningBulbSize / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)),
                warningBulbSize / Mathf.Max(0.0001f, Mathf.Abs(parentScale.z)));
            return bulb;
        }

        private void OnWireTaskCompleted()
        {
            ReleaseLocalSession();
            if (_taskDone) return;
            _taskDone = true;
            OnEBoxFixedStateChanged?.Invoke(this, true);
            SetSabotaged(false);

            // Báo cáo hoàn thành nhiệm vụ — GameTaskObject.ReportComplete() xử lý
            _taskObj?.ReportComplete();

            Debug.Log("[EBoxInteraction] Nhiệm vụ nối dây hoàn thành! Đã gọi ReportComplete.");
        }

        // ── Helper ────────────────────────────────────────────────────────

        public bool IsWithinRange(Vector3 position, float maxDistance)
        {
            return GetDistanceTo(position) <= maxDistance;
        }

        private PlayerRef ResolvePlayerRef(PlayerController player)
        {
            if (player != null && player.Object != null && player.Object.IsValid)
                return player.Object.InputAuthority;

            if (sessionMutex != null && sessionMutex.IsNetworkReady && sessionMutex.Runner != null)
                return sessionMutex.Runner.LocalPlayer;

            return PlayerRef.None;
        }

        private void HandleLocalSessionLost()
        {
            _hasLocalSession = false;
            _sessionPlayerRef = PlayerRef.None;

            if (wireTaskUI == null)
                wireTaskUI = FindFirstObjectByType<WireTaskUI>(FindObjectsInactive.Include);

            if (wireTaskUI != null && wireTaskUI.IsOpen && wireTaskUI.ActiveBox == this)
                wireTaskUI.CloseWireTask();
        }

        private void ReleaseLocalSession()
        {
            if (!_hasLocalSession) return;
            _hasLocalSession = false;

            PlayerRef playerRef = _sessionPlayerRef;
            _sessionPlayerRef = PlayerRef.None;
            sessionMutex?.Release(playerRef);
        }

        private float GetDistanceTo(Vector3 playerPos)
        {

            // Dùng collider gần nhất nếu có (giống GeneratorInteractable.CanInteract)
            Collider[] colliders = GetComponentsInChildren<Collider>();
            float minDist = Vector3.Distance(transform.position, playerPos);

            foreach (var c in colliders)
            {
                if (c != null && c.enabled)
                {
                    Vector3 closest = c.ClosestPoint(playerPos);
                    float d = Vector3.Distance(closest, playerPos);
                    if (d < minDist) minDist = d;
                }
            }

            return minDist;
        }
    }
}
