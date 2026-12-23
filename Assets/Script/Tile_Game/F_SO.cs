using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Facility/Raw")]
public class FacilityTemplate: ScriptableObject {
    public string FacilityID;
    public string FacilityName;
    public FacilityType Type;
    public PhenomenonType Req;
    [SpritePreview]
    public Sprite uiIcon;
    public GameObject prefab;
    [Header("Ukuran & Visual")]
    public Vector2Int size = Vector2Int.one;
    public string sortingLayer = "Buildings";
    public bool canRotate = true;
    public int effectRadius = 0;
    [Tooltip("Storage")] public int StorageCapacity = 50;
    [Tooltip("Processing")] public float ProcessDuration = 2f;
    [Tooltip("Generator")] public int powerGeneration = 0;
    [Tooltip("Usage")] public int PowerConsumption = 10;
    [Tooltip("Unit")] public int WorkerSlot = 2;
    [Header("Blueprint per Level")]
    public List<FacilityLevelBlueprint> levelBlueprints = new();
    public List<FacilityBlueprint> GetAvailableBlueprints(int baseLevel) {
        List<FacilityBlueprint> result = new();
        if (levelBlueprints.Count == 0 || baseLevel <= 0) return result;

        int maxIndex = Mathf.Min(baseLevel - 1, levelBlueprints.Count - 1);
        for (int i = 0; i <= maxIndex; i++) {
            var group = levelBlueprints[i];
            if (group == null) continue;

            foreach (var bp in group.blueprints) {
                if (bp != null && !result.Contains(bp))
                    result.Add(bp);
            }
        }
        return result;
    }
    [Header("Extractor")]
    public string MinedID;
    public int yieldPerCycle = 1;
}

[Serializable]
public class FacilityLevelBlueprint {
    public List<FacilityBlueprint> blueprints = new();
}