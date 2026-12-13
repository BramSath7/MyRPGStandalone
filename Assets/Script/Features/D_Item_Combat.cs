using UnityEngine;
[CreateAssetMenu(menuName = "Data/Item/Combat")]
public class D_Item_Combat : Data_Item {
    public Item_Combat_Type CombatType = Item_Combat_Type.Bread;
    protected override void OnValidate() {
        base.OnValidate();
        Type = ItemType.Consumable;
    }
}
public class Item_Combat : ItemCollection {
    public Item_Combat_Type CombatType;
    public Unit Owner { get; private set; }
    private GameObject prefab;

    public Item_Combat(D_Item_Combat data) : base(data) {
        if (data != null) CombatType = data.CombatType;
    }
    public void Attach(Unit owner) {
        if (Owner == owner) return;
        Detach();
        Owner = owner;
        if (Owner != null) OnAttach();
    }

    public void Detach() {
        if (Owner == null) return;
        OnDetach();
        Owner = null;
    }

    protected virtual void OnAttach() {
        if (CombatType == Item_Combat_Type.Bomb && GameCatalog.Instance != null) {
            prefab = GameCatalog.Instance.GetPrefab("Prop_Item");
        }
    }

    protected virtual void OnDetach()
    {
        prefab = null;
    }

    public void OnClick() => Use();

    public bool Use() {
        if (Owner == null || Current <= 0) return false;

        bool used = CombatType switch {
            Item_Combat_Type.Bread => UseBread(),
            Item_Combat_Type.Bomb => UseBomb(),
            _ => false
        };

        return used && Spend(1);
    }

    private bool UseBread() {
        var hp = Owner.Stats.Get<GamePoint>("Health");
        if (hp == null || hp.IsFull) return false;
        hp.Regen(5f);
        return true;
    }

    private bool UseBomb() {
        if (prefab == null) return false;
        Game_Pool.Instance.GetPool<Obj_Prop>(prefab).Get(Owner.CurrentPos, Quaternion.identity);
        return true;
    }
}


public enum Item_Combat_Type {
    Bread, Bomb, Relic,
}
