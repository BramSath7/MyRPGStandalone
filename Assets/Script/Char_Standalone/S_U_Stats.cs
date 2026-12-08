using System.Collections.Generic;

[System.Serializable]
public class Unit_Stat {
    public Dictionary<string, GameStat> Stats = new();
    public event System.Action OnDerivedRecalc;
    public void InitBase(BaseStat savedBase, BaseStat jobMulti = null) {
        SyncStat("Str", () => new GameStat(savedBase.STR) { BaseMulti = jobMulti.STR });
        SyncStat("Int", () => new GameStat(savedBase.INT) { BaseMulti = jobMulti.INT });
        SyncStat("Agi", () => new GameStat(savedBase.Agi) { BaseMulti = jobMulti.Agi });
        SyncStat("Vit", () => new GameStat(savedBase.Vit) { BaseMulti = jobMulti.Vit });
        //
        SyncStat("Health", () => new GamePoint(0f));
        SyncStat("Attack", () => new GameStat(0f));
        SyncStat("Speed", () => new GameStat(0f));
        //
        RecalculateDerived();
        Get<GamePoint>("Health")?.Refresh();
    }
    // levelup call
    public void UpdateBaseJob(BaseStat savedBase, BaseStat jobMulti) {
        SetPrimary("Str", savedBase.STR, jobMulti.STR);
        SetPrimary("Int", savedBase.INT, jobMulti.INT);
        SetPrimary("Agi", savedBase.Agi, jobMulti.Agi);
        SetPrimary("Vit", savedBase.Vit, jobMulti.Vit);
        RecalculateDerived();
    }
    private void UpdateDerivedBase(string key, float newBaseFlat) {
        var stat = Get(key);
        if (stat == null) return;
        stat.BaseFlat = newBaseFlat;
        stat.Refresh();
    }
    private void SetPrimary(string key, float baseFlat, float baseMulti) {
        var stat = Get(key);
        if (stat == null) return;
        stat.BaseFlat = baseFlat;
        stat.BaseMulti = baseMulti;
        stat.Refresh();
    }
    // levelup / debuff
    public void RecalculateDerived() {
        float str = GetValue("Str");
        float intel = GetValue("Int");
        float agi = GetValue("Agi");
        float vit = GetValue("Vit");

        UpdateDerivedBase("Health", (str * 1.1f) + (vit * 1.9f));
        UpdateDerivedBase("Attack", (str * 1.1f) + (intel * 1.9f));
        UpdateDerivedBase("Speed", 5f +(agi * 0.2f));
        OnDerivedRecalc?.Invoke();
    }
    public void AddMod(string key, PointModifier mod) {
        var stat = Get(key);
        if (stat == null) return;
        stat.AddModifier(mod);
        if (IsPrimary(key)) { RecalculateDerived(); }
    }
    public void RemoveMod(string key, string id) {
        var stat = Get(key);
        if (stat == null) return;
        stat.RemoveModifier(id);
        if (IsPrimary(key)) { RecalculateDerived(); }
    }
    private bool IsPrimary(string key) => 
        key == "Str" || key == "Int" || 
        key == "Agi" || key == "Vit";
    private void SyncStat(string key, System.Func<GameStat> factory) {
        if (!Has(key)) { Stats[key] = factory(); }
    }
    //
    public void Add<T>(string key) where T : GameStat, new() => Stats[key] = new T();
    public void Add(GameStat refStat, string key) => Stats[key] = refStat;
    public void Remove(string key) => Stats.Remove(key);
    public bool Has(string key) => Stats.ContainsKey(key) && Stats[key] != null;
    public GameStat Get(string key) => Stats.TryGetValue(key, out var stat) ? stat : null;
    public float GetValue(string key) => Get(key)?.Value ?? 0f;
    public T Get<T>(string key) where T : GameStat => Get(key) as T;
    public void Update(float dt) {
        foreach (var s in Stats.Values) {
            if (s is GamePoint p) {
                p.Tick(dt);
            }
        }
    }
}
// Base Multi
[System.Serializable]
public class BaseStat {
    public float STR, INT, Agi, Vit = 1f;
}
public class StickStat {
    public string ID;
    public float Value;
    public bool IsPoint;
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