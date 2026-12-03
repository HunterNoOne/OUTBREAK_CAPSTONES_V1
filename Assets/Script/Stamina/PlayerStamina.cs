using System;
using UnityEngine;

public enum MovementState
{
    Idle,
    Walking,
    Running,
    SlowWalking
}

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
