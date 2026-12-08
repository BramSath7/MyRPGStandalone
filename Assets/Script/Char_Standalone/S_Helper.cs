using System;
using System.Collections.Generic;
using UnityEngine;

public static class S_Helper {
    public static event System.Action<Context_Damage> OnHit;
    public static void ApplyOnHit(this Context_Damage ctx) {
        if (ctx == null || ctx.Additional) return;
        OnHit?.Invoke(ctx);
    }
    // ShieldCalc
    // 
    public static event System.Action<Context_Damage> OnBlocked;
    public static void ApplyBlocked(this Unit broadcaster, Context_Damage blocked) 
        => OnBlocked?.Invoke(blocked);
    //
    public static Ability CreateAbility(this Unit unit, string id, string name, float cooldown = 0f) {
        return new Ability {
            Data = new Ability_Data {
                ID = id,
                Name = name,
                Cooldown = cooldown,
            }
        }; 
    }
    public static void SetupPhase(this Ability ability, List<Ability_Phase> phases, System.Action<Collider2D> onhitcallback = null) {
        ability.Data.Phases = phases;
        if (onhitcallback != null) {
            ability.BindHitboxes(onhitcallback, true);
        }
    }
    public static void BindHitboxes(this Ability ability, System.Action<Collider2D> callback, bool bind) {
        if (ability?.Data?.Phases == null) return;
        foreach (var phase in ability.Data.Phases) {
            if (phase.Hitboxes == null) continue;
            foreach (var hb in phase.Hitboxes) {
                if (bind) hb.OnHit += callback;
                else hb.OnHit -= callback;
            }
        }
    }
    //
    public static bool TryGetEnemy(this Collider2D col, Unit attacker, out IDamageable target) {
        if (col.TryGetComponent(out target) && target.IsPlayer != attacker.IsPlayer) {
            return true;
        }
        target = null;
        return false;
    }
    public static bool TryGetBuffableEnemy(this Collider2D col, Unit attacker, out IBuffable target){
        if (col.TryGetComponent(out target) && target.IsPlayer != attacker.IsPlayer){
            return true;
        }
        target = null;
        return false;
    }
    //
    public static void SetPointModifier(this GamePoint stat, string sourceId, float value, bool percent = false) {
        stat.RemoveModifier(sourceId);
        if (percent) {
            stat.AddModifier(new PointModifier {
                SourceID = sourceId,
                Percent = value
            });
        }
        else {
            stat.AddModifier(new PointModifier {
                SourceID = sourceId,
                Flat = value
            });
        }
    }
    public static void SetStatModifier(this GameStat stat, string sourceId, float value, bool percent = false) {
        stat.RemoveModifier(sourceId);
        if (percent) {
            stat.AddModifier(new PointModifier {
                SourceID = sourceId,
                Percent = value
            });
        }
        else {
            stat.AddModifier(new PointModifier {
                SourceID = sourceId,
                Flat = value
            });
        }
    }
    //
    public static bool Toggle(this Buff_Inst buff) {
        bool nextState = !buff.IsActive;
        buff.SetActive(nextState);
        return nextState;
    }
    //
    public static Ability_Proj SpawnProj(this Object_Pool<Ability_Proj> pool, Vector3 pos, Quaternion rot, Vector3 targetPos, Vector3 dir, float speed, System.Action<Collider2D> onHit = null) {
        if (pool == null) return null;
        var proj = pool.Get(pos, rot);
        if (onHit != null) { proj.OnHit += onHit; }
        proj.OnRelease = (p) => {
            if (onHit != null) { p.OnHit -= onHit; }
            pool.Release(p);
        };
        proj.Init(targetPos, dir, speed);
        return proj;
    }
    public static Ability_Proj SpawnFromAIM(this Object_Pool<Ability_Proj> pool, Vector3 spawnPos, Obj_Aim aim, float speed, Action<Collider2D> onHit = null) {
        return pool.SpawnProj(spawnPos, Quaternion.identity, aim.LockedPos, aim.LockedDir, speed, onHit);
    }
    //
    public static bool IsAlive(this S_Obj_Armanent turret)
        => turret != null && !turret.IsDead;
    public static S_Obj_Armanent SummonTurret(this GameObject prefab, Unit owner, Vector3 pos, float durationOrHp, Action<S_Obj_Armanent> onCleared = null, Action onAttackHit = null) {
        if (prefab == null) return null;
        GameObject obj = UnityEngine.Object.Instantiate(prefab, pos, Quaternion.identity);
        if (obj.TryGetComponent<S_Obj_Armanent>(out var turret)) {
            turret.Init(owner, durationOrHp);
            turret.OnAttackHit = onAttackHit;
            turret.OnDestroyed = (destroyedTurret) => {
                onCleared?.Invoke(destroyedTurret);
            };
            return turret;
        }
        return null;
    }
    public static void FireFromAIM(this S_Obj_Armanent turret, Obj_Aim aim, float damage) {
        if (!turret.IsAlive() || aim == null) return;
        turret.Fire(aim.LockedTarget, aim.LockedPos, aim.LockedDir, damage);
    }
    public static void Despawn(this S_Obj_Armanent turret){
        if (turret != null) {
            UnityEngine.Object.Destroy(turret.gameObject);
        }
    }
}
