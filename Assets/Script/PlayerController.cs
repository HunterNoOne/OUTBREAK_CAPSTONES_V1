using Fusion;
using UnityEngine;
using Outbreak.Inventory;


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
    [Networked] private Vector3 _knockbackVelocity  { get; set; }
    [Networked] private float _stunTimeRemaining { get; set; }
    // Chỉ được đặt bởi Hành động 1 của NPC_Attack_Cube. Đồng bộ để đúng người chơi
    // bị tấn công thấy panel "BỊ CHOÁNG" với thời gian còn lại chính xác.
    [Networked] private float _npcStunPanelTimeRemaining { get; set; }
    [Networked] private float _npcDetentionPanelTimeRemaining { get; set; }
    [Networked] private TickTimer _knockbackImmunityTimer { get; set; }
    [SerializeField, Min(0f)] private float knockbackImmunityDuration = 0.25f;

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
    [Networked] public NetworkBool IsLobbyReady { get; set; }
    [Networked] public int SelectedMapIndex { get; set; }

    // ── Components ────────────────────────────────────────────────────
    private CharacterController characterController;
    private PlayerStamina playerStamina;
    private OUTBREAK.Game.PlayerState _playerState;
    private OUTBREAK.Game.PlayerStats _playerStats;
    private Outbreak.Inventory.InventoryManager _inventoryManager;

    private Animator _animator;
    private Animator _lastCheckedAnimator;
    private bool _hasHandupParam;
    private static readonly int AnimSpeedHash  = Animator.StringToHash("Speed");
    private static readonly int AnimHandupHash = Animator.StringToHash("handup");

    [Networked] private float    AnimSpeed  { get; set; }
    /// <summary>True khi player đang cầm item trong tay → bật layer/state handup.</summary>
    [Networked] public  NetworkBool AnimHandup { get; set; }

    private ChangeDetector _changeDetector;

    public Outbreak.Inventory.InventoryManager Inventory => _inventoryManager;

    // ─────────────────────────────────────────────────────────────────
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerStamina       = GetComponent<PlayerStamina>();
        _playerState        = GetComponent<OUTBREAK.Game.PlayerState>();
        _playerStats        = GetComponent<OUTBREAK.Game.PlayerStats>();
        _inventoryManager   = GetComponent<Outbreak.Inventory.InventoryManager>();
        _animator           = GetComponentInChildren<Animator>();
        InitializeRoleVisuals();
    }

    public override void Spawned()
    {
        _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);

        if (characterController != null)
            characterController.enabled = HasStateAuthority;


        BindLocalStaminaHUD();
        BindLocalStatusHUD();
        BindLocalInventoryUI();
        RefreshRoleVisuals(true);


        // ── FPS Opt: Thông báo NPC cập nhật cache player khi có player mới ──
        NotifyNPCPlayerCacheInvalid();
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

        RefreshRoleVisuals();

        // Animator: áp giá trị Speed đã đồng bộ mạng lên Blend Tree
        // Render() chạy trên mọi client nên mọi người đều thấy animation đúng.
        if (_animator != null)
        {
            _animator.SetFloat(AnimSpeedHash, AnimSpeed, 0.1f, Time.deltaTime);

            if (_animator != _lastCheckedAnimator)
            {
                _lastCheckedAnimator = _animator;
                _hasHandupParam = false;
                var animParams = _animator.parameters;
                for (int i = 0; i < animParams.Length; i++)
                {
                    if (animParams[i].nameHash == AnimHandupHash)
                    {
                        _hasHandupParam = true;
                        break;
                    }
                }
            }

            if (_hasHandupParam)
            {
                _animator.SetBool(AnimHandupHash, (bool)AnimHandup);
            }
        }
    }

 
    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RPC_AddSkillPoint(int amount = 1)
    {
        SkillPoints += amount;
        Debug.Log($"[PlayerController] SkillPoints += {amount} → {SkillPoints}");
    }

    /// <summary>Thông báo tất cả NPC xóa cache player khi có thay đổi.</summary>
    private static void NotifyNPCPlayerCacheInvalid()
    {
        var npcs = UnityEngine.Object.FindObjectsByType<NPCCubePatrol>(FindObjectsSortMode.None);
        foreach (var npc in npcs)
            if (npc != null) npc.InvalidatePlayerCache();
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

