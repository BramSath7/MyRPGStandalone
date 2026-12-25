using System;
public static class S_Helper_Calc {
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
}
