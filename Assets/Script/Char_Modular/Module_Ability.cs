using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Unit/Ability")]
public class C_A_Data : ScriptableObject, ICatalog
{
    [Header("Core")]
    public string ID;
    public string ObjectID;
    public string Name;
    string ICatalog.ID => ID;
    [TextArea] public string Description;
    public ActionType CastType;
    public ElementType Element;
    public Sprite Icon;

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

    public Ability Create()
    {
        int comboCount = Combos != null ? Combos.Count : 0;
        var a = new Ability
        {
            SO = this,
            Data = new Ability_Data
            {
                ID = ID,
                Name = Name,
                Desc = Description,
                Element = Element,
                CastType = CastType,
                Icon = Icon,
            },
            Stock = new GameStock
            {
                Max = Mathf.Max(1, StackMax),
                RechargeTime = Cooldown,
            },
            Combo = new Ability_Combo
            {
                MaxCombo = Mathf.Max(1, comboCount),
                ComboWindow = ComboResetTime,
                LoopCombo = LoopCombo,
            },
            Costs = Costs != null ? new List<Ability_Cost>(Costs) : new()
        };

        a.OnCombatStart += (ab) => { ApplyStepConfig(ab, 0); };

        if (a.Costs != null)
        {
            foreach (var cost in a.Costs)
            {
                cost?.BindEvents(a);
            }
        }

        // Bind events - effect
        for (int i = 0; i < comboCount; i++)
        {
            int stepIndex = i;
            var step = Combos[i];

            if (step.PhaseWithEffect == null) continue;
            foreach (var p in step.PhaseWithEffect)
            {
                if (p.Effects == null) continue;
                foreach (var e in p.Effects)
                {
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

    void ApplyStepConfig(Ability ab, int stepIndex)
    {
        if (Combos == null || Combos.Count == 0) return;
        int safeIndx = Mathf.Clamp(stepIndex, 0, Combos.Count - 1);
        var currentStep = Combos[safeIndx];

        // 1. Update AIM Config (Shape, LockTarget, & Behaviour)
        if (ab.Aim != null && currentStep.Aim != null)
        {
            ab.Aim.ShapeConfig = currentStep.Aim.ShapeConfig;
            ab.Aim.LockTarget = currentStep.Aim.LockTarget;
            ab.Aim.AimOnly = currentStep.Aim.AimOnly;
            ab.Aim.ResetOnRelease = currentStep.Aim.ResetOnRelease;
            ab.Aim.HideAimOnCast = currentStep.Aim.HideAimOnCast;
            ab.Aim.HideAimOnRelease = currentStep.Aim.HideAimOnRelease;
            ab.Aim.HideAimOnEnd = currentStep.Aim.HideAimOnEnd;

            // Terapkan perubahan bentuk/skala langsung ke Obj_Aim di scene jika sudah ter-bind
            ab.Aim.RefreshObjAim();
        }

        // 2. Update Charge Config
        if (ab.Channel != null && currentStep.Charge != null)
        {
            ab.Channel.Enabled = currentStep.Charge.CanCharge;
            ab.Channel.MaxLevel = currentStep.Charge.LevelCharge;
            ab.Channel.MaxTime = currentStep.Charge.MaxChargeTime;
        }
    }
}

[System.Serializable]
public class ComboConfig
{
    public Sprite Icon;
    [Header("Input & Mechanic")]
    public AimConfig Aim = new();
    public ChargeConfig Charge = new();
    [Header("Execution")]
    public List<PhaseEffect> PhaseWithEffect = new();
}

[System.Serializable]
public class AimConfig
{
    public string AimID;
    public Aim_Config ShapeConfig = new();
    public bool LockTarget = true;
    public bool AimOnly = false;
    public bool ResetOnRelease = true;
    public bool HideAimOnCast = false;
    public bool HideAimOnRelease = false;
    public bool HideAimOnEnd = true;
}

[System.Serializable]
public class ChargeConfig
{
    public bool CanCharge;
    public int LevelCharge = 1;
    public float MinChargeTime = 0.2f;
    public float MaxChargeTime = 1.5f;
    public bool AutoReleaseOnMax = false;
    public bool AllowCancel = true;
}

[System.Serializable]
public class PhaseEffect
{
    public ActionPhase Phase;
    [SubclassSelector]
    [SerializeReference]
    public List<EffectConfig> Effects = new();
}

[System.Serializable]
public abstract class EffectConfig
{
    public abstract void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex);
}

[System.Serializable]
public abstract class BuffConfig
{
    public float BaseValue = 0f;
    public bool ScaleWithSourceStat = false;
    public string ScaleStatKey = "Attack";
    public float StatMultiplier = 0f;

    protected float GetModuleValue(Buff_Inst inst)
    {
        float val = BaseValue;

        if (ScaleWithSourceStat && inst.Source != null && !string.IsNullOrEmpty(ScaleStatKey))
        {
            float statVal = inst.Source.Stats.Get(ScaleStatKey)?.Value ?? 0f;
            val += statVal * StatMultiplier;
        }
        return val * Mathf.Max(1, inst.Stack.Current);
    }

    public abstract void Bind(Buff_Inst inst);
}
