using System;
using OUTBREAK.Character;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    public class LobbyCharacterCard : MonoBehaviour
    {
        private static readonly Color ColorSelectedBg = new Color(0.06f, 0.28f, 0.38f, 0.96f);
        private static readonly Color ColorDefaultBg = new Color(0.03f, 0.10f, 0.16f, 0.88f);
        private static readonly Color ColorBadgeEquippedBg = new Color(0f, 1f, 0.64f, 1f);
        private static readonly Color ColorBadgeOwnedBg = new Color(0.05f, 0.16f, 0.25f, 0.95f);
        private static readonly Color ColorBadgeLockedBg = new Color(0.35f, 0.08f, 0.12f, 0.95f);
        private static readonly Color ColorCyan = new Color(0f, 0.96f, 1f, 1f);

        [SerializeField] private Button btnSelect;
        [SerializeField] private Image imgBorder;
        [SerializeField] private RawImage imgPortrait;
        [SerializeField] private Image imgThumbnail;
        [SerializeField] private Image imgBadgeBg;
        [SerializeField] private TextMeshProUGUI txtBadge;
        [SerializeField] private TextMeshProUGUI txtName;

        private CharacterDefinition _definition;
        private Action<CharacterDefinition> _onSelected;
        private Vector3 _targetScale = Vector3.one;

        public string CharacterId => _definition != null ? _definition.characterId : string.Empty;

        private void Update()
        {
            if (transform.localScale != _targetScale)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Time.unscaledDeltaTime * 14f);
            }
        }

        public void Initialize(CharacterDefinition definition, Action<CharacterDefinition> onSelected)
        {
            _definition = definition;
            _onSelected = onSelected;

            if (txtName != null && definition != null)
            {
                txtName.text = definition.displayName.ToUpperInvariant();
            }

            if (imgThumbnail != null && definition != null && definition.thumbnail != null)
            {
                imgThumbnail.sprite = definition.thumbnail;
                imgThumbnail.enabled = true;
                if (imgPortrait != null) imgPortrait.gameObject.SetActive(false);
            }

            if (btnSelect != null)
            {
                btnSelect.onClick.RemoveAllListeners();
                btnSelect.onClick.AddListener(() => _onSelected?.Invoke(_definition));
            }
        }

        public void SetPortraitTexture(Texture texture)
        {
            if (imgPortrait == null || texture == null) return;
            if (imgThumbnail != null && imgThumbnail.sprite != null) return;

            imgPortrait.texture = texture;
            imgPortrait.color = Color.white;
            imgPortrait.gameObject.SetActive(true);
        }

        public void UpdateVisualState(bool isSelected, bool isEquipped, bool isOwned)
        {
            _targetScale = isSelected ? new Vector3(1.025f, 1.025f, 1f) : Vector3.one;

            if (imgBorder != null)
            {
                imgBorder.color = isSelected ? ColorSelectedBg : ColorDefaultBg;
            }

            if (txtBadge != null)
            {
                if (!isOwned)
                {
                    txtBadge.text = "LOCKED";
                    txtBadge.color = new Color(1f, 0.65f, 0.65f, 1f);
                }
                else if (isEquipped)
                {
                    txtBadge.text = "EQUIPPED";
                    txtBadge.color = new Color(0.02f, 0.05f, 0.09f, 1f);
                }
                else
                {
                    txtBadge.text = "OWNED";
                    txtBadge.color = ColorCyan;
                }
            }

            if (imgBadgeBg != null)
            {
                imgBadgeBg.color = !isOwned
                    ? ColorBadgeLockedBg
                    : (isEquipped ? ColorBadgeEquippedBg : ColorBadgeOwnedBg);
            }
        }
    }
}
