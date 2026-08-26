using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// UI component for browsing and selecting Maps in the Lobby room.
    /// Synchronizes the selected map index across all clients in the room.
    /// </summary>
    public class MapSelectionUI : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private TextMeshProUGUI txtMapName;
        [SerializeField] private TextMeshProUGUI txtMapDescription;
        [SerializeField] private Image imgMapPreview;
        [SerializeField] private Button btnPrevMap;
        [SerializeField] private Button btnNextMap;
        [SerializeField] private GameObject hostControls; // Hide arrows for non-host

        private int _selectedMapIndex = 0;
        public int SelectedMapIndex
        {
            get => _selectedMapIndex;
            set
            {
                _selectedMapIndex = value;
                UpdateUI();
            }
        }

        public MapInfo CurrentMap => MapDatabase.GetMap(SelectedMapIndex);

        private void Start()
        {
            btnPrevMap?.onClick.AddListener(OnPrevClicked);
            btnNextMap?.onClick.AddListener(OnNextClicked);

            UpdateUI();
        }

        private void Update()
        {
            // Only the Host (Server) can change maps
            if (hostControls != null)
            {
                var net = NetWorkManager.Instance;
                bool isHost = net != null && net.runner != null && net.runner.IsServer;
                hostControls.SetActive(isHost);
            }
        }

        private void OnPrevClicked()
        {
            int total = MapDatabase.Maps.Count;
            SelectedMapIndex = (SelectedMapIndex - 1 + total) % total;
        }

        private void OnNextClicked()
        {
            int total = MapDatabase.Maps.Count;
            SelectedMapIndex = (SelectedMapIndex + 1) % total;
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
