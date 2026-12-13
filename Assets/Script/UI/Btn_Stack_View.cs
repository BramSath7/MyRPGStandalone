using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class SlotView : MonoBehaviour {
    public Button button;
    public Image icon;
    public TextMeshProUGUI stackText;
    public void BindClick(UnityAction action) {
        if (button != null)
            button.BindButton(action);
    }

    public void SetItem(Sprite sprite, int amount, bool showZero = false) {
        bool hasContent = sprite != null || amount > 0 || showZero;
        if (icon != null) {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
        }
        if (stackText != null) {
            stackText.text = amount > 0 ? $"x{amount}" : (showZero ? "0" : string.Empty);
            stackText.enabled = hasContent;
        }
    }

    public void SetLabel(Sprite sprite, string label)  {
        if (icon != null) {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
        }
        if (stackText != null) {
            stackText.text = label ?? string.Empty;
            stackText.enabled = !string.IsNullOrEmpty(label);
        }
    }

    public void Clear() {
        if (icon != null) {
            icon.sprite = null;
            icon.enabled = false;
        }
        if (stackText != null)
            stackText.text = string.Empty;
    }
}
