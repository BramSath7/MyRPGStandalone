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
        else if (phase == ActionPhase.OnChannel)
        {
            ability.Charge.OnChargingUpdate += () => {
                if (ability.Combo.Current != comboIndex) return;
                SpawnProjectile(ability);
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
        Action<Collider2D> onHitHandler = null;
        Action<Ability_Proj> prevOnRelease = proj.OnRelease;

        onHitHandler = (col) => {
            if (!col.TryGetEnemy(ability.Owner, out var target)) return;

            target.HandleDamage(new Context_Damage
            {
                Attacker = ability.Owner,
                Target = target,
                BaseDamage = atk * DamageMultiplier
            });

            proj.OnHit -= onHitHandler;
            ability.Objs.Release(proj);
        };

        proj.OnRelease = (p) => {
            p.OnHit -= onHitHandler;
            prevOnRelease?.Invoke(p);
        };

        proj.OnHit += onHitHandler;
        proj.Init(
            ability.Aim.Handle.LockedPos,
            ability.Aim.Handle.LockedDir,
            Speed,
            ability.Aim.Handle.LockedTarget
        );
    }
}

[System.Serializable]
public class ArmamentEffectConfig : EffectConfig
{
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

    private readonly Dictionary<Ability, List<(S_Obj_Armanent arm, Action<S_Obj_Armanent> handler)>> _activeMap = new();

    public override void BindEvents(Ability ability, ActionPhase phase, int comboIndex)
    {
        ability.OnAttach += (a) => {
            a.Objs.TryRegisterArmament(ArmamentKey, ArmamentPrefab, Init, Limit);
            _activeMap[a] = new List<(S_Obj_Armanent, Action<S_Obj_Armanent>)>();
        };

        ability.OnDetach += (a) => {
            if (_activeMap.TryGetValue(a, out var activeList))
            {
                for (int i = activeList.Count - 1; i >= 0; i--)
                {
                    var entry = activeList[i];
                    if (entry.arm != null)
                    {
                        entry.arm.OnDestroyed -= entry.handler;
                    }
                }
                activeList.Clear();
                _activeMap.Remove(a);
            }
        };

        if (phase == ActionPhase.OnRelease)
        {
            ability.OnRelease += (a) => {
                if (a.Combo.Current != comboIndex) return;
                SpawnArmament(a);
            };
        }
    }

    private void SpawnArmament(Ability ability)
    {
        if (ability.Owner == null) return;
        if (!_activeMap.TryGetValue(ability, out var activeList)) return;

        for (int i = activeList.Count - 1; i >= 0; i--)
        {
            var entry = activeList[i];
            if (entry.arm == null || entry.arm.IsDead)
            {
                if (entry.arm != null) entry.arm.OnDestroyed -= entry.handler;
                activeList.RemoveAt(i);
            }
        }

        if (MaxActive > 0 && activeList.Count >= MaxActive)
        {
            if (!ReplaceOldest) return;
            var oldest = activeList[0];
            activeList.RemoveAt(0);
            oldest.arm.OnDestroyed -= oldest.handler;
            ability.Objs.Release(oldest.arm);
        }

        Vector3 spawnPos = SpawnAtOwner
            ? (Vector3)ability.Owner.CurrentPos
            : (Vector3)ability.Aim.Handle.LockedPos;

        var armament = ability.Objs.SpawnArmament(ArmamentKey, spawnPos, Quaternion.identity);
        if (armament == null) return;

        float ownerMaxHP = ability.Owner.Stats.Get("MaxHP")?.Value ?? 100f;
        float totalHP = BaseHP + (ownerMaxHP * HPRatioFromOwner);
        armament.Init(ability.Owner, totalHP);

        Action<S_Obj_Armanent> onDestroyedHandler = null;
        onDestroyedHandler = (arm) => {
            arm.OnDestroyed -= onDestroyedHandler;
            activeList.RemoveAll(x => ReferenceEquals(x.arm, arm));
            ability.Objs.Release(arm);
        };

        armament.OnDestroyed += onDestroyedHandler;
        activeList.Add((armament, onDestroyedHandler));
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