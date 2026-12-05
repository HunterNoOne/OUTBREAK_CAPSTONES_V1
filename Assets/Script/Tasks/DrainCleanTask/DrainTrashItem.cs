using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;

namespace Outbreak.DrainCleanTask
{
    /// <summary>
    /// Gắn lên từng đối tượng rác bên trong InsideDrain (ví dụ Scraped Paper, Broken Syringes,...).
    /// Hỗ trợ cả UI Button hoặc Graphic nhận sự kiện IPointerClickHandler.
    /// Khi click: rác này biến mất 1 phần (chỉ tắt chính nó, không tắt cả InsideDrain),
    /// kích hoạt hiệu ứng khói và báo về DrainCleanTaskUI.
    /// </summary>
    public class DrainTrashItem : MonoBehaviour, IPointerClickHandler
    {
        [Header("Trash Info")]
        [Tooltip("Tên loại rác (scraped paper, broken syringes, etc.)")]
        [SerializeField] private string trashName = "Trash";

        [Header("Local Smoke Effect (Tùy chọn)")]
        [Tooltip("Hiệu ứng khói Particle System riêng cho rác này (nếu có)")]
        [SerializeField] private ParticleSystem localSmokeParticle;

        [Tooltip("GameObject / Image khói riêng cho rác này (nếu dùng UI khói)")]
        [SerializeField] private GameObject localSmokeUI;

        private Button _button;
        private bool _isCleaned = false;
        private Action<DrainTrashItem> _onClickCallback;

        public bool IsCleaned => _isCleaned;
        public string TrashName => trashName;

        private void Awake()
        {
            _button = GetComponent<Button>();
            if (_button != null)
            {
                _button.onClick.AddListener(OnButtonClicked);
            }
        }

        public void Initialize(Action<DrainTrashItem> onClickCallback)
        {
            _onClickCallback = onClickCallback;
            _isCleaned = false;
            gameObject.SetActive(true);

            if (_button != null)
            {
                _button.interactable = true;
            }

            if (localSmokeUI != null)
            {
                localSmokeUI.SetActive(false);
            }
        }

        public void SetInteractable(bool canInteract)
        {
            if (_button != null)
            {
                _button.interactable = canInteract;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_isCleaned) return;
            CleanTrash();
        }

        private void OnButtonClicked()
        {
            if (_isCleaned) return;
            CleanTrash();
        }

        public void CleanTrash()
        {
            if (_isCleaned) return;
            _isCleaned = true;

            // Kích hoạt hiệu ứng khói cục bộ nếu có
            if (localSmokeParticle != null)
            {
                localSmokeParticle.gameObject.SetActive(true);
                localSmokeParticle.Play();
            }

            if (localSmokeUI != null)
            {
                localSmokeUI.SetActive(true);
            }

            // Báo về UI Controller để xử lý hiệu ứng khói chung và tiến độ
            _onClickCallback?.Invoke(this);

            // Miếng rác này biến mất 1 phần (KHÔNG biến mất cả InsideDrain)
            gameObject.SetActive(false);
        }

        public void ResetTrash()
        {
            _isCleaned = false;
            gameObject.SetActive(true);

            if (localSmokeUI != null)
            {
                localSmokeUI.SetActive(false);
            }

            if (_button != null)
            {
                _button.interactable = true;
            }
        }
    }
}
