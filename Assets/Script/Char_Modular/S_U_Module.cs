using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class Unit_Module {
    [SubclassSelector]
    [SerializeReference] 
    [NonSerialized] public Dictionary<string, InstanceModule> Modules = new();
    [NonSerialized] private readonly List<string> _order = new();
    [NonSerialized] public Unit Owner;
    public Unit_Module() { }
    public Unit_Module(Unit owner) => Owner = owner;
    public bool OnEquip(InstanceModule mod, string customKey = null) {
        if (mod == null || Owner == null) return false;
        string key = string.IsNullOrEmpty(customKey) ? mod.SourceId : customKey;
        if (Modules.ContainsKey(key)) return false;
        Modules.Add(key, mod);
        _order.Add(key);
        mod.Attach(Owner);
        return true;
    }
    public bool OnUnequip(string key) {
        if (string.IsNullOrEmpty(key) || !Modules.TryGetValue(key, out var mod)) {
            return false;
        }
        Modules.Remove(key);
        _order.Remove(key);
        mod?.Detach();
        return true;
    }
    public bool OnUnequip(InstanceModule mod) {
        if (mod == null) return false;
        string foundKey = null;
        foreach (var pair in Modules) {
            if (ReferenceEquals(pair.Value, mod)) {
                foundKey = pair.Key;
                break;
            }
        }
        if (foundKey != null) {
            return OnUnequip(foundKey);
        }
        if (mod.IsAttached) {
            mod.Detach();
            return true;
        }
        return false;
    }
    public void OnUnequipAll() {
        for (int i = _order.Count - 1; i >= 0; i--) {
            string key = _order[i];
            if (Modules.TryGetValue(key, out var mod)) {
                Modules.Remove(key);
                mod?.Detach();
            }
        }
        _order.Clear();
        Modules.Clear();
    }
    public InstanceModule Get(string key) {
        if (string.IsNullOrEmpty(key)) return null;
        return Modules.TryGetValue(key, out var mod) ? mod : null;
    }
    public T Get<T>(string key = null) where T : InstanceModule {
        if (!string.IsNullOrEmpty(key)) {
            return Modules.TryGetValue(key, out var mod) ? mod as T : null;
        }

        for (int i = 0; i < _order.Count; i++) {
            if (Modules.TryGetValue(_order[i], out var mod) && mod is T match) {
                return match;
            }
        }
        return null;
    }
    public void NotifyCombatStart() {
        if (Owner == null) return;
        for (int i = 0; i < _order.Count; i++) {
            if (i < _order.Count && Modules.TryGetValue(_order[i], out var mod)) {
                mod?.NotifyCombatStart();
            }
        }
    }
    public void NotifyCombatEnd() {
        if (Owner == null) return;
        for (int i = _order.Count - 1; i >= 0; i--) {
            if (i < _order.Count && Modules.TryGetValue(_order[i], out var mod)) {
                mod?.NotifyCombatEnd();
            }
        }
    }
}

[Serializable]
public abstract class InstanceModule {
    [NonSerialized] public Unit Owner;
    [NonSerialized] public bool IsAttached;
    [NonSerialized] private string _sourceId;
    public bool Background = true;
    public string SourceId => _sourceId ??= $"{GetType().Name}_{Guid.NewGuid():N}";
    public void Attach(Unit owner) {
        if (IsAttached || owner == null) return;
        Owner = owner;
        IsAttached = true;
        if (Background) {
            HandleAttach();
        }
    }
    public void Detach() {
        if (!IsAttached || Owner == null) return;
        if (Background) {
            HandleDetach();
        } else { HandleCombatEnd(); }
        IsAttached = false;
        Owner = null;
    }

    public void NotifyCombatStart() {
        if (!IsAttached || Owner == null) return;
        if (!Background) {
            HandleCombatStart();
        }
    }
    public void NotifyCombatEnd() {
        if (!IsAttached || Owner == null) return;
        if (!Background) {
            HandleCombatEnd();
        }
    }

    protected virtual void HandleAttach() { }
    protected virtual void HandleDetach() { }
    protected virtual void HandleCombatStart() { }
    protected virtual void HandleCombatEnd() { }
}
