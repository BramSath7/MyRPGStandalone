using UnityEngine;

[System.Serializable]
public class Unit_Status {
    public CharState CurrentState;
    public ControllState CurrentCC;
    public event System.Action OnStatusChanged;
    public bool CanMove() {
        if (CurrentState == CharState.Died) return false;
        if (CurrentCC.HasFlag(ControllState.Immobilized)) return false;
        return true;
    }
    public void SetCC(ControllState newState) {
        CurrentCC = newState;
        OnStatusChanged?.Invoke();
    }
    public void AddCC(ControllState cc) {
        CurrentCC |= cc;
        OnStatusChanged?.Invoke();
    }
    public void RemoveCC(ControllState cc) {
        CurrentCC &= ~cc;
        OnStatusChanged?.Invoke();
    }
    public void ClearCC() {
        CurrentCC = ControllState.None;
        OnStatusChanged?.Invoke();
    }
}

public enum CharState {
    Idle, Moving, Died,
    Casting
}
public enum ControllState {
    None, Immobilized,
}