
using System;
using UnityEngine;

[System.Serializable]
public class Ability_Channel
{
    public bool Enabled = false;
    public int MaxLevel = 3;
    public float MaxTime = 3f;
    public bool IsCharging { get; private set; } = false;
    public float Timer { get; private set; } = 0f;
    public int CurrentLevel { get; private set; } = 0;
    private int lastLevel = -1;
    public event Action OnChargingUpdate;
    public event Action<int> OnLevelChanged;
    public void Start()
    {
        IsCharging = true;
        Timer = 0f;
        lastLevel = -1;
    }
    public void Stop()
    {
        IsCharging = false;
        CurrentLevel = Mathf.Clamp(Mathf.FloorToInt(Timer), 0, MaxLevel);
    }
    public void Cancel()
    {
        IsCharging = false;
        Timer = 0f;
        CurrentLevel = 0;
        lastLevel = -1;
    }
    public void Update(float dt)
    {
        if (!IsCharging) return;

        Timer = Mathf.Min(Timer + dt, MaxTime);
        OnChargingUpdate?.Invoke();

        int level = Mathf.Clamp(Mathf.FloorToInt(Timer), 0, MaxLevel);
        if (level != lastLevel)
        {
            lastLevel = level;
            CurrentLevel = level;
            OnLevelChanged?.Invoke(level);
        }
    }
}