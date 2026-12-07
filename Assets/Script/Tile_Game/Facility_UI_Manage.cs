using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FactoryUIManager : MonoBehaviour {
    [Header("UI Hotbar Katalog")]
    public Transform catalogContainer; // Parent layout group (misal: HorizontalLayoutGroup)
    public FacilityItemUI itemUIPrefab;
    [Header("UI Panel Inspeksi")]
    public GameObject inspectPanel;
    public TextMeshProUGUI inspectTitle;
    public Button demolishButton;
    private FacilityObject currentInspect;
    [Header("UI Panel Konfirmasi Penempatan")]
    public GameObject actionPanel; // Panel pembungkus tombol Confirm, Rotate, Cancel
    public Button confirmButton;
    public Button rotateButton;
    public Button cancelButton;
    public Button exitButton;
    void Start() {
        PopulateCatalogUI();
        SetupActionButtons();

        // Sembunyikan panel konfirmasi di awal
        if (actionPanel != null) actionPanel.SetActive(false);
        exitButton.onClick.RemoveAllListeners();
        exitButton.onClick.AddListener(() => { Game_UI.instance.Back(); });
    }

    private void OnEnable() {
        Facility_Notify.OnPreviewChanged += HandlePreviewStateChanged;
        Facility_Notify.OnFacilityInspected += HandleFacilityInspect;
    }
    private void OnDisable() {
        Facility_Notify.OnPreviewChanged -= HandlePreviewStateChanged;
        Facility_Notify.OnFacilityInspected -= HandleFacilityInspect;
    }
    void PopulateCatalogUI() {
        foreach (Transform child in catalogContainer)
            Destroy(child.gameObject);
        foreach (FacilityTemplate template in BaseSlotManager.Instance.facilityCatalog) {
            FacilityItemUI itemUI = Instantiate(itemUIPrefab, catalogContainer);
            itemUI.Setup(template);
        }
    }
    void SetupActionButtons() {
        confirmButton.onClick.AddListener(() => Facility_Notify.RequestConfirm());
        rotateButton.onClick.AddListener(() => Facility_Notify.RequestRotate());
        cancelButton.onClick.AddListener(() => Facility_Notify.RequestCancel());
    }
    // Otomatis dipanggil saat player menyentuh grid atau selesai membangun
    void HandlePreviewStateChanged(bool isPreviewActive, bool isValidPlacement) {
        if (actionPanel != null)
            actionPanel.SetActive(isPreviewActive);
        if (confirmButton != null)
            confirmButton.interactable = isValidPlacement;
    }
    void HandleFacilityInspect(FacilityObject facility) {
        currentInspect = facility;
        if (facility == null) {
            if (inspectPanel != null) inspectPanel.SetActive(false);
            return;
        }
        if (inspectPanel != null) inspectPanel.SetActive(true);
        if (inspectTitle != null) inspectTitle.text = facility.TemplateData.FacilityName;

        if (demolishButton != null) {
            demolishButton.onClick.RemoveAllListeners();
            demolishButton.onClick.AddListener(() => {
                BaseSlotManager.Instance.RemoveFacilityAt(facility.OriginGridPos);
                HandleFacilityInspect(null);
            });
        }
    }
}
