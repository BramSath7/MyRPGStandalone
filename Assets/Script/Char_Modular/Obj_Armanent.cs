using System;
using System.Collections.Generic;
using UnityEngine;

public class S_Obj_Armanent : MonoBehaviour, IDamageable
{
    public Animator Anim;
    public AudioSource Aud;
    public AudioClip ClipAttack;
    public AudioClip ClipFire;
    public Collider2D RadiusHit;
    public SpriteRenderer RadiusVisual;

    public GamePoint Health;
    private bool isPlayer;
    public bool IsPlayer => isPlayer;
    public bool IsDead => Health == null || Health.IsEmpty;
    public bool IsCharged { get; private set; } // dalam radius owner => true

    public GameObject ProjPrefab;
    public Object_Pool<Ability_Proj> ProjPool;
    public float FireInterval = 1.5f;
    public float BaseDamage = 10f;
    public bool RequireCharged = false;

    private float fireTimer;
    private Unit Owner;
    private readonly List<Component> _opponents = new();

    public Action OnAttackHit;
    public Action<S_Obj_Armanent> OnDestroyed;

    private void Awake() {
        Anim = GetComponent<Animator>();
        Aud = GetComponent<AudioSource>();
        RadiusHit = transform.Find("HitRadius")?.GetComponent<Collider2D>();
        if (ProjPrefab != null) {
            ProjPool = new Object_Pool<Ability_Proj>(ProjPrefab, 10, 35);
        }
    }

    public void Init(Unit owner, float hp = 1f, float damage = 10f) {
        NotifyTime.OnTick -= OnUpdate;

        Owner = owner;
        isPlayer = owner != null && owner.IsPlayer;
        Health = new GamePoint(hp);
        BaseDamage = damage;
        IsCharged = false;
        fireTimer = 0f;
        _opponents.Clear();
        UpdateVisual();

        NotifyTime.OnTick += OnUpdate;
    }

    private void OnDisable() {
        NotifyTime.OnTick -= OnUpdate;
        _opponents.Clear();
    }

    private void OnDestroy() {
        NotifyTime.OnTick -= OnUpdate;
        Owner = null;
        _opponents.Clear();
    }

    public void OnUpdate(float dt) {
        if (IsDead) return;
        if (RequireCharged && !IsCharged) return;

        var target = GetClosestOpponent();
        if (target == null) return;

        fireTimer -= dt;
        if (fireTimer <= 0f) {
            fireTimer = FireInterval;
            Vector2 targetPos = target.transform.position;
            Vector2 dir = (targetPos - (Vector2)transform.position).normalized;
            Fire(target as ITargetable, targetPos, dir, BaseDamage);
        }
    }

    private Component GetClosestOpponent() {
        Component closest = null;
        float bestSqr = float.MaxValue;
        Vector2 origin = transform.position;

        for (int i = _opponents.Count - 1; i >= 0; i--) {
            var comp = _opponents[i];
            if (comp == null || !comp.gameObject.activeInHierarchy || comp is not IDamageable dmg || dmg.IsDead) {
                _opponents.RemoveAt(i);
                continue;
            }

            float sqr = ((Vector2)comp.transform.position - origin).sqrMagnitude;
            if (sqr < bestSqr) {
                bestSqr = sqr;
                closest = comp;
            }
        }
        return closest;
    }

    public void Fire(ITargetable lockedTarget = null, Vector2 fallbackPos = default, Vector2 fallbackDir = default, float damage = 10f) {
        if (IsDead || ProjPool == null) return;

        Vector2 targetPos;
        Vector2 fireDir;

        if (lockedTarget != null && lockedTarget.IsValid) {
            targetPos = lockedTarget.Position;
            fireDir = (targetPos - (Vector2)transform.position).normalized;
        }
        else {
            targetPos = fallbackPos;
            fireDir = fallbackDir.sqrMagnitude > 0.01f
                ? fallbackDir.normalized
                : (targetPos - (Vector2)transform.position).normalized;
        }

        var proj = ProjPool.Get(transform.position, Quaternion.identity);
        if (proj == null) return;

        Action<Collider2D> onHitHandler = (other) => HandleProjHit(other, damage);
        proj.OnHit += onHitHandler;
        proj.OnRelease = (p) => {
            p.OnHit -= onHitHandler;
            p.OnRelease = null;
            ProjPool.Release(p);
        };

        proj.Init(targetPos, fireDir, 5f, lockedTarget);
        if (Anim != null) Anim.SetTrigger("Fire");
        if (Aud != null && ClipFire != null) Aud.PlayOneShot(ClipFire);
    }

    public Context_Damage HandleDamage(Context_Damage ctx) => null;

    private void HandleProjHit(Collider2D other, float dmg) {
        if (Owner == null) return;
        var damageable = other.GetComponentInParent<IDamageable>();
        if (damageable != null && damageable.IsPlayer != Owner.IsPlayer) {
            damageable.ApplyDamage(dmg);
            OnAttackHit?.Invoke();
        }
    }

    private void UpdateVisual() {
        if (RadiusVisual != null) {
            RadiusVisual.color = IsCharged ? Color.red : Color.green;
        }
    }

    public void OnTriggerEnter2D(Collider2D other) {
        if (Owner != null && other.gameObject == Owner.LoadedUnit) {
            IsCharged = true;
            UpdateVisual();
            return;
        }

        var damageable = other.GetComponentInParent<IDamageable>();
        if (damageable is Component comp && damageable.IsPlayer != isPlayer && !_opponents.Contains(comp)) {
            _opponents.Add(comp);
        }
    }

    public void OnTriggerExit2D(Collider2D other) {
        if (Owner != null && other.gameObject == Owner.LoadedUnit) {
            IsCharged = false;
            UpdateVisual();
            return;
        }

        var damageable = other.GetComponentInParent<IDamageable>();
        if (damageable is Component comp) {
            _opponents.Remove(comp);
        }
    }

    public float ApplyDamage(float dmg) {
        if (IsDead) return 0f;
        float dealt = Health.Decay(dmg);
        if (Health.IsEmpty) {
            NotifyTime.OnTick -= OnUpdate;
            OnDestroyed?.Invoke(this);
        }
        return dealt;
    }
}
