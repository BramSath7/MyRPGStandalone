using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Level {
    public int CurrentLevel { get; private set; } = 1;
    public int MaxLevel = 100;
    public float CurrentExp { get; private set; } = 0;
    public float ReqExp => 100f * Mathf.Pow(CurrentLevel, 1.5f);
    public event System.Action<int> OnLevelChanged;
    public event System.Action<float, float> OnExpChanged;
    public void AddExp(float amount) {
        if (CurrentLevel >= MaxLevel) return;
        int previous = CurrentLevel;
        CurrentExp += amount;
        while (CurrentExp >= ReqExp) {
            CurrentExp -= ReqExp;
            CurrentLevel++;
            if (CurrentLevel >= MaxLevel) {
                CurrentLevel = MaxLevel;
                CurrentExp = 0;
                break;
            }
        }
        if (CurrentLevel != previous) {
            OnLevelChanged?.Invoke(CurrentLevel);
        }
        OnExpChanged?.Invoke(CurrentExp, ReqExp);
    }
    public void SetLevel(int targetLevel, bool resetExp = true) {
        int clampedLevel = Mathf.Clamp(targetLevel, 1, MaxLevel);
        bool isChanged = CurrentExp != clampedLevel;
        CurrentLevel = clampedLevel;
        if (resetExp || CurrentLevel >= MaxLevel) {
            CurrentExp = 0;
        }
        if (isChanged) {
            OnLevelChanged?.Invoke(CurrentLevel);
        }
        OnExpChanged?.Invoke(CurrentExp, ReqExp);
    }
}

[System.Serializable]
public class ItemStack {
    public string itemID;
    public int amount;
}

[System.Serializable]
public class ItemCollection {
    public string Name;
    public Sprite Icon;

    public int Current;
    public int Limit = 999;
    public event System.Action<int> OnCurrentChanged;
    public void Gain(int amount) {
        Current = Mathf.Min(Current + amount, Limit);
        OnCurrentChanged?.Invoke(Current);
        GameNotify.GainItem(this, Current);
    }
    public bool Spend(int amount) {
        if (Current < amount) return false;
        Current -= amount;
        OnCurrentChanged?.Invoke(Current);
        return true;
    }
}

public sealed class PoolBucket<T> : IPoolBucket where T : Component {
    public readonly Dictionary<string, Object_Pool<T>> Pools = new();
    public readonly List<(Object_Pool<T> pool, T obj)> Active = new();

    public void ReleaseAll() {
        for (int i = Active.Count - 1; i >= 0; i--) {
            var item = Active[i];
            if (item.obj is Ability_Proj proj) proj.OnRelease = null;
            item.pool.Release(item.obj);
        }
        Active.Clear();
    }

    public void Clear() {
        ReleaseAll();
        Pools.Clear();
    }
}

public class Object_Pool<T> where T : Component {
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

    private void Prewarm(int count) {
        for (int i = 0; i < count; i++) {
            var inst = Object.Instantiate(_Prefab, Game_Pool.Instance.PoolRot);
            var comp = inst.GetComponent<T>() ?? inst.AddComponent<T>();
            comp.gameObject.SetActive(false);
            _Pool.Enqueue(comp);
        }
    }

    public T Get(Transform parent = null) {
        return Get(Vector3.zero, Quaternion.identity, parent, false);
    }

    public T Get(Vector3 pos, Quaternion rot, Transform parent = null, bool applyTransform = true) {
        T obj = _Pool.Count > 0 ? _Pool.Dequeue() : CreateNew();

        obj.transform.SetParent(parent, false);
        if (applyTransform) {
            obj.transform.SetLocalPositionAndRotation(pos, rot);
        }

        // Aktifkan SETELAH posisi diatur agar TrailRenderer/Collider aman
        obj.gameObject.SetActive(true);

        _ActiveCount++;
        _PeakUsage = Mathf.Max(_PeakUsage, _ActiveCount);
        return obj;
    }

    private T CreateNew() {
        GameObject inst = Object.Instantiate(_Prefab);
        return inst.GetComponent<T>() ?? inst.AddComponent<T>();
    }

    public void Release(T obj) {
        // Cegah double-release jika objek sudah nonaktif
        if (obj == null || !obj.gameObject.activeSelf) return;

        obj.gameObject.SetActive(false);
        obj.transform.SetParent(Game_Pool.Instance.PoolRot, false);
        _ActiveCount = Mathf.Max(0, _ActiveCount - 1);

        if (_Pool.Count < _MaxSize) {
            _Pool.Enqueue(obj);
        }
        else {
            Object.Destroy(obj.gameObject);
        }
    }
}
