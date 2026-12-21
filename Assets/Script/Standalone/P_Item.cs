using System;
using System.Collections.Generic;
using UnityEngine;

public class InventoryAndSynthesis : MonoBehaviour {
    public static InventoryAndSynthesis instance;

    [SerializeField] private PlayerStatusController _status;
    private readonly Dictionary<string, int> _items = new();
    public List<string> Items = new();

    // Active Blueprint
    [Header("Blueprint Awal (Cukup isi ID saja)")]
    [SerializeField] private List<string> _startingRecipeIds = new() { "item_bread" };
    private readonly Dictionary<string, SynthesisRecipe> _recipes = new();
    public List<SynthesisRecipe> activeRecipe;

    public event Action<string, int> OnItemCountChanged;
    public event Action<SynthesisRecipe> OnRecipeUnlocked;

    private void Awake()
    {
        instance = this;
        foreach (string id in _startingRecipeIds)
        {
            UnlockRecipe(id);
        }
    }
    public bool UnlockRecipe(string resultItemId) {
        if (_recipes.ContainsKey(resultItemId)) return false;

        SynthesisRecipe recipe = CombatItemCatalog.GetRecipe(resultItemId);
        if (recipe == null) {
            Debug.LogWarning($"Resep tidak ditemukan di RecipeCatalog: {resultItemId}");
            return false;
        }

        _recipes.Add(resultItemId, recipe);
        activeRecipe.Add(recipe);
        OnRecipeUnlocked?.Invoke(recipe);
        return true;
    }
    public void AddItem(string itemId, int amount)  {
        if (!_items.ContainsKey(itemId)) _items[itemId] = 0;
        _items[itemId] += amount;
        if (!Items.Contains(itemId))  {
            Items.Add(itemId);
        }
        OnItemCountChanged?.Invoke(itemId, _items[itemId]);
    }

    public bool ConsumeItem(string itemID, int amount = 1) {
        if (GetItemCount(itemID) < amount) return false;
        _items[itemID] -= amount;
        OnItemCountChanged?.Invoke(itemID, _items[itemID]);
        return true;
    }

    public int GetItemCount(string itemId)
        => _items.TryGetValue(itemId, out int count) ? count : 0;

    public bool TrySynthesize(SynthesisRecipe recipe)
    {
        if (recipe == null || _status == null || _status.CurrentHP <= recipe.HpCost)
            return false;

        foreach (var req in recipe.Requirements) {
            if (GetItemCount(req.ID) < req.Value)
                return false;
        }

        foreach (var req in recipe.Requirements) {
            _items[req.ID] -= req.Value;
            OnItemCountChanged?.Invoke(req.ID, _items[req.ID]);
        }

        _status.ModifyHP(-recipe.HpCost);
        AddItem(recipe.ResultItemId, recipe.ResultAmount);
        return true;
    }

    // Dipanggil oleh SynthesisCraftingAbility saat dieksekusi
    public bool TryConsumeOrSynthesize(SynthesisRecipe recipe) {
        if (recipe == null) return false;

        string targetItemId = recipe.ResultItemId;

        // Jika stok item habis, coba sintesis otomatis terlebih dahulu
        if (GetItemCount(targetItemId) <= 0) {
            if (!TrySynthesize(recipe))
                return false;
        }
        // Konsumsi 1 item dari stok
        return ConsumeItem(targetItemId, 1);
    }
}
//
public class BreadItemEffect: ICombatItemEffect {
    private readonly float _HealAmount;
    public BreadItemEffect(float healAmount) => _HealAmount = healAmount;
    public void Use(GameObject owner) {
        SamsaraCycleManager.Instance.CurrentPlayerData.ModifyHP(+_HealAmount);
    }
}