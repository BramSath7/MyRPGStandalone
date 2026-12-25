using UnityEngine;

[System.Serializable]
public class ComboFlowConfig : EffectConfig
{
    [Header("Target Ability")]
    public CooldownTargetScope TargetScope = CooldownTargetScope.ThisAbility; // ThisAbility | ByAbilityID | AllEquipped
    public string TargetAbilityID;

    [Header("Aksi Combo")]
    public ComboFlowAction Action = ComboFlowAction.SetForcedNext;
    [Tooltip("Dipakai untuk JumpToIndex & SetForcedNext (berbasis 0)")]
    public int TargetIndex = 0;
    [Tooltip("Dipakai untuk ConsumeAmount (-1 = habiskan semua)")]
    public int ConsumeAmount = 1;

    [Header("Pengaman")]
    public bool OncePerCast = true;

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex)
    {
        if (ability == null) return;

        bool triggeredThisCast = false;
        ability.OnRelease += (_) => triggeredThisCast = false;

        // 1. Jika dipasang pada phase OnHit (misal: jika Hit-1 kena musuh, lompat ke Finisher!)
        if (setupPhase == ActionPhase.OnMeleeHit || setupPhase == ActionPhase.OnProjHit || setupPhase == ActionPhase.OnAreaHit)
        {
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

        // 3. Phase standar (OnRelease, OnActiveEnd, OnAttacked, dll)
        ability.BindPhase(setupPhase, (ab) => {
            if (ab.Combo != null && ab.Combo.Current != setupIndex) return;
            Execute(ab);
        }, true);
    }

    private void Execute(Ability sourceAbility)
    {
        if (sourceAbility?.Owner == null) return;

        switch (TargetScope)
        {
            case CooldownTargetScope.ThisAbility:
                ApplyToCombo(sourceAbility.Combo);
                break;

            case CooldownTargetScope.ByAbilityID:
                if (string.IsNullOrEmpty(TargetAbilityID)) return;
                var targetAb = sourceAbility.Owner.Abilities?.GetAbility(TargetAbilityID);
                ApplyToCombo(targetAb?.Combo);
                break;

            case CooldownTargetScope.AllEquipped:
                if (sourceAbility.Owner.Abilities == null) return;
                foreach (var ab in sourceAbility.Owner.Abilities.GetAllAbilities())
                {
                    ApplyToCombo(ab?.Combo);
                }
                break;
        }
    }

    private void ApplyToCombo(Ability_Combo combo)
    {
        if (combo == null || combo.MaxCombo <= 1) return;

        switch (Action)
        {
            case ComboFlowAction.AdvanceNext:
                combo.Advance();
                break;

            case ComboFlowAction.JumpToIndex:
                combo.Advance(TargetIndex);
                break;

            case ComboFlowAction.SetForcedNext:
                combo.SetForced(TargetIndex);
                break;

            case ComboFlowAction.ResetToZero:
                combo.Reset();
                break;

            case ComboFlowAction.ConsumeAmount:
                combo.Consume(ConsumeAmount);
                break;
        }
    }
}
