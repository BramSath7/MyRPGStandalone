
[System.Serializable]
public class AdditionalDamage : BuffConfig
{
    public string ReqSourceID;
    //
    public bool ConsumeStackOnHit = false;
    public int StackConsumed = 1;
    public bool ScaleWithCurrentStacks = false;
    public override void Bind(Buff_Inst inst)
    {
        void OnHitListener(Context_Damage damage)
        {
            if (inst.Owner == null || !inst.Owner.IsAlive) return;
            if (damage == null || damage.Attacker != inst.Owner || damage.Additional) return;
            if (damage.Target == null || damage.Target.IsDead) return;

            string targetSource = string.IsNullOrEmpty(ReqSourceID) ? damage.Source : ReqSourceID;
            float finalRate = GetModuleValue(inst);
            if (!ScaleWithCurrentStacks && inst.Stack != null && inst.Stack.Current > 1)
            {
                finalRate /= inst.Stack.Current;
            }
            inst.Owner.OwnerAddHit(damage, targetSource, finalRate);
            if (ConsumeStackOnHit && inst.Stack != null)
            {
                inst.Stack.Remove(-StackConsumed);
                if (inst.Stack.Current <= 0)
                {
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
public class VampDamage : BuffConfig
{
    public float RateMultiplier = 1f;

    public override void Bind(Buff_Inst inst)
    {
        System.Action<Context_Damage> onHitListener = (ctx) => {
            if (inst.Owner == null || !inst.Owner.IsAlive) return;
            inst.Owner.SpellVamp(ctx, GetModuleValue(inst) * RateMultiplier);
        };

        inst.OnAdd += (_) => S_Helper_Events.OnHit += onHitListener;
        inst.OnRemove += (_) => S_Helper_Events.OnHit -= onHitListener;
    }
}
