using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MutantEnemyAI : MonoBehaviour
{
    [Header("Profil Spesialisasi Mob")]
    [SerializeField] private MobSpecializationProfile _profile = new MobSpecializationProfile();
    [SerializeField] private bool _grantsMutationOnDeath = true;

    [Header("Visual Opsional (Untuk Ambush Lintah / Efek AoE)")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private Color _hiddenWaterColor = new Color(0.4f, 0.2f, 0.7f, 0.35f);

    private Rigidbody2D _rb;
    private Transform _playerTarget;
    private Vector3 _spawnPosition;

    private float _currentHP;
    private float _attackTimer;
    private float _specialTimer;
    private bool _isPerformingSpecial;
    private bool _isAmbushHidden;
    private Color _originalColor;

    public MobSpecialization Specialization => _profile.Specialization;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _rb.gravityScale = 0f;
        _rb.freezeRotation = true;

        if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
        if (_spriteRenderer != null) _originalColor = _spriteRenderer.color;

        _spawnPosition = transform.position;
        InitializeMobState();
    }

    private void OnEnable()
    {
        if (SamsaraCycleManager.Instance != null)
            SamsaraCycleManager.Instance.OnWorldReset += ResetEnemy;
    }

    private void OnDisable()
    {
        if (SamsaraCycleManager.Instance != null)
            SamsaraCycleManager.Instance.OnWorldReset -= ResetEnemy;
    }

    private void InitializeMobState()
    {
        _currentHP = _profile.MaxHP;
        _attackTimer = 0f;
        _specialTimer = _profile.SpecialSkillCooldown * 0.5f;
        _isPerformingSpecial = false;

        // AquaticLeech memulai dalam mode kamuflase di dalam air/selokan
        if (_profile.Specialization == MobSpecialization.AquaticLeech)
        {
            SetAmbushState(true);
        }
        else
        {
            SetAmbushState(false);
        }
    }

    private void Update()
    {
        if (_currentHP <= 0f) return;

        if (_playerTarget == null)
        {
            GameObject pObj = GameObject.FindGameObjectWithTag("Player");
            if (pObj != null) _playerTarget = pObj.transform;
            return;
        }

        if (_attackTimer > 0f) _attackTimer -= Time.deltaTime;
        if (_specialTimer > 0f) _specialTimer -= Time.deltaTime;

        float distToPlayer = Vector2.Distance(transform.position, _playerTarget.position);

        // Jika masih dalam jarak deteksi
        if (distToPlayer <= _profile.DetectionRange)
        {
            // Muncul dari penyergapan jika AquaticLeech mendeteksi pemain dekat
            if (_isAmbushHidden && distToPlayer <= _profile.DetectionRange * 0.65f)
            {
                SetAmbushState(false);
            }

            if (!_isAmbushHidden && !_isPerformingSpecial)
            {
                HandleCombatBehavior(distToPlayer);
            }
        }
        else
        {
            _rb.linearVelocity = Vector2.zero;
        }
    }

    private void HandleCombatBehavior(float distToPlayer)
    {
        Vector2 dirToPlayer = ((Vector2)_playerTarget.position - (Vector2)transform.position).normalized;

        // Flip sprite sesuai arah target
        if (_spriteRenderer != null && Mathf.Abs(dirToPlayer.x) > 0.05f)
        {
            _spriteRenderer.flipX = dirToPlayer.x < 0f;
        }

        // Cek apakah siap menggunakan skill khusus spesialisasi
        if (_specialTimer <= 0f)
        {
            TriggerSpecializationSkill(dirToPlayer, distToPlayer);
            return;
        }

        // Gerak mendekati pemain hingga masuk jarak serang dasar
        if (distToPlayer > _profile.AttackRange)
        {
            float speed = _profile.Specialization == MobSpecialization.CrystalFlora
                ? _profile.MoveSpeed * 0.65f // CrystalFlora bergerak lebih lambat
                : _profile.MoveSpeed;

            _rb.linearVelocity = dirToPlayer * speed;
        }
        else
        {
            _rb.linearVelocity = Vector2.zero;
            if (_attackTimer <= 0f)
            {
                PerformBasicAttack();
            }
        }
    }

    private void PerformBasicAttack()
    {
        _attackTimer = _profile.AttackCooldown;
        var combat = _playerTarget.GetComponent<PlayerStatusController>();
        if (combat != null)
        {
            combat.HandleDamage(_profile.PhysicalDamage, _profile.RadiationDamage);
        }

        // AquaticLeech memulihkan sebagian HP setiap kali menggigit
        if (_profile.Specialization == MobSpecialization.AquaticLeech)
        {
            _currentHP = Mathf.Min(_profile.MaxHP, _currentHP + (_profile.PhysicalDamage * _profile.LifestealRatio));
        }
    }

    private void TriggerSpecializationSkill(Vector2 dirToPlayer, float distToPlayer)
    {
        _specialTimer = _profile.SpecialSkillCooldown;

        switch (_profile.Specialization)
        {
            case MobSpecialization.ReptileBrute:
                // Menerjang cepat ke arah pemain (Bone Lunge)
                StartCoroutine(LungeAttackRoutine(dirToPlayer, 0.25f, _profile.PhysicalDamage * 1.4f));
                break;

            case MobSpecialization.AquaticLeech:
                // Menyedot darah & menyuntikkan radiasi tinggi dalam jarak menengah
                if (distToPlayer <= _profile.AoERadius)
                {
                    var combat = _playerTarget.GetComponent<PlayerStatusController>();
                    if (combat != null)
                    {
                        combat.HandleDamage(_profile.PhysicalDamage * 0.8f, _profile.RadiationDamage * 2.0f);
                        _currentHP = Mathf.Min(_profile.MaxHP, _currentHP + 15f);
                    }
                }
                break;

            case MobSpecialization.SonicBat:
                // Melakukan Dash cepat lalu melepaskan gelombang sonik knockback
                StartCoroutine(SonicSwoopAndScreechRoutine(dirToPlayer));
                break;

            case MobSpecialization.CrystalFlora:
                // Melepaskan ledakan spora beracun di sekitar tubuhnya
                ReleaseToxicSporeAoE();
                break;
        }
    }

    private IEnumerator LungeAttackRoutine(Vector2 direction, float duration, float bonusDamage)
    {
        _isPerformingSpecial = true;
        _rb.linearVelocity = direction * _profile.DashOrLungeForce;

        yield return new WaitForSeconds(duration);

        _rb.linearVelocity = Vector2.zero;
        if (_playerTarget != null && Vector2.Distance(transform.position, _playerTarget.position) <= _profile.AttackRange * 1.2f)
        {
            var combat = _playerTarget.GetComponent<PlayerStatusController>();
            if (combat != null) combat.HandleDamage(bonusDamage, _profile.RadiationDamage);
        }

        _isPerformingSpecial = false;
    }

    private IEnumerator SonicSwoopAndScreechRoutine(Vector2 direction)
    {
        _isPerformingSpecial = true;
        _rb.linearVelocity = direction * (_profile.DashOrLungeForce * 1.3f);

        yield return new WaitForSeconds(0.2f);
        _rb.linearVelocity = Vector2.zero;

        // Gelombang sonik mendorong mundur pemain jika berada di dalam AoERadius
        if (_playerTarget != null && Vector2.Distance(transform.position, _playerTarget.position) <= _profile.AoERadius)
        {
            var controller = _playerTarget.GetComponent<PlayerController2D>();
            var combat = _playerTarget.GetComponent<PlayerStatusController>();

            if (combat != null) combat.HandleDamage(_profile.PhysicalDamage * 0.7f, _profile.RadiationDamage);
            if (controller != null)
            {
                Vector2 pushDir = ((Vector2)_playerTarget.position - (Vector2)transform.position).normalized;
                controller.ApplyKnockback(pushDir * 7f, 0.25f);
            }
        }

        _isPerformingSpecial = false;
    }

    private void ReleaseToxicSporeAoE() {
        if (_playerTarget == null) return;

        if (Vector2.Distance(transform.position, _playerTarget.position) <= _profile.AoERadius) {
            var combat = _playerTarget.GetComponent<PlayerStatusController>();
            var controller = _playerTarget.GetComponent<PlayerController2D>();

            if (combat != null) combat.HandleDamage(_profile.PhysicalDamage * 0.6f, _profile.RadiationDamage * 2.2f);
            if (controller != null) controller.ApplyTemporarySlow(0.6f, 2.0f);
        }
    }

    private void SetAmbushState(bool hidden)
    {
        _isAmbushHidden = hidden;
        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = hidden ? _hiddenWaterColor : _originalColor;
        }
    }

    public void TakeDamage(float rawDamage)
    {
        if (_currentHP <= 0f) return;

        if (_isAmbushHidden) SetAmbushState(false);

        // CrystalFlora memiliki lapisan kristal alami yang mereduksi damage fisik masuk
        float finalDamage = _profile.Specialization == MobSpecialization.CrystalFlora
            ? rawDamage * (1f - Mathf.Clamp01(_profile.ArmorReduction))
            : rawDamage;

        _currentHP -= finalDamage;
        if (_currentHP <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        _rb.linearVelocity = Vector2.zero;

        if (_grantsMutationOnDeath && AdaptiveMutationManager.Instance != null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            AdaptiveMutationManager.Instance.ExtractMutationBySpecialization(player, _profile.Specialization);
        }

        gameObject.SetActive(false);
    }

    private void ResetEnemy()
    {
        StopAllCoroutines();
        transform.position = _spawnPosition;
        InitializeMobState();
        gameObject.SetActive(true);
    }
}