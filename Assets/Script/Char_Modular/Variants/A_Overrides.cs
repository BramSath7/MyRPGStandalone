using System;
using UnityEngine;
[Serializable]
public class LockOverrideAbility : EffectConfig
{
    [Tooltip("ID Node asal. Kosongkan atau isi 'ROOT' untuk pembuka kombo.")]
    public string SourceNodeID = "ROOT";
    [Tooltip("ID Node tujuan setelah berhasil masuk ke tahap ini.")]
    public string TargetNodeID;
    public float WindowDuration = 3f;

    [Header("Override Ability IDs (dari AbilityCatalog)")]
    public string OverrideBasicID;
    public string OverrideSkillID;
    public string OverrideSpellID;
    public string OverrideUltimateID;

    private Ability cachedBasic, cachedSkill, cachedSpell, cachedUlt;
    private ActionPhase boundPhase;
    private int boundComboIndex;

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex)
    {
        boundPhase = setupPhase;
        boundComboIndex = setupIndex;

        ability.OnCombatStart -= OnCombatStart;
        ability.OnCombatStart += OnCombatStart;

        ability.OnCombatEnd -= OnCombatEnd;
        ability.OnCombatEnd += OnCombatEnd;

        // Langsung gunakan extension method BindPhase (otomatis handle OnRelease, OnMeleeHit, OnProjHit, OnKill, dll)
        ability.BindPhase(setupPhase, OnTrigger, true);
    }

    private void OnCombatStart(Ability ability)
    {
        var owner = ability.Owner;
        if (owner?.Chain == null) return;

        // Ambil instance langsung dari AbilityCatalog dan attach ke Owner
        cachedBasic = CreateAndSetup(OverrideBasicID, owner);
        cachedSkill = CreateAndSetup(OverrideSkillID, owner);
        cachedSpell = CreateAndSetup(OverrideSpellID, owner);
        cachedUlt = CreateAndSetup(OverrideUltimateID, owner);

        string sourceKey = string.IsNullOrEmpty(SourceNodeID) ? "ROOT" : SourceNodeID;
        string targetKey = string.IsNullOrEmpty(TargetNodeID) ? $"{ability.Data.ID}_Next" : TargetNodeID;

        var branch = new ChainBranch
        {
            RequiredTrigger = ability.Data.ID,
            Action = boundPhase,
            TargetNodeID = targetKey,
            WindowDuration = WindowDuration,
            NextBasic = cachedBasic,
            NextSkill = cachedSkill,
            NextSpell = cachedSpell,
            NextUltimate = cachedUlt,
        };

        owner.Chain.Link(sourceKey, branch);
    }

    private void OnCombatEnd(Ability ability)
    {
        CleanupAbility(cachedBasic);
        CleanupAbility(cachedSkill);
        CleanupAbility(cachedSpell);
        CleanupAbility(cachedUlt);

        cachedBasic = cachedSkill = cachedSpell = cachedUlt = null;
    }

    private void OnTrigger(Ability ability)
    {
        if (ability.Owner?.Chain == null) return;

        // Pastikan hanya memicu jika sedang berada di step kombo yang sesuai
        if (ability.Combo != null && ability.Combo.Current != boundComboIndex) return;

        string sourceKey = string.IsNullOrEmpty(SourceNodeID) ? "ROOT" : SourceNodeID;
        ability.Owner.Chain.TriggerSignal(ability.Data.ID, boundPhase, sourceKey);
    }

    private Ability CreateAndSetup(string abilityID, Unit owner)
    {
        var ab = AbilityCatalog.Instance.Create(abilityID);
        if (ab == null) return null;

        ab.Attach(owner);
        ab.CombatStart();
        return ab;
    }

    private void CleanupAbility(Ability ab)
    {
        if (ab == null) return;
        ab.CombatEnd();
        ab.Detach();
    }
}