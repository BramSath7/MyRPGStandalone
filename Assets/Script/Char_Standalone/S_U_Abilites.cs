using System.Collections.Generic;

[System.Serializable]
public class Unit_Ability {
    public Ability Basic = new();
    public Ability Skill = new();
    public Ability Spell = new();
    public Ability Ultimate = new();

    public Ability OverrideBasic;
    public Ability OverrideSkill;
    public Ability OverrideSpell;
    public Ability OverrideUltimate;

    public Ability CurrentBasic => OverrideBasic != null ? OverrideBasic : Basic;
    public Ability CurrentSkill => OverrideSkill != null ? OverrideSkill : Skill;
    public Ability CurrentSpell => OverrideSpell != null ? OverrideSpell : Spell;
    public Ability CurrentUltimate => OverrideUltimate != null ? OverrideUltimate : Ultimate;

    // Ubah jadi List<Ability> per source agar 1 modul bisa kasih banyak skill
    public Dictionary<object, List<Ability>> abilities = new();
    public List<Ability> activeSlot = new(); // Pastikan di-new() agar tidak NullReferenceException
    public int MaxActiveSlots = 3;

    public event System.Action OnChanged;
    [System.NonSerialized] private Unit Owner;
    public Unit_Ability(Unit owner) { Owner = owner; }
    public void SetSkill(Ability overrideBasic = null, Ability overrideSkill = null, Ability overrideSpell = null, Ability overrideUlt = null) {
        overrideBasic?.Detach();
        overrideSkill?.Detach();
        overrideSpell?.Detach();
        overrideUlt?.Detach();
        
        OverrideBasic = overrideBasic;
        OverrideSkill = overrideSkill;
        OverrideSpell = overrideSpell;
        OverrideUltimate = overrideUlt;

        overrideBasic?.Attach(Owner);
        overrideSkill?.Attach(Owner);
        overrideSpell?.Attach(Owner);
        overrideUlt?.Attach(Owner);

        OnChanged?.Invoke();
    }

    // Dipanggil oleh Unit_Module saat OnEquip
    public Ability AddAbility(string abilityID, object source, bool autoEquipToSlot = true) {
        // 1. Ambil template/instance baru dari Catalog milikmu
        Ability newAbility = AbilityCatalog.Instance.Create(abilityID, Owner);
        if (newAbility == null) return null;

        // 2. Masukkan ke tampungan berdasarkan source (modul)
        if (!abilities.ContainsKey(source)) {
            abilities[source] = new List<Ability>();
        }
        abilities[source].Add(newAbility);

        // 3. Opsional: langsung pasang ke activeSlot jika masih kosong
        if (autoEquipToSlot && activeSlot.Count < MaxActiveSlots) {
            SetActive(newAbility);
        }

        OnChanged?.Invoke();
        return newAbility;
    }

    // Dipanggil oleh Unit_Module saat OnUnequip
    public void RemoveAllAbilitiesFromSource(object source) {
        if (!abilities.TryGetValue(source, out var list)) return;

        // Hapus semua ability milik source ini dari activeSlot juga
        for (int i = 0; i < list.Count; i++) {
            RemoveFromActiveSlot(list[i]);
        }

        abilities.Remove(source);
        OnChanged?.Invoke();
    }
    public void SetActive(Ability ability) {
        if (ability == null || activeSlot.Contains(ability)) return;
        if (activeSlot.Count >= MaxActiveSlots) return;

        activeSlot.Add(ability);
        ability.Attach(Owner);
        OnChanged?.Invoke();
    }
    public void RemoveFromActiveSlot(Ability ability) {
        if (ability != null && activeSlot.Remove(ability)) {
            ability.Detach();
            OnChanged?.Invoke();
        }
    }
    //
    public void Update(float dt) {
        Basic?.Update(dt);
        Skill?.Update(dt);
        Spell?.Update(dt);
        Ultimate?.Update(dt);

        OverrideBasic?.Update(dt);
        OverrideSkill?.Update(dt);
        OverrideSpell?.Update(dt);
        OverrideUltimate?.Update(dt);

        for (int i = 0; i < activeSlot.Count; i++) {
            activeSlot[i]?.Update(dt);
        }
    }
}
