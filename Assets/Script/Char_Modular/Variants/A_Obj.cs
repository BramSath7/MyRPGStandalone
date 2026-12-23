using System;
using UnityEngine;
[System.Serializable]
public class ProjEffect : EffectConfig {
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
public class AoeEffect : EffectConfig {
    public bool Wave = false;
    [Header("Wave Settings")]
    public AimType OriginType = AimType.Self; // Self = di sekitar karakter, Ground/Locktarget = di titik Aim

    [Header("Wave Setting (Wave true)")]
    public float StartScale = 0.5f;
    public float MaxScale = 5f;
    public float ExpandDuration = 0.45f;

    [Header("Aura Setting (Wave false)")]
    public float AuraRadius = 3f;
    public float AuraDuration = 5f;
    public float TickInterval = 0.5f;
    public bool FollowOwner = true;
    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex) {
        if (ability == null) return;
        ability.BindPhase(setupPhase, (ab) => {
            if (ab.Combo != null && ab.Combo.Current != setupIndex) return;
            if (Wave) TriggerWave(ab);
            else StartAura(ab);
        }, true);

        if (!Wave)
        {
            ability.OnCancel += (ab) => {
                if (ab.BindObj?.Aura != null) ab.BindObj.Aura.StopAura();
            };
        }
    }
    private void TriggerWave(Ability ab) {
        Unit owner = ab.Owner;
        S_Obj_Wave wave = ab.BindObj?.Wave;
        if (owner == null || !owner.IsAlive || wave == null) return;

        wave.gameObject.SetActive(false);
        wave.transform.position = GetSpawnOrigin(ab, owner);
        wave.StartScale = StartScale;
        wave.MaxScale = MaxScale;
        wave.ExpandDuration = ExpandDuration;
        wave.TriggerWave(ab);
    }
    private void StartAura(Ability ab) {
        Unit owner = ab.Owner;
        S_Obj_Wave aura = ab.BindObj?.Aura;
        if (owner == null || !owner.IsAlive || aura == null) return;

        aura.gameObject.SetActive(false);
        Transform followTarget = (FollowOwner && owner.LoadedUnit != null) ? owner.LoadedUnit.transform : null;
        aura.TriggerAura(ab,GetSpawnOrigin(ab, owner), AuraRadius * 2f, AuraDuration, TickInterval, followTarget, ab.BindObj.transform);
    }
    private Vector2 GetSpawnOrigin(Ability ab, Unit owner)
    {
        Vector2 ownerPos = owner.LoadedUnit != null ? (Vector2)owner.LoadedUnit.transform.position : owner.CurrentPos;
        return (OriginType == AimType.Self || ab.Aim == null) ? ownerPos : ab.Aim.GetTargetPos(ownerPos);
    }
}

