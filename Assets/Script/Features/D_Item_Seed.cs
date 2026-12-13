using System.Collections.Generic;
using UnityEngine;


[CreateAssetMenu(menuName = "Data/Item/Seed")]
public class Data_Seed : Data_Item
{
    [Header("Growth")]
    public float GrowDuration = 60f;
    public int HarvestStages = 3;
    public bool RegrowsAfterHarvest = false;

    [Header("Environment")]
    [Range(0f, 100f)] public float RadiationTolerance = 50f;
    public SoilPreference Soil = SoilPreference.Dry;

    [Header("Yield")]
    public List<ItemStack> HarvestOutputs = new();
    public Data_Seed BonusSeedDrop;
    [Range(0f, 1f)] public float BonusSeedChance = 0.25f;

    protected override void OnValidate()
    {
        base.OnValidate();
        Type = ItemType.Seed;
        GrowDuration = Mathf.Max(1f, GrowDuration);
        HarvestStages = Mathf.Max(1, HarvestStages);
    }
}

public enum SoilPreference
{
    Dry,
    Humid,
    Wetland
}