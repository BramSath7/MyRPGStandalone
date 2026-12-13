
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Item/Material")]
public class Data_Material : Data_Item
{
    public MaterialCategory Category = MaterialCategory.Mineral;
    public string RootMaterial;

    protected override void OnValidate()
    {
        base.OnValidate();
        Type = ItemType.Material;
    }
}
