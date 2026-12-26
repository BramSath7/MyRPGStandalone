using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Adventurer : Unit {
    public Adventurer() {
        Name = "LoserLord";
        Stats.InitBase(new BaseStat(15,9,6,8));
        Abilities.AddAbility("001_Slash", "Database");
        Abilities.AddAbility("001_throwbomb", "Database");
        Abilities.NotifyChanged();
    }
    public override void OnCombatStart() {
        Abilities.InitBaseAbilities();
        base.OnCombatStart();
    }
    public override void OnCombatEnd() {
        base.OnCombatEnd();
    }
}
