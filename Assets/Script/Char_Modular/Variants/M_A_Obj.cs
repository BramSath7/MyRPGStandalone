using System;
using System.Collections.Generic;
using UnityEngine;
[System.Serializable]
public class ProjEffectConfig : EffectConfig
{
    [Header("Pool Setup")]
    public string ProjKey = "mainProj";
    public string ProjID;
    public int ProjInit = 3;
    public int ProjLimit = 10;

    [Header("Behavior")]
    public float Speed = 10f;
    public bool RadiusByOwnerSpeed;
    public float MaxRadius = 15f;
    public float DamageMultiplier = 1f;

    public override void BindEvents(Ability ability, ActionPhase phase, int comboIndex)
    {
        ability.OnAttach += (a) => a.Objs.TryRegisterProj(ProjKey, ProjID, ProjInit, ProjLimit);

        if (phase == ActionPhase.OnRelease)
        {
            ability.OnRelease += (a) => {
                if (a.Combo.Current != comboIndex) return;
                SpawnProjectile(a);
            };
        }
        else if (phase == ActionPhase.OnActiveInterval)
        { // Lebih aman daripada OnChargingUpdate per-frame
            ability.OnActiveInterval += (a) => {
                if (a.Combo.Current != comboIndex) return;
                SpawnProjectile(a);
            };
        }
    }

    private void SpawnProjectile(Ability ability)
    {
        if (ability.Owner == null) return;

        var proj = ability.Objs.SpawnProj(ProjKey, ability.Owner.CurrentPos, Quaternion.identity);
        if (proj == null) return;

        proj.MaxRadius = RadiusByOwnerSpeed
            ? (ability.Owner.Stats.Get("MovSpeed")?.Value * 1.5f) ?? MaxRadius
            : MaxRadius;

        float atk = ability.Owner.Stats.Get("Attack")?.Value ?? 10f;

        // Simpan reference prevOnRelease agar bisa dikembalikan seperti semula saat dilepas
        Action<Ability_Proj> prevOnRelease = proj.OnRelease;

        void OnHitHandler(Collider2D col)  {
            if (!col.TryGetEnemy(ability.Owner, out var target)) return;

            target.HandleDamage(new Context_Damage {
                Attacker = ability.Owner,
                Target = target,
                BaseDamage = atk * DamageMultiplier
            });

            // Bersihkan dan kembalikan ke pool
            ability.Objs.Release(proj);
        }

        void OnReleaseWrapper(Ability_Proj p)
        {
            p.OnHit -= OnHitHandler;
            p.OnRelease = prevOnRelease; // Kembalikan ke state asli agar tidak menumpuk wrapper!
            prevOnRelease?.Invoke(p);
        }

        proj.OnRelease = OnReleaseWrapper;
        proj.OnHit += OnHitHandler;

        proj.Init(
            ability.Aim.Handle.LockedPos,
            ability.Aim.Handle.LockedDir,
            Speed,
            ability.Aim.Handle.LockedTarget
        );
    }
}


[System.Serializable]
public class CharPlay : EffectConfig {
    public string AnimTrigger = "Basic";
    public override void BindEvents(Ability ability, ActionPhase phase, int comboIndex) {
        ability.OnAttach += (a) => { };
        if (phase == ActionPhase.OnChannel) {

        }
        if (phase == ActionPhase.OnRelease) {
            ability.OnRelease += (a) => {
                if (ability.Combo.Current != comboIndex) return;
                ExecuteAnim(a);
            };
        }
    }
    private void ExecuteAnim(Ability a) {
        a.Owner.LoadedUnit.AnimBody(a.AIMDir, AnimTrigger, a.Combo.Current);
    }
}

[System.Serializable]
public class HitboxMeele: EffectConfig {
    public override void BindEvents(Ability ability, ActionPhase phase, int comboIndex) {
        ability.OnAttach += (a) => {

        };
        ability.OnCombatStart += (a) => {
            foreach (var combo in a.BindObj.Combo) {
                BindCombo(combo,ability);
            }
        };
    }
    private void BindCombo(Obj_Hitboxes combo, Ability ability) {
        foreach (var hb in combo.Hitboxes) {
            hb.OnHit += (col) => {
                if (col.TryGetEnemy(ability.Owner, out var enemy)) {
                    var ctx = new Context_Damage {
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