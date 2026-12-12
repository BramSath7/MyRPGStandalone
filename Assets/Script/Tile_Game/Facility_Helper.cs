using System;
using System.Text;
using UnityEngine;

public static class FacilityModuleDetailFormatter
{
    // 1. Sebelum object dipasang (sumber: FacilityTemplate)
    public static FacilityPreviewInfo BuildPreviewInfo(
        FacilityTemplate template,
        Vector3Int cellPos,
        Vector2Int rotatedSize,
        int rotationZ,
        bool isValid,
        string reason
    )
    {
        return new FacilityPreviewInfo
        {
            template = template,
            cellPos = cellPos,
            rotatedSize = rotatedSize,
            rotationZ = rotationZ,
            isValid = isValid,
            reason = reason,
            moduleDetails = BuildTemplateModuleText(template)
        };
    }

    // 2. Setelah object dipasang (sumber: FacilityObject & modul aktifnya)
    public static FacilityObjectPreviewInfo BuildObjectPreviewInfo(FacilityObject facility)
    {
        Vector2Int size = facility.TemplateData.GetRotatedSize(facility.RotationZ);
        return new FacilityObjectPreviewInfo
        {
            facility = facility,
            originCell = facility.OriginGridPos,
            rotatedSize = size,
            rotationZ = facility.RotationZ,
            moduleDetails = BuildInstalledModuleText(facility)
        };
    }

    public static string BuildTemplateModuleText(FacilityTemplate template)
    {
        if (template == null) return string.Empty;

        StringBuilder sb = new();
        switch (template.Type)
        {
            case FacilityType.Extractor:
                AppendStore(sb, template.StorageCapacity);
                AppendProgress(sb, template.ProcessDuration);
                AppendPower(sb, 0f, template.PowerConsumption);
                sb.AppendLine("• Extractor: Menghasilkan resource otomatis");
                break;

            case FacilityType.Processor:
                AppendStore(sb, template.StorageCapacity);
                AppendProgress(sb, template.ProcessDuration);
                AppendPower(sb, 0f, template.PowerConsumption);
                sb.AppendLine($"• Mixer: Durasi racik {template.ProcessDuration}s");
                break;

            case FacilityType.Generator:
                AppendStore(sb, template.StorageCapacity);
                AppendProgress(sb, template.ProcessDuration);
                AppendPower(sb, template.powerGeneration, 0f);
                sb.AppendLine("• Generator: Mengubah bahan bakar jadi daya");
                break;

            case FacilityType.Storage:
                AppendStore(sb, template.StorageCapacity);
                break;

            case FacilityType.Logistics:
                AppendStore(sb, 1);
                sb.AppendLine("• Conveyor: Transfer item antar slot");
                break;

            case FacilityType.Socialize:
                AppendWorkerSlot(sb, template.WorkerSlot);
                sb.AppendLine("• Socialize: Pemulihan stamina pekerja");
                break;

            case FacilityType.Habitation:
                AppendWorkerSlot(sb, template.WorkerSlot);
                break;

            case FacilityType.Command:
                AppendStore(sb, template.StorageCapacity);
                AppendPower(sb, template.powerGeneration, 0f);
                break;
        }

        return sb.ToString().TrimEnd();
    }

    public static string BuildInstalledModuleText(FacilityObject facility)
    {
        if (facility == null) return string.Empty;

        StringBuilder sb = new();

        StoreModule store = facility.GetModule<StoreModule>();
        if (store != null)
            AppendStore(sb, store.maxStackCapacity);

        ProgressModule progress = facility.GetModule<ProgressModule>();
        if (progress != null)
            AppendProgress(sb, progress.targetDuration);

        PowerModule power = facility.GetModule<PowerModule>();
        if (power != null)
            AppendPower(sb, power.powerGeneration, power.powerConsumption);

        WorkerSlotModule worker = facility.GetModule<WorkerSlotModule>();
        if (worker != null)
            AppendWorkerSlot(sb, worker.maxWorkers);

        if (facility.GetModule<ExtractorModule>() != null)
            sb.AppendLine("• Extractor: Aktif");
        if (facility.GetModule<MixerModule>() is MixerModule mixer)
            sb.AppendLine($"• Mixer: Durasi racik {mixer.craftDuration}s");
        if (facility.GetModule<GeneratorModule>() != null)
            sb.AppendLine("• Generator: Aktif");
        if (facility.GetModule<ConveyorModule>() != null)
            sb.AppendLine("• Conveyor: Aktif");
        if (facility.GetModule<SocializeModule>() != null)
            sb.AppendLine("• Socialize: Aktif");

        return sb.ToString().TrimEnd();
    }

    private static void AppendStore(StringBuilder sb, int capacity)
    {
        sb.AppendLine($"• Store: Kapasitas {capacity} stack");
    }

    private static void AppendProgress(StringBuilder sb, float duration)
    {
        sb.AppendLine($"• Progress: Siklus {duration}s");
    }

    private static void AppendPower(StringBuilder sb, float generation, float consumption)
    {
        if (generation > 0f)
            sb.AppendLine($"• Power: +{generation} daya");
        if (consumption > 0f)
            sb.AppendLine($"• Power: -{consumption} daya");
    }

    private static void AppendWorkerSlot(StringBuilder sb, int maxWorkers)
    {
        sb.AppendLine($"• WorkerSlot: Maks {maxWorkers} pekerja");
    }
}

public static class Facility_Notify
{
    public static event Action<bool, bool> OnPreviewChanged;
    public static event Action<FacilityObject> OnFacilityInspected;
    public static event Action<FacilityTemplate> onSelectCallback;
    public static event Action<FacilityTemplate, Vector2> onBeginDragCallback;
    public static event Action<Vector2> OnDragCallback;
    public static event Action<Vector2> OnEndDragCallback;
    //

    public static event Action OnConfirmRequested;
    public static event Action OnRotateRequested;
    public static event Action OnCancelRequested;
    public static event Action<int> OnBaseLevelChanged;
    //
    public static void InspectFacility(FacilityObject facility)
        => OnFacilityInspected?.Invoke(facility);
    public static void PreviewChanged(bool isActive, bool isValid)
        => OnPreviewChanged?.Invoke(isActive, isValid);
    public static void Select(this FacilityTemplate template)
        => onSelectCallback?.Invoke(template);
    public static void Begin(this FacilityTemplate template, Vector2 screenPos)
        => onBeginDragCallback?.Invoke(template, screenPos);
    public static void Drag(Vector2 screenPos)
        => OnDragCallback?.Invoke(screenPos);
    public static void End(Vector2 screenPos)
        => OnEndDragCallback?.Invoke(screenPos);
    public static void RequestConfirm()
        => OnConfirmRequested?.Invoke();
    public static void RequestRotate()
        => OnRotateRequested?.Invoke();
    public static void RequestCancel()
        => OnCancelRequested?.Invoke();
    public static void NotifyBaseLevelUp(int newLevel)
        => OnBaseLevelChanged?.Invoke(newLevel);
    //
    public static void SetupAsPreview(this GameObject previewObj, int cellY, string layerName, bool useDynamicYSorting)
    {
        foreach (var col in previewObj.GetComponentsInChildren<Collider2D>())
            col.enabled = false;

        if (previewObj.TryGetComponent(out FacilityObject facilityComp))
            facilityComp.enabled = false;

        previewObj.ApplyVisualSorting(cellY, layerName, useDynamicYSorting);

        foreach (var sr in previewObj.GetComponentsInChildren<SpriteRenderer>())
            sr.sortingOrder += 5;
    }
}