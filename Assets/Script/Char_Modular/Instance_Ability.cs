using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Ability {
    public C_A_Data SO;
    [System.NonSerialized] public Unit Owner;
    [System.NonSerialized] public object CustomRef;
    public S_Ability_Obj BindObj;
    //
    public Level level = new();
    public Ability_Data Data = new();
    public Ability_Combo Combo = new();
    public Ability_Channel Channel = new();
    public Ability_Aim Aim = new();
    public GameStock Stock = new();
    //
    public Ability_Runtime Runtime = new();
    public Ability_Object Objs = new();
    //
    [SerializeReference] [SubclassSelector]
    public List<Ability_Cost> Costs = new();
    [SerializeReference] [SubclassSelector]
    public List<Cast_Condition> Conditions = new();
    #region Properties
    public bool IsCooldown => Stock != null && !Stock.HasEnough();
    public bool CanCast => 
        !Runtime.IsCasting && !Runtime.IsActive && !IsCooldown && 
        (Owner == null || Owner.Status.CanAct()) && 
        CheckConditions() && CanPayCosts();
    public Vector2 AIMDir => Aim.GetDirection(Owner.CurrentDir);
    public Ability_Phase CurrentPhase {
        get {
            if (Data.Phases.Count == 0) return null;
            return Data.Phases[Mathf.Clamp(Combo.Current, 0, Data.Phases.Count - 1)];
        }
    }
    public Sprite CurrentIcon {
        get { return CurrentPhase?.Icon; }
    }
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
    public event System.Action<Ability> OnCancel;
    //
    public void Attach(Unit owner) {
        Owner = owner;
        var goPrefab = GameCatalog.Instance.GetAsset<GameObject>("Ability_Obj_001");
        if (goPrefab != null) {
            Transform parent = Owner.LoadedUnit != null ? Owner.LoadedUnit.transform : null;
            var goInstance = UnityEngine.Object.Instantiate(goPrefab, parent);

            // Cek di root dulu, jika tidak ada cek di child
            BindObj = goInstance.GetComponent<S_Ability_Obj>()
                   ?? goInstance.GetComponentInChildren<S_Ability_Obj>(true);

            if (BindObj != null) {
                BindObj.Bind(this);
            }
        }
        //
        OnAttach?.Invoke(this);
        if (Owner.InCombat) CombatStart();
        Owner.OnStart += CombatStart;
        Owner.OnEnd += CombatEnd;
    }
    public void Detach() {
        if (Owner == null) return;
        if (Owner.InCombat) CombatEnd();
        OnDetach?.Invoke(this);
        Objs.UnbindAll();
        Owner.OnStart -= CombatStart;
        Owner.OnEnd -= CombatEnd;
        if (BindObj != null) {
            UnityEngine.Object.Destroy(BindObj.gameObject);
            BindObj = null;
        }
        Owner = null;
    }
    public void CombatStart() {
        if (BindObj != null && Owner != null && Owner.LoadedUnit != null) {
            Transform unitTransform = Owner.LoadedUnit.transform;
            if (BindObj.transform.parent != unitTransform) {
                BindObj.transform.SetParent(unitTransform,false);
                BindObj.transform.localPosition = Vector3.zero;
                BindObj.transform.localRotation = Quaternion.identity;
            }
            BindObj.Bind(this);
        }
        OnCombatStart?.Invoke(this);
    }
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
    public bool CanPayCosts() {
        if (Costs == null) return false;
        foreach (var cost in Costs) {
            if (cost != null && !cost.CanPay(this)) return false;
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

        if (Combo.ForcedCombo.HasValue) {
            Combo.Advance(Combo.GetCombo());
        }

        OnBeginCast?.Invoke(this);
        if (Aim.AimOnly) return true;
        if (Channel.Enabled) {
            Channel.Start();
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
        if (Channel.IsCharging || Aim.Enabled) {
            Release();
        }
    }
    public void ForceReleaseFromChannel() {
        if (Channel != null && Channel.IsCharging) {
            Release();
        }
    }
    #endregion
    #region Cast
    void Release() {
        if (IsCooldown) return;
        if (!TryPayCosts()) return;
        Stock?.Consume(1);
        if (Channel.IsCharging) Channel.Stop();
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

        if (Combo.ForcedCombo.HasValue) {
            Combo.Advance(Combo.GetCombo());
            if (Combo.AutoCombo && Runtime.Holding) Release();
        }
        else if (Combo.HasNext) {
            Combo.Advance();
            if (Combo.AutoCombo && Runtime.Holding) Release();
        }
        else { Combo.Reset(); }
    }
    public void EndActive() {
        if (!Runtime.IsActive) return;
        Runtime.DurationTimer = 0f;
        OnActiveEnd?.Invoke(this);
        End();
    }
    #endregion
    public void UpdateAim(Vector2 delta) {
        Aim.UpdateDrag(delta, Runtime.Holding);
    }
    public void Update(float dt) {
        Combo?.Update(dt);
        Channel?.Update(dt);
        Stock?.Update(dt);
        //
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
        Channel.Cancel();
        Aim.End();
        OnCancel?.Invoke(this);
    }
    //
}