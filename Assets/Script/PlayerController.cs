using Fusion;
using UnityEngine;
using Outbreak.Inventory;
using OUTBREAK;


public partial class PlayerController : NetworkBehaviour
{
    // ── Movement Settings ─────────────────────────────────────────────
    [Header("Movement Settings")]
    [SerializeField, Min(0f)] private float slowSpeed = 2f;
    [SerializeField, Min(0f)] private float moveSpeed = 8f;
    [SerializeField, Min(0f)] private float runSpeed = 12f;
    [SerializeField] private float rotationSpeed = 15f;
    [SerializeField] private float jumpForce = 6f;
    [SerializeField] private float gravity = -18f;

    [Networked] private float verticalVelocity { get; set; }

    // ── Knockback & Stun ──────────────────────────────────────────────
    [Networked] private Vector3 _knockbackVelocity { get; set; }
    [Networked] private float _stunTimeRemaining { get; set; }
    // Chỉ được đặt bởi Hành động 1 của NPC_Attack_Cube. Đồng bộ để đúng người chơi
    // bị tấn công thấy panel "BỊ CHOÁNG" với thời gian còn lại chính xác.
    [Networked] private float _npcStunPanelTimeRemaining { get; set; }
    [Networked] private float _npcDetentionPanelTimeRemaining { get; set; }
    [Networked] private TickTimer _knockbackImmunityTimer { get; set; }
    [SerializeField, Min(0f)] private float knockbackImmunityDuration = 0.25f;

    public static PlayerController LocalPlayer { get; private set; }
    public static readonly System.Collections.Generic.List<PlayerController> AllPlayers = new System.Collections.Generic.List<PlayerController>();

    public bool IsStunned => _stunTimeRemaining > 0f;
    public float NPCStunPanelTimeRemaining => _npcStunPanelTimeRemaining;
    public float NPCDetentionPanelTimeRemaining => _npcDetentionPanelTimeRemaining;

    // ── Skill Points ──────────────────────────────────────────────────
    /// <summary>
    /// Điểm Kỹ Năng tích lũy TRONG TRẬN bằng cách hoàn thành Educational Quiz (>= 8/10).
    /// Được đồng bộ qua mạng tới tất cả client.
    /// Dùng làm điều kiện tại Bàn Chế Tạo (Crafting Table) trong trận.
    /// </summary>
    [Networked]
    public int SkillPoints { get; private set; }

    /// <summary>Event kích hoạt trên client cục bộ khi SkillPoints thay đổi (dùng cập nhật HUD).</summary>
    public System.Action<int> OnSkillPointsUpdated;

    // ── Classroom Event ───────────────────────────────────────────────
    [Networked] public NetworkBool IsSeated { get; set; }
    [Networked] public NetworkBool IsSeatLocked { get; set; }
    [Networked] public NetworkBool HasCompletedClassroomQuiz { get; set; }
    public Outbreak.Game.Classroom.ClassroomDeskInteractable CurrentDesk { get; set; }

    // ── Lobby Networked State ──────────────────────────────────────────
    [Networked] public string PlayerName { get; set; }
    [Networked] public NetworkBool IsLobbyReady { get; set; }
    [Networked] public int SelectedMapIndex { get; set; }

    // ── Components ────────────────────────────────────────────────────
    private CharacterController characterController;
    private PlayerStamina playerStamina;
    private OUTBREAK.Game.PlayerState _playerState;
    private OUTBREAK.Game.PlayerStats _playerStats;
    private Outbreak.Inventory.InventoryManager _inventoryManager;
    private OUTBREAK.Game.InfectedAbilityController _cachedInfectedAbilityController;

    private Animator _animator;
    private static readonly int AnimSpeedHash = Animator.StringToHash("Speed");
    private static readonly int AnimHandupHash = Animator.StringToHash("handup");
    private static readonly int AnimItemPoseHash = Animator.StringToHash("ItemPose");
    private static readonly int AnimIsAimingHash = Animator.StringToHash("IsAiming");

    private bool _animatorHasSpeedParam;
    private bool _animatorHasHandupParam;
    private bool _animatorHasItemPoseParam;
    private bool _animatorHasIsAimingParam;

    [Networked] private float AnimSpeed { get; set; }
    /// <summary>True khi player đang cầm item trong tay → bật layer/state handup.</summary>
    [Networked] public NetworkBool AnimHandup { get; set; }
    
    /// <summary>Loại dáng cầm (0 = súng lục, 1 = súng trường, 2 = melee...)</summary>
    [Networked] public int AnimItemPose { get; set; }

    [Networked] public NetworkBool AnimIsAiming { get; set; }

    [Networked] private NetworkBool _prevAttack { get; set; }
    [Networked] private TickTimer _weaponAttackCooldown { get; set; }

    private ChangeDetector _changeDetector;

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

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerStamina = GetComponent<PlayerStamina>();
        _playerState = GetComponent<OUTBREAK.Game.PlayerState>();
        _playerStats = GetComponent<OUTBREAK.Game.PlayerStats>();
        _inventoryManager = GetComponent<Outbreak.Inventory.InventoryManager>();
        _cachedInfectedAbilityController = GetComponent<OUTBREAK.Game.InfectedAbilityController>();
        _animator = GetComponentInChildren<Animator>();
        InitializeRoleVisuals();
    }

    public override void Spawned()
    {
        _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);

        if (characterController != null)
            characterController.enabled = HasStateAuthority;

        // Đảm bảo CapsuleCollider (Trigger) luôn bật trên cả Host và Proxy
        // để PlayerInteractionDetector quét được tương tác cứu nạn (RescueInteractable).
        var capsuleCol = GetComponent<CapsuleCollider>();
        if (capsuleCol != null)
        {
            capsuleCol.isTrigger = true;
            capsuleCol.enabled = true;
        }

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
            LocalPlayer = this;
        }

        if (HasInputAuthority || (HasStateAuthority && Runner != null && Runner.IsServer))
        {
            string myName = PlayerProfileManager.GetNickname();

            if (HasStateAuthority)
            {
                PlayerName = myName;
            }
            else
            {
                RPC_SetPlayerName(myName);
            }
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
        foreach (var change in _changeDetector.DetectChanges(this))
        {
            switch (change)
            {
                case nameof(SkillPoints):
                    OnSkillPointsUpdated?.Invoke(SkillPoints);
                    break;
            }
        }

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
            if (_animatorHasSpeedParam)
                _animator.SetFloat(AnimSpeedHash, AnimSpeed, 0.1f, Time.deltaTime);
            if (_animatorHasHandupParam)
                _animator.SetBool(AnimHandupHash, (bool)AnimHandup);
            if (_animatorHasItemPoseParam)
                _animator.SetInteger(AnimItemPoseHash, AnimItemPose);
            if (_animatorHasIsAimingParam)
                _animator.SetBool(AnimIsAimingHash, (bool)AnimIsAiming);
        }
    }


    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RPC_AddSkillPoint(int amount = 1)
    {
        SkillPoints += amount;
        Debug.Log($"[PlayerController] SkillPoints += {amount} → {SkillPoints}");
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RPC_LeaveDesk()
    {
        if (CurrentDesk != null)
        {
            CurrentDesk.ReleaseSeat(Object.InputAuthority);
            CurrentDesk = null;
        }
        IsSeated = false;
        Debug.Log($"[PlayerController] {Object.InputAuthority} đã rời bàn học.");
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RPC_MarkQuizCompleted()
    {
        HasCompletedClassroomQuiz = true;
        Debug.Log($"[PlayerController] {Object.InputAuthority} đã hoàn thành bài kiểm tra Lớp Học.");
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

    /// <summary>
    /// Kiểm tra và tiêu hao Skill Point tại Crafting Table.
    /// Chỉ thực thi trên Host (HasStateAuthority).
    /// </summary>
    /// <returns>true nếu đủ điểm và đã trừ thành công.</returns>
    public bool TryConsumeSkillPoint(int amount = 1)
    {
        if (!HasStateAuthority) return false;
        if (amount < 0) return false;
        if (SkillPoints < amount) return false;
        SkillPoints -= amount;
        Debug.Log($"[PlayerController] SkillPoints consumed {amount} → {SkillPoints}");
        return true;
    }
}