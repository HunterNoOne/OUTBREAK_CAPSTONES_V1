using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace Outbreak.CircuitMinigame
{
    public class CircuitCellUI : MonoBehaviour, IPointerClickHandler
    {
        [Header("Cell Index")]
        public int cellIndex;

        [Header("Visual Elements")]
        public Image cellBackground;
        public RectTransform visualContainer;
        public Image wireTrackImage;
        public Image flowArrowImage;
        public Image modifierDialImage;
        public TextMeshProUGUI modifierText;
        public Image sourceModuleImage;
        public Image targetModuleImage;
        public GameObject lockIndicator;
        public Button clickButton;

        [Header("Color Palette (Spider-Man Sci-Fi)")]
        public Color activeNeonColor = new Color(0.0f, 1.0f, 0.65f, 1f);
        public Color poweredBranchColor = new Color(0.12f, 0.65f, 0.45f, 1f);
        public Color unpoweredTrackColor = new Color(0.16f, 0.30f, 0.40f, 1f);
        public Color sourceColor = new Color(0.0f, 1.0f, 0.65f, 1f);
        public Color targetColor = new Color(1.0f, 0.75f, 0.15f, 1f);

        public event Action<int> OnCellClicked;
        public event Action<int> OnCellRightClicked;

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

        public void UpdateVisual(CircuitCellData data, bool isPowered, bool isOnActivePath)
        {
            byte effectivePorts = data.EffectivePorts;

            if (data.Type == CellType.Empty)
            {
                if (cellBackground != null)
                {
                    cellBackground.sprite = CircuitProceduralTextures.GetGhostSocket();
                    cellBackground.color = Color.white;
                }
                HideAllTracksAndModules();
                if (clickButton != null) clickButton.interactable = true;
                if (lockIndicator != null) lockIndicator.SetActive(false);
                return;
            }

            if (cellBackground != null)
            {
                cellBackground.sprite = CircuitProceduralTextures.GetOctagonPlate();
                cellBackground.color = Color.white;
            }

            Color trackColor = unpoweredTrackColor;
            if (isOnActivePath)
            {
                trackColor = activeNeonColor;
            }
            else if (isPowered)
            {
                trackColor = poweredBranchColor;
            }

            HideAllTracksAndModules();

            // Always show wire track (including Source IN & Target OUT) so connection port direction is crystal clear
            if (wireTrackImage != null && effectivePorts != 0)
            {
                wireTrackImage.gameObject.SetActive(true);
                wireTrackImage.sprite = CircuitProceduralTextures.GetWireSpriteForPorts(effectivePorts);
                if (data.Type == CellType.Source)
                    wireTrackImage.color = sourceColor;
                else if (data.Type == CellType.Target)
                    wireTrackImage.color = isOnActivePath ? activeNeonColor : targetColor;
                else
                    wireTrackImage.color = trackColor;
            }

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

            if (isOnActivePath && flowArrowImage != null && data.Type != CellType.Source && data.Type != CellType.Target && data.Type != CellType.VoltageModifier)
            {
                flowArrowImage.gameObject.SetActive(true);
                flowArrowImage.sprite = CircuitProceduralTextures.GetFlowArrow();
                flowArrowImage.color = activeNeonColor;
                flowArrowImage.rectTransform.localEulerAngles = new Vector3(0, 0, GetFlowArrowAngle(effectivePorts));
            }

            if (clickButton != null)
            {
                clickButton.interactable = data.IsRotatable;
            }
            if (lockIndicator != null)
            {
                lockIndicator.SetActive(!data.IsRotatable && data.Type != CellType.Source && data.Type != CellType.Target);
            }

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

            if (hasDown) return -90f;
            if (hasRight) return 0f;
            if (hasUp) return 90f;
            if (hasLeft) return 180f;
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
