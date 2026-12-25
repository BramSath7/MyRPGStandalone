using System;
using System.Collections.Generic;
using UnityEngine;

public static class S_Helper_Obj {
    //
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
   
    //
    public static Component GetClosestOpponent(this List<Component> opponents, Vector2 origin) {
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

}
