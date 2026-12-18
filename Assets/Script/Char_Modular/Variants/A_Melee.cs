
using UnityEngine;

[System.Serializable]
public class HitboxMeele : EffectConfig
{
    public override void BindEvents(Ability ability, ActionPhase phase, int comboIndex)
    {
        ability.OnAttach += (a) => {

        };
        ability.OnCombatStart += (a) => {
            foreach (var combo in a.BindObj.Combo)
            {
                BindCombo(combo, ability);
            }
        };
    }
    private void BindCombo(Obj_Hitboxes combo, Ability ability)
    {
        foreach (var hb in combo.Hitboxes)
        {
            hb.OnHit += (col) => {
                if (col.TryGetEnemy(ability.Owner, out var enemy))
                {
                    var ctx = new Context_Damage
                    {
                        Attacker = ability.Owner,
                        Target = enemy,
                        BaseDamage = ability.Owner.Stats.Get("Attack").Value * 1f
                    };
                    ability.Owner.CalcDmg(ctx);
                }
            };
        }
    }

}

[System.Serializable]
public class CharCounter : EffectConfig
{
    public CounterTriggerMode Mode = CounterTriggerMode.OnBlockedOrParry;
    public bool RequireAbilityActive = true;
    public bool EndActiveOnCounter = true;

    [Header("Aksi Balasan")]
    public string CounterAnimTrigger = "Counter";
    public float DamageMultiplier = 1.5f;
    public int ForceNextCombo = -1;

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex)
    {
        if (ability == null || setupPhase != ActionPhase.OnAttacked) return;

        System.Action<Context_Damage> handler = (ctx) => TryCounter(ability, ctx, setupIndex);
        if (Mode == CounterTriggerMode.OnBlockedOrParry || Mode == CounterTriggerMode.Both)
            S_Helper_Calc.OnBlocked += handler;
        if (Mode == CounterTriggerMode.OnDamaged || Mode == CounterTriggerMode.Both)
            S_Helper_Calc.OnAttacked += handler;

        // Wajib unbind dari static event saat Ability dilepas agar tidak memory leak
        ability.OnDetach += (_) => {
            S_Helper_Calc.OnBlocked -= handler;
            S_Helper_Calc.OnAttacked -= handler;
        };
    }

    private void TryCounter(Ability a, Context_Damage incoming, int setupIndex)
    {
        if (a == null || incoming == null || a.Owner == null) return;

        // 1. Filter global event: pastikan yang diserang adalah Owner dari ability ini
        if (incoming.Target != (IDamageable)a.Owner.LoadedUnit) return;

        // 2. Cegah infinite loop dari serangan Counter atau Additional
        if (incoming.ActionType == ActionType.Counter || incoming.Additional || incoming.Depth > 0) return;
        if (a.Combo.Current != setupIndex) return;
        if (RequireAbilityActive && !a.Runtime.IsActive) return;

        Unit owner = a.Owner;
        Unit attacker = incoming.Attacker;
        if (!owner.IsAlive || attacker == null || !attacker.IsAlive) return;

        // 3. Filter khusus Mode OnDamaged: abaikan jika serangan sebenarnya ditangkis oleh Invulnerability atau Block
        if (Mode == CounterTriggerMode.OnDamaged)
        {
            if (owner.Stats.Has("Invulnerablility")) return;
            var blockStat = owner.Stats.Get<GamePoint>("Block");
            if (blockStat != null && blockStat.HasValue()) return;
        }

        // 4. Hadapkan karakter ke penyerang & putar animasi counter
        if (owner.LoadedUnit != null && attacker.LoadedUnit != null)
        {
            Vector2 dir = (attacker.LoadedUnit.rb.position - owner.LoadedUnit.rb.position).normalized;
            if (dir.sqrMagnitude > 0.001f)
                owner.LoadedUnit.AnimBody(dir, CounterAnimTrigger, a.Combo.Current);
        }

        // 5. Berikan damage balasan ke penyerang (jika DamageMultiplier > 0)
        if (DamageMultiplier > 0f)
        {
            float atk = owner.Stats.Get("Attack")?.Value ?? 10f;
            owner.CalcDmg(new Context_Damage
            {
                Attacker = owner,
                Target = attacker.LoadedUnit,
                ActionType = ActionType.Counter,
                HitForm = HitForm.Melee,
                DamageType = DamageType.Direct,
                Element = a.Data.Element,
                Source = a.Data.ID,
                BaseDamage = atk * DamageMultiplier,
                Additional = true,
                Depth = incoming.Depth + 1
            });
        }

        if (ForceNextCombo >= 0) a.Combo.SetForced(ForceNextCombo);
        if (EndActiveOnCounter) a.EndActive();
    }
}
