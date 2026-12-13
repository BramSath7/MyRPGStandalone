using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UI_Inventory : MonoBehaviour
{
    public static UI_Inventory instance;
    public int Slot = 25;
    public GameObject prefab;
    public Transform parent;
    public Button exit;

    private Object_Pool<Btn_Slot_Inventory> slotPool;
    private readonly Dictionary<string, Btn_Slot_Inventory> activeSlots = new();

    private void Awake() {
        instance = this;
        parent = transform.Find("ViewPort/Content");
        var up = transform.Find("Upper");
        exit = up.Find("BtnExit").GetComponent<Button>();
        exit.BindButton(() => { Game_UI.instance?.Back(); });
        prefab = GameCatalog.Instance.GetPrefab("Btn_Slot_Inventory");
    }

    private void EnsurePool() {
        if (slotPool == null && prefab != null && Game_Pool.Instance != null) {
            slotPool = new Object_Pool<Btn_Slot_Inventory>(prefab, init: Slot, limit: 200);
        }
    }

    private void OnEnable() {
        EnsurePool();
        if (A_Inventory.Instance != null) {
            A_Inventory.Instance.OnItemAdded -= HandleItemAdded;
            A_Inventory.Instance.OnItemAdded += HandleItemAdded;
        }
        Bind();
    }

    private void OnDisable() {
        if (A_Inventory.Instance != null) {
            A_Inventory.Instance.OnItemAdded -= HandleItemAdded;
        }
        ReleaseAllSlots();
    }

    private void HandleItemAdded(ItemCollection entry, int _) {
        if (entry == null || string.IsNullOrEmpty(entry.ID)) return;
        EnsurePool();
        if (slotPool == null || parent == null) return;

        if (!activeSlots.TryGetValue(entry.ID, out var slot) || slot == null)
        {
            slot = slotPool.Get(parent);
            slot.transform.SetAsLastSibling();
            activeSlots[entry.ID] = slot;
        }
        slot.Setup(entry);
    }

    public void Bind()  {
        ReleaseAllSlots();
        EnsurePool();
        if (A_Inventory.Instance == null || slotPool == null || parent == null) return;

        foreach (var item in A_Inventory.Instance.GetItems) {
            if (item == null || string.IsNullOrEmpty(item.ID)) continue;
            var slot = slotPool.Get(parent);
            slot.transform.SetAsLastSibling();
            slot.Setup(item);
            activeSlots[item.ID] = slot;
        }
    }

    private void ReleaseAllSlots() {
        if (slotPool != null) {
            foreach (var slot in activeSlots.Values) {
                if (slot != null) slotPool.Release(slot);
            }
        }
        activeSlots.Clear();
    }
}
