using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[System.Serializable]
public class GameStat{
    public float BaseFlat;
    public float BaseMulti = 1f;
    protected float cachedValue;
    protected bool dirty = true;
    public float Value {
        get {
            if (dirty) Recalc();
            return cachedValue;
        }
    }
    protected readonly List<PointModifier> Modifiers = new();
    public GameStat() { }
    public GameStat(float value) {
        BaseFlat = value;
    }
    private void Recalc() {
        float flat = Modifiers.Sum(x => x.Flat);
        float percent = Modifiers.Sum(x => x.Percent);
        cachedValue = (BaseFlat * BaseMulti) * (1f + percent) + flat;
        dirty = false;
    }
    public virtual void Refresh() => dirty = true;
    public virtual void AddModifier(PointModifier mod) {
        Modifiers.Add(mod);
        dirty = true;
    }
    public virtual void RemoveModifier(PointModifier mod)
    {
        Modifiers.Remove(mod);
        dirty = true;
    }
    public virtual void RemoveModifier(string source) {
        Modifiers.RemoveAll(x => x.SourceID == source);
        dirty = true;
    }
}
[System.Serializable]
public class GamePoint: GameStat {
    // Runtime
    public float Minimal;
    public float Current;
    public float Corrupt;
    public bool IsLocked { get; set; }
    private bool wasEmpty;
    private bool wasFull;
    public float RawTotal => Value;
    public float CurrentTotal => Mathf.Max(Minimal, Value - Corrupt);
    public float Ratio => CurrentTotal <= 0f ? 0f : Mathf.Clamp01(Current / CurrentTotal);
    public float Percent => Ratio * 100f;
    public float Missing => CurrentTotal - Current;
    public bool IsEmpty => Current <= Minimal;
    public bool IsFull => Mathf.Approximately(Current, CurrentTotal);
    public bool IsMissing => Current < CurrentTotal;
    public bool IsCorrupted => Corrupt > 0f;
    public event System.Action OnEmpty;
    public event System.Action OnFull;
    public event System.Action<float> OnTick;
    public event System.Action<float, float> OnValue;
    public event System.Action<float, float> OnCapacity;
    public GamePoint() { }
    public GamePoint(float basePoint, float min = 0f) {
        BaseFlat = basePoint;
        Minimal = Mathf.Max(0f, min);
        Refresh();
        Current = CurrentTotal;
        wasEmpty = IsEmpty;
        wasFull = IsFull;
    }
    private void ClampCurrent() {
        Current = Mathf.Clamp(Current, Minimal, CurrentTotal);
    }
    private void CheckState() {
        bool emptyNow = IsEmpty;
        bool fullNow = IsFull;
        if (emptyNow && !wasEmpty) OnEmpty?.Invoke();
        if (fullNow && !wasFull) OnFull?.Invoke();
        wasEmpty = emptyNow;
        wasFull = fullNow;
    }
    private void NotifyCapacityChange(float before) {
        if (!Mathf.Approximately(before, CurrentTotal)) {
            OnCapacity?.Invoke(before, CurrentTotal);
        }
        CheckState();
    }
    public override void Refresh() {
        base.Refresh();
        float beforeCapacity = CurrentTotal;
        ClampCurrent();
        NotifyCapacityChange(beforeCapacity);
    }
    //
    public override void AddModifier(PointModifier mod) {
        float beforeCapacity = CurrentTotal;
        base.AddModifier(mod);
        ClampCurrent();
        NotifyCapacityChange(beforeCapacity);
    }
    public override void RemoveModifier(PointModifier mod) {
        float beforeCapacity = CurrentTotal;
        base.RemoveModifier(mod);
        ClampCurrent();
        NotifyCapacityChange(beforeCapacity);
    }
    public override void RemoveModifier(string source) {
        float beforeCapacity = CurrentTotal;
        base.RemoveModifier(source);
        ClampCurrent();
        NotifyCapacityChange(beforeCapacity);
    }
    //
    public void SetCurrent(float value) {
        float before = Current;
        Current = value;
        ClampCurrent();
        if (!Mathf.Approximately(before, Current))
            OnValue?.Invoke(before, Current);
        CheckState();
    }
    public float ModifyCurrent(float value) {
        if (IsLocked) return 0f;
        float before = Current;
        Current += value;
        ClampCurrent();
        if (!Mathf.Approximately(before, Current)) {
            OnValue?.Invoke(before, Current);
        }
        CheckState();
        return Current - before;
    }
    public void ModifyCorrupt(float value){
        float beforeCapacity = CurrentTotal;
        Corrupt = Mathf.Max(0f, Corrupt + value);
        ClampCurrent();
        NotifyCapacityChange(beforeCapacity);
    }
    public void Reset() {
        SetCurrent(CurrentTotal);
    }
    public void Cleanse() {
        SetCurrent(Minimal);
    }
    public bool HasValue(float value = 0f) => Current >= value;
    public bool HasPercent(float ratio) => Ratio >= ratio;
    //
    public virtual void Tick(float dt) {
        OnTick?.Invoke(dt);
    }
    //
    public float Decay(float value)
        => ModifyCurrent(-Mathf.Abs(value));
    public float Regen(float value)
        => ModifyCurrent(Mathf.Abs(value));
}
[System.Serializable]
public class PointModifier {
    public string SourceID;

    public float Flat;
    public float Percent;
    public PointModifier(string sourceID, float value = 0f, bool percent = false) {
        SourceID = sourceID;
        if (percent) {
            Percent = value;
        }
        else {
            Flat = value;
        }
    }
}
[Serializable]
public class GameStack {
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

    public void Initialize(int initialStack = 1) {
        int min = RemoveOnZero ? 1 : 0;
        int maxLimit = Max > 0 ? Max : int.MaxValue;
        Current = Mathf.Clamp(initialStack, min, maxLimit);
    }

    public bool Add(int amount = 1) {
        if (amount <= 0) return false;
        int old = Current;
        Current += amount;
        if (Max > 0) Current = Mathf.Min(Current, Max);

        if (old != Current) {
            OnChanged?.Invoke(old, Current);
            if (IsFull) OnMaxReached?.Invoke();
            return true;
        }
        return false;
    }

    public void Remove(int amount = 1) {
        if (amount <= 0 || Current <= 0) return;
        int old = Current;
        Current = Mathf.Max(0, Current - amount);

        if (old != Current) OnChanged?.Invoke(old, Current);
        if (Current == 0) OnZeroReached?.Invoke();
    }

    public void ClearCurrent() => Remove(Current);

    public float CalculateValue(float baseValue, float scaledValue = 1f, float stackPercent = 0f) {
        if (Current <= 0) return 0f;
        switch (Mode) {
            case StackMode.Linear: return baseValue * (scaledValue * Current);
            case StackMode.Percentage: return baseValue * scaledValue * (1f + stackPercent * Current);
            case StackMode.Additive: return baseValue * (scaledValue + Current);
            default: return baseValue * scaledValue;
        }
    }
}
//
[Serializable]
public class GameStock {
    public int Max = 0; // 0 = Sistem charge nonaktif
    public float RechargeTime = 0f; // > 0 = Otomatis isi ulang 1 charge setiap X detik
    public bool RemoveOnEmpty = false;
    public bool RefreshOnApply = false;

    public int Current = 0;
    public float RechargeProgress => RechargeTime > 0f ? Mathf.Clamp01(rechargeTimer / RechargeTime) : 0f;
    public float RemainingTime => RechargeTime > 0f ? Mathf.Max(0f, RechargeTime - rechargeTimer):0f;
    public bool IsEnabled => Max > 0;
    public bool IsEmpty => IsEnabled && Current <= 0;
    public bool IsFull => !IsEnabled || Current >= Max;

    private float rechargeTimer = 0f;

    public event Action<int, int> OnChanged; // (oldVal, newVal)
    public event Action OnEmpty;
    public bool HasEnough(int amount = 1) => !IsEnabled || Current >= amount;
    public void Initialize(int initialCharge = -1) {
        rechargeTimer = 0f;
        if (!IsEnabled) {
            Current = 0;
            return;
        }
        Current = initialCharge < 0 ? Max : Mathf.Clamp(initialCharge, 0, Max);
    }
    public void Update(float dt) {
        if (!IsEnabled || RechargeTime <= 0f || IsFull) return;

        rechargeTimer += dt;
        if (rechargeTimer >= RechargeTime) {
            rechargeTimer -= RechargeTime;
            Add();
        }
    }
    public void Add(int amount = 1) {
        if (!IsEnabled || amount <= 0) return;
        int old = Current;
        Current = Mathf.Min(Current + amount, Max);

        if (IsFull) rechargeTimer = 0f;
        if (old != Current) OnChanged?.Invoke(old, Current);
    }
    public bool Consume(int amount = 1) {
        if (!IsEnabled) return true;
        if (amount <= 0 || Current < amount) return false;

        int old = Current;
        Current -= amount;
        OnChanged?.Invoke(old, Current);

        if (Current <= 0) {
            Current = 0;
            OnEmpty?.Invoke();
        }
        return true;
    }
    public void Start(bool emptyall = false) {
        if (!IsEnabled) return;
        int old = Current;
        if (emptyall) {
            Current = 0;
        } else if (Current == Max) {
            Current = Max - 1;
        }
        rechargeTimer = 0f;
    }
    public void Reset() {
        if (!IsEnabled || Current == Max) return;
        int old = Current;
        Current = Max;
        rechargeTimer = 0f;
        OnChanged?.Invoke(old, Current);
    }
    public void ClearEvents() {
        OnChanged = null;
        OnEmpty = null;
    }
}
