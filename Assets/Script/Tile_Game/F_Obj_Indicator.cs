using System;
using System.Collections.Generic;
using UnityEngine;


public class FacilityIndicator : MonoBehaviour
{
    [SerializeField] private Transform indicatorRoot;
    [SerializeField] private List<IndicatorEntry> entries = new();

    private readonly Dictionary<IndicatorType, GameObject> map = new();

    private void Awake()
    {
        map.Clear();
        foreach (var entry in entries)
        {
            if (entry.target == null) continue;
            entry.target.SetActive(false);
            map[entry.type] = entry.target;
        }
    }

    private void LateUpdate() {
        if (indicatorRoot != null)
            indicatorRoot.rotation = Quaternion.identity;
    }

    public void SetActive(IndicatorType type, bool active) {
        if (map.TryGetValue(type, out var go) && go.activeSelf != active)
            go.SetActive(active);
    }

    public void SetExclusive(IndicatorType type) {
        foreach (var kv in map)
            kv.Value.SetActive(kv.Key == type);
    }

    public void HideAll() {
        foreach (var go in map.Values)
            go.SetActive(false);
    }
}
public enum IndicatorType {
    None,
    Working,
    NoPower,
    StorageFull,
    NoInput,
    Selected,
    OutputItem
}

[Serializable]
public struct IndicatorEntry {
    public IndicatorType type;
    public GameObject target;
}