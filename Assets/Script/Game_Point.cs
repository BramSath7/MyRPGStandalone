using System.Collections.Generic;
using UnityEngine;
[System.Serializable]
public class GameStat {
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
        float flat = 0f;
        float percent = 0f;
        foreach (var mod in Modifiers) {
            if (mod.Percent) percent += mod.Value;
            else flat += mod.Value;
        }
        cachedValue = (BaseFlat * BaseMulti) * (1f + percent) + flat;
        dirty = false;
    }

    public virtual void Refresh() => dirty = true;

    public virtual void AddModifier(PointModifier mod) {
        Modifiers.Add(mod);
        dirty = true;
    }

    public virtual void RemoveModifier(PointModifier mod) {
        Modifiers.Remove(mod);
        dirty = true;
    }

    public virtual void RemoveModifier(string id) {
        Modifiers.RemoveAll(x => (x is StatModifier sm && sm.ID == id) || x.SourceID == id);
        dirty = true;
    }
}

[System.Serializable]
public class GamePoint : GameStat
{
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
    public GamePoint(float basePoint, float min = 0f)
    {
        BaseFlat = basePoint;
        Minimal = Mathf.Max(0f, min);
        Refresh();
        Current = CurrentTotal;
        wasEmpty = IsEmpty;
        wasFull = IsFull;
    }

    private void ClampCurrent()
    {
        Current = Mathf.Clamp(Current, Minimal, CurrentTotal);
    }

    private void CheckState()
    {
        bool emptyNow = IsEmpty;
        bool fullNow = IsFull;
        if (emptyNow && !wasEmpty) OnEmpty?.Invoke();
        if (fullNow && !wasFull) OnFull?.Invoke();
        wasEmpty = emptyNow;
        wasFull = fullNow;
    }

    private void NotifyCapacityChange(float before)
    {
        if (!Mathf.Approximately(before, CurrentTotal))
        {
            OnCapacity?.Invoke(before, CurrentTotal);
        }
        CheckState();
    }

    public override void Refresh()
    {
        float beforeCapacity = CurrentTotal;
        base.Refresh();
        ClampCurrent();
        NotifyCapacityChange(beforeCapacity);
    }

    public override void AddModifier(PointModifier mod)
    {
        float beforeCapacity = CurrentTotal;
        base.AddModifier(mod);
        ClampCurrent();
        NotifyCapacityChange(beforeCapacity);
    }

    public override void RemoveModifier(PointModifier mod)
    {
        float beforeCapacity = CurrentTotal;
        base.RemoveModifier(mod);
        ClampCurrent();
        NotifyCapacityChange(beforeCapacity);
    }

    public override void RemoveModifier(string id)
    {
        float beforeCapacity = CurrentTotal;
        base.RemoveModifier(id);
        ClampCurrent();
        NotifyCapacityChange(beforeCapacity);
    }

    public void SetCurrent(float value)
    {
        float before = Current;
        Current = value;
        ClampCurrent();
        if (!Mathf.Approximately(before, Current))
            OnValue?.Invoke(before, Current);
        CheckState();
    }

    public float ModifyCurrent(float value)
    {
        if (IsLocked) return 0f;
        float before = Current;
        Current += value;
        ClampCurrent();
        if (!Mathf.Approximately(before, Current))
        {
            OnValue?.Invoke(before, Current);
        }
        CheckState();
        return Current - before;
    }

    public void ModifyCorrupt(float value)
    {
        float beforeCapacity = CurrentTotal;
        Corrupt = Mathf.Max(0f, Corrupt + value);
        ClampCurrent();
        NotifyCapacityChange(beforeCapacity);
    }

    public void Reset() => SetCurrent(CurrentTotal);
    public void Cleanse() => SetCurrent(Minimal);
    public bool HasValue(float value = 0f) => Current >= value;
    public bool HasPercent(float ratio) => Ratio >= ratio;

    public virtual void Tick(float dt) => OnTick?.Invoke(dt);
    public float Decay(float value) => ModifyCurrent(-Mathf.Abs(value));
    public float Regen(float value) => ModifyCurrent(Mathf.Abs(value));
}
//
[System.Serializable]
public class StatModifier : PointModifier {
    public string ID;
    public StatModifier() { }
    public StatModifier(string id, PointModifier mod) : base(mod?.SourceID, mod?.Value ?? 0f, mod?.Percent ?? false) {
        ID = id;
    }

    public StatModifier(string id, string sourceID, float value = 0f, bool percent = false) : base(sourceID, value, percent) {
        ID = id;
    }
}

[System.Serializable]
public class PointModifier {
    public string SourceID;
    public float Value;
    public bool Percent;

    public PointModifier() { }

    public PointModifier(string sourceID, float value = 0f, bool percent = false)
    {
        SourceID = sourceID;
        Value = value;
        Percent = percent;
    }
}
