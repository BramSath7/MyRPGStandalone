using UnityEngine;

[System.Serializable]
public class LockBuff : EffectConfig {
    [Header("Identitas & Data Buff")]
    public string BuffID;
    public BuffType BuffType = BuffType.BoostStat;
    public int Stacks = 1;
    public float Duration = 3f;
    public float Interval = 0f; // Wajib ada untuk DoT / HoT
    public float Value = 0f;

    [Header("Detail Khusus Tipe Buff")]
    [Tooltip("Isi nama stat jika BuffType == BoostStat (misal: Attack, DEF, Speed, Str)")]
    public string TargetStatKey = "Attack";
    [Tooltip("Pilih jenis CC jika BuffType == Control")]
    public ControllState ControlFlag = ControllState.Immobilized;

    [Header("Scaling")]
    public bool ScaleDurationWithCharge = false;
    public float ChargeDurationBonus = 1f;
    public bool ScaleValueWithStat = false;
    public string ScaleStatName = "Attack";
    public float StatMultiplier = 0f;

    [Header("Targeting (Pakai AimType & Select Existing)")]
    public AimType TargetAim = AimType.Self;
    public SelectType SelectType = SelectType.Player;
    public SelectGroup SelectGroup = SelectGroup.Self;
    public float AreaRadius = 3f;

    [Header("Stance / Lifecycle")]
    [Tooltip("Jika true, buff pada Self otomatis dihapus saat phase berakhir (misal Parry Stance di OnActive)")]
    public bool RemoveWhenPhaseEnds = false;

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex) {
        if (ability == null) return;

        switch (setupPhase) {
            case ActionPhase.OnChannel:
                ability.OnBeginCast += (a) => Execute(a, setupIndex);
                if (RemoveWhenPhaseEnds) {
                    ability.OnRelease += (a) => RemoveFromSelf(a);
                    ability.OnCancel += (a) => RemoveFromSelf(a);
                }
                break;

            case ActionPhase.OnRelease:
                ability.OnRelease += (a) => Execute(a, setupIndex);
                break;

            case ActionPhase.OnActive:
                ability.OnActiveStart += (a) => Execute(a, setupIndex);
                if (RemoveWhenPhaseEnds) {
                    ability.OnActiveEnd += (a) => RemoveFromSelf(a);
                    ability.OnCancel += (a) => RemoveFromSelf(a);
                }
                break;

            case ActionPhase.OnActiveInterval:
                ability.OnActiveInterval += (a) => Execute(a, setupIndex);
                break;

            case ActionPhase.OnCombo:
                ability.Combo.OnChanged += (_) => Execute(ability, setupIndex);
                break;

            case ActionPhase.OnMeleeHit:
            case ActionPhase.OnProjHit:
            case ActionPhase.OnAreaHit:
                void onHit(Context_Damage ctx) {
                    if (ctx == null || ctx.Attacker != ability.Owner || ctx.Source != ability.Data.ID) return;
                    if (ability.Combo != null && ability.Combo.Current != setupIndex) return;

                    if (TargetAim == AimType.Self)
                        Execute(ability, setupIndex);
                    else if (ctx.Target is Object_Character targetChar && !targetChar.IsDead && targetChar.Runtime != null)
                        ApplyToUnit(targetChar.Runtime, ability, GetFinalDuration(ability), GetFinalValue(ability));
                };
                S_Helper_Calc.OnHit += onHit;
                ability.OnDetach += (_) => S_Helper_Calc.OnHit -= onHit;
                break;

            case ActionPhase.OnKill:
                void onKill(Context_Damage ctx) {
                    if (ctx != null && ctx.Attacker == ability.Owner && ctx.Source == ability.Data.ID)
                        Execute(ability, setupIndex);
                };
                S_Helper_Calc.OnKill += onKill;
                ability.OnDetach += (_) => S_Helper_Calc.OnKill -= onKill;
                break;
        }
    }

    private float GetFinalDuration(Ability a) {
        float finalDuration = Duration;
        if (ScaleDurationWithCharge && a.Channel != null)
            finalDuration += a.Channel.CurrentLevel * ChargeDurationBonus;
        return finalDuration;
    }

    private float GetFinalValue(Ability a) {
        float finalValue = Value;
        if (ScaleValueWithStat && !string.IsNullOrEmpty(ScaleStatName)) {
            float statVal = a.Owner.Stats.Get(ScaleStatName)?.Value ?? 0f;
            finalValue += statVal * StatMultiplier;
        }
        return finalValue;
    }

    private void Execute(Ability a, int setupIndex) {
        if (a == null || a.Owner == null || !a.Owner.IsAlive) return;
        if (a.Combo != null && a.Combo.Current != setupIndex) return;

        float finalDuration = GetFinalDuration(a);
        float finalValue = GetFinalValue(a);

        switch (TargetAim) {
            case AimType.Self:
                ApplyToUnit(a.Owner, a, finalDuration, finalValue);
                break;

            case AimType.Locktarget:
                ITargetable locked = a.Aim?.GetLockedTarget();
                if (locked is Object_Character targetChar && !targetChar.IsDead && targetChar.Runtime != null) {
                    ApplyToUnit(targetChar.Runtime, a, finalDuration, finalValue);
                }
                break;

            case AimType.Ground:
            case AimType.Directional:
                if (a.Owner.LoadedUnit == null) return;
                Vector2 fallback = a.Owner.LoadedUnit.rb.position;
                Vector2 center = (TargetAim == AimType.Ground && a.Aim != null) ? a.Aim.GetTargetPos(fallback) : fallback;

                float rSqr = AreaRadius * AreaRadius;
                foreach (var candidate in a.Owner.GetDamageableTargets(SelectType, SelectGroup)) {
                    if (candidate is Object_Character unitObj && !unitObj.IsDead && unitObj.Runtime != null) {
                        if ((center - unitObj.rb.position).sqrMagnitude <= rSqr)
                            ApplyToUnit(unitObj.Runtime, a, finalDuration, finalValue);
                    }
                }
                break;
        }
    }

    private void ApplyToUnit(Unit target, Ability a, float dur, float val) {
        if (target == null || !target.IsAlive) return;

        Buff_Inst inst = new Buff_Inst(BuffID, dur, Interval) {
            Type = BuffType,
            Source = a.Owner,
            Owner = target,
            BaseValue = val
        };
        // Teruskan TargetStatKey & ControlFlag dari Inspector ke handler
        BindBuffTypeBehavior(inst, TargetStatKey, ControlFlag);
        target.HandleBuff(inst, Stacks);
    }

    private void BindBuffTypeBehavior(Buff_Inst inst, string targetStatKey, ControllState ccFlag) {
        switch (inst.Type) {
            case BuffType.BoostStat:
                if (string.IsNullOrEmpty(targetStatKey)) break;
                inst.OnAdd += (b) => b.Owner.Stats.AddMod(targetStatKey, new PointModifier(b.ID, b.Value));
                inst.OnRefresh += (b) => {
                    b.Owner.Stats.RemoveMod(targetStatKey, b.ID);
                    b.Owner.Stats.AddMod(targetStatKey, new PointModifier(b.ID, b.Value));
                };
                inst.OnRemove += (b) => b.Owner.Stats.RemoveMod(targetStatKey, b.ID);
                break;

            case BuffType.Shield:
                inst.OnAdd += (b) => {
                    if (!b.Owner.Stats.Has("Shield")) b.Owner.Stats.Add<GamePoint>("Shield");
                    b.Owner.Stats.Get<GamePoint>("Shield")?.ModifyCurrent(b.Value);
                };
                inst.OnRefresh += (b) => b.Owner.Stats.Get<GamePoint>("Shield")?.ModifyCurrent(b.BaseValue);
                break;

            case BuffType.Block:
                inst.OnAdd += (b) => {
                    if (!b.Owner.Stats.Has("Block")) b.Owner.Stats.Add<GamePoint>("Block");
                    b.Owner.Stats.Get<GamePoint>("Block")?.ModifyCurrent(b.Stack.Current);
                };
                inst.OnRefresh += (b) => b.Owner.Stats.Get<GamePoint>("Block")?.ModifyCurrent(1);
                inst.OnRemove += (b) => {
                    var block = b.Owner.Stats.Get<GamePoint>("Block");
                    if (block != null && block.Current > 0) block.ModifyCurrent(-block.Current);
                };
                break;

            case BuffType.Invulnerable:
                inst.OnAdd += (b) => b.Owner.Stats.Add<GameStat>("Invulnerablility");
                inst.OnRemove += (b) => b.Owner.Stats.Remove("Invulnerablility");
                break;

            case BuffType.DoT:
                inst.OnTrigger += (b) => {
                    if (b.Source == null || b.Owner?.LoadedUnit == null || b.Owner.LoadedUnit.IsDead) return;
                    b.Source.CalcDmg(new Context_Damage {
                        Attacker = b.Source,
                        Target = b.Owner.LoadedUnit,
                        ActionType = ActionType.Additional,
                        HitForm = HitForm.None,
                        DamageType = DamageType.DoT,
                        Element = b.Source.Element,
                        Source = b.ID,
                        BaseDamage = b.Value,
                        Additional = true
                    });
                };
                break;

            case BuffType.HoT:
                inst.OnTrigger += (b) => {
                    if (b.Owner != null && b.Owner.IsAlive)
                        b.Owner.Stats.Get<GamePoint>("Health")?.Regen(b.Value);
                };
                break;

            case BuffType.Control:
                inst.OnAdd += (b) => b.Owner.Status.AddCC(ccFlag);
                inst.OnRemove += (b) => b.Owner.Status.RemoveCC(ccFlag);
                break;
        }
    }
    private void RemoveFromSelf(Ability a) {
        if (a?.Owner == null || string.IsNullOrEmpty(BuffID)) return;
        a.Owner.Buff.Remove(BuffID);
    }
}