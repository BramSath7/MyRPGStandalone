using System;
using UnityEngine;

public static class Facility_Notify {
    // Object & Inspect
    public static event Action<FacilityObject> OnFacilityInspected;
    public static event Action<FacilityObject> OnFacilityPlaced;
    public static event Action<FacilityObject> OnFacilityRemoved;
    public static event Action<FacilityObject> OnFacilityRelocateBegin; 
    public static event Action<FacilityObject> OnFacilityMoved;        
    public static void InspectFacility(this FacilityObject facility)
        => OnFacilityInspected?.Invoke(facility);
    public static void NotifyPlaced(this FacilityObject facility)
        => OnFacilityPlaced?.Invoke(facility);
    public static void NotifyRemoved(this FacilityObject facility)
        => OnFacilityRemoved?.Invoke(facility);
    public static void BeginRelocate(this FacilityObject facility)      
        => OnFacilityRelocateBegin?.Invoke(facility);
    public static void NotifyMoved(this FacilityObject facility)      
        => OnFacilityMoved?.Invoke(facility);
    // Input UI -> System
    public static event Action<FacilityTemplate> OnTemplateSelected;
    public static event Action<FacilityTemplate, Vector2> OnTemplateDragBegin;
    public static event Action<Vector2> OnTemplateDragMove;
    public static event Action<Vector2> OnTemplateDragEnd;

    public static void Select(this FacilityTemplate template)
        => OnTemplateSelected?.Invoke(template);
    public static void Begin(this FacilityTemplate template, Vector2 screenPos)
        => OnTemplateDragBegin?.Invoke(template, screenPos);
    public static void Drag(Vector2 screenPos)
        => OnTemplateDragMove?.Invoke(screenPos);
    public static void End(Vector2 screenPos)
        => OnTemplateDragEnd?.Invoke(screenPos);

    // Input Grid -> Preview / UI
    public static event Action<Vector3Int> OnCellTapped;
    public static event Action<Vector3Int> OnDragCellChanged;
    public static event Action<Vector3Int> OnDragEnded;
    public static event Action<Vector3Int> OnCellLongPressed;
    public static void CellLongPressed(Vector3Int cell) 
        => OnCellLongPressed?.Invoke(cell);
    public static void CellTapped(Vector3Int cell)
        => OnCellTapped?.Invoke(cell);
    public static void DragCellChanged(Vector3Int cell)
        => OnDragCellChanged?.Invoke(cell);
    public static void DragEnded(Vector3Int cell)
        => OnDragEnded?.Invoke(cell);

    // State Preview -> UI
    public static event Action<bool, bool> OnPreviewChanged;
    public static void PreviewChanged(bool isActive, bool isValid)
        => OnPreviewChanged?.Invoke(isActive, isValid);

    // Kontrol Placement & Base
    public static event Action OnConfirmRequested;
    public static event Action OnRotateRequested;
    public static event Action OnCancelRequested;
    public static event Action<int> OnBaseLevelChanged;

    public static void RequestConfirm() => OnConfirmRequested?.Invoke();
    public static void RequestRotate() => OnRotateRequested?.Invoke();
    public static void RequestCancel() => OnCancelRequested?.Invoke();
    public static void NotifyBaseLevelUp(int newLevel) => OnBaseLevelChanged?.Invoke(newLevel);
    public static event Action<FacilityPreviewInfo?> OnPreviewInfoChanged;
    public static void PreviewInfoChanged(FacilityPreviewInfo? info)
        => OnPreviewInfoChanged?.Invoke(info);
}
