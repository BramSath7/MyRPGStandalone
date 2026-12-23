using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Unit/Base")]
public class Module_Lord : ScriptableObject {
    public string Name;
    public BaseStat StatConfig;
    public List<C_A_Data> AbilityConfig;

    public Unit Create() {
        var u = new Unit() {
            Name = Name,
        };
        //
        u.Stats.InitBase(StatConfig);
        //
        foreach (var a in AbilityConfig) {
            switch (a.CastType) {
                case ActionType.Basic:
                    if (u.Abilities.Basic == null)
                        u.Abilities.Basic = a.Create();
                    break;
                case ActionType.Skill:
                    if (u.Abilities.Skill == null)
                        u.Abilities.Skill = a.Create();
                    break;
                case ActionType.Spell:
                    if (u.Abilities.Spell == null)
                        u.Abilities.Spell = a.Create();
                    break;
                case ActionType.Ultimate:
                    if (u.Abilities.Ultimate == null) 
                        u.Abilities.Ultimate = a.Create();
                    break;
            }
        }
        //
        return u;
    }

}
