using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class BaseSlotManager : MonoBehaviour {
    public static BaseSlotManager Instance;
    [Header("Referensi Grid & Visual")]
    public Grid grid;
    public GridHighlightController highlightController;
    public LineRenderer boundaryLine;
    public bool useDynamicYSorting = true;

    [Header("Katalog Fasilitas")]
    public List<FacilityTemplate> facilityCatalog = new();
    [Header("Pengaturan limit grid base")]
    public Vector2Int baseOriginCenter = Vector2Int.zero;
    public int currentBaseLevel = 1;
    public int initialBaseRadius = 3;
    public int radiusIncreasePerLevel = 1;


    [Header("Kontrol Mobile")]
    public float maxTapMovement = 15f;
    public bool placeImmediatelyOnDrop = false;

    private Dictionary<Vector2Int, BaseSlot> slotMap = new();
    private FacilityTemplate activeTemplate;
    private GameObject currentPreviewObj;
    private Vector3Int selectedCellPos;
    private int currentRotationZ = 0;

    private Vector2 touchStartPos;
    private bool isValidTap = false;
    private bool isDraggingFromUI = false;
    private float tickTimer = 0f;
    private const float TICK_INTERVAL = 0.1f;
    private void Awake() {
        Instance = this;
    }
    private void Start() {
        UpdateBaseBoundaryVisuals();
    }
    private void OnEnable() {
        Facility_Notify.onSelectCallback += SelectTemplate;
        Facility_Notify.onBeginDragCallback += StartDragPreview;
        Facility_Notify.OnDragCallback += UpdateDragPreview;
        Facility_Notify.OnEndDragCallback += EndDragPreview;
        //
        Facility_Notify.OnConfirmRequested += ConfirmPlacement;
        Facility_Notify.OnRotateRequested += RotatePreview;
        Facility_Notify.OnCancelRequested += CancelPreview;
        Facility_Notify.OnBaseLevelChanged += SetBaseLevel;
    }
    private void OnDisable() {
        Facility_Notify.onSelectCallback -= SelectTemplate;
        Facility_Notify.onBeginDragCallback -= StartDragPreview;
        Facility_Notify.OnDragCallback -= UpdateDragPreview;
        Facility_Notify.OnEndDragCallback -= EndDragPreview;
        Facility_Notify.OnConfirmRequested -= ConfirmPlacement;
        Facility_Notify.OnRotateRequested -= RotatePreview;
        Facility_Notify.OnCancelRequested -= CancelPreview;
        Facility_Notify.OnBaseLevelChanged -= SetBaseLevel;
    }
    void Update() {
        if (!isDraggingFromUI) {
            HandleTouchInput();
        }
        tickTimer += Time.deltaTime;
        if (tickTimer >= TICK_INTERVAL) {
            TickAllFacilities(tickTimer);
            tickTimer = 0;
        }
    }
    public void SelectTemplate(FacilityTemplate template) {
        activeTemplate = template;
        currentRotationZ = 0;
        CancelPreview();
    }

    void HandleTouchInput() {
        if (activeTemplate == null || Input.touchCount == 0) return;

        Touch touch = Input.GetTouch(0);

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId)) {
            isValidTap = false;
            return;
        }

        switch (touch.phase) {
            case TouchPhase.Began:
                touchStartPos = touch.position;
                isValidTap = true;
                break;
            case TouchPhase.Moved:
                if (Vector2.Distance(touchStartPos, touch.position) > maxTapMovement)
                    isValidTap = false;
                break;
            case TouchPhase.Ended:
                if (isValidTap)
                    HandleWorldTap(touch.position);
                break;
        }
    }
    public void StartDragPreview(FacilityTemplate template, Vector2 pos) {
        isDraggingFromUI = true;
        activeTemplate = template;
        currentRotationZ = 0;
        CancelPreview();
        UpdatePreviewPosition(pos);
    }
    public void UpdateDragPreview(Vector2 screenPos) {
        if (!isDraggingFromUI || activeTemplate == null) return;
        UpdatePreviewPosition(screenPos);
    }
    public void EndDragPreview(Vector2 screenPos) {
        if (!isDraggingFromUI) return;
        isDraggingFromUI = false;
        UpdatePreviewPosition(screenPos);
        if (placeImmediatelyOnDrop) {
            Vector2Int originKey = new Vector2Int(selectedCellPos.x, selectedCellPos.y);
            if (CanOccupyArea(originKey, activeTemplate.GetRotatedSize(currentRotationZ))) {
                ConfirmPlacement();
            }else { CancelPreview(); }
        }
    }
    void UpdatePreviewPosition(Vector2 screenPos) {
        Vector3 screenPointWithDepth = new Vector3(screenPos.x, screenPos.y, Mathf.Abs(Camera.main.transform.position.z));
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(screenPointWithDepth);
        worldPos.z = 0f;
        selectedCellPos = grid.WorldToCell(worldPos);
        RefreshPreviewVisuals();
    }
    private void HandleWorldTap(Vector2 screenPos) {
        // 1. Jika pemain sedang memilih template bangunan, gerakkan preview-nya
        if (activeTemplate != null) {
            UpdatePreviewPosition(screenPos);
            return;
        }

        // 2. Jika tidak sedang membangun, cek apakah pemain mengetuk fasilitas yang sudah ada
        Vector3 screenPointWithDepth = new Vector3(screenPos.x, screenPos.y, Mathf.Abs(Camera.main.transform.position.z));
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(screenPointWithDepth);
        worldPos.z = 0f;

        Vector3Int cellPos = grid.WorldToCell(worldPos);
        Vector2Int gridKey = new Vector2Int(cellPos.x, cellPos.y);

        BaseSlot clickedSlot = GetSlotAt(gridKey);
        if (clickedSlot != null && clickedSlot.isOccupied && clickedSlot.placedFacility != null) {
            // Kirim sinyal bahwa fasilitas ini diklik/diinspeksi
            Facility_Notify.InspectFacility(clickedSlot.placedFacility);
        }
        else {
            // Tap di tanah kosong -> tutup panel inspeksi yang sedang terbuka
            Facility_Notify.InspectFacility(null);
        }
    }

    //
    private void RefreshPreviewVisuals() {
        Vector2Int currentSize = activeTemplate.GetRotatedSize(currentRotationZ);
        Vector3 spawnPos = grid.GetCenterWorldPos(selectedCellPos, currentSize);
        if (currentPreviewObj == null)
        {
            currentPreviewObj = Instantiate(activeTemplate.prefab, spawnPos, Quaternion.Euler(0,0,currentRotationZ));
            currentPreviewObj.SetupAsPreview(selectedCellPos.y, activeTemplate.sortingLayer, useDynamicYSorting);
        } else {
            currentPreviewObj.transform.position = spawnPos;
            currentPreviewObj.transform.rotation = Quaternion.Euler(0, 0, currentRotationZ);
        }
        Vector2Int originKey = new Vector2Int(selectedCellPos.x, selectedCellPos.y);
        bool canPlace = CanOccupyArea(originKey, currentSize);
        currentPreviewObj.SetPreviewColor(canPlace);
        if (highlightController != null) { highlightController.ShowHighlight(selectedCellPos, currentSize, activeTemplate.effectRadius, canPlace); }
        Facility_Notify.PreviewChanged(true, canPlace);
    }
    public void ConfirmPlacement() {
        if (currentPreviewObj == null || activeTemplate == null) return;
        Vector2Int originKey = new Vector2Int(selectedCellPos.x, selectedCellPos.y);
        Vector2Int currentSize = activeTemplate.GetRotatedSize(currentRotationZ);
        if (!CanOccupyArea(originKey, currentSize)) return;
        Vector3 spawnPos = grid.GetCenterWorldPos(selectedCellPos, activeTemplate.size);
        Quaternion spawnRot = Quaternion.Euler(0, 0, currentRotationZ);
        GameObject spawnedObj = Instantiate(activeTemplate.prefab, spawnPos, spawnRot);
        spawnedObj.ApplyVisualSorting(selectedCellPos.y, activeTemplate.sortingLayer, useDynamicYSorting);

        if (!spawnedObj.TryGetComponent(out FacilityObject comp))
            comp = spawnedObj.AddComponent<FacilityObject>();
        comp.Initialize(activeTemplate, originKey, currentRotationZ);
        //
        OccupyArea(originKey, activeTemplate.size, comp);
        CancelPreview();
    }
    public void RotatePreview() {
        if (activeTemplate == null || !activeTemplate.canRotate || currentPreviewObj == null) return;
        currentRotationZ = (currentRotationZ - 90) % 360;
        RefreshPreviewVisuals();
    }
    public void CancelPreview() {
        if (currentPreviewObj != null) {
            Destroy(currentPreviewObj);
            currentPreviewObj = null;
        } 
        if (highlightController != null){
            highlightController.ClearHighlight();
        }
        Facility_Notify.PreviewChanged(false, false);
    }
    public void RemoveFacilityAt(Vector2Int gridPos) {
        if (!slotMap.TryGetValue(gridPos, out BaseSlot targetSlot) || !targetSlot.isOccupied) return;

        FacilityObject facility = targetSlot.placedFacility;
        Vector2Int size = facility.TemplateData.size;
        Vector2Int origin = targetSlot.originPosition;

        for (int x = 0; x < size.x; x++) {
            for (int y = 0; y < size.y; y++) {
                Vector2Int checkPos = new Vector2Int(origin.x + x, origin.y + y);
                if (slotMap.ContainsKey(checkPos)) slotMap[checkPos].Clear();
            }
        }
        facility.OnFacilityRemoved();
        Destroy(facility.gameObject);
    }
    //
    private bool CanOccupyArea(Vector2Int origin, Vector2Int size) {
        for (int x = 0; x < size.x; x++) {
            for (int y = 0; y < size.y; y++) {
                Vector2Int checkPos = new Vector2Int(origin.x + x, origin.y + y);
                if (slotMap.TryGetValue(checkPos, out BaseSlot slot) && slot.isOccupied) return false;
            }
        }
        return true;
    }
    private void OccupyArea(Vector2Int origin, Vector2Int size, FacilityObject facility) {
        for (int x = 0; x < size.x; x++) {
            for (int y = 0; y < size.y; y++) {
                Vector2Int targetPos = new Vector2Int(origin.x + x, origin.y + y);
                if (!slotMap.ContainsKey(targetPos)) slotMap[targetPos] = new BaseSlot(targetPos);
                slotMap[targetPos].Occupy(facility, origin);
            }
        }
    }
    //
    public void SetBaseLevel(int newLevel) {
        currentBaseLevel = Mathf.Max(1, newLevel);
        UpdateBaseBoundaryVisuals();
    }
    public BaseSlot GetSlotAt(Vector2Int gridPos)
        => slotMap.TryGetValue(gridPos, out var slot) ? slot : null;
    private void UpdateBaseBoundaryVisuals() {
        if (boundaryLine == null || grid == null) return;
        RectInt bounds = Facility_Notify.CalculateBaseBounds(baseOriginCenter, currentBaseLevel, initialBaseRadius, radiusIncreasePerLevel);
        Vector3 bottomLeft = grid.CellToWorld(new Vector3Int(bounds.xMin, bounds.yMin, 0));
        Vector3 bottomRight = grid.CellToWorld(new Vector3Int(bounds.xMax, bounds.yMin, 0));
        Vector3 topRight = grid.CellToWorld(new Vector3Int(bounds.xMax, bounds.yMax, 0));
        Vector3 topLeft = grid.CellToWorld(new Vector3Int(bounds.xMin, bounds.yMax, 0));
        boundaryLine.positionCount = 4;
        boundaryLine.loop = true;
        boundaryLine.SetPositions(new Vector3[] { bottomLeft, bottomRight, topRight, topLeft });
    }
    //
    private void TickAllFacilities(float dt)
    {
        HashSet<FacilityObject> tickedFacilities = new();
        foreach (var slot in slotMap.Values)
        {
            if (slot.isOccupied && slot.placedFacility != null && tickedFacilities.Add(slot.placedFacility))
            {
                slot.placedFacility.TickFacility(dt);
            }
        }
    }
}