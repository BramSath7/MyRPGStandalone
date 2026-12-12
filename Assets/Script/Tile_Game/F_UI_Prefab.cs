using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class FacilityItemUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Komponen UI Tombol")]
    public Image iconImage;
    public TextMeshProUGUI nameText;
    public Button selectButton;
    public GameObject selectedHighlight;

    public FacilityTemplate TemplateData => boundTemplate;
    private FacilityTemplate boundTemplate;

    public void Setup(FacilityTemplate template)
    {
        boundTemplate = template;

        if (iconImage != null && template.uiIcon != null)
            iconImage.sprite = template.uiIcon;

        if (nameText != null)
            nameText.text = template.FacilityName;

        SetSelected(false);

        if (selectButton != null)
        {
            selectButton.onClick.RemoveAllListeners();
            selectButton.onClick.AddListener(() => boundTemplate?.Select());
        }
    }

    public void SetSelected(bool selected)
    {
        if (selectedHighlight != null && selectedHighlight.activeSelf != selected)
            selectedHighlight.SetActive(selected);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        boundTemplate?.Begin(eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
        Facility_Notify.Drag(eventData.position);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        Facility_Notify.End(eventData.position);
    }
}
