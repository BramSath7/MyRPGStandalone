using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Unit_Ability {
    public Ability Basic;
    public Ability Skill;
    public Ability Spell;
    public Ability Ultimate;

    public Ability OverrideBasic;
    public Ability OverrideSkill;
    public Ability OverrideSpell;
    public Ability OverrideUltimate;

    public Ability CurrentBasic => OverrideBasic != null ? OverrideBasic : Basic;
    public Ability CurrentSkill => OverrideSkill != null ? OverrideSkill : Skill;
    public Ability CurrentSpell => OverrideSpell != null ? OverrideSpell : Spell;
    public Ability CurrentUltimate => OverrideUltimate != null ? OverrideUltimate : Ultimate;
    // Extra 
    public List<Ability> abilities;
    public List<Ability> activeSlot;
    public event System.Action OnChanged;

    // PERBAIKAN: Langsung assign (termasuk jika nilainya null) agar Reset() berfungsi
    public void SetSkill(Ability overrideBasic = null, Ability overrideSkill = null, Ability overrideSpell = null, Ability overrideUlt = null) {
        OverrideBasic = overrideBasic;
        OverrideSkill = overrideSkill;
        OverrideSpell = overrideSpell;
        OverrideUltimate = overrideUlt;
        OnChanged?.Invoke();
    }
    public void Update(float dt) {
        Basic?.Update(dt);
        Skill?.Update(dt);
        Spell?.Update(dt);
        Ultimate?.Update(dt);

        OverrideBasic?.Update(dt);
        OverrideSkill?.Update(dt);
        OverrideSpell?.Update(dt);
        OverrideUltimate?.Update(dt);
    }
}
