using UnityEngine;
using Outbreak.Game;

namespace Outbreak.Minimap
{
    public class MinimapTaskMarker : MonoBehaviour
    {
        [Header("Room Link")]
        [SerializeField] private string targetRoomId;

        [Header("Task State")]
        [SerializeField] private bool isCompleted = false;
        [SerializeField] private bool autoRegisterOnStart = true;

        public string TargetRoomId { get => targetRoomId; set => targetRoomId = value; }
        public bool IsCompleted => isCompleted;
        public bool IsActiveForPin => !isCompleted && isActiveAndEnabled && gameObject.activeInHierarchy;

        private void Start()
        {
            if (autoRegisterOnStart && !isCompleted)
            {
                RegisterTask();
            }
        }

        private void OnEnable()
        {
            if (!isCompleted && MinimapController.Instance != null)
            {
                RegisterTask();
            }
        }

        private void OnDisable()
        {
            if (MinimapController.Instance != null)
            {
                MinimapController.Instance.UnregisterTaskMarker(this);
            }

            TaskPinService.Instance.RefreshPinStatus();
        }

        public void RegisterTask()
        {
            if (string.IsNullOrEmpty(targetRoomId)) return;
            if (MinimapController.Instance != null)
            {
                MinimapController.Instance.RegisterTaskMarker(this);
            }
        }

        public void SetCompleted(bool completed)
        {
            isCompleted = completed;

            if (MinimapController.Instance != null)
            {
                if (isCompleted)
                {
                    MinimapController.Instance.UnregisterTaskMarker(this);
                }
                else
                {
                    MinimapController.Instance.RegisterTaskMarker(this);
                }
            }

            if (isCompleted)
            {
                TaskPinService.Instance.RefreshPinStatus();
            }
        }

        public TaskPinTarget CreatePinTarget()
        {
            string displayName = ResolveDisplayName();
            ITaskRequirementProvider requirementProvider = GetComponent<ITaskRequirementProvider>();
            return new TaskPinTarget(
                targetRoomId,
                transform,
                displayName,
                requirementProvider,
                () => isCompleted || this == null || !gameObject.activeInHierarchy);
        }

        public void ShowMarker()
        {
            SetCompleted(false);
        }

        public void HideMarker()
        {
            SetCompleted(true);
        }

        private string ResolveDisplayName()
        {
            var taskObject = GetComponent<GameTaskObject>();
            if (taskObject != null && !string.IsNullOrWhiteSpace(taskObject.displayName))
            {
                return taskObject.displayName;
            }

            return gameObject.name;
        }
    }
}
