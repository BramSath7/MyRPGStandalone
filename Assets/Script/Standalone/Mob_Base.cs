
using UnityEngine;

public class MutantEnemyBase : MonoBehaviour
{
    [Header("Identitas & Spesialisasi Mob")]
    [SerializeField] private MobSpecialization _specialization = MobSpecialization.ReptileBrute;
    [SerializeField] private float _maxHP = 50f;
    [SerializeField] private bool _grantsMutationOnDeath = true;

    private float _currentHP;
    private Vector3 _spawnPosition;

    public MobSpecialization Specialization => _specialization;

    private void Awake() {
        _spawnPosition = transform.position;
        _currentHP = _maxHP;
    }

    private void OnEnable() {
        if (SamsaraCycleManager.Instance != null)
            SamsaraCycleManager.Instance.OnWorldReset += ResetEnemy;
    }

    private void OnDisable() {
        if (SamsaraCycleManager.Instance != null)
            SamsaraCycleManager.Instance.OnWorldReset -= ResetEnemy;
    }

    public void TakeDamage(float amount) {
        if (_currentHP <= 0f) return;
        _currentHP -= amount;
        if (_currentHP <= 0f) {
            Die();
        }
    }

    private void Die() {
        if (_grantsMutationOnDeath && AdaptiveMutationManager.Instance != null) {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            AdaptiveMutationManager.Instance.ExtractMutationBySpecialization(player, _specialization);
        }
        SamsaraCycleManager.Instance?.GainItem();
        gameObject.SetActive(false);
    }

    private void ResetEnemy() {
        transform.position = _spawnPosition;
        _currentHP = _maxHP;
        gameObject.SetActive(true);
    }
}
