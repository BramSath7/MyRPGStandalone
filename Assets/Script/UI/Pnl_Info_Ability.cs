using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class Pnl_Info_Ability : MonoBehaviour {
    public static Pnl_Info_Ability instance;
    [Header("6 Equipped Slots (Basic, Skill, Spell, Ultimate, Extra1, Extra2)")]
    public AbilitySlotUI[] EquippedSlots = new AbilitySlotUI[7];

    [Header("Ability List")]
    public Info_Ability Prefab;
    public Transform ParentSpawn;

    private Unit Data;
    private readonly List<Info_Ability> spawnedItems = new();
    private void Awake()
    {
        instance = this;
        gameObject.SetActive(false);
    }
    public void Toggle(Unit unit)
    {
        if (gameObject.activeInHierarchy && Data == unit)
        {
            gameObject.SetActive(false);
            return;
        }

        if (unit == null)
        {
            SetTargetUnit(null);
            gameObject.SetActive(false);
            return;
        }

        SetTargetUnit(unit);

        if (!gameObject.activeInHierarchy)
        {
            gameObject.SetActive(true);
        }
        else
        {
            RefreshUI();
        }
    }

    private void OnEnable()
    {
        Subscribe();
        RefreshUI();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void SetTargetUnit(Unit newUnit)
    {
        if (Data == newUnit) return;

        Unsubscribe();
        Data = newUnit;
        if (gameObject.activeInHierarchy)
        {
            Subscribe();
        }
    }

    private void Subscribe()
    {
        if (Data != null && Data.Abilities != null)
        {
            Data.Abilities.OnChanged -= RefreshUI;
            Data.Abilities.OnChanged += RefreshUI;
        }
    }

    private void Unsubscribe()
    {
        if (Data != null && Data.Abilities != null)
        {
            Data.Abilities.OnChanged -= RefreshUI;
        }
    }

    private void RefreshUI()
    {
        if (Data == null || Data.Abilities == null)
        {
            ClearAllSlots();
            HideAllItems();
            return;
        }

        // 1. Bind 6 Tombol Slot Utama & Extra
        RefreshEquippedSlots();

        // 2. Bind Daftar Semua Ability
        List<Ability> abilities = Data.Abilities.GetAllAbilities(true);
        int count = abilities.Count;

        while (spawnedItems.Count < count)
        {
            Info_Ability item = Instantiate(Prefab, ParentSpawn);
            spawnedItems.Add(item);
        }

        for (int i = 0; i < spawnedItems.Count; i++)
        {
            if (i < count)
            {
                spawnedItems[i].gameObject.SetActive(true);
                spawnedItems[i].Bind(abilities[i], Data.Abilities);
            }
            else
            {
                spawnedItems[i].gameObject.SetActive(false);
            }
        }
    }

    private void RefreshEquippedSlots() {
        if (EquippedSlots == null) return;

        Unit_Ability ua = Data.Abilities;
        Ability[] slotAbilities = new Ability[7] {
            ua.CurrentBasic,
            ua.CurrentSkill,
            ua.CurrentSpell,
            ua.CurrentUltimate,
            ua.activeSlot != null && ua.activeSlot.Count > 0 ? ua.activeSlot[0] : null,
            ua.activeSlot != null && ua.activeSlot.Count > 1 ? ua.activeSlot[1] : null,
            ua.activeSlot != null && ua.activeSlot.Count > 2 ? ua.activeSlot[2] : null,
        };

        for (int i = 0; i < EquippedSlots.Length; i++)
        {
            if (EquippedSlots[i] == null) continue;
            Ability targetAb = i < slotAbilities.Length ? slotAbilities[i] : null;
            EquippedSlots[i].Bind(targetAb, OnEquippedSlotClicked);
        }
    }

    private void OnEquippedSlotClicked(Ability clickedAbility)
    {
        if (clickedAbility == null || Data == null || Data.Abilities == null) return;

        // Jika yang diklik adalah Extra1 / Extra2 (berada di activeSlot), langsung lepas (Unequip)
        if (Data.Abilities.IsInActiveSlot(clickedAbility))
        {
            Data.Abilities.RemoveFromActiveSlot(clickedAbility);
        }
    }

    private void ClearAllSlots()
    {
        if (EquippedSlots == null) return;
        for (int i = 0; i < EquippedSlots.Length; i++)
        {
            EquippedSlots[i]?.Bind(null, null);
        }
    }

    private void HideAllItems()
    {
        for (int i = 0; i < spawnedItems.Count; i++)
        {
            spawnedItems[i].gameObject.SetActive(false);
        }
    }
}

[System.Serializable]
public class AbilitySlotUI {
    public string SlotLabel; // Isi di Inspector: Basic, Skill, Spell, Ultimate, Extra 1, Extra 2
    public Button BtnSlot;
    public Image Icon;
    public TextMeshProUGUI TxtName;

    [System.NonSerialized] public Ability BoundAbility;

    public void Bind(Ability ability, System.Action<Ability> onClickCallback)
    {
        BoundAbility = ability;
        bool hasAbility = ability != null && ability.Data != null && !string.IsNullOrEmpty(ability.Data.ID);

        if (Icon != null)
        {
            Icon.sprite = hasAbility ? ability.CurrentIcon : null;
            Icon.enabled = hasAbility && ability.CurrentIcon != null;
        }

        if (TxtName != null)
        {
            if (hasAbility)
            {
                string displayName = string.IsNullOrEmpty(ability.Data.Name) ? ability.Data.ID : ability.Data.Name;
                TxtName.text = displayName;
            }
            else
            {
                TxtName.text = $"{SlotLabel}\n(Empty)";
            }
        }

        if (BtnSlot != null)
        {
            BtnSlot.onClick.RemoveAllListeners();
            BtnSlot.interactable = hasAbility;
            if (hasAbility && onClickCallback != null)
            {
                BtnSlot.onClick.AddListener(() => onClickCallback.Invoke(BoundAbility));
            }
        }
    }
}