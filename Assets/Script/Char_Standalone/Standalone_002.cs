using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ChainLord : Unit {
    public Unit_Chain Chain;
    // Basic Variant
    public Ability Basic_FromSkill, Skill_FromBasic, Spell_FromBasic, Ult_FromBasic;
    public Ability Basic_Finisher;
    public Ability Skill_FromSpell, Skill_FromUlt;
    public Ability Spell_Burst, Ult_Apex;
    public override void OnInstance(int level = 1) {
        Name = "002_ChainMaster";
        LevelProgress = new Level() { CurrentLevel = level };
        Chain = new Unit_Chain(this, 3f);
        Chain.Link(source: Basic, nextSkill: Skill_FromBasic, nextSpell: Spell_FromBasic, nextUltimate: Ult_FromBasic);
        Chain.Link(source: Skill_FromBasic, Basic_Finisher);
        Chain.Link(source: Ult_FromBasic, nextSkill: Skill_FromUlt);

        Chain.Link(source: Skill, Basic_FromSkill);
        Chain.Link(source: Basic_FromSkill, nextSpell: Spell_Burst, nextUltimate: Ult_Apex);

        Chain.Link(source: Spell, nextSkill: Skill_FromUlt);

    }
    public override void OnCombatStart() {

    }
    public override void OnCombatEnd()
    {

    }
}