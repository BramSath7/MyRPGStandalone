using System;
using UnityEngine;

public enum HazardType {
    ContaminatedRiver,  // Sungai Terkontaminasi (DoT & Slow)
    GammaFissure,       // Retakan Aspal Berenergi (Interval Stun)
    MutatedSporeFungi,  // Jamur Spora Mutan (Sensor Gerak & Ledakan Awan)
    GammaPulseDome      // Kubah Denyut Kawah (Gelombang Knockback & Cover Check)
}

[Serializable]
public class HazardData
{
    [Header("Identitas Rintangan")]
    public string HazardId;
    public HazardType Type;

    [Header("Parameter Damage & Radiasi")]
    public float BaseDamage = 10f;
    public float RadiationBuildUp = 5f;
    public float TickInterval = 0.5f;        // Jeda damage per detik untuk zona DoT

    [Header("Parameter Waktu & Denyut (Fissure & Pulse Dome)")]
    public float PulseInterval = 4.0f;       // Waktu tunggu antar gelombang/sengatan
    public float WarningDuration = 1.0f;     // Durasi kedipan peringatan sebelum aktif
    public float ActiveDuration = 0.5f;      // Durasi bahaya aktif

    [Header("Parameter Area & Sensor (Jamur & Kubah)")]
    public float TriggerRadius = 3.0f;       // Radius deteksi sensor getaran jamur / gelombang kubah
    public float MaxSafeSpeed = 2.0f;        // Batas kecepatan gerak pemain agar jamur tidak meledak
    public float KnockbackForce = 8.0f;      // Kekuatan dorong gelombang kubah
    public float SlowMultiplier = 0.5f;      // Pengurang kecepatan gerak di air sungai

    [Header("Efek Status & Fisika")]
    public float StunDuration = 1.5f;
    public bool BlockedByCover = true;       // Bisa ditahan dinding beton/bus (untuk Pulse Dome)
    public LayerMask CoverLayerMask;         // Layer penghalang fisik (Tembok, Bus, Beton)
}

