using System.Collections.Generic;
using UnityEngine;

//
[System.Serializable]
public class Ability_Aim
{
    [Header("Range && Targeting")]
    public float MinRange;
    public float MaxRange;
    public bool LockTarget;
    public float TargetingRadius = 1f;
    [Header("Behaviour")]
    public bool Enabled => MaxRange > 0f;
    public bool AimOnly;
    public bool ResetOnRelease = true;
    //
    public bool HideAimOnCast = false;
    public bool HideAimOnRelease = false;
    public bool HideAimOnEnd = true;
    [Header("Ref")]
    public Obj_Aim Handle;
    [System.NonSerialized] public Vector2 ScreenDelta;
    public event System.Action<Vector2> OnDrag;
    public Vector2 GetDirection(Vector2 fallbackDir)
    {
        return Enabled && Handle != null ? Handle.LockedDir : fallbackDir;
    }
    public void Begin()
    {
        if (!Enabled || Handle == null) return;
        if (ResetOnRelease)
        {
            ScreenDelta = Vector2.zero;
            Handle.ResetAIM();
        }
        Handle.SetVisible(true);
        Handle.LockTarget = LockTarget;
    }
    public void UpdateDrag(Vector2 delta, bool isHolding)
    {
        if (!Enabled || !isHolding) return;
        ScreenDelta = delta;
        Handle?.UpdateAIM(delta, MinRange, MaxRange, TargetingRadius);
        if (isHolding) { OnDrag?.Invoke(delta); }
    }
    public void End(bool forceReset = false)
    {
        if (ResetOnRelease || forceReset)
        {
            ScreenDelta = Vector2.zero;
            Handle?.ResetAIM();
        }
        if (Handle != null)
        {
            Handle.LockTarget = false;
            Handle.SetVisible(false);
        }
    }
}
//

[System.Serializable]
public class Ability_Object {
    private readonly Dictionary<string, Object_Pool<Ability_Proj>> _projPools = new();
    private readonly Dictionary<string, Object_Pool<S_Obj_Armanent>> _armPools = new();
    private readonly Dictionary<string, Object_Pool<S_Obj_Mob>> _partnerPools = new();
    //
    private readonly List<(Object_Pool<Ability_Proj> pool, Ability_Proj obj)> _activeProjs = new();
    private readonly List<(Object_Pool<S_Obj_Armanent> pool, S_Obj_Armanent obj)> _activeArms = new();
    private readonly List<(Object_Pool<S_Obj_Mob> pool, S_Obj_Mob obj)> _activePartners = new();

    // --- 1. PROJECTILE ---
    public void RegisterProj(string key, GameObject prefab, int init = 5, int limit = 30) {
        if (_projPools.ContainsKey(key) || prefab == null) return;
        Game_Pool.Instance.RegisterPool<Ability_Proj>(prefab, init, limit);
        _projPools[key] = Game_Pool.Instance.GetPool<Ability_Proj>(prefab);
    }
    public Ability_Proj GetActiveProj(int index = 0) =>
        (index >= 0 && index < _activeProjs.Count) ? _activeProjs[index].obj : null;
    // Di dalam Ability_Object.cs:
    public Ability_Proj SpawnProj(string key, Vector3 pos, Quaternion rot, Transform parent = null) {
        if (!_projPools.TryGetValue(key, out var pool)) return null;
        var obj = pool.Get(pos, rot, parent, true);
        _activeProjs.Add((pool, obj));

        obj.OnRelease = (p) => {
            pool.Release(p);
            _activeProjs.RemoveAll(x => x.obj == p);
        };

        return obj;
    }

    public void ReleaseProj(Ability_Proj obj) {
        if (obj == null) return;
        int idx = _activeProjs.FindIndex(x => x.obj == obj);
        if (idx != -1) {
            obj.OnRelease = null; // Cegah pemanggilan ganda saat pool.Release() men-disable objek
            _activeProjs[idx].pool.Release(obj);
            _activeProjs.RemoveAt(idx);
        }
    }
    // Tambahkan di dalam class Ability_Object:
    public void ReleaseAllProjs() {
        for (int i = _activeProjs.Count - 1; i >= 0; i--) {
            _activeProjs[i].pool.Release(_activeProjs[i].obj);
        }
        _activeProjs.Clear();
    }

    // --- 2. ARMAMENT ---
    public void RegisterArmament(string key, GameObject prefab, int init = 2, int limit = 10) {
        if (_armPools.ContainsKey(key) || prefab == null) return;
        Game_Pool.Instance.RegisterPool<S_Obj_Armanent>(prefab, init, limit);
        _armPools[key] = Game_Pool.Instance.GetPool<S_Obj_Armanent>(prefab);
    }
    public S_Obj_Armanent SpawnArmament(string key, Vector3 pos, Quaternion rot, Transform parent = null) {
        if (!_armPools.TryGetValue(key, out var pool)) return null;
        var obj = pool.Get(pos, rot, parent, true);
        _activeArms.Add((pool, obj));
        return obj;
    }
    public void ReleaseArmament(string key, S_Obj_Armanent obj) {
        if (obj == null) return;
        if (_armPools.TryGetValue(key, out var pool))
        {
            pool.Release(obj);
            _activeArms.RemoveAll(x => x.obj == obj);
        }
    }

    // --- 3. PARTNER / MOB ---
    public void RegisterPartner(string key, GameObject prefab, int init = 1, int limit = 5) {
        if (_partnerPools.ContainsKey(key) || prefab == null) return;
        Game_Pool.Instance.RegisterPool<S_Obj_Mob>(prefab, init, limit);
        _partnerPools[key] = Game_Pool.Instance.GetPool<S_Obj_Mob>(prefab);
    }

    public S_Obj_Mob SpawnPartner(string key, Vector3 pos, Quaternion rot, Transform parent = null) {
        if (!_partnerPools.TryGetValue(key, out var pool)) return null;
        var obj = pool.Get(pos, rot, parent, true);
        _activePartners.Add((pool, obj));
        return obj;
    }

    public void ReleasePartner(string key, S_Obj_Mob obj) {
        if (obj == null) return;
        if (_partnerPools.TryGetValue(key, out var pool))
        {
            pool.Release(obj);
            _activePartners.RemoveAll(x => x.obj == obj);
        }
    }
    // --- 1. GET POOL (Untuk akses langsung ke pool, misal cek ActiveCount atau PeakUsage) ---
    public Object_Pool<Ability_Proj> GetProjPool(string key) =>
        _projPools.TryGetValue(key, out var pool) ? pool : null;

    public Object_Pool<S_Obj_Armanent> GetArmamentPool(string key) =>
        _armPools.TryGetValue(key, out var pool) ? pool : null;

    public Object_Pool<S_Obj_Mob> GetPartnerPool(string key) =>
        _partnerPools.TryGetValue(key, out var pool) ? pool : null;

    // --- 2. GET ACTIVE OBJECTS (Untuk memanipulasi objek yang sedang aktif di arena) ---
    // Contoh: Mengambil partner/summon pertama yang sedang aktif milik ability ini
    public S_Obj_Mob GetActivePartner(int index = 0) =>
        (index >= 0 && index < _activePartners.Count) ? _activePartners[index].obj : null;

    public S_Obj_Armanent GetActiveArmament(int index = 0) =>
        (index >= 0 && index < _activeArms.Count) ? _activeArms[index].obj : null;


    // Mengambil semua objek aktif dalam bentuk IEnumerable (aman dari modifikasi luar)
    public IEnumerable<S_Obj_Mob> GetAllActivePartners()
    {
        for (int i = 0; i < _activePartners.Count; i++) yield return _activePartners[i].obj;
    }

    public IEnumerable<S_Obj_Armanent> GetAllActiveArmaments()
    {
        for (int i = 0; i < _activeArms.Count; i++) yield return _activeArms[i].obj;
    }
    public IEnumerable<Ability_Proj> GetAllActiveProjs()
    {
        for (int i = 0; i < _activeProjs.Count; i++) yield return _activeProjs[i].obj;
    }
    // --- CLEANUP ---
    // Panggil di OnCombatEnd: Hanya tarik kembali objek yang di-spawn oleh ability ini
    public void ReleaseAllActive() {
        for (int i = _activeProjs.Count - 1; i >= 0; i--) {
            _activeProjs[i].pool.Release(_activeProjs[i].obj);
        }
        _activeProjs.Clear();

        for (int i = _activeArms.Count - 1; i >= 0; i--) {
            _activeArms[i].pool.Release(_activeArms[i].obj);
        }
        _activeArms.Clear();

        for (int i = _activePartners.Count - 1; i >= 0; i--) {
            _activePartners[i].pool.Release(_activePartners[i].obj);
        }
        _activePartners.Clear();
    }

    // Panggil di OnDetach: Bersihkan referensi lokal (Pool tetap aman di Game_Pool)
    public void UnbindAll() {
        ReleaseAllActive();
        _projPools.Clear();
        _armPools.Clear();
        _partnerPools.Clear();
    }
}

