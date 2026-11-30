using System.Collections.Generic;

public class Unit_Chain {
    private readonly Unit Owner;
    private readonly Buff_Inst windowBuff;
    private readonly Dictionary<string, ChainBranch> branches = new();
    private readonly HashSet<Ability> registeredAbilities = new();
    private string pendingAbilityID = null;
    private bool HasTriggeredThisCast = false;
    private bool isResetting = false; // Pengaman agar Reset tidak terpanggil ganda

    public ChainTrigger TriggerMode { get; set; } = ChainTrigger.OnRelease;
    public string currentNodeID { get; private set; } = "ROOT";

    public Unit_Chain(Unit owner, float windowDuration = 3f) {
        this.Owner = owner;
        this.windowBuff = new Buff_Inst {
            ID = "AbilityChain_Window",
            Owner = owner,
            Duration = windowDuration
        };
        windowBuff.OnDisable += _ => Reset();
        windowBuff.SetActive(false);
        owner.Buff.Add(windowBuff);
    }

    public void Reset()
    {
        if (isResetting) return;
        isResetting = true;

        currentNodeID = "ROOT";
        pendingAbilityID = null;
        HasTriggeredThisCast = false;

        Owner.OverrideBasic = null;
        Owner.OverrideSkill = null;
        Owner.OverrideSpell = null;
        Owner.OverrideUltimate = null;
        Owner.NotifyAbilityChanged(); // Beri tahu UI untuk kembali ke ability awal

        if (windowBuff.IsActive) {
            windowBuff.SetActive(false);
        }

        isResetting = false;
    }

    public Unit_Chain Link(Ability source, Ability nextBasic = null, Ability nextSkill = null, Ability nextSpell = null, Ability nextUltimate = null)
    {
        if (source == null || source.Data == null) return this;
        Register(source);
        if (nextBasic != null) Register(nextBasic);
        if (nextSkill != null) Register(nextSkill);
        if (nextSpell != null) Register(nextSpell);
        if (nextUltimate != null) Register(nextUltimate);

        branches[source.Data.ID] = new ChainBranch
        {
            NextBasic = nextBasic,
            NextSkill = nextSkill,
            NextSpell = nextSpell,
            NextUltimate = nextUltimate
        };
        return this;
    }

    private void Register(Ability ability) {
        if (registeredAbilities.Add(ability)) {
            // Sesuaikan nama event di class Ability (misal: OnReleased / OnCast)
            ability.OnRelease += HandleAbilityReleased;
        }
    }

    private void HandleAbilityReleased(Ability ability) {
        string id = ability.Data.ID;
        pendingAbilityID = id;
        HasTriggeredThisCast = false;
        if (TriggerMode == ChainTrigger.OnRelease) {
            Advance(id);
        }
    }

    public void NotifyHit() {
        // Cegah error jika pendingAbilityID masih null
        if (string.IsNullOrEmpty(pendingAbilityID)) return;

        if (TriggerMode == ChainTrigger.OnHit && !HasTriggeredThisCast) {
            HasTriggeredThisCast = true;
            Advance(pendingAbilityID);
        }
    }

    public void Advance(string executedAbilityID) {
        if (!string.IsNullOrEmpty(executedAbilityID) && branches.TryGetValue(executedAbilityID, out var branch)) {
            currentNodeID = executedAbilityID;
            Owner.OverrideBasic = branch.NextBasic;
            Owner.OverrideSkill = branch.NextSkill;
            Owner.OverrideSpell = branch.NextSpell;
            Owner.OverrideUltimate = branch.NextUltimate;
            Owner.NotifyAbilityChanged(); // Update UI ke ability combo berikutnya

            // Restart timer buff tanpa memicu Reset()
            isResetting = true;
            windowBuff.SetActive(false);
            windowBuff.SetActive(true);
            isResetting = false;
        }
        else {
            Reset();
        }
    }

    public void Dispose() {
        foreach (var ab in registeredAbilities) {
            if (ab != null) {
                ab.OnRelease -= HandleAbilityReleased; // Lepas event
            }
        }
        registeredAbilities.Clear();
        Reset();
    }
}

public class ChainBranch {
    public Ability NextBasic = null;
    public Ability NextSkill = null;
    public Ability NextSpell = null;
    public Ability NextUltimate = null;
}
public enum ChainTrigger { OnHit, OnRelease }