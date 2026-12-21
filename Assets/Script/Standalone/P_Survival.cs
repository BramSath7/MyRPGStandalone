using System;
using System.Collections.Generic;
using UnityEngine;

public enum DefenseModType
{
    PhysicalReduce,
    RadiationResist
}

public class PlayerStatusController : MonoBehaviour
{
    [Header("Over-Radiation Settings")]
    [SerializeField] private float _overRadiationDamagePerSec = 5f;

    private class ActiveModifier
    {
        public float Value;
        public float RemainingTime;
    }

    private PlayerCycleData _cycleData;
    private readonly Dictionary<DefenseModType, ActiveModifier> _modifiers = new();
    private readonly List<DefenseModType> _expiredBuffer = new();

    // Events Combat & Buff
    public event Action<float, float> OnDamageProcessed; // (finalDamage, finalRadiation)
    public event Action<DefenseModType, float, float> OnDefenseBuffApplied;
    public event Action<DefenseModType> OnDefenseBuffExpired;

    // Shortcut Properties langsung ke Single Source of Truth
    public float CurrentHP => _cycleData != null ? _cycleData.CurrentHP : 0f;
    public float MaxHP => _cycleData != null ? _cycleData.MaxHP : 0f;
    public float RadiationLevel => _cycleData != null ? _cycleData.RadiationLevel : 0f;
    public float MaxRadiation => _cycleData != null ? _cycleData.MaxRadiation : 0f;

    private void OnEnable() => BindCycleData();
    private void OnDisable() => UnbindCycleData();

    public void BindCycleData()
    {
        UnbindCycleData();
        if (SamsaraCycleManager.Instance != null)
        {
            _cycleData = SamsaraCycleManager.Instance.CurrentPlayerData;
            _cycleData.OnPlayerDied += HandlePlayerDeath;
        }
    }

    private void UnbindCycleData()
    {
        if (_cycleData != null)
        {
            _cycleData.OnPlayerDied -= HandlePlayerDeath;
            _cycleData = null;
        }
    }

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    /// <summary>
    /// Satu pintu pembaruan waktu untuk Over-Radiation dan durasi Buff pertahanan.
    /// </summary>
    public void Tick(float deltaTime)
    {
        if (_cycleData == null || _cycleData.IsDead) return;

        // 1. Proses Over-Radiation DOT
        if (_cycleData.IsOverRadiated)
        {
            _cycleData.ModifyHP(-_overRadiationDamagePerSec * deltaTime);
        }

        // 2. Proses Durasi Buff Pertahanan
        if (_modifiers.Count == 0) return;

        _expiredBuffer.Clear();
        foreach (var kvp in _modifiers)
        {
            kvp.Value.RemainingTime -= deltaTime;
            if (kvp.Value.RemainingTime <= 0f)
                _expiredBuffer.Add(kvp.Key);
        }

        for (int i = 0; i < _expiredBuffer.Count; i++)
        {
            DefenseModType expiredType = _expiredBuffer[i];
            _modifiers.Remove(expiredType);
            OnDefenseBuffExpired?.Invoke(expiredType);
        }
    }

    // --- KELOLA DAMAGE & RADIASI ---

    public void HandleDamage(float rawPhysicalDamage, float rawRadiationAmount)
    {
        if (_cycleData == null || _cycleData.IsDead) return;

        float finalDamage = Mathf.Max(0f, rawPhysicalDamage * (1f - GetModifierValue(DefenseModType.PhysicalReduce)));
        float finalRadiation = Mathf.Max(0f, rawRadiationAmount * (1f - GetModifierValue(DefenseModType.RadiationResist)));

        if (finalDamage > 0f) _cycleData.ModifyHP(-finalDamage);
        if (finalRadiation > 0f) _cycleData.AddRadiation(finalRadiation);

        OnDamageProcessed?.Invoke(finalDamage, finalRadiation);
    }

    public void ModifyHP(float amount) => _cycleData?.ModifyHP(amount);
    public void AddRadiation(float amount) => _cycleData?.AddRadiation(amount);

    // --- KELOLA BUFF PERTAHANAN ---

    public void ApplyDefenseBuff(DefenseModType type, float percent, float duration)
    {
        float clampedPercent = Mathf.Clamp01(percent);

        if (_modifiers.TryGetValue(type, out var existing))
        {
            existing.Value = Mathf.Max(existing.Value, clampedPercent);
            existing.RemainingTime = Mathf.Max(existing.RemainingTime, duration);
        }
        else
        {
            _modifiers[type] = new ActiveModifier { Value = clampedPercent, RemainingTime = duration };
        }

        OnDefenseBuffApplied?.Invoke(type, GetModifierValue(type), _modifiers[type].RemainingTime);
    }

    public float GetModifierValue(DefenseModType type) =>
        _modifiers.TryGetValue(type, out var mod) ? mod.Value : 0f;

    public float GetRemainingDuration(DefenseModType type) =>
        _modifiers.TryGetValue(type, out var mod) ? mod.RemainingTime : 0f;

    public void ClearAllModifiers()
    {
        if (_modifiers.Count == 0) return;
        foreach (var type in _modifiers.Keys)
            OnDefenseBuffExpired?.Invoke(type);
        _modifiers.Clear();
    }

    // --- HELPER ABILITY & DEATH ---

    public void ActivateAdaptFlesh(float resistPercent, float duration) =>
        ApplyDefenseBuff(DefenseModType.RadiationResist, resistPercent, duration);

    public void ActivateSkeletonArmor(float reducePercent, float duration) =>
        ApplyDefenseBuff(DefenseModType.PhysicalReduce, reducePercent, duration);

    private void HandlePlayerDeath() =>
        SamsaraCycleManager.Instance.TriggerPlayerDeath(transform.position);
}
