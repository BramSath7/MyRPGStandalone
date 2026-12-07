using System;
using UnityEngine;

public static class Facility_Notify {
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
    public static Vector2Int GetRotatedSize(this FacilityTemplate template, int rotationZ)
    {
        if (template == null) return Vector2Int.one;
        bool isRotated = Mathf.Abs(rotationZ % 180) == 90;
        return isRotated ? new Vector2Int(template.size.y, template.size.x) : template.size;
    }
    public static Vector3 GetCenterWorldPos(this Grid grid, Vector3Int originCell, Vector2Int size)
    {
        Vector3 baseCenter = grid.GetCellCenterWorld(originCell);
        return baseCenter + new Vector3(
            (size.x - 1) * grid.cellSize.x * 0.5f,
            (size.y - 1) * grid.cellSize.y * 0.5f,
            0f
        );
    }
    public static RectInt CalculateBaseBounds(Vector2Int center, int level, int initialRadius, int radiusPerLevel)
    {
        int currentRadius = initialRadius + ((Mathf.Max(1, level) - 1) * radiusPerLevel);
        int size = (currentRadius * 2) + 1;
        return new RectInt(center.x - currentRadius, center.y - currentRadius, size, size);
    }
    public static void ApplyVisualSorting(this GameObject obj, int cellY, string layerName, bool useDynamicYSorting)
    {
        foreach (var sr in obj.GetComponentsInChildren<SpriteRenderer>())
        {
            sr.sortingLayerName = layerName;
            sr.sortingOrder = useDynamicYSorting ? (-cellY * 10 + sr.sortingOrder) : (sr.sortingOrder + 1);
        }
    }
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
    public static void SetPreviewColor(this GameObject previewObj, bool canPlace)
    {
        Color indicatorColor = canPlace ? new Color(0.3f, 1f, 0.3f, 0.6f) : new Color(1f, 0.3f, 0.3f, 0.6f);
        foreach (var sr in previewObj.GetComponentsInChildren<SpriteRenderer>())
            sr.color = indicatorColor;
    }
    // Asumsi default sprite menghadap ke Atas (0, 1). Ubah ke Vector2Int.right jika sprite default menghadap ke Kanan.
    public static Vector2Int GetOutputDirection(this int rotationZ)
    {
        int normalized = ((rotationZ % 360) + 360) % 360;
        switch (normalized)
        {
            case 0: return Vector2Int.up;    // Atas (0, 1)
            case 270: return Vector2Int.right; // Kanan (1, 0) -> hasil putar -90 derajat
            case 180: return Vector2Int.down;  // Bawah (0, -1) -> hasil putar -180 derajat
            case 90: return Vector2Int.left;  // Kiri (-1, 0) -> hasil putar -270 derajat
            default: return Vector2Int.up;
        }
    }
}
[System.Serializable]
public class BaseSlot {
    public Vector2Int gridPosition;
    public bool isOccupied;
    public FacilityObject placedFacility; // Merujuk langsung ke script object-nya
    public Vector2Int originPosition;

    public BaseSlot(Vector2Int pos) {
        gridPosition = pos;
        isOccupied = false;
    }

    public void Occupy(FacilityObject facility, Vector2Int origin) {
        isOccupied = true;
        placedFacility = facility;
        originPosition = origin;
    }

    public void Clear() {
        isOccupied = false;
        placedFacility = null;
    }
}

[System.Serializable]
public class FacilityTemplate {
    public string FacilityID;
    public string FacilityName;
    public FacilityType Type;
    public Sprite uiIcon;
    public GameObject prefab;
    [Header("Ukuran & Visual")]
    public Vector2Int size = Vector2Int.one;
    public string sortingLayer = "Buildings";
    public bool canRotate = true;
    public int effectRadius = 0;
    [Header("Modules")]
    public int StorageCapacity = 50;
    public float ProcessDuration = 2f;
    public int powerGeneration = 0;
    public int PowerConsumption = 10;
    public int WorkerSlot = 2;
}
public enum FacilityType { 
    Extractor,  Processor, Logistics, Storage,  
    Socialize, Habitation, Medical,
    Generator,Command, Research,
    Defense, Beacon
}