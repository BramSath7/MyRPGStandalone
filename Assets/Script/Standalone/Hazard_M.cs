using System;
using System.Collections.Generic;
using UnityEngine;

public class EnvHazard : MonoBehaviour
{
    [SerializeField] private HazardData _data;

    [Header("Referensi Khusus Jamur Spora")]
    [SerializeField] private GameObject _sporeCloudPrefab;
    [SerializeField] private GameObject _fungiVisualObject;

    private float _stateTimer;
    private float _tickTimer;
    private bool _isWarning;
    private bool _isActive;
    private bool _isDetonated;

    private readonly List<Collider2D> _unitsInZone = new List<Collider2D>();

    public HazardData Data => _data;
    public bool IsActive => _isActive;
    public bool IsWarning => _isWarning;

    public event Action<bool> OnWarningStateChanged;
    public event Action OnPulseTriggered;

    private void OnEnable()
    {
        if (SamsaraCycleManager.Instance != null) {
            SamsaraCycleManager.Instance.OnWorldReset += ResetHazardState;
        }
    }

    private void OnDisable()
    {
        if (SamsaraCycleManager.Instance != null) {
            SamsaraCycleManager.Instance.OnWorldReset -= ResetHazardState;
        }
    }

    private void ResetHazardState()
    {
        _stateTimer = 0f;
        _tickTimer = 0f;
        _isWarning = false;
        _isActive = false;
        _isDetonated = false;
        _unitsInZone.Clear();

        if (_fungiVisualObject != null)
        {
            _fungiVisualObject.SetActive(true);
        }
    }

    private void Update() {
        if (_isDetonated) return;

        switch (_data.Type)
        {
            case HazardType.ContaminatedRiver:
                ProcessContinuousZone();
                break;

            case HazardType.GammaFissure:
            case HazardType.GammaPulseDome:
                ProcessCyclicPulse();
                break;

            case HazardType.MutatedSporeFungi:
                ProcessSporeSensor();
                break;
        }
    }

    private void ProcessContinuousZone()
    {
        if (_unitsInZone.Count == 0) return;

        // Terapkan efek slow selama berada di zona sungai
        foreach (var unit in _unitsInZone)
        {
            if (unit == null) continue;
            var controller = unit.GetComponent<PlayerController2D>();
            if (controller != null)
            {
                controller.ApplyTemporarySlow(_data.SlowMultiplier, 0.2f);
            }
        }

        _tickTimer += Time.deltaTime;
        if (_tickTimer >= _data.TickInterval)
        {
            _tickTimer = 0f;
            foreach (var unit in _unitsInZone)
            {
                if (unit != null) ApplyHazardEffect(unit, false);
            }
        }
    }

    private void ProcessCyclicPulse()
    {
        _stateTimer += Time.deltaTime;

        if (!_isWarning && !_isActive && _stateTimer >= _data.PulseInterval - _data.WarningDuration)
        {
            _isWarning = true;
            OnWarningStateChanged?.Invoke(true);
        }
        else if (_isWarning && !_isActive && _stateTimer >= _data.PulseInterval)
        {
            _isWarning = false;
            _isActive = true;
            _stateTimer = 0f;
            OnWarningStateChanged?.Invoke(false);
            OnPulseTriggered?.Invoke();
            TriggerPulseWave();
        }
        else if (_isActive && _stateTimer >= _data.ActiveDuration)
        {
            _isActive = false;
            _stateTimer = 0f;
        }
    }

    private void TriggerPulseWave()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, _data.TriggerRadius);
        foreach (var hit in hits)
        {
            if (_data.BlockedByCover && IsBlockedByObstacle(hit.transform.position))
                continue;

            ApplyHazardEffect(hit, true);
        }
    }

    private void ProcessSporeSensor()
    {
        foreach (var unit in _unitsInZone)
        {
            if (unit == null) continue;
            Rigidbody2D rb = unit.GetComponent<Rigidbody2D>();
            if (rb != null && rb.linearVelocity.magnitude > _data.MaxSafeSpeed)
            {
                DetonateSporeCloud();
                break;
            }
        }
    }

    private bool IsBlockedByObstacle(Vector2 targetPos) {
        Vector2 origin = transform.position;
        RaycastHit2D hit = Physics2D.Linecast(origin, targetPos, _data.CoverLayerMask);
        return hit.collider != null;
    }

    private void DetonateSporeCloud()
    {
        _isDetonated = true;
        if (_fungiVisualObject != null) _fungiVisualObject.SetActive(false);

        if (_sporeCloudPrefab != null)
        {
            Instantiate(_sporeCloudPrefab, transform.position, Quaternion.identity);
        }
    }

    private void ApplyHazardEffect(Collider2D target, bool applyPulseStatus)
    {
        var combat = target.GetComponent<PlayerCombatHandler>();
        if (combat != null)
        {
            combat.HandleDamage(_data.BaseDamage, _data.RadiationBuildUp);
        }

        if (!applyPulseStatus) return;

        var controller = target.GetComponent<PlayerController2D>();
        if (controller != null)
        {
            if (_data.Type == HazardType.GammaFissure && _data.StunDuration > 0f) {
                controller.ApplyStun(_data.StunDuration);
            }
            else if (_data.Type == HazardType.GammaPulseDome && _data.KnockbackForce > 0f) {
                Vector2 pushDir = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
                controller.ApplyKnockback(pushDir * _data.KnockbackForce);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other) {
        if (!_unitsInZone.Contains(other))
            _unitsInZone.Add(other);
    }

    private void OnTriggerExit2D(Collider2D other) {
        _unitsInZone.Remove(other);
    }
}

