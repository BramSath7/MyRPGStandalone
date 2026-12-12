using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FacilityOptionPickerPanel : MonoBehaviour {
    [Header("Komponen UI")]
    public GameObject panelRoot;
    public TextMeshProUGUI titleText;
    public Transform optionContainer;
    public Button optionButtonPrefab;
    public Button closeButton;

    private void Awake() {
        if (panelRoot == null) panelRoot = gameObject;
        if (closeButton != null) {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(Hide);
        }
        Hide();
    }

    public void Show(string title, IEnumerable<FacilityPickerOption> options) {
        if (titleText != null) titleText.text = title;

        if (optionContainer != null) {
            foreach (Transform child in optionContainer)
                Destroy(child.gameObject);

            if (optionButtonPrefab != null && options != null)            {
                foreach (FacilityPickerOption opt in options)                {
                    FacilityPickerOption captured = opt;
                    Button btn = Instantiate(optionButtonPrefab, optionContainer);
                    TextMeshProUGUI label = btn.GetComponentInChildren<TextMeshProUGUI>();
                    if (label != null) label.text = captured.label;

                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => {
                        captured.onSelect?.Invoke();
                        Hide();
                    });
                }
            }
        }

        if (panelRoot != null) panelRoot.SetActive(true);
    }

    public void Hide()    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }
}