using System.IO;
using OUTBREAK.UI;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace OUTBREAK.Editor.UI
{
    /// <summary>
    /// Automatically imports PNGs in Assets/UI/Kit/ as 2D UI Sprites with exact 9-slice borders
    /// from HUONG_DAN.txt, and builds/updates Assets/Resources/UI/OutbreakUITheme.asset.
    /// </summary>
    public class OutbreakUIKitImporter : AssetPostprocessor
    {
        private const string KitRoot = "Assets/UI/Kit/";
        private const string ThemeAssetPath = "Assets/Resources/UI/OutbreakUITheme.asset";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(KitRoot)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            string fileName = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            importer.spriteBorder = GetBorderForSprite(fileName);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            importer.SetTextureSettings(settings);
        }

        private static Vector4 GetBorderForSprite(string name)
        {
            // From UI_Kit/HUONG_DAN.txt:
            // panel 24; btn_* 16; slot* 12; bar_frame 8
            // From UI_Kit_2/HUONG_DAN.txt:
            // tile/screen/header/tab/card/alert 12; slider_track 8
            if (name == "panel" || name == "terminal_frame" || name == "ebox_panel")
                return new Vector4(24, 24, 24, 24);

            if (name.StartsWith("btn_primary") || name.StartsWith("btn_normal") ||
                name.StartsWith("btn_danger") || name == "btn_disabled")
                return new Vector4(16, 16, 16, 16);

            if (name.StartsWith("slot") || name == "tile" || name == "screen" ||
                name == "header" || name.StartsWith("tab") || name.StartsWith("card") ||
                name == "alert")
                return new Vector4(12, 12, 12, 12);

            if (name == "bar_frame" || name == "slider_track" || name == "cable_body")
                return new Vector4(8, 8, 8, 8);

            return Vector4.zero;
        }

        [MenuItem("Outbreak/UI Kit/1. Reimport UI Kit & Update Theme", false, 1)]
        public static void ReimportKitAndBuildTheme()
        {
            if (!AssetDatabase.IsValidFolder("Assets/UI/Kit"))
            {
                Debug.LogError("[OutbreakUIKitImporter] Assets/UI/Kit folder not found!");
                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/UI/Kit" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            CreateOrUpdateThemeAsset();
            Debug.Log($"[OutbreakUIKitImporter] Reimported {guids.Length} UI Kit sprites and updated {ThemeAssetPath}");
        }

        public static OutbreakUITheme CreateOrUpdateThemeAsset()
        {
            string dir = Path.GetDirectoryName(ThemeAssetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var theme = AssetDatabase.LoadAssetAtPath<OutbreakUITheme>(ThemeAssetPath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<OutbreakUITheme>();
                AssetDatabase.CreateAsset(theme, ThemeAssetPath);
            }

            // Colors from HUONG_DAN.txt
            theme.colorBackground = new Color32(0x22, 0x26, 0x2A, 0xFF);
            theme.colorPanel      = new Color32(0x2E, 0x33, 0x38, 0xFF);
            theme.colorText       = new Color32(0xE8, 0xE4, 0xD8, 0xFF);
            theme.colorTextMuted  = new Color32(0x9A, 0xA0, 0xA6, 0xFF);
            theme.colorTextDark   = new Color32(0x18, 0x1B, 0x1E, 0xFF);
            theme.colorPrimary    = new Color32(0xE0, 0xA8, 0x2E, 0xFF);
            theme.colorGood       = new Color32(0x5B, 0xAA, 0x5A, 0xFF);
            theme.colorDanger     = new Color32(0xB8, 0x3A, 0x2E, 0xFF);

            // Fonts (use crisp Roboto_Condensed for timers too — dot-matrix LED blurs at small sizes)
            theme.fontHeading = LoadAsset<TMP_FontAsset>("Assets/Fonts/Roboto_Condensed-Medium SDF.asset");
            theme.fontBody    = LoadAsset<TMP_FontAsset>("Assets/Fonts/Inter_18pt-Regular SDF.asset");
            theme.fontLed     = theme.fontHeading;

            if (theme.fontHeading == null) theme.fontHeading = TMP_Settings.defaultFontAsset;
            if (theme.fontBody == null) theme.fontBody = theme.fontHeading;

            // Core surfaces
            theme.panel        = LoadSprite("Core/panel");
            theme.header       = LoadSprite("Components/header");
            theme.screen       = LoadSprite("Components/screen");
            theme.card         = LoadSprite("Components/card");
            theme.cardOn       = LoadSprite("Components/card_on");
            theme.tab          = LoadSprite("Components/tab");
            theme.tabSelected  = LoadSprite("Components/tab_selected");
            theme.alert        = LoadSprite("Components/alert");
            theme.tile         = LoadSprite("Components/tile");
            theme.slot         = LoadSprite("Core/slot");
            theme.slotSelected = LoadSprite("Core/slot_selected");

            // Buttons
            theme.btnPrimary        = LoadSprite("Core/btn_primary");
            theme.btnPrimaryPressed = LoadSprite("Core/btn_primary_pressed");
            theme.btnNormal         = LoadSprite("Core/btn_normal");
            theme.btnNormalPressed  = LoadSprite("Core/btn_normal_pressed");
            theme.btnDanger         = LoadSprite("Core/btn_danger");
            theme.btnDangerPressed  = LoadSprite("Core/btn_danger_pressed");
            theme.btnDisabled       = LoadSprite("Core/btn_disabled");

            // Icon buttons
            theme.btnClose = LoadSprite("Components/btn_close");
            theme.btnPlus  = LoadSprite("Components/btn_plus");
            theme.btnMinus = LoadSprite("Components/btn_minus");
            theme.btnNext  = LoadSprite("Components/btn_next");
            theme.btnPrev  = LoadSprite("Components/btn_prev");

            // Bars & Sliders
            theme.barFrame       = LoadSprite("Core/bar_frame");
            theme.barFillHealth  = LoadSprite("Core/bar_fill_health");
            theme.barFillStamina = LoadSprite("Core/bar_fill_stamina");
            theme.sliderTrack    = LoadSprite("Components/slider_track");
            theme.sliderFill     = LoadSprite("Components/slider_fill");
            theme.sliderHandle   = LoadSprite("Components/slider_handle");

            // Icons
            theme.iconBag   = LoadSprite("Core/icon_bag");
            theme.iconBolt  = LoadSprite("Core/icon_bolt");
            theme.iconCart  = LoadSprite("Core/icon_cart");
            theme.iconCheck = LoadSprite("Core/icon_check");
            theme.iconClose = LoadSprite("Core/icon_close");
            theme.iconCoin  = LoadSprite("Core/icon_coin");
            theme.iconDoc   = LoadSprite("Core/icon_doc");
            theme.iconGear  = LoadSprite("Core/icon_gear");
            theme.iconHeart = LoadSprite("Core/icon_heart");
            theme.iconLock  = LoadSprite("Core/icon_lock");
            theme.iconMic   = LoadSprite("Core/icon_mic");

            // Indicators
            theme.dot      = LoadSprite("Components/dot");
            theme.dotOff   = LoadSprite("Components/dot_off");
            theme.ledOn    = LoadSprite("Components/led_on");
            theme.ledOff   = LoadSprite("Components/led_off");
            theme.ledError = LoadSprite("Components/led_error");

            // Pipes
            theme.pipeStraightOff = LoadSprite("Components/pipe_straight_off");
            theme.pipeStraightOn  = LoadSprite("Components/pipe_straight_on");
            theme.pipeElbowOff    = LoadSprite("Components/pipe_elbow_off");
            theme.pipeElbowOn     = LoadSprite("Components/pipe_elbow_on");
            theme.pipeTeeOff      = LoadSprite("Components/pipe_tee_off");
            theme.pipeTeeOn       = LoadSprite("Components/pipe_tee_on");
            theme.pipeIn          = LoadSprite("Components/pipe_in");
            theme.pipeOut         = LoadSprite("Components/pipe_out");

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return theme;
        }

        private static Sprite LoadSprite(string relativeNoExt)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{KitRoot}{relativeNoExt}.png");
        }

        private static T LoadAsset<T>(string path) where T : Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(path);
        }
    }
}
