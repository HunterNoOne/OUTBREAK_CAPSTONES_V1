using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Quản lý chế độ Xem trước / Bay 3D (Free-Cam Preview) cho các Map trong Shop trước khi mua.
    /// </summary>
    public class MapPreviewManager : MonoBehaviour
    {
        public static MapPreviewManager Instance { get; private set; }

        private string returnSceneName;
        private string previewMapTitle;
        private Camera previewCam;
        private float yaw;
        private float pitch = 15f;
        private readonly System.Collections.Generic.List<Canvas> hiddenCanvases = new();

        [Header("Free-Cam Settings")]
        [SerializeField] private float moveSpeed = 18f;
        [SerializeField] private float fastMultiplier = 2.5f;
        [SerializeField] private float lookSensitivity = 2.5f;

        public static void StartPreview(int mapIndex, string mapTitle = "")
        {
            var mapInfo = MapDatabase.GetMap(mapIndex);
            if (mapInfo == null || string.IsNullOrEmpty(mapInfo.ScenePath))
            {
                Debug.LogWarning($"[MapPreviewManager] Không tìm thấy ScenePath cho Map {mapIndex}!");
                return;
            }

            if (Instance != null)
            {
                Destroy(Instance.gameObject);
            }

            var go = new GameObject("MapPreviewManager");
            Instance = go.AddComponent<MapPreviewManager>();
            DontDestroyOnLoad(go);

            Instance.returnSceneName = SceneManager.GetActiveScene().name;
            Instance.previewMapTitle = string.IsNullOrEmpty(mapTitle) ? mapInfo.MapName : mapTitle;

            SceneManager.sceneLoaded += Instance.OnPreviewSceneLoaded;
            SceneManager.LoadScene(mapInfo.ScenePath, LoadSceneMode.Single);
        }

        private void OnPreviewSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= OnPreviewSceneLoaded;

            hiddenCanvases.Clear();
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (c != null)
                {
                    c.enabled = false;
                    hiddenCanvases.Add(c);
                }
            }

            SetupPreviewCamera();
            BuildPreviewOverlayUI();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void SetupPreviewCamera()
        {
            // Tắt các camera & AudioListener cũ trong scene để tránh xung đột
            foreach (var cam in FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (cam.gameObject != gameObject)
                    cam.enabled = false;
            }
            foreach (var al in FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (al.gameObject != gameObject)
                    al.enabled = false;
            }

            var camGo = new GameObject("Preview_FreeCam");
            camGo.transform.SetParent(transform);
            previewCam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();

            // Đặt vị trí trên cao nhìn bao quát map
            previewCam.transform.position = new Vector3(0f, 25f, -30f);
            previewCam.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            previewCam.farClipPlane = 1000f;
        }

        private void Update()
        {
            if (previewCam == null) return;

            var mouse = Mouse.current;
            var kb = Keyboard.current;

            // Giữ chuột phải để xoay góc nhìn 3D
            if (mouse != null && mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * lookSensitivity * 0.1f;
                pitch -= delta.y * lookSensitivity * 0.1f;
                pitch = Mathf.Clamp(pitch, -85f, 85f);
                previewCam.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }

            // WASD / QE để bay quanh map, ESC để quay lại sảnh
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    ReturnToLobby();
                    return;
                }

                float speed = moveSpeed * (kb.leftShiftKey.isPressed ? fastMultiplier : 1f);
                Vector3 move = Vector3.zero;
                if (kb.wKey.isPressed) move += previewCam.transform.forward;
                if (kb.sKey.isPressed) move -= previewCam.transform.forward;
                if (kb.dKey.isPressed) move += previewCam.transform.right;
                if (kb.aKey.isPressed) move -= previewCam.transform.right;
                if (kb.eKey.isPressed) move += Vector3.up;
                if (kb.qKey.isPressed) move -= Vector3.up;

                previewCam.transform.position += move * (speed * Time.unscaledDeltaTime);
            }
        }

        private void BuildPreviewOverlayUI()
        {
            // Đảm bảo luôn có EventSystem để nút bấm hoạt động
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var esGo = new GameObject("Preview_EventSystem");
                esGo.transform.SetParent(transform);
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<InputSystemUIInputModule>();
            }

            var canvasGo = new GameObject("Preview_Overlay_Canvas");
            canvasGo.transform.SetParent(transform);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;
            canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Nút Quay lại sảnh tối giản ở góc trên phải
            var btnGo = new GameObject("Btn_BackToLobby");
            btnGo.transform.SetParent(canvasGo.transform, false);
            var btnImg = btnGo.AddComponent<Image>();
            btnImg.color = new Color(0.84f, 0.19f, 0.19f, 0.92f);
            var btn = btnGo.AddComponent<Button>();
            btn.onClick.AddListener(ReturnToLobby);
            var btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(1f, 1f);
            btnRt.anchorMax = new Vector2(1f, 1f);
            btnRt.pivot = new Vector2(1f, 1f);
            btnRt.anchoredPosition = new Vector2(-20f, -20f);
            btnRt.sizeDelta = new Vector2(150f, 40f);

            var btnTxtGo = new GameObject("Text");
            btnTxtGo.transform.SetParent(btnGo.transform, false);
            var btnTxt = btnTxtGo.AddComponent<TextMeshProUGUI>();
            btnTxt.text = "QUAY LẠI";
            btnTxt.fontSize = 16;
            btnTxt.fontStyle = FontStyles.Bold;
            btnTxt.color = Color.white;
            btnTxt.alignment = TextAlignmentOptions.Center;
            var btnTxtRt = btnTxtGo.GetComponent<RectTransform>();
            btnTxtRt.anchorMin = Vector2.zero;
            btnTxtRt.anchorMax = Vector2.one;
            btnTxtRt.offsetMin = Vector2.zero;
            btnTxtRt.offsetMax = Vector2.zero;

            // Hướng dẫn nhỏ gọn ở cạnh dưới
            var txtGo = new GameObject("Txt_Hint");
            txtGo.transform.SetParent(canvasGo.transform, false);
            var txt = txtGo.AddComponent<TextMeshProUGUI>();
            txt.text = $"{previewMapTitle}  •  WASD/QE: Bay  •  Chuột phải: Xoay  •  Shift: Nhanh  •  ESC: Thoát";
            txt.fontSize = 15;
            txt.color = new Color(1f, 1f, 1f, 0.8f);
            txt.alignment = TextAlignmentOptions.Center;
            txt.raycastTarget = false;
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(0.5f, 0f);
            txtRt.anchorMax = new Vector2(0.5f, 0f);
            txtRt.pivot = new Vector2(0.5f, 0f);
            txtRt.anchoredPosition = new Vector2(0f, 14f);
            txtRt.sizeDelta = new Vector2(700f, 28f);
        }

        public void ReturnToLobby()
        {
            foreach (var c in hiddenCanvases)
            {
                if (c != null) c.enabled = true;
            }
            hiddenCanvases.Clear();

            string target = string.IsNullOrEmpty(returnSceneName) ? "Trieu_Lobby_V3" : returnSceneName;
            Instance = null;
            Destroy(gameObject);
            SceneManager.LoadScene(target, LoadSceneMode.Single);
        }
    }
}
