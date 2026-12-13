using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class FacilityInspectPanel : MonoBehaviour {
    public static FacilityInspectPanel Instance;

    [Header("Komponen UI")]
    public GameObject panelRoot;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI detailText;
    public Button demolishButton;
    public Button closeButton;

    [Header("Tombol Aksi Fasilitas")]
    public Button toggleActiveButton;
    public TextMeshProUGUI toggleActiveLabel;
    public Button insertItemButton;
    public Button blueprintButton;
    public Image blueprintIcon;
    public Sprite defaultBlueprintIcon;
    public Button assignUnitButton;

    [Header("Auto Refresh")]
    public float refreshInterval = 0.2f;

    public FacilityObject CurrentFacility { get; private set; }
    private float refreshTimer;

    private void Awake()
    {
        Instance = this;
        if (panelRoot == null) panelRoot = gameObject;

        Facility_Notify.OnFacilityInspected += Show;
        Facility_Notify.OnFacilityRemoved += HandleFacilityRemoved;
        Facility_Notify.OnTemplateSelected += HandleBuildModeEntered;
        Facility_Notify.OnTemplateDragBegin += HandleBuildDragEntered;

        demolishButton.BindButton(() =>
        {
            if (CurrentFacility == null || Facility_System.Instance == null) return;
            if (Facility_System.Instance.RemoveFacilityAt(CurrentFacility.OriginGridPos, out _))
                Hide();
        });
        closeButton.BindButton(Hide);
        toggleActiveButton.BindButton(() =>
        {
            if (CurrentFacility == null) return;
            CurrentFacility.SetActiveFacility(!CurrentFacility.IsFacilityActive);
            RefreshView();
        });

        Hide();
    }

    private void OnDestroy()
    {
        Facility_Notify.OnFacilityInspected -= Show;
        Facility_Notify.OnFacilityRemoved -= HandleFacilityRemoved;
        Facility_Notify.OnTemplateSelected -= HandleBuildModeEntered;
        Facility_Notify.OnTemplateDragBegin -= HandleBuildDragEntered;
    }

    private void Update()
    {
        if (CurrentFacility == null) return;

        refreshTimer += Time.deltaTime;
        if (refreshTimer >= refreshInterval)
        {
            refreshTimer = 0f;
            RefreshView();
        }
    }

    public void BindActions(UnityAction onDemolish, UnityAction onClose)
    {
        if (onDemolish != null) demolishButton.BindButton(onDemolish);
        if (onClose != null) closeButton.BindButton(onClose);
    }

    public void BindFacilityActions(
        UnityAction onInsertItem,
        UnityAction onSelectBlueprint,
        UnityAction onAssignUnit)
    {
        insertItemButton.BindButton(onInsertItem);
        blueprintButton.BindButton(onSelectBlueprint);
        assignUnitButton.BindButton(onAssignUnit);
    }

    public void Show(FacilityObject facility)
    {
        if (CurrentFacility != null && CurrentFacility != facility)
            CurrentFacility.SetSelected(false);

        if (facility == null)
        {
            Hide();
            return;
        }

        CurrentFacility = facility;
        CurrentFacility.SetSelected(true);
        refreshTimer = 0f;
        if (panelRoot != null) panelRoot.SetActive(true);
        RefreshView();
    }

    public void Hide()
    {
        if (CurrentFacility != null)
        {
            CurrentFacility.SetSelected(false);
            CurrentFacility = null;
        }
        refreshTimer = 0f;
        if (titleText != null) titleText.text = string.Empty;
        if (detailText != null) detailText.text = string.Empty;
        if (blueprintIcon != null) {
            blueprintIcon.sprite = defaultBlueprintIcon;
            blueprintIcon.enabled = defaultBlueprintIcon != null;
        }


        if (panelRoot != null) panelRoot.SetActive(false);
    }

    private void HandleFacilityRemoved(FacilityObject removed)
    {
        if (removed != null && removed == CurrentFacility)
            Hide();
    }

    private void HandleBuildModeEntered(FacilityTemplate _) => Hide();
    private void HandleBuildDragEntered(FacilityTemplate _, Vector2 __) => Hide();

    public void RefreshView()    {
        if (CurrentFacility == null)        {
            Hide();
            return;
        }

        FacilityObjectPreviewInfo info = FacilityModuleDetailFormatter.BuildObjectPreviewInfo(CurrentFacility);

        if (titleText != null)
            titleText.text = CurrentFacility.TemplateData != null
                ? CurrentFacility.TemplateData.FacilityName
                : string.Empty;

        if (detailText != null)
        {
            string activeLabel = CurrentFacility.IsFacilityActive ? "Aktif" : "Mati";
            detailText.text =
                $"Status: {activeLabel} | Ukuran: {info.rotatedSize.x}x{info.rotatedSize.y} | Rot: {info.rotationZ}°\n" +
                $"Origin: ({info.originCell.x}, {info.originCell.y})\n" +
                info.moduleDetails;
        }

        if (toggleActiveLabel != null)
            toggleActiveLabel.text = CurrentFacility.IsFacilityActive ? "Matikan" : "Nyalakan";

        if (insertItemButton != null)
            insertItemButton.gameObject.SetActive(CurrentFacility.GetModule<StoreModule>() != null);

        MixerModule mixer = CurrentFacility.GetModule<MixerModule>();
        bool hasMixer = mixer != null;
        if (blueprintButton != null)
            blueprintButton.gameObject.SetActive(CurrentFacility.GetModule<MixerModule>() != null);
        if (hasMixer)
            UpdateBlurprintIcon(mixer.activeBlueprint);
        if (assignUnitButton != null)
            assignUnitButton.gameObject.SetActive(CurrentFacility.GetModule<WorkerSlotModule>() != null);
    }
    private void UpdateBlurprintIcon(FacilityBlueprint selectedBp) {
        if (blueprintIcon != null) {
            Sprite targetSprite = selectedBp != null && selectedBp.Icon != null
                ? selectedBp.Icon
                : defaultBlueprintIcon;
            blueprintIcon.sprite = targetSprite;
            blueprintIcon.enabled = targetSprite != null;
        }
    }
}
