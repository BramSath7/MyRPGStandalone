using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct ClipOverrideEntry
{
    public string DummyClipName;
    public AnimationClip OverrideClip;
}

[System.Serializable]
public class PlayChar : EffectConfig{
    [Header("Trigger & Direction")]
    public string AnimTrigger = "Basic";
    [Tooltip("Jika true, kirim index combo saat ini ke Animator")]
    public bool PassComboIndex = true;
    [Tooltip("Jika true, AnimTrigger hanya jalan di phase tertentu tanpa peduli comboIndex (misal saat OnCancel)")]
    public bool IgnoreComboCheck = false;

    [Header("Clip Override (Opsional)")]
    public List<ClipOverrideEntry> ClipOverrides = new();
    public bool BindOnAttach = true;

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex)
    {
        if (ability == null) return;

        if (ClipOverrides != null && ClipOverrides.Count > 0)
        {
            if (BindOnAttach) ability.OnAttach += ApplyOverrides;
            ability.OnDetach += ClearOverrides;
        }

        ability.BindPhase(setupPhase, (ab) => {
            if (!IgnoreComboCheck && ab.Combo != null && ab.Combo.Current != setupIndex) return;
            HandleAnim(ab);
        }, true);
    }

    private void HandleAnim(Ability a)
    {
        if (a.Owner == null || a.Owner.LoadedUnit == null) return;

        if (!BindOnAttach && ClipOverrides != null && ClipOverrides.Count > 0)
        {
            ApplyOverrides(a);
        }

        int index = PassComboIndex && a.Combo != null ? a.Combo.Current - 1 : 0;
        a.Owner.LoadedUnit.AnimBody(a.AIMDir, AnimTrigger, index);
        Debug.Log($"{AnimTrigger}: {a.AIMDir}");
    }

    private void ApplyOverrides(Ability a)
    {
        if (a.Owner == null || a.Owner.LoadedUnit == null) return;
        foreach (var entry in ClipOverrides)
        {
            if (!string.IsNullOrEmpty(entry.DummyClipName))
            {
                a.Owner.LoadedUnit.BindAbilityClip(entry.DummyClipName, entry.OverrideClip);
            }
        }
    }

    private void ClearOverrides(Ability a)
    {
        if (a.Owner == null || a.Owner.LoadedUnit == null) return;
        foreach (var entry in ClipOverrides)
        {
            if (!string.IsNullOrEmpty(entry.DummyClipName))
            {
                a.Owner.LoadedUnit.UnbindAbilityClip(entry.DummyClipName);
            }
        }
    }
}

[System.Serializable]
public class PlayAbility : EffectConfig
{
    [Header("Audio")]
    public AudioClip Clip;
    [Range(0f, 1f)] public float Volume = 1f;

    [Header("Visual & Rig (S_Ability_Obj)")]
    public string AnimTrigger = "Play";
    public bool RotateToAim = true;
    public bool PassComboIndex = true;
    [Tooltip("Jika true, jalan di phase tertentu tanpa peduli comboIndex")]
    public bool IgnoreComboCheck = false;

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex)
    {
        if (ability == null) return;

        ability.BindPhase(setupPhase, (ab) => {
            if (!IgnoreComboCheck && ab.Combo != null && ab.Combo.Current != setupIndex) return;
            Execute(ab);
        }, true);
    }

    private void Execute(Ability ab)
    {
        S_Ability_Obj obj = ab.BindObj;
        if (obj == null) return;

        if (Clip != null)
        {
            obj.PlaySFX(Clip, Volume);
        }

        int comboIdx = ab.Combo != null ? ab.Combo.Current : 0;
        obj.PlayHitbox(comboIdx, ab.AIMDir, AnimTrigger, RotateToAim, PassComboIndex);
    }
}
