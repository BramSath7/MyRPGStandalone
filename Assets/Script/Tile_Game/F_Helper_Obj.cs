using System.Collections.Generic;
using UnityEngine;

public static class F_Helper_Obj {
    public static void SetupModules(this FacilityType type, FacilityObject facility, FacilityTemplate template) {
        if (facility == null || template == null) return;

        switch (type) {
            case FacilityType.Extractor:
                facility.AddModule(new StoreModule { maxStackCapacity = template.StorageCapacity });
                facility.AddModule(new ProgressModule { targetDuration = template.ProcessDuration });
                facility.AddModule(new PowerModule { powerConsumption = template.PowerConsumption });
                facility.AddModule(new ExtractorModule { minedItemID = template.MinedID, yieldPerCycle = template.yieldPerCycle });
                break;

            case FacilityType.Processor:
                facility.AddModule(new StoreModule { maxStackCapacity = template.StorageCapacity });
                facility.AddModule(new ProgressModule { targetDuration = template.ProcessDuration });
                facility.AddModule(new PowerModule { powerConsumption = template.PowerConsumption });
                facility.AddModule(new MixerModule { craftDuration = template.ProcessDuration });
                break;

            case FacilityType.Generator:
                facility.AddModule(new StoreModule { maxStackCapacity = template.StorageCapacity });
                facility.AddModule(new ProgressModule { targetDuration = template.ProcessDuration });
                facility.AddModule(new PowerModule { powerGeneration = template.powerGeneration });
                facility.AddModule(new GeneratorModule());
                break;

            case FacilityType.Storage:
                facility.AddModule(new StoreModule { maxStackCapacity = template.StorageCapacity });
                break;

            case FacilityType.Logistics:
                facility.AddModule(new StoreModule { maxStackCapacity = 1 });
                facility.AddModule(new ConveyorModule());
                break;

            case FacilityType.Socialize:
                facility.AddModule(new WorkerSlotModule { maxWorkers = template.WorkerSlot });
                facility.AddModule(new SocializeModule());
                break;

            case FacilityType.Habitation:
                facility.AddModule(new WorkerSlotModule { maxWorkers = template.WorkerSlot });
                break;

            case FacilityType.Command:
                facility.AddModule(new StoreModule { maxStackCapacity = template.StorageCapacity });
                facility.AddModule(new PowerModule { powerGeneration = template.powerGeneration });
                facility.AddModule(new DepotModule());
                break;
        }
    }
    public static List<FacilityPickerOption> BuildPickerOptions(this FacilityType type, FacilityObject target, System.Action onChanged)    {
        List<FacilityPickerOption> options = new();
        if (target == null || target.TemplateData == null) return options;

        switch (type) {
            case FacilityType.Processor:
                int level = Facility_System.Instance != null ? Facility_System.Instance.currentBaseLevel : 1;
                foreach (FacilityBlueprint bp in target.TemplateData.GetAvailableBlueprints(level)) {
                    FacilityBlueprint captured = bp;
                    options.Add(new FacilityPickerOption(captured.Name, () => {
                        if (target.TrySelectBlueprint(captured)) onChanged?.Invoke();
                    }));
                }
                break;
            case FacilityType.Socialize:
            case FacilityType.Habitation:
                // Tempat isi daftar unit yang tersedia untuk di-assign
                break;
        }

        return options;
    }
    public static List<FacilityPickerOption> BuildInsertItemOptions(this FacilityObject target, System.Action onChanged) {
        List<FacilityPickerOption> options = new();
        var inv = A_Inventory.Instance;
        StoreModule store = target != null ? target.GetModule<StoreModule>() : null;
        if (store == null || inv == null) return options;

        foreach (var kv in inv.Items) {
            string key = kv.Key;
            ItemCollection entry = kv.Value;
            if (entry == null || entry.Current <= 0) continue;

            options.Add(new FacilityPickerOption($"{entry.Name} (x{entry.Current})", () => {
                if (!inv.Spend(key, 1)) return;
                if (store.TryInsertInput(key, 1))
                    onChanged?.Invoke();
                else
                    inv.Add(key, 1);
            }));
        }
        return options;
    }
    public static List<FacilityPickerOption> BuildDepotOutputOptions(this FacilityObject target, int slotIndex, System.Action onChanged) {
        List<FacilityPickerOption> options = new();
        DepotModule depot = target != null ? target.GetModule<DepotModule>() : null;
        var inv = A_Inventory.Instance;
        if (depot == null || inv == null) return options;

        options.Add(new FacilityPickerOption("Kosongkan Output", () =>
        {
            depot.SetOutputItem(slotIndex, "");
            onChanged?.Invoke();
        }));

        foreach (var kv in inv.Items)
        {
            string key = kv.Key;
            ItemCollection entry = kv.Value;
            if (entry == null || entry.Current <= 0) continue;

            options.Add(new FacilityPickerOption($"{entry.Name} (x{entry.Current})", () =>
            {
                depot.SetOutputItem(slotIndex, key);
                onChanged?.Invoke();
            }));
        }
        return options;
    }

    public static bool TryTakeOutputSlot(this FacilityObject target, int slotIndex) {
        var inv = A_Inventory.Instance;
        StoreModule store = target != null ? target.GetModule<StoreModule>() : null;
        if (store == null || inv == null) return false;
        if (slotIndex < 0 || slotIndex >= store.outputSlots.Count) return false;

        ItemStack stack = store.outputSlots[slotIndex];
        if (stack == null || string.IsNullOrEmpty(stack.itemID) || stack.amount <= 0)
            return false;

        string itemID = stack.itemID;
        int added = inv.Add(itemID, stack.amount);
        if (added <= 0) return false;

        if (!store.TryConsumeOutput(itemID, added)) {
            inv.Spend(itemID, added);
            return false;
        }

        return true;
    }
}
