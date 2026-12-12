using System;
using UnityEngine;

public class Facility_Preview : MonoBehaviour {
    public static Facility_Preview instance;

    [Header("Referensi")]
    public Facility_System facilitySystem;
    public GridHighlightController highlightController;
    public LineRenderer boundaryLine;

    public FacilityTemplate ActiveTemplate { get; private set; }
    public Vector3Int CurrentCell { get; private set; }
    public int CurrentRotationZ { get; private set; }
    public bool IsActive => previewObj != null && ActiveTemplate != null;
    public bool IsValidPlacement { get; private set; }

    public event Action<bool, bool> OnPreviewStateChanged;
    public event Action<FacilityPreviewInfo?> OnPreviewInfoChanged;

    private GameObject previewObj;

    private void Awake()
    {
        instance = this;
        if (facilitySystem == null)
            facilitySystem = Facility_System.Instance;
    }

    private void Start()
    {
        UpdateBoundary();
    }

    public void SelectTemplate(FacilityTemplate template)
    {
        ActiveTemplate = template;
        CurrentRotationZ = 0;
        ClearPreview();
    }

    public void ShowAtCell(Vector3Int cellPos)
    {
        if (ActiveTemplate == null || facilitySystem == null) return;

        CurrentCell = cellPos;
        Vector2Int size = ActiveTemplate.GetRotatedSize(CurrentRotationZ);
        Vector3 worldPos = facilitySystem.grid.GetCenterWorldPos(cellPos, size);
        Quaternion rot = Quaternion.Euler(0, 0, CurrentRotationZ);

        if (previewObj == null)        {
            previewObj = Instantiate(ActiveTemplate.prefab, worldPos, rot);
            previewObj.SetupAsPreview(cellPos.y, ActiveTemplate.sortingLayer, facilitySystem.useDynamicYSorting);
        }
        else  {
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
        OnPreviewStateChanged?.Invoke(true, IsValidPlacement);
        OnPreviewInfoChanged?.Invoke(info);
    }

    public void Rotate()
    {
        if (!IsActive || !ActiveTemplate.canRotate) return;
        CurrentRotationZ = (CurrentRotationZ - 90) % 360;
        ShowAtCell(CurrentCell);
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
        OnPreviewStateChanged?.Invoke(false, false);
        OnPreviewInfoChanged?.Invoke(null);
    }

    public void ExitBuildMode()
    {
        ActiveTemplate = null;
        CurrentRotationZ = 0;
        ClearPreview();
    }

    public void UpdateBoundary()
    {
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
