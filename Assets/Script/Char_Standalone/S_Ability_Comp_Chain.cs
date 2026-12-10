using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Unit_Chain
{
    private readonly Unit Owner;
    private readonly float defaultWindowDuration;

    // Mendukung lebih dari 1 cabang per Node (misal: cabang OnHit vs cabang OnRelease)
    private readonly Dictionary<string, List<ChainBranch>> branches = new();

    private Buff_Inst windowBuff;
    private bool isResetting = false;
    private bool hasTriggeredCurrentStep = false; // Mencegah multi-hit AoE memicu Advance berkali-kali dalam 1 serangan

    public string CurrentNodeID { get; private set; } = "ROOT";
    public bool IsActive => CurrentNodeID != "ROOT";

    public Unit_Chain(Unit owner, float windowDuration = 3f) {
        this.Owner = owner;
        this.defaultWindowDuration = windowDuration;
    }

    public Unit_Chain Link(string sourceNodeID, ChainBranch branch) {
        if (branch == null) return this;

        // Pastikan TargetNodeID terisi otomatis jika dibiarkan kosong
        if (string.IsNullOrEmpty(branch.TargetNodeID)) {
            branch.TargetNodeID = branch.RequiredTrigger;
        }

        if (!branches.TryGetValue(sourceNodeID, out var list)) {
            list = new List<ChainBranch>();
            branches[sourceNodeID] = list;
        }

        list.Add(branch);
        return this;
    }

    /// <summary>
    /// Dipanggil saat ability dilepas (OnRelease) atau mengenai musuh (OnHit).
    /// </summary>
    public void TriggerSignal(string triggerName, ChainTrigger triggerType, string sourceID = null) {
        // Cegah trigger ganda pada step yang sama (misal: AoE mengenai 3 musuh sekaligus)
        if (hasTriggeredCurrentStep) return;

        // Jika sourceID disertakan, pastikan cocok dengan posisi node saat ini (kecuali dari ROOT)
        if (!string.IsNullOrEmpty(sourceID) && CurrentNodeID != "ROOT" && sourceID != CurrentNodeID) {
            return;
        }

        string lookupKey = !string.IsNullOrEmpty(sourceID) ? sourceID : CurrentNodeID;

        if (branches.TryGetValue(lookupKey, out var branchList)) {
            for (int i = 0; i < branchList.Count; i++) {
                var branch = branchList[i];
                if (branch.Type == triggerType && branch.RequiredTrigger == triggerName) {
                    hasTriggeredCurrentStep = true;
                    Advance(branch);
                    return;
                }
            }
        }

        // Jika sedang di tengah kombo dan menerima trigger yang tidak valid saat OnRelease, reset kombo
        if (IsActive && triggerType == ChainTrigger.OnRelease)
        {
            Reset();
        }
    }

    public void Advance(ChainBranch branch) {
        CurrentNodeID = branch.TargetNodeID;
        hasTriggeredCurrentStep = false; // Buka kunci untuk tahap kombo berikutnya

        Owner.Abilities.SetSkill(branch.NextBasic, branch.NextSkill, branch.NextSpell, branch.NextUltimate);

        // 1. Bersihkan buff timer sebelumnya secara aman
        ClearWindowBuff();

        // 2. Pasang buff timer baru jika durasi > 0
        float duration = branch.WindowDuration > 0f ? branch.WindowDuration : defaultWindowDuration;
        if (duration > 0f) {
            windowBuff = new Buff_Inst(Owner, "AbilityChain_Window", duration);
            windowBuff.OnRemove += _ => Reset();
            Owner.Buff.Add(windowBuff);
        }
    }

    public void Reset() {
        if (isResetting) return;
        isResetting = true;

        CurrentNodeID = "ROOT";
        hasTriggeredCurrentStep = false;
        Owner.Abilities.SetSkill(); // Kembali ke ability default

        ClearWindowBuff();

        isResetting = false;
    }

    private void ClearWindowBuff() {
        if (windowBuff == null) return;

        bool prevState = isResetting;
        isResetting = true;
        Owner.Buff.Remove(windowBuff);
        windowBuff = null;
        isResetting = prevState;
    }
}

[System.Serializable]
public class ChainBranch {
    public string RequiredTrigger;
    public ChainTrigger Type;
    public string TargetNodeID; // ID node tujuan setelah berhasil advance
    public float WindowDuration = -1f; // Opsional: override durasi jendela kombo khusus tahap ini

    public Ability NextBasic = null;
    public Ability NextSkill = null;
    public Ability NextSpell = null;
    public Ability NextUltimate = null;
}

public enum ChainTrigger { OnHit, OnRelease }
