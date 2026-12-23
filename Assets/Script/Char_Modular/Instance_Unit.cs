using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Unit {
    public string Name;
    public Level LevelProgress = new();
    public ElementType Element;
    public JobType Job;
    public Unit_Module Module = new();
    public Unit_Stat Stats = new();
    public Unit_Status Status = new();
    public Unit_Buff Buff = new();
    public Unit_Ability Abilities;
    public Unit_Chain Chain;
    public bool InCombat;
    public bool IsPlayer;
    public bool IsAlive => !Stats.Get<GamePoint>("Health").IsEmpty;
    public bool IsAI;
    public bool CanMove => Status.CanMove() && !IsImobilized;
    public bool IsImobilized = false;
    // Object
    public Object_Character LoadedUnit;
    public Vector2 CurrentPos;
    public Vector2 CurrentDir;
    public CharState CurrentState = CharState.Idle;
    public event System.Action OnStart;
    public event System.Action OnEnd;
    public Unit() {
        Abilities = new(this);
        Chain = new(this);
        Module = new(this);
    }
    public virtual void OnCombatStart() {
        OnStart?.Invoke();
        Module?.NotifyCombatStart();
        InCombat = true;
        LoadedUnit?.OnCombatStart();
    }
    public virtual void OnCombatEnd() {
        OnEnd?.Invoke();
        Module?.NotifyCombatEnd();
        LoadedUnit?.OnCombatEnd();
        InCombat = false;     
    }
    public void Update(float dt) {
        if (!InCombat) return;
        Stats?.Update(dt);
        Buff?.Update(dt);
        Abilities?.Update(dt);
    }
    //
    public Context_Damage CalcDmg(Context_Damage primary) {
        if (primary  == null || primary.Target == null) return null;
        if (primary.Attacker == null) primary.Attacker = this;
        return primary.Target.HandleDamage(primary);
    }
    public Unit_Saved Save() {
        var saved = new Unit_Saved();
        saved.Name = Name;
        saved.Job = Job;
        saved.Level = LevelProgress.CurrentLevel;
        saved.Element = Element;
        saved.Exp = LevelProgress.CurrentExp;
        foreach(var a in Abilities.GetAllAbilities()) {
            var v = new IDValue() { 
                ID = a.Data.ID,
                Value = a.level.CurrentLevel
            };
            saved.Abilities.Add(v);
        }
        return saved;
    }
    public void Load(Unit_Saved save) {
        Name = save.Name;
        Element = save.Element;
        Job = save.Job;
        LevelProgress.SetLevel(save.Level);
        LevelProgress.AddExp(save.Exp);
        foreach (var a in save.Abilities) {
            Abilities.AddAbility(a.ID, save);
            Abilities.GetAbility(a.ID).level.SetLevel(a.Value);
        }
    }
    public void New() {

    }
}

[System.Serializable]
public class Unit_Saved {
    public string Name;
    public ElementType Element;
    public JobType Job;
    public List<IDValue> Abilities = new();
    public int Level;
    public float Exp;
}