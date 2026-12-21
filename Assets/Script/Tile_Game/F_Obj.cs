using System;
using System.Collections.Generic;
using UnityEngine;

public class FacilityObject : MonoBehaviour {
    public FacilityTemplate TemplateData { get; private set; }
    public Vector2Int OriginGridPos { get; private set; }
    public int RotationZ { get; private set; }
    public bool IsSelected { get; private set; }
    public FacilityIndicator Indicator { get; private set; }
    public bool IsFacilityActive { get; private set; } = true;

    private readonly Dictionary<Type, FacilityModule> modules = new();

    public void Initialize(FacilityTemplate template, Vector2Int originPos, int rotationZ){
        TemplateData = template;
        OriginGridPos = originPos;
        RotationZ = rotationZ;
        IsSelected = false;

        Indicator = GetComponent<FacilityIndicator>();
        Indicator?.HideAll();
        template.Type.SetupModules(this, template);
    }
    public void AddModule<T>(T module) where T : FacilityModule
    {
        module.Initialize(this);
        modules[typeof(T)] = module;
    }
    public T GetModule<T>() where T : FacilityModule
    {
        if (modules.TryGetValue(typeof(T), out FacilityModule module))
            return module as T;
        return null;
    }
    public void SetSelected(bool selected) {
        if (IsSelected == selected) return;
        IsSelected = selected;
        Indicator?.SetActive(IndicatorType.Selected, selected);
    }
    public bool TrySelectBlueprint(FacilityBlueprint blueprint) {
        if (TemplateData == null) return false;
        if (blueprint != null && blueprint.requiredFacilityType != TemplateData.Type)
            return false;

        var mixer = GetModule<MixerModule>();
        if (mixer == null) return false;

        mixer.SetBlueprint(blueprint);
        return true;
    }
    public void UpdatePlacement(Vector2Int newOriginPos, int newRotationZ) {
        OriginGridPos = newOriginPos;
        RotationZ = newRotationZ;
    }
    public void SetActiveFacility(bool active) {
        if (IsFacilityActive == active) return;
        IsFacilityActive = active;
        Indicator?.SetActive(IndicatorType.Working, active);
    }
    public void TickFacility(float dt) {
        if (!IsFacilityActive) return;
        foreach (var module in modules.Values) {
            module.OnTick(dt);
        }
    }
    public void OnFacilityRemoved() {
        SetSelected(false);
        Indicator?.HideAll();
        foreach (var module in modules.Values)
            module.OnRemoved();
        modules.Clear();
    }
}
