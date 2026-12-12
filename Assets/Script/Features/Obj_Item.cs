using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Obj_Item : MonoBehaviour {
    public string ID;
    public string Name;
    public int Amount = 1;

    private bool collected;

    private void Awake() {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnEnable() {
        collected = false;
    }
    public void Init(string id, string name, int amount) {
        ID = id;
        Name = name;
        Amount = amount;
    }
    private void OnTriggerEnter2D(Collider2D other) {
        if (collected) return;
        if (other.GetComponentInParent<Object_Character>() == null) return;

        var item = A_Inventory.Instance?.GetItem(ID);
        if (item == null) return;

        collected = true;
        item.Gain(Amount);
        gameObject.SetActive(false);
    }
}
