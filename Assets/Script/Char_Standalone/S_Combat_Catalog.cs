using System.Collections.Generic;
using UnityEngine;

public class S_Combat_Catalog {
    private static S_Combat_Catalog instance;
    public static S_Combat_Catalog Instance => instance ??= new();
    public Dictionary<string,Ability> Database_Ability { get; private set; } = new();
    public Dictionary<string,Buff_Inst> Database_Buff { get; private set; } = new();
    private bool IsInit = false;
    private S_Combat_Catalog() { }
    //
    public void Init() {
        if (IsInit) return;
        IsInit = true;
    }
    public Ability GetAbility(string id) {
        if (string.IsNullOrEmpty(id)) return null;
        return Database_Ability.GetValueOrDefault(id);
    }
}
