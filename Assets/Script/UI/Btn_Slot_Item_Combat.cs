using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Btn_Slot_Item_Combat : MonoBehaviour {
    [SerializeField] private Item_Combat Runtime;
    [SerializeField] private Button Btn;
    [SerializeField] private TextMeshProUGUI text;
    [SerializeField] private Image Icon;

    private Unit targetUnit;

    private void Awake() {
        Icon = transform.Find("Icon")?.GetComponent<Image>();
        text = transform.Find("Detail")?.GetComponent<TextMeshProUGUI>();
        Btn = GetComponent<Button>();

        if (Btn != null) {
            Btn.onClick.RemoveAllListeners();
            Btn.onClick.AddListener(OnClick);
        }
    }

    public void InitRuntime(Item_Combat item, Unit owner = null) {
        if (Runtime != null) Runtime.OnCurrentChanged -= RefreshVisual;

        Runtime = item;
        targetUnit = owner;

        if (Runtime == null)
        {
            if (Icon != null) { Icon.sprite = null; Icon.enabled = false; }
            if (text != null) text.text = string.Empty;
            return;
        }

        Runtime.OnCurrentChanged += RefreshVisual;
        if (Icon != null)
        {
            Icon.sprite = Runtime.Icon;
            Icon.enabled = Runtime.Icon != null;
        }
        RefreshVisual(Runtime.Current);
    }

    private void OnDestroy()
    {
        if (Runtime != null) Runtime.OnCurrentChanged -= RefreshVisual;
    }

    private void RefreshVisual(int amount = 0)
    {
        if (Runtime == null || text == null) return;
        string status = Runtime.Owner != null ? " [Equipped]" : "";
        text.text = $"{Runtime.Name} : {Runtime.Current}{status}";
    }

    // Sekarang berfungsi untuk Equip / Unequip ke Unit, bukan memakai item langsung
    private void OnClick() {
        if (Runtime == null) return;

        if (Runtime.Owner != null) {
            Runtime.Detach();
        }
        else if (targetUnit != null) {
            Runtime.Attach(targetUnit);
        }
        RefreshVisual(Runtime.Current);
    }
}
