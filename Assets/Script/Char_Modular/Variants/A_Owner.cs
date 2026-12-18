using UnityEngine;

[System.Serializable]
public class CharPlay : EffectConfig {
    public string AnimTrigger = "Basic";
    [Tooltip("Jika true, kirim index combo saat ini ke Animator")]
    public bool PassComboIndex = true;
    [Tooltip("Jika true, AnimTrigger hanya jalan di phase tertentu tanpa peduli comboIndex (misal saat OnCancel)")]
    public bool IgnoreComboCheck = false;

    public override void BindEvents(Ability ability, ActionPhase phase, int comboIndex)
    {
        if (ability == null) return;

        switch (phase)
        {
            case ActionPhase.OnChannel:
                ability.OnBeginCast += (a) => HandleAnim(a, comboIndex);
                break;

            case ActionPhase.OnRelease:
                ability.OnRelease += (a) => HandleAnim(a, comboIndex);
                break;

            case ActionPhase.OnCancel:
                ability.OnCancel += (a) => HandleAnim(a, comboIndex);
                break;

            case ActionPhase.OnActive:
                ability.OnActiveStart += (a) => HandleAnim(a, comboIndex);
                break;

            case ActionPhase.OnActiveInterval:
                ability.OnActiveInterval += (a) => HandleAnim(a, comboIndex);
                break;

            case ActionPhase.OnActiveEnd:
                ability.OnActiveEnd += (a) => HandleAnim(a, comboIndex);
                break;

            case ActionPhase.OnCombo:
                ability.Combo.OnChanged += (newCombo) => HandleAnim(ability, comboIndex);
                break;
        }
    }

    private void HandleAnim(Ability a, int comboIndex)
    {
        if (!IgnoreComboCheck && a.Combo.Current != comboIndex) return;
        if (a.Owner == null || a.Owner.LoadedUnit == null) return;

        int index = PassComboIndex ? a.Combo.Current : 0;
        a.Owner.LoadedUnit.AnimBody(a.AIMDir, AnimTrigger, index);
    }
}

[System.Serializable]
public class PlayObj : EffectConfig {
    [Header("Audio")]
    public AudioClip Clip;
    [Range(0f, 1f)] public float Volume = 1f;

    [Header("Visual & Rig (S_Ability_Obj)")]
    public string AnimTrigger;
    public bool RotateToAim = true;
    public bool PassComboIndex = true;

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex) {
        if (ability == null) return;

        ability.BindPhase(setupPhase, (ab) => {
            if (ab.Combo != null && ab.Combo.Current != setupIndex) return;
            Execute(ab);
        }, true);
    }

    private void Execute(Ability ab) {
        S_Ability_Obj obj = ab.BindObj;
        if (obj == null) return;

        // 1. Putar SFX langsung via S_Ability_Obj
        if (Clip != null)
            obj.PlaySFX(Clip, Volume);
        // 2. Putar rotasi S_Ability_Obj ke arah AIMDir (untuk slash VFX / hitbox)
        Vector2 dir = ab.AIMDir;
        if (RotateToAim && dir.sqrMagnitude > 0.001f) {
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            obj.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        // 3. Jalankan Animator di S_Ability_Obj (jika ada)
        if (!string.IsNullOrEmpty(AnimTrigger) && obj.TryGetComponent<Animator>(out var anim)) {
            if (PassComboIndex && ab.Combo != null)
                anim.SetInteger("ComboIndex", ab.Combo.Current);

            anim.SetTrigger(AnimTrigger);
        }
    }
}
