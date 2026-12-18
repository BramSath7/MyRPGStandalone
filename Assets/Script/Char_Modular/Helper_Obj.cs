using System;
using System.Collections.Generic;
using UnityEngine;

public static class S_Helper_Obj {
    public static void PrepareMeele(this Ability source, string hitboxId, float dmgMulti) {
        var hitboxes = source?.Owner?.LoadedUnit?.GetHitboxes(hitboxId);
        if (hitboxes == null) return;
        foreach (var hb in hitboxes) {
            hb.BindNextSwing((other) => {
                if (other.TryGetEnemy(source.Owner, out var enemy)) {
                }
            });
        }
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
    public static List<ITargetable> GetTargets(this Unit owner, SelectType type, SelectGroup group) {
        var result = new List<ITargetable>();
        if (owner == null || S_Combat.instance == null) return result;

        // Asumsi: owner berada di list Player (jika mob juga bisa pakai skill ini, sesuaikan pengecekannya)
        bool ownerIsPlayer = S_Combat.instance.Player.Contains(owner);
        bool targetPlayerSide = (type == SelectType.Player && ownerIsPlayer) ||
                                (type == SelectType.Enemy && !ownerIsPlayer);

        if (targetPlayerSide) {
            foreach (var p in S_Combat.instance.Player) {
                if (p?.LoadedUnit is ITargetable target && target.IsValid && MatchUnitGroup(p, owner, group))          {
                    result.Add(target);
                }
            }
        }
        else {
            foreach (var m in S_Combat.instance.Mobs) {
                if (m?.LoadedMob is ITargetable target && target.IsValid && MatchMobGroup(m, owner, group))      {
                    result.Add(target);
                }
            }
        }

        return result;
    }
    public static List<IDamageable> GetDamageableTargets(this Unit owner, SelectType type, SelectGroup group) {
        var result = new List<IDamageable>();
        if (owner == null || S_Combat.instance == null) return result;

        bool targetPlayerSide = (type == SelectType.Player && owner.IsPlayer) ||
                                (type == SelectType.Enemy && !owner.IsPlayer);

        if (targetPlayerSide) {
            foreach (var p in S_Combat.instance.Player) {
                if (p?.LoadedUnit is IDamageable dmg && !dmg.IsDead && MatchUnitGroup(p, owner, group)) {
                    result.Add(dmg);
                }
            }
        }
        else {
            foreach (var m in S_Combat.instance.Mobs) {
                if (m?.LoadedMob is IDamageable dmg && !dmg.IsDead && MatchMobGroup(m, owner, group)) {
                    result.Add(dmg);
                }
            }
        }

        return result;
    }
    private static bool MatchUnitGroup(Unit candidate, Unit owner, SelectGroup group) {
        return group switch {
            SelectGroup.Self => candidate == owner,
            SelectGroup.Other => candidate != owner,
            SelectGroup.All => true,
            _ => false
        };
    }
    private static bool MatchMobGroup(MobRuntime candidate, Unit owner, SelectGroup group) {
        bool isSelf = owner.LoadedUnit != null && ReferenceEquals(candidate.LoadedMob, owner.LoadedUnit);
        return group switch {
            SelectGroup.Self => isSelf,
            SelectGroup.Other => !isSelf,
            SelectGroup.All => true,
            _ => false
        };
    }
    //
    public static bool TryGetEnemy(this Collider2D col, Unit attacker, out IDamageable target) {
        if (col.TryGetComponent(out target) && target.IsPlayer != attacker.IsPlayer) {
            return true;
        }
        target = null;
        return false;
    }
    public static bool TryGetBuffable(this Collider2D col, Unit attacker, bool ally, out IBuffable target, bool includeSelf = true) {
        target = null;
        if (col == null || attacker == null) return false;

        if (col.TryGetComponent(out target)) {
            // 1. Cek jika target adalah diri sendiri
            if (!includeSelf && ReferenceEquals(target, attacker)) {
                target = null;
                return false;
            }
            // 2. Cek kecocokan tim (Ally = tim sama, Enemy = tim berbeda)
            bool isSameTeam = (target.IsPlayer == attacker.IsPlayer);
            if (ally == isSameTeam) {
                return true;
            }
        }

        target = null;
        return false;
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
    public static bool IsAlive(this S_Obj_Armanent turret) => turret != null && !turret.IsDead;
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
    //
    public static Component GetClosestOpponent(this List<Component> opponents, Vector2 origin)
    {
        Component closest = null;
        float bestSqr = float.MaxValue;

        for (int i = opponents.Count - 1; i >= 0; i--)
        {
            var comp = opponents[i];
            if (comp == null || !comp.gameObject.activeInHierarchy || comp is not IDamageable dmg || dmg.IsDead)
            {
                opponents.RemoveAt(i);
                continue;
            }

            float sqr = ((Vector2)comp.transform.position - origin).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                closest = comp;
            }
        }
        return closest;
    }

    // 2. Menembakkan proyektil dari pool milik Armament & menghubungkan Context_Damage
    public static void FireProjectile(this S_Obj_Armanent arm, ITargetable lockedTarget, Vector2 fallbackPos, Vector2 fallbackDir, float damage, float speed = 5f)
    {
        if (arm == null || arm.ProjPool == null || arm.Owner == null) return;

        Vector2 origin = arm.transform.position;
        Vector2 targetPos;
        Vector2 fireDir;

        if (lockedTarget != null && lockedTarget.IsValid)
        {
            targetPos = lockedTarget.Position;
            fireDir = (targetPos - origin).normalized;
        }
        else
        {
            targetPos = fallbackPos;
            fireDir = fallbackDir.sqrMagnitude > 0.01f
                ? fallbackDir.normalized
                : (targetPos - origin).normalized;
        }

        var proj = arm.ProjPool.Get(origin, Quaternion.identity);
        if (proj == null) return;

        void OnHitHandler(Collider2D other)
        {
            var damageable = other.GetComponentInParent<IDamageable>();
            if (damageable != null && !damageable.IsDead && damageable.IsPlayer != arm.IsPlayer)
            {
                // Gunakan Context_Damage agar terhubung ke S_Helper_Calc.OnHit & OnKill!
                var ctx = new Context_Damage
                {
                    Attacker = arm.Owner,
                    Target = damageable,
                    ActionType = ActionType.Skill,
                    HitForm = HitForm.Projectile,
                    DamageType = DamageType.Direct,
                    Element = arm.Owner.Element,
                    BaseDamage = damage
                };
                arm.Owner.CalcDmg(ctx);
                arm.OnAttackHit?.Invoke();
            }
        }

        proj.OnHit += OnHitHandler;
        proj.OnRelease = (p) => {
            p.OnHit -= OnHitHandler;
            p.OnRelease = null;
            arm.ProjPool.Release(p);
        };

        proj.Init(targetPos, fireDir, speed, lockedTarget);
    }
    public static void Detonate(this S_Obj_Armanent arm, Ability sourceAbility, float radius, float dmgMultiplier) {
        if (arm == null || arm.IsDead || arm.Owner == null) return;

        float atk = arm.Owner.Stats.Get("Attack")?.Value ?? 10f;
        Vector2 pos = arm.transform.position;

        foreach (var enemy in arm.Owner.GetDamageableTargets(SelectType.Enemy, SelectGroup.All)) {
            // Manfaatkan ITargetable.Position & IsValid yang sudah kamu buat!
            if (enemy is ITargetable targetable && targetable.IsValid && Vector2.Distance(pos, targetable.Position) <= radius)         {
                arm.Owner.CalcDmg(new Context_Damage {
                    Attacker = arm.Owner,
                    Target = enemy,
                    ActionType = ActionType.Skill,
                    HitForm = HitForm.Area,
                    DamageType = DamageType.Direct,
                    Element = sourceAbility != null ? sourceAbility.Data.Element : arm.Owner.Element,
                    Source = sourceAbility?.Data.ID,
                    BaseDamage = atk * dmgMultiplier
                });
            }
        }

        arm.ForceDestroy();
    }

}
