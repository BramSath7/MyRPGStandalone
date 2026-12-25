using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class LockBuff : EffectConfig
{
    [Header("Identitas & Data Buff")]
    public string BuffID;
    public BuffType BuffType = BuffType.BoostStat; // Pertahankan jika dipakai untuk kategori UI/Dispel (Buff vs Debuff)
    public int Stacks = 1;
    public float Duration = 3f;
    public float Interval = 0f; // Wajib diisi jika ada modul DoT / HoT di dalam Configs

    [Header("Komposisi Efek Buff (Modular)")]
    [SerializeReference]
    [SubclassSelector]
    public List<BuffConfig> Configs = new();

    [Header("Charge Scaling (Global)")]
    public bool ScaleDurationWithCharge = false;
    public float ChargeDurationBonus = 1f;
    [Tooltip("Opsional: Bonus pengali kekuatan untuk semua modul jika skill di-charge (0 = tidak aktif)")]
    public float ChargePowerBonus = 0f;

    [Header("Targeting")]
    public AimType TargetAim = AimType.Self;
    public SelectType SelectType = SelectType.Player;
    public SelectGroup SelectGroup = SelectGroup.Self;
    public float AreaRadius = 3f;

    [Header("Stance / Lifecycle")]
    public bool RemoveWhenPhaseEnds = false;

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex)
    {
        if (ability == null) return;

        switch (setupPhase)
        {
            case ActionPhase.OnChannel:
                ability.OnBeginCast += (a) => Execute(a, setupIndex);
                if (RemoveWhenPhaseEnds)
                {
                    ability.OnRelease += RemoveFromSelf;
                    ability.OnCancel += RemoveFromSelf;
                }
                break;

            case ActionPhase.OnRelease:
                ability.OnRelease += (a) => Execute(a, setupIndex);
                break;

            case ActionPhase.OnActive:
                ability.OnActiveStart += (a) => Execute(a, setupIndex);
                if (RemoveWhenPhaseEnds)
                {
                    ability.OnActiveEnd += RemoveFromSelf;
                    ability.OnCancel += RemoveFromSelf;
                }
                break;

            case ActionPhase.OnActiveInterval:
                ability.OnActiveInterval += (a) => Execute(a, setupIndex);
                break;

            case ActionPhase.OnCombo:
                if (ability.Combo != null)
                {
                    ability.Combo.OnChanged += (_) => Execute(ability, setupIndex);
                }
                break;

            case ActionPhase.OnMeleeHit:
            case ActionPhase.OnProjHit:
            case ActionPhase.OnAreaHit:
                void onHit(Context_Damage ctx)
                {
                    if (ctx == null || ctx.Attacker != ability.Owner || ctx.Source != ability.Data.ID) return;
                    if (ability.Combo != null && ability.Combo.Current != setupIndex) return;

                    if (TargetAim == AimType.Self)
                    {
                        Execute(ability, setupIndex);
                    }
                    else if (ctx.Target is Object_Character targetChar && !targetChar.IsDead && targetChar.Runtime != null)
                    {
                        ApplyToUnit(targetChar.Runtime, ability);
                    }
                }
                S_Helper_Events.OnHit += onHit;
                ability.OnDetach += (_) => S_Helper_Events.OnHit -= onHit;
                break;

            case ActionPhase.OnKill:
                void onKill(Context_Damage ctx)
                {
                    if (ctx != null && ctx.Attacker == ability.Owner && ctx.Source == ability.Data.ID)
                    {
                        Execute(ability, setupIndex);
                    }
                }
                S_Helper_Events.OnKill += onKill;
                ability.OnDetach += (_) => S_Helper_Events.OnKill -= onKill;
                break;
        }
    }

    private float GetFinalDuration(Ability a)
    {
        float finalDuration = Duration;
        if (ScaleDurationWithCharge && a.Channel != null)
        {
            finalDuration += a.Channel.CurrentLevel * ChargeDurationBonus;
        }
        return finalDuration;
    }

    private float GetPowerMultiplier(Ability a)
    {
        if (ChargePowerBonus > 0f && a.Channel != null)
        {
            return 1f + (a.Channel.CurrentLevel * ChargePowerBonus);
        }
        return 1f;
    }

    private void Execute(Ability a, int setupIndex)
    {
        if (a == null || a.Owner == null || !a.Owner.IsAlive) return;
        if (a.Combo != null && a.Combo.Current != setupIndex) return;

        switch (TargetAim)
        {
            case AimType.Self:
                ApplyToUnit(a.Owner, a);
                break;

            case AimType.Locktarget:
                ITargetable locked = a.Aim?.GetLockedTarget();
                if (locked is Object_Character targetChar && !targetChar.IsDead && targetChar.Runtime != null)
                {
                    ApplyToUnit(targetChar.Runtime, a);
                }
                break;

            case AimType.Ground:
            case AimType.Directional:
                if (a.Owner.LoadedUnit == null) return;
                Vector2 fallback = a.Owner.LoadedUnit.rb.position;
                Vector2 center = (TargetAim == AimType.Ground && a.Aim != null) ? a.Aim.GetTargetPos(fallback) : fallback;

                float rSqr = AreaRadius * AreaRadius;
                foreach (var candidate in a.Owner.GetDamageableTargets(SelectType, SelectGroup))
                {
                    if (candidate is Object_Character unitObj && !unitObj.IsDead && unitObj.Runtime != null)
                    {
                        if ((center - unitObj.rb.position).sqrMagnitude <= rSqr)
                        {
                            ApplyToUnit(unitObj.Runtime, a);
                        }
                    }
                }
                break;
        }
    }

    private void ApplyToUnit(Unit target, Ability a)
    {
        if (target == null || !target.IsAlive) return;

        float finalDuration = GetFinalDuration(a);
        // float powerMult = GetPowerMultiplier(a); // Aktifkan jika Buff_Inst punya properti EffectMultiplier

        Buff_Inst inst = new Buff_Inst(BuffID, finalDuration, Interval)
        {
            Type = BuffType,
            Source = a.Owner,
            Owner = target
            // EffectMultiplier = powerMult
        };

        if (Configs != null)
        {
            foreach (var e in Configs)
            {
                e?.Bind(inst);
            }
        }

        target.HandleBuff(inst, Stacks);
    }

    private void RemoveFromSelf(Ability a)
    {
        if (a?.Owner == null || string.IsNullOrEmpty(BuffID)) return;
        a.Owner.Buff.Remove(BuffID);
    }
}
