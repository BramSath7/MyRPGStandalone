using System.Collections.Generic;
using UnityEngine;

public abstract class FacilityModule {
    protected FacilityObject owner;
    public virtual void Initialize(FacilityObject facility) {  owner = facility; }
    public virtual void OnTick(float deltaTime) { }
    public virtual void OnRemoved() { }
}

[System.Serializable]
public class ItemStack {
    public string itemID;
    public int amount;
}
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
}
[System.Serializable]
public class ProgressModule : FacilityModule {
    public float currentProgress = 0f;
    public float targetDuration = 2f;
    public bool isWorking = false;

    public float NormalizedProgress => targetDuration > 0 ? (currentProgress / targetDuration) : 0f;

    public bool Advance(float deltaTime, float speedMultiplier = 1f)
    {
        if (!isWorking) return false;

        currentProgress += deltaTime * speedMultiplier;
        if (currentProgress >= targetDuration)
        {
            currentProgress = 0f;
            isWorking = false;
            return true; // Proses selesai!
        }
        return false;
    }
}
[System.Serializable]
public class MixerModule : FacilityModule {
    private StoreModule store;
    private ProgressModule progress;

    // Contoh resep statis (bisa diambil dari GameCatalog / JSON)
    public string inputItemA = "IronOre";
    public string inputItemB = "Coal";
    public string outputItem = "SteelIngot";
    public float craftDuration = 3f;

    public override void Initialize(FacilityObject facility) {
        base.Initialize(facility);
        store = owner.GetModule<StoreModule>();
        progress = owner.GetModule<ProgressModule>();
        progress.targetDuration = craftDuration;
    }

    public override void OnTick(float deltaTime)
    {
        if (store == null || progress == null) return;

        // 1. Jika belum bekerja, cek apakah bahan di Input Store lengkap
        if (!progress.isWorking)
        {
            if (store.HasItems(inputItemA, 1) && store.HasItems(inputItemB, 1))
            {
                // Kunci/konsumsi bahan lalu mulai progress
                store.TryConsumeInput(inputItemA, 1);
                store.TryConsumeInput(inputItemB, 1);
                progress.isWorking = true;
            }
        }
        // 2. Jika sedang bekerja, majukan progress
        else
        {
            bool isFinished = progress.Advance(deltaTime);
            if (isFinished)
            {
                // Masukkan hasil produksi ke Output Store
                store.TryAddOutput(outputItem, 1);
            }
        }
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

    public override void OnTick(float deltaTime)
    {
        if (store == null || progress == null) return;
        if (power != null && !power.CanOperate) return; // Berhenti jika tidak ada listrik

        // Mulai menggali jika belum bekerja dan slot output belum penuh
        if (!progress.isWorking)
        {
            if (CanFitOutput())
            {
                progress.isWorking = true;
            }
        }
        else
        {
            if (progress.Advance(deltaTime))
            {
                store.TryAddOutput(minedItemID, yieldPerCycle);
            }
        }
    }

    private bool CanFitOutput()
    {
        var existing = store.outputSlots.Find(s => s.itemID == minedItemID);
        return existing == null || (existing.amount + yieldPerCycle <= store.maxStackCapacity);
    }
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
            power.powerGeneration = 0; // Awalnya 0 sampai bahan bakar dimasukkan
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
        else
        {
            if (progress.Advance(deltaTime)) {
                power.powerGeneration = 0;
            }
        }
    }
}
[System.Serializable]
public class ConveyorModule : FacilityModule{
    private StoreModule store;
    public float transferCooldown = 0.5f; // Kecepatan belt (1 item per 0.5 detik)
    private float timer = 0f;

    public override void Initialize(FacilityObject facility)
    {
        base.Initialize(facility);
        store = owner.GetModule<StoreModule>();
    }

    public override void OnTick(float deltaTime)
    {
        if (store == null || store.inputSlots.Count == 0) return;

        timer += deltaTime;
        if (timer < transferCooldown) return;
        timer = 0f;

        // 1. Cari koordinat grid di depan arah hadap conveyor
        Vector2Int forwardDir = owner.RotationZ.GetOutputDirection();
        Vector2Int targetPos = owner.OriginGridPos + forwardDir;

        // 2. Cek apakah ada fasilitas di depan
        BaseSlot frontSlot = BaseSlotManager.Instance.GetSlotAt(targetPos);
        if (frontSlot == null || !frontSlot.isOccupied || frontSlot.placedFacility == null) return;

        StoreModule targetStore = frontSlot.placedFacility.GetModule<StoreModule>();
        if (targetStore == null) return;

        // 3. Coba dorong 1 item terdepan ke Input Store fasilitas tujuan
        ItemStack currentItem = store.inputSlots[0];
        if (targetStore.TryInsertInput(currentItem.itemID, 1))
        {
            store.TryConsumeInput(currentItem.itemID, 1);
        }
    }
}
[System.Serializable]
public class WorkerSlotModule : FacilityModule {
    public int maxWorkers = 2;
    public List<string> assignedWorkerIDs = new List<string>();
    public bool HasEmptySlot => assignedWorkerIDs.Count < maxWorkers;
    public bool TryAssignWorker(string workerID) {
        if (!HasEmptySlot || assignedWorkerIDs.Contains(workerID)) return false;
        assignedWorkerIDs.Add(workerID);
        return true;
    }

    public void RemoveWorker(string workerID) {
        assignedWorkerIDs.Remove(workerID);
    }

    public override void OnRemoved() {
        assignedWorkerIDs.Clear();
    }
}
[System.Serializable]
public class SocializeModule : FacilityModule {
    private WorkerSlotModule workerSlots;
    public float staminaRecoveryPerSecond = 5f;
    public float moodRecoveryPerSecond = 2f;

    public override void Initialize(FacilityObject facility)  {
        base.Initialize(facility);
        workerSlots = owner.GetModule<WorkerSlotModule>();
    }

    public override void OnTick(float deltaTime) {
        if (workerSlots == null || workerSlots.assignedWorkerIDs.Count == 0) return;

        // Kirim sinyal pemulihan stamina untuk setiap worker yang sedang bersosialisasi
        foreach (string workerID in workerSlots.assignedWorkerIDs) {
            // Bisa dihubungkan ke WorkerManager atau Facility_Notify
            // Contoh: Worker_Notify.RecoverStats(workerID, staminaRecoveryPerSecond * deltaTime, moodRecoveryPerSecond * deltaTime);
        }
    }
}
