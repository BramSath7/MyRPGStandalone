using System.Collections.Generic;

public static class CombatScale {
    public static Dictionary<Faction, CombatEfficiency> Dict = new() {
        { Faction.Player, new CombatEfficiency() },
        { Faction.Enemy, new CombatEfficiency() }
    };
    public static CombatEfficiency Get(Faction fac) {
        if (!Dict.TryGetValue(fac, out var eff)) {
            eff = new CombatEfficiency();
            Dict[fac] = eff;
        }
        return eff;
    }

    public static void Reset()
    {
        Dict[Faction.Player] = new CombatEfficiency();
        Dict[Faction.Enemy] = new CombatEfficiency();
    }
}

public enum Faction { Player, Enemy }
[System.Serializable]
public class CombatEfficiency {
    public float Attack = 1f;
    public float CriticalRate = 1f;
    public float CritialDamage = 1f;
    public float DoT = 1f;
    //
    public float Health = 1f;
    public float Defense = 1f;
    public float Shield = 1f;
    public float Regen = 1f;
    public float IncomeHeal = 1f;
    //
    public float Speed = 1f;
    public float Cooldown = 1f;
    //
    public float HeatAtk = 1f;
    public float ColdAtk = 1f;
    public float SonicAtk = 1f;
}