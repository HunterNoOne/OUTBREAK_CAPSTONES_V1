using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace Outbreak.CircuitMinigame
{
    /// <summary>
    /// Điều khiển hiển thị và tương tác cho từng ô mạch điện phong cách Marvel's Spider-Man Circuit Minigame:
    /// - Khối bát giác vát góc (Octagon Plates) có ốc vít 4 góc và vân vi mạch.
    /// - Ổ cắm mờ (Ghost Blueprint Sockets) khi ô trống.
    /// - Rãnh mạch điện Sci-Fi (Dual-rail PCB Traces) lấy trực tiếp theo Bitmask EffectivePorts (100% chuẩn hướng).
    /// - Hỗ trợ Click chuột trái (Đặt mảnh / Xoay mạch) và Click chuột phải (Gỡ linh kiện trả về khay).
    /// </summary>
    public class CircuitCellUI : MonoBehaviour, IPointerClickHandler
    {
        [Header("Cell Index")]
        public int cellIndex;

        [Header("Visual Elements")]
        public Image cellBackground;          // Tấm nền bát giác / Ổ cắm mờ
        public RectTransform visualContainer; // Khung xoay chứa vi mạch
        public Image wireTrackImage;          // Hình ảnh rãnh mạch điện theo bitmask cổng
        public Image flowArrowImage;          // Mũi tên định hướng dòng chảy >>
        public Image modifierDialImage;       // Huy hiệu tròn điện áp (+3, -4)
        public TextMeshProUGUI modifierText;  // Chữ số Volt (+3, -4)
        public Image sourceModuleImage;       // Mô-đun pin nguồn [ ⚡ ]
        public Image targetModuleImage;       // Mô-đun vi mạch đích (Microchip)
        public GameObject lockIndicator;      // Khóa xoay
        public Button clickButton;

        [Header("Color Palette (Spider-Man Sci-Fi)")]
        public Color activeNeonColor = new Color(0.0f, 1.0f, 0.65f, 1f);      // Xanh Neon rực sáng trên tuyến chính
        public Color poweredBranchColor = new Color(0.12f, 0.65f, 0.45f, 1f);  // Xanh lục trên nhánh phụ
        public Color unpoweredTrackColor = new Color(0.16f, 0.30f, 0.40f, 1f); // Xám xanh mờ khi chưa có điện
        public Color sourceColor = new Color(0.0f, 1.0f, 0.65f, 1f);
        public Color targetColor = new Color(1.0f, 0.75f, 0.15f, 1f);

        public event Action<int> OnCellClicked;        // Chuột trái: Đặt mảnh hoặc Xoay mạch
        public event Action<int> OnCellRightClicked;   // Chuột phải: Gỡ mảnh trả lại khay

        private Coroutine _spinCoroutine;
        private byte _lastRenderedPorts = 0;

        private void Awake()
        {
            if (clickButton == null) clickButton = GetComponent<Button>();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right)
            {
                OnCellRightClicked?.Invoke(cellIndex);
            }
            else if (eventData.button == PointerEventData.InputButton.Left)
            {
                OnCellClicked?.Invoke(cellIndex);
            }
        }

        /// <summary>
        /// Cập nhật đồ họa và trạng thái ô chuẩn phong cách Marvel's Spider-Man.
        /// Sử dụng trực tiếp Bitmask EffectivePorts để đảm bảo hướng đi của rãnh điện luôn chuẩn xác 100%.
        /// </summary>
        public void UpdateVisual(CircuitCellData data, bool isPowered, bool isOnActivePath)
        {
            byte effectivePorts = data.EffectivePorts;

            // 1. Ô Trống (Empty Socket) -> Hiện ổ cắm mờ Blueprint Ghost Socket
            if (data.Type == CellType.Empty)
            {
                if (cellBackground != null)
                {
                    cellBackground.sprite = CircuitProceduralTextures.GetGhostSocket();
                    cellBackground.color = Color.white;
                }
                HideAllTracksAndModules();
                // Cho phép bấm vào ô trống để đặt mảnh ghép từ khay linh kiện
                if (clickButton != null) clickButton.interactable = true;
                if (lockIndicator != null) lockIndicator.SetActive(false);
                return;
            }

            // 2. Ô có mạch -> Hiện tấm kim loại bát giác Octagon Plate
            if (cellBackground != null)
            {
                cellBackground.sprite = CircuitProceduralTextures.GetOctagonPlate();
                cellBackground.color = Color.white;
            }

            // 3. Xác định màu sắc phát sáng của đường dây dẫn điện
            Color trackColor = unpoweredTrackColor;
            if (isOnActivePath)
            {
                trackColor = activeNeonColor; // Rực sáng trên tuyến nối thông
            }
            else if (isPowered)
            {
                trackColor = poweredBranchColor; // Sáng nhẹ trên nhánh phụ
            }

            // 4. Rãnh dây dẫn: Lấy sprite chuẩn xác 100% theo Bitmask cổng kết nối thực tế
            HideAllTracksAndModules();

            if (wireTrackImage != null && data.Type != CellType.Source && data.Type != CellType.Target)
            {
                wireTrackImage.gameObject.SetActive(true);
                wireTrackImage.sprite = CircuitProceduralTextures.GetWireSpriteForPorts(effectivePorts);
                wireTrackImage.color = trackColor;
            }

            // 5. Cấu hình các mô-đun đặc biệt
            if (data.Type == CellType.Source)
            {
                if (sourceModuleImage != null)
                {
                    sourceModuleImage.gameObject.SetActive(true);
                    sourceModuleImage.sprite = CircuitProceduralTextures.GetBatterySource();
                    sourceModuleImage.color = sourceColor;
                }
            }
            else if (data.Type == CellType.Target)
            {
                if (targetModuleImage != null)
                {
                    targetModuleImage.gameObject.SetActive(true);
                    targetModuleImage.sprite = CircuitProceduralTextures.GetMicrochipTarget();
                    targetModuleImage.color = isOnActivePath ? activeNeonColor : targetColor;
                }
            }
            else if (data.Type == CellType.VoltageModifier)
            {
                if (modifierDialImage != null)
                {
                    modifierDialImage.gameObject.SetActive(true);
                    modifierDialImage.sprite = CircuitProceduralTextures.GetModifierDial();
                    modifierDialImage.color = isOnActivePath ? Color.white : new Color(0.7f, 0.85f, 0.95f, 0.85f);
                }
                if (modifierText != null)
                {
                    modifierText.gameObject.SetActive(true);
                    string sign = data.VoltageDelta > 0 ? "+" : "";
                    modifierText.text = $"{sign}{data.VoltageDelta}";
                    modifierText.color = isOnActivePath ? activeNeonColor : new Color(0.85f, 0.95f, 1f);
                }
            }

            // 6. Mũi tên dòng chảy >> (Flow Arrow) khi nối thông mạch
            if (isOnActivePath && flowArrowImage != null && data.Type != CellType.Source && data.Type != CellType.Target && data.Type != CellType.VoltageModifier)
            {
                flowArrowImage.gameObject.SetActive(true);
                flowArrowImage.sprite = CircuitProceduralTextures.GetFlowArrow();
                flowArrowImage.color = activeNeonColor;
                flowArrowImage.rectTransform.localEulerAngles = new Vector3(0, 0, GetFlowArrowAngle(effectivePorts));
            }

            // 7. Khóa xoay / Tương tác nút
            if (clickButton != null)
            {
                clickButton.interactable = data.IsRotatable;
            }
            if (lockIndicator != null)
            {
                lockIndicator.SetActive(!data.IsRotatable && data.Type != CellType.Source && data.Type != CellType.Target);
            }

            // 8. Hoạt ảnh xoay trực quan khi người chơi bấm click
            if (_lastRenderedPorts != 0 && _lastRenderedPorts != effectivePorts && gameObject.activeInHierarchy)
            {
                PlayRotationSpinEffect();
            }
            else if (visualContainer != null)
            {
                visualContainer.localEulerAngles = Vector3.zero;
            }
            _lastRenderedPorts = effectivePorts;
        }

        private float GetFlowArrowAngle(byte ports)
        {
            bool hasRight = (ports & CircuitBitmask.PORT_RIGHT) != 0;
            bool hasDown = (ports & CircuitBitmask.PORT_DOWN) != 0;
            bool hasLeft = (ports & CircuitBitmask.PORT_LEFT) != 0;
            bool hasUp = (ports & CircuitBitmask.PORT_UP) != 0;

            if (hasDown) return -90f; // Hướng xuống
            if (hasRight) return 0f;  // Hướng sang phải
            if (hasUp) return 90f;    // Hướng lên
            if (hasLeft) return 180f; // Hướng sang trái
            return 0f;
        }

        private void HideAllTracksAndModules()
        {
            if (wireTrackImage != null) wireTrackImage.gameObject.SetActive(false);
            if (flowArrowImage != null) flowArrowImage.gameObject.SetActive(false);
            if (modifierDialImage != null) modifierDialImage.gameObject.SetActive(false);
            if (modifierText != null) modifierText.gameObject.SetActive(false);
            if (sourceModuleImage != null) sourceModuleImage.gameObject.SetActive(false);
            if (targetModuleImage != null) targetModuleImage.gameObject.SetActive(false);
        }

        private void PlayRotationSpinEffect()
        {
            if (visualContainer == null) return;
            if (_spinCoroutine != null) StopCoroutine(_spinCoroutine);
            _spinCoroutine = StartCoroutine(SpinRoutine());
        }

        private IEnumerator SpinRoutine()
        {
            float duration = 0.12f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3);
                float currentAngle = Mathf.Lerp(90f, 0f, ease);

                if (visualContainer != null)
                {
                    visualContainer.localEulerAngles = new Vector3(0, 0, currentAngle);
                }
                yield return null;
            }

            if (visualContainer != null)
            {
                visualContainer.localEulerAngles = Vector3.zero;
            }
            _spinCoroutine = null;
        }

        private void OnDisable()
        {
            if (_spinCoroutine != null)
            {
                StopCoroutine(_spinCoroutine);
                _spinCoroutine = null;
            }
            if (visualContainer != null)
            {
                visualContainer.localEulerAngles = Vector3.zero;
            }
        }
    }
}
