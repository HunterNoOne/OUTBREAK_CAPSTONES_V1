using Fusion;
using Outbreak.Inventory;
using Outbreak.Interaction;
using OUTBREAK.Game;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Outbreak.Game
{
    /// <summary>
    /// NV8: three fictional reagents, two visible notes and one shared missing page.
    /// The host owns attempts, sabotage and completion so clients cannot finish locally.
    /// </summary>
    [RequireComponent(typeof(NetworkObject), typeof(GameTaskObject))]
    public sealed class ChemicalMixingStation : NetworkBehaviour, IInteractable
    {
        [SerializeField] private Transform missingPage;
        [SerializeField] private float interactionDistance = 3.5f;
        [SerializeField] private float explosionDamage = 25f;
        [SerializeField] private float retryDelay = 25f;
        [SerializeField] private NetworkObject vaccinePickupPrefab;
        [SerializeField] private string vaccineItemId = "item_vaccine_fever";

        [Networked] public NetworkBool HasMissingPage { get; private set; }
        [Networked] public NetworkBool IsSabotaged { get; private set; }
        [Networked] public NetworkBool IsComplete { get; private set; }
        [Networked] private NetworkBool VaccineAddedToToolbar { get; set; }
        [Networked] public int AttemptsUsed { get; private set; }
        [Networked] private TickTimer RetryTimer { get; set; }
        [Networked] private TickTimer SabotageTimer { get; set; }

        private GameTaskObject _task;
        private PlayerController _localPlayer;
        private PlayerCamera _localCamera;
        private PlayerInteractionDetector _localDetector;
        private ChemicalTaskUI _chemicalTaskUI;
        private bool _isOpen;
        private bool _isFormulaView;
        private bool _previousCameraEnabled;
        private bool _previousDetectorEnabled;
        private CursorLockMode _previousCursorLockState;
        private bool _previousCursorVisible;
        private int _first = -1;
        private int _second = -1;
        private int _third = -1;
        private int _lastSeenAttempts;
        private bool _readFirstPage;
        private bool _readSecondPage;
        private string _feedback = string.Empty;

        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;
        public bool IsCoolingDown => Runner != null && RetryTimer.IsRunning && !RetryTimer.Expired(Runner);

        private void Awake() => _task = GetComponent<GameTaskObject>();

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || !RetryTimer.Expired(Runner)) return;
            if (AttemptsUsed >= 3)
            {
                AttemptsUsed = 0;
                RetryTimer = TickTimer.None;
            }
        }

        public string GetInteractionPrompt(PlayerController player)
        {
            if (IsComplete) return "Mẫu vaccine đã hoàn thành";
            PlayerState state = player != null ? player.GetComponent<PlayerState>() : null;
            if (state != null && state.IsDCA) return "[E] Kiểm tra bàn hóa chất (DCA)";
            return HasMissingPage ? "[E] Pha chế mẫu vaccine" : "[E] Kiểm tra bàn pha chế (Thiếu thành phần thứ 3)";
        }

        public bool CanInteract(PlayerController player)
        {
            if (player == null || IsComplete) return false;
            // Chưa tới giai đoạn của trạm → không cho pha sớm (nếu không, task không bao giờ được tính).
            if (_task != null && !_task.IsTaskActive) return false;
            PlayerState state = player.GetComponent<PlayerState>();
            if (state != null && state.IsNetworkReady && (!state.IsSurvivor && !state.IsDCA || state.IsIncapacitated)) return false;
            return GetStationDistance(player) <= interactionDistance;
        }

        // PlayerInteractionDetector opens the local UI before its network interaction RPC.
        public void OnInteract(PlayerController player) { }
        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }

        public void OpenLocal(PlayerController player)
        {
            if (!CanInteract(player) || !player.HasInputAuthority) return;
            if (!BeginLocalUI(player)) return;
            _first = _second = _third = -1;
            _lastSeenAttempts = AttemptsUsed;
            _feedback = string.Empty;
            _isFormulaView = false;
            _chemicalTaskUI.ShowStation(this);
            InteractionUI.Instance?.Hide();
        }

        public void OpenFormulaLocal(PlayerController player, int pageNumber, Texture2D texture, bool canCollectPage)
        {
            if (player == null || !player.HasInputAuthority || pageNumber < 1 || pageNumber > 3) return;
            if (!BeginLocalUI(player)) return;
            _isFormulaView = true;
            MarkPageRead(pageNumber);
            string instructions = pageNumber == 3
                ? "Phiếu bị thất lạc trong phòng thí nghiệm. Đọc manh mối rồi nhặt phiếu để mở khóa công thức."
                : "Đọc kỹ công thức trước khi sử dụng bàn pha chế. Nhấn Esc hoặc nút đóng để tiếp tục.";
            _chemicalTaskUI.ShowFormula(this, texture, $"PHIẾU CÔNG THỨC {pageNumber}/3", instructions, canCollectPage);
            InteractionUI.Instance?.Hide();
        }

        private bool BeginLocalUI(PlayerController player)
        {
            if (_isOpen || !EnsureChemicalTaskUI()) return false;
            _localPlayer = player;
            _localCamera = player.GetComponent<PlayerCamera>();
            _localDetector = player.GetComponent<PlayerInteractionDetector>();
            _previousCameraEnabled = _localCamera != null && _localCamera.enabled;
            _previousDetectorEnabled = _localDetector != null && _localDetector.enabled;
            _previousCursorLockState = Cursor.lockState;
            _previousCursorVisible = Cursor.visible;
            if (_localCamera != null) _localCamera.enabled = false;
            if (_localDetector != null) _localDetector.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _isOpen = true;
            _chemicalTaskUI.gameObject.SetActive(true);
            return true;
        }

        private bool EnsureChemicalTaskUI()
        {
            if (_chemicalTaskUI != null) return true;
            GameObject prefab = Resources.Load<GameObject>("UI/ChemicalTaskUI");
            if (prefab == null)
            {
                Debug.LogError("[ChemicalMixingStation] Missing Resources/UI/ChemicalTaskUI.prefab. Import the prefab before playing.", this);
                return false;
            }

            GameObject instance = Instantiate(prefab);
            _chemicalTaskUI = instance.GetComponent<ChemicalTaskUI>();
            if (_chemicalTaskUI == null)
            {
                Destroy(instance);
                Debug.LogError("[ChemicalMixingStation] ChemicalTaskUI.prefab has no ChemicalTaskUI component.", this);
                return false;
            }

            instance.SetActive(false);
            return true;
        }

        public void RefreshChemicalUI(ChemicalTaskUI ui)
        {
            if (ui == null || _localPlayer == null) return;

            PlayerState state = _localPlayer.GetComponent<PlayerState>();
            bool isDca = state != null && state.IsDCA;
            bool canSelect = !isDca && HasMissingPage && !IsSabotaged && !IsCoolingDown && !IsComplete;
            bool showRoleAction = isDca ? !IsSabotaged : IsSabotaged && HasMissingPage;
            bool canUseRoleAction = isDca
                ? Runner != null && SabotageTimer.ExpiredOrNotRunning(Runner)
                : showRoleAction;

            string instructions =
                (_readFirstPage
                    ? "Phiếu 1/3: Dùng đủ 3 mẫu A, B, C; mỗi mẫu một lần."
                    : "Phiếu 1/3: Chưa đọc — hãy đọc phiếu 1 trên bàn.") + "\n" +
                (_readSecondPage
                    ? "Phiếu 2/3: Mẫu A phải đứng trước mẫu C."
                    : "Phiếu 2/3: Chưa đọc — hãy đọc phiếu 2 trên bàn.") + "\n" +
                (HasMissingPage
                    ? "Phiếu 3/3: Thứ tự chính xác là A → C → B."
                    : "Phiếu 3/3: Mảnh giấy bị thất lạc tại SECRET LAB.");

            string status;
            if (IsComplete)
            {
                status = VaccineAddedToToolbar
                    ? "Đã chế tạo vaccine và thêm vào thanh công cụ."
                    : "Vaccine đã hoàn thành. Kiểm tra vật phẩm rơi cạnh bàn pha chế.";
            }
            else if (isDca)
                status = IsSabotaged ? "Thiết bị đã bị gây nhiễu." : "DCA có thể gây nhiễu thiết bị.";
            else if (IsSabotaged)
                status = "Cảnh báo: nhãn thiết bị đã bị tráo. Hãy khôi phục trước khi pha.";
            else if (IsCoolingDown)
                status = "Phản ứng thất bại. Chờ thiết bị ổn định để thử lại.";
            else if (!HasMissingPage)
                status = "Chưa thể pha chế: cần tìm và đọc phiếu 3/3.";
            else if (!string.IsNullOrEmpty(_feedback))
                status = _feedback;
            else
                status = $"Lượt thử còn lại: {Mathf.Max(0, 3 - AttemptsUsed)}";

            string sequence = $"Thứ tự đã chọn: {Symbol(_first)} → {Symbol(_second)} → {Symbol(_third)}";
            string roleActionText = isDca ? "GÂY NHIỄU THIẾT BỊ" : "KHÔI PHỤC NHÃN THIẾT BỊ";
            ui.RefreshStation(instructions, status, sequence, canSelect, canSelect && _third >= 0,
                showRoleAction, canUseRoleAction, roleActionText);
        }

        public void SelectReagent(int symbol)
        {
            if (!_isOpen || _isFormulaView || symbol < 0 || symbol > 2) return;
            if (_first == symbol || _second == symbol || _third == symbol) return;
            if (_first < 0) _first = symbol;
            else if (_second < 0) _second = symbol;
            else if (_third < 0) _third = symbol;
            RefreshChemicalUI(_chemicalTaskUI);
        }

        public void ClearSelection()
        {
            if (!_isOpen || _isFormulaView) return;
            _first = _second = _third = -1;
            _feedback = string.Empty;
            RefreshChemicalUI(_chemicalTaskUI);
        }

        public void SubmitMix()
        {
            if (!_isOpen || _isFormulaView || _localPlayer == null || _third < 0) return;
            RequestMix(_localPlayer, _first, _second, _third);
            _first = _second = _third = -1;
            _feedback = "Đã gửi mẫu tới máy phân tích.";
            RefreshChemicalUI(_chemicalTaskUI);
        }

        public void UseRoleAction()
        {
            if (!_isOpen || _isFormulaView || _localPlayer == null) return;
            PlayerState state = _localPlayer.GetComponent<PlayerState>();
            if (state != null && state.IsDCA)
                RequestSabotage(_localPlayer);
            else
                RequestClearSabotage(_localPlayer);
        }

        public void CollectMissingPage()
        {
            if (!_isOpen || !_isFormulaView || _localPlayer == null) return;
            RequestMissingPage(_localPlayer);
            CloseLocal();
        }

        public void RequestMissingPage(PlayerController player)
        {
            if (player == null || player.Object == null) return;
            RPC_RequestMissingPage(player.Object.Id);
        }

        public void MarkPageRead(int number)
        {
            if (number == 1) _readFirstPage = true;
            if (number == 2) _readSecondPage = true;
        }

        public void RequestMix(PlayerController player, int first, int second, int third)
        {
            if (player == null || player.Object == null) return;
            RPC_RequestMix(player.Object.Id, first, second, third);
        }

        public void RequestSabotage(PlayerController player)
        {
            if (player == null || player.Object == null) return;
            RPC_RequestSabotage(player.Object.Id);
        }

        public void RequestClearSabotage(PlayerController player)
        {
            if (player == null || player.Object == null) return;
            RPC_RequestClearSabotage(player.Object.Id);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestMissingPage(NetworkId playerId, RpcInfo info = default)
        {
            if (HasMissingPage || !TryPlayer(playerId, info, out PlayerController player)) return;
            if (missingPage == null || Vector3.Distance(player.transform.position, missingPage.position) > 3.5f) return;
            HasMissingPage = true;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestMix(NetworkId playerId, int first, int second, int third, RpcInfo info = default)
        {
            if (IsComplete || !HasMissingPage || IsSabotaged || IsCoolingDown) return;
            if (!TryPlayer(playerId, info, out PlayerController player) || !InStationRange(player)) return;
            if (_task != null && !_task.IsTaskActive) return;
            PlayerState state = player.GetComponent<PlayerState>();
            if (state == null || !state.IsSurvivor) return;
            if (first < 0 || first > 2 || second < 0 || second > 2 || third < 0 || third > 2) return;
            if (first == second || first == third || second == third) return;

            // The missing page gives this order. The substances are fictional game symbols.
            if (first == 0 && second == 2 && third == 1)
            {
                IsComplete = true;
                InventoryManager inventory = player.Inventory;
                bool addedToToolbar = inventory != null
                    && inventory.AddItemToToolbarAndSelect(vaccineItemId);
                VaccineAddedToToolbar = addedToToolbar;
                if (!addedToToolbar && vaccinePickupPrefab != null)
                    Runner.Spawn(vaccinePickupPrefab, GetStationTop() + Vector3.up * 0.2f, Quaternion.identity);
                if (!addedToToolbar && vaccinePickupPrefab == null)
                    Debug.LogError("[ChemicalMixingStation] Vaccine could not be added to the toolbar and no pickup prefab is assigned.", this);
                _task?.ReportComplete();
                return;
            }

            AttemptsUsed++;
            if (AttemptsUsed < 3) return;
            RetryTimer = TickTimer.CreateFromSeconds(Runner, retryDelay);
            state.ApplyDamageAndDisease(explosionDamage, DiseaseType.None);
            player.ApplyStun(2f);
            RPC_Explosion();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestSabotage(NetworkId playerId, RpcInfo info = default)
        {
            if (IsComplete || IsSabotaged || !TryPlayer(playerId, info, out PlayerController player) || !InStationRange(player)) return;
            PlayerState state = player.GetComponent<PlayerState>();
            if (state == null || !state.IsDCA || Runner == null || !SabotageTimer.ExpiredOrNotRunning(Runner)) return;
            IsSabotaged = true;
            SabotageTimer = TickTimer.CreateFromSeconds(Runner, 45f);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestClearSabotage(NetworkId playerId, RpcInfo info = default)
        {
            if (!IsSabotaged || !HasMissingPage || !TryPlayer(playerId, info, out PlayerController player) || !InStationRange(player)) return;
            PlayerState state = player.GetComponent<PlayerState>();
            if (state != null && state.IsSurvivor) IsSabotaged = false;
        }

        private bool TryPlayer(NetworkId id, RpcInfo info, out PlayerController player)
        {
            player = null;
            if (Runner == null || !Runner.TryFindObject(id, out NetworkObject obj)) return false;
            if (obj.InputAuthority != info.Source && !(info.Source == PlayerRef.None && Runner.IsServer && obj.InputAuthority == Runner.LocalPlayer)) return false;
            player = obj.GetComponent<PlayerController>();
            PlayerState state = obj.GetComponent<PlayerState>();
            return player != null && state != null && state.IsNetworkReady && !state.IsIncapacitated && (state.IsSurvivor || state.IsDCA);
        }

        private bool InStationRange(PlayerController player) => GetStationDistance(player) <= interactionDistance + 0.5f;

        private float GetStationDistance(PlayerController player)
        {
            float distance = Vector3.Distance(player.transform.position, transform.position);
            foreach (BoxCollider collider in GetComponents<BoxCollider>())
                if (collider.enabled) distance = Mathf.Min(distance, Vector3.Distance(player.transform.position, collider.ClosestPoint(player.transform.position)));
            return distance;
        }

        private Vector3 GetStationTop()
        {
            Transform table = transform.Find("Lab table");
            if (table == null) return transform.position + Vector3.up * 1.5f;
            Renderer[] renderers = table.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return transform.position + Vector3.up * 1.5f;
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_Explosion()
        {
            var burst = new GameObject("NV8_ChemicalBurst");
            burst.transform.position = GetStationTop() + Vector3.up * 0.2f;
            ParticleSystem ps = burst.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.7f;
            main.startLifetime = 0.8f;
            main.startSpeed = 2.5f;
            main.startSize = 0.22f;
            main.startColor = new Color(0.3f, 1f, 0.55f, 0.8f);
            main.loop = false;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });
            ps.Play();
            Destroy(burst, 2f);
        }

        private void Update()
        {
            if (!_isOpen) return;
            PlayerState state = _localPlayer != null ? _localPlayer.GetComponent<PlayerState>() : null;
            if (_localPlayer == null || state == null || state.IsIncapacitated || IsComplete
                || GetStationDistance(_localPlayer) > interactionDistance + 0.5f
                || Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                CloseLocal();
        }

        public override void Render()
        {
            if (!_isOpen) return;
            if (AttemptsUsed > _lastSeenAttempts)
            {
                _feedback = AttemptsUsed >= 3
                    ? "Hóa chất phát nổ! Survivor bị thương. Thiết bị cần ổn định trước khi thử lại."
                    : $"Pha sai. Còn {3 - AttemptsUsed} lần thử.";
            }
            _lastSeenAttempts = AttemptsUsed;
            if (!_isFormulaView) RefreshChemicalUI(_chemicalTaskUI);
        }

        public void CloseLocal()
        {
            if (!_isOpen) return;
            _isOpen = false;
            _isFormulaView = false;
            if (_localCamera != null) _localCamera.enabled = _previousCameraEnabled;
            if (_localDetector != null) _localDetector.enabled = _previousDetectorEnabled;
            Cursor.lockState = _previousCursorLockState;
            Cursor.visible = _previousCursorVisible;
            _localPlayer = null;
            if (_chemicalTaskUI != null) _chemicalTaskUI.gameObject.SetActive(false);
        }

        private void OnDisable() => CloseLocal();

        private static string Symbol(int value) => value < 0 ? "_" : ((char)('A' + value)).ToString();
    }
}
