using System;
using System.Collections.Generic;
using UnityEngine;
public static class S_Helper_Calc {
    public static event System.Action<Context_Damage> OnAttacked;
    public static event System.Action<Context_Damage> OnBlocked;
    public static event System.Action<Context_Damage> OnHit;
    public static event System.Action<Context_Damage> OnKill;
    public static System.Action<Context_Dash> OnDashStart;
    public static System.Action<Context_Dash, float> OnDashUpdate;
    public static System.Action<Context_Dash> OnDashComplete;
    public static System.Action<Context_Dash> OnDashCancel;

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
    public static void DashStart(this Context_Dash dash) => OnDashStart?.Invoke(dash);
    public static void DashUpdate(this Context_Dash dash, float update) => OnDashUpdate?.Invoke(dash, update);
    public static void DashComplete(this Context_Dash dash) => OnDashComplete?.Invoke(dash);
    public static void DashCancel(this Context_Dash dash) => OnDashCancel?.Invoke(dash);
    //
    public static void ForceStart(this ForceContext ctx) => OnForceStart?.Invoke(ctx);
    public static void ForceUpdate(this ForceContext ctx, float t) => OnForceUpdate?.Invoke(ctx, t);
    public static void ForceComplete(this ForceContext ctx) => OnForceComplete?.Invoke(ctx);
    public static void ForceCancel(this ForceContext ctx) => OnForceCancel?.Invoke(ctx);
    //
    //
    public static void OwnerAddHit(this Unit owner, Context_Damage ctx, string source, float valueRate) {
        if (owner == null || !owner.IsAlive) return;
        if (ctx.Attacker != owner ||ctx.Additional) return;
        if (ctx.Target == null || ctx.Target.IsDead) return;
        if (ctx.Source == source) {
            owner.CalcDmg(new Context_Damage {
                Attacker = owner,
                Target = ctx.Target,
                Source = "BonusHit",
                Element = owner.Element,
                BaseDamage = ctx.FinalDmg * valueRate,
                Additional = true,
                Depth = ctx.Depth + 1
            });
        }
    }
    public static void ReflectDamagePercent(this Unit owner, Context_Damage ctx, float rate = 0.3f) {
        if (owner == null || !owner.IsAlive) return;
        if (ctx.Target != (IDamageable)owner.LoadedUnit) return; 
        if (ctx.Source == "Reflect" || ctx.FinalDmg <= 0) return; 
        if (ctx.Attacker != null && ctx.Attacker.IsAlive) {
            owner.CalcDmg(new Context_Damage {
                Attacker = owner,
                Target = ctx.Attacker.LoadedUnit,
                Source = "Reflect",
                Element = owner.Element,
                BaseDamage = ctx.FinalDmg * rate,
                Additional = true,
                Depth = ctx.Depth + 1
            });
        }
    }
    public static float SpellVamp(this Unit owner, Context_Damage ctx, float rate = 0.15f) {
        if (owner == null || !owner.IsAlive) return 0f;
        if (ctx.Attacker != owner||ctx.FinalDmg <= 0f) return 0f;
        float healAmount = ctx.FinalDmg * rate;                                
        return owner.Stats.Get<GamePoint>("Health").ModifyCurrent(healAmount);
    }
    // Generic call
    public static void HandleBuff(this Unit receiver, Buff_Inst buff, int stack = 1) {
        if (receiver == null || buff == null || !receiver.IsAlive) return;
        buff.Owner = receiver;
        receiver.Buff.Add(buff, stack);
    }
    public static void SetMod(this GameStat stat, string source, float value, bool percent = false) {
        stat.RemoveModifier(source);
        stat.AddModifier(new PointModifier(source, value, percent));
    }
    //
    public static bool Toggle(this Buff_Inst buff) {
        bool nextState = !buff.IsActive;
        buff.SetActive(nextState);
        return nextState;
    }
    //
    public static BaseStat GetStat(this JobType type) => type switch {
        JobType.Adventurer => new BaseStat(6, 5, 6, 6), // Seimbang, unggul sedikit di fisik & ketahanan
        JobType.Hunter => new BaseStat(5, 5, 8, 5), // Fokus AGI tinggi
        JobType.Corporate => new BaseStat(4, 7, 5, 5), // Fokus INT & taktis
        JobType.Mercenary => new BaseStat(8, 3, 5, 7), // Fokus STR & VIT tinggi
        JobType.Scholar => new BaseStat(3, 9, 5, 4), // Fokus INT maksimal
        JobType.Outlaw => new BaseStat(6, 4, 8, 4), // Fokus AGI & STR (burst/kritikal)
        _ => new BaseStat(5, 5, 5, 5)  // Default untuk None
    };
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
                if (ability.Combo != null) {
                    if (bind) {
                        Action<int> comboHandler = (_) => callback(ability);
                        ability.Combo.OnChanged += comboHandler;
                        ability.OnDetach += (_) => ability.Combo.OnChanged -= comboHandler;
                    }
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
                    };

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
                    S_Helper_Calc.OnKill += killListener;
                    ab.OnDetach += _ => S_Helper_Calc.OnKill -= killListener;
                };
                break;
            case ActionPhase.OnAttacked:
                ability.OnAttach += (ab) => {
                    System.Action<Context_Damage> attackedListener = (ctx) => {
                        // Pastikan yang diserang adalah pemilik Ability ini
                        if (ctx.Target == ab.Owner)
                        {
                            callback(ab);
                        }
                    };
                    S_Helper_Calc.OnHit += attackedListener;
                    ab.OnDetach += _ => S_Helper_Calc.OnHit -= attackedListener;
                };
                break;

        }
    }
}
