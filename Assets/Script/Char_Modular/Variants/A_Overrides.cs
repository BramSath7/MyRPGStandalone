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

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex)
    {
        if (ability == null) return;

        // State disimpan per-instance Ability (aman jika ScriptableObject dipakai banyak unit)
        Ability cachedBasic = null, cachedSkill = null, cachedSpell = null, cachedUlt = null;

        void CleanupAll()
        {
            CleanupAbility(cachedBasic);
            CleanupAbility(cachedSkill);
            CleanupAbility(cachedSpell);
            CleanupAbility(cachedUlt);
            cachedBasic = cachedSkill = cachedSpell = cachedUlt = null;
        }

        ability.OnCombatStart += (ab) =>
        {
            var owner = ab.Owner;
            if (owner?.Chain == null) return;

            CleanupAll(); // Pastikan bersih jika OnCombatStart terpanggil ulang

            cachedBasic = CreateAndSetup(OverrideBasicID, owner);
            cachedSkill = CreateAndSetup(OverrideSkillID, owner);
            cachedSpell = CreateAndSetup(OverrideSpellID, owner);
            cachedUlt = CreateAndSetup(OverrideUltimateID, owner);

            string sourceKey = string.IsNullOrEmpty(SourceNodeID) ? "ROOT" : SourceNodeID;
            string targetKey = string.IsNullOrEmpty(TargetNodeID) ? $"{ab.Data.ID}_Next" : TargetNodeID;

            owner.Chain.Link(sourceKey, new ChainBranch
            {
                RequiredTrigger = ab.Data.ID,
                Action = setupPhase,
                TargetNodeID = targetKey,
                WindowDuration = WindowDuration,
                NextBasic = cachedBasic,
                NextSkill = cachedSkill,
                NextSpell = cachedSpell,
                NextUltimate = cachedUlt,
            });
        };

        ability.OnCombatEnd += (_) => CleanupAll();
        ability.OnDetach += (_) => CleanupAll();

        ability.BindPhase(setupPhase, (ab) =>
        {
            if (ab.Owner?.Chain == null) return;
            if (ab.Combo != null && ab.Combo.Current != setupIndex) return;

            string sourceKey = string.IsNullOrEmpty(SourceNodeID) ? "ROOT" : SourceNodeID;
            ab.Owner.Chain.TriggerSignal(ab.Data.ID, setupPhase, sourceKey);
        }, true);
    }

    private Ability CreateAndSetup(string abilityID, Unit owner)
    {
        if (string.IsNullOrEmpty(abilityID) || AbilityCatalog.Instance == null) return null;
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
