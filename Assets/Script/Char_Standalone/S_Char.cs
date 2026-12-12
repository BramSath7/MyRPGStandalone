using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Unit {
    public string Name;
    public Level LevelProgress = new();
    public ElementType Element;
    public Unit_Module Module = new();
    public Unit_Stat Stats = new();
    public Unit_Status Status = new();
    public Unit_Buff Buff = new();
    public Unit_Ability Abilities;
    public Unit_Chain Chain;
    public bool IsInitialized;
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
    //
    public virtual void OnInstance(int level = 1) { }
    public virtual void OnCombatStart() {
        OnStart?.Invoke();
        Module?.NotifyCombatStart();
        IsInitialized = true; 
    }
    public virtual void OnCombatEnd() {
        OnEnd?.Invoke();
        Module?.NotifyCombatEnd();
        IsInitialized = false;     
    }
    public void Update(float dt) {
        if (!IsInitialized) return;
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
    public Context_Damage CalcDmg(Context_Damage primary, params System.Action<Context_Damage>[] additionals) {
        primary = CalcDmg(primary);
        if (additionals != null && additionals.Length > 0 && !primary.Target.IsDead) {
            for (int i = 0; i < additionals.Length; i++) {
                additionals[i]?.Invoke(primary);
            }
        }
        return primary;
    }

}
public enum Rarity {
    Common, Rare, Unique, Epic, Legend, Myth
}
