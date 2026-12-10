using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Ability {
    [System.NonSerialized] public Unit Owner;
    public Level level = new();
    public Ability_Data Data = new();
    public Ability_Combo Combo = new();
    public Ability_Charge Charge = new();
    public Ability_Aim Aim = new();
    public GameStock Stock = new();
    //
    public Ability_Runtime Runtime = new();
    public Ability_Object Objs = new();
    //
    [SerializeReference]
    [SubclassSelector]
    public List<Ability_Cost> Costs = new();
    [SerializeReference]
    [SubclassSelector]
    public List<Ability_Condition> Conditions = new();
    #region Properties
    public bool IsCooldown => Stock.RemainingTime > 0f;
    public bool CanCast => !Runtime.IsCasting && !Runtime.IsActive && !IsCooldown && CheckConditions();
    public Vector2 AIMDir => Aim.GetDirection(Owner.CurrentDir);
    public float CastProgress => Data.CastTime > 0f ? 1f - (Runtime.CastTimer / Data.CastTime) : 1f;
    public Ability_Phase CurrentPhase {
        get {
            if (Data.Phases.Count == 0) return null;
            return Data.Phases[Mathf.Clamp(Combo.Current, 0, Data.Phases.Count - 1)];
        }
    }
    public Sprite CurrentIcon {
        get { return CurrentPhase?.Icon; }
    }
    public Obj_Aim AIMHandle;
    #endregion
    #region Events
    public event System.Action<Ability> OnAttach;
    public event System.Action<Ability> OnDetach;
    public event System.Action<Ability> OnCombatStart;
    public event System.Action<Ability> OnCombatEnd;
    //
    public event System.Action<Ability> OnBeginCast;
    public event System.Action<Ability> OnRelease;
    public event System.Action<Ability> OnCastStart;
    public event System.Action<Ability> OnCastEnd;
    public event System.Action<Ability> OnActiveStart;
    public event System.Action<Ability> OnActiveInterval;
    public event System.Action<Ability> OnActiveUpdate;
    public event System.Action<Ability> OnActiveEnd;
    public event System.Action<Ability> OnCooldownStart;
    public event System.Action<Ability> OnCooldownEnd;
    public event System.Action<Ability> OnCancel;

    public void Attach(Unit owner) {
        Owner = owner;
        Owner.OnStart += CombatStart;
        Owner.OnEnd += CombatEnd;
        OnAttach?.Invoke(this);
        if (Owner.IsInitialized) CombatStart();
    }
    public void Detach() {
        if (Owner == null) return;
        OnDetach?.Invoke(this);
        Objs.UnbindAll();
        Owner.OnStart -= CombatStart;
        Owner.OnEnd -= CombatEnd;
        Owner = null;
    }
    public void CombatStart() => OnCombatStart?.Invoke(this);
    public void CombatEnd() {
        Objs.ReleaseAllActive();
        OnCombatEnd?.Invoke(this);
    }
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
        Aim.Begin();
        Combo.CheckResetOnPress();
        OnBeginCast?.Invoke(this);
        if (Aim.AimOnly) return true;
        if (Charge.Enabled) {
            Charge.Start();
        } else if (!Aim.Enabled) {
            Release();
        }
        return true;
    }
    public void ReleasePress() {
        Runtime.Holding = false;
        if (Aim.AimOnly || Aim.HideAimOnRelease) {
            Aim.End();
            if (Aim.AimOnly) return;
        }
        if (Runtime.IsCharging || Aim.Enabled) {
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
        if (Aim.HideAimOnCast) {
            Aim.End();
        }
        if (Data.HasDuration) {
            Runtime.IsActive = true;
            Runtime.DurationTimer = Data.Duration;
            Runtime.IntervalTimer = Data.Interval;
        }
        else {
            OnActiveEnd?.Invoke(this);
            End();
        }
    }
    void End() {
        Runtime.IsActive = false;
        if (Aim.HideAimOnEnd) { Aim.End(); }
        StartCooldown();

        if (Combo.AutoCombo && Runtime.Holding && Combo.HasNext) {
            Combo.Advance();
            Release();
        }
    }
    #endregion
    public void StartCooldown() {
        Runtime.CooldownTimer = Data.Cooldown;
        OnCooldownStart?.Invoke(this);
    }
    public void UpdateAim(Vector2 delta) {
        Aim.UpdateDrag(delta, Runtime.Holding);
    }
    public void Update(float dt) {
        if (NotifyTime.Update(ref Runtime.CooldownTimer, dt)) {
            OnCooldownEnd?.Invoke(this);
        }
        Combo?.Update(dt);
        Charge?.Update(dt);
        Stock?.Update(dt);

        if (Runtime.IsCasting) {
            Runtime.CastTimer -= dt;
            if (Runtime.CastTimer <= 0) {
                OnCastEnd?.Invoke(this);
                StartActive();
            }
        }

        if (Runtime.IsActive) {
            Runtime.DurationTimer -= dt;
            OnActiveUpdate?.Invoke(this);

            if (Data.Interval > 0f) {
                Runtime.IntervalTimer -= dt; 
                if (Runtime.IntervalTimer <= 0f) {
                    Runtime.IntervalTimer = Data.Interval;
                    OnActiveInterval?.Invoke(this);
                }
            }
            if (Runtime.DurationTimer <= 0) {
                OnActiveEnd?.Invoke(this);
                End();
            }
        }
    }
    public void Cancel() {
        Runtime.Holding = false;

        Runtime.IsCasting = false;
        Runtime.IsActive = false;

        Runtime.CastTimer = 0;
        Runtime.DurationTimer = 0;
        Charge.Cancel();
        Aim.End();
        OnCancel?.Invoke(this);
    }
}