using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OUTBREAK.UI
{
    /// <summary>
    /// Dark Stylized Sci-Fi Enhancer for Dat_Login scene.
    /// Sets up Camera, Lighting, Character visual, and formats the Canvas to 1920x1080 FullHD
    /// matching the dark stylized login mockup 100%. (NO OTP on Login Tab).
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(-50)]
    public class DarkStylizedLoginEnhancer : MonoBehaviour
    {
        private void OnEnable()
        {
            ApplyEnhancements();
        }

        private void Start()
        {
            ApplyEnhancements();
        }

        [ContextMenu("Refresh Dark Stylized Login UI")]
        public void ApplyEnhancements()
        {
            SetupCameraAndLights();
            SetupCanvasScaler();
            SetupBackgroundAndLogo();
            SetupCardVisuals();
        }

        private void SetupCameraAndLights()
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.04f, 0.06f, 0.09f, 1f);
                cam.transform.position = new Vector3(-0.35f, 1.1f, -2.8f);
                cam.transform.rotation = Quaternion.Euler(4f, 8f, 0f);
                cam.fieldOfView = 46f;
            }

            GameObject lightObj = GameObject.Find("LoginSpotlight");
            if (lightObj == null) lightObj = new GameObject("LoginSpotlight");
            Light spot = lightObj.GetComponent<Light>();
            if (spot == null) spot = lightObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 8f;
            spot.spotAngle = 60f;
            spot.color = new Color(0.65f, 0.9f, 1f, 1f);
            spot.intensity = 2.4f;
            lightObj.transform.position = new Vector3(-1f, 3.2f, -1.2f);
            lightObj.transform.rotation = Quaternion.Euler(60f, 30f, 0f);
        }

        private void SetupCanvasScaler()
        {
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null) return;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        private void SetupBackgroundAndLogo()
        {
            Sprite sprLogo = Resources.Load<Sprite>("UI/spr_logo_outbreak");
            GameObject logoObj = GameObject.Find("ImgOutbreakLogo");
            if (logoObj != null && sprLogo != null)
            {
                Image logoImg = logoObj.GetComponent<Image>();
                if (logoImg != null)
                {
                    logoImg.sprite = sprLogo;
                    logoImg.preserveAspect = true;
                    logoImg.color = Color.white;
                }
            }
        }

        private void SetupCardVisuals()
        {
            Sprite sprPanel = Resources.Load<Sprite>("UI/spr_panel_glass_neon");
            Sprite sprBtnGreen = Resources.Load<Sprite>("UI/spr_btn_ready_green");
            Sprite sprBtnGoogle = Resources.Load<Sprite>("UI/spr_btn_google");

            GameObject cardObj = GameObject.Find("LoginCardPanel");
            if (cardObj != null && sprPanel != null)
            {
                Image cardImg = cardObj.GetComponent<Image>();
                if (cardImg != null)
                {
                    cardImg.sprite = sprPanel;
                    cardImg.type = Image.Type.Sliced;
                }
            }

            GameObject submitBtn = GameObject.Find("BtnLoginSubmit");
            if (submitBtn != null && sprBtnGreen != null)
            {
                Image btnImg = submitBtn.GetComponent<Image>();
                if (btnImg != null)
                {
                    btnImg.sprite = sprBtnGreen;
                    btnImg.type = Image.Type.Sliced;
                }
            }

            GameObject googleBtn = GameObject.Find("BtnGoogleLogin");
            if (googleBtn != null && sprBtnGoogle != null)
            {
                Image gImg = googleBtn.GetComponent<Image>();
                if (gImg != null)
                {
                    gImg.sprite = sprBtnGoogle;
                    gImg.type = Image.Type.Sliced;
                }
            }
        }
    }
}
