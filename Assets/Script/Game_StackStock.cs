
using System;
using UnityEngine;

[Serializable]
public class GameStack
{
    public StackMode Mode = StackMode.Linear;
    public int Max = 1;
    public bool DecayOnExpire = false;
    public bool RemoveOnZero = true;

    public int Current { get; private set; } = 0;
    public bool IsEmpty => Current <= 0;
    public bool IsFull => Max > 0 && Current >= Max;
    public float Ratio => Max > 0 ? (float)Current / Max : 0f;
    public event Action<int, int> OnChanged; // (oldVal, newVal)
    public event Action OnMaxReached;
    public event Action OnZeroReached;

    public void Initialize(int initialStack = 1)
    {
        int min = RemoveOnZero ? 1 : 0;
        int maxLimit = Max > 0 ? Max : int.MaxValue;
        Current = Mathf.Clamp(initialStack, min, maxLimit);
    }

    public bool Add(int amount = 1)
    {
        if (amount <= 0) return false;
        int old = Current;
        Current += amount;
        if (Max > 0) Current = Mathf.Min(Current, Max);

        if (old != Current)
        {
            OnChanged?.Invoke(old, Current);
            if (IsFull) OnMaxReached?.Invoke();
            return true;
        }
        return false;
    }

    public void Remove(int amount = 1)
    {
        if (amount <= 0 || Current <= 0) return;
        int old = Current;
        Current = Mathf.Max(0, Current - amount);

        if (old != Current) OnChanged?.Invoke(old, Current);
        if (Current == 0) OnZeroReached?.Invoke();
    }

    public void ClearCurrent() => Remove(Current);

    public float CalculateValue(float baseValue, float scaledValue = 1f, float stackPercent = 0f)
    {
        if (Current <= 0) return 0f;
        switch (Mode)
        {
            case StackMode.Linear: return baseValue * (scaledValue * Current);
            case StackMode.Percentage: return baseValue * scaledValue * (1f + stackPercent * Current);
            case StackMode.Additive: return baseValue * (scaledValue + Current);
            default: return baseValue * scaledValue;
        }
    }
}
//
[Serializable]
public class GameStock
{
    public int Max = 0; // 0 = Sistem charge nonaktif
    public float RechargeTime = 0f; // > 0 = Otomatis isi ulang 1 charge setiap X detik
    public bool RemoveOnEmpty = false;
    public bool RefreshOnApply = false;

    public int Current = 0;
    public float RechargeProgress => RechargeTime > 0f ? Mathf.Clamp01(rechargeTimer / RechargeTime) : 0f;
    public float RemainingTime => RechargeTime > 0f ? Mathf.Max(0f, RechargeTime - rechargeTimer) : 0f;
    public bool IsEnabled => Max > 0;
    public bool IsEmpty => IsEnabled && Current <= 0;
    public bool IsFull => !IsEnabled || Current >= Max;

    private float rechargeTimer = 0f;

    public event Action<int, int> OnChanged; // (oldVal, newVal)
    public event Action OnEmpty;
    public bool HasEnough(int amount = 1) => !IsEnabled || Current >= amount;
    public void Initialize(int initialCharge = -1)
    {
        rechargeTimer = 0f;
        if (!IsEnabled)
        {
            Current = 0;
            return;
        }
        Current = initialCharge < 0 ? Max : Mathf.Clamp(initialCharge, 0, Max);
    }
    public void Update(float dt)
    {
        if (!IsEnabled || RechargeTime <= 0f || IsFull) return;

        rechargeTimer += dt;
        if (rechargeTimer >= RechargeTime)
        {
            rechargeTimer -= RechargeTime;
            Add();
        }
    }
    public void Add(int amount = 1)
    {
        if (!IsEnabled || amount <= 0) return;
        int old = Current;
        Current = Mathf.Min(Current + amount, Max);

        if (IsFull) rechargeTimer = 0f;
        if (old != Current) OnChanged?.Invoke(old, Current);
    }
    public bool Consume(int amount = 1)
    {
        if (!IsEnabled) return true;
        if (amount <= 0 || Current < amount) return false;

        int old = Current;
        Current -= amount;
        OnChanged?.Invoke(old, Current);

        if (Current <= 0)
        {
            Current = 0;
            OnEmpty?.Invoke();
        }
        return true;
    }
    public void Start(bool emptyall = false)
    {
        if (!IsEnabled) return;
        int old = Current;
        if (emptyall)
        {
            Current = 0;
        }
        else if (Current == Max)
        {
            Current = Max - 1;
        }
        rechargeTimer = 0f;
    }
    public void ReduceRecharge(float seconds)
    {
        if (!IsEnabled || RechargeTime <= 0f || IsFull || seconds <= 0f) return;

        rechargeTimer += seconds;
        while (rechargeTimer >= RechargeTime && !IsFull)
        {
            rechargeTimer -= RechargeTime;
            Add(1);
        }
        if (IsFull) rechargeTimer = 0f;
    }

    public void ReduceRechargePercent(float percent)
    {
        if (!IsEnabled || RechargeTime <= 0f || IsFull || percent <= 0f) return;
        ReduceRecharge(RechargeTime * Mathf.Clamp01(percent));
    }

    public void Reset()
    {
        if (!IsEnabled || Current == Max) return;
        int old = Current;
        Current = Max;
        rechargeTimer = 0f;
        OnChanged?.Invoke(old, Current);
    }
    public void ClearEvents()
    {
        OnChanged = null;
        OnEmpty = null;
    }
}
