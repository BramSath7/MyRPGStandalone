using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Trait")]
public class Trait_Data : ScriptableObject, ICatalog {
    [SerializeField] private string id;
    public string ID => id;
    // Stat bonus 
}




public class Trait_Instance {
    public Trait_Data Data;
    public void Init() { }
    public virtual void OnAdd() { }
    public virtual void OnRemove() { }
    public virtual void OnUpdate() { }
}
public class Trait_Runtime {
    public List<Trait_Instance> Traits;
}