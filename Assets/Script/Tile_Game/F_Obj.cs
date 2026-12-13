using System;
using System.Collections.Generic;
using UnityEngine;

public class FacilityObject : MonoBehaviour {
    public FacilityTemplate TemplateData { get; private set; }
    public Vector2Int OriginGridPos { get; private set; }
    public int RotationZ { get; private set; }
    public bool IsSelected { get; private set; }
    public FacilityIndicator Indicator { get; private set; }
    public bool IsFacilityActive { get; private set; } = true;

    private readonly Dictionary<Type, FacilityModule> modules = new();

    public void Initialize(FacilityTemplate template, Vector2Int originPos, int rotationZ){
        TemplateData = template;
        OriginGridPos = originPos;
        RotationZ = rotationZ;
        IsSelected = false;

        Indicator = GetComponent<FacilityIndicator>();
        Indicator?.HideAll();

        SetupModules(template);
    }
    public void AddModule<T>(T module) where T : FacilityModule
    {
        module.Initialize(this);
        modules[typeof(T)] = module;
    }
    public T GetModule<T>() where T : FacilityModule
    {
        if (modules.TryGetValue(typeof(T), out FacilityModule module))
            return module as T;
        return null;
    }
    public void SetSelected(bool selected) {
        if (IsSelected == selected) return;
        IsSelected = selected;
        Indicator?.SetActive(IndicatorType.Selected, selected);
    }
    public bool TrySelectBlueprint(FacilityBlueprint blueprint) {
        if (TemplateData == null) return false;
        if (blueprint != null && blueprint.requiredFacilityType != TemplateData.Type)
            return false;

        var mixer = GetModule<MixerModule>();
        if (mixer == null) return false;

        mixer.SetBlueprint(blueprint);
        return true;
    }
    public void SetActiveFacility(bool active) {
        if (IsFacilityActive == active) return;
        IsFacilityActive = active;
        Indicator?.SetActive(IndicatorType.Working, active);
    }
    public void TickFacility(float dt) {
        if (!IsFacilityActive) return;
        foreach (var module in modules.Values) {
            module.OnTick(dt);
        }
    }
    private void SetupModules(FacilityTemplate template)
    {
        modules.Clear();
        switch (template.Type)
        {
            case FacilityType.Extractor:
                // Tambang butuh penyimpanan output, timer gali, penghasil resource, dan konsumsi listrik
                AddModule(new StoreModule { maxStackCapacity = template.StorageCapacity });
                AddModule(new ProgressModule { targetDuration = template.ProcessDuration });
                AddModule(new PowerModule { powerConsumption = template.PowerConsumption });
                AddModule(new ExtractorModule());
                break;
            case FacilityType.Processor:
                // Mesin pengolah (Smelter/Mixer) butuh input-output, timer, listrik, dan logika resep
                AddModule(new StoreModule { maxStackCapacity = template.StorageCapacity });
                AddModule(new ProgressModule { targetDuration = template.ProcessDuration });
                AddModule(new PowerModule { powerConsumption = template.PowerConsumption });
                AddModule(new MixerModule { craftDuration = template.ProcessDuration });
                break;
            case FacilityType.Generator:
                // Generator butuh penyimpanan bahan bakar (input), timer bakar, dan penghasil listrik
                AddModule(new StoreModule { maxStackCapacity = template.StorageCapacity });
                AddModule(new ProgressModule { targetDuration = template.ProcessDuration });
                AddModule(new PowerModule { powerGeneration = template.powerGeneration });
                AddModule(new GeneratorModule());
                break;
            case FacilityType.Storage:
                // Gudang hanya butuh penyimpanan berkapasitas besar tanpa timer atau listrik
                AddModule(new StoreModule { maxStackCapacity = template.StorageCapacity });
                break;
            case FacilityType.Logistics:
                // Conveyor / Splitter hanya butuh kapasitas kecil (misal 1 item per slot) & modul transfer
                AddModule(new StoreModule { maxStackCapacity = 1 });
                AddModule(new ConveyorModule());
                break;
            case FacilityType.Socialize:
                // Lounge / Cafeteria tidak pakai conveyor item, tapi pakai slot karakter & pemulihan stamina
                AddModule(new WorkerSlotModule { maxWorkers = template.WorkerSlot });
                AddModule(new SocializeModule());
                break;
            case FacilityType.Habitation:
                // Dormitory menambah batas populasi/slot istirahat pekerja
                AddModule(new WorkerSlotModule { maxWorkers = template.WorkerSlot });
                break;
            case FacilityType.Command:
                // Pusat Base punya penyimpanan besar & suplai daya awal untuk markas
                AddModule(new StoreModule { maxStackCapacity = template.StorageCapacity });
                AddModule(new PowerModule { powerGeneration = template.powerGeneration });
                AddModule(new DepotModule());
                break;
        }
    }
    public virtual void OnFacilityRemoved() {
        SetSelected(false);
        Indicator?.HideAll();
        foreach (var module in modules.Values)
            module.OnRemoved();
        modules.Clear();
    }
}
