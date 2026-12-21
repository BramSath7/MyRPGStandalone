using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FacilityInspectPanel : MonoBehaviour {
    public static FacilityInspectPanel Instance;

    [Header("Komponen UI (PnlRoot & PnlInfo)")]
    public GameObject panelRoot;
    public TextMeshProUGUI titleText;
    public Button blueprintButton;
    public Image blueprintIcon;
    public TextMeshProUGUI blueprintLabel;
    public Sprite defaultBlueprintIcon;
    public Button closeButton;

    [Header("PnlProgress")]
    public GameObject progressPanel;
    public List<SlotView> inputSlots = new();
    public List<SlotView> outputSlots = new();
    public List<SlotView> mixSlots = new();
    public Image progressFill;

    [Header("PnlAdd")]
    public Button demolishButton;
    public Button replaceButton;
    public Button moveButton;
    public Button toggleActiveButton;
    public TextMeshProUGUI toggleActiveLabel;
    public List<SlotView> unitSlots = new();

    [Header("Auto Refresh")]
    public float refreshInterval = 0.2f;

    public FacilityObject CurrentFacility { get; private set; }
    private float refreshTimer;

    [Header("Sub-Panel Pemilih Opsi")]
    public FacilityOptionPickerPanel optionPickerPanel;
    private void Awake() {
        Instance = this;
        if (panelRoot == null) panelRoot = gameObject;

        Facility_Notify.OnFacilityInspected += Show;
        Facility_Notify.OnFacilityRemoved += HandleFacilityRemoved;
        Facility_Notify.OnTemplateSelected += HandleBuildModeEntered;
        Facility_Notify.OnTemplateDragBegin += HandleBuildDragEntered;

        demolishButton.BindButton(() => {
            if (CurrentFacility == null || Facility_System.Instance == null) return;
            if (Facility_System.Instance.RemoveFacilityAt(CurrentFacility.OriginGridPos, out _))
                Hide();
        });
        if (replaceButton != null) {
            replaceButton.BindButton(() => {
                if (CurrentFacility == null || CurrentFacility.TemplateData == null) return;
                var templateToReplace = CurrentFacility.TemplateData;
                var oldFacility = CurrentFacility;
                Hide();
                Facility_System.Instance?.ReplaceFacility(oldFacility, templateToReplace);
            });
        }
        moveButton.BindButton(() => {
            if (CurrentFacility == null) return;
            FacilityObject targetFacility = CurrentFacility;
            Hide();
            targetFacility.BeginRelocate();
        });
        if (closeButton != null) closeButton.BindButton(Hide);
        toggleActiveButton.BindButton(() => {
            if (CurrentFacility == null) return;
            CurrentFacility.SetActiveFacility(!CurrentFacility.IsFacilityActive);
            RefreshView();
        });
        foreach (var slot in inputSlots)
        {
            slot?.BindClick(() => {
                if (CurrentFacility == null || optionPickerPanel == null) return;
                optionPickerPanel.Show("Pilih Item Input", CurrentFacility.BuildInsertItemOptions(RefreshView));
            });
        }
        blueprintButton.BindButton(() => {
            if (CurrentFacility == null || CurrentFacility.TemplateData == null || optionPickerPanel == null) return;
            optionPickerPanel.Show(
                "Pilih Blueprint",
                CurrentFacility.TemplateData.Type.BuildPickerOptions(CurrentFacility, RefreshView)
            );
        });
        foreach (var slot in unitSlots)
        {
            slot?.BindClick(() => {
                if (CurrentFacility == null || CurrentFacility.TemplateData == null || optionPickerPanel == null) return;
                optionPickerPanel.Show(
                    "Assign Unit",
                    CurrentFacility.TemplateData.Type.BuildPickerOptions(CurrentFacility, RefreshView)
                );
            });
        }
        for (int i = 0; i < outputSlots.Count; i++)
        {
            int slotIndex = i;
            outputSlots[i]?.BindClick(() => {
                if (CurrentFacility == null) return;
                if (CurrentFacility.GetModule<DepotModule>() != null)
                {
                    if (optionPickerPanel == null) return;
                    optionPickerPanel.Show(
                        $"Pilih Output Command #{slotIndex + 1}",
                        CurrentFacility.BuildDepotOutputOptions(slotIndex, RefreshView)
                    );
                    return;
                }
                if (CurrentFacility.TryTakeOutputSlot(slotIndex)) RefreshView();
            });
        }
        Hide();
    }
    private void OnDestroy() {
        Facility_Notify.OnFacilityInspected -= Show;
        Facility_Notify.OnFacilityRemoved -= HandleFacilityRemoved;
        Facility_Notify.OnTemplateSelected -= HandleBuildModeEntered;
        Facility_Notify.OnTemplateDragBegin -= HandleBuildDragEntered;
    }

    private void Update() {
        if (CurrentFacility == null) return;

        refreshTimer += Time.deltaTime;
        if (refreshTimer >= refreshInterval) {
            refreshTimer = 0f;
            RefreshView();
        }
    }
    public void Show(FacilityObject facility) {
        if (facility == null) {
            Hide();
            return;
        }

        CurrentFacility = facility;
        refreshTimer = 0f;
        if (panelRoot != null) panelRoot.SetActive(true);
        RefreshView();
    }

    public void Hide() {
        CurrentFacility = null;
        refreshTimer = 0f;
        optionPickerPanel?.Hide();
        if (titleText != null) titleText.text = string.Empty;
        UpdateBlueprintVisual(null);
        ClearSlots(inputSlots);
        ClearSlots(outputSlots);
        ClearSlots(mixSlots);
        ClearSlots(unitSlots);
        if (progressFill != null) progressFill.fillAmount = 0f;
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    private void HandleFacilityRemoved(FacilityObject removed) {
        if (removed != null && removed == CurrentFacility)
            Hide();
    }
    private void HandleBuildModeEntered(FacilityTemplate _) => Hide();
    private void HandleBuildDragEntered(FacilityTemplate _, Vector2 __) => Hide();
    public void RefreshView() {
        if (CurrentFacility == null) { Hide(); return; }
        if (titleText != null)
            titleText.text = CurrentFacility.TemplateData != null ? CurrentFacility.TemplateData.FacilityName : string.Empty;
        if (toggleActiveLabel != null)
            toggleActiveLabel.text = CurrentFacility.IsFacilityActive ? "Matikan" : "Nyalakan";

        StoreModule store = CurrentFacility.GetModule<StoreModule>();
        MixerModule mixer = CurrentFacility.GetModule<MixerModule>();
        ProgressModule progress = CurrentFacility.GetModule<ProgressModule>();
        WorkerSlotModule workers = CurrentFacility.GetModule<WorkerSlotModule>();
        DepotModule depot = CurrentFacility.GetModule<DepotModule>();

        if (progressPanel != null)
            progressPanel.SetActive(store != null || mixer != null || progress != null);
        bool hasMixer = mixer != null;

        RefreshItemSlots(inputSlots, store?.inputSlots, store != null);
        if (depot != null) {
            for (int i = 0; i < outputSlots.Count; i++) {
                var view = outputSlots[i];
                if (view == null) continue;

                view.gameObject.SetActive(true);
                string filterID = depot.GetOutputItem(i);
                if (string.IsNullOrEmpty(filterID)) {
                    view.Clear();
                    continue;
                }
                int queuedAmount = 0;
                if (store != null) {
                    for (int s = 0; s < store.outputSlots.Count; s++) {
                        var stack = store.outputSlots[s];
                        if (stack != null && stack.itemID == filterID && stack.amount > 0)
                            queuedAmount += stack.amount;
                    }
                }
                view.SetItem(filterID.ResolveItemIcon(), queuedAmount, showZero: true);
            }
        }
        else { RefreshItemSlots(outputSlots, store?.outputSlots, store != null); }
        RefreshItemSlots(mixSlots, mixer?.activeBlueprint?.inputs, hasMixer);

        if (blueprintButton != null)
            blueprintButton.gameObject.SetActive(hasMixer);
        if (hasMixer)
            UpdateBlueprintVisual(mixer.activeBlueprint);

        if (progressFill != null) {
            progressFill.gameObject.SetActive(progress != null);
            if (progress != null) {
                float ratio = progress.targetDuration > 0f
                    ? Mathf.Clamp01(progress.currentProgress / progress.targetDuration)
                    : 0f;
                progressFill.fillAmount = ratio;
            }
        }
        RefreshUnitSlots(workers);
    }
    private void UpdateBlueprintVisual(FacilityBlueprint selectedBp) {
        if (blueprintIcon != null) {
            Sprite targetSprite = selectedBp != null && selectedBp.Icon != null ? selectedBp.Icon : defaultBlueprintIcon;
            blueprintIcon.sprite = targetSprite;
            blueprintIcon.enabled = targetSprite != null;
        }
        if (blueprintLabel != null)
            blueprintLabel.text = selectedBp != null ? selectedBp.Name : "Blueprint";
    }

    private static void RefreshItemSlots(List<SlotView> views, List<ItemStack> stacks, bool visible) {
        for (int i = 0; i < views.Count; i++) {
            var view = views[i];
            if (view == null) continue;
            view.gameObject.SetActive(visible);
            if (!visible) continue;
            if (stacks != null && i < stacks.Count && stacks[i] != null && stacks[i].amount > 0)
                view.SetItem(stacks[i].itemID.ResolveItemIcon(), stacks[i].amount);
            else
                view.Clear();
        }
    }

    private void RefreshUnitSlots(WorkerSlotModule workers) {
        int maxSlots = workers != null ? workers.maxWorkers : 0;
        for (int i = 0; i < unitSlots.Count; i++) {
            var view = unitSlots[i];
            if (view == null) continue;
            bool active = workers != null && i < maxSlots;
            view.gameObject.SetActive(active);
            if (!active) continue;
            view.SetLabel(null, "+");
        }
    }
    private static void ClearSlots(List<SlotView> views) {
        foreach (var view in views) view?.Clear();
    }
}
