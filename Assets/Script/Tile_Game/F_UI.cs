using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Facility_UI : MonoBehaviour {
    [Header("Referensi Modul")]
    public Facility_System facilitySystem;
    public Facility_Input facilityInput;
    public Facility_Preview facilityPreview;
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
    private FacilityObject selectedFacility;

    private void ResolveReferences()
    {
        if (facilitySystem == null)
            facilitySystem = Facility_System.Instance;
        if (facilityInput == null)
            facilityInput = Facility_Input.instance;
        if (facilityPreview == null)
            facilityPreview = Facility_Preview.instance;
        if (inspectPanel == null)
            inspectPanel = FacilityInspectPanel.Instance;
    }
    private void Start()    {
        PopulateCatalog();

        exitButton.BindButton(() => Game_UI.instance.Back());
        if (inspectPanel != null) {
            inspectPanel.BindActions(RemoveSelectedFacility, () => {
                optionPickerPanel?.Hide();
                SelectFacility(null);
            });
            inspectPanel.BindFacilityActions(OpenInsertItemPicker, OpenBlueprintPicker, OpenAssignUnitPicker);
            inspectPanel.Hide();
        }
        if (placementPanel != null) {
            placementPanel.BindActions(
                ConfirmPlacement,
                () => facilityPreview?.Rotate(),
                CancelSelectTemplate
            );
            placementPanel.Hide();
        }
    }
    private void OnEnable()    {
        ResolveReferences();

        Facility_Notify.onSelectCallback += HandleTemplateSelected;
        Facility_Notify.onBeginDragCallback += HandleTemplateDragStart;
        Facility_Notify.OnDragCallback += HandleTemplateDragMove;
        Facility_Notify.OnEndDragCallback += HandleTemplateDragEnd;
        Facility_Notify.OnBaseLevelChanged += HandleBaseLevelChanged;

        if (facilityInput != null)        {
            facilityInput.OnCellTapped += HandleCellTapped;
            facilityInput.OnDragCellChanged += HandleDragCellChanged;
            facilityInput.OnDragEnded += HandleDragEnded;
        }
        if (facilityPreview != null)        {
            facilityPreview.OnPreviewStateChanged += HandlePreviewStateChanged;
            facilityPreview.OnPreviewInfoChanged += HandlePreviewInfoChanged;
        }
    }
    private void OnDisable()
    {
        Facility_Notify.onSelectCallback -= HandleTemplateSelected;
        Facility_Notify.onBeginDragCallback -= HandleTemplateDragStart;
        Facility_Notify.OnDragCallback -= HandleTemplateDragMove;
        Facility_Notify.OnEndDragCallback -= HandleTemplateDragEnd;
        Facility_Notify.OnBaseLevelChanged -= HandleBaseLevelChanged;

        if (facilityInput != null)
        {
            facilityInput.OnCellTapped -= HandleCellTapped;
            facilityInput.OnDragCellChanged -= HandleDragCellChanged;
            facilityInput.OnDragEnded -= HandleDragEnded;
        }
        if (facilityPreview != null)
        {
            facilityPreview.OnPreviewStateChanged -= HandlePreviewStateChanged;
            facilityPreview.OnPreviewInfoChanged -= HandlePreviewInfoChanged;
        }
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
        foreach (FacilityItemUI item in catalogItems)
        {
            if (item != null)
                item.SetSelected(activeTemplate != null && item.TemplateData == activeTemplate);
        }
    }
    //
    private void HandleTemplateSelected(FacilityTemplate template)
    {
        if (facilityPreview != null && facilityPreview.ActiveTemplate == template)
        {
            CancelSelectTemplate();
            return;
        }

        SelectFacility(null);
        facilityPreview?.SelectTemplate(template);
        RefreshCatalogHighlight(template);
    }
    private void HandleTemplateDragStart(FacilityTemplate template, Vector2 screenPos)
    {
        SelectFacility(null);
        facilityPreview?.SelectTemplate(template);
        RefreshCatalogHighlight(template);
        facilityInput?.BeginUIDrag(screenPos);
    }
    private void HandleTemplateDragMove(Vector2 screenPos)
    {
        facilityInput?.UpdateUIDrag(screenPos);
    }
    private void HandleTemplateDragEnd(Vector2 screenPos)
    {
        facilityInput?.EndUIDrag(screenPos);
    }
    //
    public void CancelSelectTemplate()
    {
        facilityPreview?.ExitBuildMode();
        RefreshCatalogHighlight(null);
    }

    private void HandlePreviewInfoChanged(FacilityPreviewInfo? info)
    {
        placementPanel?.ShowInfo(info);
    }

    private void HandleCellTapped(Vector3Int cellPos)
    {
        if (facilityPreview != null && facilityPreview.ActiveTemplate != null)
        {
            facilityPreview.ShowAtCell(cellPos);
            return;
        }

        SelectFacility(facilitySystem.GetFacilityAt((Vector2Int)cellPos));
    }
    private void HandleDragCellChanged(Vector3Int cellPos)
    {
        facilityPreview?.ShowAtCell(cellPos);

        FacilityObject existing = facilitySystem?.GetFacilityAt((Vector2Int)cellPos);
        if (existing != null)
            inspectPanel?.Show(existing);
        else
            inspectPanel?.Hide();
    }

    private void HandleDragEnded(Vector3Int cellPos)
    {
        if (facilityPreview == null) return;
        facilityPreview.ShowAtCell(cellPos);

        if (!placeImmediatelyOnDrop) return;

        if (facilityPreview.IsValidPlacement)
            ConfirmPlacement();
        else
            CancelSelectTemplate();
    }

    private void HandlePreviewStateChanged(bool isActive, bool isValid)
    {
        placementPanel?.SetPreviewState(isActive, isValid);
    }

    private void ConfirmPlacement()
    {
        if (facilityPreview == null || !facilityPreview.IsActive) return;

        FacilityObject placed = facilitySystem.PlaceFacility(
            facilityPreview.ActiveTemplate,
            facilityPreview.CurrentCell,
            facilityPreview.CurrentRotationZ
        );

        if (placed != null)
            CancelSelectTemplate();
    }

    private void SelectFacility(FacilityObject target)
    {
        if (selectedFacility != target)
        {
            selectedFacility?.SetSelected(false);
            selectedFacility = target;
            selectedFacility?.SetSelected(true);
        }

        if (target != null)
            inspectPanel?.Show(target);
        else
            inspectPanel?.Hide();
    }

    private void RemoveSelectedFacility()
    {
        if (selectedFacility == null) return;
        if (facilitySystem.RemoveFacilityAt(selectedFacility.OriginGridPos, out _))
            SelectFacility(null);
    }
    private void OpenInsertItemPicker() {
        if (selectedFacility == null || optionPickerPanel == null || A_Inventory.Instance == null) return;

        StoreModule store = selectedFacility.GetModule<StoreModule>();
        if (store == null) return;

        List<FacilityPickerOption> options = new();
        foreach (var kv in A_Inventory.Instance.Items) {
            string key = kv.Key;
            ItemCollection entry = kv.Value;
            if (entry == null || entry.Current <= 0) continue;

            options.Add(new FacilityPickerOption($"{entry.Name} (x{entry.Current})", () => {
                if (!A_Inventory.Instance.TryConsumeAmount(key, 1)) return;
                if (store.TryInsertInput(key, 1))
                    inspectPanel?.RefreshView();
                else
                    A_Inventory.Instance.TryAddAmount(key, 1);
            }));
        }
        optionPickerPanel.Show("Pilih Item Input", options);
    }
    private void OpenBlueprintPicker()
    {
        if (selectedFacility == null || optionPickerPanel == null) return;

        List<FacilityPickerOption> options = new();
        // foreach (var bp in availableBlueprints) {
        //     FacilityBlueprint captured = bp;
        //     options.Add(new FacilityPickerOption(captured.blueprintName, () => {
        //         if (selectedFacility.TrySelectBlueprint(captured))
        //             inspectPanel?.RefreshView();
        //     }));
        // }
        optionPickerPanel.Show("Pilih Blueprint", options);
    }

    private void OpenAssignUnitPicker()
    {
        if (selectedFacility == null || optionPickerPanel == null) return;

        List<FacilityPickerOption> options = new();
        // foreach (var unit in availableUnits) {
        //     Unit captured = unit;
        //     options.Add(new FacilityPickerOption(captured.unitName, () => {
        //         if (selectedFacility.TryAssignUnit(captured))
        //             inspectPanel?.RefreshView();
        //     }));
        // }
        optionPickerPanel.Show("Assign Unit", options);
    }
    private void HandleBaseLevelChanged(int newLevel)
    {
        facilitySystem?.SetBaseLevel(newLevel);
        facilityPreview?.UpdateBoundary();
    }
}
