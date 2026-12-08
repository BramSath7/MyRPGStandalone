using System.Collections.Generic;

[System.Serializable]
public class Unit_Chain {
    private readonly Unit Owner;
    private readonly float windowDuration;
    private readonly Dictionary<string, ChainBranch> branches = new();

    private Buff_Inst windowBuff;
    private bool isResetting = false;

    public string currentNodeID { get; private set; } = "ROOT";

    public Unit_Chain(Unit owner, float windowDuration = 3f) {
        this.Owner = owner;
        this.windowDuration = windowDuration;
    }

    public Unit_Chain Link(string fromNodeID, string triggerName, Ability nextBasic = null, Ability nextSkill = null, Ability nextSpell = null, Ability nextUltimate = null) {
        branches[fromNodeID] = new ChainBranch {
            RequiredTrigger = triggerName,
            NextBasic = nextBasic,
            NextSkill = nextSkill,
            NextSpell = nextSpell,
            NextUltimate = nextUltimate
        };
        return this;
    }

    public void TriggerSignal(string triggerName, string sourceID = null) {
        string lookupKey = !string.IsNullOrEmpty(sourceID) ? sourceID : currentNodeID;

        if (branches.TryGetValue(lookupKey, out var branch)) {
            if (branch.RequiredTrigger == triggerName) {
                Advance(lookupKey, branch);
            }
        }
        else if (currentNodeID != "ROOT") {
            Reset();
        }
    }

    public void Advance(string nextNode, ChainBranch branch) {
        currentNodeID = nextNode;

        Owner.Abilities.SetSkill(
            branch.NextBasic,
            branch.NextSkill,
            branch.NextSpell,
            branch.NextUltimate
        );

        // 1. Hapus buff timer kombo tahap sebelumnya tanpa memicu Reset()
        if (windowBuff != null) {
            isResetting = true;
            Owner.Buff.Remove(windowBuff);
            isResetting = false;
        }

        // 2. Pasang buff timer baru (Unit_Buff.Add otomatis memanggil Initialize())
        windowBuff = new Buff_Inst {
            ID = "AbilityChain_Window",
            Owner = Owner,
            Duration = windowDuration
        };
        windowBuff.OnRemove += _ => Reset();
        Owner.Buff.Add(windowBuff);
    }

    public void Reset() {
        if (isResetting) return;
        isResetting = true;

        currentNodeID = "ROOT";
        Owner.Abilities.SetSkill();

        if (windowBuff != null) {
            Owner.Buff.Remove(windowBuff);
            windowBuff = null;
        }

        isResetting = false;
    }
}

[System.Serializable]
public class ChainBranch {
    public string RequiredTrigger;
    public Ability NextBasic = null;
    public Ability NextSkill = null;
    public Ability NextSpell = null;
    public Ability NextUltimate = null;
}
public enum ChainTrigger { OnHit, OnRelease }