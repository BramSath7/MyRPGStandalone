using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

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
    public bool CanOccupyArea(Vector2Int origin, Vector2Int size, FacilityObject ignoreFacility = null, PhenomenonType requiredPhenomenon = PhenomenonType.None) {
        RectInt bounds = GetCurrentBaseBounds();

        for (int x = 0; x < size.x; x++) {
            for (int y = 0; y < size.y; y++) {
                Vector2Int checkPos = new Vector2Int(origin.x + x, origin.y + y);
                if (!bounds.Contains(checkPos))
                    return false;

                slotMap.TryGetValue(checkPos, out BaseSlot slot);

                if (slot != null && slot.isOccupied) {
                    if (ignoreFacility != null && slot.placedFacility == ignoreFacility)
                        continue;
                    return false;
                }

                PhenomenonType slotPhenomenon = slot != null ? slot.Req : PhenomenonType.None;

                // 1. Jika fasilitas butuh fenomena khusus (misal: MineralVein), tile wajib punya fenomena itu
                if (requiredPhenomenon != PhenomenonType.None && slotPhenomenon != requiredPhenomenon)
                    return false;
                // 2. Jika fasilitas biasa (None), cegah agar tidak menimpa/menutup node sumber daya
                if (requiredPhenomenon == PhenomenonType.None && slotPhenomenon != PhenomenonType.None)
                    return false;
            }
        }
        return true;
    }
    public void ScanPhenomenonTilemap(Tilemap phenomenonTilemap) {
        if (phenomenonTilemap == null) return;

        foreach (Vector3Int pos in phenomenonTilemap.cellBounds.allPositionsWithin) {
            if (phenomenonTilemap.GetTile(pos) is PhenomenonTile pTile && pTile.phenomenonType != PhenomenonType.None) {
                EnvironmentNode node = new EnvironmentNode {
                    Type = pTile.phenomenonType,
                    ResourceID = pTile.resourceID,
                    YieldMultiplier = pTile.yieldMultiplier,
                    RemainingAmount = pTile.defaultAmount
                };
                SetEnvironmentNodeAt(new Vector2Int(pos.x, pos.y), node);
            }
        }
    }
    public void SetEnvironmentNodeAt(Vector2Int gridPos, EnvironmentNode newNode) {
        if (!slotMap.ContainsKey(gridPos))
            slotMap[gridPos] = new BaseSlot(gridPos);
        slotMap[gridPos].node = newNode;
    }
    public FacilityObject PlaceFacility(FacilityTemplate template, Vector3Int cellPos, int rotationZ) {
        if (template == null || template.prefab == null || grid == null) return null;

        Vector2Int originKey = new Vector2Int(cellPos.x, cellPos.y);
        Vector2Int rotatedSize = template.GetRotatedSize(rotationZ);
        if (!CanOccupyArea(originKey, rotatedSize, null, template.Req)) return null;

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
    public FacilityObject ReplaceFacility(FacilityObject oldFacility, FacilityTemplate newTemplate, int? overrideRotationZ = null) {
        if (oldFacility == null || newTemplate == null || newTemplate.prefab == null || grid == null)
            return null;

        Vector2Int originKey = oldFacility.OriginGridPos;
        int targetRotation = overrideRotationZ ?? oldFacility.RotationZ;
        Vector2Int newRotatedSize = newTemplate.GetRotatedSize(targetRotation);

        // 1. Validasi dulu apakah area muat (mengabaikan tile milik oldFacility)
        if (!CanOccupyArea(originKey, newRotatedSize, oldFacility, newTemplate.Req))
            return null;

        // 2. Hapus fasilitas lama setelah dipastikan area pengganti valid
        if (!RemoveFacilityAt(originKey, out _))
            return null;

        // 3. Pasang fasilitas baru di OriginGridPos yang sama
        Vector3Int cellPos = new Vector3Int(originKey.x, originKey.y, 0);
        return PlaceFacility(newTemplate, cellPos, targetRotation);
    }
    public bool MoveFacility(FacilityObject facility, Vector3Int newCellPos, int newRotationZ) {
        if (facility == null || facility.TemplateData == null || grid == null)
            return false;

        Vector2Int newOrigin = new Vector2Int(newCellPos.x, newCellPos.y);
        Vector2Int newRotatedSize = facility.TemplateData.GetRotatedSize(newRotationZ);

        // 1. Cek apakah area baru muat (abaikan tile lama milik facility ini)
        if (!CanOccupyArea(newOrigin, newRotatedSize, facility, facility.TemplateData.Req))
            return false;

        // 2. Kosongkan slot lama di slotMap
        Vector2Int oldOrigin = facility.OriginGridPos;
        Vector2Int oldRotatedSize = facility.TemplateData.GetRotatedSize(facility.RotationZ);
        for (int x = 0; x < oldRotatedSize.x; x++)
        {
            for (int y = 0; y < oldRotatedSize.y; y++)
            {
                Vector2Int oldPos = new Vector2Int(oldOrigin.x + x, oldOrigin.y + y);
                if (slotMap.TryGetValue(oldPos, out BaseSlot slot) && slot.placedFacility == facility)
                    slot.Clear();
            }
        }

        // 3. Pindahkan transform, rotasi, dan sorting layer
        Vector3 worldPos = grid.GetCenterWorldPos(newCellPos, newRotatedSize);
        worldPos.z = 0f;
        facility.transform.SetPositionAndRotation(worldPos, Quaternion.Euler(0, 0, newRotationZ));
        facility.gameObject.ApplyVisualSorting(newCellPos.y, facility.TemplateData.sortingLayer, useDynamicYSorting);

        // 4. Update data koordinat di FacilityObject & isi slot baru
        facility.UpdatePlacement(newOrigin, newRotationZ); // Sesuaikan nama setter di FacilityObject
        OccupyArea(newOrigin, newRotatedSize, facility);
        return true;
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
    //
    public void SetBaseLevel(int newLevel)
        => currentBaseLevel = Mathf.Max(1, newLevel);
    public RectInt GetCurrentBaseBounds() {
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
