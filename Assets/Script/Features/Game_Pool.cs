using System.Collections.Generic;
using UnityEngine;

public class Game_Pool : MonoBehaviour {
    public static Game_Pool Instance { get; private set; }
    private readonly Dictionary<GameObject, (int init, int limit)> configs = new();
    private readonly Dictionary<GameObject, object> pools = new();
    public Transform PoolRot { get; private set; }

    private void Awake() {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        var go = new GameObject("_PoolRot");
        go.transform.SetParent(transform);
        PoolRot = go.transform;
    }
    public void RegisterPool<T>(GameObject prefab, int init, int limit) where T: Component {
        if (prefab == null) return;
        int safeLimit = Mathf.Max(init, limit);
        configs[prefab] = (init, Mathf.Max(init, limit));
        if (!pools.ContainsKey(prefab)) {
            pools[prefab] = new Object_Pool<T>(prefab, init, safeLimit);
        }
    }
    public Object_Pool<T> GetPool<T>(GameObject prefab) where T: Component {
        if (!pools.TryGetValue(prefab, out var pool)) {
            var (init, limit) = configs.TryGetValue(prefab, out var cfg) ? cfg : (5, 30);
            pool = new Object_Pool<T>(prefab, init, limit);
            pools[prefab] = pool;
        }
        return (Object_Pool<T>)pool;
    }
    public T GetFromCatalog<T>(string prefabName, Vector3 pos, Transform parent = null) where T : Component {
        if (GameCatalog.Instance.HasPrefab(prefabName, out var prefab)) {
            return GetPool<T>(prefab).Get(pos, Quaternion.identity, parent);
        }
        return null;
    }
    private void OnDestroy()
    {
        pools.Clear();
        configs.Clear();
    }
}
