using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Info_Ability : MonoBehaviour
{
    public Image Icon;
    public TextMeshProUGUI TxtTitle;
    public TextMeshProUGUI TxtSpec;
    public TextMeshProUGUI TxtDetail;

    [Header("Active Slot UI")]
    public Button BtnAction;
    public TextMeshProUGUI TxtBtnAction;

    private Ability Data;
    private Unit_Ability OwnerAbility;

    private void Awake()
    {
        if (BtnAction != null)
        {
            BtnAction.onClick.AddListener(OnActionClicked);
        }
    }

    private void OnDestroy()
    {
        if (BtnAction != null)
        {
            BtnAction.onClick.RemoveListener(OnActionClicked);
        }
    }

    public void Bind(Ability newData, Unit_Ability ownerAbility = null)
    {
        Data = newData;
        OwnerAbility = ownerAbility;
        UpdateInfo();
        UpdateSlotButton();
    }

    private void OnActionClicked()
    {
        if (Data == null || OwnerAbility == null) return;
        OwnerAbility.ToggleActiveSlot(Data);
    }
    private void UpdateSlotButton() {
        if (BtnAction == null) return;

        // Pastikan tombol aktif selama Data dan OwnerAbility valid
        if (Data == null || OwnerAbility == null) {
            BtnAction.gameObject.SetActive(false);
            return;
        }

        BtnAction.gameObject.SetActive(true);
        if (OwnerAbility.IsMainSlot(Data)) {
            BtnAction.interactable = false;
            if (TxtBtnAction != null) TxtBtnAction.text = "MainSlot";
            return;
        }
        if (OwnerAbility.IsInActiveSlot(Data)) {
            BtnAction.interactable = true;
            if (TxtBtnAction != null) TxtBtnAction.text = "UnEquip";
        }
        else {
            bool hasSpace = OwnerAbility.activeSlot.Count < OwnerAbility.MaxActiveSlots;
            BtnAction.interactable = hasSpace;
            if (TxtBtnAction != null) TxtBtnAction.text = hasSpace ? "Equip Extra" : "Extra Full";
        }
    }


    private void UpdateInfo() {
        if (Data == null || Data.Data == null) {
            if (Icon != null) { Icon.sprite = null; Icon.enabled = false; }
            TxtTitle.text = string.Empty;
            TxtSpec.text = string.Empty;
            TxtDetail.text = string.Empty;
            return;
        }

        if (Icon != null) {
            Icon.sprite = Data.CurrentIcon;
            Icon.enabled = Data.CurrentIcon != null;
        }

        string displayName = string.IsNullOrEmpty(Data.Data.Name) ? Data.Data.ID : Data.Data.Name;
        TxtTitle.text = $"{Data.Data.CastType} : {displayName}";

        StringBuilder spec = new();
        spec.AppendLine($"Level: {Data.level.CurrentLevel} / {Data.level.MaxLevel} ({Data.level.CurrentExp:0} / {Data.level.ReqExp:0})");
        spec.AppendLine($"Element: {Data.Data.Element}");
        if (Data.Stock != null && Data.Stock.RechargeTime > 0f) spec.AppendLine($"Cooldown: {Data.Stock.RechargeTime:0.#}s");
        if (Data.Data.HasCastTime) spec.AppendLine($"Cast Time: {Data.Data.CastTime:0.#}s");
        if (Data.Data.HasDuration) spec.AppendLine($"Duration: {Data.Data.Duration:0.#}s");
        TxtSpec.text = spec.ToString().TrimEnd();

        TxtDetail.text = Data.Data.Desc;
    }
}
