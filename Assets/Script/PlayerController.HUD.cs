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
        if (!showDebugRoleLabel) return;

        // Chỉ vẽ trên client thực sự điều khiển player này (không vẽ cho player khác trên màn hình mình)
        if (Object != null && Object.IsValid && !HasInputAuthority) return;

        if (_playerState == null) return;
        // Networked properties are only valid after Spawned() is called
        if (_playerState.Object == null || !_playerState.Object.IsValid) return;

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

        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (sceneName.IndexOf("Lobby", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            sceneName.IndexOf("Login", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return;
        }

        Outbreak.UI.InventoryUIManager inventoryUI =
            UnityEngine.Object.FindFirstObjectByType<Outbreak.UI.InventoryUIManager>();

        // Nếu map mới chưa có sẵn Canvas, tự động nạp Prefab chuẩn từ Resources (chuẩn Unity, không render bằng code)
        if (inventoryUI == null)
        {
            GameObject prefab = Resources.Load<GameObject>("UI/Canvas_Inventory_HUD");
            if (prefab != null)
            {
                GameObject instance = UnityEngine.Object.Instantiate(prefab);
                instance.name = "Canvas_Inventory_HUD";
                inventoryUI = instance.GetComponentInChildren<Outbreak.UI.InventoryUIManager>();
            }
        }

        if (inventoryUI == null)
            return;

        inventoryUI.BindInventory(_inventoryManager);
        _boundInventoryUI = inventoryUI;

        Debug.Log("<color=#00F5FF>[PlayerController] InventoryUIManager bound to local player's InventoryManager.</color>");
    }
}
