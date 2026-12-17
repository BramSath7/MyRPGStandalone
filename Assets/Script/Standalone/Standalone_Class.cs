using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public abstract class S_Ability{
    public string AbilityId;
    public string AbilityName;
    [TextArea] public string Description;
    public float Cooldown;
    public bool IsPassive;

    protected float _lastUsedTime = -999f;

    public bool IsReady => Time.time >= _lastUsedTime + Cooldown;

    protected S_Ability(string id, string name, string description, float cooldown, bool isPassive) {
        AbilityId = id;
        AbilityName = name;
        Description = description;
        Cooldown = cooldown;
        IsPassive = isPassive;
    }

    public virtual void OnEquip(GameObject owner) { }
    public virtual void OnUnequip(GameObject owner) { }

    public virtual bool TryExecute(GameObject owner)
    {
        if (IsPassive || !IsReady) return false;
        _lastUsedTime = Time.time;
        Execute(owner);
        return true;
    }

    protected abstract void Execute(GameObject owner);
    public abstract S_Ability Clone();
}
//

[Serializable]
public class AdaptFleshAbility : S_Ability
{
    public float RadiationResistancePercent = 0.5f; // Mengurangi 50% radiasi masuk
    public float Duration = 6.0f;

    public AdaptFleshAbility() : base(
        "MUT_ADAPT_FLESH",
        "Adapt Flesh",
        "Mengeraskan jaringan otot untuk menahan paparan radiasi kawah dan sungai.",
        12.0f,
        false)
    { }

    protected override void Execute(GameObject owner)
    {
        var combat = owner.GetComponent<PlayerCombatHandler>();
        if (combat != null)
        {
            combat.ActivateAdaptFlesh(RadiationResistancePercent, Duration);
        }
    }

    public override S_Ability Clone()
    {
        return new AdaptFleshAbility
        {
            RadiationResistancePercent = this.RadiationResistancePercent,
            Duration = this.Duration
        };
    }
}

[Serializable]
public class SkeletonArmorAbility : S_Ability
{
    public float PhysicalDamageReduction = 0.4f; // Mengurangi 40% damage fisik
    public float Duration = 5.0f;

    public SkeletonArmorAbility() : base(
        "MUT_SKELETON_ARMOR",
        "Skeleton Armor",
        "Menumbuhkan lempengan tulang luar untuk menahan serangan fisik monster.",
        10.0f,
        false)
    { }

    protected override void Execute(GameObject owner)
    {
        var combat = owner.GetComponent<PlayerCombatHandler>();
        if (combat != null)
        {
            combat.ActivateSkeletonArmor(PhysicalDamageReduction, Duration);
        }
    }

    public override S_Ability Clone()
    {
        return new SkeletonArmorAbility
        {
            PhysicalDamageReduction = this.PhysicalDamageReduction,
            Duration = this.Duration
        };
    }
}
//

[Serializable]
public class PlayerCycleData {
    public float MaxHP = 100f;
    public float CurrentHP = 100f;
    public float MaxRadiation = 100f;
    public float RadiationLevel = 0f;

    public List<S_Ability> UnlockedAbilities = new List<S_Ability>();
    public List<S_Ability> ActiveAbilitySlots = new List<S_Ability>();

    public void ResetForNewCycle() {
        CurrentHP = MaxHP;
        RadiationLevel = 0f;
        UnlockedAbilities.Clear();
        ActiveAbilitySlots.Clear();
    }
}

[Serializable]
public class MemoryTraceData
{
    public bool HasActiveTrace = false;
    public Vector2 DeathPosition;
    public List<S_Ability> SavedAbilities = new List<S_Ability>();

    public void RecordDeath(Vector2 position, List<S_Ability> currentAbilities)
    {
        HasActiveTrace = true;
        DeathPosition = position;
        SavedAbilities.Clear();

        foreach (var ability in currentAbilities)
        {
            if (ability != null)
            {
                SavedAbilities.Add(ability.Clone());
            }
        }
    }

    public void ClearTrace()
    {
        HasActiveTrace = false;
        SavedAbilities.Clear();
    }
}

//

[Serializable]
public class MaterialRequirement
{
    public string ItemId;
    public int Amount;
}

[Serializable]
public class SynthesisRecipe
{
    public string RecipeName;
    public string ResultItemId;
    public int ResultAmount = 1;
    public float HpCost = 15f;
    public List<MaterialRequirement> Requirements = new List<MaterialRequirement>();
}
