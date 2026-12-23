using System;
using System.Collections.Generic;
using UnityEngine;
//
[System.Serializable]
public class Ability_Data {
    [Header("Identity")]
    public string ID;
    public string Name;
    [TextArea]
    public string Desc = "TestDesc";
    public ActionType CastType;
    public ElementType Element;
    [Header("Timing")]
    public float CastTime = 0f;
    public float Duration = 0f;
    public float Interval  = 0f;
    [Header("Phases")]
    public List<Ability_Phase> Phases = new();
    public bool HasCastTime => CastTime > 0f;
    public bool HasDuration => Duration > 0f;
}
[System.Serializable]
public abstract class Cast_Condition {
    public abstract bool IsValid(Ability ability);
}
[System.Serializable]
public abstract class Ability_Cost {
    public ActionPhase PayPhase = ActionPhase.OnRelease;
    public abstract bool CanPay(Ability ability);
    public abstract void Pay(Ability ability);
    public virtual void BindEvents(Ability ability) {
        if (ability == null) return;
        ability.BindPhase(PayPhase, (ab) => {
            if (CanPay(ab)) { Pay(ab); }
            else {
                if (PayPhase == ActionPhase.OnChannel) { ab.ForceReleaseFromChannel(); }
                else if (PayPhase == ActionPhase.OnActiveInterval) {
                    ab.EndActive();
                }
            }
        }, true);
    }
}
[System.Serializable]
public class Ability_Phase {
    public string Animation;
    public float Scale;
    public Sprite Icon;
    public List<Hitbox_Ability> Hitboxes = new();
}
//
[System.Serializable]
public class Ability_Combo {
    public int MaxCombo = 1;
    public float ComboWindow = -1f;
    public bool LoopCombo = false;
    public bool AutoCombo = false;
    //
    public int Current = 0;
    public int? ForcedCombo { get; private set; } = null;
    public float Timer { get; private set; } = 0f;
    //
    public bool HasWindow => ComboWindow >= 0f;
    public bool HasNext => LoopCombo || Current < MaxCombo;
    public bool IsExpired => Timer <= 0f;
    //
    public event System.Action<int> OnStart;
    public event System.Action<int> OnChanged;
    public event System.Action<int> OnEnd;
    //
    public void CheckResetOnPress() {
        if (HasWindow && Timer <= 0f) {
            Reset();
            OnStart?.Invoke(Current);
        }
    }
    public void Advance(int specificCombo = -1) {
        if (specificCombo >= 0) {
            Current = Mathf.Clamp(specificCombo, 0, MaxCombo - 1);
            OnChanged?.Invoke(Current);
        }
        else {
            if (Current < MaxCombo - 1) {
                Current++;
                OnChanged?.Invoke(Current);
            }
            else if (LoopCombo) {
                Current = 0;
                OnEnd?.Invoke(Current);
            }
        }
        if (HasWindow) {
            Timer = ComboWindow;
        }
    }
    public void SetForced(int combo) {
        ForcedCombo = Mathf.Clamp(combo, 0, MaxCombo - 1);
    }
    public int GetCombo() {
        if (ForcedCombo.HasValue) {
            int val = ForcedCombo.Value;
            ForcedCombo = null;
            return val;
        }
        return Current;
    }
    public void Update(float dt) {
        if (HasWindow && Timer > 0f) {
            Timer -= dt;
            if (Timer <= 0f && Current > 0) {
                Reset();
            }
        }
    }
    public void Reset() {
        bool wasActive = Current > 0;
        Current = 0;
        ForcedCombo = null;
        Timer = 0f;
        if (wasActive) {
            OnEnd?.Invoke(Current);
        }
    }
    public int Consume(int amount = -1) {
        if (Current <= 0) return 0;
        int consumed = (amount < 0) ? Current : Mathf.Min(Current, amount);
        Current -= consumed;
        if (Current == 0) {
            Timer = 0f;
            OnEnd?.Invoke(0);
        } else {
            OnChanged?.Invoke(Current);
        }
        return consumed;
    }
}
//
[System.Serializable]
public class Ability_Channel {
    public bool Enabled = false;
    public int MaxLevel = 3;
    public float MaxTime = 3f;
    public bool IsCharging { get; private set; } = false;
    public float Timer { get; private set; } = 0f;
    public int CurrentLevel { get; private set; } = 0;
    private int lastLevel = -1;
    public event Action OnChargingUpdate;
    public event Action<int> OnLevelChanged;
    public void Start() {
        IsCharging = true;
        Timer = 0f;
        lastLevel = -1;
    }
    public void Stop() {
        IsCharging = false;
        CurrentLevel = Mathf.Clamp(Mathf.FloorToInt(Timer), 0, MaxLevel);
    }
    public void Cancel() {
        IsCharging = false;
        Timer = 0f;
        CurrentLevel = 0;
        lastLevel = -1;
    }
    public void Update(float dt) {
        if (!IsCharging) return;

        Timer = Mathf.Min(Timer + dt, MaxTime);
        OnChargingUpdate?.Invoke();

        int level = Mathf.Clamp(Mathf.FloorToInt(Timer), 0, MaxLevel);
        if (level != lastLevel) {
            lastLevel = level;
            CurrentLevel = level;
            OnLevelChanged?.Invoke(level);
        }
    }
}
[System.Serializable]
public class Ability_Runtime {
    public bool Holding;
    public bool IsCasting;
    public bool IsActive;
    //
    public float CastTimer;
    public float DurationTimer;
    public float IntervalTimer;
}