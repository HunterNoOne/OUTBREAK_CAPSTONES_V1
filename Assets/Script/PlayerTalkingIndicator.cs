using UnityEngine;
using TMPro;
using UnityEngine.UI;
using OUTBREAK.Game;

/// <summary>
/// PlayerTalkingIndicator — HUD hiển thị biểu tượng Mic và Tên trên đầu nhân vật (3D World-Space Billboard).
/// - Tự động đồng bộ trạng thái nói qua mạng nhờ VivoxVoiceManager.IsSpeaking.
/// - TỰ ĐỘNG KHỞI TẠO (Auto-Setup) giao diện 3D World Space nếu Prefab bị thiếu hoặc chưa kéo thả trong Inspector.
/// - Hiệu ứng nhịp sóng âm (pulsing scale & wave bars) sống động khi đang nói.
/// - Đổi màu thông minh: Xanh ngọc Emerald (Survivor/DCA) / Đỏ thẫm máu (Infected).
/// - Ẩn đối với góc nhìn thứ nhất của chính bản thân (tránh che tầm mắt gameplay), hiển thị rõ ràng cho tất cả người chơi khác.
/// - Luôn luôn xoay mặt về Camera của người nhìn (Billboard 3D).
/// </summary>
public class PlayerTalkingIndicator : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Root GameObject chứa icon — để trống script sẽ TỰ ĐỘNG TẠO")]
    [SerializeField] private GameObject iconRoot;

    [Tooltip("(Tuỳ chọn) Graphic icon mic — sẽ đổi màu và nhấp nháy khi nói")]
    [SerializeField] private Graphic micGraphic;

    [Tooltip("(Tuỳ chọn) Text tên người chơi trên đầu")]
    [SerializeField] private TextMeshProUGUI nameLabel;

    [Tooltip("(Tuỳ chọn) Outline viền để đổi màu neon")]
    [SerializeField] private Outline borderOutline;

    [Header("Cài đặt Hiển Thị")]
    [Tooltip("Độ cao của icon hiển thị trên đầu nhân vật (mét)")]
    [SerializeField] private float headHeightOffset = 2.15f;

    [Tooltip("Ẩn HUD trên đầu đối với chính bản thân ở góc nhìn thứ nhất (tránh che tâm ngắm)")]
    [SerializeField] private bool hideForLocalPlayer = true;

    [Tooltip("Thời gian giữ icon hiện sau khi ngừng nói (giây)")]
    [SerializeField] private float holdAfterRelease = 0.25f;

    [SerializeField] private Color colorSurvivor = new Color(0.09f, 0.88f, 0.60f, 1f); // Emerald Cyan
    [SerializeField] private Color colorInfected = new Color(1.0f,  0.22f, 0.22f, 1f); // Blood Red

    private VivoxVoiceManager _voiceManager;
    private PlayerState _playerState;
    private Transform _cam;
    private bool _isLocallySpeaking = false;
    private float _hideTimer = 0f;
    private Vector3 _baseScale = Vector3.one * 0.01f;

    public GameObject IconRoot => iconRoot;
    public float HeadHeightOffset => headHeightOffset;

    private void Awake()
    {
        _voiceManager = GetComponent<VivoxVoiceManager>() ?? GetComponentInParent<VivoxVoiceManager>();
        _playerState = GetComponent<PlayerState>() ?? GetComponentInParent<PlayerState>();

        // Tự động kiểm tra và sinh UI nếu chưa có
        if (iconRoot == null)
        {
            EnsureDefaultTalkingIndicator();
        }
        else
        {
            _baseScale = iconRoot.transform.localScale;
        }
    }

    private void OnEnable()
    {
        VivoxVoiceManager.OnPlayerTalkingChanged += HandleTalkingChanged;
    }

    private void OnDisable()
    {
        VivoxVoiceManager.OnPlayerTalkingChanged -= HandleTalkingChanged;
    }

    private void Start()
    {
        SetVisible(false);
    }

    private void LateUpdate()
    {
        if (_cam == null && Camera.main != null)
        {
            _cam = Camera.main.transform;
        }

        // Nếu là chính bản thân người chơi local ở góc nhìn thứ nhất -> ẩn để không che tầm mắt
        if (hideForLocalPlayer && _voiceManager != null && _voiceManager.HasInputAuthority)
        {
            if (_cam != null && Vector3.Distance(_cam.position, transform.position + Vector3.up * headHeightOffset) < 1.0f)
            {
                SetVisible(false);
                return;
            }
        }

        // Xác định trạng thái nói
        bool isSpeakingNetworked = _voiceManager != null && _voiceManager.IsSpeaking;
        bool isSpeakingLocal = _isLocallySpeaking && _hideTimer > 0f;

        if (_hideTimer > 0f)
        {
            _hideTimer -= Time.deltaTime;
        }

        bool shouldShow = isSpeakingNetworked || isSpeakingLocal;

        SetVisible(shouldShow);

        if (shouldShow && iconRoot != null && iconRoot.activeSelf)
        {
            // 1. Billboard 3D — luôn quay mặt về phía Camera của người quan sát
            if (_cam != null)
            {
                Vector3 lookDir = iconRoot.transform.position - _cam.position;
                if (lookDir.sqrMagnitude > 0.001f)
                {
                    iconRoot.transform.rotation = Quaternion.LookRotation(lookDir);
                }
            }

            // 2. Hiệu ứng nhịp đập scale nhẹ nhàng theo âm thanh
            float pulse = 1f + Mathf.PingPong(Time.time * 2.8f, 0.18f);
            iconRoot.transform.localScale = _baseScale * pulse;

            // 3. Cập nhật tên nếu có
            if (nameLabel != null && _voiceManager != null)
            {
                string sName = _voiceManager.SpeakerName.ToString();
                if (!string.IsNullOrEmpty(sName) && nameLabel.text != sName)
                {
                    nameLabel.text = sName;
                }
            }
        }
    }

    private void HandleTalkingChanged(GameObject talkerGO, bool isTalking)
    {
        bool isThisPlayer = (talkerGO == gameObject)
                         || (talkerGO == transform.root.gameObject)
                         || (_voiceManager != null && talkerGO == _voiceManager.gameObject);

        if (!isThisPlayer) return;

        if (isTalking)
        {
            _isLocallySpeaking = true;
            _hideTimer = holdAfterRelease + 0.1f;
        }
        else
        {
            _hideTimer = holdAfterRelease;
        }
    }

    private void SetVisible(bool visible)
    {
        if (iconRoot != null && iconRoot.activeSelf != visible)
        {
            iconRoot.SetActive(visible);
        }

        if (visible)
        {
            bool isInfected = _playerState != null && _playerState.IsInfected;
            Color themeColor = isInfected ? colorInfected : colorSurvivor;

            if (micGraphic != null) micGraphic.color = themeColor;
            if (borderOutline != null) borderOutline.effectColor = new Color(themeColor.r, themeColor.g, themeColor.b, 0.85f);
        }
    }

    /// <summary>
    /// Tự động khởi tạo hệ thống HUD 3D World Space trên đầu nhân vật nếu chưa có sẵn trong Prefab.
    /// </summary>
    public void EnsureDefaultTalkingIndicator()
    {
        // Kiểm tra xem đã có object con chưa
        Transform existing = transform.Find("VoiceTalkingIndicator") ?? transform.Find("TalkingIndicator");
        if (existing != null)
        {
            iconRoot = existing.gameObject;
            micGraphic = existing.GetComponentInChildren<Graphic>();
            nameLabel = existing.GetComponentInChildren<TextMeshProUGUI>();
            borderOutline = existing.GetComponentInChildren<Outline>();
            _baseScale = iconRoot.transform.localScale;
            return;
        }

        // 1. Tạo Canvas World-Space trên đầu nhân vật
        GameObject root = new GameObject("VoiceTalkingIndicator");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(0f, headHeightOffset, 0f);

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 50;

        RectTransform rootRT = root.GetComponent<RectTransform>();
        rootRT.sizeDelta = new Vector2(170, 46);
        rootRT.localScale = Vector3.one * 0.01f; // 1.7m x 0.46m trong thế giới 3D
        _baseScale = rootRT.localScale;

        var scaler = root.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;

        // 2. Nền kính mờ Sci-Fi bo góc (Pill background)
        GameObject bgGO = new GameObject("BG_Pill");
        bgGO.transform.SetParent(root.transform, false);
        RectTransform bgRT = bgGO.AddComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.sizeDelta = Vector2.zero;

        Image bgImg = bgGO.AddComponent<Image>();
        bgImg.color = new Color(0.04f, 0.08f, 0.16f, 0.88f);

        borderOutline = bgGO.AddComponent<Outline>();
        borderOutline.effectColor = new Color(colorSurvivor.r, colorSurvivor.g, colorSurvivor.b, 0.85f);
        borderOutline.effectDistance = new Vector2(1.5f, -1.5f);

        // 3. Icon Mic 🎙️
        GameObject iconGO = new GameObject("MicIcon");
        iconGO.transform.SetParent(root.transform, false);
        RectTransform iconRT = iconGO.AddComponent<RectTransform>();
        iconRT.anchorMin = new Vector2(0f, 0.5f);
        iconRT.anchorMax = new Vector2(0f, 0.5f);
        iconRT.pivot = new Vector2(0f, 0.5f);
        iconRT.anchoredPosition = new Vector2(8f, 0f);
        iconRT.sizeDelta = new Vector2(28, 28);

        TextMeshProUGUI iconTxt = iconGO.AddComponent<TextMeshProUGUI>();
        iconTxt.text = "🎙️";
        iconTxt.fontSize = 18;
        iconTxt.alignment = TextAlignmentOptions.Center;
        iconTxt.color = colorSurvivor;
        micGraphic = iconTxt;

        // 4. Text Tên Người Chơi
        GameObject nameGO = new GameObject("PlayerNameText");
        nameGO.transform.SetParent(root.transform, false);
        RectTransform nameRT = nameGO.AddComponent<RectTransform>();
        nameRT.anchorMin = new Vector2(0f, 0f);
        nameRT.anchorMax = new Vector2(1f, 1f);
        nameRT.offsetMin = new Vector2(38f, 0f);
        nameRT.offsetMax = new Vector2(-8f, 0f);

        nameLabel = nameGO.AddComponent<TextMeshProUGUI>();
        nameLabel.text = "Teammate";
        nameLabel.fontSize = 15;
        nameLabel.fontStyle = FontStyles.Bold;
        nameLabel.color = Color.white;
        nameLabel.alignment = TextAlignmentOptions.Left;
        nameLabel.overflowMode = TextOverflowModes.Ellipsis;

        #if UNITY_EDITOR
        var vietFont = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/SVN-Avo_Bold_SDF.asset");
        if (vietFont != null)
        {
            nameLabel.font = vietFont;
        }
        #endif

        iconRoot = root;
        root.SetActive(false);
    }

    /// <summary>
    /// Xoá bỏ HUD cũ nếu có và tạo lại hoàn toàn mới từ đầu.
    /// </summary>
    public void ForceRebuildTalkingIndicator()
    {
        Transform existing = transform.Find("VoiceTalkingIndicator") ?? transform.Find("TalkingIndicator");
        if (existing != null)
        {
#if UNITY_EDITOR
            DestroyImmediate(existing.gameObject);
#else
            Destroy(existing.gameObject);
#endif
        }
        iconRoot = null;
        micGraphic = null;
        nameLabel = null;
        borderOutline = null;
        EnsureDefaultTalkingIndicator();
    }

#if UNITY_EDITOR
    [ContextMenu("🎙 1-Click Setup Voice HUD Trên Đầu")]
    public void EditorSetupHUD()
    {
        EnsureDefaultTalkingIndicator();
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.EditorUtility.SetDirty(gameObject);
        Debug.Log($"<color=#00FFA3>[PlayerTalkingIndicator] Đã tạo thành công Voice HUD trên đầu cho {gameObject.name}!</color>");
    }

    [ContextMenu("🔄 Tạo Lại Mới Toàn Bộ Voice HUD (Force Rebuild)")]
    public void EditorRebuildHUD()
    {
        ForceRebuildTalkingIndicator();
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.EditorUtility.SetDirty(gameObject);
        Debug.Log($"<color=#00FFA3>[PlayerTalkingIndicator] Đã tái tạo mới toàn bộ Voice HUD trên đầu cho {gameObject.name}!</color>");
    }
#endif
}
