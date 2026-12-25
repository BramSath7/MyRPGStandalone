using System;
using UnityEngine;

public static class S_Helper_Events {
    public static event System.Action<Context_Damage> OnAttacked;
    public static event System.Action<Context_Damage> OnBlocked;
    public static event System.Action<Context_Damage> OnHit;
    public static event System.Action<Context_Damage> OnKill;
    //
    public static event Action<Unit, float> OnHealed;
    public static event Action<Unit> OnShieldBroken;
    public static event Action<Buff_Inst> OnBuffApplied;
    public static event Action<Buff_Inst> OnBuffRemoved;
    //
    public static Action<ForceContext> OnForceStart;
    public static Action<ForceContext, float> OnForceUpdate;
    public static Action<ForceContext> OnForceComplete;
    public static Action<ForceContext> OnForceCancel;
    public static void ApplyAttacked(this Context_Damage ctx) {
        if (ctx == null) return;
        OnAttacked?.Invoke(ctx);
    }
    public static void ApplyOnHit(this Context_Damage ctx) {
        if (ctx == null || ctx.Additional) return;
        OnHit?.Invoke(ctx);
    }
    public static void ApplyBlocked(this Unit broadcaster, Context_Damage blocked)
        => OnBlocked?.Invoke(blocked);
    public static void ApplyOnKill(this Context_Damage ctx) {
        if (ctx == null) return;
        OnKill?.Invoke(ctx);
    }
    //
    public static void ApplyHealed(this Unit target, float amount) => OnHealed?.Invoke(target, amount);
    public static void ApplyShieldBroken(this Unit target) => OnShieldBroken?.Invoke(target);
    public static void ApplyBuffApplied(this Buff_Inst buff) => OnBuffApplied?.Invoke(buff);
    public static void ApplyBuffRemoved(this Buff_Inst buff) => OnBuffRemoved?.Invoke(buff);
    //
    public static void ForceStart(this ForceContext ctx) => OnForceStart?.Invoke(ctx);
    public static void ForceUpdate(this ForceContext ctx, float t) => OnForceUpdate?.Invoke(ctx, t);
    public static void ForceComplete(this ForceContext ctx) => OnForceComplete?.Invoke(ctx);
    public static void ForceCancel(this ForceContext ctx) => OnForceCancel?.Invoke(ctx);
    //

    public static void BindPhase(this Ability ability, ActionPhase phase, Action<Ability> callback, bool bind = true) {
        if (ability == null || callback == null) return;

        switch (phase) {
            case ActionPhase.OnChannel:
                ability.OnBeginCast -= callback;
                if (bind) ability.OnBeginCast += callback;
                break;
            case ActionPhase.OnRelease:
                ability.OnRelease -= callback;
                if (bind) ability.OnRelease += callback;
                break;
            case ActionPhase.OnCancel:
                ability.OnCancel -= callback;
                if (bind) ability.OnCancel += callback;
                break;
            case ActionPhase.OnCombo:
                if (ability.Combo != null && bind) {
                    Action<int> comboHandler = (_) => callback(ability);
                    Action<Ability> detachHandler = null;
                    detachHandler = (_) => {
                        ability.Combo.OnChanged -= comboHandler;
                        ability.OnDetach -= detachHandler;
                    };

                    ability.Combo.OnChanged += comboHandler;
                    ability.OnDetach += detachHandler;
                }
                break;
            // 
            case ActionPhase.OnActive:
                ability.OnActiveStart -= callback;
                if (bind) ability.OnActiveStart += callback;
                break;
            case ActionPhase.OnActiveInterval:
                ability.OnActiveInterval -= callback;
                if (bind) ability.OnActiveInterval += callback;
                break;
            case ActionPhase.OnActiveEnd:
                ability.OnActiveEnd -= callback;
                if (bind) ability.OnActiveEnd += callback;
                break;
            //
            case ActionPhase.OnMeleeHit:
            case ActionPhase.OnProjHit:
            case ActionPhase.OnAreaHit:
                ability.OnAttach += (ab) => {
                    void hitListener(Context_Damage ctx) {
                        // 1. Pastikan penyerang adalah pemilik Ability ini
                        if (ctx.Attacker != ab.Owner) return;

                        // (Opsional) Jika ctx.Source diisi ID Ability (misal: "fireball"), aktifkan baris ini:
                        // if (ctx.Source != ab.Data.ID) return;

                        // 2. Cocokkan ActionPhase dengan HitForm (bukan ActionType)
                        bool matchForm = phase switch {
                            ActionPhase.OnMeleeHit => ctx.HitForm == HitForm.Melee,
                            ActionPhase.OnProjHit => ctx.HitForm == HitForm.Projectile,
                            ActionPhase.OnAreaHit => ctx.HitForm == HitForm.Area,
                            _ => false
                        };

                        if (matchForm) { callback(ab); }
                    }
                    ;

                    OnHit += hitListener;
                    ab.OnDetach += _ => OnHit -= hitListener;
                };
                break;
            //
            case ActionPhase.OnKill:
                ability.OnAttach += (ab) => {
                    System.Action<Context_Damage> killListener = (ctx) => {
                        // Pastikan pembunuhnya adalah pemilik Ability ini
                        if (ctx.Attacker == ab.Owner)
                        {
                            callback(ab);
                        }
                    };
                    OnKill += killListener;
                    ab.OnDetach += _ => OnKill -= killListener;
                };
                break;
            case ActionPhase.OnAttacked:
                ability.OnAttach += (ab) => {
                    System.Action<Context_Damage> attackedListener = (ctx) => {
                        if (ctx.Target == ab.Owner) {
                            callback(ab);
                        }
                    };
                    OnHit += attackedListener;
                    ab.OnDetach += _ => OnHit -= attackedListener;
                };
                break;

        }
    }
    private static void BindGlobalCombatEvent(this Ability ability, Action<Action<Context_Damage>> subscribe,
        Action<Action<Context_Damage>> unsubscribe, Action<Context_Damage> listener) {
        Action<Ability> onAttach = null;
        Action<Ability> onDetach = null;

        onAttach = (ab) => {
            subscribe(listener);
            ab.OnDetach += onDetach;
        };

        onDetach = (ab) => {
            unsubscribe(listener);
            ab.OnDetach -= onDetach; // Bersihkan dirinya sendiri agar tidak menumpuk
        };

        ability.OnAttach += onAttach;
    }
}
