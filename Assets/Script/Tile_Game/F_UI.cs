using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Facility_UI : MonoBehaviour
{
    [Header("Referensi Modul")]
    public Facility_System facilitySystem;
    public bool placeImmediatelyOnDrop = false;

    [Header("UI Hotbar Katalog")]
    public Transform catalogContainer;
    public FacilityItemUI itemUIPrefab;

    [Header("UI Panel Inspeksi")]
    public FacilityInspectPanel inspectPanel;

    [Header("UI Panel Konfirmasi Penempatan")]
    public FacilityPlacementPanel placementPanel;
    public Button exitButton;

    [Header("Sub-Panel Pemilih Opsi")]
    public FacilityOptionPickerPanel optionPickerPanel;

    private readonly List<FacilityItemUI> catalogItems = new();
    private FacilityTemplate highlightedTemplate;
    private bool isPreviewActive;
    private bool isPreviewValid;

    private void ResolveReferences()
    {
        if (facilitySystem == null)
            facilitySystem = Facility_System.Instance;
        if (inspectPanel == null)
            inspectPanel = FacilityInspectPanel.Instance;
    }

    private void Start()
    {
        ResolveReferences();
        PopulateCatalog();

        exitButton.BindButton(() => Game_UI.instance.Back());
        if (inspectPanel != null)
        {
            inspectPanel.BindFacilityActions(
                OpenInsertItemPicker,
                OpenBlueprintPicker,
                OpenAssignUnitPicker
            );
            inspectPanel.Hide();
        }
        if (placementPanel != null)
        {
            placementPanel.BindActions(
                Facility_Notify.RequestConfirm,
                Facility_Notify.RequestRotate,
                Facility_Notify.RequestCancel
            );
            placementPanel.Hide();
        }
    }

    private void OnEnable()
    {
        ResolveReferences();

        Facility_Notify.OnTemplateSelected += HandleTemplateSelected;
        Facility_Notify.OnTemplateDragBegin += HandleTemplateDragSelected;
        Facility_Notify.OnCancelRequested += HandleCancelRequested;
        Facility_Notify.OnFacilityPlaced += HandleFacilityPlaced;
        Facility_Notify.OnCellTapped += HandleCellTapped;
        Facility_Notify.OnDragEnded += HandleDragEnded;
        Facility_Notify.OnPreviewChanged += HandlePreviewStateChanged;
        Facility_Notify.OnPreviewInfoChanged += HandlePreviewInfoChanged;
    }

    private void OnDisable()
    {
        Facility_Notify.OnTemplateSelected -= HandleTemplateSelected;
        Facility_Notify.OnTemplateDragBegin -= HandleTemplateDragSelected;
        Facility_Notify.OnCancelRequested -= HandleCancelRequested;
        Facility_Notify.OnFacilityPlaced -= HandleFacilityPlaced;
        Facility_Notify.OnCellTapped -= HandleCellTapped;
        Facility_Notify.OnDragEnded -= HandleDragEnded;
        Facility_Notify.OnPreviewChanged -= HandlePreviewStateChanged;
        Facility_Notify.OnPreviewInfoChanged -= HandlePreviewInfoChanged;
    }

    private void PopulateCatalog()
    {
        if (catalogContainer == null || itemUIPrefab == null || facilitySystem == null) return;

        catalogItems.Clear();
        foreach (Transform child in catalogContainer)
            Destroy(child.gameObject);

        foreach (FacilityTemplate template in facilitySystem.facilityCatalog)
        {
            FacilityItemUI itemUI = Instantiate(itemUIPrefab, catalogContainer);
            itemUI.Setup(template);
            catalogItems.Add(itemUI);
        }
    }

    private void RefreshCatalogHighlight(FacilityTemplate activeTemplate)
    {
        highlightedTemplate = activeTemplate;
        foreach (FacilityItemUI item in catalogItems)
        {
            if (item != null)
                item.SetSelected(activeTemplate != null && item.TemplateData == activeTemplate);
        }
    }

    private void HandleTemplateSelected(FacilityTemplate template)
    {
        FacilityTemplate next = highlightedTemplate == template ? null : template;
        RefreshCatalogHighlight(next);
    }

    private void HandleTemplateDragSelected(FacilityTemplate template, Vector2 _)
    {
        RefreshCatalogHighlight(template);
    }

    private void HandleCancelRequested()
    {
        RefreshCatalogHighlight(null);
    }

    private void HandleFacilityPlaced(FacilityObject _)
    {
        RefreshCatalogHighlight(null);
    }

    private void HandleCellTapped(Vector3Int cellPos)
    {
        if (isPreviewActive)
        {
            Facility_Notify.DragCellChanged(cellPos);
            return;
        }

        if (facilitySystem == null) return;
        FacilityObject target = facilitySystem.GetFacilityAt((Vector2Int)cellPos);
        if (target != null)
            target.InspectFacility();
        else
            inspectPanel?.Hide();
    }

    private void HandleDragEnded(Vector3Int cellPos)
    {
        Facility_Notify.DragCellChanged(cellPos);
        if (!placeImmediatelyOnDrop) return;

        if (isPreviewValid)
            Facility_Notify.RequestConfirm();
        else
            Facility_Notify.RequestCancel();
    }

    private void HandlePreviewStateChanged(bool isActive, bool isValid)
    {
        isPreviewActive = isActive;
        isPreviewValid = isValid;
        placementPanel?.SetPreviewState(isActive, isValid);
    }

    private void HandlePreviewInfoChanged(FacilityPreviewInfo? info)
    {
        placementPanel?.ShowInfo(info);
    }

    private void OpenInsertItemPicker() {
        FacilityObject target = inspectPanel != null ? inspectPanel.CurrentFacility : null;
        var inv = A_Inventory.Instance;
        if (target == null || optionPickerPanel == null || inv == null) return;

        StoreModule store = target.GetModule<StoreModule>();
        if (store == null) return;

        List<FacilityPickerOption> options = new();
        foreach (var kv in inv.Items)
        {
            string key = kv.Key;
            ItemCollection entry = kv.Value;
            if (entry == null || entry.Current <= 0) continue;

            options.Add(new FacilityPickerOption($"{entry.Name} (x{entry.Current})", () =>
            {
                if (!inv.Spend(key, 1)) return;
                if (store.TryInsertInput(key, 1))
                    inspectPanel?.RefreshView();
                else
                    inv.Add(key, 1);
            }));
        }
        optionPickerPanel.Show("Pilih Item Input", options);
    }
    private void OpenBlueprintPicker() {
        FacilityObject target = inspectPanel != null ? inspectPanel.CurrentFacility : null;
        if (target == null || target.TemplateData == null || optionPickerPanel == null)
            return;

        int level = facilitySystem != null ? facilitySystem.currentBaseLevel : 1;
        List<FacilityPickerOption> options = new();

        foreach (FacilityBlueprint bp in target.TemplateData.GetAvailableBlueprints(level))  {
            FacilityBlueprint captured = bp;
            options.Add(new FacilityPickerOption(captured.Name, () => {
                if (target.TrySelectBlueprint(captured))
                    inspectPanel?.RefreshView();
            }));
        }

        optionPickerPanel.Show("Pilih Blueprint", options);
    }
    private void OpenAssignUnitPicker() {
        FacilityObject target = inspectPanel != null ? inspectPanel.CurrentFacility : null;
        if (target == null || optionPickerPanel == null) return;

        List<FacilityPickerOption> options = new();
        optionPickerPanel.Show("Assign Unit", options);
    }
}
