using UnityEngine;

public class Obj_Prop : MonoBehaviour, IHitable {
    public string ID;
    public int MaxHit = 1;
    public float delayTime = 0f;
    public AudioClip Hit;
    public AudioClip Full;
    public int currentHit;
    public ItemStack OnDrop;
    private Animator anim;
    private AudioSource aud;
    private float delayTimer;
    private bool triggered;
    private Data_Item Item;
    public bool IsPlayer => false;
    public Vector2 Position => transform.position;
    public bool IsValid => gameObject.activeSelf;
    public void Awake() {
        anim = GetComponent<Animator>();
        aud = GetComponent<AudioSource>();
    }

    private void OnEnable() {
        currentHit = 0;
        delayTimer = delayTime;
        triggered = false;
        Item = GameCatalog.Instance.GetAsset<Data_Item>(OnDrop.itemID);
    }

    private void Update() {
        if (triggered || delayTime <= 0f) return;

        delayTimer -= Time.deltaTime;
        if (delayTimer <= 0f) {
            delayTimer = 0f;
            TriggerEffect();
        }
    }

    public void OnHit(int dmg = 1) {
        if (triggered) return;

        currentHit += dmg;
        if (anim != null && aud != null && Hit != null) {
            anim.SetTrigger("OnHit");
            aud.PlayOneShot(Hit);
        }

        Debug.Log($"Hit {currentHit} / {MaxHit}");
        this.PropHit(ID, dmg);
        A_Inventory.Instance.Add(OnDrop.itemID, OnDrop.amount);
        if (currentHit >= MaxHit)  {
            TriggerEffect();
        }
    }

    private void TriggerEffect() {
        if (triggered) return;
        triggered = true;

        if (anim != null && aud != null && Full != null) {
            anim.SetTrigger("OnFull");
            aud.PlayOneShot(Full);
        }
        A_Inventory.Instance.Add(OnDrop.itemID, OnDrop.amount);
        Debug.Log("Fully hit");
        GameNotify.PropDestroyed(ID);
    }
}
