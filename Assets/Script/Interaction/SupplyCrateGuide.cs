using Outbreak.Minimap;
using Outbreak.UI;
using UnityEngine;

namespace Outbreak.Interaction
{
    public sealed class SupplyCrateGuide : MonoBehaviour
    {
        [SerializeField] private InteractableOutline[] supplyCrates;
        [SerializeField] private string waypointLabel = "FUEL SUPPLY";
        [SerializeField, Min(1f)] private float highlightDuration = 15f;

        private bool _isGuideActive;
        private float _guideExpireTime;
        private PlayerController _trackedPlayer;
        private string _trackedItemId;
        private TaskPinTarget _pinnedCrateTarget;

        public bool HasCrates
        {
            get
            {
                if (supplyCrates == null) return false;
                for (int i = 0; i < supplyCrates.Length; i++)
                {
                    if (supplyCrates[i] != null) return true;
                }
                return false;
            }
        }

        public void ActivateGuide(PlayerController player, string requiredItemId)
        {
            if (!HasCrates) return;

            _trackedPlayer = player;
            _trackedItemId = requiredItemId;
            _guideExpireTime = Time.unscaledTime + highlightDuration;
            _isGuideActive = true;

            InteractableOutline nearestCrate = null;
            float bestSqrDistance = float.MaxValue;
            Vector3 viewerPos = player != null ? player.transform.position : transform.position;

            for (int i = 0; i < supplyCrates.Length; i++)
            {
                InteractableOutline crate = supplyCrates[i];
                if (crate == null || !crate.gameObject.activeInHierarchy) continue;

                crate.EnableOutline();

                float sqrDist = (crate.transform.position - viewerPos).sqrMagnitude;
                if (sqrDist < bestSqrDistance)
                {
                    bestSqrDistance = sqrDist;
                    nearestCrate = crate;
                }
            }

            if (nearestCrate != null)
            {
                _pinnedCrateTarget = new TaskPinTarget(
                    string.Empty,
                    nearestCrate.transform,
                    string.IsNullOrWhiteSpace(waypointLabel) ? "SUPPLY" : waypointLabel,
                    null,
                    () => !_isGuideActive);

                TaskWaypointMarker.EnsureInstance();
                TaskPinService.Instance.TogglePin(_pinnedCrateTarget);
                if (!TaskPinService.Instance.HasPinnedTarget)
                {
                    TaskPinService.Instance.TogglePin(_pinnedCrateTarget);
                }
            }
        }

        public void ClearGuide()
        {
            if (!_isGuideActive) return;

            _isGuideActive = false;

            if (supplyCrates != null)
            {
                for (int i = 0; i < supplyCrates.Length; i++)
                {
                    if (supplyCrates[i] != null)
                        supplyCrates[i].DisableOutline();
                }
            }

            if (_pinnedCrateTarget != null && TaskPinService.Instance.PinnedTarget != null
                && TaskPinService.Instance.PinnedTarget.IsSameTarget(_pinnedCrateTarget))
            {
                TaskPinService.Instance.ClearPin();
            }

            _pinnedCrateTarget = null;
            _trackedPlayer = null;
            _trackedItemId = null;
        }

        private void Update()
        {
            if (!_isGuideActive) return;

            if (Time.unscaledTime >= _guideExpireTime)
            {
                ClearGuide();
                return;
            }

            if (_trackedPlayer != null
                && _trackedPlayer.Inventory != null
                && !string.IsNullOrEmpty(_trackedItemId)
                && _trackedPlayer.Inventory.HasItem(_trackedItemId, out int _))
            {
                ClearGuide();
                return;
            }

            if (supplyCrates != null)
            {
                for (int i = 0; i < supplyCrates.Length; i++)
                {
                    InteractableOutline crate = supplyCrates[i];
                    if (crate != null && crate.gameObject.activeInHierarchy)
                        crate.EnableOutline();
                }
            }
        }

        private void OnDisable()
        {
            ClearGuide();
        }

        private void OnDestroy()
        {
            ClearGuide();
        }
    }
}
