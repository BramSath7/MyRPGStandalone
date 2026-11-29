using UnityEngine;
using System.Collections.Generic;

public class Game_Lord {
    public string ID; 
    public string Name;
    public Lord_Stat Stat;
    public virtual void OnInit() { }
    public virtual Unit GetModel() => null;
}
public class  Lord_Stat {
    public float STR, INT, AGI, VIT, DEX, CHA;
}
public class LoserLord: Game_Lord {
    public LoserLord() {
        ID = "loser_ord";
        Name = "LoserLord";
    }
    public override void OnInit() {
        
    }
    public override Unit GetModel() {
        var model = new Unit();
        var stat = new Unit_Stat();

        var baseHealth = (Stat.STR * 1.1f) + (Stat.VIT * 1.5f);
        var stat_health = new GamePoint(baseHealth);
        var stat_attack = new GameStat();



        return model;
    }
}