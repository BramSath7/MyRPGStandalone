using UnityEngine;
[System.Serializable]
public class ModStat : BuffConfig {
    public IDValue KeyMulti;
    public bool Percent;
    public override void Bind(Buff_Inst inst) {
        if (string.IsNullOrEmpty(KeyMulti.ID)) return;
        inst.OnAdd += (b) => b.Owner.Stats.AddMod(KeyMulti.ID, new PointModifier(b.ID, GetModuleValue(b), Percent));
        inst.OnRefresh += (b) => {
            b.Owner.Stats.RemoveMod(KeyMulti.ID, b.ID);
            b.Owner.Stats.AddMod(KeyMulti.ID, new PointModifier(b.ID, GetModuleValue(b), Percent));
        };
        inst.OnRemove += (b) => b.Owner.Stats.RemoveMod(KeyMulti.ID, b.ID);
    }
}
[System.Serializable]
public class ModShield : BuffConfig {
    public override void Bind(Buff_Inst inst) {
        inst.OnAdd += (b) => {
            if (!b.Owner.Stats.Has("Shield")) b.Owner.Stats.Add<GamePoint>("Shield");
            b.Owner.Stats.Get<GamePoint>("Shield")?.ModifyCurrent(GetModuleValue(b));
        };
        inst.OnRefresh += (b) => b.Owner.Stats.Get<GamePoint>("Shield")?.ModifyCurrent(GetModuleValue(b));
    }
}
[System.Serializable]
public class ModControll: BuffConfig {
    public ControllState ControllFlag = ControllState.None;
    public override void Bind(Buff_Inst inst) {
        inst.OnAdd += (b) => b.Owner.Status.AddCC(ControllFlag);
        inst.OnRemove += (b) => b.Owner.Status.RemoveCC(ControllFlag);
    }
}
[System.Serializable]
public class OvertimeDamage: BuffConfig {
    public DamageType Type = DamageType.DoT;
    public float TickMulti = 1f;
    public override void Bind(Buff_Inst inst) {
        inst.OnTrigger += (b) => {
            b.Source.CalcDmg(new Context_Damage {
                Attacker = b.Source,
                 Target = b.Owner.LoadedUnit,
                 ActionType = ActionType.Additional,
                 HitForm = HitForm.None,
                 DamageType = Type,
                 Element = b.Source.Element,
                 Source = b.ID,
                 BaseDamage = GetModuleValue(b),
                 Additional = true
            });
        };
    }
}
[System.Serializable]
public class AdditionalDamage: BuffConfig {
    public string ReqSourceID;
    //
    public bool ConsumeStackOnHit = false;
    public int StackConsumed = 1;
    public bool ScaleWithCurrentStacks = false;
    public override void Bind(Buff_Inst inst) {
        void OnHitListener(Context_Damage damage) {
            if (inst.Owner == null || !inst.Owner.IsAlive) return;
            if (damage == null || damage.Attacker != inst.Owner || damage.Additional) return;
            if (damage.Target == null || damage.Target.IsDead) return;

            string targetSource = string.IsNullOrEmpty(ReqSourceID) ? damage.Source : ReqSourceID;
            float finalRate = GetModuleValue(inst);
            if (!ScaleWithCurrentStacks && inst.Stack != null && inst.Stack.Current > 1) {
                finalRate /= inst.Stack.Current;
            }
            inst.Owner.OwnerAddHit(damage, targetSource, finalRate);
            if (ConsumeStackOnHit && inst.Stack != null) {
                inst.Stack.Remove(-StackConsumed);
                if (inst.Stack.Current <= 0) {
                    inst.Owner.Buff.Remove(inst.ID);
                }
            }
        }
        inst.OnAdd += (_) => S_Helper_Events.OnHit += OnHitListener;
        inst.OnRemove += (_) => S_Helper_Events.OnHit -= OnHitListener;
    }
}
// Modul Reflect (Mendengarkan OnHit atau OnAttacked saat Owner menjadi Target)
[System.Serializable]
public class ReflectDamage : BuffConfig
{
    public float RateMultiplier = 1f;

    public override void Bind(Buff_Inst inst)
    {
        System.Action<Context_Damage> onDamagedListener = (ctx) => {
            if (inst.Owner == null || !inst.Owner.IsAlive) return;
            inst.Owner.ReflectDamagePercent(ctx, GetModuleValue(inst) * RateMultiplier);
        };

        inst.OnAdd += (_) => S_Helper_Events.OnHit += onDamagedListener;
        inst.OnRemove += (_) => S_Helper_Events.OnHit -= onDamagedListener;
    }
}

// Modul SpellVamp / Lifesteal (Mendengarkan OnHit saat Owner menjadi Attacker)
[System.Serializable]
public class VampDamage : BuffConfig {
    public float RateMultiplier = 1f;

    public override void Bind(Buff_Inst inst) {
        System.Action<Context_Damage> onHitListener = (ctx) => {
            if (inst.Owner == null || !inst.Owner.IsAlive) return;
            inst.Owner.SpellVamp(ctx, GetModuleValue(inst) * RateMultiplier);
        };

        inst.OnAdd += (_) => S_Helper_Events.OnHit += onHitListener;
        inst.OnRemove += (_) => S_Helper_Events.OnHit -= onHitListener;
    }
}
