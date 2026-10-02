using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Component quản lý thuần giao diện hiển thị và duyệt Bản đồ (Map Browser).
    /// Độc lập hoàn toàn với Network logic, thông báo sự kiện qua OnMapChanged.
    /// </summary>
    public class MapSelectionUI : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private TextMeshProUGUI txtMapName;
        [SerializeField] private TextMeshProUGUI txtMapDescription;
        [SerializeField] private Image imgMapPreview;
        [SerializeField] private Button btnPrevMap;
        [SerializeField] private Button btnNextMap;
        [SerializeField] private GameObject hostControls; // Điều khiển qua SetHostState

        public event Action<int> OnMapChanged;

        private int _selectedMapIndex = 0;
        public int SelectedMapIndex
        {
            get => _selectedMapIndex;
            set
            {
                if (_selectedMapIndex == value) return;
                _selectedMapIndex = value;
                UpdateUI();
                OnMapChanged?.Invoke(_selectedMapIndex);
            }
        }

        public MapInfo CurrentMap => MapDatabase.GetMap(_selectedMapIndex);

        private void Start()
        {
            btnPrevMap?.onClick.AddListener(OnPrevClicked);
            btnNextMap?.onClick.AddListener(OnNextClicked);
            UpdateUI();
        }

        public void SetHostState(bool isHost)
        {
            if (hostControls != null)
                hostControls.SetActive(isHost);
        }

        private void OnPrevClicked()
        {
            int total = MapDatabase.Maps.Count;
            if (total == 0) return;
            SelectedMapIndex = (_selectedMapIndex - 1 + total) % total;
        }

        private void OnNextClicked()
        {
            int total = MapDatabase.Maps.Count;
            if (total == 0) return;
            SelectedMapIndex = (_selectedMapIndex + 1) % total;
        }

        public void UpdateUI()
        {
            MapInfo map = CurrentMap;
            if (map == null) return;

            if (txtMapName != null)
                txtMapName.text = map.MapName;

            if (txtMapDescription != null)
                txtMapDescription.text = map.Description;

            if (imgMapPreview != null)
            {
                imgMapPreview.color = map.ThemeColor;
                if (map.PreviewImage != null)
                    imgMapPreview.sprite = map.PreviewImage;
            }
        }
    }
}
