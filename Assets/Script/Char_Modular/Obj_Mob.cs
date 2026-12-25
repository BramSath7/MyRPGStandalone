using UnityEngine;

public class S_Obj_Mob : MonoBehaviour, IDamageable, IHealable {
    public MobRuntime Runtime = new();
    public Transform LockedTarget;
    public Animator anim;
    public Rigidbody2D rb;

    [Header("Identity")]
    public bool isPlayer = false;
    public bool IsPlayer => isPlayer;
    public Vector2 Position => transform.position;
    public bool IsValid => this != null && gameObject.activeInHierarchy && !IsDead;
    public bool IsDead => Runtime.Health <= 0;

    private float attackTimer;
    private bool isTickSubscribed;
    public MobState State;
    public Vector2 FaceDir { get; private set; } = Vector2.down;
    //
    [Header("Roam")]
    public bool CanRoam = true;
    public float RoamSpeedMulti = 0.5f;
    public Vector2 RoamWaitRange = new Vector2(1.5f, 3.5f);
    private Vector2 roamMin;
    private Vector2 roamMax;
    private bool hasRoamZone;
    private Vector2 roamTargetPos;
    private float roamWaitTimer;
    private bool IsMovingToRoamPoint;
    // Events
    public event System.Action Attack;
    public event System.Action<float> DamageTaken;
    public event System.Action<float> Healed;
    public event System.Action Death;
    public System.Action<S_Obj_Mob> OnRelease; // Callback untuk GamePool

    private void Awake()
    {
        if (anim == null) anim = GetComponent<Animator>();
        if (rb == null) rb = GetComponent<Rigidbody2D>();
    }

    public void Initialize(MobRuntime runtime) {
        Runtime = runtime;
        runtime.LoadedMob = this;

        // Reset state untuk keamanan Object Pooling
        State = MobState.Idle;
        LockedTarget = null;
        attackTimer = 0f;

        if (rb != null) rb.simulated = true;
        SetMove(false);
    }
    public void SetRoamBounds(Vector2 min, Vector2 max) {
        roamMin = min;
        roamMax = max;
        hasRoamZone = true;
        PickNextRoamPoint();
    }
    public void SetRoamZone(Transform zoneCenter, Vector2 size) {
        Vector2 halfSide = size * 0.5f;
        Vector2 center = zoneCenter.position;
        SetRoamBounds(center -  halfSide, center + halfSide);
    }
    public void OnCombatStarted() {
        if (!isTickSubscribed) {
            NotifyTime.OnTick += HandleTick;
            isTickSubscribed = true;
        }
    }
    public void HandleTick(float dt) {
        if (IsDead) return;
        attackTimer -= dt;
        UpdateTarget();

        if (LockedTarget == null) {
            ChangeState(MobState.Idle);
            return;
        }
        UpdateFacing(LockedTarget.position);
        if (LockedTarget != null) {
            float distance = Vector2.Distance(transform.position, LockedTarget.position);
            if (distance <= Runtime.AttackRange) {
                UpdateFacing(LockedTarget.position);
                ChangeState(MobState.Attack);
                HandleAttack();
                return;
            }
            else if (distance <= Runtime.DetectionRange) {
                UpdateFacing(LockedTarget.position);
                ChangeState(MobState.Chase);
                HandleMove(dt, LockedTarget.position, Runtime.MoveSpeed);
                return;
            }
        }
        else {
            ChangeState(MobState.Idle);
        }
    }
    private void Cleanup()
    {
        if (isTickSubscribed)
        {
            NotifyTime.OnTick -= HandleTick;
            isTickSubscribed = false;
        }

        // Reset event agar tidak bocor saat mob dipakai ulang dari pool
        Attack = null;
        DamageTaken = null;
        Healed = null;
        Death = null;
        LockedTarget = null;
    }
    private void PickNextRoamPoint() {
        float randomX = Random.Range(roamMin.x, roamMax.x);
        float randomY = Random.Range(roamMin.y, roamMax.y);
        roamTargetPos = new Vector2(randomX, randomY);
        IsMovingToRoamPoint = true;
    }
    private void ChangeState(MobState newState) {
        if (State == newState) return;
        State = newState;

        // Otomatis matikan animasi jalan jika tidak sedang Chase
        SetMove(State == MobState.Chase);
    }
    private void OnDisable()
    {
        Cleanup();
    }
    protected virtual void UpdateTarget()
    {
        if (LockedTarget != null)
        {
            if (LockedTarget.gameObject.activeInHierarchy &&
                LockedTarget.TryGetComponent<IDamageable>(out var damageable) &&
                !damageable.IsDead &&
                damageable.IsPlayer != isPlayer)
            {
                return;
            }
        }

        LockedTarget = null;
        float closestSqr = Runtime.DetectionRange * Runtime.DetectionRange;
        Vector2 myPos = transform.position;

        // Cari target dari S_Combat (atau FindObjectsByType jika standalone)
        if (!isPlayer && S_Combat.instance != null)
        {
            foreach (var p in S_Combat.instance.Player)
            {
                if (p?.LoadedUnit == null || p.LoadedUnit.IsDead) continue;
                float dSqr = (myPos - (Vector2)p.LoadedUnit.transform.position).sqrMagnitude;
                if (dSqr <= closestSqr) { closestSqr = dSqr; LockedTarget = p.LoadedUnit.transform; }
            }
        }
        else if (isPlayer && S_Combat.instance != null)
        {
            foreach (var m in S_Combat.instance.Mobs)
            {
                if (m?.LoadedMob == null || m.LoadedMob.IsDead || m.LoadedMob.isPlayer) continue;
                float dSqr = (myPos - (Vector2)m.LoadedMob.transform.position).sqrMagnitude;
                if (dSqr <= closestSqr) { closestSqr = dSqr; LockedTarget = m.LoadedMob.transform; }
            }
        }
    }
    protected virtual void HandleMove(float dt, Vector2 destination, float speed) {
        Vector2 dir = (destination - (Vector2)transform.position).normalized;
        Vector2 moveStep = dir * speed * dt;

        if (rb != null) rb.MovePosition(rb.position + moveStep);
        else transform.position += (Vector3)moveStep;
    }
    protected virtual void UpdateFacing(Vector2 targetPos) {
        Vector2 dir = (targetPos- (Vector2)transform.position).normalized;
        if (dir.sqrMagnitude < 0.001f) return;
        FaceDir = dir;
        if (anim != null) {
            anim.SetFloat("MoveX", FaceDir.x);
            anim.SetFloat("MoveY", FaceDir.y);
        }
    }
    //
    protected virtual void HandleRoam(float dt) {
        if (!CanRoam || !hasRoamZone) { SetMove(false); }
        if (!IsMovingToRoamPoint)
        {
            SetMove(true);
            roamWaitTimer -= dt;
            if (roamWaitTimer < 0) { PickNextRoamPoint(); }
            else { 
                UpdateFacing(roamTargetPos);
                SetMove(true);
                float roamSpeed = Runtime.MoveSpeed * RoamSpeedMulti;
                HandleMove(dt, roamTargetPos, roamSpeed);
                if (Vector2.Distance(transform.position, roamTargetPos) <= 0.15f) {
                    IsMovingToRoamPoint = false;
                    roamWaitTimer = Random.Range(RoamWaitRange.x, RoamWaitRange.y);
                    SetMove(false);
                }
            }
        }
    }
    protected virtual void HandleAttack()
    {
        if (attackTimer > 0) return;
        attackTimer = Runtime.AttackCooldown;
        TriggerAttack();
        Attack?.Invoke();
    }
    protected virtual void HandleDeath() {
        ChangeState(MobState.Dead);

        // Matikan simulasi physics agar tidak tertabrak proyektil lagi saat animasi mati berjalan
        if (rb != null) rb.simulated = false;

        TriggerDeath();
        Death?.Invoke();
        Runtime.EnemyKilled();
    }
    // --- Animator Helpers ---
    protected virtual void SetMove(bool value) => anim?.SetBool("Move", value);
    protected virtual void TriggerAttack() => anim?.SetTrigger("Attack");
    protected virtual void TriggerDeath() => anim?.SetTrigger("Death");
    //
    public Context_Damage HandleDamage(Context_Damage applied)
    {
        if (IsDead || applied == null || applied.BaseDamage <= 0f)
            return applied;

        applied.ApplyAttacked();
        if (IsDead) return applied;

        float incomingDmg = applied.RawDamage;
        float prevHealth = Runtime.Health;

        Runtime.Health = Mathf.Max(0f, Runtime.Health - incomingDmg);
        applied.FinalDmg = prevHealth - Runtime.Health;
        DamageTaken?.Invoke(applied.FinalDmg);

        if (applied.FinalDmg > 0f)
        {
            applied.ApplyOnHit();
            if (IsDead)
            {
                applied.ApplyOnKill();
                HandleDeath();
            }
        }
        return applied;
    }
    public Context_Heal HandleHeal(Context_Heal applied)
    {
        return applied;
    }
    public float ApplyDamage(float damage) {
        if (IsDead) return 0f;

        Runtime.Health -= damage;
        DamageTaken?.Invoke(damage);

        if (Runtime.Health <= 0) {
            Runtime.Health = 0;
            HandleDeath();
            return 0f;
        }
        return Runtime.Health;
    }
    public float ApplyHeal(float heal)
    {
        if (IsDead) return 0f;
        Runtime.Health = Mathf.Min(Runtime.Health + heal, Runtime.MaxHealth);;
        Healed?.Invoke(heal);
        return Runtime.Health;
    }
    public void Despawn()
    {
        Cleanup();
        if (OnRelease != null)
        {
            var release = OnRelease;
            OnRelease = null;
            release.Invoke(this);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}

[System.Serializable]
public class MobRuntime {
    public string ID;
    public string Name;
    public Level Level = new(); // Menggunakan class Level yang sudah Anda buat

    [Header("Life")]
    public float MaxHealth = 100;
    public float Health = 100;
    public float MoveSpeed = 3f;

    [Header("Attack")]
    public float AttackRange = 2f;
    public float DetectionRange = 8f;
    public float AttackCooldown = 1f;

    [System.NonSerialized] public S_Obj_Mob LoadedMob;
}
