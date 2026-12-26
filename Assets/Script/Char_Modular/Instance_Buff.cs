
using UnityEngine;

public class Buff_Inst
{
    public string ID;
    public string DisplayName;
    public string[] Tags;
    //
    public Unit Source { get; set; }
    public Unit Owner { get; set; }
    public BuffType Type { get; set; }
    //
    public GameStack Stack { get; private set; } = new();
    public Buff_Charge Charge { get; private set; } = new();
    public float Duration { get; set; } = -1;
    public float Interval { get; set; } = 0f;
    public float Cooldown { get; set; } = 0f;
    public float ProcChance { get; set; } = 100f;
    public int RemovableLevel { get; set; } = 1;
    //
    public bool RefreshDurationOnApply { get; set; } = false;
    public bool RefreshIntervalOnApply { get; set; } = false;
    public bool OnlyExternalTrigger { get; set; } = false;
    public bool TriggerOnApply { get; set; } = false;
    //
    public bool IsActive { get; private set; } = true;
    public bool IsRemoved { get; private set; } = false;
    //
    private float durationTimer;
    private float intervalTimer;
    private float cooldownTimer;
    //
    public event System.Action<Buff_Inst> OnAdd;
    public event System.Action<Buff_Inst> OnRefresh;
    public event System.Action<Buff_Inst> OnTrigger;
    public event System.Action<Buff_Inst> OnEnable;
    public event System.Action<Buff_Inst> OnDisable;
    public event System.Action<Buff_Inst> OnRemove;
    //
    public Buff_Inst(string id, float duration = -1f, float interval = 0f)
    {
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
    public void Initialize(int initStack = 1, int initCharge = -1)
    {
        Stack.Initialize(initStack);
        Charge.Initialize(initCharge);
        durationTimer = Duration;
        intervalTimer = Interval;
        OnAdd?.Invoke(this);
        if (TriggerOnApply) { CheckTrigger(); }
    }
    public void Update(float dt)
    {
        if (IsRemoved || !IsActive) return;
        if (!Stack.RemoveOnZero && Stack.IsEmpty) return;

        if (cooldownTimer > 0f)
        {
            cooldownTimer -= dt;
        }
        if (Duration > 0f)
        {
            durationTimer -= dt;
        }
        if (!OnlyExternalTrigger && Interval > 0f)
        {
            intervalTimer -= dt;
            if (intervalTimer <= 0f)
            {
                CheckTrigger();
                intervalTimer += Interval;
            }
        }
        if (Duration > 0f && durationTimer <= 0f)
        {
            HandleDurationExpired();
        }
    }
    private void HandleDurationExpired()
    {
        if (!Stack.DecayOnExpire)
        {
            Remove();
            return;
        }
        Stack.Remove(1);
        if (!IsRemoved && !Stack.IsEmpty)
        {
            durationTimer = Duration;
            intervalTimer = Interval;
        }
        else if (!Stack.RemoveOnZero)
        {
            durationTimer = 0f;
            intervalTimer = 0f;
        }
    }
    public void Reapply(int stackAmount = 1)
    {
        if (IsRemoved) return;
        Stack.Add(stackAmount);
        if (RefreshDurationOnApply && Duration > 0f) durationTimer = Duration;
        if (RefreshIntervalOnApply && Interval > 0f) intervalTimer = Interval;
        if (Charge.RefreshOnApply) Charge.Reset();
        OnRefresh?.Invoke(this);
    }
    public void ExtendDuration(float extraTime, bool clampToMax = false)
    {
        if (IsRemoved || Duration <= 0f) return;
        durationTimer += extraTime;
        if (clampToMax)
        {
            durationTimer = Mathf.Min(durationTimer, Duration);
        }
        if (durationTimer <= 0f)
        {
            HandleDurationExpired();
        }
    }
    public void CheckTrigger(bool ConsumeCharge = false, int chargeCost = 1)
    {
        if (IsRemoved || !IsActive || cooldownTimer > 0f) return;
        if (ConsumeCharge && !Charge.HasEnough(chargeCost)) return;
        if (ProcChance < 100f)
        {
            if (ProcChance <= 0f) return;
            if (UnityEngine.Random.Range(0f, 100f) >= ProcChance) return;
        }
        cooldownTimer = Cooldown;
        OnTrigger?.Invoke(this);
        if (ConsumeCharge && !IsRemoved)
        {
            Charge.Consume(chargeCost);
        }
    }
    public void SetActive(bool active)
    {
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