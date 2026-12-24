[System.Serializable]
public class Unit_Status
{
    public CharState CurrentState;
    public ControllState CurrentCC;
    public event System.Action OnStatusChanged;

    // Tidak bisa bertindak jika Mati, Silenced, atau sedang Terpental (KnockedBack)
    public bool CanAct()
    {
        if (CurrentState == CharState.Died) return false;
        if (CurrentCC.HasFlag(ControllState.Silenced)) return false;
        if (CurrentCC.HasFlag(ControllState.KnockedBack)) return false;
        return true;
    }

    // Tidak bisa jalan sendiri jika Mati, Immobilized, atau sedang Terpental
    public bool CanMove()
    {
        if (CurrentState == CharState.Died) return false;
        if (CurrentCC.HasFlag(ControllState.Immobilized)) return false;
        if (CurrentCC.HasFlag(ControllState.KnockedBack)) return false;
        return true;
    }

    // Dipakai oleh IForceable.CanBeMoved
    public bool CanBeForced()
    {
        if (CurrentState == CharState.Died) return false;
        if (CurrentCC.HasFlag(ControllState.Unstoppable)) return false;
        return true;
    }

    public void AddCC(ControllState cc)
    {
        // Jika Unstoppable, tolak CC negatif (kecuali Unstoppable itu sendiri)
        if (CurrentCC.HasFlag(ControllState.Unstoppable) && cc != ControllState.Unstoppable)
            return;

        ControllState prev = CurrentCC;
        CurrentCC |= cc;
        if (prev != CurrentCC) OnStatusChanged?.Invoke();
    }

    public void RemoveCC(ControllState cc)
    {
        ControllState prev = CurrentCC;
        CurrentCC &= ~cc;
        if (prev != CurrentCC) OnStatusChanged?.Invoke();
    }
}
