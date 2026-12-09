using UnityEngine;

[System.Serializable]
public class Level {
    public int CurrentLevel { get; private set; } = 1;
    public int MaxLevel = 100;
    public float CurrentExp { get; private set; } = 0;
    public float ReqExp => 100f * Mathf.Pow(CurrentLevel, 1.5f);
    public event System.Action<int> OnLevelChanged;
    public event System.Action<float, float> OnExpChanged;
    public void AddExp(float amount) {
        if (CurrentLevel >= MaxLevel) return;
        int previous = CurrentLevel;
        CurrentExp += amount;
        while (CurrentExp >= ReqExp) {
            CurrentExp -= ReqExp;
            CurrentLevel++;
            if (CurrentLevel >= MaxLevel) {
                CurrentLevel = MaxLevel;
                CurrentExp = 0;
                break;
            }
        }
        if (CurrentLevel != previous) {
            OnLevelChanged?.Invoke(CurrentLevel);
        }
        OnExpChanged?.Invoke(CurrentExp, ReqExp);
    }
    public void SetLevel(int targetLevel, bool resetExp = true) {
        int clampedLevel = Mathf.Clamp(targetLevel, 1, MaxLevel);
        bool isChanged = CurrentExp != clampedLevel;
        CurrentLevel = clampedLevel;
        if (resetExp || CurrentLevel >= MaxLevel) {
            CurrentExp = 0;
        }
        if (isChanged) {
            OnLevelChanged?.Invoke(CurrentLevel);
        }
        OnExpChanged?.Invoke(CurrentExp, ReqExp);
    }
}


[System.Serializable]
public class ItemCollection {
    public string Name;
    public Sprite Icon;

    public int Current;
    public int Limit = 999;
    public event System.Action<int> OnChanged;
    public void Gain(int amount) {
        Current = Mathf.Min(Current + amount, Limit);
        OnChanged?.Invoke(Current);
        GameNotify.GainItem(this, Current);
    }
    public bool Spend(int amount) {
        if (Current < amount) return false;
        Current -= amount;
        OnChanged?.Invoke(Current);
        return true;
    }
}
