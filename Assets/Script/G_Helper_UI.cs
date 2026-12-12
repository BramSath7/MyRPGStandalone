using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public static class G_Helper_UI {
    public static void BindButton(this Button button, UnityAction action) {
        if (button == null) return;
        button.onClick.RemoveAllListeners();
        if (action != null) button.onClick.AddListener(action);
    }
    public static void SetPreviewColor(this GameObject previewObj, bool canPlace)
    {
        Color indicatorColor = canPlace ? new Color(0.3f, 1f, 0.3f, 0.6f) : new Color(1f, 0.3f, 0.3f, 0.6f);
        foreach (var sr in previewObj.GetComponentsInChildren<SpriteRenderer>())
            sr.color = indicatorColor;
    }
    public static void ApplyVisualSorting(this GameObject obj, int cellY, string layerName, bool useDynamicYSorting)
    {
        foreach (var sr in obj.GetComponentsInChildren<SpriteRenderer>())
        {
            sr.sortingLayerName = layerName;
            sr.sortingOrder = useDynamicYSorting ? (-cellY * 10 + sr.sortingOrder) : (sr.sortingOrder + 1);
        }
    }
}
