using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Btn_Slot_Inventory : MonoBehaviour
{
    public ItemCollection Data;
    public Image Icon;
    public TextMeshProUGUI txtName;
    public TextMeshProUGUI txtValue;

    private void Awake() {
        CacheComponents();
    }

    private void CacheComponents() {
        if (Icon == null) Icon = transform.Find("Icon")?.GetComponent<Image>();
        if (txtName == null) txtName = transform.Find("TxtName")?.GetComponent<TextMeshProUGUI>();
        if (txtValue == null) txtValue = transform.Find("TxtValue")?.GetComponent<TextMeshProUGUI>();
    }

    public void Setup(ItemCollection item) {
        CacheComponents();

        if (Data != null)
            Data.OnCurrentChanged -= UpdateData;

        Data = item;
        if (txtName != null) txtName.text = item.Name;
        if (Icon != null) {
            Icon.sprite = item.Icon;
            Icon.enabled = item.Icon != null;
        }
        if (txtValue != null) txtValue.text = Data.Current.ToString();

        Data.OnCurrentChanged += UpdateData;
    }

    private void OnDisable() {
        if (Data != null) {
            Data.OnCurrentChanged -= UpdateData;
            Data = null;
        }
    }

    private void UpdateData(int value)
    {
        if (txtValue != null) txtValue.text = value.ToString();
    }
}
