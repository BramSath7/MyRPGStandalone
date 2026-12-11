using System.Collections.Generic;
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
        ability.OnAttach += (a) => a.Objs.TryRegisterProj(ProjKey, ProjID, ProjInit, ProjLimit);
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
            if (col.TryGetEnemy(ability.Owner, out var target)) {
                var atk = ability.Owner.Stats.Get("Attack")?.Value ?? 10f;
                target.HandleDamage(new Context_Damage {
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
public class ArmamentEffectConfig : EffectConfig {
    [Header("Pool Setup")]
    public string ArmamentKey = "mainArmament";
    public string ArmamentPrefab;
    public int Init = 2;
    public int Limit = 5;

    [Header("Spawn Rules")]
    public int MaxActive = 2;
    public bool ReplaceOldest = true;
    public bool SpawnAtOwner = false;

    [Header("Stats")]
    public float BaseHP = 50f;
    public float HPRatioFromOwner = 0.2f;

    // Melacak instance aktif per Ability agar tidak bentrok antar karakter
    private readonly Dictionary<Ability, List<S_Obj_Armanent>> _activeMap = new();

    public override void BindEvents(Ability ability, ActionPhase phase, int comboIndex) {
        ability.OnAttach += (a) => {
            a.Objs.TryRegisterArmament(ArmamentKey, ArmamentPrefab, Init, Limit);
            _activeMap[a] = new List<S_Obj_Armanent>();
        };

        ability.OnDetach += (a) => _activeMap.Remove(a);

        if (phase == ActionPhase.OnRelease) {
            ability.OnRelease += (a) => {
                if (a.Combo.Current != comboIndex) return;
                SpawnArmament(a);
            };
        }
    }

    private void SpawnArmament(Ability ability) {
        if (!_activeMap.TryGetValue(ability, out var activeList)) return;
        activeList.RemoveAll(item => item == null || item.IsDead);
        if (activeList.Count >= MaxActive) {
            if (!ReplaceOldest) return;
            var oldest = activeList[0];
            activeList.RemoveAt(0);
            ability.Objs.ReleaseArmament(oldest);
        }

        Vector3 spawnPos = SpawnAtOwner ? ability.Owner.CurrentPos : (Vector3)ability.Aim.Handle.LockedPos;
        var armament = ability.Objs.SpawnArmament(ArmamentKey, spawnPos, Quaternion.identity);
        if (armament == null) return;
        float ownerMaxHP = ability.Owner.Stats.Get("MaxHP")?.Value ?? 100f;
        float totalHP = BaseHP + (ownerMaxHP * HPRatioFromOwner);
        armament.Init(ability.Owner, totalHP);
        activeList.Add(armament);
        System.Action<S_Obj_Armanent> onDestroyedHandler = null;
        onDestroyedHandler = (arm) => {
            arm.OnDestroyed -= onDestroyedHandler;
            activeList.Remove(arm);
            ability.Objs.ReleaseArmament(arm);
        };
        armament.OnDestroyed += onDestroyedHandler;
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