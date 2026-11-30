using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Unit {
    public string Name;
    public Level LevelProgress = new();
    [Header("Stats")]
    public GamePoint Health;
    public GamePoint Energy;
    public GameStat Attack;
    //
    public Unit_Buff Buff = new();
    //
    [Header("Abilities")]
    public Ability Basic;
    public Ability Skill;
    public Ability Spell;
    public Ability Ultimate;
    public Ability OverrideBasic;
    public Ability OverrideSkill;
    public Ability OverrideSpell;
    public Ability OverrideUltimate;
    //
    public Ability CurrentBasic => OverrideBasic != null ? OverrideBasic : Basic;
    public Ability CurrentSkill => OverrideSkill != null ? OverrideSkill : Skill;
    public Ability CurrentSpell => OverrideSpell != null ? OverrideSpell : Spell;
    public Ability CurrentUltimate => OverrideUltimate != null ? OverrideUltimate : Ultimate;
    public event System.Action OnAbilityChanged;
    //
    public bool IsInitialized;
    public bool IsPlayer;
    public bool IsAlive => !Health.IsEmpty;
    public bool IsAI;
    public bool CanMove => 
        (CurrentState == CharState.Idle || 
        CurrentState == CharState.Moving)
        && !IsImobilized;
    public bool IsImobilized = false;
    // Object
    public Object_Character LoadedUnit;
    public Vector2 CurrentPos;
    public Vector2 CurrentDir;
    public CharState CurrentState = CharState.Idle;
    //
    public virtual void OnInstance(int level = 1) { }
    public virtual void OnCombatStart() { IsInitialized = true; }
    public virtual void OnCombatEnd() { IsInitialized = false; }
    public void Update(float dt) {
        if (!IsInitialized) return;
        Health.Tick(dt);
        Energy.Tick(dt);
        //
        Buff.Update(dt);
        //
        Basic.Update(dt);
        Skill.Update(dt); 
        Spell.Update(dt); 
        Ultimate.Update(dt);
    }
    //
    public event System.Action<Context_Damage> OnHitCTX;
    public void CalcDamage(IDamageable target, float amount, DamageType type, string source, bool OnHitProc = false) {
        target.ApplyDamage(amount); // Main Dmg
        // proc ? 
        if (!OnHitProc) {
            var ctx = new Context_Damage {
                Attacker = this,
                Target = target,
                BaseDamage = amount,
                Type = type,
                Source = source,
                Additional = OnHitProc
            };
            OnHitCTX?.Invoke(ctx);
        }
    }
    //
    public void SetSkill(Ability overrideBasic = null,Ability overrideSkill = null, Ability overrideSpell = null, Ability overrideUlt = null) {
        if (overrideBasic != null) OverrideBasic = overrideBasic;
        if (overrideSkill != null) OverrideSkill = overrideSkill;
        if (overrideSpell != null) OverrideSpell = overrideSpell;
        if (overrideUlt != null) OverrideUltimate = overrideUlt;
        OnAbilityChanged?.Invoke();
    }
    public void NotifyAbilityChanged() => OnAbilityChanged?.Invoke();
}
//
[System.Serializable]
public class Unit_Status {
    public CharState CurrentState;
    public ControllState CurrentCC;
    public bool CanMove() {
        
        return true;
    }
    public void SetCC(ControllState newState) {
        CurrentCC = newState;
    }
}
//
public enum CharState { 
    Idle, Moving, Died, 
    Casting
}
public enum ControllState {
    None, Imobilized, 
}
//
public enum AbilityState {
    None,
    Casting,
    Charging,
    Active,
    Cooldown
}
public enum Rarity {
    Common, Rare, Unique, Epic, Legend, Myth
}
