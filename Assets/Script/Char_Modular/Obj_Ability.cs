using System.Collections.Generic;
using UnityEngine;

public class S_Ability_Obj : MonoBehaviour {
    public string Group;
    public Ability Loaded { get; private set; }
    public Obj_Aim AIM;
    public S_Obj_Wave Wave;
    public S_Obj_Wave Aura;
    //
    public List<Obj_Hitboxes> Combo = new();
    [Header("Comp")]
    public AudioSource Audio;
    public Animator anim;
    private void Awake() {
        Audio = GetComponent<AudioSource>();
        anim = GetComponent<Animator>();
    }
    public void Bind(Ability ability) {
        Loaded = ability;
        if (AIM != null && ability != null) {
            ability.Aim.Bind(AIM, ability.Owner);
        }
    }
    public void PlaySFX(AudioClip clip, float volume = 1f) {
        if (Audio != null && clip != null) {
            Audio.PlayOneShot(clip, volume);
        }
    }
    //
    public Vector2 GetAimDirection(Vector2 fallback)
    {
        Vector2 raw = (AIM != null && AIM.LockedDir.sqrMagnitude > 0.001f) ? AIM.LockedDir : fallback;
        return raw.sqrMagnitude > 0.001f ? raw.normalized : Vector2.down;
    }
    public void PlayAbility(int comboIndex, Vector2 dir, string trigger, bool passComboIndex = true) {
        if (anim != null && !string.IsNullOrEmpty(trigger)) {
            Vector2 normDir = dir.sqrMagnitude > 0.001f
                ? dir.normalized
                : (Loaded?.Owner != null && Loaded.Owner.CurrentDir.sqrMagnitude > 0.001f
                    ? Loaded.Owner.CurrentDir.normalized
                    : Vector2.down);
            Vector2 direction = normDir;
            anim.SetFloat("MoveX", direction.x);
            anim.SetFloat("MoveY", direction.y);

            if (passComboIndex) {
                anim.SetInteger("ComboIndex", comboIndex);
            }

            anim.ResetTrigger(trigger);
            anim.SetTrigger(trigger);
        }
    }
}
