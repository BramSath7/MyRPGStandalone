using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Unit/Buff")]
public class BuffData : ScriptableObject {
    [Header("Identitas & UI")]
    public string ID;
    public string DisplayName;
    public Sprite Icon;
    [TextArea] public string Description;
    public BuffType BuffType = BuffType.BoostStat;

    [Header("Aturan Dasar")]
    public float DefaultDuration = 3f;
    public float Interval = 0f;
    public int MaxStacks = 1;
    public bool IsPermanent = false;

    [Header("Komposisi Efek (Modular)")]
    [SerializeReference]
    [SubclassSelector]
    public List<BuffConfig> Configs = new();

    // Factory method untuk membuat runtime instance
    public Buff_Inst CreateInstance(Unit source, Unit owner, float? overrideDuration = null)  {
        float finalDur = overrideDuration ?? DefaultDuration;

        Buff_Inst inst = new Buff_Inst(ID, finalDur, Interval) {
            Type = BuffType,
            Source = source,
            Owner = owner,
        };

        if (Configs != null) {
            foreach (var cfg in Configs) {
                cfg?.Bind(inst);
            }
        }

        return inst;
    }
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
