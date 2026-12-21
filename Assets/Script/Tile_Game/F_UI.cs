using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Facility_UI : MonoBehaviour {
    [Header("Referensi Modul")]
    public Facility_System facilitySystem;
    public bool placeImmediatelyOnDrop = false;

    [Header("UI Hotbar Katalog")]
    public Transform catalogContainer;
    public FacilityItemUI itemUIPrefab;
    public List<CatalogFilterTab> filterTabs = new();

    [Header("UI Panel Konfirmasi Penempatan")]
    public FacilityPlacementPanel placementPanel;
    public Button exitButton;

    private readonly List<FacilityItemUI> catalogItems = new();
    private FacilityTemplate highlightedTemplate;
    private CatalogFilterTab activeFilter;
    private bool isPreviewActive;
    private bool isPreviewValid;
    private void Start() {
        ResolveReferences();
        PopulateCatalog();
        SetupFilterTabs();

        exitButton.BindButton(() => Game_UI.instance.Back());
        
        if (placementPanel != null) {
            placementPanel.BindActions(
                Facility_Notify.RequestConfirm,
                Facility_Notify.RequestRotate,
                Facility_Notify.RequestCancel
            );
            placementPanel.Hide();
        }
    }
    private void OnEnable() {
        ResolveReferences();

        Facility_Notify.OnTemplateSelected += HandleTemplateSelected;
        Facility_Notify.OnTemplateDragBegin += HandleTemplateDragSelected;
        Facility_Notify.OnCancelRequested += HandleCancelRequested;
        Facility_Notify.OnFacilityPlaced += HandleFacilityPlaced;
        Facility_Notify.OnFacilityRelocateBegin += HandleFacilityRelocateBegin; 
        Facility_Notify.OnFacilityMoved += HandleFacilityMoved;
        Facility_Notify.OnCellTapped += HandleCellTapped;
        Facility_Notify.OnDragEnded += HandleDragEnded;
        Facility_Notify.OnPreviewChanged += HandlePreviewStateChanged;
        Facility_Notify.OnPreviewInfoChanged += HandlePreviewInfoChanged;

    }
    private void OnDisable() {
        Facility_Notify.OnTemplateSelected -= HandleTemplateSelected;
        Facility_Notify.OnTemplateDragBegin -= HandleTemplateDragSelected;
        Facility_Notify.OnCancelRequested -= HandleCancelRequested;
        Facility_Notify.OnFacilityPlaced -= HandleFacilityPlaced;
        Facility_Notify.OnFacilityRelocateBegin -= HandleFacilityRelocateBegin; 
        Facility_Notify.OnFacilityMoved -= HandleFacilityMoved;
        Facility_Notify.OnCellTapped -= HandleCellTapped;
        Facility_Notify.OnDragEnded -= HandleDragEnded;
        Facility_Notify.OnPreviewChanged -= HandlePreviewStateChanged;
        Facility_Notify.OnPreviewInfoChanged -= HandlePreviewInfoChanged;
    }
    private void ResolveReferences() {
        if (facilitySystem == null)
            facilitySystem = Facility_System.Instance;
    }
    private void PopulateCatalog()
    {
        if (catalogContainer == null || itemUIPrefab == null || facilitySystem == null) return;

        catalogItems.Clear();
        foreach (Transform child in catalogContainer)
            Destroy(child.gameObject);

        foreach (FacilityTemplate template in facilitySystem.facilityCatalog) {
            FacilityItemUI itemUI = Instantiate(itemUIPrefab, catalogContainer);
            itemUI.Setup(template);
            catalogItems.Add(itemUI);
        }
    }
    private void SetupFilterTabs() {
        for (int i = 0; i < filterTabs.Count;  i++) {
            CatalogFilterTab tab = filterTabs[i];
            if (tab?.btn == null) continue;
            tab.btn.BindButton(() => ApplyFilter(tab));
        }
        if (filterTabs.Count > 0)
            ApplyFilter(filterTabs[0]);
    }

    public void ApplyFilter(CatalogFilterTab selectedTab) {
        activeFilter = selectedTab;
        foreach (FacilityItemUI item in catalogItems) {
            if (item == null || item.TemplateData == null) continue;

            bool isMatch = selectedTab == null
                || selectedTab.showAll
                || selectedTab.allowed.Contains(item.TemplateData.Type);

            item.gameObject.SetActive(isMatch);
        }

        // Opsional: highlight tombol tab yang aktif
        foreach (CatalogFilterTab tab in filterTabs) {
            if (tab?.btn != null)
                tab.btn.interactable = (tab != selectedTab);
        }
    }
    private void RefreshCatalogHighlight(FacilityTemplate activeTemplate) {
        highlightedTemplate = activeTemplate;
        foreach (FacilityItemUI item in catalogItems) {
            if (item != null)
                item.SetSelected(activeTemplate != null && item.TemplateData == activeTemplate);
        }
    }
    private void HandleTemplateSelected(FacilityTemplate template) {
        FacilityTemplate next = highlightedTemplate == template ? null : template;
        RefreshCatalogHighlight(next);
    }

    private void HandleTemplateDragSelected(FacilityTemplate template, Vector2 _)
        => RefreshCatalogHighlight(template);
    private void HandleCancelRequested()
        => RefreshCatalogHighlight(null);
    private void HandleFacilityPlaced(FacilityObject _)
        => RefreshCatalogHighlight(null);
    private void HandleCellTapped(Vector3Int cellPos) {
        if (isPreviewActive) {
            Facility_Notify.DragCellChanged(cellPos);
            return;
        }

        if (facilitySystem == null) return;
        FacilityObject target = facilitySystem.GetFacilityAt((Vector2Int)cellPos);
        target.InspectFacility();
    }
    private void HandleDragEnded(Vector3Int cellPos) {
        Facility_Notify.DragCellChanged(cellPos);
        if (!placeImmediatelyOnDrop) return;

        if (isPreviewValid)
            Facility_Notify.RequestConfirm();
        else
            Facility_Notify.RequestCancel();
    }
    private void HandlePreviewStateChanged(bool isActive, bool isValid) {
        isPreviewActive = isActive;
        isPreviewValid = isValid;
        placementPanel?.SetPreviewState(isActive, isValid);
    }

    private void HandlePreviewInfoChanged(FacilityPreviewInfo? info)
        => placementPanel?.ShowInfo(info);
    private void HandleFacilityRelocateBegin(FacilityObject _) 
        => RefreshCatalogHighlight(null);
    private void HandleFacilityMoved(FacilityObject _) 
        => RefreshCatalogHighlight(null);

}
[System.Serializable]
public class CatalogFilterTab {
    public string TabName;
    public Button btn;
    public bool showAll;
    public List<FacilityType> allowed;
}