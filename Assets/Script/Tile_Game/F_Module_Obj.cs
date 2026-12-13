using System;
using UnityEngine;
[Serializable] 
public class DepotModule : FacilityModule {
    private StoreModule store;
    private SpriteRenderer outputRenderer;
    private string lastOutputItemID = "";
    private int lastRotationZ = int.MinValue;

    public float syncInterval = 0.5f;
    public float outputVisualOffset = 0.45f;
    public string selectedOutputItemID = "";
    private float timer = 0f;

    public override void Initialize(FacilityObject facility) {
        base.Initialize(facility);
        store = owner.GetModule<StoreModule>();
        timer = 0f;
        lastOutputItemID = "";
        lastRotationZ = int.MinValue;

        Transform visual = owner.transform.Find("OutputItemVisual");
        if (visual != null) {
            outputRenderer = visual.GetComponent<SpriteRenderer>();
            if (outputRenderer != null) outputRenderer.enabled = false;
        }
    }

    public void SetOutputItem(string itemID)
    {
        selectedOutputItemID = itemID ?? "";
        UpdateOutputVisual();
    }

    public override void OnTick(float deltaTime) {
        if (owner == null || A_Inventory.Instance == null) return;
        if (store == null) store = owner.GetModule<StoreModule>();
        if (store == null) return;

        UpdateOutputVisual();

        timer += deltaTime;
        if (timer < syncInterval) return;
        timer = 0f;
        // 1. Serap barang masuk (inputSlots -> A_Inventory)
        if (store.inputSlots.Count > 0) {
            ItemStack stack = store.inputSlots[0];
            if (stack != null && stack.amount > 0) {
                int added = A_Inventory.Instance.Add(stack.itemID, stack.amount);
                if (added > 0)
                    store.TryConsumeInput(stack.itemID, added);
            }
        }

        // 2. Suplai barang keluar (A_Inventory -> outputSlots) untuk ditarik Conveyor
        if (!string.IsNullOrEmpty(selectedOutputItemID) && store.outputSlots.Count == 0)  {
            if (A_Inventory.Instance.Spend(selectedOutputItemID, 1)) {
                if (!store.TryAddOutput(selectedOutputItemID, 1))
                    A_Inventory.Instance.Add(selectedOutputItemID, 1);
            }
        }
    }

    private void UpdateOutputVisual() {
        if (outputRenderer == null || owner == null) return;

        if (string.IsNullOrEmpty(selectedOutputItemID)) {
            outputRenderer.enabled = false;
            lastOutputItemID = "";
            return;
        }

        bool itemChanged = lastOutputItemID != selectedOutputItemID;
        bool rotChanged = lastRotationZ != owner.RotationZ;
        if (!itemChanged && !rotChanged) return;

        if (itemChanged) {
            lastOutputItemID = selectedOutputItemID;
            outputRenderer.sprite = ResolveItemSprite(selectedOutputItemID);
        }

        lastRotationZ = owner.RotationZ;
        Vector2Int forwardDir = owner.RotationZ.GetOutputDirection();
        Vector3 dir = new Vector3(forwardDir.x, forwardDir.y, 0f);
        outputRenderer.transform.position = owner.transform.position + dir * outputVisualOffset;
        outputRenderer.transform.rotation = Quaternion.identity;
        outputRenderer.enabled = outputRenderer.sprite != null;
    }

    private static Sprite ResolveItemSprite(string itemID) {
        Sprite icon = A_Inventory.Instance?.Get(itemID)?.Icon;
        if (icon != null) return icon;

        return GameCatalog.Instance != null
            ? GameCatalog.Instance.GetAsset<Data_Item>(itemID)?.Icon
            : null;
    }
}
[Serializable]
public class ConveyorModule : FacilityModule
{
    private StoreModule store;
    private SpriteRenderer itemRenderer;
    private string lastVisualItemID = "";

    public float transferCooldown = 0.5f;
    public string filterItemID = "";
    private float timer = 0f;

    public override void Initialize(FacilityObject facility) {
        base.Initialize(facility);
        store = owner.GetModule<StoreModule>();
        timer = 0f;
        lastVisualItemID = "";

        Transform visual = owner.transform.Find("ItemVisual");
        if (visual != null)
        {
            itemRenderer = visual.GetComponent<SpriteRenderer>();
            if (itemRenderer != null) itemRenderer.enabled = false;
        }
    }

    public override void OnTick(float deltaTime) {
        if (owner == null || Facility_System.Instance == null) return;
        if (store == null) store = owner.GetModule<StoreModule>();
        if (store == null) return;

        timer = Mathf.Min(timer + deltaTime, transferCooldown);
        Vector2Int forwardDir = owner.RotationZ.GetOutputDirection();

        if (store.inputSlots.Count == 0)
        {
            UpdateItemVisual(null, forwardDir);

            if (timer >= transferCooldown)
            {
                FacilityObject backFacility = Facility_System.Instance.GetFacilityAt(owner.OriginGridPos - forwardDir);
                if (backFacility != null && backFacility != owner)
                {
                    StoreModule backStore = backFacility.GetModule<StoreModule>();
                    if (backStore != null && TryPullFromOutput(backStore))
                        timer = 0f;
                }
            }
            return;
        }

        ItemStack currentItem = store.inputSlots[0];
        if (currentItem == null || currentItem.amount <= 0)
        {
            UpdateItemVisual(null, forwardDir);
            return;
        }

        UpdateItemVisual(currentItem.itemID, forwardDir);

        if (timer < transferCooldown) return;

        FacilityObject frontFacility = Facility_System.Instance.GetFacilityAt(owner.OriginGridPos + forwardDir);
        if (frontFacility == null || frontFacility == owner) return;

        StoreModule frontStore = frontFacility.GetModule<StoreModule>();
        if (frontStore == null) return;

        if (frontStore.TryInsertInput(currentItem.itemID, 1))
        {
            store.TryConsumeInput(currentItem.itemID, 1);
            timer = 0f;
            UpdateItemVisual(null, forwardDir);
        }
    }

    private void UpdateItemVisual(string itemID, Vector2Int forwardDir)
    {
        if (itemRenderer == null) return;

        if (string.IsNullOrEmpty(itemID))
        {
            itemRenderer.enabled = false;
            lastVisualItemID = "";
            return;
        }

        if (lastVisualItemID != itemID) {
            lastVisualItemID = itemID;
            // Ambil sprite dari katalog item berdasarkan itemID
            itemRenderer.sprite = ResolveItemSprite(itemID);
        }

        float t = transferCooldown > 0f ? Mathf.Clamp01(timer / transferCooldown) : 1f;
        Vector3 dir = new Vector3(forwardDir.x, forwardDir.y, 0f);
        itemRenderer.transform.position = owner.transform.position + Vector3.Lerp(-dir * 0.4f, dir * 0.4f, t);
        itemRenderer.enabled = itemRenderer.sprite != null;
    }

    private static Sprite ResolveItemSprite(string itemID) {
        // Sambungkan ke lookup katalog item / icon milikmu
        return null;
    }

    private bool TryPullFromOutput(StoreModule backStore)
    {
        if (backStore.outputSlots == null || backStore.outputSlots.Count == 0)
            return false;

        for (int i = 0; i < backStore.outputSlots.Count; i++)
        {
            ItemStack outItem = backStore.outputSlots[i];
            if (outItem == null || outItem.amount <= 0) continue;
            if (!string.IsNullOrEmpty(filterItemID) && outItem.itemID != filterItemID) continue;

            if (store.TryInsertInput(outItem.itemID, 1))
            {
                outItem.amount -= 1;
                if (outItem.amount <= 0)
                    backStore.outputSlots.RemoveAt(i);
                return true;
            }
        }
        return false;
    }
}
