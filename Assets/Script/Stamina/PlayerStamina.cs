using System;
using UnityEngine;

/// <summary>
/// Trạng thái di chuyển hiện tại, tính bởi <see cref="PlayerStamina.UpdateStamina"/>.
/// IsExhausted là cờ độc lập, có thể cộng dồn với bất kỳ state nào bên dưới.
/// </summary>
public enum MovementState
{
    Idle,
    Walking,
    Running,
    SlowWalking
}

/// <summary>
/// Mô phỏng thể lực trên StateAuthority. PlayerState đồng bộ kết quả tới HUD client.
/// </summary>
public sealed class PlayerStamina : MonoBehaviour
{
    [Header("Thiết lập thể lực")]
    [SerializeField, Min(1f)] private float maxStamina = 100f;
    [SerializeField, Min(0f)] private float drainPerSecond = 20f;
    [SerializeField, Min(0f)] private float recoveryPerSecond = 15f;
    [SerializeField, Min(0f)] private float runResumeThreshold = 20f;

    public float CurrentStamina { get; private set; }
    public float MaxStamina => maxStamina;
    public float NormalizedStamina => maxStamina > 0f
        ? Mathf.Clamp01(CurrentStamina / maxStamina)
        : 0f;

    public MovementState State { get; private set; } = MovementState.Idle;
    public bool IsExhausted { get; private set; }

    public bool IsRunning => State == MovementState.Running;
    public bool IsMoving => State != MovementState.Idle;
    public bool IsSilent => State == MovementState.Idle || State == MovementState.SlowWalking;

    /// <summary>
    /// Phát ra khi thể lực hoặc trạng thái chạy thay đổi.
    /// HUD có thể đăng ký sự kiện này thay vì tự xử lý input.
    /// </summary>
    public event Action<PlayerStamina> Changed;

    private void Awake()
    {
        ResetStamina();
    }

    private void OnValidate()
    {
        maxStamina = Mathf.Max(1f, maxStamina);
        drainPerSecond = Mathf.Max(0f, drainPerSecond);
        recoveryPerSecond = Mathf.Max(0f, recoveryPerSecond);
        runResumeThreshold = Mathf.Clamp(runResumeThreshold, 0f, maxStamina);

        if (Application.isPlaying)
            CurrentStamina = Mathf.Clamp(CurrentStamina, 0f, maxStamina);
    }

    /// <summary>
    /// Cập nhật thể lực và trả về true nếu người chơi được phép chạy trong nhịp này.
    /// Gọi phương thức này từ vòng lặp di chuyển (FixedUpdate/FixedUpdateNetwork).
    /// </summary>
    /// <param name="runRequested">Người chơi đang giữ nút chạy.</param>
    /// <param name="silentRequested">Người chơi đang giữ nút đi chậm/im lặng.</param>
    /// <param name="isMoving">Có input di chuyển hợp lệ.</param>
    /// <param name="deltaTime">Thời gian của nhịp mô phỏng.</param>
    /// <param name="drainMultiplier">Hệ số nhân tốc độ hao thể lực khi Sprint (1 = bình thường). Dùng cho hiệu ứng "% tổn thương cao → hao nhanh hơn".</param>
    /// <param name="regenMultiplier">Hệ số nhân tốc độ hồi thể lực khi không Sprint (1 = bình thường). Dùng cho hiệu ứng "% tổn thương cao → hồi chậm hơn".</param>
    public bool UpdateStamina(
        bool runRequested,
        bool silentRequested,
        bool isMoving,
        float deltaTime,
        float drainMultiplier = 1f,
        float regenMultiplier = 1f,
        bool ignoreExhaustion = false)
    {
        deltaTime = Mathf.Max(0f, deltaTime);
        drainMultiplier = Mathf.Max(0f, drainMultiplier);
        regenMultiplier = Mathf.Max(0f, regenMultiplier);

        float previousStamina = CurrentStamina;
        MovementState previousState = State;
        bool wasExhausted = IsExhausted;

        if (IsExhausted && (CurrentStamina >= runResumeThreshold || (ignoreExhaustion && CurrentStamina > 0.01f)))
            IsExhausted = false;

        bool wantsRun = runRequested && isMoving && !silentRequested;
        bool canRun = wantsRun && !IsExhausted && CurrentStamina > 0f;

        if (canRun)
        {
            CurrentStamina = Mathf.Max(0f, CurrentStamina - drainPerSecond * drainMultiplier * deltaTime);

            if (CurrentStamina <= 0f)
            {
                CurrentStamina = 0f;
                IsExhausted = true;
                canRun = false;
            }
        }
        else
        {
            CurrentStamina = Mathf.Min(maxStamina, CurrentStamina + recoveryPerSecond * regenMultiplier * deltaTime);
        }

        State = !isMoving
            ? MovementState.Idle
            : silentRequested
                ? MovementState.SlowWalking
                : canRun
                    ? MovementState.Running
                    : MovementState.Walking;

        if (!Mathf.Approximately(previousStamina, CurrentStamina)
            || previousState != State
            || wasExhausted != IsExhausted)
        {
            Changed?.Invoke(this);
        }

        return IsRunning;
    }

    public void ResetStamina()
    {
        CurrentStamina = maxStamina;
        State = MovementState.Idle;
        IsExhausted = false;
        Changed?.Invoke(this);
    }

    public void ApplySnapshot(float stamina, MovementState state, bool exhausted)
    {
        stamina = Mathf.Clamp(stamina, 0f, maxStamina);
        if (Mathf.Approximately(CurrentStamina, stamina) && State == state && IsExhausted == exhausted)
            return;
        CurrentStamina = stamina;
        State = state;
        IsExhausted = exhausted;
        Changed?.Invoke(this);
    }

    /// <summary>
    /// Hồi một lượng thể lực (ví dụ khi sử dụng vật phẩm tiêu hao).
    /// </summary>
    public void RestoreStamina(float amount)
    {
        if (amount <= 0f) return;
        float previousStamina = CurrentStamina;
        CurrentStamina = Mathf.Min(maxStamina, CurrentStamina + amount);

        if (IsExhausted && CurrentStamina >= runResumeThreshold)
            IsExhausted = false;

        if (!Mathf.Approximately(previousStamina, CurrentStamina))
        {
            Changed?.Invoke(this);
        }
    }

    /// <summary>
    /// Tiêu hao tức thì một lượng thể lực (ví dụ khi vung vũ khí cận chiến).
    /// </summary>
    public bool ConsumeStamina(float amount)
    {
        if (amount <= 0f) return true;
        if (CurrentStamina < amount) return false;
        CurrentStamina = Mathf.Max(0f, CurrentStamina - amount);
        if (CurrentStamina <= 0f)
            IsExhausted = true;
        Changed?.Invoke(this);
        return true;
    }
}
