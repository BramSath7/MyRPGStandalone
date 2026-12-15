using System;
using UnityEngine;

[Serializable]
public class Stat_Module : InstanceModule {
    public string StatKey;
    public float Value;
    public bool IsResources = false;
    public bool IsPercent = true;
    public bool Booster = false;
    [NonSerialized] private bool _createdStat;
    public Stat_Module() { }
    public Stat_Module(string statKey, float value, bool isResources = false, bool isPercent = false,  bool booster = false) {
        StatKey = statKey;
        Value = value;
        IsResources = isResources;
        IsPercent = isPercent;
        Booster = booster;
    }
    protected override void HandleAttach() => ApplyStat();
    protected override void HandleDetach() => RevertStat();
    protected override void HandleCombatStart() => ApplyStat();
    protected override void HandleCombatEnd() => RevertStat();
    //
    private void ApplyStat() {
        if (Owner?.Stats == null || string.IsNullOrEmpty(StatKey)) return;

        if (Booster) {
            if (!Owner.Stats.Has(StatKey)) return;
            var mod = new PointModifier(SourceId, Value, IsPercent);
            Owner.Stats.AddMod(StatKey, mod);
            return;
        }

        _createdStat = !Owner.Stats.Has(StatKey);
        if (_createdStat) {
            if (IsResources) {
                Owner.Stats.Add<GamePoint>(StatKey);
            }
            else {
                Owner.Stats.Add<GameStat>(StatKey);
            }
        }

        var stat = Owner.Stats.Get(StatKey);
        if (stat == null) return;

        stat.BaseFlat = Value;
        stat.Refresh();
    }
    private void RevertStat() {
        if (Owner?.Stats == null || string.IsNullOrEmpty(StatKey)) return;

        if (Booster) {
            Owner.Stats.RemoveMod(StatKey, SourceId);
            return;
        }

        if (_createdStat) {
            Owner.Stats.Remove(StatKey);
            _createdStat = false;
        }
    }
}
