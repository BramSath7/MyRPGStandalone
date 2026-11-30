using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Unit_Ability {
    public Ability Basic;
    public Ability Skill;
    public Ability Spell;
    public Ability Ultimate;
    //
    public Ability OverrideBasic;
    public Ability OverrideSkill;
    public Ability OverrideSpell;
    public Ability OverrideUltimate;
    //
    public Ability CurrentBasic => OverrideBasic != null ? OverrideBasic : Basic;
    public Ability CurrentSkill => OverrideSkill != null ? OverrideSkill : Skill;
    public Ability CurrentSpell => OverrideSpell != null ? OverrideSpell : Spell;
    public Ability CurrentUltimate => OverrideUltimate != null ? OverrideUltimate : Ultimate;
    public List<Ability> abilities;
    public event System.Action OnChanged;
    public void SetSkill(Ability overrideBasic = null, Ability overrideSkill = null, Ability overrideSpell = null, Ability overrideUlt = null) {
        if (overrideBasic != null) OverrideBasic = overrideBasic;
        if (overrideSkill != null) OverrideSkill = overrideSkill;
        if (overrideSpell != null) OverrideSpell = overrideSpell;
        if (overrideUlt != null) OverrideUltimate = overrideUlt;
        OnChanged?.Invoke();
    }
}