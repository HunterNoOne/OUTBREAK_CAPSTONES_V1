using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Interactive controller for toggling between Map 1 and Map 2 cards in Lobby UI.
    /// Highlights selected card with glowing Cyan Neon border and subdues the inactive card.
    /// </summary>
    public class LobbyMapSelectionToggle : MonoBehaviour
    {
        [Header("Map Cards")]
        [SerializeField] private Button btnMap1;
        [SerializeField] private Button btnMap2;

        [Header("Borders / Highlights")]
        [SerializeField] private Image imgMap1Border;
        [SerializeField] private Image imgMap2Border;

        [Header("Badges")]
        [SerializeField] private TextMeshProUGUI txtBadgeMap1;
        [SerializeField] private TextMeshProUGUI txtBadgeMap2;
        [SerializeField] private Image imgBadgeMap1;
        [SerializeField] private Image imgBadgeMap2;

        public static readonly Color ActiveCyanBorder = new Color(0.0f, 0.96f, 1.0f, 1.0f);
        public static readonly Color InactiveDarkBorder = new Color(0.20f, 0.30f, 0.42f, 0.45f);

        public static readonly Color ActiveBadgeBg = new Color(0.05f, 0.55f, 0.60f, 0.95f);
        public static readonly Color InactiveBadgeBg = new Color(0.12f, 0.18f, 0.25f, 0.85f);

        [SerializeField] private int currentMapIndex = 0;
        public int CurrentMapIndex => currentMapIndex;

        public void Setup(Button b1, Button b2, Image border1, Image border2, TextMeshProUGUI badgeTxt1, TextMeshProUGUI badgeTxt2, Image badgeBg1, Image badgeBg2)
        {
            btnMap1 = b1;
            btnMap2 = b2;
            imgMap1Border = border1;
            imgMap2Border = border2;
            txtBadgeMap1 = badgeTxt1;
            txtBadgeMap2 = badgeTxt2;
            imgBadgeMap1 = badgeBg1;
            imgBadgeMap2 = badgeBg2;

            UpdateVisuals();
        }

        private void Start()
        {
            UpdateVisuals();
        }

        public void SelectMap(int index)
        {
            currentMapIndex = index;
            UpdateVisuals();

            // Sync with MapSelectionUI in scene if available
            var mapUI = UnityEngine.Object.FindAnyObjectByType<MapSelectionUI>();
            if (mapUI != null)
            {
                mapUI.SelectedMapIndex = index;
            }

            var mapMod = UnityEngine.Object.FindAnyObjectByType<LobbyMapModule>();
            if (mapMod != null)
            {
                mapMod.SetMapIndex(index);
            }
        }

        public void SetMapIndexVisualOnly(int index)
        {
            currentMapIndex = index;
            UpdateVisuals();
        }

        public void UpdateVisuals()
        {
            try
            {
                if (btnMap1 != null) btnMap1.transition = Selectable.Transition.None;
                if (btnMap2 != null) btnMap2.transition = Selectable.Transition.None;

                bool isMap1 = currentMapIndex == 0;

                // 1. Sub-object toggles: Selection_Outline
                if (btnMap1 != null)
                {
                    Transform out1 = btnMap1.transform.Find("Selection_Outline") ?? btnMap1.transform.Find("Selection_Border");
                    if (out1 != null) out1.gameObject.SetActive(isMap1);

                    Transform badge1 = btnMap1.transform.Find("Badge");
                    if (badge1 != null)
                    {
                        var txt = badge1.GetComponentInChildren<TextMeshProUGUI>(true);
                        if (txt != null)
                        {
                            txt.text = isMap1 ? "ĐÃ CHỌN" : "KHUYÊN DÙNG";
                            txt.color = isMap1 ? Color.white : new Color(0.7f, 0.8f, 0.9f, 0.85f);
                        }
                        var img = badge1.GetComponent<Image>();
                        if (img != null) img.color = isMap1 ? ActiveBadgeBg : InactiveBadgeBg;
                    }
                }

                if (btnMap2 != null)
                {
                    Transform out2 = btnMap2.transform.Find("Selection_Outline") ?? btnMap2.transform.Find("Selection_Border");
                    if (out2 != null) out2.gameObject.SetActive(!isMap1);

                    Transform badge2 = btnMap2.transform.Find("Badge");
                    if (badge2 != null)
                    {
                        var txt = badge2.GetComponentInChildren<TextMeshProUGUI>(true);
                        if (txt != null)
                        {
                            txt.text = !isMap1 ? "ĐÃ CHỌN" : "THỬ THÁCH";
                            txt.color = !isMap1 ? Color.white : new Color(0.7f, 0.8f, 0.9f, 0.85f);
                        }
                        var img = badge2.GetComponent<Image>();
                        if (img != null) img.color = !isMap1 ? ActiveBadgeBg : InactiveBadgeBg;
                    }
                }

                if (imgMap1Border != null)
                    imgMap1Border.color = isMap1 ? ActiveCyanBorder : InactiveDarkBorder;

                if (imgMap2Border != null)
                    imgMap2Border.color = !isMap1 ? ActiveCyanBorder : InactiveDarkBorder;

                if (imgBadgeMap1 != null)
                    imgBadgeMap1.color = isMap1 ? ActiveBadgeBg : InactiveBadgeBg;

                if (imgBadgeMap2 != null)
                    imgBadgeMap2.color = !isMap1 ? ActiveBadgeBg : InactiveBadgeBg;

                if (txtBadgeMap1 != null)
                {
                    txtBadgeMap1.text = isMap1 ? "ĐÃ CHỌN" : "KHUYÊN DÙNG";
                    txtBadgeMap1.color = isMap1 ? Color.white : new Color(0.7f, 0.8f, 0.9f, 0.85f);
                }

                if (txtBadgeMap2 != null)
                {
                    txtBadgeMap2.text = !isMap1 ? "ĐÃ CHỌN" : "THỬ THÁCH";
                    txtBadgeMap2.color = !isMap1 ? Color.white : new Color(0.7f, 0.8f, 0.9f, 0.85f);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LobbyMapSelectionToggle] UpdateVisuals error: {ex.Message}");
            }
        }
    }
}
