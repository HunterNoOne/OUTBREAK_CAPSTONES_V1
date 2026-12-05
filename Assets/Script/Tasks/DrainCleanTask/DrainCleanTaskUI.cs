using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using OUTBREAK.Game;
using Outbreak.Game.Workflow;
using Outbreak.UI;

namespace Outbreak.DrainCleanTask
{
    /// <summary>
    /// Gắn lên GameObject "DrainCleanCanvas".
    /// Điều khiển toàn bộ logic giao diện nhiệm vụ Dọn Cống Thoát Khí:
    ///   - Người chơi bấm vào LabDrain (nắp cống) trước -> nắp thay đổi position / kích hoạt Animator.
    ///   - InsideDrain lộ ra các rác bên trong (scraped paper, broken syringes,...).
    ///   - Người chơi bấm vào từng miếng rác -> miếng rác đó biến mất 1 phần (không mất cả InsideDrain).
    ///   - Kèm hiệu ứng khói và âm thanh khi dọn từng rác.
    ///   - Khi dọn hết tất cả rác -> Hoàn thành nhiệm vụ và đóng Canvas.
    /// </summary>
    public class DrainCleanTaskUI : MonoBehaviour, ITaskMinigame
    {
        // ── Inspector References ──────────────────────────────────────────
        [Header("Main Panels")]
        [Tooltip("Panel chính chứa toàn bộ giao diện cống thoát khí")]
        [SerializeField] private GameObject drainCleanPanel;

        [Tooltip("Nút đóng / thoát khỏi nhiệm vụ")]
        [SerializeField] private Button closeButton;

        [Header("LabDrain (Nắp Cống Thoát Khí)")]
        [Tooltip("Nút bấm vào nắp cống LabDrain để mở")]
        [SerializeField] private Button labDrainButton;

        [Tooltip("RectTransform của LabDrain để thay đổi Position khi mở")]
        [SerializeField] private RectTransform labDrainTransform;

        [Tooltip("Animator gắn trên LabDrain (nếu có để chạy Animation mở)")]
        [SerializeField] private Animator labDrainAnimator;

        [Tooltip("Tên trigger Animation mở nắp cống")]
        [SerializeField] private string openAnimTrigger = "Open";

        [Tooltip("Độ dời vị trí (offset) của nắp cống khi mở ra")]
        [SerializeField] private Vector2 lidOpenOffset = new Vector2(0f, 220f);

        [Tooltip("Thời gian trượt nắp cống (giây)")]
        [SerializeField] private float lidMoveDuration = 0.35f;

        [Header("InsideDrain & Trash Container")]
        [Tooltip("GameObject InsideDrain (chỗ trống chứa rác)")]
        [SerializeField] private GameObject insideDrain;

        [Tooltip("Transform chứa các rác (scraped paper, broken syringes, etc.)")]
        [SerializeField] private Transform trashContainer;

        [Tooltip("Danh sách các đối tượng rác DrainTrashItem (nếu để trống script tự tìm)")]
        [SerializeField] private List<DrainTrashItem> trashItems = new List<DrainTrashItem>();

        [Header("Smoke Effects (Hiệu ứng khói)")]
        [Tooltip("ParticleSystem khói trên Canvas hoặc trong Scene phát ra khi dọn rác")]
        [SerializeField] private ParticleSystem smokeParticleSystem;

        [Tooltip("GameObject / Image hiệu ứng khói trên UI (tùy chọn)")]
        [SerializeField] private GameObject smokeUIEffect;

        [Tooltip("Thời gian hiển thị hiệu ứng khói UI (giây)")]
        [SerializeField] private float smokeDuration = 0.5f;

        [Header("Text & Progress Visuals")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI instructionText;
        [SerializeField] private TextMeshProUGUI trashRemainingText;

        [Header("Completed Panel")]
        [Tooltip("Panel hiện lên khi đã dọn sạch toàn bộ rác")]
        [SerializeField] private GameObject completedPanel;
        [SerializeField] private TextMeshProUGUI completedText;
        [SerializeField] private float completedDisplayDuration = 1.8f;

        [Header("Audio (Tùy chọn)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip openLidClip;
        [SerializeField] private AudioClip cleanTrashClip;
        [SerializeField] private AudioClip completedClip;

        // ── Runtime State ─────────────────────────────────────────────────
        private PlayerController _player;
        private Action _onCompletedCallback;

        private bool _isOpen = false;
        private bool _isCompleted = false;
        private bool _isLidOpened = false;

        private Vector2 _lidInitialPosition;
        private Coroutine _lidMoveCoroutine;
        private Coroutine _smokeCoroutine;
        private int _totalTrashCount = 0;
        private int _cleanedTrashCount = 0;

        // ── ITaskMinigame State ───────────────────────────────────────────
        public bool IsOpen => _isOpen;
        public string MinigameId => "DrainCleanTask";

        private Action _onClosedCallback;
        private Action<MinigameResult> _minigameResultCallback;
        private ThreatSensor _threatSensor;

        // ──────────────────────────────────────────────────────────────────

        private void Awake()
        {
            AutoAssignReferences();

            // DrainCleanCanvas mặc định ban đầu ẩn
            gameObject.SetActive(false);

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(CloseDrainCleanTask);
            }

            if (labDrainButton != null)
            {
                labDrainButton.onClick.AddListener(OnLabDrainClicked);
            }

            if (labDrainTransform != null)
            {
                _lidInitialPosition = labDrainTransform.anchoredPosition;
            }
        }

        private void OnDisable()
        {
            if (_isOpen)
            {
                CloseDrainCleanTask();
            }
            EscapeInputCoordinator.UnregisterBlocker(this);
            PlayerInputLockScope.ForceUnlockPlayer(_player);
        }

        private void OnDestroy()
        {
            EscapeInputCoordinator.UnregisterBlocker(this);
            PlayerInputLockScope.ForceUnlockPlayer(_player);
        }

        private void AutoAssignReferences()
        {
            if (drainCleanPanel == null)
            {
                var p = transform.Find("DrainCleanPanel");
                if (p != null) drainCleanPanel = p.gameObject;
                else if (transform.childCount > 0) drainCleanPanel = transform.GetChild(0).gameObject;
            }

            Transform root = drainCleanPanel != null ? drainCleanPanel.transform : transform;

            if (closeButton == null)
            {
                closeButton = root.Find("Btn_Close")?.GetComponent<Button>() ?? root.GetComponentInChildren<Button>(true);
            }

            if (insideDrain == null)
            {
                insideDrain = root.Find("InsideDrain")?.gameObject;
            }

            if (labDrainButton == null)
            {
                labDrainButton = root.Find("LabDrain")?.GetComponent<Button>();
            }

            if (labDrainTransform == null && labDrainButton != null)
            {
                labDrainTransform = labDrainButton.GetComponent<RectTransform>();
            }

            if (labDrainAnimator == null && labDrainButton != null)
            {
                labDrainAnimator = labDrainButton.GetComponent<Animator>();
            }

            if (trashContainer == null && insideDrain != null)
            {
                var tc = insideDrain.transform.Find("TrashContainer");
                trashContainer = tc != null ? tc : insideDrain.transform;
            }

            if (completedPanel == null)
            {
                completedPanel = root.Find("CompletedPanel")?.gameObject;
            }
        }

        private void Update()
        {
            if (!_isOpen) return;

            CheckEscapeKey();
        }

        // ── Public API & ITaskMinigame Implementation ─────────────────────

        /// <summary>
        /// Mở DrainCleanCanvas khi người chơi bấm E tại LAB3_Drain.
        /// </summary>
        public void OpenDrainCleanTask(PlayerController player, Action onCompleted, Action onClosed = null)
        {
            AutoAssignReferences();

            _player = player;
            _onCompletedCallback = onCompleted;
            _onClosedCallback = onClosed;
            _isOpen = true;
            EscapeInputCoordinator.RegisterBlocker(this);
            _player?.GetComponent<OUTBREAK.Game.PlayerState>()?.SetRepairingMachine(true);
            _isCompleted = false;
            _isLidOpened = false;

            if (_threatSensor == null)
            {
                _threatSensor = GetComponent<ThreatSensor>();
                if (_threatSensor == null)
                    _threatSensor = gameObject.AddComponent<ThreatSensor>();
                _threatSensor.OnThreatDetected -= HandleThreatDetected;
                _threatSensor.OnThreatDetected += HandleThreatDetected;
            }
            _threatSensor.StartMonitoring(player);

            // Bật Canvas
            gameObject.SetActive(true);
            Canvas c = GetComponent<Canvas>();
            if (c != null) c.enabled = true;

            if (drainCleanPanel != null)
                drainCleanPanel.SetActive(true);

            if (completedPanel != null)
                completedPanel.SetActive(false);

            if (insideDrain != null)
                insideDrain.SetActive(true);

            // Đặt lại vị trí ban đầu của nắp cống LabDrain
            if (labDrainTransform != null)
            {
                if (_lidInitialPosition == Vector2.zero && labDrainTransform.anchoredPosition != Vector2.zero)
                    _lidInitialPosition = labDrainTransform.anchoredPosition;

                labDrainTransform.anchoredPosition = _lidInitialPosition;
            }

            // Kích hoạt nút nắp cống
            if (labDrainButton != null)
            {
                labDrainButton.interactable = true;
            }

            // Tìm và khởi tạo các miếng rác bên trong InsideDrain
            SetupTrashItems();

            // Khóa rác lại, yêu cầu mở nắp trước
            SetTrashInteractable(false);

            // Cập nhật text hướng dẫn ban đầu
            UpdateUI();

            // Khóa di chuyển nhân vật và camera
            SetPlayerInputLocked(true);

            Debug.Log("[DrainCleanTaskUI] DrainCleanCanvas đã mở 100%.");
        }

        public void OpenDrainCleanTask(PlayerController player, Action onCompleted)
        {
            OpenDrainCleanTask(player, onCompleted, null);
        }

        public void StartMinigame(PlayerController player, object contextData, Action<MinigameResult> onFinished)
        {
            _minigameResultCallback = onFinished;
            OpenDrainCleanTask(player, () =>
            {
                var cb = _minigameResultCallback;
                _minigameResultCallback = null;
                cb?.Invoke(MinigameResult.Success);
            }, () =>
            {
                if (!_isCompleted)
                {
                    var cb = _minigameResultCallback;
                    _minigameResultCallback = null;
                    cb?.Invoke(MinigameResult.Cancelled);
                }
            });
        }

        public void AbortMinigame(string reason = "", bool playAlarmSound = false)
        {
            if (!_isOpen) return;
            Debug.LogWarning($"[DrainCleanTaskUI] Buộc dừng Minigame: {reason}");
            var cb = _minigameResultCallback;
            _minigameResultCallback = null;
            cb?.Invoke(MinigameResult.AbortedThreat);
            CloseDrainCleanTask();
        }

        private void HandleThreatDetected(string reason)
        {
            AbortMinigame(reason, true);
        }

        /// <summary>
        /// Đóng DrainCleanCanvas và trả lại điều khiển cho nhân vật.
        /// </summary>
        public void CloseDrainCleanTask()
        {
            if (!_isOpen) return;
            _player?.GetComponent<OUTBREAK.Game.PlayerState>()?.SetRepairingMachine(false);
            _isOpen = false;
            EscapeInputCoordinator.UnregisterBlocker(this);

            if (_threatSensor != null)
                _threatSensor.StopMonitoring();

            // Mở lại điều khiển và camera nhân vật
            SetPlayerInputLocked(false);
            PlayerInputLockScope.ForceUnlockPlayer(_player);

            // Dừng coroutine nếu đang chạy
            if (_lidMoveCoroutine != null)
            {
                StopCoroutine(_lidMoveCoroutine);
                _lidMoveCoroutine = null;
            }

            if (_smokeCoroutine != null)
            {
                StopCoroutine(_smokeCoroutine);
                _smokeCoroutine = null;
            }

            _onClosedCallback?.Invoke();
            _onClosedCallback = null;

            // Ẩn Canvas
            gameObject.SetActive(false);

            Debug.Log("[DrainCleanTaskUI] DrainCleanCanvas đã đóng.");
        }

        // ── LabDrain Click & Position Animation ───────────────────────────

        /// <summary>
        /// Bấm vào nắp cống LabDrain:
        /// Thay đổi position / kích hoạt Animator, mở lộ các rác bên trong InsideDrain.
        /// </summary>
        public void OnLabDrainClicked()
        {
            if (_isLidOpened || _isCompleted) return;
            _isLidOpened = true;

            // Vô hiệu hóa click lặp lại trên nắp
            if (labDrainButton != null)
            {
                labDrainButton.interactable = false;
            }

            // 1. Phát âm thanh mở nắp
            PlaySound(openLidClip);

            // 2. Kích hoạt Animator trên LabDrain (nếu có)
            if (labDrainAnimator != null)
            {
                labDrainAnimator.SetTrigger(openAnimTrigger);
            }

            // 3. Thay đổi Position của LabDrain (mượt mà qua Coroutine)
            if (labDrainTransform != null)
            {
                Vector2 targetPos = _lidInitialPosition + lidOpenOffset;
                if (_lidMoveCoroutine != null) StopCoroutine(_lidMoveCoroutine);
                _lidMoveCoroutine = StartCoroutine(AnimateLidPosition(targetPos, lidMoveDuration));
            }

            // 4. Cho phép tương tác với các rác bên trong InsideDrain
            SetTrashInteractable(true);

            // 5. Cập nhật hướng dẫn
            UpdateUI();

            Debug.Log("[DrainCleanTaskUI] LabDrain đã mở! Nắp đã thay đổi position. Người chơi có thể dọn rác bên trong.");
        }

        private IEnumerator AnimateLidPosition(Vector2 targetPosition, float duration)
        {
            if (labDrainTransform == null) yield break;

            Vector2 startPos = labDrainTransform.anchoredPosition;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);
                labDrainTransform.anchoredPosition = Vector2.Lerp(startPos, targetPosition, smoothT);
                yield return null;
            }

            labDrainTransform.anchoredPosition = targetPosition;
            _lidMoveCoroutine = null;
        }

        // ── Trash Cleaning & Smoke Effect ─────────────────────────────────

        private void SetupTrashItems()
        {
            trashItems.Clear();

            Transform searchRoot = trashContainer != null ? trashContainer : (insideDrain != null ? insideDrain.transform : transform);

            // 1. Tìm các DrainTrashItem có sẵn
            DrainTrashItem[] foundItems = searchRoot.GetComponentsInChildren<DrainTrashItem>(true);
            for (int i = 0; i < foundItems.Length; i++)
            {
                if (foundItems[i].gameObject == gameObject ||
                    (labDrainTransform != null && foundItems[i].transform.IsChildOf(labDrainTransform)))
                    continue;

                foundItems[i].Initialize(OnTrashClicked);
                trashItems.Add(foundItems[i]);
            }

            // 2. Nếu trong InsideDrain có Button nhưng chưa gắn DrainTrashItem -> tự động thêm
            if (trashItems.Count == 0)
            {
                Button[] childButtons = searchRoot.GetComponentsInChildren<Button>(true);
                for (int i = 0; i < childButtons.Length; i++)
                {
                    if (childButtons[i] == closeButton || childButtons[i] == labDrainButton)
                        continue;

                    DrainTrashItem item = childButtons[i].GetComponent<DrainTrashItem>();
                    if (item == null)
                        item = childButtons[i].gameObject.AddComponent<DrainTrashItem>();

                    item.Initialize(OnTrashClicked);
                    trashItems.Add(item);
                }
            }

            _totalTrashCount = trashItems.Count;
            _cleanedTrashCount = 0;

            Debug.Log($"[DrainCleanTaskUI] Đã tìm thấy {_totalTrashCount} đối tượng rác bên trong cống.");
        }

        private void SetTrashInteractable(bool canInteract)
        {
            for (int i = 0; i < trashItems.Count; i++)
            {
                if (trashItems[i] != null && !trashItems[i].IsCleaned)
                {
                    trashItems[i].SetInteractable(canInteract);
                }
            }
        }

        /// <summary>
        /// Gọi khi người chơi bấm vào 1 miếng rác.
        /// </summary>
        public void OnTrashClicked(DrainTrashItem item)
        {
            if (!_isLidOpened || _isCompleted) return;

            _cleanedTrashCount++;

            // 1. Kích hoạt hiệu ứng khói (Smoke Effect) tại vị trí miếng rác
            TriggerSmokeEffect(item != null ? item.transform.position : transform.position);

            // 2. Phát âm thanh dọn rác
            PlaySound(cleanTrashClip);

            // 3. Cập nhật giao diện tiến độ
            UpdateUI();

            Debug.Log($"[DrainCleanTaskUI] Đã dọn rác: {item?.name}. Tiến độ: {_cleanedTrashCount}/{_totalTrashCount}");

            // 4. Kiểm tra xem tất cả rác đã được dọn sạch chưa
            if (_cleanedTrashCount >= _totalTrashCount)
            {
                CompleteDrainTask();
            }
        }

        private void TriggerSmokeEffect(Vector3 worldPosition)
        {
            // Hiệu ứng khói Particle System
            if (smokeParticleSystem != null)
            {
                smokeParticleSystem.transform.position = worldPosition;
                smokeParticleSystem.gameObject.SetActive(true);
                smokeParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                smokeParticleSystem.Play();
            }

            // Hiệu ứng khói trên UI
            if (smokeUIEffect != null)
            {
                smokeUIEffect.transform.position = worldPosition;
                smokeUIEffect.SetActive(true);

                if (_smokeCoroutine != null) StopCoroutine(_smokeCoroutine);
                _smokeCoroutine = StartCoroutine(DisableSmokeAfterDelay(smokeDuration));
            }
        }

        private IEnumerator DisableSmokeAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (smokeUIEffect != null)
            {
                smokeUIEffect.SetActive(false);
            }
            _smokeCoroutine = null;
        }

        // ── Task Completion ───────────────────────────────────────────────

        private void CompleteDrainTask()
        {
            if (_isCompleted) return;
            _isCompleted = true;

            PlaySound(completedClip);

            if (completedPanel != null)
                completedPanel.SetActive(true);

            if (completedText != null)
                completedText.text = "VENT DRAIN CLEANED! [OK]";

            if (instructionText != null)
                instructionText.text = "Task completed!";

            // Gọi callback kết quả minigame
            var cb = _minigameResultCallback;
            _minigameResultCallback = null;
            cb?.Invoke(MinigameResult.Success);

            // Gọi callback thông báo cho DrainInteraction / TaskManager
            _onCompletedCallback?.Invoke();
            _onCompletedCallback = null;

            Debug.Log("[DrainCleanTaskUI] Nhiệm vụ dọn cống thoát khí HOÀN THÀNH 100%!");

            // Tự động đóng Canvas sau vài giây
            StartCoroutine(WaitAndCloseRoutine(completedDisplayDuration));
        }

        private IEnumerator WaitAndCloseRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            CloseDrainCleanTask();
        }

        // ── UI Updates & Helpers ──────────────────────────────────

        private void UpdateUI()
        {
            if (titleText != null)
                titleText.text = "CLEAN VENT DRAIN";

            if (!_isLidOpened)
            {
                if (instructionText != null)
                    instructionText.text = "Click the drain cover (LabDrain) to open!";

                if (trashRemainingText != null)
                    trashRemainingText.text = "Drain cover is closed";
            }
            else if (!_isCompleted)
            {
                int remaining = Mathf.Max(0, _totalTrashCount - _cleanedTrashCount);
                if (instructionText != null)
                    instructionText.text = "Click the debris inside to clear it!";

                if (trashRemainingText != null)
                    trashRemainingText.text = $"Debris remaining: {remaining}/{_totalTrashCount}";
            }
        }

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }

        private void SetPlayerInputLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;

            if (_player != null)
            {
                var cam = _player.GetComponent<PlayerCamera>();
                if (cam != null) cam.enabled = !locked;

                var detector = _player.GetComponent<PlayerInteractionDetector>();
                if (detector != null) detector.enabled = !locked;
            }

            if (!locked)
            {
                PlayerInputLockScope.ForceUnlockPlayer(_player);
            }
        }

        private void CheckEscapeKey()
        {
            bool escPressed = false;
            try
            {
                if (UnityEngine.InputSystem.Keyboard.current != null)
                    escPressed = UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
            }
            catch { }

            try
            {
                if (Input.GetKeyDown(KeyCode.Escape)) escPressed = true;
            }
            catch { }

            if (escPressed)
            {
                EscapeInputCoordinator.ConsumeEscapeThisFrame();
                CloseDrainCleanTask();
            }
        }
    }
}
