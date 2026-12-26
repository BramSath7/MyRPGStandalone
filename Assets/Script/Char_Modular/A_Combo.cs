
using UnityEngine;

[System.Serializable]
public class Ability_Combo
{
    public int MaxCombo = 1;
    public float ComboWindow = -1f;
    public bool LoopCombo = false;
    public bool AutoCombo = false;
    //
    public int Current = 0;
    public int? ForcedCombo { get; private set; } = null;
    public float Timer { get; private set; } = 0f;
    //
    public bool HasWindow => ComboWindow >= 0f;
    public bool HasNext => LoopCombo || Current < MaxCombo;
    public bool IsExpired => Timer <= 0f;
    //
    public event System.Action<int> OnStart;
    public event System.Action<int> OnChanged;
    public event System.Action<int> OnEnd;
    //
    public void CheckResetOnPress()
    {
        if (HasWindow && Timer <= 0f)
        {
            Reset();
            OnStart?.Invoke(Current);
        }
    }
    public void Advance(int specificCombo = -1)
    {
        if (specificCombo >= 0)
        {
            Current = Mathf.Clamp(specificCombo, 0, MaxCombo - 1);
            OnChanged?.Invoke(Current);
        }
        else
        {
            if (Current < MaxCombo - 1)
            {
                Current++;
                OnChanged?.Invoke(Current);
            }
            else if (LoopCombo)
            {
                Current = 0;
                OnEnd?.Invoke(Current);
            }
        }
        if (HasWindow)
        {
            Timer = ComboWindow;
        }
    }
    public void SetForced(int combo)
    {
        ForcedCombo = Mathf.Clamp(combo, 0, MaxCombo - 1);
    }
    public int GetCombo()
    {
        if (ForcedCombo.HasValue)
        {
            int val = ForcedCombo.Value;
            ForcedCombo = null;
            return val;
        }
        return Current;
    }
    public void Update(float dt)
    {
        if (HasWindow && Timer > 0f)
        {
            Timer -= dt;
            if (Timer <= 0f && Current > 0)
            {
                Reset();
            }
        }
    }
    public void Reset()
    {
        bool wasActive = Current > 0;
        Current = 0;
        ForcedCombo = null;
        Timer = 0f;
        if (wasActive)
        {
            OnEnd?.Invoke(Current);
        }
    }
    public int Consume(int amount = -1)
    {
        if (Current <= 0) return 0;
        int consumed = (amount < 0) ? Current : Mathf.Min(Current, amount);
        Current -= consumed;
        if (Current == 0)
        {
            Timer = 0f;
            OnEnd?.Invoke(0);
        }
        else
        {
            OnChanged?.Invoke(Current);
        }
        return consumed;
    }
}