using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(menuName = "Data/Facility/Blueprint")]
public class FacilityBlueprint : ScriptableObject
{
    public string blueprintId;
    public string blueprintName;
    public FacilityType requiredFacilityType = FacilityType.Processor;
    public float craftDuration = 2f;
    public List<ItemStack> inputs = new();
    public List<ItemStack> outputs = new();
}