using UnityEngine;

public class S_Obj_Armanent : MonoBehaviour, IDamageable {
    public Animator Anim;
    public AudioSource Aud;
    public AudioClip ClipAttack;
    public AudioClip ClipFire;
    public Collider2D RadiusHit;
    public SpriteRenderer RadiusVisual;
    //
    public GamePoint Health;
    private bool isPlayer;
    public bool IsPlayer => isPlayer;
    public bool IsDead => Health.IsEmpty;
    public bool IsCharged { get; private set; } // dalam radius player => true
    //
    public GameObject ProjPrefab;
    public Object_Pool<Ability_Proj> ProjPool;
    public float FireInterval = 1.5f;
    private float fireTimer;
    private Unit Owner;
    public System.Action OnAttackHit;
    public System.Action<S_Obj_Armanent> OnDestroyed;
    private void Awake() {
        Anim = GetComponent<Animator>();
        Aud = GetComponent<AudioSource>();
        RadiusHit = transform.Find("HitRadius").GetComponent<Collider2D>();
        ProjPool = new Object_Pool<Ability_Proj>(ProjPrefab, 10, 35);
    }
    public void Init(Unit owner, float hp = 1) {
        Owner = owner;
        isPlayer = owner.IsPlayer;
        Health = new GamePoint(hp);
        IsCharged = false;
        fireTimer = 0f;
        UpdateVisual();
        NotifyTime.OnTick += OnUpdate;
    }
    public void Fire(ITargetable lockedTarget = null, Vector2 fallbackPos = default, Vector2 fallbackDir = default, float damage = 10f) {
        if (IsDead || ProjPool == null) return;

        Vector2 targetPos;
        Vector2 fireDir;

        // 1. Cek apakah ada target terkunci yang valid dan masih hidup
        if (lockedTarget != null && !lockedTarget.IsValid) {
            targetPos = lockedTarget.Position; // Sesuaikan dengan nama properti di ITargetable (misal: lockedTarget.Transform.position)
            fireDir = (targetPos - (Vector2)transform.position).normalized;
        }
        // 2. Jika tidak ada target terkunci, gunakan arah/posisi bidikan manual (AIMHandle)
        else {
            targetPos = fallbackPos;
            fireDir = fallbackDir.sqrMagnitude > 0.01f
                ? fallbackDir.normalized
                : (targetPos - (Vector2)transform.position).normalized;
        }
        // 3. Ambil dan luncurkan proyektil dari pool
        var proj = ProjPool.Get(transform.position, Quaternion.identity);
        proj.OnHit += (other) => HandleProjHit(other, damage);
        proj.OnRelease = ProjPool.Release;
        // Opsional: Jika Ability_Proj mendukung homing ke lockedTarget, Anda bisa teruskan lockedTarget di sini
        proj.Init(targetPos, fireDir, 5);
        if (Anim != null) Anim.SetTrigger("Fire");
        if (Aud != null && ClipFire != null) Aud.PlayOneShot(ClipFire);
    }
    public Context_Damage HandleDamage(Context_Damage ctx) => null;
    private void HandleProjHit(Collider2D other, float dmg) {
        if (other.TryGetComponent<IDamageable>(out var damageable)) {
            if (damageable.IsPlayer != Owner.IsPlayer) {
                damageable.ApplyDamage(dmg);
                OnAttackHit?.Invoke();
            }
        }
    }
    private void UpdateVisual() {
        if (RadiusVisual != null) {
            RadiusVisual.color = IsCharged ? Color.red : Color.green;
        }
    }
    public void OnUpdate(float dt) {
        if (IsDead) return;
        if (IsCharged) {
            fireTimer -= dt;
            if (fireTimer <= 0f) {
                fireTimer = FireInterval;
            }
        }
    }
    public void OnTriggerEnter2D(Collider2D other) {
        if (Owner != null && other.gameObject == Owner.LoadedUnit) {
            IsCharged = true;
            UpdateVisual();
        }
    }
    public void OnTriggerExit2D(Collider2D other) {
        if (Owner != null && other.gameObject == Owner.LoadedUnit) {
            IsCharged = false;
            UpdateVisual();
        }
    }
    private void OnDestroy() {
        if (Owner != null) {
            NotifyTime.OnTick -= OnUpdate;
            Owner = null;
        }
    }
    //
    public float ApplyDamage(float dmg) => Health.ModifyCurrent(dmg);

}
