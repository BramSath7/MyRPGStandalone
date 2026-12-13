using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Item/Blueprint")]
public class FacilityBlueprint : Data_Item {
    public FacilityType requiredFacilityType = FacilityType.Processor;
    public float craftDuration = 2f;
    public List<ItemStack> inputs = new();
    public List<ItemStack> outputs = new();

    protected override void OnValidate() {
        base.OnValidate();
        Type = ItemType.Blueprint;
        Limit = 1;
    }
}