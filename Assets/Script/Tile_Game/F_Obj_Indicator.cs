using System;
using System.Collections.Generic;
using UnityEngine;

public class FacilityIndicator : MonoBehaviour {
    [SerializeField] private Transform indicatorRoot;
    [SerializeField] private List<IndicatorEntry> entries = new();

    private readonly Dictionary<IndicatorType, GameObject> map = new();
    private bool initialized;

    private void Awake()
    {
        EnsureInit();
    }

    private void EnsureInit()
    {
        if (initialized) return;
        initialized = true;

        map.Clear();
        foreach (var entry in entries)
        {
            if (entry.target == null) continue;
            entry.target.SetActive(false);
            map[entry.type] = entry.target;
        }
    }

    private void LateUpdate()
    {
        if (indicatorRoot != null && indicatorRoot.rotation != Quaternion.identity)
            indicatorRoot.rotation = Quaternion.identity;
    }

    public void SetActive(IndicatorType type, bool active)
    {
        EnsureInit();
        if (type == IndicatorType.None) return;
        if (map.TryGetValue(type, out var go) && go != null && go.activeSelf != active)
            go.SetActive(active);
    }

    public void SetExclusive(IndicatorType type)
    {
        EnsureInit();
        foreach (var kv in map)
        {
            if (kv.Value == null) continue;
            if (kv.Key == IndicatorType.Selected || kv.Key == IndicatorType.OutputItem)
                continue;
            kv.Value.SetActive(kv.Key == type);
        }
    }

    public void HideAll()
    {
        EnsureInit();
        foreach (var go in map.Values)
        {
            if (go != null)
                go.SetActive(false);
        }
    }
}

public enum IndicatorType
{
    None,
    Working,
    NoPower,
    StorageFull,
    NoInput,
    Selected,
    OutputItem
}

[Serializable]
public struct IndicatorEntry
{
    public IndicatorType type;
    public GameObject target;
}
