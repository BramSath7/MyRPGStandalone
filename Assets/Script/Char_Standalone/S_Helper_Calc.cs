using System.Collections.Generic;
using UnityEngine;
using static UnityEditor.Experimental.AssetDatabaseExperimental.AssetDatabaseCounters;

public static class S_Helper_Calc {
    public static event System.Action<Context_Damage> OnHit;
    public static event System.Action<Context_Damage> OnBlocked;
    public static void ApplyOnHit(this Context_Damage ctx) {
        if (ctx == null || ctx.Additional) return;
        OnHit?.Invoke(ctx);
    }
    public static void ApplyBlocked(this Unit broadcaster, Context_Damage blocked)
        => OnBlocked?.Invoke(blocked);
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
                BaseDamage = valueRate,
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
    public static void HandleBuff(this Unit receiver, Buff_Inst buff) {
        buff.Owner = receiver;
        receiver.Buff.Add(buff);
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
    public static Unit GetJob(JobType type) {
        return type switch {
            JobType.Adventurer => new Adventurer(),
            _ => null
        };
    }

}
