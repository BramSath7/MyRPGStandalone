using UnityEngine;

public class Facility_Preview : MonoBehaviour {
    public static Facility_Preview Instance { get; private set; }
    [Header("Referensi")]
    public Facility_System facilitySystem;
    public GridHighlightController highlightController;
    public LineRenderer boundaryLine;

    public FacilityTemplate ActiveTemplate { get; private set; }
    public Vector3Int CurrentCell { get; private set; }
    public int CurrentRotationZ { get; private set; }
    public bool IsActive => previewObj != null && ActiveTemplate != null;
    public bool IsValidPlacement { get; private set; }

    private GameObject previewObj;
    private bool hasCurrentCell;

    private void Awake() {
        ResolveSystem();
    }

    private void Start() {
        ResolveSystem();
        UpdateBoundary();
    }

    private void OnEnable() {
        Facility_Notify.OnTemplateSelected += HandleTemplateSelected;
        Facility_Notify.OnTemplateDragBegin += HandleTemplateDragBegin;
        Facility_Notify.OnDragCellChanged += ShowAtCell;
        Facility_Notify.OnRotateRequested += Rotate;
        Facility_Notify.OnCancelRequested += ExitBuildMode;
        Facility_Notify.OnConfirmRequested += ConfirmPlacement;
        Facility_Notify.OnBaseLevelChanged += HandleBaseLevelChanged;
    }

    private void OnDisable() {
        Facility_Notify.OnTemplateSelected -= HandleTemplateSelected;
        Facility_Notify.OnTemplateDragBegin -= HandleTemplateDragBegin;
        Facility_Notify.OnDragCellChanged -= ShowAtCell;
        Facility_Notify.OnRotateRequested -= Rotate;
        Facility_Notify.OnCancelRequested -= ExitBuildMode;
        Facility_Notify.OnConfirmRequested -= ConfirmPlacement;
        Facility_Notify.OnBaseLevelChanged -= HandleBaseLevelChanged;
    }

    private void ResolveSystem()
    {
        if (facilitySystem == null)
            facilitySystem = Facility_System.Instance;
    }

    private void HandleTemplateSelected(FacilityTemplate template)
    {
        if (ActiveTemplate == template)
        {
            ExitBuildMode();
            return;
        }
        SelectTemplate(template, showImmediately: true);
    }

    private void HandleTemplateDragBegin(FacilityTemplate template, Vector2 _)
    {
        SelectTemplate(template, showImmediately: false);
    }

    public void SelectTemplate(FacilityTemplate template, bool showImmediately = true)
    {
        ActiveTemplate = template;
        CurrentRotationZ = 0;
        ClearPreview();

        if (!showImmediately || template == null) return;

        ResolveSystem();
        if (!hasCurrentCell && facilitySystem != null)
        {
            RectInt b = facilitySystem.GetCurrentBaseBounds();
            CurrentCell = new Vector3Int((b.xMin + b.xMax) / 2, (b.yMin + b.yMax) / 2, 0);
            hasCurrentCell = true;
        }

        if (hasCurrentCell)
            ShowAtCell(CurrentCell);
    }

    public void ShowAtCell(Vector3Int cellPos)
    {
        ResolveSystem();
        if (ActiveTemplate == null || facilitySystem == null || facilitySystem.grid == null || ActiveTemplate.prefab == null)
            return;

        CurrentCell = cellPos;
        hasCurrentCell = true;

        Vector2Int size = ActiveTemplate.GetRotatedSize(CurrentRotationZ);
        Vector3 worldPos = facilitySystem.grid.GetCenterWorldPos(cellPos, size);
        worldPos.z = 0f;
        Quaternion rot = Quaternion.Euler(0f, 0f, CurrentRotationZ);

        if (previewObj == null)
        {
            previewObj = Instantiate(ActiveTemplate.prefab, worldPos, rot);
            previewObj.SetupAsPreview(cellPos.y, ActiveTemplate.sortingLayer, facilitySystem.useDynamicYSorting);
        }
        else
        {
            previewObj.transform.SetPositionAndRotation(worldPos, rot);
        }

        IsValidPlacement = facilitySystem.CanOccupyArea((Vector2Int)cellPos, size);
        string reason = IsValidPlacement ? "Siap dibangun" : "Area terhalang";
        FacilityPreviewInfo info = FacilityModuleDetailFormatter.BuildPreviewInfo(
            ActiveTemplate,
            cellPos,
            size,
            CurrentRotationZ,
            IsValidPlacement,
            reason
        );

        previewObj.SetPreviewColor(IsValidPlacement);
        highlightController?.ShowHighlight(cellPos, size, ActiveTemplate.effectRadius, IsValidPlacement);
        Facility_Notify.PreviewChanged(true, IsValidPlacement);
        Facility_Notify.PreviewInfoChanged(info);
    }

    public void Rotate()
    {
        if (!IsActive || !ActiveTemplate.canRotate) return;
        CurrentRotationZ = (CurrentRotationZ - 90 + 360) % 360;
        ShowAtCell(CurrentCell);
    }

    public void ConfirmPlacement()
    {
        ResolveSystem();
        if (!IsActive || !IsValidPlacement || facilitySystem == null) return;

        FacilityObject placed = facilitySystem.PlaceFacility(
            ActiveTemplate,
            CurrentCell,
            CurrentRotationZ
        );

        if (placed != null)
        {
            placed.NotifyPlaced();
            ExitBuildMode();
        }
    }

    public void ClearPreview()
    {
        if (previewObj != null)
        {
            Destroy(previewObj);
            previewObj = null;
        }
        IsValidPlacement = false;
        highlightController?.ClearHighlight();
        Facility_Notify.PreviewChanged(false, false);
        Facility_Notify.PreviewInfoChanged(null);
    }

    public void ExitBuildMode()
    {
        ActiveTemplate = null;
        CurrentRotationZ = 0;
        ClearPreview();
    }

    private void HandleBaseLevelChanged(int newLevel)
    {
        ResolveSystem();
        facilitySystem?.SetBaseLevel(newLevel);
        UpdateBoundary();
    }

    public void UpdateBoundary()
    {
        ResolveSystem();
        if (boundaryLine == null || facilitySystem == null || facilitySystem.grid == null) return;
        RectInt b = facilitySystem.GetCurrentBaseBounds();
        boundaryLine.positionCount = 4;
        boundaryLine.loop = true;
        boundaryLine.SetPositions(new[] {
            facilitySystem.grid.CellToWorld(new Vector3Int(b.xMin, b.yMin, 0)),
            facilitySystem.grid.CellToWorld(new Vector3Int(b.xMax, b.yMin, 0)),
            facilitySystem.grid.CellToWorld(new Vector3Int(b.xMax, b.yMax, 0)),
            facilitySystem.grid.CellToWorld(new Vector3Int(b.xMin, b.yMax, 0))
        });
    }
}
