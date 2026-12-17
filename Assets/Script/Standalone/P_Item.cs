
using System.Collections.Generic;
using UnityEngine;

public class InventoryAndSynthesis : MonoBehaviour
{
    [SerializeField] private PlayerSurvivalStatus _status;
    private readonly Dictionary<string, int> _items = new Dictionary<string, int>();

    public void AddItem(string itemId, int amount)
    {
        if (!_items.ContainsKey(itemId)) _items[itemId] = 0;
        _items[itemId] += amount;
    }

    public int GetItemCount(string itemId)
    {
        return _items.TryGetValue(itemId, out int count) ? count : 0;
    }

    public bool TrySynthesize(SynthesisRecipe recipe)
    {
        // 1. Validasi syarat HP agar pemain tidak langsung mati saat sintesis
        if (_status == null || _status.CurrentHP <= recipe.HpCost)
            return false;

        // 2. Validasi kecukupan seluruh material
        foreach (var req in recipe.Requirements)
        {
            if (GetItemCount(req.ItemId) < req.Amount)
                return false;
        }

        // 3. Kurangi material dan HP, lalu tambahkan item hasil sintesis
        foreach (var req in recipe.Requirements)
        {
            _items[req.ItemId] -= req.Amount;
        }

        _status.ModifyHP(-recipe.HpCost);
        AddItem(recipe.ResultItemId, recipe.ResultAmount);
        return true;
    }
}
