using System;
using UnityEngine;

[Serializable]
public class ResourceGain : EffectConfig {
    [Header("Target Resource (GamePoint pada Owner.Stats)")]
    public string TargetPointKey = "Stamina"; // Stamina | Mana | Health | Shield
    public ResourceGainMode Mode = ResourceGainMode.Flat;
    public float Amount = 10f;

    [Header("Scaling (Khusus Mode == StatScaling)")]
    public string ScaleStatKey = "Int";

    [Header("Pengaman")]
    [Tooltip("Jika true pada OnMeleeHit/OnAreaHit, 1 ayunan serangan hanya memulihkan 1x meski mengenai banyak musuh")]
    public bool OncePerCast = false;

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex) {
        if (ability == null) return;

        bool triggeredThisCast = false;
        ability.OnRelease += (_) => triggeredThisCast = false;

        // 1. Jika dipasang pada phase OnHit (OnMeleeHit / OnProjHit / OnAreaHit)
        if (setupPhase == ActionPhase.OnMeleeHit || setupPhase == ActionPhase.OnProjHit || setupPhase == ActionPhase.OnAreaHit) {
            Action<Context_Damage> onHit = (ctx) => {
                if (ctx == null || ctx.Attacker != ability.Owner || ctx.Source != ability.Data.ID) return;
                if (ability.Combo != null && ability.Combo.Current != setupIndex) return;

                if (setupPhase == ActionPhase.OnMeleeHit && ctx.HitForm != HitForm.Melee) return;
                if (setupPhase == ActionPhase.OnProjHit && ctx.HitForm != HitForm.Projectile) return;
                if (setupPhase == ActionPhase.OnAreaHit && ctx.HitForm != HitForm.Area) return;

                if (OncePerCast && triggeredThisCast) return;
                triggeredThisCast = true;

                GrantResource(ability.Owner, ctx.FinalDmg);
            };

            S_Helper_Events.OnHit += onHit;
            ability.OnDetach += (_) => S_Helper_Events.OnHit -= onHit;
            return;
        }

        // 2. Jika dipasang pada phase OnKill
        if (setupPhase == ActionPhase.OnKill) {
            Action<Context_Damage> onKill = (ctx) => {
                if (ctx == null || ctx.Attacker != ability.Owner || ctx.Source != ability.Data.ID) return;
                if (ability.Combo != null && ability.Combo.Current != setupIndex) return;

                GrantResource(ability.Owner, ctx.FinalDmg);
            };

            S_Helper_Events.OnKill += onKill;
            ability.OnDetach += (_) => S_Helper_Events.OnKill -= onKill;
            return;
        }

        // 3. Phase standar (OnRelease, OnActive, OnActiveInterval, OnCombo, dll)
        ability.BindPhase(setupPhase, (ab) => {
            if (ab.Combo != null && ab.Combo.Current != setupIndex) return;
            GrantResource(ab.Owner, 0f);
        }, true);
    }

    private void GrantResource(Unit owner, float damageDealt){
        if (owner == null || !owner.IsAlive || string.IsNullOrEmpty(TargetPointKey)) return;
        if (TargetPointKey == "Shield" && !owner.Stats.Has("Shield")) {
            owner.Stats.RegisterPoint("Shield", 9999f, false);
        }
        var point = owner.Stats.Get<GamePoint>(TargetPointKey);
        if (point == null) return;

        float gain = 0f;
        switch (Mode) {
            case ResourceGainMode.Flat:
                gain = Amount;
                break;

            case ResourceGainMode.MaxPercent:
                gain = point.CurrentTotal * Amount;
                break;

            case ResourceGainMode.StatScaling:
                float statVal = owner.Stats.GetValue(ScaleStatKey);
                gain = statVal * Amount;
                break;

            case ResourceGainMode.DamageDealtPercent:
                gain = Mathf.Max(0f, damageDealt) * Amount;
                break;
        }

        if (gain > 0f) { point.ModifyCurrent(gain); }
    }
}
//
[System.Serializable]
public class ResourceConfig : EffectConfig
{
    public string ResourceKey = "SwordIntent";
    public float MaxCapacity = 5f;
    public bool StartFull = false;
    public float RegenPerSecond = 0f; // > 0 jika otomatis terisi tiap detik (OnTick)

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex)
    {
        if (ability == null || string.IsNullOrEmpty(ResourceKey)) return;

        System.Action<float> tickHandler = null;

        ability.OnAttach += (ab) =>
        {
            var pt = ab.Owner?.Stats?.RegisterPoint(ResourceKey, MaxCapacity, StartFull);
            if (pt != null && RegenPerSecond != 0f)
            {
                tickHandler = (dt) => pt.ModifyCurrent(RegenPerSecond * dt);
                pt.OnTick += tickHandler;
            }
        };

        ability.OnDetach += (ab) =>
        {
            if (ab.Owner?.Stats == null) return;
            var pt = ab.Owner.Stats.Get<GamePoint>(ResourceKey);
            if (pt != null && tickHandler != null)
            {
                pt.OnTick -= tickHandler;
                tickHandler = null;
            }
            ab.Owner.Stats.UnregisterPoint(ResourceKey);
        };
    }
}
