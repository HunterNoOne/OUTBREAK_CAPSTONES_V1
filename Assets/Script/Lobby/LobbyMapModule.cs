using System;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Module quản lý chọn bản đồ và đồng bộ viền sáng giữa Host và Client.
    /// Gắn trực tiếp lên Panel_MapSelection.
    /// </summary>
    public class LobbyMapModule : MonoBehaviour
    {
        [Header("Map Buttons")]
        [SerializeField] private Button btnMapResearchLab;
        [SerializeField] private Button btnMapSchool;

        [Header("Map Outlines / Borders")]
        [SerializeField] private GameObject highlightLab;
        [SerializeField] private GameObject highlightSchool;

        [Header("Badges")]
        [SerializeField] private GameObject badgeLab;
        [SerializeField] private GameObject badgeSchool;
        [SerializeField] private TMPro.TextMeshProUGUI txtBadgeLab;
        [SerializeField] private TMPro.TextMeshProUGUI txtBadgeSchool;

        public int SelectedMapIndex { get; private set; } = 0;
        public event Action<int> OnMapChanged;

        private bool isHost = true;

        private void Reset() => AutoBind();
        private void Awake() => AutoBind();

        private void AutoBind()
        {
            if (btnMapResearchLab == null)
            {
                var tr = transform.Find("Btn_Map_ResearchLab");
                if (tr != null) btnMapResearchLab = tr.GetComponent<Button>();
            }

            if (btnMapSchool == null)
            {
                var tr = transform.Find("Btn_Map_School");
                if (tr != null) btnMapSchool = tr.GetComponent<Button>();
            }

            if (btnMapResearchLab != null)
            {
                if (highlightLab == null)
                {
                    var hl = btnMapResearchLab.transform.Find("Selection_Outline") 
                          ?? btnMapResearchLab.transform.Find("Selection_Border")
                          ?? btnMapResearchLab.transform.Find("Highlight");
                    if (hl != null) highlightLab = hl.gameObject;
                }

                if (badgeLab == null)
                {
                    var b = btnMapResearchLab.transform.Find("Badge");
                    if (b != null)
                    {
                        badgeLab = b.gameObject;
                        txtBadgeLab = b.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                    }
                }
            }

            if (btnMapSchool != null)
            {
                if (highlightSchool == null)
                {
                    var hl = btnMapSchool.transform.Find("Selection_Outline") 
                          ?? btnMapSchool.transform.Find("Selection_Border")
                          ?? btnMapSchool.transform.Find("Highlight");
                    if (hl != null) highlightSchool = hl.gameObject;
                }

                if (badgeSchool == null)
                {
                    var b = btnMapSchool.transform.Find("Badge");
                    if (b != null)
                    {
                        badgeSchool = b.gameObject;
                        txtBadgeSchool = b.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                    }
                }
            }
        }

        private void OnEnable()
        {
            AutoBind();
            if (btnMapResearchLab != null) btnMapResearchLab.onClick.AddListener(() => OnMapButtonClicked(0));
            if (btnMapSchool != null) btnMapSchool.onClick.AddListener(() => OnMapButtonClicked(1));
            LobbyShopManager.OnMapPurchased -= HandleMapPurchased;
            LobbyShopManager.OnMapPurchased += HandleMapPurchased;
            UpdateVisuals();
        }

        private void OnDisable()
        {
            if (btnMapResearchLab != null) btnMapResearchLab.onClick.RemoveAllListeners();
            if (btnMapSchool != null) btnMapSchool.onClick.RemoveAllListeners();
            LobbyShopManager.OnMapPurchased -= HandleMapPurchased;
        }

        private void HandleMapPurchased(int mapIdx)
        {
            UpdateVisuals();
        }

        public void SetHostState(bool host)
        {
            isHost = host;
            if (btnMapResearchLab != null) btnMapResearchLab.interactable = isHost;
            if (btnMapSchool != null) btnMapSchool.interactable = isHost;
        }

        public void SetMapIndex(int index)
        {
            SelectedMapIndex = Mathf.Clamp(index, 0, 1);
            UpdateVisuals();
            OnMapChanged?.Invoke(SelectedMapIndex);
            var matchStart = FindAnyObjectByType<LobbyMatchStartModule>();
            if (matchStart != null) matchStart.RefreshMatchButtonState();
        }

        private void OnMapButtonClicked(int index)
        {
            if (!isHost) return;
            SetMapIndex(index);
            Debug.Log($"<color=#00F5FF>[MapModule] Host chọn Bản đồ {index + 1}</color>");

            // Đồng bộ map sang tất cả Client qua Fusion
            var hostPlayer = LobbyPlayer3D.GetHostPlayer();
            if (hostPlayer != null)
            {
                hostPlayer.SelectedMapIndex = index;
                hostPlayer.RpcSyncSelectedMap(index);
            }

            var pcs = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            if (pcs != null)
            {
                foreach (var pc in pcs)
                {
                    if (pc != null && pc.Object != null && pc.Object.HasStateAuthority)
                    {
                        pc.SelectedMapIndex = index;
                        pc.RPC_SetSelectedMap(index);
                        break;
                    }
                }
            }
        }

        public void UpdateVisuals()
        {
            bool isMap0 = SelectedMapIndex == 0;

            // 1. Viền sáng bao quanh Map đã chọn
            if (highlightLab != null) highlightLab.SetActive(isMap0);
            if (highlightSchool != null) highlightSchool.SetActive(!isMap0);

            // Đổi màu viền sang Vàng / Cyan nổi bật
            if (btnMapResearchLab != null)
            {
                var borderImg = btnMapResearchLab.GetComponent<Image>();
                if (borderImg != null) borderImg.color = isMap0 ? new Color(1f, 0.85f, 0.2f, 1f) : new Color(0.2f, 0.3f, 0.4f, 0.5f);
            }
            if (btnMapSchool != null)
            {
                var borderImg = btnMapSchool.GetComponent<Image>();
                if (borderImg != null) borderImg.color = !isMap0 ? new Color(1f, 0.85f, 0.2f, 1f) : new Color(0.2f, 0.3f, 0.4f, 0.5f);
            }

            // 2. Chữ và Huy hiệu Badge (ĐÃ CHỌN / KHUYÊN DÙNG)
            if (badgeLab != null)
            {
                var img = badgeLab.GetComponent<Image>();
                if (img != null) img.color = isMap0 ? new Color(0.85f, 0.65f, 0.05f, 0.95f) : new Color(0.15f, 0.2f, 0.25f, 0.85f);
            }
            if (txtBadgeLab != null)
            {
                txtBadgeLab.text = isMap0 ? "ĐÃ CHỌN" : "KHUYÊN DÙNG";
                txtBadgeLab.color = isMap0 ? Color.white : new Color(0.7f, 0.8f, 0.9f, 0.85f);
            }

            bool map2Purchased = LobbyShopManager.IsMapPurchased(1);

            if (badgeSchool != null)
            {
                var img = badgeSchool.GetComponent<Image>();
                if (img != null)
                {
                    if (!map2Purchased)
                    {
                        img.color = new Color(0.6f, 0.15f, 0.15f, 0.95f); // Đỏ cảnh báo chưa mua
                    }
                    else
                    {
                        img.color = !isMap0 ? new Color(0.85f, 0.65f, 0.05f, 0.95f) : new Color(0.15f, 0.2f, 0.25f, 0.85f);
                    }
                }
            }
            if (txtBadgeSchool != null)
            {
                if (!map2Purchased)
                {
                    txtBadgeSchool.text = "CHƯA MUA";
                    txtBadgeSchool.color = new Color(1f, 0.7f, 0.7f, 1f);
                }
                else
                {
                    txtBadgeSchool.text = !isMap0 ? "ĐÃ CHỌN" : "ĐÃ SỞ HỮU";
                    txtBadgeSchool.color = !isMap0 ? Color.white : new Color(0.7f, 0.8f, 0.9f, 0.85f);
                }
            }
        }
    }
}
