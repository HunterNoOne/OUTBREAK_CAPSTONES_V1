using System.Collections.Generic;
using Fusion;
using OUTBREAK.Game;
using Outbreak.Minimap;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.UI
{
    public class TaskWaypointMarker : MonoBehaviour
    {
        private const string PrefabResourcePath = "UI/TaskWaypointHUD";
        private const string MissingItemLabel = "MISSING ITEM";
        private const float PlayerSearchInterval = 0.3f;

        public static TaskWaypointMarker Instance { get; private set; }

        [SerializeField] private RectTransform markerRoot;
        [SerializeField] private CanvasGroup markerCanvasGroup;
        [SerializeField] private Image iconImage;
        [SerializeField] private RectTransform arrowContainer;
        [SerializeField] private Image arrowImage;
        [SerializeField] private TextMeshProUGUI labelText;
        [SerializeField] private TextMeshProUGUI distanceText;

        [SerializeField] private float worldYOffset = 1.8f;
        [SerializeField] private float edgePadding = 64f;
        [SerializeField] private float nearDistance = 7f;

        [SerializeField] private Color colorTask = new Color(0f, 0.85f, 1f, 1f);
        [SerializeField] private Color colorMissingItem = new Color(1f, 0.65f, 0.1f, 1f);

        private PlayerState _localPlayer;
        private PlayerController _localPlayerController;
        private float _nextPlayerSearch;
        private Camera _cachedCamera;
        private string _lastLabel;
        private int _lastDistanceMeters = -1;

        public static TaskWaypointMarker EnsureInstance()
        {
            if (Instance != null && Instance.gameObject != null)
            {
                if (!Instance.gameObject.activeSelf)
                {
                    Instance.gameObject.SetActive(true);
                }

                return Instance;
            }

            TaskWaypointMarker existing = FindFirstObjectByType<TaskWaypointMarker>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                if (!existing.gameObject.activeSelf)
                {
                    existing.gameObject.SetActive(true);
                }

                return existing;
            }

            GameObject prefab = Resources.Load<GameObject>(PrefabResourcePath);
            if (prefab == null)
            {
                Debug.LogWarning($"[TaskWaypointMarker] Prefab not found at Resources/{PrefabResourcePath}.");
                return null;
            }

            GameObject go = Instantiate(prefab);
            go.name = "TaskWaypointHUD";
            TaskWaypointMarker marker = go.GetComponent<TaskWaypointMarker>() ?? go.GetComponentInChildren<TaskWaypointMarker>(true);
            if (marker == null)
            {
                Debug.LogWarning($"[TaskWaypointMarker] Prefab at Resources/{PrefabResourcePath} is missing TaskWaypointMarker.");
                Destroy(go);
                return null;
            }

            Instance = marker;
            return marker;
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (markerRoot == null) markerRoot = transform as RectTransform;
            if (markerCanvasGroup == null && markerRoot != null) markerCanvasGroup = markerRoot.GetComponent<CanvasGroup>();
            Hide();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void LateUpdate()
        {
            ResolveLocalPlayer();

            TaskPinService pinService = TaskPinService.Instance;
            pinService.RefreshPinStatus();

            TaskPinTarget target = pinService.PinnedTarget;
            if (_cachedCamera == null || !_cachedCamera.isActiveAndEnabled)
            {
                _cachedCamera = Camera.main;
            }
            Camera cam = _cachedCamera;
            if (target == null
                || target.TargetTransform == null
                || (_localPlayer != null && _localPlayer.IsInfected)
                || cam == null
                || markerRoot == null)
            {
                HideAndClearHighlights();
                return;
            }

            Vector3 targetPos = target.TargetTransform.position;
            Vector3 viewerPos = _localPlayer != null ? _localPlayer.transform.position : cam.transform.position;
            float distance = Vector3.Distance(viewerPos, targetPos);

            if (distance < nearDistance)
            {
                IReadOnlyList<string> missingItemIds = null;
                bool hasMissingItems = target.RequirementProvider != null
                    && _localPlayerController != null
                    && target.RequirementProvider.HasMissingRequiredItems(_localPlayerController, out missingItemIds);

                if (hasMissingItems)
                {
                    SetMarkerVisible(true);
                    UpdatePositionAndArrow(cam, targetPos + Vector3.up * worldYOffset);
                    ApplyVisuals(MissingItemLabel, distance, colorMissingItem);
                }
                else
                {
                    Hide();
                }

                return;
            }

            SetMarkerVisible(true);
            UpdatePositionAndArrow(cam, targetPos + Vector3.up * worldYOffset);
            ApplyVisuals(target.DisplayName, distance, colorTask);
        }

        public void Hide()
        {
            SetMarkerVisible(false);
        }

        private void HideAndClearHighlights()
        {
            Hide();
        }

        private void ResolveLocalPlayer()
        {
            if (_localPlayer != null && _localPlayer.Object != null && _localPlayer.Object.IsValid && _localPlayer.HasInputAuthority)
            {
                if (_localPlayerController == null)
                {
                    _localPlayerController = _localPlayer.GetComponent<PlayerController>()
                        ?? _localPlayer.GetComponentInParent<PlayerController>();
                }

                return;
            }

            _localPlayer = null;
            _localPlayerController = null;

            if (Time.unscaledTime < _nextPlayerSearch)
            {
                return;
            }

            NetworkRunner runner = NetworkRunner.GetRunnerForGameObject(gameObject);
            _localPlayer = PlayerState.FindLocalPlayer(runner);
            if (_localPlayer != null)
            {
                _localPlayerController = _localPlayer.GetComponent<PlayerController>()
                    ?? _localPlayer.GetComponentInParent<PlayerController>();
            }

            _nextPlayerSearch = Time.unscaledTime + PlayerSearchInterval;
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

        private void ApplyVisuals(string label, float distance, Color color)
        {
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
