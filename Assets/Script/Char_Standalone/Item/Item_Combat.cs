using UnityEngine;

public class Item_Combat : ItemCollection {
    public Item_Combat_Type Type;
    public Unit GM => Standalone_Manager.Instance.LoadedRuntime;

    private GameObject prefab;

    public Item_Combat(GameObject propPrefab = null) {
        prefab = propPrefab;
    }

    public void OnClick() {
        Use();
    }

    public bool Use() {
        if (GM == null) return false;

        switch (Type) {
            case Item_Combat_Type.Bread:
                var hp = GM.Stats.Get<GamePoint>("Health");
                if (hp == null || hp.IsFull) return false;
                hp.Regen(5f);
                return true;

            case Item_Combat_Type.Bomb:
                if (prefab == null) return false;
                Vector2 pos = GM.CurrentPos;
                var bombPool = Game_Pool.Instance.GetPool<Obj_Prop>(prefab);
                var bomb = bombPool.Get(pos, Quaternion.identity);
                return true;

            case Item_Combat_Type.Relic:
                return false;
        }

        return false;
    }
}

public enum Item_Combat_Type {
    Bread, Bomb, Relic,
}

public enum RelicType
{

}
