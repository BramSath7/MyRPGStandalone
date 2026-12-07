using System.Collections.Generic;
using UnityEngine;

public class S_U_Equipments {
    public Dictionary<EquipType,S_Equip> equip;
}

public enum EquipType { 
    Head, Body, Primary, Secondary, Accesories, Gloves, Boots 
}
public enum EqupHead { }

public class S_Equip {
    public EquipType Type;
    public void OnAttach() {

    }
    public void OnDetach()
    {

    }
}