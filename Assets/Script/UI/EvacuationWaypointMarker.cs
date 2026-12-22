using Outbreak.Game;
using OUTBREAK.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.UI
{
    public class EvacuationWaypointMarker : MonoBehaviour
    {
        [SerializeField] private RectTransform markerRoot;
        [SerializeField] private CanvasGroup markerCanvasGroup;
        [SerializeField] private Image iconImage;
        [SerializeField] private RectTransform arrowContainer;
        [SerializeField] private Image arrowImage;
        [SerializeField] private TextMeshProUGUI labelText;
        [SerializeField] private TextMeshProUGUI distanceText;

        [SerializeField] private float worldYOffset = 2.5f;
        [SerializeField] private float edgePadding = 64f;
        [SerializeField] private float hideDistance = 7f;

        [SerializeField] private Color colorWaitingVaccine = new Color(1f, 0.78f, 0.15f, 1f);
        [SerializeField] private Color colorDefending = new Color(0f, 0.95f, 0.65f, 1f);
        [SerializeField] private Color colorContested = new Color(1f, 0.22f, 0.22f, 1f);
        [SerializeField] private Color colorBoarding = new Color(0f, 0.85f, 1f, 1f);
        [SerializeField] private Color colorInfected = new Color(1f, 0.22f, 0.22f, 1f);

        private Camera _cachedCamera;
        private string _lastLabel;
        private int _lastDistanceMeters = -1;

        private void Awake()
        {
            if (markerRoot == null) markerRoot = transform as RectTransform;
            if (markerCanvasGroup == null) markerCanvasGroup = GetComponent<CanvasGroup>();
            Hide();
        }

        public void Hide()
        {
            SetMarkerVisible(false);
        }

        public void UpdateMarker(TaskManager tm, PlayerState localPlayer)
        {
            if (tm == null
                || tm.CurrentAct != MatchAct.Evacuation
                || tm.CurrentEvacState == EvacSubState.ChoosingHelipad
                || tm.SelectedHelipadIndex < 0)
            {
                Hide();
                return;
            }

            EvacuationHelipad helipad = EvacuationHelipad.GetHelipad(tm.SelectedHelipadIndex);
            if (_cachedCamera == null || !_cachedCamera.isActiveAndEnabled)
            {
                _cachedCamera = Camera.main;
            }
            Camera cam = _cachedCamera;
            if (helipad == null || cam == null || markerRoot == null)
            {
                Hide();
                return;
            }

            Vector3 viewerPos = localPlayer != null ? localPlayer.transform.position : cam.transform.position;
            float distance = Vector3.Distance(viewerPos, helipad.transform.position);
            if (distance < hideDistance)
            {
                Hide();
                return;
            }

            SetMarkerVisible(true);
            UpdatePositionAndArrow(cam, helipad.transform.position + Vector3.up * worldYOffset);
            UpdateVisualState(tm, localPlayer, distance);
        }

        private void UpdatePositionAndArrow(Camera cam, Vector3 worldPos)
        {
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            bool isBehind = screenPos.z < 0f;

            float screenWidth = Screen.width;
            float screenHeight = Screen.height;
            Vector2 screenCenter = new Vector2(screenWidth * 0.5f, screenHeight * 0.5f);

            if (isBehind)
            {
                screenPos.x = screenWidth - screenPos.x;
                screenPos.y = screenHeight - screenPos.y;
            }

            bool isOffScreen = isBehind
                || screenPos.x < edgePadding
                || screenPos.x > screenWidth - edgePadding
                || screenPos.y < edgePadding
                || screenPos.y > screenHeight - edgePadding;

            Vector2 finalScreenPos = new Vector2(screenPos.x, screenPos.y);

            if (isOffScreen)
            {
                Vector2 dir = (finalScreenPos - screenCenter).normalized;
                if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;

                float maxX = Mathf.Max(1f, screenCenter.x - edgePadding);
                float maxY = Mathf.Max(1f, screenCenter.y - edgePadding);

                float scaleX = Mathf.Abs(dir.x) > 0.0001f ? maxX / Mathf.Abs(dir.x) : float.MaxValue;
                float scaleY = Mathf.Abs(dir.y) > 0.0001f ? maxY / Mathf.Abs(dir.y) : float.MaxValue;
                float scale = Mathf.Min(scaleX, scaleY);

                finalScreenPos = screenCenter + dir * scale;

                if (arrowContainer != null)
                {
                    arrowContainer.gameObject.SetActive(true);
                    float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                    arrowContainer.localRotation = Quaternion.Euler(0f, 0f, angle);
                }
            }
            else if (arrowContainer != null)
            {
                arrowContainer.gameObject.SetActive(false);
            }

            RectTransform parentRect = markerRoot.parent as RectTransform;
            if (parentRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, finalScreenPos, null, out Vector2 localPoint))
            {
                markerRoot.anchoredPosition = localPoint;
            }
        }

        private void UpdateVisualState(TaskManager tm, PlayerState localPlayer, float distance)
        {
            bool isInfected = localPlayer != null && localPlayer.IsInfected;
            string label;
            Color color;

            if (isInfected)
            {
                label = "INTERCEPT EVAC";
                color = colorInfected;
            }
            else
            {
                switch (tm.CurrentEvacState)
                {
                    case EvacSubState.DefendingZone:
                        if (tm.IsEvacContested)
                        {
                            label = "CONTESTED";
                            color = colorContested;
                        }
                        else
                        {
                            label = "DEFEND EVAC";
                            color = colorDefending;
                        }
                        break;
                    case EvacSubState.BoardingWindow:
                        label = "BOARD NOW";
                        color = colorBoarding;
                        break;
                    default:
                        label = "EVACUATION";
                        color = colorWaitingVaccine;
                        break;
                }
            }

            if (labelText != null)
            {
                if (_lastLabel != label)
                {
                    _lastLabel = label;
                    labelText.text = label;
                }
                labelText.color = color;
            }

            if (distanceText != null)
            {
                int distMeters = Mathf.RoundToInt(distance);
                if (distMeters != _lastDistanceMeters)
                {
                    _lastDistanceMeters = distMeters;
                    distanceText.text = $"{distMeters}m";
                }
            }

            if (iconImage != null) iconImage.color = color;
            if (arrowImage != null) arrowImage.color = color;
        }

        private void SetMarkerVisible(bool visible)
        {
            if (markerCanvasGroup != null)
            {
                float targetAlpha = visible ? 1f : 0f;
                if (!Mathf.Approximately(markerCanvasGroup.alpha, targetAlpha))
                {
                    markerCanvasGroup.alpha = targetAlpha;
                    markerCanvasGroup.interactable = false;
                    markerCanvasGroup.blocksRaycasts = false;
                }
            }
            else if (markerRoot != null && markerRoot.gameObject.activeSelf != visible)
            {
                markerRoot.gameObject.SetActive(visible);
            }
        }
    }
}
