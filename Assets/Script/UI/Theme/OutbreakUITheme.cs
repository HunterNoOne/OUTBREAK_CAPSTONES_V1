using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.UI
{
    /// <summary>
    /// Centralized Design Tokens for OUTBREAK UI (based on UI_Kit & UI_Kit_2).
    /// Stored at Assets/Resources/UI/OutbreakUITheme.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "OutbreakUITheme", menuName = "Outbreak/UI Theme", order = 1)]
    public class OutbreakUITheme : ScriptableObject
    {
        public const string ResourcesPath = "UI/OutbreakUITheme";

        [Header("Color Palette (Design Tokens)")]
        [Tooltip("Main dark background (#22262A)")]
        public Color colorBackground = new Color32(0x22, 0x26, 0x2A, 0xFF);

        [Tooltip("Panel / frame surface (#2E3338)")]
        public Color colorPanel = new Color32(0x2E, 0x33, 0x38, 0xFF);

        [Tooltip("Primary warm off-white text (#E8E4D8)")]
        public Color colorText = new Color32(0xE8, 0xE4, 0xD8, 0xFF);

        [Tooltip("Muted secondary text / placeholder (#9AA0A6)")]
        public Color colorTextMuted = new Color32(0x9A, 0xA0, 0xA6, 0xFF);

        [Tooltip("Dark ink text for amber/primary buttons (#181B1E)")]
        public Color colorTextDark = new Color32(0x18, 0x1B, 0x1E, 0xFF);

        [Tooltip("Primary amber accent (#E0A82E)")]
        public Color colorPrimary = new Color32(0xE0, 0xA8, 0x2E, 0xFF);

        [Tooltip("Success / good / health (#5BAA5A)")]
        public Color colorGood = new Color32(0x5B, 0xAA, 0x5A, 0xFF);

        [Tooltip("Danger / error / destructive (#B83A2E)")]
        public Color colorDanger = new Color32(0xB8, 0x3A, 0x2E, 0xFF);

        [Header("Typography (TMP SDF Fonts)")]
        public TMP_FontAsset fontHeading;
        public TMP_FontAsset fontBody;
        public TMP_FontAsset fontLed;

        [Header("Core Surfaces & Frames (9-Slice)")]
        public Sprite panel;
        public Sprite header;
        public Sprite screen;
        public Sprite card;
        public Sprite cardOn;
        public Sprite tab;
        public Sprite tabSelected;
        public Sprite alert;
        public Sprite tile;
        public Sprite slot;
        public Sprite slotSelected;

        [Header("Buttons (9-Slice + Sprite Swap)")]
        public Sprite btnPrimary;
        public Sprite btnPrimaryPressed;
        public Sprite btnNormal;
        public Sprite btnNormalPressed;
        public Sprite btnDanger;
        public Sprite btnDangerPressed;
        public Sprite btnDisabled;

        [Header("Icon Buttons")]
        public Sprite btnClose;
        public Sprite btnPlus;
        public Sprite btnMinus;
        public Sprite btnNext;
        public Sprite btnPrev;

        [Header("Bars & Sliders")]
        public Sprite barFrame;
        public Sprite barFillHealth;
        public Sprite barFillStamina;
        public Sprite sliderTrack;
        public Sprite sliderFill;
        public Sprite sliderHandle;

        [Header("Icons")]
        public Sprite iconBag;
        public Sprite iconBolt;
        public Sprite iconCart;
        public Sprite iconCheck;
        public Sprite iconClose;
        public Sprite iconCoin;
        public Sprite iconDoc;
        public Sprite iconGear;
        public Sprite iconHeart;
        public Sprite iconLock;
        public Sprite iconMic;

        [Header("Indicators & Dots")]
        public Sprite dot;
        public Sprite dotOff;
        public Sprite ledOn;
        public Sprite ledOff;
        public Sprite ledError;

        [Header("Circuit / Generator Pipes (UI_Kit_2)")]
        public Sprite pipeStraightOff;
        public Sprite pipeStraightOn;
        public Sprite pipeElbowOff;
        public Sprite pipeElbowOn;
        public Sprite pipeTeeOff;
        public Sprite pipeTeeOn;
        public Sprite pipeIn;
        public Sprite pipeOut;

        public static OutbreakUITheme Load()
        {
            return Resources.Load<OutbreakUITheme>(ResourcesPath);
        }

        /// <summary>
        /// Configures a Button with tactile SpriteSwap transitions using UI_Kit sprites.
        /// </summary>
        public void ApplyPrimaryButton(Button button, Image targetGraphic)
        {
            ApplyButtonSprites(button, targetGraphic, btnPrimary, btnPrimaryPressed, btnDisabled);
        }

        public void ApplyNormalButton(Button button, Image targetGraphic)
        {
            ApplyButtonSprites(button, targetGraphic, btnNormal, btnNormalPressed, btnDisabled);
        }

        public void ApplyDangerButton(Button button, Image targetGraphic)
        {
            ApplyButtonSprites(button, targetGraphic, btnDanger, btnDangerPressed, btnDisabled);
        }

        private static void ApplyButtonSprites(Button button, Image targetGraphic, Sprite normal, Sprite pressed, Sprite disabled)
        {
            if (button == null || targetGraphic == null) return;

            targetGraphic.sprite = normal;
            targetGraphic.type = Image.Type.Sliced;
            targetGraphic.color = Color.white;

            button.targetGraphic = targetGraphic;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = normal,
                pressedSprite = pressed != null ? pressed : normal,
                selectedSprite = normal,
                disabledSprite = disabled != null ? disabled : normal
            };
        }
    }
}
