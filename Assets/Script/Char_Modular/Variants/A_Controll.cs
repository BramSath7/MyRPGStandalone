using UnityEngine;

[System.Serializable]
public class CharControll : EffectConfig
{
    [Header("Pengaturan Control")]
    public bool Apply = true; // true = AddCC, false = RemoveCC
    public ControllState ControlType = ControllState.Immobilized;

    [Header("Target (Self vs Musuh saat OnHit)")]
    public bool ApplyToHitTarget = false;
    public float TargetDuration = 1.5f;

    [Header("Otomatis Lepas (Khusus Self)")]
    [Tooltip("Jika true dan Apply == true, otomatis RemoveCC saat phase berakhir atau OnCancel")]
    public bool AutoReleaseOnPhaseEnd = true;

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex)
    {
        if (ability == null) return;

        // 1. Jika diterapkan ke target saat serangan mengenai musuh (OnMeleeHit / OnProjHit / OnAreaHit)
        if (ApplyToHitTarget)
        {
            System.Action<Context_Damage> onHit = (ctx) =>
            {
                if (ctx == null || ctx.Attacker != ability.Owner || ctx.Source != ability.Data.ID) return;
                if (ability.Combo != null && ability.Combo.Current != setupIndex) return;

                if (setupPhase == ActionPhase.OnMeleeHit && ctx.HitForm != HitForm.Melee) return;
                if (setupPhase == ActionPhase.OnProjHit && ctx.HitForm != HitForm.Projectile) return;
                if (setupPhase == ActionPhase.OnAreaHit && ctx.HitForm != HitForm.Area) return;

                ApplyToTarget(ability.Owner, ctx.Target);
            };

            S_Helper_Events.OnHit += onHit;
            ability.OnDetach += (_) => S_Helper_Events.OnHit -= onHit;
            return;
        }

        // 2. Jika diterapkan ke Owner (diri sendiri) pada phase ability
        ability.BindPhase(setupPhase, (ab) =>
        {
            if (ab.Combo != null && ab.Combo.Current != setupIndex) return;
            SetSelfCC(ab.Owner, Apply);
        }, true);

        if (Apply && AutoReleaseOnPhaseEnd)
        {
            if (setupPhase == ActionPhase.OnChannel)
            {
                ability.OnRelease += (ab) => SetSelfCC(ab.Owner, false);
                ability.OnCancel += (ab) => SetSelfCC(ab.Owner, false);
            }
            else if (setupPhase == ActionPhase.OnActive)
            {
                ability.OnActiveEnd += (ab) => SetSelfCC(ab.Owner, false);
                ability.OnCancel += (ab) => SetSelfCC(ab.Owner, false);
            }
        }
    }

    private void SetSelfCC(Unit owner, bool add)
    {
        if (owner?.Status == null || !owner.IsAlive) return;

        if (add)
        {
            owner.Status.AddCC(ControlType);
            if (ControlType.HasFlag(ControllState.Immobilized) && owner.LoadedUnit is IForceable forceable)
                forceable.CancelForce();
        }
        else
        {
            owner.Status.RemoveCC(ControlType);
        }
    }

    private void ApplyToTarget(Unit attacker, IDamageable target)
    {
        if (target == null || target.IsDead) return;

        // Hentikan force/dash yang sedang berjalan pada target jika terkena Immobilized / Stunned
        if (ControlType.HasFlag(ControllState.Immobilized) && target is IForceable forceable)
        {
            forceable.CancelForce();
        }

        if (target is Object_Character charObj && charObj.Runtime != null)
        {
            var inst = new Buff_Inst(ControlType.ToString(), TargetDuration)
            {
                Type = BuffType.Control,
                Source = attacker,
                Owner = charObj.Runtime,
                RefreshDurationOnApply = true
            };
            inst.OnAdd += (_) => charObj.Runtime.Status.AddCC(ControlType);
            inst.OnRemove += (_) => charObj.Runtime.Status.RemoveCC(ControlType);

            // Biarkan Unit_Buff.Add yang memanggil inst.Initialize() agar OnAdd tidak terpanggil 2x
            charObj.Runtime.HandleBuff(inst, 1);
        }
        else if (target is S_Obj_Mob mobObj)
        {
            // Jika S_Obj_Mob punya method CC/Stun tersendiri:
            // mobObj.ApplyCC(ControlType, TargetDuration);
        }
    }
}
