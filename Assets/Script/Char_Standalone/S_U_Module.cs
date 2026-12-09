using UnityEngine;

public class Unit_Module {
    // Module Data
    // Moule runtime 
}
public class Stat_Module {
    public string ID;
    public string Name;
    public float Value;
    public bool Resources;
    public GameStat GetStat() {
        if (Resources) {
            return new GamePoint(Value);
        }
        return new GameStat(Value);
    }
    public void Init(Unit owner) {

    }
}
// Stats 
//      Boost 
//      Extra 