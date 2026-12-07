using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems; // Gunakan UnityEngine.UI.Text jika tidak memakai TextMeshPro

public class FacilityItemUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Komponen UI Tombol")]
    public Image iconImage;
    public TextMeshProUGUI nameText;
    public Button selectButton;

    private FacilityTemplate boundTemplate;
    public void Setup(FacilityTemplate template) {
        boundTemplate = template;

        if (iconImage != null && template.uiIcon != null)
            iconImage.sprite = template.uiIcon;

        if (nameText != null)
            nameText.text = template.FacilityName;

        selectButton.onClick.RemoveAllListeners();
        selectButton.onClick.AddListener(() => boundTemplate?.Select());
    }
    public void OnBeginDrag(PointerEventData eventData) {
        boundTemplate?.Begin(eventData.position);
    }
    public void OnDrag(PointerEventData eventData) {
        Facility_Notify.Drag(eventData.position);
    }
    public void OnEndDrag(PointerEventData eventData) {
        Facility_Notify.End(eventData.position);
    }
}
