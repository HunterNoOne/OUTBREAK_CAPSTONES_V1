using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// PlayerTalkingIndicator — Icon nổi trên đầu player khi đang nói.
///
/// CÁCH SETUP TRONG UNITY EDITOR:
/// 1. Mở PlayerPrefab và InfectedPrefab
/// 2. Tạo GameObject con, đặt tên "TalkingIndicator"
/// 3. Thêm Canvas (World Space) vào TalkingIndicator
///    - Render Mode: World Space
///    - Width: 1, Height: 1
///    - Scale: 0.01 x 0.01 x 0.01  (hoặc điều chỉnh theo tỉ lệ model)
/// 4. Bên trong Canvas tạo:
///    - Image (icon mic, hoặc TextMeshPro dùng ký tự)
///    - Để mặc định SetActive(false)
/// 5. Gắn script PlayerTalkingIndicator lên TalkingIndicator GameObject
/// 6. Gán iconRoot (Canvas hoặc Image container) vào Inspector
/// 7. Điều chỉnh vị trí TalkingIndicator lên trên đầu nhân vật (Y = 2~3)
/// </summary>
public class PlayerTalkingIndicator : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Root GameObject chứa icon — sẽ bị ẩn/hiện. Gán cái Canvas World Space hoặc Image container vào đây.")]
    [SerializeField] private GameObject iconRoot;

    [Tooltip("(Tuỳ chọn) Image icon mic — sẽ đổi màu khi nói")]
    [SerializeField] private Graphic micGraphic;

    [Tooltip("(Tuỳ chọn) Text trên đầu player")]
    [SerializeField] private TextMeshProUGUI nameLabel;

    [Header("Cài đặt")]
    [Tooltip("Thời gian giữ icon hiện sau khi thả phím (giây)")]
    [SerializeField] private float holdAfterRelease = 0.3f;
    [SerializeField] private Color colorTalking = new Color(0.09f, 0.87f, 0.59f, 1f);

    // ── State ────────────────────────────────────────────────────────────────
    private bool  _isShowing  = false;
    private float _hideTimer  = 0f;
    private Transform _cam;

    // ────────────────────────────────────────────────────────────────────────
    void OnEnable()
    {
        VivoxVoiceManager.OnPlayerTalkingChanged += HandleTalkingChanged;
    }

    void OnDisable()
    {
        VivoxVoiceManager.OnPlayerTalkingChanged -= HandleTalkingChanged;
    }

    void Start()
    {
        SetVisible(false);
    }

    void LateUpdate()
    {
        // Billboard — icon luôn nhìn về phía camera
        if (iconRoot != null && iconRoot.activeSelf)
        {
            if (_cam == null) _cam = Camera.main?.transform;
            if (_cam != null)
                iconRoot.transform.rotation = Quaternion.LookRotation(
                    iconRoot.transform.position - _cam.position
                );
        }

        // Tự ẩn sau holdAfterRelease giây
        if (_isShowing && _hideTimer > 0f)
        {
            _hideTimer -= Time.deltaTime;
            if (_hideTimer <= 0f) SetVisible(false);
        }
    }

    // ────────────────────────────────────────────────────────────────────────
    private void HandleTalkingChanged(GameObject talkerGO, bool isTalking)
    {
        if (talkerGO != gameObject) return;

        if (isTalking)
        {
            _hideTimer = 0f;
            SetVisible(true);
        }
        else
        {
            _hideTimer = holdAfterRelease;
        }
    }

    private void SetVisible(bool visible)
    {
        _isShowing = visible;

        if (iconRoot != null)
            iconRoot.SetActive(visible);

        if (micGraphic != null)
            micGraphic.color = colorTalking;
    }
}
