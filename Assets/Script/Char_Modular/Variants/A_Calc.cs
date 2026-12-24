using System;
using System.Collections.Generic;
using UnityEngine;
[System.Serializable]
public class LockDamageMob : EffectConfig {
    public SelectType Type = SelectType.Enemy;   // Player | Enemy
    public SelectGroup Group = SelectGroup.All;  // Self | Other | All
    public IDAmount SourceValue = new() { ID = "Attack", Value = 1f };

    [Header("Klasifikasi Damage")]
    public ActionType ActionType = ActionType.Skill;
    public HitForm HitForm = HitForm.Area;
    public DamageType DamageType = DamageType.Direct;

    [Header("Filter Jarak (<= 0 = Semua di Arena)")]
    public float MaxRadius = 0f;

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex)
    {
        if (ability == null) return;

        ability.BindPhase(setupPhase, (ab) =>
        {
            if (ab.Combo.Current != setupIndex) return;
            ExecuteDamage(ab);
        }, true);
    }

    private void ExecuteDamage(Ability ability)
    {
        var owner = ability.Owner;
        if (owner == null || !owner.IsAlive) return;

        var targets = owner.GetDamageableTargets(Type, Group);
        if (targets.Count == 0) return;

        float statVal = owner.Stats.Get(SourceValue.ID)?.Value ?? 10f;
        Vector2 origin = owner.LoadedUnit != null ? (Vector2)owner.LoadedUnit.transform.position : owner.CurrentPos;
        float radiusSqr = MaxRadius * MaxRadius;

        foreach (var t in targets)
        {
            if (t == null || t.IsDead) continue;

            if (MaxRadius > 0f && t is ITargetable targetable)
            {
                if (!targetable.IsValid) continue;
                if ((origin - targetable.Position).sqrMagnitude > radiusSqr) continue;
            }

            owner.CalcDmg(new Context_Damage
            {
                Attacker = owner,
                Target = t,
                ActionType = ActionType,
                HitForm = HitForm,
                DamageType = DamageType,
                Element = ability.Data.Element,
                Source = ability.Data.ID,
                BaseDamage = statVal * SourceValue.Value
            });
        }
    }
}
[System.Serializable]
public class LockHealAlly : EffectConfig {
    public SelectType PlayerOrEnemy = SelectType.Player;
    public SelectGroup Units = SelectGroup.All;
    public IDAmount SourceValue = new() { ID = "Attack", Value = 1f };

    [Header("Opsi Heal")]
    [Tooltip("Tambahan heal berdasarkan persen Max Health target (misal 0.1 = 10% Max HP)")]
    public float TargetMaxHPPercent = 0f;
    public float MaxRadius = 0f; // <= 0 = Semua unit sesuai filter di arena

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex)
    {
        if (ability == null) return;

        ability.BindPhase(setupPhase, (ab) =>
        {
            if (ab.Combo.Current != setupIndex) return;
            ExecuteHeal(ab);
        }, true);
    }
    private void ExecuteHeal(Ability ability)
    {
        var owner = ability.Owner;
        if (owner == null || !owner.IsAlive) return;

        var targets = owner.GetDamageableTargets(PlayerOrEnemy, Units);
        if (targets.Count == 0) return;

        float statVal = owner.Stats.Get(SourceValue.ID)?.Value ?? 0f;
        float baseHeal = statVal * SourceValue.Value;

        Vector2 origin = owner.LoadedUnit != null ? (Vector2)owner.LoadedUnit.transform.position : owner.CurrentPos;
        float radiusSqr = MaxRadius * MaxRadius;

        foreach (var t in targets)
        {
            if (t == null || t.IsDead) continue;

            if (MaxRadius > 0f && t is ITargetable targetable)
            {
                if (!targetable.IsValid) continue;
                if ((origin - targetable.Position).sqrMagnitude > radiusSqr) continue;
            }

            if (t is Object_Character charObj && charObj.Runtime != null)
            {
                var hp = charObj.Runtime.Stats.Get<GamePoint>("Health");
                if (hp != null)
                {
                    float total = baseHeal + (hp.CurrentTotal * TargetMaxHPPercent);
                    if (total > 0f) hp.ModifyCurrent(total);
                }
            }
            else if (t is S_Obj_Mob mobObj && mobObj.Runtime != null)
            {
                var mob = mobObj.Runtime;
                float total = baseHeal + (mob.MaxHealth * TargetMaxHPPercent);
                if (total > 0f)
                {
                    mob.Health = Mathf.Min(mob.MaxHealth, mob.Health + total);
                }
            }
        }
    }

}

//

