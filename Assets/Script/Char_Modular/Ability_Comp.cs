using System;
using System.Collections.Generic;
using UnityEngine;
//
[System.Serializable]
public class Ability_Data {
    [Header("Identity")]
    public string ID;
    public string Name;
    [TextArea]
    public string Desc = "TestDesc";
    public Sprite Icon;
    public ActionType CastType;
    public ElementType Element;
    [Header("Timing")]
    public float CastTime = 0f;
    public float Duration = 0f;
    public float Interval  = 0f;
    [Header("Phases")]
    public List<Ability_Phase> Phases = new();
    public bool HasCastTime => CastTime > 0f;
    public bool HasDuration => Duration > 0f;
}
[System.Serializable]
public abstract class Cast_Condition {
    public abstract bool IsValid(Ability ability);
}
[System.Serializable]
public abstract class Ability_Cost {
    public ActionPhase PayPhase = ActionPhase.OnRelease;
    public abstract bool CanPay(Ability ability);
    public abstract void Pay(Ability ability);
    public virtual void BindEvents(Ability ability) {
        if (ability == null) return;
        ability.BindPhase(PayPhase, (ab) => {
            if (CanPay(ab)) { Pay(ab); }
            else {
                if (PayPhase == ActionPhase.OnChannel) { ab.ForceReleaseFromChannel(); }
                else if (PayPhase == ActionPhase.OnActiveInterval) {
                    ab.EndActive();
                }
            }
        }, true);
    }
}
[System.Serializable]
public class Ability_Phase {
    public Sprite Icon;
    public List<Hitbox_Ability> Hitboxes = new();
}
[System.Serializable]
public class Ability_Runtime {
    public bool Holding;
    public bool IsCasting;
    public bool IsActive;
    //
    public float CastTimer;
    public float DurationTimer;
    public float IntervalTimer;
}