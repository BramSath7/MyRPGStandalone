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
    public Dictionary<object, List<Ability>> abilities = new();
    public List<Ability> activeSlot = new(); 
    public int MaxActiveSlots = 3;
    //
    public event System.Action OnChanged;
    [System.NonSerialized] private Unit Owner;
    //
    public Unit_Ability(Unit owner) { Owner = owner; }
    // Tambahkan ke dalam class Unit_Ability
    public void InitBaseAbilities() {
        Basic?.Attach(Owner);
        Skill?.Attach(Owner);
        Spell?.Attach(Owner);
        Ultimate?.Attach(Owner);
    }
    public void SetSkill(Ability overrideBasic = null, Ability overrideSkill = null, Ability overrideSpell = null, Ability overrideUlt = null) {
        OverrideBasic?.Detach();
        OverrideSkill?.Detach();
        OverrideSpell?.Detach();
        OverrideUltimate?.Detach();

        OverrideBasic = overrideBasic;
        OverrideSkill = overrideSkill;
        OverrideSpell = overrideSpell;
        OverrideUltimate = overrideUlt;

        OverrideBasic?.Attach(Owner);
        OverrideSkill?.Attach(Owner);
        OverrideSpell?.Attach(Owner);
        OverrideUltimate?.Attach(Owner);

        OnChanged?.Invoke();
    }
    // Dipanggil oleh Unit_Module saat OnEquip
    public Ability AddAbility(string abilityID, object source, bool autoEquipToSlot = true) {
        Ability newAbility = AbilityCatalog.Instance.Get(abilityID, Owner);
        if (newAbility == null) return null;
        if (newAbility.Owner == null) {
            newAbility.Attach(Owner);
        }
        if (!abilities.ContainsKey(source)) {
            abilities[source] = new List<Ability>();
        }
        abilities[source].Add(newAbility);

        // 3. Opsional: langsung pasang ke activeSlot jika masih kosong
        if (autoEquipToSlot &&CanEquipToActiveSlot(newAbility) && activeSlot.Count < MaxActiveSlots) {
            SetActive(newAbility);
        } else {
            OnChanged?.Invoke();
        }
        return newAbility;
    }
    public Ability GetAbility(string id) {
        if (string.IsNullOrEmpty(id)) return null;

        if (CurrentBasic?.Data?.ID == id) return CurrentBasic;
        if (CurrentSkill?.Data?.ID == id) return CurrentSkill;
        if (CurrentSpell?.Data?.ID == id) return CurrentSpell;
        if (CurrentUltimate?.Data?.ID == id) return CurrentUltimate;

        for (int i = 0; i < activeSlot.Count; i++)
        {
            if (activeSlot[i]?.Data?.ID == id) return activeSlot[i];
        }

        foreach (var list in abilities.Values)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i]?.Data?.ID == id) return list[i];
            }
        }

        return null;
    }
    public IEnumerable<Ability> GetAllAbilities() {
        if (CurrentBasic != null) yield return CurrentBasic;
        if (CurrentSkill != null) yield return CurrentSkill;
        if (CurrentSpell != null) yield return CurrentSpell;
        if (CurrentUltimate != null) yield return CurrentUltimate;

        // Sertakan juga base ability jika sedang tertimpa Override (agar armament dari base skill tetap ditemukan)
        if (OverrideBasic != null && Basic != null) yield return Basic;
        if (OverrideSkill != null && Skill != null) yield return Skill;
        if (OverrideSpell != null && Spell != null) yield return Spell;
        if (OverrideUltimate != null && Ultimate != null) yield return Ultimate;

        for (int i = 0; i < activeSlot.Count; i++)
        {
            if (activeSlot[i] != null) yield return activeSlot[i];
        }
    }
    public List<Ability> GetAllAbilities(bool includePassiveDict = true) {
        List<Ability> result = new();

        void AddUnique(Ability ability)
        {
            if (ability != null && ability.Data != null && !string.IsNullOrEmpty(ability.Data.ID) && !result.Contains(ability))
            {
                result.Add(ability);
            }
        }

        // 1. Slot utama (otomatis memakai Override jika aktif)
        AddUnique(CurrentBasic);
        AddUnique(CurrentSkill);
        AddUnique(CurrentSpell);
        AddUnique(CurrentUltimate);

        // 2. Slot tambahan aktif (activeSlot)
        if (activeSlot != null)
        {
            foreach (var ability in activeSlot)
            {
                AddUnique(ability);
            }
        }

        // 3. Ability tambahan/pasif dari dictionary (misal dari Module, Buff, atau Trait)
        if (includePassiveDict && abilities != null)
        {
            foreach (var list in abilities.Values)
            {
                if (list == null) continue;
                foreach (var ability in list)
                {
                    AddUnique(ability);
                }
            }
        }

        return result;
    }

    // Dipanggil oleh Unit_Module saat OnUnequip
    public void RemoveAllAbilitiesFromSource(object source) {
        if (!abilities.TryGetValue(source, out var list)) return;
        for (int i = 0; i < list.Count; i++) {
            var ab = list[i];
            if (ab == null) continue;

            activeSlot.Remove(ab);
            ab.Detach(); // Pastikan selalu di-Detach meskipun tidak sedang di activeSlot
        }
        abilities.Remove(source);
        OnChanged?.Invoke();
    }
    //
    public bool IsInActiveSlot(Ability ability)
        => activeSlot != null && ability != null && activeSlot.Contains(ability);
    public bool IsMainSlot(Ability ability) {
        if (ability == null) return false;
        return ability == CurrentBasic || ability == CurrentSkill ||
            ability == CurrentSpell || ability == CurrentUltimate;
    }
    public bool CanEquipToActiveSlot(Ability ability) {
        if (ability == null || ability.Data == null || string.IsNullOrEmpty(ability.Data.ID)) return false;

        // Tidak bisa memasukkan slot bawaan (Basic, Skill, Spell, Ultimate)
        if (ability == Basic || ability == Skill || ability == Spell || ability == Ultimate ||
            ability == OverrideBasic || ability == OverrideSkill || ability == OverrideSpell || ability == OverrideUltimate)
        {
            return false;
        }

        // Opsional: abaikan jika tipe ability adalah Passive
        if (ability.Data.CastType == ActionType.Passive) {
            return false;
        }

        return true;
    }
    public void SetActive(Ability ability) {
        if (ability == null || activeSlot.Contains(ability)) return;
        if (activeSlot.Count >= MaxActiveSlots) return;

        activeSlot.Add(ability);
        if (ability.Owner== null) { ability.Attach(Owner); }
        OnChanged?.Invoke();
    }
    public void RemoveFromActiveSlot(Ability ability) {
        if (ability != null && activeSlot.Remove(ability)) {
            ability.Detach();
            OnChanged?.Invoke();
        }
    }
    public void ToggleActiveSlot(Ability ability) {
        if (IsInActiveSlot(ability)) {
            RemoveFromActiveSlot(ability);
        }
        else if (CanEquipToActiveSlot(ability))
        {
            SetActive(ability);
        }
    }
    public void ToggleExtraSlot(Ability ability)
    {
        if (ability == null || IsMainSlot(ability)) return;
        if (IsInActiveSlot(ability)) { RemoveFromActiveSlot(ability); }
        else { if (activeSlot.Count < MaxActiveSlots) SetActive(ability); }
    }
    //
    public void ClearAll() {
        CancelAll();

        Basic?.Detach();
        Skill?.Detach();
        Spell?.Detach();
        Ultimate?.Detach();

        SetSkill(null, null, null, null);

        for (int i = activeSlot.Count - 1; i >= 0; i--)
        {
            activeSlot[i]?.Detach();
        }
        activeSlot.Clear();

        foreach (var list in abilities.Values)
        {
            for (int i = 0; i < list.Count; i++)
            {
                list[i]?.Detach();
            }
        }
        abilities.Clear();
        OnChanged?.Invoke();
    }
    public void CancelAll() {
        Basic?.Cancel();
        Skill?.Cancel();
        Spell?.Cancel();
        Ultimate?.Cancel();

        OverrideBasic?.Cancel();
        OverrideSkill?.Cancel();
        OverrideSpell?.Cancel();
        OverrideUltimate?.Cancel();

        for (int i = 0; i < activeSlot.Count; i++) {
            activeSlot[i]?.Cancel();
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
    public void NotifyCombatStart() {
        foreach (var ab in GetAllAbilities()) {
            ab?.CombatStart();
        }
    }

    public void NotifyCombatEnd() {
        CancelAll();
        foreach (var ab in GetAllAbilities()) {
            ab?.CombatEnd();
        }
    }
    public void NotifyChanged() => OnChanged?.Invoke();
}
