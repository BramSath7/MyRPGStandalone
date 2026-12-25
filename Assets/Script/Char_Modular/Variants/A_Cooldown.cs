using UnityEngine;

[System.Serializable]
public class CooldownConfig : EffectConfig {
    [Header("Target Ability")]
    public CooldownTargetScope TargetScope = CooldownTargetScope.ThisAbility;
    [Tooltip("Isi ID ability jika TargetScope == ByAbilityID")]
    public string TargetAbilityID;

    [Header("Aksi Cooldown / Stock")]
    public CooldownAction Action = CooldownAction.ReduceFlat;
    public float Value = 1f;

    [Header("Pengaman & Limit")]
    [Tooltip("Jika true (khusus OnMeleeHit/OnAreaHit), 1 ayunan serangan hanya memicu 1x meski mengenai banyak musuh")]
    public bool OncePerCast = false;

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex)  {
        if (ability == null) return;

        bool triggeredThisCast = false;
        ability.OnRelease += (_) => triggeredThisCast = false;

        // 1. Jika dipasang pada phase OnHit (OnMeleeHit / OnProjHit / OnAreaHit)
        if (setupPhase == ActionPhase.OnMeleeHit || setupPhase == ActionPhase.OnProjHit || setupPhase == ActionPhase.OnAreaHit) {
            System.Action<Context_Damage> onHit = (ctx) => {
                if (ctx == null || ctx.Attacker != ability.Owner || ctx.Source != ability.Data.ID) return;
                if (ability.Combo != null && ability.Combo.Current != setupIndex) return;

                if (setupPhase == ActionPhase.OnMeleeHit && ctx.HitForm != HitForm.Melee) return;
                if (setupPhase == ActionPhase.OnProjHit && ctx.HitForm != HitForm.Projectile) return;
                if (setupPhase == ActionPhase.OnAreaHit && ctx.HitForm != HitForm.Area) return;

                if (OncePerCast && triggeredThisCast) return;
                triggeredThisCast = true;

                Execute(ability);
            };

            S_Helper_Events.OnHit += onHit;
            ability.OnDetach += (_) => S_Helper_Events.OnHit -= onHit;
            return;
        }

        // 2. Jika dipasang pada phase OnKill
        if (setupPhase == ActionPhase.OnKill)
        {
            System.Action<Context_Damage> onKill = (ctx) => {
                if (ctx == null || ctx.Attacker != ability.Owner || ctx.Source != ability.Data.ID) return;
                if (ability.Combo != null && ability.Combo.Current != setupIndex) return;

                Execute(ability);
            };

            S_Helper_Events.OnKill += onKill;
            ability.OnDetach += (_) => S_Helper_Events.OnKill -= onKill;
            return;
        }

        // 3. Phase standar (OnRelease, OnActive, OnCombo, OnActiveEnd, dll)
        ability.BindPhase(setupPhase, (ab) => {
            if (ab.Combo != null && ab.Combo.Current != setupIndex) return;
            Execute(ab);
        }, true);
    }

    private void Execute(Ability sourceAbility) {
        if (sourceAbility?.Owner == null || !sourceAbility.Owner.IsAlive) return;

        switch (TargetScope) {
            case CooldownTargetScope.ThisAbility:
                ApplyToAbility(sourceAbility);
                break;

            case CooldownTargetScope.ByAbilityID:
                if (string.IsNullOrEmpty(TargetAbilityID)) return;
                var targetAb = sourceAbility.Owner.Abilities?.GetAbility(TargetAbilityID);
                ApplyToAbility(targetAb);
                break;

            case CooldownTargetScope.AllEquipped:
                if (sourceAbility.Owner.Abilities == null) return;
                foreach (var ab in sourceAbility.Owner.Abilities.GetAllAbilities())
                {
                    ApplyToAbility(ab);
                }
                break;
        }
    }
    private void ApplyToAbility(Ability target) {
        if (target?.Stock == null || !target.Stock.IsEnabled) return;

        switch (Action) {
            case CooldownAction.ReduceFlat:
                target.Stock.ReduceRecharge(Value);
                break;

            case CooldownAction.ReducePercent:
                target.Stock.ReduceRechargePercent(Value);
                break;

            case CooldownAction.ResetFull:
                target.Stock.Reset();
                break;

            case CooldownAction.AddStock:
                target.Stock.Add(Mathf.Max(1, Mathf.RoundToInt(Value)));
                break;
        }
    }
}