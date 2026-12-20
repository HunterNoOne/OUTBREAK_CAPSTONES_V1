using Fusion;
using UnityEngine;
using Outbreak.Character;
using Outbreak.Inventory;
using OUTBREAK;


public partial class PlayerController : CharacterControllerBase
{
    // ── Movement Settings ─────────────────────────────────────────────
    [Header("Movement Settings")]
    [SerializeField, Min(0f)] private float slowSpeed = 2f;
    [SerializeField, Min(0f)] private float moveSpeed = 8f;
    [SerializeField, Min(0f)] private float runSpeed = 12f;
    [SerializeField] private float rotationSpeed = 15f;
    [SerializeField] private float jumpForce = 6f;

    public static PlayerController LocalPlayer { get; private set; }
    public static readonly System.Collections.Generic.List<PlayerController> AllPlayers = new System.Collections.Generic.List<PlayerController>();

    // ── Seat State ────────────────────────────────────────────────────
    [Networked] public NetworkBool IsSeated { get; set; }
    [Networked] public NetworkBool IsSeatLocked { get; set; }

    // ── Lobby Networked State ──────────────────────────────────────────
    [Networked] public string PlayerName { get; set; }
    [Networked] public NetworkBool IsLobbyReady { get; set; }
    [Networked] public int SelectedMapIndex { get; set; }

    // ── Components ────────────────────────────────────────────────────
    private Outbreak.Inventory.InventoryManager _inventoryManager;
    private OUTBREAK.Game.InfectedAbilityController _cachedInfectedAbilityController;

    private Animator _animator;
    private static readonly int AnimSpeedHash = Animator.StringToHash("Speed");
    private static readonly int AnimHandupHash = Animator.StringToHash("handup");
    private static readonly int AnimItemPoseHash = Animator.StringToHash("ItemPose");
    private static readonly int AnimIsAimingHash = Animator.StringToHash("IsAiming");
    private static readonly int AnimIsCrawlingHash = Animator.StringToHash("IsCrawling");
    private static readonly int AnimCrawlSpeedHash = Animator.StringToHash("CrawlSpeed");

    private bool _animatorHasSpeedParam;
    private bool _animatorHasHandupParam;
    private bool _animatorHasItemPoseParam;
    private bool _animatorHasIsAimingParam;
    private bool _animatorHasIsCrawlingParam;
    private bool _animatorHasCrawlSpeedParam;
    private int _upperBodyLayerIndex = -1;
    private float _upperBodyDefaultWeight = 1f;

    [Networked] private float AnimSpeed { get; set; }
    /// <summary>True khi player đang cầm item trong tay → bật layer/state handup.</summary>
    [Networked] public NetworkBool AnimHandup { get; set; }
    
    /// <summary>Loại dáng cầm (0 = súng lục, 1 = súng trường, 2 = melee...)</summary>
    [Networked] public int AnimItemPose { get; set; }

    [Networked] public NetworkBool AnimIsAiming { get; set; }

    [Networked] private NetworkBool _prevAttack { get; set; }
    [Networked] private TickTimer _weaponAttackCooldown { get; set; }

    public Outbreak.Inventory.InventoryManager Inventory => _inventoryManager;

    // ─────────────────────────────────────────────────────────────────
    private void OnEnable()
    {
        if (!AllPlayers.Contains(this))
            AllPlayers.Add(this);
    }

    private void OnDisable()
    {
        AllPlayers.Remove(this);
    }

    protected override void Awake()
    {
        base.Awake();
        _inventoryManager = GetComponent<Outbreak.Inventory.InventoryManager>();
        _cachedInfectedAbilityController = GetComponent<OUTBREAK.Game.InfectedAbilityController>();
        _animator = GetComponentInChildren<Animator>();
        InitializeRoleVisuals();
    }

    [Networked]
    public NetworkString<_32> SelectedCharacterId { get; set; }

    public override void Spawned()
    {
        base.Spawned();

        // Ensure an enabled trigger CapsuleCollider exists on both Host and Proxy so
        // PlayerInteractionDetector can detect RescueInteractable even when CharacterController is disabled on Proxies.
        var capsuleCol = GetComponent<CapsuleCollider>();
        if (capsuleCol == null)
        {
            capsuleCol = gameObject.AddComponent<CapsuleCollider>();
            capsuleCol.center = new Vector3(0f, 0.85f, 0f);
            capsuleCol.radius = 0.55f;
            capsuleCol.height = 1.7f;
        }
        capsuleCol.isTrigger = true;
        capsuleCol.enabled = true;

        // Đảm bảo NetworkTransform luôn BẬT trên cả Host và Client:
        // - Host (StateAuthority): ghi nhận transform để đồng bộ gửi cho các client.
        // - Client (Proxy): nhận transform từ Host để interpolate vị trí mượt mà.
        var nt = GetComponent<Fusion.NetworkTransform>();
        if (nt != null)
            nt.enabled = true;

        BindLocalStaminaHUD();
        BindLocalStatusHUD();
        BindLocalInventoryUI();
        RefreshRoleVisuals(true);

        if (HasInputAuthority)
        {
            if (!HasStateAuthority)
            {
                string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                if (currentScene.IndexOf("Lobby", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    string desiredChar = OUTBREAK.PlayerProfileManager.GetSelectedCharacterId();
                    string currentChar = SelectedCharacterId.ToString();
                    if (!string.Equals(desiredChar, currentChar, System.StringComparison.OrdinalIgnoreCase))
                    {
                        RpcRequestCharacterChange(desiredChar);
                    }
                }
            }
            LocalPlayer = this;
            string myName = PlayerProfileManager.GetNickname();

            if (HasStateAuthority)
                PlayerName = myName;
            else
                RPC_SetPlayerName(myName);
        }


        // ── FPS Opt: Thông báo NPC cập nhật cache player khi có player mới ──
        // NotifyNPCPlayerCacheInvalid();
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        base.Despawned(runner, hasState);
        if (LocalPlayer == this)
        {
            LocalPlayer = null;
        }
    }

    public override void Render()
    {
        // Rebind HUD khi scene thay đổi (map mới) và HUD bị destroy rồi tạo lại
        if (HasInputAuthority
            && playerStamina != null
            && (boundStaminaHUD == null || boundStaminaHUD.Source != playerStamina))
        {
            BindLocalStaminaHUD();
        }

        if (HasInputAuthority
            && _playerState != null
            && NeedsStatusHUDRebind())
        {
            BindLocalStatusHUD();
        }

        if (HasInputAuthority && _inventoryManager != null && _boundInventoryUI == null)
        {
            BindLocalInventoryUI();
        }

        if (HasInputAuthority && _boundInventoryUI != null)
        {
            RefreshLocalInventoryVisibility();
        }

        if (HasInputAuthority)
        {
            CheckElectricPistolReloadInput();
        }

        RefreshRoleVisuals();

        // Animator: áp giá trị Speed đã đồng bộ mạng lên Blend Tree
        // Render() chạy trên mọi client nên mọi người đều thấy animation đúng.
        if (_animator != null)
        {
            bool isCrawling = _playerState != null && _playerState.IsIncapacitated && !_playerState.IsInfected;

            if (_animatorHasSpeedParam)
                _animator.SetFloat(AnimSpeedHash, AnimSpeed, 0.1f, Time.deltaTime);
            if (_animatorHasHandupParam)
                _animator.SetBool(AnimHandupHash, !isCrawling && (bool)AnimHandup);
            if (_animatorHasItemPoseParam)
                _animator.SetInteger(AnimItemPoseHash, isCrawling ? 0 : AnimItemPose);
            if (_animatorHasIsAimingParam)
                _animator.SetBool(AnimIsAimingHash, !isCrawling && (bool)AnimIsAiming);
            if (_animatorHasIsCrawlingParam)
                _animator.SetBool(AnimIsCrawlingHash, isCrawling);
            if (_animatorHasCrawlSpeedParam)
                _animator.SetFloat(AnimCrawlSpeedHash, isCrawling && AnimSpeed > 0.05f ? 1f : 0f);
            if (_upperBodyLayerIndex > 0 && _upperBodyLayerIndex < _animator.layerCount)
                _animator.SetLayerWeight(_upperBodyLayerIndex, isCrawling ? 0f : _upperBodyDefaultWeight);
        }
    }


    [Rpc(RpcSources.InputAuthority | RpcSources.StateAuthority, RpcTargets.StateAuthority)]
    public void RPC_SetPlayerName(string name)
    {
        PlayerName = name;
    }

    [Rpc(RpcSources.InputAuthority | RpcSources.StateAuthority, RpcTargets.StateAuthority)]
    public void RPC_SetLobbyReady(NetworkBool ready)
    {
        IsLobbyReady = ready;
        Debug.Log($"[PlayerController] RPC_SetLobbyReady: {Object.InputAuthority} -> {ready}");
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_SetSelectedMap(int mapIndex)
    {
        if (HasStateAuthority)
            SelectedMapIndex = mapIndex;
        var mapMod = FindAnyObjectByType<OUTBREAK.Lobby.LobbyMapModule>();
        if (mapMod != null) mapMod.SetMapIndex(mapIndex);
    }

    /// <summary>
    /// DCA client gửi yêu cầu điều động NPC_Robot chuyển sang path mới tới Server.
    /// </summary>
    [Rpc(RpcSources.InputAuthority | RpcSources.StateAuthority, RpcTargets.StateAuthority)]
    public void RPC_RequestChangeRobotPath(int robotIndex, int globalPathIndex)
    {
        if (NPCRobotManager.Instance != null)
        {
            NPCRobotManager.Instance.ExecuteAssignRobotPathOnServer(robotIndex, globalPathIndex);
        }
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RpcRequestCharacterChange(NetworkString<_32> characterId)
    {
        string cleanId = string.IsNullOrWhiteSpace(characterId.ToString())
            ? OUTBREAK.PlayerProfileManager.DEFAULT_CHARACTER_ID
            : characterId.ToString().Trim();

        if (string.Equals(SelectedCharacterId.ToString(), cleanId, System.StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (NetWorkManager.Instance != null)
        {
            NetWorkManager.Instance.RespawnPlayerWithCharacter(Object.InputAuthority, cleanId);
        }
    }
}