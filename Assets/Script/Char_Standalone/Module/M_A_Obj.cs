using UnityEngine;

[System.Serializable]
public class ProjEffectConfig : EffectConfig {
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

    public override void BindEvents(Ability ability, ActionPhase phase, int comboIndex) {
        ability.OnAttach += (a) => ability.Objs.TryRegisterProj(ProjKey, ProjID, ProjInit, ProjLimit);
        if (phase == ActionPhase.OnRelease) {
            ability.OnRelease += SpawnProjectile;
        }
        else if (phase == ActionPhase.OnChannel) {
            ability.Charge.OnChargingUpdate += () => SpawnProjectile(ability);
        }
    }
    
    private void SpawnProjectile(Ability ability) {
        var proj = ability.Objs.SpawnProj(ProjKey, ability.Owner.CurrentPos, Quaternion.identity);
        if (proj == null) return;

        proj.MaxRadius = RadiusByOwnerSpeed ? (ability.Owner.Stats.Get("MovSpeed")?.Value * 1.5f) ?? MaxRadius : MaxRadius;
        System.Action<Collider2D> onHitHandler = null;
        onHitHandler = (col) => {
            if (col.TryGetEnemy(ability.Owner, out var target))
            {
                var atk = ability.Owner.Stats.Get("Attack")?.Value ?? 10f;
                target.HandleDamage(new Context_Damage
                {
                    Attacker = ability.Owner,
                    Target = target,
                    BaseDamage = atk * DamageMultiplier
                });

                proj.OnHit -= onHitHandler;
                ability.Objs.ReleaseProj(proj);
            }
        };

        proj.OnHit += onHitHandler;
        proj.Init(ability.Aim.Handle.LockedPos, ability.Aim.Handle.LockedDir, Speed, ability.Aim.Handle.LockedTarget);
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
                ExecuteMeele(a);
            };
        }
    }
    private void ExecuteMeele(Ability a) {
        a.Owner.LoadedUnit.AnimBody(a.AIMDir, AnimTrigger, a.Combo.Current);
    }
}
[System.Serializable]
public class HitboxMeele: EffectConfig {
    public override void BindEvents(Ability ability, ActionPhase phase, int comboIndex) {
        
    }
}
