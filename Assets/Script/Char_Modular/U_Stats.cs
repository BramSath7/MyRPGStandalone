using System.Collections.Generic;
[System.Serializable]
public class Unit_Stat {
    public Dictionary<string, GameStat> Stats = new();
    private readonly Dictionary<string, int> _statRefCounts = new();
    private readonly Dictionary<string, int> _pointRefCounts = new();
    public event System.Action<string, GameStat> OnStatAdded;
    public event System.Action<string> OnStatRemoved;
    public event System.Action OnDerivedRecalc;
    public BaseStat Base;
    private BaseStat JobMulti;
    public void InitBase(BaseStat savedBase, JobType type = JobType.None) {
        Base = savedBase;
        JobMulti = type.GetStat();
        SyncBase();
        RecalculateDerived();
        Get<GamePoint>("Health")?.Reset();
        Get<GamePoint>("Stamina")?.Reset();
        SyncZeroPoint("Shield", 9999f);
        SyncZeroPoint("Block", 99f);
    }
    public void SyncBase() {
        SyncStat("Str", () => new GameStat(Base.STR) { BaseMulti = JobMulti?.STR ?? 1f });
        SyncStat("Int", () => new GameStat(Base.INT) { BaseMulti = JobMulti?.INT ?? 1f });
        SyncStat("Agi", () => new GameStat(Base.Agi) { BaseMulti = JobMulti?.Agi ?? 1f });
        SyncStat("Vit", () => new GameStat(Base.Vit) { BaseMulti = JobMulti?.Vit ?? 1f });

        SyncStat("Health", () => new GamePoint(0f));
        SyncStat("Stamina", () => new GamePoint(0f));
        SyncStat("Attack", () => new GameStat(0f));
        SyncStat("Speed", () => new GameStat(0f));
    }

    public void RecalculateDerived() {
        float str = GetValue("Str");
        float intel = GetValue("Int");
        float agi = GetValue("Agi");
        float vit = GetValue("Vit");

        UpdateDerivedBase("Health", (str * 10f) + (vit * 15f));
        UpdateDerivedBase("Stamina", (agi * 1.2f) + (vit * 1.1f));
        UpdateDerivedBase("Attack", (str * 1.1f) + (intel * 1.1f));
        UpdateDerivedBase("Speed", 5f + (agi * 0.2f));
        OnDerivedRecalc?.Invoke();
    }

    public void UpdateBaseJob(BaseStat savedBase, BaseStat jobMulti = null) {
        SetPrimary("Str", savedBase.STR, jobMulti?.STR ?? 1f);
        SetPrimary("Int", savedBase.INT, jobMulti?.INT ?? 1f);
        SetPrimary("Agi", savedBase.Agi, jobMulti?.Agi ?? 1f);
        SetPrimary("Vit", savedBase.Vit, jobMulti?.Vit ?? 1f);
        RecalculateDerived();
    }

    private void UpdateDerivedBase(string key, float newBaseFlat)
    {
        var stat = Get(key);
        if (stat == null) return;
        stat.BaseFlat = newBaseFlat;
        stat.Refresh();
    }

    private void SetPrimary(string key, float baseFlat, float baseMulti)
    {
        var stat = Get(key);
        if (stat == null) return;
        stat.BaseFlat = baseFlat;
        stat.BaseMulti = baseMulti;
        stat.Refresh();
    }
    //
    public void AddMod(string key, PointModifier mod)
    {
        var stat = Get(key);
        if (stat == null) return;
        stat.AddModifier(mod);
        if (IsPrimary(key)) RecalculateDerived();
    }

    public void AddMod(StatModifier mod)
    {
        if (mod == null || string.IsNullOrEmpty(mod.SourceID)) return;
        AddMod(mod.SourceID, mod);
    }

    public void RemoveMod(string key, string id)
    {
        var stat = Get(key);
        if (stat == null) return;
        stat.RemoveModifier(id);
        if (IsPrimary(key)) RecalculateDerived();
    }

    public void RemoveAllModsByID(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        bool primaryChanged = false;

        foreach (var kvp in Stats)
        {
            if (kvp.Value == null) continue;
            kvp.Value.RemoveModifier(id);
            if (IsPrimary(kvp.Key)) primaryChanged = true;
        }

        if (primaryChanged) RecalculateDerived();
    }
    private void SyncZeroPoint(string key, float maxCapacity) {
        if (!Has(key)) {
            var pt = new GamePoint(maxCapacity);
            pt.Cleanse(); // Current = 0, tapi CurrentTotal = maxCapacity
            Stats[key] = pt;
        }
    }
    //
    public GameStat RegisterStat(string key, float baseFlat = 0f, float baseMulti = 1f)
    {
        if (string.IsNullOrEmpty(key)) return null;

        if (!_statRefCounts.ContainsKey(key))
            _statRefCounts[key] = 0;
        _statRefCounts[key]++;

        if (!Has(key))
        {
            var stat = new GameStat(baseFlat) { BaseMulti = baseMulti };
            Stats[key] = stat;
            OnStatAdded?.Invoke(key, stat);
        }

        return Get(key);
    }
    public void UnregisterStat(string key)
    {
        if (string.IsNullOrEmpty(key) || !_statRefCounts.ContainsKey(key)) return;

        _statRefCounts[key]--;
        if (_statRefCounts[key] <= 0)
        {
            _statRefCounts.Remove(key);
            Stats.Remove(key);
            OnStatRemoved?.Invoke(key);
        }
    }
    public GamePoint RegisterPoint(string key, float maxCapacity, bool startFull = false, float min = 0f) {
        if (string.IsNullOrEmpty(key)) return null;

        if (!_pointRefCounts.ContainsKey(key))
            _pointRefCounts[key] = 0;
        _pointRefCounts[key]++;

        if (!Has(key)) {
            var pt = new GamePoint(maxCapacity, min);
            if (!startFull) pt.Cleanse();
            Stats[key] = pt;
            OnStatAdded?.Invoke(key, pt);
        }

        return Get<GamePoint>(key);
    }
    public void UnregisterPoint(string key) {
        if (string.IsNullOrEmpty(key) || !_pointRefCounts.ContainsKey(key)) return;

        _pointRefCounts[key]--;
        if (_pointRefCounts[key] <= 0) {
            _pointRefCounts.Remove(key);
            Stats.Remove(key);
            OnStatRemoved?.Invoke(key);
        }
    }
    //
    private bool IsPrimary(string key) => key == "Str" || key == "Int" || key == "Agi" || key == "Vit";
    private void SyncStat(string key, System.Func<GameStat> factory) {
        if (!Has(key)) Stats[key] = factory();
    }
    public void Add<T>(string key) where T : GameStat, new() => Stats[key] = new T();
    public void Add(GameStat refStat, string key) => Stats[key] = refStat;
    public void Remove(string key) => Stats.Remove(key);
    public bool Has(string key) => Stats.ContainsKey(key) && Stats[key] != null;
    public GameStat Get(string key) => Stats.TryGetValue(key, out var stat) ? stat : null;
    public float GetValue(string key) => Get(key)?.Value ?? 0f;
    public T Get<T>(string key) where T : GameStat => Get(key) as T;

    public void Update(float dt)
    {
        foreach (var s in Stats.Values)
        {
            if (s is GamePoint p)
            {
                p.Tick(dt);
            }
        }
    }
}

// Base Multi
[System.Serializable]
public class BaseStat {
    public float STR, INT, Agi, Vit = 1f;
    public BaseStat() { }
    public BaseStat(float str, float intelegence, float agility, float vitality) {
        STR = str;
        INT = intelegence;
        Agi = agility;
        Vit = vitality;
    }
}
// equip 
// ammo = new gamepoint(maxAmmo) 
// ammo.setcurrent(savedcurrentammo)
// unitstat.stats["ammo"] = ammo
//      fire
//      var ammo = unitstat.get<gamepoint>("ammo):
//      if (ammo != null && ammo.hasvalue(1f))
//          ammo.decay(1f);


// rage 
// rage = new gamepoint(100f)
// rage.cleanse()
// unitstat.stats["rage] = rage
//      dealdmg
//      var rage = unitstat.get<gamepoint>("Rage');
//      rage?.regen(15f);

// OnBaseStat => calc X
// baseX
// GamePoint X
// Xx = stat.getvalue("X");
// X.baseflat = baseX + (Xx * f);
// x.refresh 