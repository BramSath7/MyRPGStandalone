using System;
using System.Collections.Generic;
using UnityEngine;
[System.Serializable]
public class Ability_Aim {
    [Header("Shape & Targeting")]
    public Aim_Config ShapeConfig = new();
    public bool LockTarget = true;

    [Header("Behaviour")]
    public bool Enabled => ShapeConfig != null && ShapeConfig.AIM.Shape != AreaShape.None;
    public bool AimOnly;
    public bool ResetOnRelease = true;

    [Header("Visibility")]
    public bool HideAimOnCast = false;
    public bool HideAimOnRelease = false;
    public bool HideAimOnEnd = true;

    [Header("Ref")]
    [System.NonSerialized] public Obj_Aim Handle;
    [System.NonSerialized] public Vector2 ScreenDelta;
    public event System.Action<Vector2> OnDrag;

    public Vector2 GetDirection(Vector2 fallbackDir)
        => Enabled && Handle != null ? Handle.LockedDir : fallbackDir;

    public Vector2 GetTargetPos(Vector2 fallbackPos)
        => Enabled && Handle != null ? Handle.TargetPos : fallbackPos;

    public ITargetable GetLockedTarget()
        => Enabled && Handle != null ? Handle.LockedTarget : null;

    public void Bind(Obj_Aim objAim, Unit owner)
    {
        Handle = objAim;
        if (Handle != null)
        {
            Handle.Binding(owner, ShapeConfig);
            Handle.LockTarget = LockTarget;
        }
    }

    public void Begin()
    {
        if (!Enabled || Handle == null) return;
        if (ResetOnRelease)
        {
            ScreenDelta = Vector2.zero;
            Handle.ResetAIM();
        }
        Handle.LockTarget = LockTarget;
        Handle.SetVisible(true);
    }

    public void UpdateDrag(Vector2 delta, bool isHolding)
    {
        if (!Enabled || !isHolding) return;
        ScreenDelta = delta;
        Handle?.UpdateAIM(delta);
        OnDrag?.Invoke(delta);
    }

    public void End(bool forceReset = false)
    {
        if (ResetOnRelease || forceReset)
        {
            ScreenDelta = Vector2.zero;
            Handle?.ResetAIM();
            if (Handle != null) Handle.LockTarget = false;
        }
        if (Handle != null && HideAimOnEnd)
        {
            Handle.SetVisible(false);
        }
    }
    public void RefreshObjAim()
    {
        if (Handle == null) return;
        Handle.Config = ShapeConfig;
        Handle.LockTarget = LockTarget;
        Handle.ApplyShapeVisuals(); // Atau panggil ApplyShapeTransform pada AimVisual & Handle
    }
}

[System.Serializable]
public class Ability_Object {
    private readonly Dictionary<Type, IPoolBucket> _buckets = new();
    private PoolBucket<T> GetOrCreateBucket<T>() where T : Component {
        var type = typeof(T);
        if (!_buckets.TryGetValue(type, out var raw)) {
            var created = new PoolBucket<T>();
            _buckets[type] = created;
            return created;
        }
        return (PoolBucket<T>)raw;
    }

    // --- GENERIC API ---
    public void TryRegister<T>(string key, string catalogId, int init = 5, int limit = 30) where T : Component {
        if (string.IsNullOrEmpty(catalogId)) return;
        var bucket = GetOrCreateBucket<T>();
        if (bucket.Pools.ContainsKey(key)) return;
        var prefab = GameCatalog.Instance.GetAsset<GameObject>(catalogId);
        Register<T>(key, prefab, init, limit);
    }
    public void Register<T>(string key, GameObject prefab, int init = 5, int limit = 30) where T : Component {
        if (prefab == null) return;
        var bucket = GetOrCreateBucket<T>();
        if (bucket.Pools.ContainsKey(key)) return;
        Game_Pool.Instance.RegisterPool<T>(prefab, init, limit);
        bucket.Pools[key] = Game_Pool.Instance.GetPool<T>(prefab);
    }

    public T Spawn<T>(string key, Vector3 pos, Quaternion rot, Transform parent = null) where T : Component {
        var bucket = GetOrCreateBucket<T>();
        if (!bucket.Pools.TryGetValue(key, out var pool)) return null;

        var obj = pool.Get(pos, rot, parent, true);
        bucket.Active.Add((pool, obj));

        if (obj is Ability_Proj proj) {
            proj.OnRelease = (p) => {
                p.OnRelease = null;
                pool.Release(p as T);
                bucket.Active.RemoveAll(x => ReferenceEquals(x.obj, p));
            };
        }
        if (obj is S_Obj_Mob mob) {
            mob.OnRelease = (m) => {
                m.OnRelease = null;
                pool.Release(m as T);
                bucket.Active.RemoveAll(x => ReferenceEquals(x.obj, m));
            };
        }
        return obj;
    }

    public void Release<T>(T obj) where T : Component {
        if (obj == null) return;
        var bucket = GetOrCreateBucket<T>();
        int idx = bucket.Active.FindIndex(x => ReferenceEquals(x.obj, obj));
        if (idx == -1) return;

        if (obj is Ability_Proj proj) proj.OnRelease = null;
        bucket.Active[idx].pool.Release(obj);
        bucket.Active.RemoveAt(idx);
    }

    public Object_Pool<T> GetPool<T>(string key) where T : Component =>
        GetOrCreateBucket<T>().Pools.TryGetValue(key, out var pool) ? pool : null;

    public T GetActive<T>(int index = 0) where T : Component {
        var active = GetOrCreateBucket<T>().Active;
        return (index >= 0 && index < active.Count) ? active[index].obj : null;
    }

    public IEnumerable<T> GetAllActive<T>() where T : Component {
        var active = GetOrCreateBucket<T>().Active;
        for (int i = 0; i < active.Count; i++) yield return active[i].obj;
    }

    // --- WRAPPER KOMPATIBILITAS LAMA ---
    public void TryRegisterProj(string key, string catalogId, int init = 5, int limit = 30)
        => TryRegister<Ability_Proj>(key, catalogId, init, limit);
    public Ability_Proj SpawnProj(string key, Vector3 pos, Quaternion rot, Transform parent = null)
        => Spawn<Ability_Proj>(key, pos, rot, parent);
    //
    public void TryRegisterArmament(string key, string catalogId, int init = 2, int limit = 10)
        => TryRegister<S_Obj_Armanent>(key, catalogId, init, limit);
    public S_Obj_Armanent SpawnArmament(string key, Vector3 pos, Quaternion rot, Transform parent = null)
        => Spawn<S_Obj_Armanent>(key, pos, rot, parent);
    //
    public void TryRegisterPartner(string key, string catalogId, int init = 1, int limit = 5)
        => TryRegister<S_Obj_Mob>(key, catalogId, init, limit);
    public S_Obj_Mob SpawnPartner(string key, Vector3 pos, Quaternion rot, Transform parent = null)
        => Spawn<S_Obj_Mob>(key, pos, rot, parent);
    //

    // --- CLEANUP ---
    public void ReleaseAllActive() {
        foreach (var bucket in _buckets.Values) bucket.ReleaseAll();
    }

    public void UnbindAll() {
        foreach (var bucket in _buckets.Values) bucket.Clear();
        _buckets.Clear();
    }
}



