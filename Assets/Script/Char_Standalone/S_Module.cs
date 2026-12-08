using System.Collections.Generic;
public class Unit_000: Unit {
    public List<AbilityBranch> Branch;
    public Dictionary<int,Ability> ActiveSlot;
    public Unit_000() {
        Name = "CustomUnit";
    }
    //
    public List<AbilityBranch> GetAbilityTree() {
        return new List<AbilityBranch>();
    }
    public void AddModule() { }
    public void RemoveModule() { }
}
public enum RootType { 
    Slash, Punch, Throw, Grab, 
    Kick, Dash, 
    Thrust, Bash, Stance, Guard, 
    Bite, 
    Pulse, Infuse, Channel, Sense,
    Hand, Foot, Body, Spirit
}
public enum NodeTier { Root, Branch, Leaf }
public class AbilityNode {
    public string NodeID;
    public NodeTier Tier;
    public List<string> ReqRoot;
    public string ReqWeapon;
    public string ReqScroll;
    public string ReqModule;
    public bool IsUnlocked;
    public Dictionary<string, float> StatMod;
    public string GrantedSkill;
}
public class AbilityBranch {
    public List<AbilityNode> RootNode;
    public List<AbilityNode> allNodes;
}