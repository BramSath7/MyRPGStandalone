using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class StoreModule : FacilityModule {
    public List<ItemStack> inputSlots = new();
    public List<ItemStack> outputSlots = new();
    public int maxStackCapacity = 50;
    public bool HasItems(string itemID, int requiredAmount) {
        int total = 0;
        foreach (var slot in inputSlots)
            if (slot.itemID == itemID) total += slot.amount;
        return total >= requiredAmount;
    }
    public bool TryInsertInput(string itemID, int amount) {
        var existing = inputSlots.Find(s => s.itemID == itemID);
        if (existing != null) {
            if (existing.amount + amount > maxStackCapacity) return false;
            existing.amount += amount;
            return true;
        }
        inputSlots.Add(new ItemStack { itemID = itemID, amount = amount });
        return true;
    }
    public bool TryConsumeInput(string itemID, int amount) {
        var existing = inputSlots.Find(s => s.itemID == itemID);
        if (existing == null || existing.amount < amount) return false;

        existing.amount -= amount;
        if (existing.amount <= 0) inputSlots.Remove(existing);
        return true;
    }
    public bool TryAddOutput(string itemID, int amount) {
        var existing = outputSlots.Find(s => s.itemID == itemID);
        if (existing != null) {
            if (existing.amount + amount > maxStackCapacity) return false;
            existing.amount += amount;
            return true;
        }

        outputSlots.Add(new ItemStack { itemID = itemID, amount = amount });
        return true;
    }
    public bool TryConsumeOutput(string itemID, int amount)
    {
        if (string.IsNullOrEmpty(itemID) || amount <= 0) return false;

        var existing = outputSlots.Find(s => s.itemID == itemID);
        if (existing == null || existing.amount < amount) return false;

        existing.amount -= amount;
        if (existing.amount <= 0) outputSlots.Remove(existing);
        return true;
    }
}
[System.Serializable]
public class ExtractorModule : FacilityModule {
    private StoreModule store;
    private ProgressModule progress;
    private PowerModule power;

    public string minedItemID = "IronOre";
    public int yieldPerCycle = 1;

    public override void Initialize(FacilityObject facility) {
        base.Initialize(facility);
        store = owner.GetModule<StoreModule>();
        progress = owner.GetModule<ProgressModule>();
        power = owner.GetModule<PowerModule>();
    }

    public override void OnTick(float deltaTime) {
        if (store == null || progress == null) return;
        if (power != null && !power.CanOperate) return; 
        if (!progress.isWorking) {
            if (CanFitOutput()) {
                progress.isWorking = true;
            }
        }
        else {
            if (progress.Advance(deltaTime)) {
                store.TryAddOutput(minedItemID, yieldPerCycle);
            }
        }
    }

    private bool CanFitOutput() {
        var existing = store.outputSlots.Find(s => s.itemID == minedItemID);
        return existing == null || (existing.amount + yieldPerCycle <= store.maxStackCapacity);
    }
}
[System.Serializable]
public class PowerModule : FacilityModule {
    public int powerGeneration = 0;  // Diisi > 0 jika Generator
    public int powerConsumption = 0; // Diisi > 0 jika Mesin Pemakai Daya
    public bool hasEnoughPower = true; // Di-update oleh PowerGridManager
    public bool CanOperate => powerConsumption == 0 || hasEnoughPower;
}
[System.Serializable]
public class GeneratorModule : FacilityModule {
    private StoreModule store;
    private ProgressModule progress;
    private PowerModule power;

    public string fuelItemID = "Coal";
    private int basePowerOutput;

    public override void Initialize(FacilityObject facility) {
        base.Initialize(facility);
        store = owner.GetModule<StoreModule>();
        progress = owner.GetModule<ProgressModule>();
        power = owner.GetModule<PowerModule>();

        if (power != null) {
            basePowerOutput = power.powerGeneration;
            power.powerGeneration = 0; 
        }
    }

    public override void OnTick(float deltaTime) {
        if (store == null || progress == null || power == null) return;

        if (!progress.isWorking) {
            // Ambil 1 bahan bakar dari Input Store untuk mulai menghasilkan listrik
            if (store.TryConsumeInput(fuelItemID, 1)) {
                progress.isWorking = true;
                power.powerGeneration = basePowerOutput;
            }
            else {
                power.powerGeneration = 0; // Bahan bakar habis -> daya mati
            }
        }
        else {
            if (progress.Advance(deltaTime)) {
                power.powerGeneration = 0;
            }
        }
    }
}


