using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Unit_Equip
{
    public Dictionary<EquipType, S_Equip> equip = new();
    [System.NonSerialized] public Unit Owner;

    public Unit_Equip() { }
    public Unit_Equip(Unit owner) => Owner = owner;

    public void Add(EquipType type, S_Equip newEquip, Unit owner = null)
    {
        Unit targetOwner = owner ?? Owner;
        if (newEquip == null || targetOwner == null) return;

        // Lepas equipment lama di slot yang sama jika ada
        if (equip.ContainsKey(type))
        {
            Remove(type);
        }

        newEquip.Type = type;
        newEquip.Owner = targetOwner;
        equip[type] = newEquip;

        // Daftarkan modul equipment ke Unit_Module dengan key slot (misal "Equip_Primary")
        if (newEquip.Module != null)
        {
            targetOwner.Module.OnEquip(newEquip.Module, $"Equip_{type}");
        }
    }

    public void Remove(EquipType type)
    {
        if (!equip.TryGetValue(type, out var oldEquip) || oldEquip == null) return;

        if (oldEquip.Owner != null && oldEquip.Module != null)
        {
            oldEquip.Owner.Module.OnUnequip($"Equip_{type}");
        }

        oldEquip.Owner = null;
        equip.Remove(type);
    }

    public S_Equip Get(EquipType type) => equip.TryGetValue(type, out var eq) ? eq : null;
}

[System.Serializable]
public class S_Equip
{
    public string EquipID;
    public EquipType Type;
    [System.NonSerialized] public Unit Owner;

    [SubclassSelector]
    [SerializeReference]
    public InstanceModule Module; // Otomatis terpasang ke Unit_Module saat Add() dipanggil
}
