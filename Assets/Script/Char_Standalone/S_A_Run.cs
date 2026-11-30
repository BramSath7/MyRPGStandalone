using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Ability {
    [System.NonSerialized] public Unit Owner;
    public Ability_Data Data = new();
    public Ability_Runtime Runtime = new();
    public Ability_Combo Combo = new();
    public Ability_Charge Charge = new();
    public GameStock Stock = new();
    //
    [SerializeReference]
    [SubclassSelector]
    public List<Ability_Cost> Costs = new();
    [SerializeReference]
    [SubclassSelector]
    public List<Ability_Condition> Conditions = new();
    #region Properties
    public bool IsCooldown => Runtime.CooldownTimer > 0f;
    public bool CanCast => !Runtime.IsCasting && !Runtime.IsActive && !IsCooldown && CheckConditions();
    public Vector2 AIMDir => Data.IsAim && AIMHandle != null ? AIMHandle.LockedDir : Owner.CurrentDir;
    public float CastProgress => Data.CastTime > 0f ? 1f - (Runtime.CastTimer / Data.CastTime) : 1f;
    public Ability_Phase CurrentPhase {
        get {
            if (Data.Phases.Count == 0) return null;
            return Data.Phases[Mathf.Clamp(Runtime.CurrentCombo, 0, Data.Phases.Count - 1)];
        }
    }
    public Sprite CurrentIcon {
        get { return CurrentPhase?.Icon; }
    }
    public Ability_Aim AIMHandle;
    #endregion
    #region Events
    public event System.Action<Ability> OnBeginCast;
    public event System.Action<Ability> OnRelease;
    public event System.Action<Ability> OnCastStart;
    public event System.Action<Ability> OnCastEnd;
    public event System.Action<Ability> OnActiveStart;
    public event System.Action<Ability> OnActiveUpdate;
    public event System.Action<Ability> OnActiveEnd;
    public event System.Action<Ability> OnCooldownStart;
    public event System.Action<Ability> OnCooldownEnd;
    public event System.Action<Ability> OnCancel;
    //
    #endregion
    #region Condition
    public bool CheckConditions() {
        foreach (var condition in Conditions) {
            if (!condition.IsValid(this)) return false;
        }
        return true;
    }
    public bool TryPayCosts() {
        foreach (var cost in Costs) {
            if (!cost.CanPay(this)) return false;
        }
        foreach (var cost in Costs) {
            cost.Pay(this);
        }
        return true;
    }
    #endregion
    #region Input
    public bool Press(){
        Runtime.Holding = true;
        if (!CanCast) return false;
        if (Data.IsAim && AIMHandle != null) {
            AIMHandle.ResetAIM();
            AIMHandle.SetVisible(true);
            AIMHandle.LockTarget = Data.LockTarget;
        }
        Combo.CheckResetOnPress();
        OnBeginCast?.Invoke(this);
        if (Charge.Enabled) {
            Charge.Start();
        } else if (!Data.IsAim) {
            Release();
        }
        return true;
    }
    public void ReleasePress() {
        Runtime.Holding = false;
        if (Runtime.IsCharging || Data.IsAim) {
            Release();
        }
    }
    #endregion
    #region Cast
    void Release() {
        if (IsCooldown) return;
        if (Runtime.IsCharging) Charge.Stop();
        OnRelease?.Invoke(this);
        if (Data.HasCastTime) {
            Runtime.IsCasting = true;
            Runtime.CastTimer = Data.CastTime;
            OnCastStart?.Invoke(this);
        }
        else {
            StartActive();
        }
    }
    void StartActive() {
        Runtime.IsCasting = false;
        OnActiveStart?.Invoke(this);
        if (Data.HasDuration) {
            Runtime.IsActive = true;
            Runtime.DurationTimer = Data.Duration;
        }
        else {
            OnActiveEnd?.Invoke(this);
            End();
        }
    }
    void End() {
        Runtime.IsActive = false;
        if (AIMHandle != null) {
            AIMHandle.LockTarget = false;
            AIMHandle?.SetVisible(false); 
        }
        ResetAim();
        StartCooldown();

        if (Combo.AutoCombo && Runtime.Holding && Combo.HasNext) {
            Combo.Advance();
            Release();
        }
    }
    #endregion
    #region Cooldown
    public void StartCooldown() {
        Runtime.CooldownTimer = Data.Cooldown;
        OnCooldownStart?.Invoke(this);
    }
    #endregion
    #region Aim
    public void UpdateAim(Vector2 delta) {
        Runtime.ScreenDelta = delta;
        AIMHandle?.UpdateAIM(delta, Data.MaxRange);
    }
    public void ResetAim() {
        Runtime.ScreenDelta = Vector2.zero;
        AIMHandle?.ResetAIM();
    }
    #endregion
    #region Update
    public void Update(float dt) {
        if (NotifyTime.Update(ref Runtime.CooldownTimer, dt)) {
            OnCooldownEnd?.Invoke(this);
        }
        Combo.Update(dt);
        Charge.Update(dt);
        Stock.Update(dt);

        if (Runtime.IsCasting) {
            Runtime.CastTimer -= dt;
            if (Runtime.CastTimer <= 0)  {
                OnCastEnd?.Invoke(this);
                StartActive();
            }
        }

        if (Runtime.IsActive) {
            Runtime.DurationTimer -= dt;
            OnActiveUpdate?.Invoke(this);
            if (Runtime.DurationTimer <= 0) {
                OnActiveEnd?.Invoke(this);
                End();
            }
        }
    }

    #endregion
    public void Cancel() {
        Runtime.Holding = false;

        Runtime.IsCasting = false;
        Runtime.IsActive = false;

        Runtime.CastTimer = 0;
        Runtime.DurationTimer = 0;
        Charge.Cancel();
        if (AIMHandle != null) {
            AIMHandle.LockTarget = false;
            AIMHandle.SetVisible(false);
        }

        ResetAim();
        OnCancel?.Invoke(this);
    }
}
//