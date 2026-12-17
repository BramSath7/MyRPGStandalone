
using TMPro;
using UnityEngine;

public class SynthesisPanelUI : MonoBehaviour
{
    [SerializeField] private InventoryAndSynthesis _inventory;
    [SerializeField] private TextMeshProUGUI _feedbackText;

    public void OnClickSynthesize(SynthesisRecipe recipe)
    {
        if (_inventory == null || recipe == null) return;

        bool success = _inventory.TrySynthesize(recipe);
        if (_feedbackText != null)
        {
            _feedbackText.text = success
                ? $"Berhasil meracik {recipe.ResultItemId} (-{recipe.HpCost} HP)"
                : "HP tidak cukup atau material kurang!";
        }
    }
}
