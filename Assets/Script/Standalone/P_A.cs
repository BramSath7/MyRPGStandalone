
using System;
using UnityEngine;

[Serializable]
public class AdaptFleshAbility : S_Ability {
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
        var combat = owner.GetComponent<PlayerStatusController>();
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
        var combat = owner.GetComponent<PlayerStatusController>();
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

[Serializable]
public class SynthesisCraftingAbility : S_Ability {
    public SynthesisRecipe CurrentRecipe { get; private set; }
    public event Action<SynthesisRecipe> OnCurrentRecipeChanged;

    public SynthesisCraftingAbility() : base(
            id: "ability_bio_synthesis",
            name: "Bio-Synthesis",
            description: "Hold: Buka daftar resep. Tap: Sintesis & gunakan resep terpilih.",
            cooldown: 1.0f,
            isPassive: false)
    {
    }

    public void SetCurrentRecipe(SynthesisRecipe recipe) {
        CurrentRecipe = recipe;
        OnCurrentRecipeChanged?.Invoke(recipe);
    }

    public override void OnHoldStart(GameObject owner) {
        if (owner == null) return;

        if (owner.TryGetComponent<InventoryAndSynthesis>(out var inventory)) {
            // Kirim inventory DAN referensi ability ini ('this') ke UI
            RecipeWheelUI.Instance?.OpenRecipeList(inventory, this);
        }
    }

    public override bool TryExecute(GameObject owner) {
        if (IsPassive || !IsReady || owner == null) return false;

        if (!owner.TryGetComponent<InventoryAndSynthesis>(out var inventory))
            return false;

        if (RecipeWheelUI.Instance != null && RecipeWheelUI.Instance.IsOpen) {
            RecipeWheelUI.Instance.Close();
            return false;
        }

        if (CurrentRecipe == null) {
            RecipeWheelUI.Instance?.OpenRecipeList(inventory, this);
            return false;
        }

        // Minta inventory mensintesis (jika stok 0) dan mengurangi 1 stok item dari CurrentRecipe
        if (inventory.TryConsumeOrSynthesize(CurrentRecipe)) {
            _lastUsedTime = Time.time;
            Execute(owner);
            return true;
        }

        return false;
    }

    protected override void Execute(GameObject owner) {
        CombatItemCatalog.ExecuteItem(CurrentRecipe.ResultItemId, owner);
    }

    public override S_Ability Clone() {
        return new SynthesisCraftingAbility {
            CurrentRecipe = this.CurrentRecipe
        };
    }
}
public enum ItemCombatType { Bread, Meat, Purewater, Soda, Alcohol }
