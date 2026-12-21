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

public class Buff_Inst {
    public string ID;
    public string DisplayName;
    public string[] Tags;
    //
    public Unit Source { get; set; }
    public Unit Owner {  get; set; }
    public BuffType Type { get; set; }
    //
    public GameStack Stack { get; private set; } = new();
    public Buff_Charge Charge { get; private set; } = new();
    public float Duration { get; set; } = -1;
    public float Interval { get; set; } = 0f;
    public float Cooldown { get; set; } = 0f;
    public float BaseValue { get; set; } = 0f;
    public float StackPercent { get; set; } = 0f;
    public float ProcChance { get; set; } = 100f;
    public int RemovableLevel { get; set; } = 1;
    //
    public bool RefreshDurationOnApply { get; set; } = false;
    public bool RefreshIntervalOnApply { get; set; } = false;
    public bool OnlyExternalTrigger { get; set; } = false;
    public bool TriggerOnApply {  get; set; } = false;
    //
    public bool IsActive { get; private set; } = true;
    public bool IsRemoved { get; private set; } = false;
    //
    private float durationTimer;
    private float intervalTimer;
    private float cooldownTimer;
    private float ScaledValue = 1f;
    //
    public event System.Action<Buff_Inst> OnAdd;
    public event System.Action<Buff_Inst> OnRefresh;
    public event System.Action<Buff_Inst> OnTrigger;
    public event System.Action<Buff_Inst> OnEnable;
    public event System.Action<Buff_Inst> OnDisable;
    public event System.Action<Buff_Inst> OnRemove;
    //
    public float Value => Stack.CalculateValue(BaseValue, ScaledValue, StackPercent);
    public Buff_Inst(string id, float duration = -1f, float interval = 0f) {
        ID = id;
        Duration = duration;
        Interval = interval;
        Stack.OnZeroReached += () => {
            if (Stack.RemoveOnZero) Remove();
        };
        Charge.OnEmpty += () => {
            if (Charge.RemoveOnEmpty) Remove();
        };
    }
    public void Initialize(int initStack = 1, int initCharge = -1) {
        Stack.Initialize(initStack);
        Charge.Initialize(initCharge);
        durationTimer = Duration;
        intervalTimer = Interval;
        OnAdd?.Invoke(this);
        if (TriggerOnApply) { CheckTrigger(); }
    }
    public void Update(float dt) {
        if (IsRemoved || !IsActive) return;
        if (!Stack.RemoveOnZero && Stack.IsEmpty) return;

        if (cooldownTimer > 0f) {
            cooldownTimer -= dt;
        }
        if (Duration > 0f) {
            durationTimer -=dt;
        }
        if (!OnlyExternalTrigger && Interval > 0f) {
            intervalTimer -= dt;
            if (intervalTimer <= 0f) {
                CheckTrigger();
                intervalTimer += Interval;
            }
        }
        if (Duration > 0f && durationTimer <= 0f) {
            HandleDurationExpired();
        }
    }
    private void HandleDurationExpired() {
        if (!Stack.DecayOnExpire) {
            Remove();
            return;
        }
        Stack.Remove(1);
        if (!IsRemoved && !Stack.IsEmpty) {
            durationTimer = Duration;
            intervalTimer = Interval;
        } else if (!Stack.RemoveOnZero) {
            durationTimer = 0f;
            intervalTimer = 0f;
        }
    }
    public void Reapply(int stackAmount = 1) {
        if (IsRemoved) return;
        Stack.Add(stackAmount);
        if (RefreshDurationOnApply && Duration > 0f) durationTimer = Duration;
        if (RefreshIntervalOnApply && Interval > 0f) intervalTimer = Interval;
        if (Charge.RefreshOnApply) Charge.Reset();
        OnRefresh?.Invoke(this);
    }
    public void ExtendDuration(float extraTime, bool clampToMax = false) {
        if (IsRemoved || Duration <= 0f) return;
        durationTimer += extraTime;
        if (clampToMax) {
            durationTimer = Mathf.Min(durationTimer, Duration);
        }
        if (durationTimer <= 0f) { 
            HandleDurationExpired(); 
        }
    }
    public void CheckTrigger(bool ConsumeCharge = false, int chargeCost = 1) {
        if (IsRemoved || !IsActive || cooldownTimer > 0f) return;
        if (ConsumeCharge && !Charge.HasEnough(chargeCost)) return;
        if (ProcChance < 100f) {
            if (ProcChance <= 0f) return;
            if (UnityEngine.Random.Range(0f, 100f) >= ProcChance) return;
        }
        cooldownTimer = Cooldown;
        OnTrigger?.Invoke(this);
        if (ConsumeCharge && !IsRemoved) {
            Charge.Consume(chargeCost);
        }
    }
    public void SetScale(float scale) => ScaledValue = scale;
    public void SetActive(bool active) {
        if (IsActive == active) return;
        IsActive = active;
        if (IsActive) OnEnable?.Invoke(this);
        else OnDisable?.Invoke(this);
    }
    public void Remove()
    {
        if (IsRemoved) return;
        IsRemoved = true;
        durationTimer = 0f;
        intervalTimer = 0f;
        OnRemove?.Invoke(this);

        // Bersihkan delegasi agar tidak menahan referensi Unit / Ability
        OnAdd = null;
        OnRefresh = null;
        OnTrigger = null;
        OnEnable = null;
        OnDisable = null;
        OnRemove = null;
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
