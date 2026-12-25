using System.Collections.Generic;
using UnityEngine;
// Example
public class ContainerConfig {
    public List<BoundEffect> effects = new();
    public void TriggerPhase(ActionPhase phase) {
        for (int i = 0; i < effects.Count; i++) {
            var item = effects[i];
            if (item.TargetPhase != phase) continue;
            if (item.ComboIndex != -1) continue;
            item.effect.TriggerPhase(phase);
        }
    }
}
public struct BoundEffect
{
    public ActionPhase TargetPhase;
    public int ComboIndex;
    public IEffect effect;
}
public interface IEffect
{
    void TriggerPhase(ActionPhase phase);
}
public interface IAbilityEffect : IEffect
{
    void BindingAbility(Ability ability);
}

public interface IBuffEffect : IEffect
{
    void BindingBuff(Buff_Inst buff);
}
public class config_Proj : IAbilityEffect, IBuffEffect {
    public bool Barrage;
    public string ProjID;
    public string ProjKey;
    public float Speed;
    public int ProjInit;
    public int ProjLimit;
    public void BindingAbility(Ability ability)
    {
        ability.Objs.TryRegisterProj(ProjKey, ProjID, ProjInit, ProjLimit);
    }
    public void BindingBuff(Buff_Inst buff) { }
    public void TriggerPhase(ActionPhase phase)
    {

    }
    private void SpawnProj(Ability ability)
    {
        if (ability.Owner == null) return;
        var proj = ability.Objs.SpawnProj(ProjKey, ability.Owner.CurrentPos, Quaternion.identity);
    }
}