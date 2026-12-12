using UnityEngine;

[CreateAssetMenu(menuName = "Data/Facility/Raw")]
public class FacilityTemplate: ScriptableObject {
    public string FacilityID;
    public string FacilityName;
    public FacilityType Type;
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
}