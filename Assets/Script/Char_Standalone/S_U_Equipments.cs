using System.Collections.Generic;
using UnityEngine;
[System.Serializable]
public class Unit_Equip {
    public Dictionary<EquipType, S_Equip> equip;
    public void Add(EquipType type, S_Equip equip, Unit owner) {

    }
    public void Remove(EquipType type) {

    }
}

public enum EquipType { 
    Head, Body, Primary, Secondary, Accesories, Gloves, Boots, None
}
public enum EqupHead { }

[System.Serializable]
public class S_Equip {
    public EquipType Type;
    [System.NonSerialized] public Unit Owner;
    public S_Equip(Unit owner) => Owner = owner;
    public event System.Action<S_Equip> OnCombatStart;
    public event System.Action<S_Equip> OnCombatEnd;
    public void Start() => OnCombatStart?.Invoke(this);
    public void End() => OnCombatEnd?.Invoke(this);
}