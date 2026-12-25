using UnityEngine;

[System.Serializable]
public class CharForce : EffectConfig {
    [Header("Subjek & Tipe Gaya")]
    public ForceSubject Subject = ForceSubject.Self;
    public ForceType Type = ForceType.Dash; // Dash | Blink | Knockback | Push | Pull
    public ForceDirection Direction = ForceDirection.AimDir;

    [Header("Jarak & Kurva")]
    public float Distance = 4f;
    public float Duration = 0.15f;
    public AnimationCurve Curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    public bool ScaleWithCharge = false;
    public float ChargeDistanceBonus = 1.5f;

    [Header("Area Settings (Khusus Subject == Area)")]
    public AimType AreaOrigin = AimType.Self; // Self = sekitar Owner, Ground = titik Aim
    public SelectType SelectType = SelectType.Enemy;
    public SelectGroup SelectGroup = SelectGroup.All;
    public float AreaRadius = 4f;

    [Header("Collision & Perilaku")]
    public LayerMask StopMask;
    public float StopOffset = 0.7f; // Jarak aman sebelum menumpuk (Pull / ToLockTarget / BehindTarget)
    public bool UpdateFacing = true;
    public bool GrantInvulnerable = false; // Umumnya dipakai saat Subject == Self (I-Frame)

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex) {
        if (ability == null) return;

        // 1. Batalkan force pada Self saat skill di-cancel
        if (setupPhase == ActionPhase.OnCancel) {
            ability.OnCancel += (a) => {
                if (a.Owner?.LoadedUnit is IForceable f) f.CancelForce();
            };
            return;
        }

        // 2. Jika Subject == HitTarget, dengarkan S_Helper_Calc.OnHit
        if (Subject == ForceSubject.HitTarget) {
            System.Action<Context_Damage> onHit = (ctx) => {
                if (ctx == null || ctx.Attacker != ability.Owner || ctx.Source != ability.Data.ID) return;
                if (ability.Combo != null && ability.Combo.Current != setupIndex) return;

                if (setupPhase == ActionPhase.OnMeleeHit && ctx.HitForm != HitForm.Melee) return;
                if (setupPhase == ActionPhase.OnProjHit && ctx.HitForm != HitForm.Projectile) return;
                if (setupPhase == ActionPhase.OnAreaHit && ctx.HitForm != HitForm.Area) return;

                if (ctx.Target is IForceable targetForce) {
                    Vector2 origin = GetOwnerPos(ability.Owner);
                    ApplySingleForce(ability, targetForce, origin);
                }
            };

            S_Helper_Events.OnHit += onHit;
            ability.OnDetach += (_) => S_Helper_Events.OnHit -= onHit;
            return;
        }

        // 3. Jika Subject == Self / LockTarget / Area, jalankan pada phase ability
        ability.BindPhase(setupPhase, (ab) => {
            if (ab.Combo != null && ab.Combo.Current != setupIndex) return;
            Execute(ab);
        }, true);
    }

    private void Execute(Ability a) {
        if (a?.Owner == null || !a.Owner.IsAlive) return;
        Vector2 ownerPos = GetOwnerPos(a.Owner);

        switch (Subject) {
            case ForceSubject.Self:
                if (a.Owner.LoadedUnit is IForceable selfForce && !a.Owner.LoadedUnit.IsDead) {
                    ApplySingleForce(a, selfForce, ownerPos);
                }
                break;

            case ForceSubject.LockTarget:
                var locked = a.Aim?.GetLockedTarget();
                if (locked is IForceable lockForce && locked.IsValid) {
                    ApplySingleForce(a, lockForce, ownerPos);
                }
                break;

            case ForceSubject.Area:
                Vector2 center = (AreaOrigin == AimType.Ground && a.Aim != null)
                    ? a.Aim.GetTargetPos(ownerPos)
                    : ownerPos;

                float rSqr = AreaRadius * AreaRadius;
                foreach (var cand in a.Owner.GetDamageableTargets(SelectType, SelectGroup))  {
                    if (cand == null || cand.IsDead) continue;
                    if (cand is IForceable areaForce && (center - areaForce.Position).sqrMagnitude <= rSqr) {
                        ApplySingleForce(a, areaForce, center);
                    }
                }
                break;
        }
    }

    private void ApplySingleForce(Ability a, IForceable target, Vector2 referenceOrigin) {
        float dist = Distance + (ScaleWithCharge && a.Channel != null ? a.Channel.CurrentLevel * ChargeDistanceBonus : 0f);
        Vector2 startPos = target.Position;
        Vector2 destPos = CalculateDestination(a, startPos, referenceOrigin, dist);

        // Otomatis jangan ubah arah hadap jika terdorong/tertarik paksa atau saat Backstep
        bool isSelf = ReferenceEquals(target, a.Owner.LoadedUnit);
        bool shouldFace = isSelf && Direction != ForceDirection.AwayFromAim && UpdateFacing;

        var ctx = new ForceContext {
            Source = a.Owner,
            Target = target,
            Type = Type,
            TargetPos = destPos,
            Duration = Type == ForceType.Blink ? 0f : Duration,
            Curve = Curve,
            UpdateFacing = shouldFace,
            StopMask = StopMask
        };

        // Pasang I-Frame via static helper dengan filter referensi ctx yang spesifik
        if (isSelf && GrantInvulnerable) {
            System.Action<ForceContext> onStart = null;
            System.Action<ForceContext> onEnd = null;

            onStart = (c) => {
                if (c != ctx) return;
                S_Helper_Events.OnForceStart -= onStart;
                ToggleInvulnerable(a.Owner, true);
            };
            onEnd = (c) => {
                if (c != ctx) return;
                S_Helper_Events.OnForceComplete -= onEnd;
                S_Helper_Events.OnForceCancel -= onEnd;
                ToggleInvulnerable(a.Owner, false);
            };

            S_Helper_Events.OnForceStart += onStart;
            S_Helper_Events.OnForceComplete += onEnd;
            S_Helper_Events.OnForceCancel += onEnd;
        }

        target.ApplyForce(ctx);
    }

    private Vector2 CalculateDestination(Ability a, Vector2 startPos, Vector2 origin, float dist) {
        Vector2 aimDir = a.AIMDir.sqrMagnitude > 0.001f ? a.AIMDir.normalized : a.Owner.CurrentDir;
        Vector2 rawDest = startPos + aimDir * dist;

        switch (Direction) {
            case ForceDirection.AimDir:
                rawDest = startPos + aimDir * dist;
                break;

            case ForceDirection.AwayFromAim:
                rawDest = startPos - aimDir * dist;
                break;

            case ForceDirection.AwayFromOrigin: {
                    Vector2 pushDir = (startPos - origin).sqrMagnitude > 0.001f ? (startPos - origin).normalized : aimDir;
                    rawDest = startPos + pushDir * dist;
                    break;
                }

            case ForceDirection.ToOrigin: {
                    Vector2 toOrigin = origin - startPos;
                    float travel = Mathf.Clamp(toOrigin.magnitude - StopOffset, 0f, dist);
                    Vector2 pullDir = toOrigin.sqrMagnitude > 0.001f ? toOrigin.normalized : Vector2.zero;
                    rawDest = startPos + pullDir * travel;
                    break;
                }

            case ForceDirection.ToLockTarget: {
                    if (TryGetLockedTarget(a, out Vector2 lockPos, out _)) {
                        Vector2 toTarget = lockPos - startPos;
                        float travel = Mathf.Clamp(toTarget.magnitude - StopOffset, 0f, dist);
                        Vector2 moveDir = toTarget.sqrMagnitude > 0.001f ? toTarget.normalized : aimDir;
                        rawDest = startPos + moveDir * travel;
                    }
                    break;
                }

            case ForceDirection.BehindTarget: {
                    if (TryGetLockedTarget(a, out Vector2 enemyPos, out Vector2 enemyFacing)) {
                        Vector2 behindDir = enemyFacing.sqrMagnitude > 0.001f
                            ? -enemyFacing.normalized
                            : (enemyPos - startPos).normalized;
                        rawDest = enemyPos + behindDir * StopOffset;
                    }
                    break;
                }
        }

        // Cek tembok / obstacle
        Vector2 moveVec = rawDest - startPos;
        float moveLen = moveVec.magnitude;
        if (moveLen > 0.01f && StopMask.value != 0) {
            RaycastHit2D hit = Physics2D.Raycast(startPos, moveVec.normalized, moveLen, StopMask);
            if (hit.collider != null) {
                return hit.point - moveVec.normalized * 0.25f;
            }
        }

        return rawDest;
    }

    private Vector2 GetOwnerPos(Unit owner) =>
        owner.LoadedUnit != null ? owner.LoadedUnit.rb.position : owner.CurrentPos;

    private bool TryGetLockedTarget(Ability a, out Vector2 pos, out Vector2 facing) {
        pos = Vector2.zero;
        facing = Vector2.zero;

        var target = a.Aim?.GetLockedTarget();
        if (target == null || !target.IsValid) return false;

        pos = target.Position;
        if (target is Object_Character oc) facing = oc.FaceDir;
        else if (target is S_Obj_Mob mob) facing = mob.FaceDir;
        return true;
    }

    private void ToggleInvulnerable(Unit owner, bool active) {
        if (owner?.Stats == null) return;
        if (active) {
            if (!owner.Stats.Has("Invulnerablility"))
                owner.Stats.Add<GameStat>("Invulnerablility");
        }
        else {
            owner.Stats.Remove("Invulnerablility");
        }
    }
}
