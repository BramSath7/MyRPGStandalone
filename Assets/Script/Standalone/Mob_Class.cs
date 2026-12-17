
using System;
using UnityEngine;
public enum MobSpecialization
{
    General,        // Mutasi dasar umum (AdaptFlesh & SkeletonArmor)
    ReptileBrute,   // Predator darat/biawak mutan (Bone Lunge, SerratedBoneSlash, ReptilianRegen)
    AquaticLeech,   // Makhluk air/selokan terkontaminasi (Ambush air, ParasiticSiphon, GammaPurge)
    SonicBat,       // Makhluk udara/kelelawar sonik (Sonic Swoop, SonicDash, SonarScreech)
    CrystalFlora    // Tanaman/jamur kristal kawah (Zirah kristal alami, SporeCloudBurst, CrystalCarapace)
}

[Serializable]
public class MobSpecializationProfile
{
    public MobSpecialization Specialization;

    [Header("Statistik Dasar & Deteksi")]
    public float MaxHP = 60f;
    public float MoveSpeed = 3.2f;
    public float DetectionRange = 6.5f;
    public float AttackRange = 1.4f;
    public float AttackCooldown = 1.8f;

    [Header("Parameter Damage & Radiasi")]
    public float PhysicalDamage = 12f;
    public float RadiationDamage = 5f;

    [Header("Parameter Spesifik Spesialisasi")]
    public float SpecialSkillCooldown = 5.0f;
    public float DashOrLungeForce = 10f;     // Untuk ReptileBrute & SonicBat
    public float AoERadius = 2.8f;           // Untuk SonicBat (Screech) & CrystalFlora (Spore)
    public float LifestealRatio = 0.5f;      // Untuk AquaticLeech
    public float ArmorReduction = 0.35f;     // Ketahanan fisik alami untuk CrystalFlora
}

