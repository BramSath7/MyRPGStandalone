using System.Collections.Generic;
using UnityEngine;

public class Facility_System : MonoBehaviour
{
    public static Facility_System Instance { get; private set; }

    [Header("Referensi Grid")]
    public Grid grid;
    public bool useDynamicYSorting = true;

    [Header("Katalog Fasilitas")]
    public List<FacilityTemplate> facilityCatalog = new();

    [Header("Pengaturan Limit Grid Base")]
    public Vector2Int baseOriginCenter = Vector2Int.zero;
    public int currentBaseLevel = 1;
    public int initialBaseRadius = 3;
    public int radiusIncreasePerLevel = 1;

    private readonly Dictionary<Vector2Int, BaseSlot> slotMap = new();
    private readonly HashSet<FacilityObject> tickedFacilities = new();
    private float tickTimer = 0f;
    private const float TICK_INTERVAL = 0.1f;

    private void Awake()
    {
        Instance = this;
        if (grid == null)
            grid = FindFirstObjectByType<Grid>();
    }

    private void OnEnable()
    {
        Facility_Notify.OnBaseLevelChanged += SetBaseLevel;
    }

    private void OnDisable()
    {
        Facility_Notify.OnBaseLevelChanged -= SetBaseLevel;
    }

    private void Update()
    {
        tickTimer += Time.deltaTime;
        if (tickTimer >= TICK_INTERVAL)
        {
            TickAllFacilities(tickTimer);
            tickTimer = 0f;
        }
    }

    public bool CanOccupyArea(Vector2Int origin, Vector2Int size)
    {
        RectInt bounds = GetCurrentBaseBounds();

        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                Vector2Int checkPos = new Vector2Int(origin.x + x, origin.y + y);
                if (!bounds.Contains(checkPos))
                    return false;
                if (slotMap.TryGetValue(checkPos, out BaseSlot slot) && slot.isOccupied)
                    return false;
            }
        }
        return true;
    }

    public FacilityObject PlaceFacility(FacilityTemplate template, Vector3Int cellPos, int rotationZ)
    {
        if (template == null || template.prefab == null || grid == null) return null;

        Vector2Int originKey = new Vector2Int(cellPos.x, cellPos.y);
        Vector2Int rotatedSize = template.GetRotatedSize(rotationZ);
        if (!CanOccupyArea(originKey, rotatedSize)) return null;

        Vector3 spawnPos = grid.GetCenterWorldPos(cellPos, rotatedSize);
        spawnPos.z = 0f;
        Quaternion spawnRot = Quaternion.Euler(0, 0, rotationZ);
        GameObject spawnedObj = Instantiate(template.prefab, spawnPos, spawnRot);
        spawnedObj.ApplyVisualSorting(cellPos.y, template.sortingLayer, useDynamicYSorting);

        if (!spawnedObj.TryGetComponent(out FacilityObject comp))
            comp = spawnedObj.AddComponent<FacilityObject>();
        comp.Initialize(template, originKey, rotationZ);

        OccupyArea(originKey, rotatedSize, comp);
        comp.NotifyPlaced();
        return comp;
    }

    public bool RemoveFacilityAt(Vector2Int gridPos, out FacilityObject removedFacility)
    {
        removedFacility = null;
        if (!slotMap.TryGetValue(gridPos, out BaseSlot targetSlot) || !targetSlot.isOccupied)
            return false;

        FacilityObject facility = targetSlot.placedFacility;
        Vector2Int rotatedSize = facility.TemplateData.GetRotatedSize(facility.RotationZ);
        Vector2Int origin = targetSlot.originPosition;

        for (int x = 0; x < rotatedSize.x; x++)
        {
            for (int y = 0; y < rotatedSize.y; y++)
            {
                Vector2Int checkPos = new Vector2Int(origin.x + x, origin.y + y);
                if (slotMap.ContainsKey(checkPos))
                    slotMap[checkPos].Clear();
            }
        }

        removedFacility = facility;
        facility.OnFacilityRemoved();
        facility.NotifyRemoved();
        Destroy(facility.gameObject);
        return true;
    }

    private void OccupyArea(Vector2Int origin, Vector2Int size, FacilityObject facility)
    {
        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                Vector2Int targetPos = new Vector2Int(origin.x + x, origin.y + y);
                if (!slotMap.ContainsKey(targetPos))
                    slotMap[targetPos] = new BaseSlot(targetPos);
                slotMap[targetPos].Occupy(facility, origin);
            }
        }
    }

    public void SetBaseLevel(int newLevel)
    {
        currentBaseLevel = Mathf.Max(1, newLevel);
    }

    public RectInt GetCurrentBaseBounds()
    {
        return G_Helper_Scene.CalculateBaseBounds(
            baseOriginCenter,
            currentBaseLevel,
            initialBaseRadius,
            radiusIncreasePerLevel
        );
    }

    public BaseSlot GetSlotAt(Vector2Int gridPos)
        => slotMap.TryGetValue(gridPos, out var slot) ? slot : null;

    public FacilityObject GetFacilityAt(Vector2Int gridPos)
    {
        BaseSlot slot = GetSlotAt(gridPos);
        return (slot != null && slot.isOccupied) ? slot.placedFacility : null;
    }

    private void TickAllFacilities(float dt)
    {
        tickedFacilities.Clear();
        foreach (var slot in slotMap.Values)
        {
            if (slot.isOccupied && slot.placedFacility != null && tickedFacilities.Add(slot.placedFacility))
            {
                slot.placedFacility.TickFacility(dt);
            }
        }
    }
}
