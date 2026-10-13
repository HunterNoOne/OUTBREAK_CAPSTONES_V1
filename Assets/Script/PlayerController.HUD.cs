using Fusion;
using UnityEngine;

public partial class PlayerController
{
    [Header("Debug")]
    [Tooltip("Hiện chữ ROLE ở góc trái trên màn hình local (chỉ hiện với người chơi của chính client này). Tắt khi build thật.")]
    [SerializeField] private bool showDebugRoleLabel = false;

    private StaminaHUD boundStaminaHUD;
    private PlayerStatusHUD[] boundStatusHUDs;
    private Outbreak.UI.InventoryUIManager _boundInventoryUI;
    private OUTBREAK.Core.PlayerRole _lastInventoryRole = OUTBREAK.Core.PlayerRole.Unassigned;

    private void BindLocalStaminaHUD()
    {
        if (!HasInputAuthority || playerStamina == null)
            return;

        StaminaHUD staminaHUD = UnityEngine.Object.FindFirstObjectByType<StaminaHUD>();
        if (staminaHUD == null)
            return;

        staminaHUD.Bind(playerStamina);
        boundStaminaHUD = staminaHUD;
    }

    private void BindLocalStatusHUD()
    {
        if (!HasInputAuthority || _playerState == null)
            return;

        PlayerStatusHUD[] statusHUDs = UnityEngine.Object.FindObjectsByType<PlayerStatusHUD>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        if (statusHUDs == null || statusHUDs.Length == 0)
            return;

        foreach (PlayerStatusHUD statusHUD in statusHUDs)
        {
            if (statusHUD != null)
                statusHUD.Bind(_playerState);
        }

        boundStatusHUDs = statusHUDs;
    }

    private bool NeedsStatusHUDRebind()
    {
        if (boundStatusHUDs == null || boundStatusHUDs.Length == 0)
            return true;

        foreach (PlayerStatusHUD statusHUD in boundStatusHUDs)
        {
            if (statusHUD == null || statusHUD.Source != _playerState)
                return true;
        }

        return false;
    }

    private void OnGUI()
    {
        // Chỉ vẽ trên client thực sự điều khiển player này (không vẽ cho player khác trên màn hình mình)
        if (Object != null && Object.IsValid && !HasInputAuthority) return;

        if (_playerState == null || !_playerState.IsNetworkReady) return;

        DrawNPCStunPanel();
        DrawNPCDetentionPanel();

        if (!showDebugRoleLabel) return;


        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.Contains("Lobby"))
            return;

        OUTBREAK.Core.PlayerRole role = _playerState.CurrentRole;

        GUIStyle style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        style.normal.textColor = GetDebugRoleColor(role);

        string label = $"ROLE: {role}" + (_playerState.IsIncapacitated ? "  (GỤC NGÃ)" : "");
        GUI.Box(GetRoleLabelRect(), label, style);
    }

    private void DrawNPCStunPanel()
    {
        if (NPCStunPanelTimeRemaining <= 0f) return;

        const float width = 300f;
        const float height = 98f;
        Rect panel = new Rect((Screen.width - width) * 0.5f, 76f, width, height);
        GUIStyle boxStyle = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 26,
            fontStyle = FontStyle.Bold
        };
        boxStyle.normal.textColor = new Color(1f, 0.88f, 0.12f);
        boxStyle.normal.background = Texture2D.whiteTexture;

        Color previousColor = GUI.color;
        GUI.color = new Color(0.12f, 0.08f, 0.01f, 0.92f);
        GUI.Box(panel, GUIContent.none, boxStyle);
        GUI.color = previousColor;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 25,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1f, 0.86f, 0.1f) }
        };
        GUI.Label(new Rect(panel.x, panel.y + 10f, panel.width, 34f), "BỊ CHOÁNG", titleStyle);

        GUIStyle timerStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 18,
            normal = { textColor = Color.white }
        };
        GUI.Label(new Rect(panel.x, panel.y + 49f, panel.width, 30f),
            $"Tỉnh lại sau: {Mathf.CeilToInt(NPCStunPanelTimeRemaining)} giây", timerStyle);
    }

    private void DrawNPCDetentionPanel()
    {
        if (NPCDetentionPanelTimeRemaining <= 0f) return;

        const float width = 380f;
        const float height = 98f;
        Rect panel = new Rect((Screen.width - width) * 0.5f, 76f, width, height);

        Color previousColor = GUI.color;
        GUI.color = new Color(0.28f, 0.04f, 0.04f, 0.94f);
        GUI.Box(panel, GUIContent.none);
        GUI.color = previousColor;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 23,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1f, 0.4f, 0.25f) }
        };
        GUI.Label(new Rect(panel.x, panel.y + 10f, panel.width, 34f), "BỊ TRÓI VÀ NHỐT", titleStyle);

        GUIStyle timerStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 18,
            normal = { textColor = Color.white }
        };
        GUI.Label(new Rect(panel.x, panel.y + 49f, panel.width, 30f),
            $"Được thả sau: {Mathf.CeilToInt(NPCDetentionPanelTimeRemaining)} giây", timerStyle);
    }


    private Rect GetRoleLabelRect()
    {
        const float width = 240f;
        const float height = 32f;
        const float margin = 8f;

        RectTransform staminaRect = boundStaminaHUD != null ? boundStaminaHUD.transform as RectTransform : null;
        if (staminaRect != null)
        {
            Vector3[] corners = new Vector3[4]; // 0=bottom-left, 1=top-left, 2=top-right, 3=bottom-right (world space, Y-up)
            staminaRect.GetWorldCorners(corners);

            float left = corners[0].x;
            float bottomWorldY = corners[0].y;
            // Canvas Screen Space - Overlay: world space (Y-up, gốc dưới-trái) ánh xạ 1:1 với pixel màn hình.
            // OnGUI dùng hệ toạ độ Y-down (gốc trên-trái) → phải đảo Y rồi cộng margin để nằm NGAY DƯỚI thanh Stamina.
            float top = Screen.height - bottomWorldY + margin;

            return new Rect(left, top, width, height);
        }

        return new Rect(15, 15, width, height);
    }

    private Color GetDebugRoleColor(OUTBREAK.Core.PlayerRole role)
    {
        switch (role)
        {
            case OUTBREAK.Core.PlayerRole.DCA:      return Color.cyan;
            case OUTBREAK.Core.PlayerRole.Infected: return new Color(1f, 0.35f, 0.35f);
            case OUTBREAK.Core.PlayerRole.Survivor: return Color.green;
            default:                                return Color.white;
        }
    }

    private void BindLocalInventoryUI()
    {
        if (!HasInputAuthority || _inventoryManager == null)
            return;

        Outbreak.UI.InventoryUIManager inventoryUI =
            UnityEngine.Object.FindFirstObjectByType<Outbreak.UI.InventoryUIManager>();
        if (inventoryUI == null)
            return;

        inventoryUI.BindInventory(_inventoryManager);
        _boundInventoryUI = inventoryUI;
        _lastInventoryRole = OUTBREAK.Core.PlayerRole.Unassigned;
        RefreshLocalInventoryVisibility();

        Debug.Log("[PlayerController] InventoryUIManager bound to local player's InventoryManager.");
    }

    private void RefreshLocalInventoryVisibility()
    {
        if (!HasInputAuthority || _playerState == null || _boundInventoryUI == null)
            return;

        OUTBREAK.Core.PlayerRole currentRole = _playerState.CurrentRole;
        if (_lastInventoryRole == currentRole)
            return;

        _lastInventoryRole = currentRole;
        // Chỉ ẩn túi đồ nếu là Infected. Survivor, DCA và Unassigned (khi test hoặc lúc đầu trận) đều được dùng túi đồ.
        bool allowsInventory = (currentRole != OUTBREAK.Core.PlayerRole.Infected);
        _boundInventoryUI.SetRoleVisibility(allowsInventory);
    }
}
