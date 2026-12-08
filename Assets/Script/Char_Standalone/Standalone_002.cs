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
    private string LastMeeleAbilityID;
    public override void OnInstance(int level = 1) {
        Name = "002_ChainMaster";
        LevelProgress = new Level() { CurrentLevel = level };
        Chain = new Unit_Chain(this, 3f);

        // Jalur 1: Dimulai dari Basic Attack
        Chain.Link(Abilities.Basic.Data.ID, "BasicRelease",
            nextSkill: Skill_FromBasic,
            nextSpell: Spell_FromBasic,
            nextUltimate: Ult_FromBasic);

        Chain.Link(Skill_FromBasic.Data.ID, "SkillRelease",
            nextBasic: Basic_Finisher);

        Chain.Link(Ult_FromBasic.Data.ID, "UltRelease",
            nextSkill: Skill_FromUlt);

        // Jalur 2: Dimulai dari Skill
        Chain.Link(Abilities.Skill.Data.ID, "SkillRelease",
            nextBasic: Basic_FromSkill);
        Chain.Link(Basic_FromSkill.Data.ID, "BasicRelease",
            nextSpell: Spell_Burst,
            nextUltimate: Ult_Apex);

        // Jalur 3: Dimulai dari Spell
        Chain.Link(Abilities.Spell.Data.ID, "SpellRelease",
            nextSkill: Skill_FromSpell); // Catatan: Di kode awal Anda tertulis Skill_FromUlt, sesuaikan jika memang Skill_FromSpell
    }

    public override void OnCombatStart() {
        // Opsional: Pastikan kombo bersih saat pertarungan dimulai
        Chain?.Reset();
    }

    public override void OnCombatEnd() {
        // Bersihkan sisa override skill saat pertarungan selesai
        Chain?.Reset();
    }
    private void OnXReleased(Ability ability) {
        LastMeeleAbilityID = ability.Data.ID;
        Chain.TriggerSignal("AbilityRelease", ability.Data.ID);
    }
    private void OnBasicMeeleHit(Collider2D other) {
        Chain.TriggerSignal("MeeleHitbox", LastMeeleAbilityID);
    }
}
// chainlord.chain.triggersinyal