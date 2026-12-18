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
    [Header("Wave Settings")]
    public AimType OriginType = AimType.Self; // Self = di sekitar karakter, Ground/Locktarget = di titik Aim
    public float StartScale = 0.5f;
    public float MaxScale = 5f;
    public float ExpandDuration = 0.45f;

    [Header("Damage & Target")]
    public SelectType TargetSide = SelectType.Enemy;
    public IDAmount Key = new() { ID = "Attack", Value = 1f };
    public ActionType ActionType = ActionType.Skill;
    public DamageType DamageType = DamageType.Direct;

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex) {
        if (ability == null) return;

        ability.BindPhase(setupPhase, (ab) =>
        {
            if (ab.Combo != null && ab.Combo.Current != setupIndex) return;
            TriggerAoE(ab);
        }, true);
    }

    private void TriggerAoE(Ability ab)
    {
        Unit owner = ab.Owner;
        if (owner == null || !owner.IsAlive) return;

        S_Obj_Wave wave = ab.BindObj?.Wave;
        if (wave == null) return;

        // 1. Tentukan titik pusat gelombang
        Vector2 ownerPos = owner.LoadedUnit != null ? (Vector2)owner.LoadedUnit.transform.position : owner.CurrentPos;
        Vector2 spawnPos = (OriginType == AimType.Self || ab.Aim == null)
            ? ownerPos
            : ab.Aim.GetTargetPos(ownerPos);

        // 2. Terapkan parameter ukuran & durasi gelombang dari config
        wave.transform.position = spawnPos;
        wave.StartScale = StartScale;
        wave.MaxScale = MaxScale;
        wave.ExpandDuration = ExpandDuration;

        // 3. Daftarkan callback saat gelombang menyentuh collider
        wave.OnWaveHit += (other) => {
            if (other == null) return;
            if (!other.TryGetComponent<IDamageable>(out var target) || target.IsDead) return;

            // Filter kawan vs lawan
            bool isTargetPlayerSide = target.IsPlayer;
            bool wantPlayerSide = (TargetSide == SelectType.Player && owner.IsPlayer) ||
                                  (TargetSide == SelectType.Enemy && !owner.IsPlayer);
            if (isTargetPlayerSide != wantPlayerSide) return;

            float statVal = owner.Stats.Get(Key.ID)?.Value ?? 10f;
            owner.CalcDmg(new Context_Damage {
                Attacker = owner,
                Target = target,
                ActionType = ActionType,
                HitForm = HitForm.Area,
                DamageType = DamageType,
                Element = ab.Data.Element,
                Source = ab.Data.ID,
                BaseDamage = statVal * Key.Value
            });
        };

        // 4. Jalankan gelombang
        wave.TriggerWave();
    }
}

