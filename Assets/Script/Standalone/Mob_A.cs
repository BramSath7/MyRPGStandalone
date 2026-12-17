using System;
using UnityEngine;

[Serializable]
public class SerratedBoneSlashAbility : S_Ability
{
    public float BonusDamage = 20f;
    public float SlashRadius = 2.2f;

    public SerratedBoneSlashAbility() : base(
        "MUT_REP_BONE_SLASH",
        "Serrated Bone Cleave",
        "Menebaskan bilah tulang bergerigi secara melingkar yang melukai musuh dan menghancurkan kristal.",
        6.0f,
        false)
    { }

    protected override void Execute(GameObject owner)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(owner.transform.position, SlashRadius);
        foreach (var hit in hits)
        {
            if (hit.gameObject == owner) continue;

            var enemy = hit.GetComponent<MutantEnemyBase>();
            if (enemy != null) enemy.TakeDamage(BonusDamage);

            var obstacle = hit.GetComponent<DestructibleObstacle>();
            if (obstacle != null) obstacle.TakeDamage(BonusDamage * 1.5f);
        }
    }

    public override S_Ability Clone() => new SerratedBoneSlashAbility
    {
        BonusDamage = this.BonusDamage,
        SlashRadius = this.SlashRadius
    };
}

[Serializable]
public class ReptilianRegenAbility : S_Ability
{
    public float HealAmount = 25f;

    public ReptilianRegenAbility() : base(
        "MUT_REP_REGEN",
        "Cellular Molting",
        "Meluruhkan jaringan daging terkontaminasi untuk memulihkan HP secara instan.",
        14.0f,
        false)
    { }

    protected override void Execute(GameObject owner)
    {
        var status = owner.GetComponent<PlayerSurvivalStatus>();
        if (status != null)
        {
            status.ModifyHP(HealAmount);
        }
    }

    public override S_Ability Clone() => new ReptilianRegenAbility { HealAmount = this.HealAmount };
}
//
[Serializable]
public class ParasiticSiphonAbility : S_Ability
{
    public float SiphonDamage = 18f;
    public float HealRatio = 0.75f;
    public float Range = 2.5f;

    public ParasiticSiphonAbility() : base(
        "MUT_AQUA_SIPHON",
        "Parasitic Siphon",
        "Menyerap energi biologis musuh di sekitar untuk memulihkan HP pemain.",
        8.0f,
        false)
    { }

    protected override void Execute(GameObject owner)
    {
        var status = owner.GetComponent<PlayerSurvivalStatus>();
        Collider2D[] hits = Physics2D.OverlapCircleAll(owner.transform.position, Range);

        foreach (var hit in hits)
        {
            var enemy = hit.GetComponent<MutantEnemyBase>();
            if (enemy != null)
            {
                enemy.TakeDamage(SiphonDamage);
                if (status != null) status.ModifyHP(SiphonDamage * HealRatio);
                break; // Menyerap satu target terdekat
            }
        }
    }

    public override S_Ability Clone() => new ParasiticSiphonAbility
    {
        SiphonDamage = this.SiphonDamage,
        HealRatio = this.HealRatio,
        Range = this.Range
    };
}
[Serializable]
public class GammaPurgeAbility : S_Ability
{
    public float RadiationRemoved = 30f;

    public GammaPurgeAbility() : base(
        "MUT_AQUA_PURGE",
        "Gamma Gland Purge",
        "Menyaring dan membuang akumulasi radiasi sungai/kawah dari aliran darah.",
        15.0f,
        false)
    { }

    protected override void Execute(GameObject owner)
    {
        var status = owner.GetComponent<PlayerSurvivalStatus>();
        if (status != null)
        {
            status.AddRadiation(-RadiationRemoved);
        }
    }

    public override S_Ability Clone() => new GammaPurgeAbility { RadiationRemoved = this.RadiationRemoved };
}
//
[Serializable]
public class SonicDashAbility : S_Ability
{
    public float DashForce = 14f;
    public float DashDuration = 0.2f;

    public SonicDashAbility() : base(
        "MUT_SONIC_DASH",
        "Ultrasonic Lunge",
        "Melesat cepat ke depan untuk melintasi celah retakan aspal atau menghindari gelombang kawah.",
        5.0f,
        false)
    { }

    protected override void Execute(GameObject owner)
    {
        var controller = owner.GetComponent<PlayerController2D>();
        var rb = owner.GetComponent<Rigidbody2D>();
        if (controller != null && rb != null)
        {
            Vector2 dir = rb.linearVelocity.sqrMagnitude > 0.01f ? rb.linearVelocity.normalized : Vector2.up;
            controller.ApplyKnockback(dir * DashForce, DashDuration);
        }
    }

    public override S_Ability Clone() => new SonicDashAbility
    {
        DashForce = this.DashForce,
        DashDuration = this.DashDuration
    };
}

[Serializable]
public class SonarScreechAbility : S_Ability
{
    public float PulseRadius = 3.5f;
    public float KnockbackForce = 9f;

    public SonarScreechAbility() : base(
        "MUT_SONIC_SCREECH",
        "Sonar Screech",
        "Melepaskan gelombang sonik yang mendorong mundur musuh di sekitar.",
        9.0f,
        false)
    { }

    protected override void Execute(GameObject owner)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(owner.transform.position, PulseRadius);
        foreach (var hit in hits)
        {
            if (hit.gameObject == owner) continue;
            var enemyRb = hit.GetComponent<Rigidbody2D>();
            if (enemyRb != null)
            {
                Vector2 pushDir = ((Vector2)hit.transform.position - (Vector2)owner.transform.position).normalized;
                enemyRb.AddForce(pushDir * KnockbackForce, ForceMode2D.Impulse);
            }
        }
    }

    public override S_Ability Clone() => new SonarScreechAbility
    {
        PulseRadius = this.PulseRadius,
        KnockbackForce = this.KnockbackForce
    };
}
//
[Serializable]
public class SporeCloudBurstAbility : S_Ability
{
    public float CloudRadius = 3.0f;
    public float BurstDamage = 15f;

    public SporeCloudBurstAbility() : base(
        "MUT_FLORA_SPORE",
        "Toxic Spore Burst",
        "Meledakkan kantung spora mutan di tubuh untuk merusak semua musuh di sekitar.",
        10.0f,
        false)
    { }

    protected override void Execute(GameObject owner)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(owner.transform.position, CloudRadius);
        foreach (var hit in hits)
        {
            if (hit.gameObject == owner) continue;
            var enemy = hit.GetComponent<MutantEnemyBase>();
            if (enemy != null)
            {
                enemy.TakeDamage(BurstDamage);
            }
        }
    }

    public override S_Ability Clone() => new SporeCloudBurstAbility
    {
        CloudRadius = this.CloudRadius,
        BurstDamage = this.BurstDamage
    };
}
[Serializable]
public class CrystalCarapaceAbility : S_Ability
{
    public float TotalReduction = 0.65f;
    public float Duration = 4.0f;

    public CrystalCarapaceAbility() : base(
        "MUT_FLORA_CRYSTAL",
        "Gamma Crystal Carapace",
        "Melapisi tulang dengan kristal gama ungu untuk menahan serangan berat sementara.",
        13.0f,
        false)
    { }

    protected override void Execute(GameObject owner)
    {
        var combat = owner.GetComponent<PlayerCombatHandler>();
        if (combat != null)
        {
            combat.ActivateSkeletonArmor(TotalReduction, Duration);
            combat.ActivateAdaptFlesh(TotalReduction, Duration);
        }
    }

    public override S_Ability Clone() => new CrystalCarapaceAbility
    {
        TotalReduction = this.TotalReduction,
        Duration = this.Duration
    };
}

