using System.Collections.Generic;
using UnityEngine;

public class S_Ability_Obj : MonoBehaviour {
    public string Group;
    public Ability Loaded { get; private set; }
    public List<Obj_Hitboxes> Combo = new();
    public Obj_Aim AIM;
    public S_Obj_Wave Wave;
    public S_Obj_Wave Aura;
    [Header("Comp")]
    public AudioSource Audio;
    public Animator anim;
    private void Awake() {
        Audio = GetComponent<AudioSource>();
        anim = GetComponent<Animator>();
    }
    public void Bind(Ability ability) {
        Loaded = ability;
        AIM?.Binding(ability.Owner);
    }
    public void PlaySFX(AudioClip clip, float volume = 1f) {
        if (Audio != null && clip != null) {
            Audio.PlayOneShot(clip, volume);
        }
    }
    //
    public Vector2 GetAimDirection(Vector2 fallback)
        => AIM != null ? AIM.LockedDir : fallback;
    public void PlayHitbox(int comboIndex, Vector2 dir, string trigger, bool rotateToAim = true, bool passComboIndex = true) {
        if (Combo == null || Combo.Count == 0) return;

        int safeIdx = Mathf.Clamp(comboIndex, 0, Combo.Count - 1);
        var hitboxGroup = Combo[safeIdx];
        if (hitboxGroup == null || hitboxGroup.Hitboxes == null) return;

        bool hasDir = dir.sqrMagnitude > 0.001f;
        float angle = (rotateToAim && hasDir) ? Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg : 0f;
        Vector2 normDir = hasDir ? dir.normalized : Vector2.zero;

        foreach (var hb in hitboxGroup.Hitboxes) {
            if (hb == null) continue;

            if (!hb.gameObject.activeSelf) {
                hb.gameObject.SetActive(true);
            }

            if (rotateToAim && hasDir) {
                hb.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (!string.IsNullOrEmpty(trigger) && hb.TryGetComponent<Animator>(out var hbAnim)) {
                if (hasDir) {
                    hbAnim.SetFloat("MoveX", normDir.x);
                    hbAnim.SetFloat("MoveY", normDir.y);
                }
                if (passComboIndex) {
                    hbAnim.SetInteger("ComboIndex", comboIndex);
                }
                hbAnim.SetTrigger(trigger);
            }
        }
    }

}
