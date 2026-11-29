
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
[CreateAssetMenu(menuName = "Data/Module/Ability")]
public class AbilityData : ScriptableObject
{
    [Header("Identity")]
    public string ID;
    public string Name;
    [TextArea] public string Desc;

    [Header("Modifier")]
    public float Cooldown;
    public float CastTime;
    public float Duration;
    [Header("Scale")]
    public float Scale = 1;
    [Header("AIM")]
    public float MinRange;
    public float MaxRange;
    [Header("Combo")]
    public int MaxCombo = 1;
    public float ComboWindow = 1.5f;
    public bool AutoCombo;
    public bool LoopCombo;
    [Header("Charge")]
    public float ChargeLimit;
    public int ChargeMax = 1;
    [Header("Stack")]
    public bool Stack;
    public int StackMax = 1;
    [Header("Visual")]
    public List<Sprite> Icons = new();
    [Header("Hitbox")]
    public AssetReferenceT<Hitbox_Data> Hitboxes; // AssetrefT
    public Level Level = new();
    //
    public List<AbilityAction> Actions;
}

[System.Serializable]
public class AbilityAction
{
    public AbilityPhase Phase;

    [SerializeReference]
    [SubclassSelector]
    public List<Ability_Effect> Effects = new();
}
public interface IAbilityCondition
{
    bool IsValid(AbilityContext ctx);
    public string FailReason { get; }
}

public class ReqStat : IAbilityCondition
{
    public StatType Type;
    public string TypeStat;
    public float Value;
    public string FailReason => $"{TypeStat} req {Value}";
    public bool IsValid(AbilityContext ctx)
    {
        return ctx.Caster.Stats.Stats[TypeStat].Current >= Value;
    }
}

// req Weapon 
// req buff
public interface IAbilityCost
{
    bool CanPay(AbilityContext ctx);
    void Pay(AbilityContext ctx);
}
[System.Serializable]
public class Cost_Mana : IAbilityCost
{
    public float Mana;
    public bool CanPay(AbilityContext ctx)
    {
        return false;
    }
    public void Pay(AbilityContext ctx)
    {

    }
}

public interface IAbilityEffect
{

}