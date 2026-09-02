using System;
using UnityEngine;

/// <summary>
/// Quản lý thể lực cục bộ của một người chơi.
/// Component này không chứa logic mạng; hệ thống di chuyển chỉ cần gọi
/// UpdateStamina mỗi nhịp mô phỏng và dùng giá trị trả về để cho phép chạy.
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

    public bool IsRunning { get; private set; }
    public bool IsExhausted { get; private set; }
    public bool IsMoving { get; private set; }
    public bool IsSilent { get; private set; }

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
    public bool UpdateStamina(
        bool runRequested,
        bool silentRequested,
        bool isMoving,
        float deltaTime)
    {
        deltaTime = Mathf.Max(0f, deltaTime);

        float previousStamina = CurrentStamina;
        bool wasRunning = IsRunning;
        bool wasExhausted = IsExhausted;
        bool wasMoving = IsMoving;
        bool wasSilent = IsSilent;

        IsMoving = isMoving;
        IsSilent = !isMoving || silentRequested;

        if (IsExhausted && CurrentStamina >= runResumeThreshold)
            IsExhausted = false;

        bool canRun = runRequested && isMoving && !IsExhausted && CurrentStamina > 0f;

        if (canRun)
        {
            CurrentStamina = Mathf.Max(0f, CurrentStamina - drainPerSecond * deltaTime);

            if (CurrentStamina <= 0f)
            {
                CurrentStamina = 0f;
                IsExhausted = true;
                canRun = false;
            }
        }
        else
        {
            CurrentStamina = Mathf.Min(maxStamina, CurrentStamina + recoveryPerSecond * deltaTime);
        }

        IsRunning = canRun;

        if (!Mathf.Approximately(previousStamina, CurrentStamina)
            || wasRunning != IsRunning
            || wasExhausted != IsExhausted
            || wasMoving != IsMoving
            || wasSilent != IsSilent)
        {
            Changed?.Invoke(this);
        }

        return IsRunning;
    }

    public void ResetStamina()
    {
        CurrentStamina = maxStamina;
        IsRunning = false;
        IsExhausted = false;
        IsMoving = false;
        IsSilent = true;
        Changed?.Invoke(this);
    }
}
