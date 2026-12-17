using UnityEngine;
using System.Collections;
public class BoneSwordHitbox : MonoBehaviour
{
    [SerializeField] private float _swordDamage = 25f;
    [SerializeField] private float _activeDuration = 0.15f;
    [SerializeField] private float _attackCooldown = 0.45f;
    [SerializeField] private Collider2D _hitboxCollider;

    private bool _canAttack = true;

    private void Awake()
    {
        if (_hitboxCollider != null) _hitboxCollider.enabled = false;
    }

    public void TriggerAttack()
    {
        if (!_canAttack || _hitboxCollider == null) return;
        StartCoroutine(PerformSlashRoutine());
    }

    private IEnumerator PerformSlashRoutine()
    {
        _canAttack = false;
        _hitboxCollider.enabled = true;

        yield return new WaitForSeconds(_activeDuration);

        _hitboxCollider.enabled = false;
        yield return new WaitForSeconds(_attackCooldown - _activeDuration);

        _canAttack = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 1. Cek jika mengenai rintangan kristal yang bisa dihancurkan (Akar Beringin Kristal)
        var obstacle = other.GetComponent<DestructibleObstacle>();
        if (obstacle != null)
        {
            obstacle.TakeDamage(_swordDamage);
            return;
        }

        // 2. Cek jika mengenai musuh mutan
        var enemy = other.GetComponent<MutantEnemyBase>();
        if (enemy != null)
        {
            enemy.TakeDamage(_swordDamage);
        }
    }
}

