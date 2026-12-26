using System;
using System.Collections.Generic;
using UnityEngine;
public class Unit_Buff {
    private readonly List<Buff_Inst> effects = new();
    public IReadOnlyList<Buff_Inst> Effects => effects;
    public void Update(float dt) {
        for (int i = effects.Count - 1; i >= 0; i--) {
            var effect = effects[i];
            effect.Update(dt);

            if (effect.IsRemoved) {
                effects.RemoveAt(i);
            }
        }
    }
    // Di Unit_Buff.Add:
    public void Add(Buff_Inst effect, int stack = 1) {
        int addCount = Mathf.Max(1, stack);
        var exist = Get(effect.ID);
        if (exist != null) {
            exist.Reapply(addCount); // <-- Memakai Reapply bawaan Buff_Inst Anda
            return;
        }
        effects.Add(effect);
        effect.Initialize(addCount); // <-- Teruskan jumlah stack awal
    }
    public bool Remove(Buff_Inst effect) {
        if (effect == null) return false;
        effect.Remove();
        return effects.Remove(effect);
    }
    public void Remove(string id) {
        for (int i = effects.Count - 1; i >= 0; i--) {
            if (effects[i].ID == id) {
                effects[i].Remove();
                effects.RemoveAt(i);
            }
        }
    }
    public bool Has(string id) {
        foreach (var effect in effects) {
            if (effect.ID == id) return true;
        }
        return false;
    }
    public bool HasActiveStack(string id, int stack) {
        var effect = Get(id);
        return effect != null && effect.Stack.Current > stack;
    }
    public Buff_Inst Get(string id) {
        foreach (var effect in effects) {
            if (effect.ID == id) return effect;
        }
        return null;
    }
    public List<Buff_Inst> GetAll(string id) {
        List<Buff_Inst> result = new();

        foreach (var effect in effects) {
            if (effect.ID == id) {
                result.Add(effect);
            }
        }

        return result;
    }
    public void Clear() {
        foreach (var effect in effects) {
            effect.Remove();
        }
        effects.Clear();
    }
}

[Serializable]
public class Buff_Charge {
    public int Max { get; set; } = 0; // 0 = Tidak menggunakan sistem charge
    public bool RemoveOnEmpty { get; set; } = false;
    public bool RefreshOnApply { get; set; } = false;
    public int Current { get; private set; } = 0;
    public bool IsEnabled => Max > 0;
    public bool IsEmpty => Current <= 0;
    public event Action<int, int> OnChanged; // (oldCharge, newCharge)
    public event Action OnEmpty;
    public void Initialize(int initialCharge = -1) {
        if (!IsEnabled) {
            Current = 0;
            return;
        }
        Current = initialCharge < 0 ? Max : Mathf.Clamp(initialCharge, 0, Max);
    }
    public bool HasEnough(int amount = 1) => !IsEnabled || Current >= amount;
    public void Add(int amount = 1) {
        if (!IsEnabled || amount <= 0) return;
        int old = Current;
        Current = Mathf.Min(Current + amount, Max);
        if (old != Current) {
            OnChanged?.Invoke(old, Current);
        }
    }
    public bool Consume(int amount = 1) {
        if (!IsEnabled || amount <= 0 || Current < amount) return false;
        int old = Current;
        Current -= amount;
        OnChanged?.Invoke(old, Current);
        if (Current <= 0) {
            Current = 0;
            OnEmpty?.Invoke();
        }
        return true;
    }
    public void Reset() {
        if (!IsEnabled || Current == Max) return;
        int old = Current;
        Current = Max;
        OnChanged?.Invoke(old, Current);
    }
}
