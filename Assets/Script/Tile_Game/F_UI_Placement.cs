using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class FacilityPlacementPanel : MonoBehaviour
{
    [Header("Komponen UI")]
    public GameObject panelRoot;
    public TextMeshProUGUI statusText;
    public Button confirmButton;
    public Button rotateButton;
    public Button cancelButton;

    private void Awake()
    {
        if (panelRoot == null) panelRoot = gameObject;
        Hide();
    }

    public void BindActions(UnityAction onConfirm, UnityAction onRotate, UnityAction onCancel)
    {
        BindButton(confirmButton, onConfirm);
        BindButton(rotateButton, onRotate);
        BindButton(cancelButton, onCancel);
    }

    public void SetPreviewState(bool isActive, bool isValid)
    {
        if (panelRoot != null) panelRoot.SetActive(isActive);
        if (confirmButton != null) confirmButton.interactable = isValid;
        if (!isActive && statusText != null) statusText.text = string.Empty;
    }

    public void ShowInfo(FacilityPreviewInfo? info)
    {
        if (statusText == null) return;
        if (!info.HasValue)
        {
            statusText.text = string.Empty;
            return;
        }

        FacilityPreviewInfo data = info.Value;
        string stateColor = data.isValid ? "#5CE65C" : "#FF5C5C";

        statusText.text =
            $"<b>{data.template.FacilityName}</b> ({data.rotatedSize.x}x{data.rotatedSize.y})\n" +
            $"Cell: ({data.cellPos.x}, {data.cellPos.y}) | Rot: {data.rotationZ}°\n" +
            $"<color={stateColor}>{data.reason}</color>\n" +
            data.moduleDetails;
    }

    public void Hide()
    {
        SetPreviewState(false, false);
    }

    private static void BindButton(Button button, UnityAction action)
    {
        if (button == null) return;
        button.onClick.RemoveAllListeners();
        if (action != null) button.onClick.AddListener(action);
    }
}
