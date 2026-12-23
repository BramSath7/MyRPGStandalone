using System.Collections.Generic;
using UnityEngine;

public class S_Ability_Obj : MonoBehaviour {
    public string Group;
    public Ability Loaded { get; private set; }
    public List<Obj_Hitboxes> Combo = new();
    public Obj_Aim AIM;
    public S_Obj_Wave Wave;
    public S_Obj_Wave Aura;
    public AudioSource Audio;
    private void Awake() {
        Audio = GetComponent<AudioSource>();
    }
    public void Bind(Ability ability) {
        Loaded = ability;
        AIM.Binding(ability.Owner);
    }
    public void PlaySFX(AudioClip clip, float volume = 1f) {
        if (Audio != null && clip != null) {
            Audio.PlayOneShot(clip, volume);
        }
    }
    //
    public Vector2 GetAimDirection(Vector2 fallback)
        => AIM != null ? AIM.LockedDir : fallback;
}
