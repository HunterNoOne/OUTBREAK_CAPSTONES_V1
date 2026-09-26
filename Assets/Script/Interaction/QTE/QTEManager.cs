using System;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.Interaction.QTE
{
    public enum QTEResult
    {
        None,
        Great,
        Good,
        Fail
    }

    public class QTEManager : MonoBehaviour
    {
        public static QTEManager Instance { get; private set; }

        [Header("UI Containers")]
        [SerializeField] private GameObject qteContainer;
        [SerializeField] private RectTransform needleTransform;
        [SerializeField] private Image goodZoneImage;
        [SerializeField] private Image greatZoneImage;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip warningSound;
        [SerializeField] private AudioClip greatSound;
        [SerializeField] private AudioClip goodSound;
        [SerializeField] private AudioClip failSound;

        [Header("Settings")]
        [SerializeField] private float rotationSpeed = 300f; // Độ/giây
        [SerializeField] private float warningDelay = 0.35f;

        private bool isActive = false;
        public bool IsActive => isActive;

        private float currentAngle = 0f;
        private float goodZoneStart = 0f;
        private float goodZoneEnd = 0f;
        private float greatZoneStart = 0f;
        private float greatZoneEnd = 0f;

        private Action<QTEResult> onCompleteCallback;
        private float warningTimer = 0f;
        private bool isSpinning = false;
        private bool isCalmActive = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();

            HideQTE();
        }

        public void StartSkillCheck(float difficultyMultiplier, Action<QTEResult> callback)
        {
            if (isActive) return;

            isActive = true;
            onCompleteCallback = callback;
            currentAngle = 0f;
            warningTimer = warningDelay;
            isSpinning = false;
            // Kiểm tra trạng thái Bình Tĩnh (uống Thuốc An Thần) của người chơi cục bộ
            isCalmActive = false;
            var playerStates = FindObjectsByType<OUTBREAK.Game.PlayerState>(FindObjectsSortMode.None);
            foreach (var ps in playerStates)
            {
                if (ps != null && ps.Object != null && ps.HasInputAuthority && ps.IsCalm)
                {
                    isCalmActive = true;
                    break;
                }
            }

            // Random vị trí vùng Good & Great (ở khoảng 90 độ đến 270 độ của vòng quay)
            float goodSize = Mathf.Clamp(40f / Mathf.Max(0.5f, difficultyMultiplier), 20f, 60f);
            float greatSize = Mathf.Clamp(12f / Mathf.Max(0.5f, difficultyMultiplier), 6f, 20f);

            // Khi uống Thuốc An Thần: Vùng bấm chuẩn mở rộng thêm 40%
            if (isCalmActive)
            {
                goodSize *= 1.4f;
                greatSize *= 1.4f;
            }

            goodZoneStart = UnityEngine.Random.Range(100f, 240f);
            goodZoneEnd = goodZoneStart + goodSize;

            greatZoneStart = goodZoneStart;
            greatZoneEnd = goodZoneStart + greatSize;

            // Setup hiển thị vùng trên UI
            SetupZoneUI(goodZoneImage, goodZoneStart, goodSize);
            SetupZoneUI(greatZoneImage, greatZoneStart, greatSize);

            if (needleTransform != null)
                needleTransform.localRotation = Quaternion.Euler(0, 0, 0);

            // Phát âm thanh cảnh báo "Bíp" trước
            if (audioSource != null && warningSound != null)
            {
                audioSource.PlayOneShot(warningSound);
            }

            if (qteContainer != null)
                qteContainer.SetActive(true);
        }

        private void SetupZoneUI(Image zoneImage, float startAngle, float sizeAngle)
        {
            if (zoneImage == null) return;

            zoneImage.type = Image.Type.Filled;
            zoneImage.fillMethod = Image.FillMethod.Radial360;
            zoneImage.fillOrigin = (int)Image.Origin360.Top;
            zoneImage.fillClockwise = true;
            zoneImage.fillAmount = sizeAngle / 360f;
            zoneImage.rectTransform.localRotation = Quaternion.Euler(0, 0, -startAngle);
        }

        private void Update()
        {
            if (!isActive) return;

            // Đếm thời gian cảnh báo trước khi kim bắt đầu quay
            if (!isSpinning)
            {
                warningTimer -= Time.deltaTime;
                if (warningTimer <= 0f)
                {
                    isSpinning = true;
                }
                return;
            }

            // Quay kim (giảm 28% tốc độ khi đang có hiệu ứng Thuốc An Thần để dễ căn)
            float speed = isCalmActive ? rotationSpeed * 0.72f : rotationSpeed;
            currentAngle += speed * Time.deltaTime;
            if (needleTransform != null)
            {
                needleTransform.localRotation = Quaternion.Euler(0, 0, -currentAngle);
            }

            // Bắt phím bấm Space (hoặc click chuột trái)
            bool keyPressed = false;
            try
            {
                if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame)
                    keyPressed = true;
            }
            catch { }

            try
            {
                if (Input.GetKeyDown(KeyCode.Space))
                    keyPressed = true;
            }
            catch { }

            if (keyPressed)
            {
                EvaluateResult();
                return;
            }

            // Nếu kim quay quá 360 độ mà không bấm -> Tự động Fail
            if (currentAngle >= 360f)
            {
                FinishQTE(QTEResult.Fail);
            }
        }

        private void EvaluateResult()
        {
            if (currentAngle >= greatZoneStart && currentAngle <= greatZoneEnd)
            {
                FinishQTE(QTEResult.Great);
            }
            else if (currentAngle >= goodZoneStart && currentAngle <= goodZoneEnd)
            {
                FinishQTE(QTEResult.Good);
            }
            else
            {
                FinishQTE(QTEResult.Fail);
            }
        }

        private void FinishQTE(QTEResult result)
        {
            isActive = false;
            isSpinning = false;

            // Play sound kết quả
            if (audioSource != null)
            {
                if (result == QTEResult.Great && greatSound != null)
                    audioSource.PlayOneShot(greatSound);
                else if (result == QTEResult.Good && goodSound != null)
                    audioSource.PlayOneShot(goodSound);
                else if (result == QTEResult.Fail && failSound != null)
                    audioSource.PlayOneShot(failSound);
            }

            HideQTE();
            onCompleteCallback?.Invoke(result);
            onCompleteCallback = null;
        }

        public void CancelQTE()
        {
            if (!isActive) return;
            isActive = false;
            isSpinning = false;
            HideQTE();
            onCompleteCallback?.Invoke(QTEResult.Fail);
            onCompleteCallback = null;
        }

        private void HideQTE()
        {
            if (qteContainer != null)
                qteContainer.SetActive(false);
        }
    }
}
