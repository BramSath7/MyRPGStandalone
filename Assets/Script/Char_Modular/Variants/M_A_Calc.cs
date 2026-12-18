using System;
using System.Collections.Generic;
using UnityEngine;
[System.Serializable]
public class LockDamageMob : EffectConfig {
    public SelectType Type;     // Player | Enemy
    public SelectGroup Group;   // Self | Other | All
    public IDValue Key;
    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex) {
        ability.BindPhase(setupPhase, (ab) => {
            if (ab.Combo.Current != setupIndex) return;
            ExecuteDamage(ab);
        }, true);
    }

    private void ExecuteDamage(Ability ability) {
        var owner = ability.Owner;
        if (owner == null) return;

        var targets = owner.GetDamageableTargets(Type, Group);
        if (targets.Count == 0) return;

        float atk = owner.Stats.Get(Key.ID)?.Value ?? 10f;

        foreach (var t in targets) {
            var ctx = new Context_Damage {
                Target= t,
                BaseDamage = atk * Key.Value,
            };
            owner.CalcDmg(ctx);
        }
    }
}

// 
[System.Serializable]
public class LockHealAlly: EffectConfig {
    public SelectType PlayerOrEnemy;
    public SelectGroup Units;
    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex) {
        if (setupPhase == ActionPhase.OnActive) {
            ability.OnActiveStart += (a) => { };
            ability.OnActiveInterval += (a) => { };
            ability.OnActiveEnd += (a) => { };
        }
        if (setupPhase == ActionPhase.OnRelease) {
            ability.OnRelease += (a) => {
                var targets = S_Combat.instance.Player;
            };
        }
    }
}
//
[System.Serializable]
public class LockBuff: EffectConfig {
    //
    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex) {
        switch (setupPhase) {
            case ActionPhase.OnChannel: break;
            case ActionPhase.OnRelease: break;
            case ActionPhase.OnActive: break;
        }
    }
}

