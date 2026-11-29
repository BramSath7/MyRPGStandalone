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

public class Object_Pool<T> where T : Component
{
    private readonly GameObject _Prefab;
    private readonly Queue<T> _Pool = new();
    private readonly int _MaxSize;
    private int _PeakUsage;
    private int _ActiveCount;

    public Object_Pool(GameObject prefab, int init = 5, int limit = 100) {
        _Prefab = prefab;
        _MaxSize = Mathf.Max(init, limit);
        Prewarm(init);
    }

    private void Prewarm(int count)
    {
        for (int i = 0; i < count; i++)
        {
            var inst = Object.Instantiate(_Prefab, Game_Pool.Instance.PoolRot);
            var comp = inst.GetComponent<T>() ?? inst.AddComponent<T>();
            comp.gameObject.SetActive(false);
            _Pool.Enqueue(comp);
        }
    }

    public T Get(Transform parent = null)
    {
        return Get(Vector3.zero, Quaternion.identity, parent, false);
    }

    public T Get(Vector3 pos, Quaternion rot, Transform parent = null, bool applyTransform = true)
    {
        T obj = _Pool.Count > 0 ? _Pool.Dequeue() : CreateNew();

        obj.transform.SetParent(parent, false);
        if (applyTransform)
        {
            obj.transform.SetLocalPositionAndRotation(pos, rot);
        }

        // Aktifkan SETELAH posisi diatur agar TrailRenderer/Collider aman
        obj.gameObject.SetActive(true);

        _ActiveCount++;
        _PeakUsage = Mathf.Max(_PeakUsage, _ActiveCount);
        return obj;
    }

    private T CreateNew()
    {
        GameObject inst = Object.Instantiate(_Prefab);
        return inst.GetComponent<T>() ?? inst.AddComponent<T>();
    }

    public void Release(T obj)
    {
        // Cegah double-release jika objek sudah nonaktif
        if (obj == null || !obj.gameObject.activeSelf) return;

        obj.gameObject.SetActive(false);
        obj.transform.SetParent(Game_Pool.Instance.PoolRot, false);
        _ActiveCount = Mathf.Max(0, _ActiveCount - 1);

        if (_Pool.Count < _MaxSize)
        {
            _Pool.Enqueue(obj);
        }
        else
        {
            Object.Destroy(obj.gameObject);
        }
    }

    public int MaxSize => _MaxSize;
    public int PeakUsage => _PeakUsage;
    public int ActiveCount => _ActiveCount;
}

[System.Serializable]
public class CatalogEntry {
    public string prefabName;
    public GameObject prefab;
    [Header("Pooling")]
    public int InitialSize = 5;
    public int MaxSize = 5;
}