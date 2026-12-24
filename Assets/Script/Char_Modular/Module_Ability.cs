using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Unit/Ability")]
public class C_A_Data : ScriptableObject, ICatalog {
    [Header("Core")]
    public string ID;
    public string ObjectID;
    public string Name;
    string ICatalog.ID => ID;
    [TextArea] public string Description;
    public ActionType CastType;
    public ElementType Element;
    [Header("Usage")]
    public int StackMax = 1;
    public float Cooldown = 1f;
    [SerializeReference]
    [SubclassSelector]
    public List<Ability_Cost> Costs = new();
    [Header("Combo")]
    public bool LoopCombo = false;
    public float ComboResetTime = 1.5f;
    public List<ComboConfig> Combos = new();
    public Ability Create() {
        var a = new Ability {
            SO = this,
            Data = new Ability_Data  {
                ID = ID,
                Name = Name,
                Desc = Description,
                Element = Element,
                CastType = CastType,
            },
            Stock = new GameStock {
                Max = Mathf.Max(1, StackMax),
                RechargeTime = Cooldown,
            },
            Combo = new Ability_Combo {
                MaxCombo = Mathf.Max(1, Combos.Count),
                ComboWindow = ComboResetTime,
                LoopCombo = LoopCombo,
            },
            Costs = Costs != null ? new List<Ability_Cost> (Costs) : null
        };
        a.OnAttach += (ab) => { };
        a.OnDetach += (ab) => { };
        a.OnCombatStart += (ab) => { ApplyStepConfig(ab, 0); };
        a.OnCombatEnd += (ab) => {  };
        foreach (var cost in a.Costs) {
            cost?.BindEvents(a);
        }
        // Bind events - effect
        for (int i = 0; i < Combos.Count; i++) {
            int stepIndex = i; 
            var step = Combos[i];
            if (step.PhaseWithEffect == null) continue;
            foreach (var p in step.PhaseWithEffect) {
                if (p.Effects == null) continue;
                foreach (var e in p.Effects) {
                    // OnAttach / OnCombatStart / OnCombatEnd 
                    // OnChannel / OnRelease / OnActive
                    e?.BindEvents(a, p.Phase, stepIndex);
                }
            }
        }
        a.Combo.OnChanged += (newIndex) => ApplyStepConfig(a, newIndex);
        a.Combo.OnEnd += (resetIndex) => ApplyStepConfig(a, resetIndex); 
        return a;
    }
    void ApplyStepConfig(Ability ab, int stepIndex) {
        if (Combos == null || Combos.Count == 0) return;
        int safeIndx = Mathf.Clamp(stepIndex, 0, Combos.Count - 1);
        // combo config
        var currentStep = Combos[safeIndx];
        // AIM
        ab.Aim.MinRange = currentStep.Aim.MinRange;
        ab.Aim.MaxRange = currentStep.Aim.MaxRange;
        ab.Aim.Handle = ab.BindObj.AIM;
        // Charge
        ab.Channel.Enabled = currentStep.Charge.CanCharge;
        ab.Channel.MaxLevel = currentStep.Charge.LevelCharge;
        ab.Channel.MaxTime = currentStep.Charge.MaxChargeTime;
    }
}
[System.Serializable]
public class ComboConfig {
    public string stepName;
    [Header("Input & Mechanic")]
    public AimConfig Aim;
    public ChargeConfig Charge;
    [Header("Execution")]
    public List<PhaseEffect> PhaseWithEffect;
}
[System.Serializable]
public class AimConfig {
    public string AimID;
    public float MinRange;
    public float MaxRange;
    public float HandleRadius = 1.5f;
    public bool AutoLockNearest = true;
}
[System.Serializable]
public class ChargeConfig {
    public bool CanCharge;
    public int LevelCharge = 1;
    public float MinChargeTime = 0.2f;
    public float MaxChargeTime = 1.5f;
    public bool AutoReleaseOnMax = false;
    public bool AllowCancel = true;
}
[System.Serializable]
public class PhaseEffect {
    public ActionPhase Phase;
    [SubclassSelector]
    [SerializeReference] 
    public List<EffectConfig> Effects = new();
}
[System.Serializable]
public abstract class EffectConfig {
    public abstract void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex);
}
[System.Serializable]
public abstract class BuffConfig {
    public float BaseValue = 0f;
    public bool ScaleWithSourceStat = false;
    public string ScaleStatKey = "Attack";
    public float StatMultiplier = 0f;
    protected float GetModuleValue(Buff_Inst inst) {
        float val = BaseValue;

        if (ScaleWithSourceStat && inst.Source != null && !string.IsNullOrEmpty(ScaleStatKey)) {
            float statVal = inst.Source.Stats.Get(ScaleStatKey)?.Value ?? 0f;
            val += statVal * StatMultiplier;
        }
        return val * Mathf.Max(1, inst.Stack.Current);
    }
    public abstract void Bind(Buff_Inst inst);
}