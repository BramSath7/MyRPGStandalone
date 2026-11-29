using UnityEngine;

public class Obj_Prop : MonoBehaviour, IHitable {
    public string ID;
    public int MaxHit = 1;
    public AudioClip Hit;
    public AudioClip Full;
    private int currentHit;
    private Animator anim;
    private AudioSource aud;
    public void Awake() {
        anim = GetComponent<Animator>();
        aud = GetComponent<AudioSource>();
    }
    public void OnHit(int dmg = 1) {
        currentHit += dmg;
        if (Hit != null && Full != null) {
            anim.SetTrigger("OnHit");
            aud.PlayOneShot(Hit);
        }
        Debug.Log($"Hit {currentHit} / {MaxHit}");
        this.PropHit(ID, dmg);
        if (currentHit >= MaxHit) {
            if (Hit != null && Full != null) {
                anim.SetTrigger("OnFull");
                aud.PlayOneShot(Full);
            }
            Debug.Log("Fully hit");
            GameNotify.PropDestroyed(ID);
        }
    }
}
