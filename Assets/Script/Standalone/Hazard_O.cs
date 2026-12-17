
using UnityEngine;

public class DestructibleObstacle : MonoBehaviour
{
    [Header("Statistik Ketahanan Rintangan")]
    [SerializeField] private float _maxHP = 60f;
    [SerializeField] private bool _respawnOnWorldReset = true;

    [Header("Loot Kristal / Material saat Hancur")]
    [SerializeField] private GameObject _dropLootPrefab;
    [SerializeField] private int _dropCount = 2;

    private float _currentHP;
    private Collider2D _col;
    private SpriteRenderer _sr;

    private void Awake()
    {
        _col = GetComponent<Collider2D>();
        _sr = GetComponent<SpriteRenderer>();
        _currentHP = _maxHP;
    }

    private void OnEnable()
    {
        if (SamsaraCycleManager.Instance != null)
            SamsaraCycleManager.Instance.OnWorldReset += HandleWorldReset;
    }

    private void OnDisable()
    {
        if (SamsaraCycleManager.Instance != null)
            SamsaraCycleManager.Instance.OnWorldReset -= HandleWorldReset;
    }

    public void TakeDamage(float damage)
    {
        if (_currentHP <= 0f) return;

        _currentHP -= damage;
        if (_currentHP <= 0f)
        {
            BreakObstacle();
        }
    }

    private void BreakObstacle()
    {
        _currentHP = 0f;
        if (_col != null) _col.enabled = false;
        if (_sr != null) _sr.enabled = false;

        if (_dropLootPrefab != null)
        {
            for (int i = 0; i < _dropCount; i++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * 0.5f;
                Instantiate(_dropLootPrefab, (Vector2)transform.position + offset, Quaternion.identity);
            }
        }
    }

    private void HandleWorldReset()
    {
        if (!_respawnOnWorldReset) return;

        _currentHP = _maxHP;
        if (_col != null) _col.enabled = true;
        if (_sr != null) _sr.enabled = true;
    }
}

