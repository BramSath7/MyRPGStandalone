using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class RecipeWheelUI : MonoBehaviour {
    public static RecipeWheelUI Instance { get; private set; }

    [Header("Panel & Prefab")]
    [SerializeField] private GameObject _panelRoot;
    [SerializeField] private Transform _listContainer;
    [SerializeField] private Button _recipeButtonPrefab;

    [Header("New Input System Actions")]
    [SerializeField] private InputActionReference _closeMenuAction;   // Binding: ESC / Right Click
    [SerializeField] private InputActionReference _cycleNextAction;   // Opsional (Button): U / Tab untuk geser ke bawah
    [SerializeField] private InputActionReference _confirmAction;     // Opsional (Button): O / Enter / Space

    [Header("Detail Resep (Opsional)")]
    [SerializeField] private TextMeshProUGUI _detailTitleText;
    [SerializeField] private TextMeshProUGUI _detailRequirementsText;

    [Header("Visual Highlight")]
    [SerializeField] private Color _normalColor = Color.white;
    [SerializeField] private Color _selectedColor = new Color(0.75f, 1f, 0.75f, 1f);

    private SynthesisCraftingAbility _boundAbility;
    private InventoryAndSynthesis _boundInventory;
    private readonly List<Button> _spawnedButtons = new();
    private readonly StringBuilder _sb = new();
    private int _focusedIndex = -1;

    public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (_panelRoot != null) _panelRoot.SetActive(false);
    }

    private void OnEnable()
    {
        if (_closeMenuAction != null)
        {
            _closeMenuAction.EnableAction();
            _closeMenuAction.action.performed += OnClosePerformed;
        }

        if (_cycleNextAction != null)
        {
            _cycleNextAction.EnableAction();
            _cycleNextAction.action.performed += OnCycleNextPerformed;
        }

        if (_confirmAction != null)
        {
            _confirmAction.EnableAction();
            _confirmAction.action.performed += OnConfirmPerformed;
        }
    }

    private void OnDisable()
    {
        if (_closeMenuAction != null)
        {
            _closeMenuAction.action.performed -= OnClosePerformed;
            _closeMenuAction.DisableAction();
        }

        if (_cycleNextAction != null)
        {
            _cycleNextAction.action.performed -= OnCycleNextPerformed;
            _cycleNextAction.DisableAction();
        }

        if (_confirmAction != null)
        {
            _confirmAction.action.performed -= OnConfirmPerformed;
            _confirmAction.DisableAction();
        }
    }

    private void OnClosePerformed(InputAction.CallbackContext ctx)
    {
        if (IsOpen) Close();
    }

    // Pengganti Vector2: Cukup satu tombol Button (misal U atau Tab) untuk geser pilihan ke bawah
    private void OnCycleNextPerformed(InputAction.CallbackContext ctx)
    {
        if (!IsOpen || _spawnedButtons.Count == 0) return;

        _focusedIndex = (_focusedIndex + 1) % _spawnedButtons.Count;
        FocusButton(_focusedIndex);
    }

    private void OnConfirmPerformed(InputAction.CallbackContext ctx)
    {
        if (!IsOpen || _focusedIndex < 0 || _focusedIndex >= _spawnedButtons.Count) return;
        _spawnedButtons[_focusedIndex].onClick.Invoke();
    }

    public void OpenRecipeList(InventoryAndSynthesis inventory, SynthesisCraftingAbility targetAbility)
    {
        if (inventory == null || targetAbility == null || _panelRoot == null) return;

        _boundInventory = inventory;
        _boundAbility = targetAbility;
        _panelRoot.SetActive(true);
        RebuildList();

        if (_spawnedButtons.Count > 0)
        {
            int activeIdx = _boundInventory.activeRecipe.IndexOf(_boundAbility.CurrentRecipe);
            _focusedIndex = activeIdx >= 0 ? activeIdx : 0;
            FocusButton(_focusedIndex);
        }
    }

    public void Close()
    {
        if (_panelRoot != null) _panelRoot.SetActive(false);
    }

    private void FocusButton(int index)
    {
        if (index < 0 || index >= _spawnedButtons.Count) return;

        _focusedIndex = index;
        _spawnedButtons[index].Select();

        if (_boundInventory != null && index < _boundInventory.activeRecipe.Count)
        {
            ShowRecipeDetail(_boundInventory.activeRecipe[index]);
        }
    }

    private void RebuildList()
    {
        for (int i = 0; i < _spawnedButtons.Count; i++)
        {
            Destroy(_spawnedButtons[i].gameObject);
        }
        _spawnedButtons.Clear();

        if (_boundInventory == null || _boundInventory.activeRecipe == null) return;

        for (int i = 0; i < _boundInventory.activeRecipe.Count; i++)
        {
            var recipe = _boundInventory.activeRecipe[i];
            Button btn = Instantiate(_recipeButtonPrefab, _listContainer);
            _spawnedButtons.Add(btn);

            bool isSelected = _boundAbility != null && _boundAbility.CurrentRecipe == recipe;
            if (btn.TryGetComponent<Image>(out var btnImage))
            {
                btnImage.color = isSelected ? _selectedColor : _normalColor;
            }

            var label = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
            {
                int stock = _boundInventory.GetItemCount(recipe.ResultItemId);
                string activeTag = isSelected ? " [AKTIF]" : "";
                label.text = $"{recipe.ResultItemId}{activeTag} \n (Stok: {stock}) \n (HP -{recipe.HpCost})";
            }

            // 1. Klik kiri mouse -> langsung pilih resep & tutup panel
            SynthesisRecipe capturedRecipe = recipe;
            btn.onClick.AddListener(() => SelectRecipe(capturedRecipe));

            // 2. Hover mouse (PointerEnter) -> otomatis fokus & tampilkan detail resep
            int capturedIndex = i;
            AddHoverListener(btn.gameObject, () => FocusButton(capturedIndex));
        }
    }

    private void AddHoverListener(GameObject target, UnityEngine.Events.UnityAction onHover)
    {
        EventTrigger trigger = target.GetComponent<EventTrigger>() ?? target.AddComponent<EventTrigger>();
        var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entry.callback.AddListener(_ => onHover());
        trigger.triggers.Add(entry);
    }

    public void ShowRecipeDetail(SynthesisRecipe recipe)
    {
        if (recipe == null || _boundInventory == null) return;

        if (_detailTitleText != null)
        {
            _detailTitleText.text = $"{recipe.ResultItemId} (x{recipe.ResultAmount})";
        }

        if (_detailRequirementsText != null)
        {
            _sb.Clear();
            _sb.AppendLine($"Biaya HP: -{recipe.HpCost}");
            _sb.AppendLine("Material:");

            foreach (var req in recipe.Requirements)
            {
                int owned = _boundInventory.GetItemCount(req.ID);
                string colorHex = owned >= req.Value ? "#88FF88" : "#FF7777";
                _sb.AppendLine($"- {req.ID}: <color={colorHex}>{owned}/{req.Value}</color>");
            }

            _detailRequirementsText.text = _sb.ToString();
        }
    }

    private void SelectRecipe(SynthesisRecipe recipe)
    {
        if (_boundAbility != null)
        {
            _boundAbility.SetCurrentRecipe(recipe);
        }
        Close();
    }
}
