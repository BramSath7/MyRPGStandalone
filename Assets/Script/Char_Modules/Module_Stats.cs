using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Module/Stat")]
public class StatDef : ScriptableObject {
    public string ID;
    public string DisplayName;
}
[System.Serializable]
public class StatEntry {
    public StatDef Definition;
    public GameStat Stat;
}
[System.Serializable]
public class Unit_BaseStat {
    public float Health;
    public float AttackPower, AttackIntensity, AttackLuck, AttackCrit, AttackForce;
    public float DEF, RES, Weight;
    public float FireIntensity, IceIntensity, LightningIntensity, PhysicalIntensity;
}
public enum StatType {
    Health, Energy, Mana, QI,
    AttackPower, AttackIntensity, AttackCrit, AttackCritDmg, AttackForce,
    Defense, Resistance, Weight,
    FireDmg, IceDmg, LighningDmg, PhysicalDmg,
    TrueDmg, CorruptDmg
}
