using System;
using UnityEngine;
using System.Collections.Generic;

[Serializable]
public class DepotModule : FacilityModule {
    private StoreModule store;
    private SpriteRenderer outputRenderer;
    private string lastOutputItemID = "";
    private int lastRotationZ = int.MinValue;

    public float syncInterval = 0.5f;
    public float outputVisualOffset = 0.45f;
    public int maxOutputFilters = 3;
    public List<string> outputItemIDs = new() { "", "", "" };
    private float timer = 0f;

    public string selectedOutputItemID
    {
        get => GetOutputItem(0);
        set => SetOutputItem(0, value);
    }

    public override void Initialize(FacilityObject facility)
    {
        base.Initialize(facility);
        store = owner.GetModule<StoreModule>();
        timer = 0f;
        lastOutputItemID = "";
        lastRotationZ = int.MinValue;
        EnsureFilterSize();

        Transform visual = owner.transform.Find("OutputItemVisual");
        if (visual != null)
        {
            outputRenderer = visual.GetComponent<SpriteRenderer>();
            if (outputRenderer != null) outputRenderer.enabled = false;
        }
    }

    public string GetOutputItem(int slotIndex)
    {
        EnsureFilterSize();
        if (slotIndex < 0 || slotIndex >= outputItemIDs.Count) return "";
        return outputItemIDs[slotIndex] ?? "";
    }

    public void SetOutputItem(string itemID) => SetOutputItem(0, itemID);

    public void SetOutputItem(int slotIndex, string itemID)
    {
        EnsureFilterSize();
        if (slotIndex < 0 || slotIndex >= outputItemIDs.Count) return;
        outputItemIDs[slotIndex] = itemID ?? "";
        UpdateOutputVisual();
    }

    public override void OnTick(float deltaTime)
    {
        if (owner == null || A_Inventory.Instance == null) return;
        if (store == null) store = owner.GetModule<StoreModule>();
        if (store == null) return;

        EnsureFilterSize();
        UpdateOutputVisual();

        timer += deltaTime;
        if (timer < syncInterval) return;
        timer = 0f;

        // 1. Serap seluruh barang masuk (inputSlots -> A_Inventory)
        for (int i = store.inputSlots.Count - 1; i >= 0; i--)
        {
            ItemStack stack = store.inputSlots[i];
            if (stack == null || string.IsNullOrEmpty(stack.itemID) || stack.amount <= 0) continue;

            string id = stack.itemID;
            int added = A_Inventory.Instance.Add(id, stack.amount);
            if (added > 0)
                store.TryConsumeInput(id, added);
        }

        // 2. Suplai barang keluar per filter slot (A_Inventory -> outputSlots) untuk ditarik Conveyor
        for (int i = 0; i < outputItemIDs.Count; i++)
        {
            string id = outputItemIDs[i];
            if (string.IsNullOrEmpty(id) || HasQueuedOutput(id)) continue;

            if (A_Inventory.Instance.Spend(id, 1))
            {
                if (!store.TryAddOutput(id, 1))
                    A_Inventory.Instance.Add(id, 1);
            }
        }
    }

    private void EnsureFilterSize()
    {
        int target = Mathf.Max(1, maxOutputFilters);
        while (outputItemIDs.Count < target)
            outputItemIDs.Add("");
    }

    private bool HasQueuedOutput(string itemID)
    {
        for (int i = 0; i < store.outputSlots.Count; i++)
        {
            var s = store.outputSlots[i];
            if (s != null && s.itemID == itemID && s.amount > 0)
                return true;
        }
        return false;
    }

    private string GetPrimaryOutputID()
    {
        for (int i = 0; i < outputItemIDs.Count; i++)
        {
            if (!string.IsNullOrEmpty(outputItemIDs[i]))
                return outputItemIDs[i];
        }
        return "";
    }

    private void UpdateOutputVisual()
    {
        if (outputRenderer == null || owner == null) return;

        string visualID = GetPrimaryOutputID();
        if (string.IsNullOrEmpty(visualID))
        {
            outputRenderer.enabled = false;
            lastOutputItemID = "";
            return;
        }

        bool itemChanged = lastOutputItemID != visualID;
        bool rotChanged = lastRotationZ != owner.RotationZ;
        if (!itemChanged && !rotChanged) return;

        if (itemChanged)
        {
            lastOutputItemID = visualID;
            outputRenderer.sprite = visualID.ResolveItemIcon();
        }

        lastRotationZ = owner.RotationZ;
        Vector2Int forwardDir = owner.RotationZ.GetOutputDirection();
        Vector3 dir = new Vector3(forwardDir.x, forwardDir.y, 0f);
        outputRenderer.transform.position = owner.transform.position + dir * outputVisualOffset;
        outputRenderer.transform.rotation = Quaternion.identity;
        outputRenderer.enabled = outputRenderer.sprite != null;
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
