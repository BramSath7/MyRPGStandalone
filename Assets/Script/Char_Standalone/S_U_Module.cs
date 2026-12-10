using System.Collections.Generic;
using UnityEngine;


[System.Serializable]
public class Unit_Module {
    public string ID;
    public string Name;
    public Rarity Rarity;

    // Daftar stat dan ability yang dibawa modul ini
    public List<Stat_Module> StatModifiers = new();
    public List<string> AbilityIDs = new(); // Atau referensi SO Ability

    // Runtime State
    [System.NonSerialized] public Unit Owner;
    [System.NonSerialized] private bool _isEquipped;

    public virtual void OnEquip(Unit owner) {
        if (_isEquipped) return;
        Owner = owner;
        _isEquipped = true;

        // 1. Pasang Stats (Boost / Extra)
        foreach (var statMod in StatModifiers) {
            statMod.Apply(Owner, ID);
        }

        // 2. Pasang Abilities
        foreach (var abilityId in AbilityIDs) {
            Owner.Abilities?.AddAbility(abilityId, this);
        }
    }

    public virtual void OnUnequip() {
        if (!_isEquipped || Owner == null) return;

        // 1. Lepas semua stat yang berasal dari modul ini
        foreach (var statMod in StatModifiers) {
            statMod.Remove(Owner, this);
        }

        // 2. Lepas semua ability dari modul ini
        foreach (var abilityId in AbilityIDs) {
            Owner.Abilities?.RemoveAllAbilitiesFromSource(this);
        }

        _isEquipped = false;
        Owner = null;
    }

    public virtual void Update(float dt)
    {
        // Jika modul punya efek pasif berbasis waktu (misal: regen tiap 5 detik)
    }
}

[System.Serializable]
public class Stat_Module {
    public string TargetStatID; // misal: "Health", "Attack", "CritRate"
    public float Value;
    public bool IsPercentage;   // True = Boost %, False = Flat/Extra
    public bool IsResource;     // True = GamePoint (HP/Mana), False = GameStat
    public bool IsBooster;
    private PointModifier mod;
    public void Apply(Unit owner, string source) {
        if (IsBooster) {
            mod = new PointModifier(source, Value, IsPercentage);
            owner.Stats.Get(TargetStatID).AddModifier(mod);
        }
        else {
            if (IsResource) {
                var gp = new GamePoint(Value);
                owner.Stats.Add(gp, TargetStatID);
            }
            else {
                var gs = new GameStat(Value);
            }
        }
    }
    public void Remove(Unit owner, object source) {
        if (IsBooster) owner.Stats.Get(TargetStatID).RemoveModifier(mod);
        else owner.Stats.Remove(TargetStatID);
    }
}