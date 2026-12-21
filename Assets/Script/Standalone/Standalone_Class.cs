using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PlayerCycleData {
    public float MaxHP = 100f;
    public float CurrentHP = 100f;
    public float MaxRadiation = 100f;
    public float RadiationLevel = 0f;

    public List<S_Ability> UnlockedAbilities = new List<S_Ability>();
    public List<S_Ability> ActiveAbilitySlots = new List<S_Ability>();
    public event Action<float, float> OnHPChanged;
    public event Action<float, float> OnRadiationChanged;
    public event Action OnPlayerDied;
    public bool IsDead => CurrentHP <= 0f;
    public bool IsOverRadiated => RadiationLevel >= MaxRadiation;
    public void ModifyHP(float amount) {
        if (IsDead) return;

        float prevHP = CurrentHP;
        CurrentHP = Mathf.Clamp(CurrentHP + amount, 0f, MaxHP);

        if (!Mathf.Approximately(prevHP, CurrentHP)) {
            OnHPChanged?.Invoke(CurrentHP, MaxHP);
        }

        if (CurrentHP <= 0f) {
            OnPlayerDied?.Invoke();
        }
    }
    public void AddRadiation(float amount) {
        if (IsDead) return;

        float prevRad = RadiationLevel;
        RadiationLevel = Mathf.Clamp(RadiationLevel + amount, 0f, MaxRadiation);

        if (!Mathf.Approximately(prevRad, RadiationLevel)) {
            OnRadiationChanged?.Invoke(RadiationLevel, MaxRadiation);
        }
    }
    public void ResetForNewCycle()
    {
        CurrentHP = MaxHP;
        RadiationLevel = 0f;
        UnlockedAbilities.Clear();
        ActiveAbilitySlots.Clear();

        OnHPChanged?.Invoke(CurrentHP, MaxHP);
        OnRadiationChanged?.Invoke(RadiationLevel, MaxRadiation);
    }
}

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
    public virtual void OnHoldStart(GameObject owner) { }
    public virtual void OnHoldRelease(GameObject owner) { }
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

[Serializable]
public class SynthesisRecipe {
    public string RecipeName;
    public string ResultItemId;
    public int ResultAmount = 1;
    public float HpCost = 15f;
    public List<IDValue> Requirements = new List<IDValue>();
}
public interface ICombatItemEffect
{
    void Use(GameObject owner);
}
[System.Serializable]
public class RecipeEntry {
    public SynthesisRecipe Recipe;
    public ICombatItemEffect Effect;

    public RecipeEntry(SynthesisRecipe recipe, ICombatItemEffect effect)
    {
        Recipe = recipe;
        Effect = effect;
    }
}
public static class CombatItemCatalog {
    private static readonly Dictionary<string, ICombatItemEffect> _effects = new() {
        { "item_bread", new BreadItemEffect(25f) },
        { "item_royal_bread", new BreadItemEffect(60f) }
    };
    private static readonly Dictionary<string, RecipeEntry> _catalog = new() {
        {
            "item_bread", new RecipeEntry(
                new SynthesisRecipe {
                    ResultItemId = "item_bread",
                    ResultAmount = 1,
                    HpCost = 5f,
                    Requirements = new List<IDValue> {
                        new IDValue { ID = "wheat", Value = 2 }
                    }
                },
                new BreadItemEffect(25f)
            )
        },
        {
            "item_royal_bread", new RecipeEntry(
                new SynthesisRecipe {
                    ResultItemId = "item_royal_bread",
                    ResultAmount = 1,
                    HpCost = 10f,
                    Requirements = new List<IDValue> {
                        new IDValue { ID = "wheat", Value = 4 },
                        new IDValue { ID = "honey", Value = 1 }
                    }
                },
                new BreadItemEffect(60f)
            )
        }
    };
    public static SynthesisRecipe GetRecipe(string itemId)
        => _catalog.TryGetValue(itemId, out var entry) ? entry.Recipe : null;
    public static void ExecuteItem(string itemId, GameObject owner) {
        if (_effects.TryGetValue(itemId, out var effect)) {
            effect.Use(owner);
        }
        else {
            Debug.LogWarning($"Efek item tidak ditemukan untuk ID: {itemId}");
        }
    }
}
