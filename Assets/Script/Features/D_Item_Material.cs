
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Item/Material")]
public class Data_Material : Data_Item {
    public MaterialOrigin Category = MaterialOrigin.Mineral;
    public string RootMaterial;

    protected override void OnValidate() {
        base.OnValidate();
        Type = ItemType.Material;
    }
}
