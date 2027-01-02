using System;
using OUTBREAK.UI;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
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

        private void OnEnable()
        {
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
            Debug.Log($"<color=#00F5FF>[MapModule] Host choose map {index + 1}</color>");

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
            var theme = OutbreakUITheme.Load();

            if (highlightLab != null) highlightLab.SetActive(isMap0);
            if (highlightSchool != null) highlightSchool.SetActive(!isMap0);

            ApplyMapCardState(btnMapResearchLab, isMap0, theme);
            ApplyMapCardState(btnMapSchool, !isMap0, theme);

            if (badgeLab != null)
            {
                var img = badgeLab.GetComponent<Image>();
                if (img != null)
                {
                    if (theme != null && theme.btnPrimary != null && theme.screen != null)
                    {
                        img.sprite = isMap0 ? theme.btnPrimary : theme.screen;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                    else
                    {
                        img.color = isMap0 ? new Color32(0xE0, 0xA8, 0x2E, 0xFF) : new Color32(0x22, 0x26, 0x2A, 0xE6);
                    }
                }
            }
            if (txtBadgeLab != null)
            {
                txtBadgeLab.text = isMap0 ? "SELECTED" : "SELECT";
                txtBadgeLab.color = isMap0
                    ? (theme != null ? theme.colorTextDark : new Color32(0x18, 0x1B, 0x1E, 0xFF))
                    : (theme != null ? theme.colorTextMuted : new Color32(0x9A, 0xA0, 0xA6, 0xFF));
            }

            bool map2Purchased = LobbyShopManager.IsMapPurchased(1);

            if (badgeSchool != null)
            {
                var img = badgeSchool.GetComponent<Image>();
                if (img != null)
                {
                    if (!map2Purchased)
                    {
                        if (theme != null && theme.btnDanger != null)
                        {
                            img.sprite = theme.btnDanger;
                            img.type = Image.Type.Sliced;
                            img.color = Color.white;
                        }
                        else img.color = new Color32(0xB8, 0x3A, 0x2E, 0xFF);
                    }
                    else if (theme != null && theme.btnPrimary != null && theme.screen != null)
                    {
                        img.sprite = !isMap0 ? theme.btnPrimary : theme.screen;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                    else
                    {
                        img.color = !isMap0 ? new Color32(0xE0, 0xA8, 0x2E, 0xFF) : new Color32(0x22, 0x26, 0x2A, 0xE6);
                    }
                }
            }
            if (txtBadgeSchool != null)
            {
                if (!map2Purchased)
                {
                    txtBadgeSchool.text = "LOCKED";
                    txtBadgeSchool.color = theme != null ? theme.colorText : Color.white;
                }
                else
                {
                    txtBadgeSchool.text = !isMap0 ? "SELECTED" : "SELECT";
                    txtBadgeSchool.color = !isMap0
                        ? (theme != null ? theme.colorTextDark : new Color32(0x18, 0x1B, 0x1E, 0xFF))
                        : (theme != null ? theme.colorTextMuted : new Color32(0x9A, 0xA0, 0xA6, 0xFF));
                }
            }
        }

        private static void ApplyMapCardState(Button btn, bool selected, OutbreakUITheme theme)
        {
            if (btn == null) return;
            var borderImg = btn.GetComponent<Image>();
            if (borderImg != null)
            {
                if (theme != null && theme.slotSelected != null && theme.slot != null)
                {
                    borderImg.sprite = selected ? theme.slotSelected : theme.slot;
                    borderImg.type = Image.Type.Sliced;
                    borderImg.color = Color.white;
                }
                else
                {
                    borderImg.color = selected ? new Color32(0xE0, 0xA8, 0x2E, 0xFF) : new Color32(0x2E, 0x33, 0x38, 0xCC);
                }
            }
        }
    }
}
