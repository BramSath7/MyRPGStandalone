using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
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
    public static Sprite ResolveItemIcon(this string itemID) {
        if (string.IsNullOrEmpty(itemID)) return null;

        Sprite icon = A_Inventory.Instance?.Get(itemID)?.Icon;
        if (icon != null) return icon;

        var catalog = GameCatalog.Instance;
        if (catalog == null) return null;

        string[] candidates = {
            itemID,
            $"Item_{itemID}",
            $"Currency_{itemID}",
            $"Seed_{itemID}"
        };

        for (int i = 0; i < candidates.Length; i++) {
            string key = candidates[i];
            Data_Item data = catalog.GetAsset<Data_Item>(key);
            if (data != null && data.Icon != null)
                return data.Icon;

            Sprite directSprite = catalog.GetAsset<Sprite>(key);
            if (directSprite != null)
                return directSprite;
        }

        return null;
    }

    public static void EnableAction(this InputActionReference reference) {
        if (reference != null && reference.action != null) {
            reference.action.Enable();
        }
    }
    public static void DisableAction(this InputActionReference reference) {
        if (reference != null && reference.action != null) {
            reference.action.Disable();
        }
    }
    //
    public static void BindingActionable(this ContentAction content, bool enable)
        => content?.SetBind(enable);
    public static void BindingActionable(this IList<ContentAction> contents, bool enable) {
        if (contents == null) return;

        for (int i = 0; i < contents.Count; i++) {
            contents[i]?.SetBind(enable);
        }
    }

}
public class ContentAction {
    public InputActionReference Reference;
    public Action<InputAction.CallbackContext> Started;
    public Action<InputAction.CallbackContext> Performed;
    public Action<InputAction.CallbackContext> Canceled;

    public ContentAction(InputActionReference reference, Action<InputAction.CallbackContext> started = null,
        Action<InputAction.CallbackContext> performed = null, Action<InputAction.CallbackContext> canceled = null)
    {
        Reference = reference;
        Started = started;
        Performed = performed;
        Canceled = canceled;
    }

    public void SetBind(bool enable) {
        if (Reference == null || Reference.action == null) return;

        InputAction action = Reference.action;

        if (enable) {
            if (Started != null) action.started += Started;
            if (Performed != null) action.performed += Performed;
            if (Canceled != null) action.canceled += Canceled;
            action.Enable();
        }
        else {
            if (Started != null) action.started -= Started;
            if (Performed != null) action.performed -= Performed;
            if (Canceled != null) action.canceled -= Canceled;
            action.Disable();
        }
    }
}
//