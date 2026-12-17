using System.Collections.Generic;
using UnityEngine;
[System.Serializable]
public class Damage : EffectConfig {

    public float scale;
    public override void BindEvents(Ability ability, ActionPhase phase, int comboIndex) {
        if (phase == ActionPhase.OnMeleeHit) {

        }
        var lockedTargets = new List<ITargetable>();
        if (phase == ActionPhase.OnChannel) {

        }
        if (phase == ActionPhase.OnRelease) {

        }
    }
}