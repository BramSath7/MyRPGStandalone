using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class FacilityInspectPanel : MonoBehaviour{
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
    public Button assignUnitButton;

    [Header("Auto Refresh")]
    public float refreshInterval = 0.2f;

    public FacilityObject CurrentFacility { get; private set; }
    private float refreshTimer;

    private void Awake()
    {
        Instance = this;
        if (panelRoot == null) panelRoot = gameObject;
        Hide();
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
        demolishButton.BindButton(onDemolish);
        closeButton.BindButton(onClose);
    }

    public void BindFacilityActions( UnityAction onInsertItem, UnityAction onSelectBlueprint, UnityAction onAssignUnit ) {
        toggleActiveButton.BindButton(() => {
            if (CurrentFacility == null) return;
            CurrentFacility.SetActiveFacility(!CurrentFacility.IsFacilityActive);
            RefreshView();
        });
        insertItemButton.BindButton(onInsertItem);
        blueprintButton.BindButton(onSelectBlueprint);
        assignUnitButton.BindButton(onAssignUnit);
    }

    public void Show(FacilityObject facility)
    {
        if (facility == null)
        {
            Hide();
            return;
        }

        CurrentFacility = facility;
        refreshTimer = 0f;
        if (panelRoot != null) panelRoot.SetActive(true);
        RefreshView();
    }

    public void Hide()
    {
        CurrentFacility = null;
        refreshTimer = 0f;
        if (titleText != null) titleText.text = string.Empty;
        if (detailText != null) detailText.text = string.Empty;
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    public void RefreshView()
    {
        if (CurrentFacility == null)
        {
            Hide();
            return;
        }

        FacilityObjectPreviewInfo info = FacilityModuleDetailFormatter.BuildObjectPreviewInfo(CurrentFacility);

        if (titleText != null)
            titleText.text = CurrentFacility.TemplateData.FacilityName;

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

        if (blueprintButton != null)
            blueprintButton.gameObject.SetActive(CurrentFacility.GetModule<MixerModule>() != null);

        if (assignUnitButton != null)
            assignUnitButton.gameObject.SetActive(CurrentFacility.GetModule<WorkerSlotModule>() != null);
    }
}
