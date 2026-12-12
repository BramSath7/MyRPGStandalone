using System;
using UnityEngine;
[System.Serializable]
public class BaseSlot {
    public Vector2Int gridPosition;
    public bool isOccupied;
    public FacilityObject placedFacility; // Merujuk langsung ke script object-nya
    public Vector2Int originPosition;

    public BaseSlot(Vector2Int pos) {
        gridPosition = pos;
        isOccupied = false;
    }

    public void Occupy(FacilityObject facility, Vector2Int origin) {
        isOccupied = true;
        placedFacility = facility;
        originPosition = origin;
    }

    public void Clear() {
        isOccupied = false;
        placedFacility = null;
    }
}
public abstract class FacilityModule {
    protected FacilityObject owner;
    public virtual void Initialize(FacilityObject facility) { owner = facility; }
    public virtual void OnTick(float deltaTime) { }
    public virtual void OnRemoved() { }
}

public enum FacilityType
{
    Extractor, Processor, Logistics, Storage,
    Socialize, Habitation, Medical,
    Generator, Command, Research,
    Defense, Beacon
}

public readonly struct FacilityPickerOption
{
    public readonly string label;
    public readonly Action onSelect;

    public FacilityPickerOption(string label, Action onSelect)
    {
        this.label = label;
        this.onSelect = onSelect;
    }
}

public struct FacilityPreviewInfo
{
    public FacilityTemplate template;
    public Vector3Int cellPos;
    public Vector2Int rotatedSize;
    public int rotationZ;
    public bool isValid;
    public string reason;
    public string moduleDetails;
}

public struct FacilityObjectPreviewInfo
{
    public FacilityObject facility;
    public Vector2Int originCell;
    public Vector2Int rotatedSize;
    public int rotationZ;
    public string moduleDetails;
}