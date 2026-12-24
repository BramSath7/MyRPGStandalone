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
    public Vector2 Position => transform.position;
    public bool IsValid => gameObject.activeSelf;
    
    public bool IsCharged { get; private set; }

    public GameObject ProjPrefab;
    public Object_Pool<Ability_Proj> ProjPool;
    public float FireInterval = 1.5f;
    public float BaseDamage = 10f;
    public bool RequireCharged = false;

    private float fireTimer;
    private float overchargeTimer;
    private float damageMultiplier = 1f;
    private Unit owner;
    public Unit Owner => owner;

    private readonly List<Component> _opponents = new();

    public Action OnAttackHit;
    public Action<S_Obj_Armanent> OnDestroyed;

    private void Awake()
    {
        Anim = GetComponent<Animator>();
        Aud = GetComponent<AudioSource>();
        RadiusHit = transform.Find("HitRadius")?.GetComponent<Collider2D>();
        if (ProjPrefab != null)
        {
            ProjPool = new Object_Pool<Ability_Proj>(ProjPrefab, 10, 35);
        }
    }

    public void Init(Unit unitOwner, float hp = 1f, float damage = 10f)
    {
        NotifyTime.OnTick -= OnUpdate;

        owner = unitOwner;
        isPlayer = unitOwner != null && unitOwner.IsPlayer;
        Health = new GamePoint(hp);
        BaseDamage = damage;
        IsCharged = false;
        fireTimer = 0f;
        overchargeTimer = 0f;
        damageMultiplier = 1f;
        _opponents.Clear();
        UpdateVisual();

        NotifyTime.OnTick += OnUpdate;
    }

    private void OnDisable()
    {
        NotifyTime.OnTick -= OnUpdate;
        _opponents.Clear();
    }

    private void OnDestroy()
    {
        NotifyTime.OnTick -= OnUpdate;
        owner = null;
        _opponents.Clear();
    }

    public void OnUpdate(float dt)
    {
        if (IsDead) return;

        // Update durasi Overcharge jika aktif
        if (overchargeTimer > 0f)
        {
            overchargeTimer -= dt;
            if (overchargeTimer <= 0f)
            {
                damageMultiplier = 1f;
                UpdateVisual();
            }
        }

        if (RequireCharged && !IsCharged) return;

        var target = _opponents.GetClosestOpponent(transform.position);
        if (target == null) return;

        float activeInterval = overchargeTimer > 0f ? FireInterval * 0.5f : FireInterval;
        fireTimer -= dt;
        if (fireTimer <= 0f) {
            fireTimer = activeInterval;
            Vector2 targetPos = target.transform.position;
            Vector2 dir = (targetPos - (Vector2)transform.position).normalized;
            Fire(target as ITargetable, targetPos, dir, BaseDamage * damageMultiplier);
        }
    }

    // --- FUNGSI COMMAND UNTUK ARMAMENTCOMMAND ---

    public void CommandAttack(Vector2 aimPos, Vector2 aimDir, ITargetable lockedTarget, float mult = 1f)
    {
        if (IsDead) return;
        fireTimer = FireInterval; // Reset cooldown tembak normal
        Fire(lockedTarget, aimPos, aimDir, BaseDamage * damageMultiplier * mult);
    }

    public void CommandMove(Vector2 targetPos)
    {
        if (IsDead) return;
        transform.position = targetPos;
        _opponents.Clear(); // Bersihkan daftar musuh lama agar mendeteksi ulang di posisi baru
    }

    public void CommandOvercharge(float duration, float dmgMult)
    {
        if (IsDead) return;
        overchargeTimer = duration;
        damageMultiplier = dmgMult;
        fireTimer = 0f; // Langsung siap menembak setelah overcharge
        UpdateVisual();
    }

    public void ForceDestroy()
    {
        if (IsDead) return;
        Health.SetCurrent(0f);
        NotifyTime.OnTick -= OnUpdate;
        OnDestroyed?.Invoke(this);
    }

    // --------------------------------------------

    public void Fire(ITargetable lockedTarget = null, Vector2 fallbackPos = default, Vector2 fallbackDir = default, float damage = 10f)
    {
        if (IsDead || ProjPool == null) return;

        // Delegasikan perhitungan arah dan spawning ke Static Helper
        this.FireProjectile(lockedTarget, fallbackPos, fallbackDir, damage);

        if (Anim != null) Anim.SetTrigger("Fire");
        if (Aud != null && ClipFire != null) Aud.PlayOneShot(ClipFire);
    }

    public Context_Damage HandleDamage(Context_Damage ctx)
    {
        if (IsDead || ctx == null) return ctx;
        ctx.FinalDmg = ApplyDamage(ctx.RawDamage);
        if (ctx.FinalDmg > 0f)
        {
            ctx.ApplyOnHit();
            if (IsDead) ctx.ApplyOnKill();
        }
        return ctx;
    }

    public float ApplyDamage(float dmg)
    {
        if (IsDead) return 0f;
        float dealt = Health.Decay(dmg);
        if (Health.IsEmpty)
        {
            NotifyTime.OnTick -= OnUpdate;
            OnDestroyed?.Invoke(this);
        }
        return dealt;
    }

    private void UpdateVisual()
    {
        if (RadiusVisual != null)
        {
            if (overchargeTimer > 0f) RadiusVisual.color = Color.yellow;
            else RadiusVisual.color = IsCharged ? Color.red : Color.green;
        }
    }

    public void OnTriggerEnter2D(Collider2D other)
    {
        if (owner != null && other.gameObject == owner.LoadedUnit.gameObject)
        {
            IsCharged = true;
            UpdateVisual();
            return;
        }

        var damageable = other.GetComponentInParent<IDamageable>();
        if (damageable is Component comp && damageable.IsPlayer != isPlayer && !_opponents.Contains(comp))
        {
            _opponents.Add(comp);
        }
    }

    public void OnTriggerExit2D(Collider2D other)
    {
        if (owner != null && other.gameObject == owner.LoadedUnit.gameObject)
        {
            IsCharged = false;
            UpdateVisual();
            return;
        }

        var damageable = other.GetComponentInParent<IDamageable>();
        if (damageable is Component comp)
        {
            _opponents.Remove(comp);
        }
    }
}
