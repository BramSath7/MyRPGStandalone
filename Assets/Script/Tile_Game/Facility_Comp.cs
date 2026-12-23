using System;
using UnityEngine;

public enum PhenomenonType { None, MineralVein, LiquidSeep, GasVent, RadiationZone }
[System.Serializable]
public class EnvironmentNode {
    public PhenomenonType Type;
    public string ResourceID; // Contoh: "IronOre", "CrudeOil", "CondensedEther"
    public float YieldMultiplier = 1.0f; // Kecepatan ekstraksi
    public int RemainingAmount = -1; // -1 jika infinite
}

[System.Serializable]
public class BaseSlot {
    public Vector2Int gridPosition;
    public bool isOccupied;
    public FacilityObject placedFacility; // Merujuk langsung ke script object-nya
    public Vector2Int originPosition;

    public EnvironmentNode node;
    public PhenomenonType Req => node != null ? node.Type : PhenomenonType.None;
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