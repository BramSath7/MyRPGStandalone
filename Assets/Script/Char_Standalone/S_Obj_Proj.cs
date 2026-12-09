using System.Collections.Generic;
using UnityEngine;

public class Ability_Proj : MonoBehaviour
{
    public enum ProjMode { Linear, Homing, Orbit }

    [Header("Projectile Setting")]
    public ProjMode Mode = ProjMode.Linear;
    public float Speed = 10f;          // Kecepatan gerak (Linear/Homing) atau kecepatan sudut derajat/detik (Orbit)
    public float MaxRadius = 15f;      // Jarak maksimal dari startPos (khusus Linear/Homing)
    private float DefaultMaxRadius;
    public float MaxDuration = 5f;     // Durasi maksimal sebelum OnTimer dipanggil
    public float TurnSpeed = 360f;     // Kecepatan belok (Homing)

    [Header("Orbit & Multi-Hit Setting")]
    public float OrbitRadius = 2f;     // Jarak proyektil dari pusat orbit
    public bool DespawnOnHit = true;   // Set false jika proyektil menembus atau mengorbit
    [Header("Hit")]
    public LayerMask HitLayers;
    public float HitCooldown = 0.5f;   // Jeda waktu (detik) sebelum target yang sama bisa terkena hit lagi

    [Header("Runtime")]
    public Vector2 TargetPos;
    public Vector2 TargetDir;
    public ITargetable LockedTarget;

    // Events 
    public event System.Action<Collider2D> OnHit;
    public event System.Action OnRadius;
    public event System.Action OnTimer;
    public System.Action<Ability_Proj> OnRelease;

    private Rigidbody2D rb;
    private Vector2 startPos;
    private float durationTimer;
    private float currentOrbitAngle;
    private bool IsInit;

    // Menyimpan waktu terakhir setiap collider terkena hit
    private readonly Dictionary<Collider2D, float> lastHitTimes = new();

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        DefaultMaxRadius = MaxRadius;
    }

    // Init standar untuk Linear & Homing
    public void Init(Vector2 targetPos, Vector2 targetDir, float speed, ITargetable locked = null)
    {
        Mode = (locked != null) ? ProjMode.Homing : ProjMode.Linear;
        SetupCommon(targetPos, targetDir, speed, locked);
    }

    // Init khusus untuk mode Orbit
    public void InitOrbit(ITargetable centerTarget, Vector2 fallbackPos, float orbitRadius, float angularSpeed, float startAngleDeg = 0f, bool despawnOnHit = false, float hitCooldown = 0.5f)
    {
        Mode = ProjMode.Orbit;
        OrbitRadius = orbitRadius;
        currentOrbitAngle = startAngleDeg;
        DespawnOnHit = despawnOnHit;
        HitCooldown = hitCooldown;

        SetupCommon(fallbackPos, Vector2.right, angularSpeed, centerTarget);
        UpdateOrbitPosition(0f);
    }

    private void SetupCommon(Vector2 targetPos, Vector2 targetDir, float speed, ITargetable locked)
    {
        startPos = transform.position;
        durationTimer = 0f;
        lastHitTimes.Clear();

        Speed = speed;
        TargetPos = targetPos;
        TargetDir = targetDir.normalized;
        LockedTarget = locked;

        if (TargetDir == Vector2.zero && TargetPos != startPos)
        {
            TargetDir = (TargetPos - startPos).normalized;
        }

        if (Mode != ProjMode.Orbit)
        {
            RotateTowards(TargetDir);
        }

        IsInit = true;
        NotifyTime.OnTick += Tick;
    }

    private void RotateTowards(Vector2 direction)
    {
        if (direction == Vector2.zero) return;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    private void Cleanup() {
        if (IsInit) {
            NotifyTime.OnTick -= Tick;
            IsInit = false;
        }

        OnHit = null;
        OnRadius = null;
        OnTimer = null;
        LockedTarget = null;
        DespawnOnHit = true;
        lastHitTimes.Clear();
        MaxRadius = DefaultMaxRadius;
    }

    private void Despawn()
    {
        Cleanup();

        if (OnRelease != null)
        {
            var releaseAction = OnRelease;
            OnRelease = null;
            releaseAction.Invoke(this);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void OnTriggerEnter2D(Collider2D other)
    {
        TryHitTarget(other);
    }

    public void OnTriggerStay2D(Collider2D other)
    {
        // Hanya perlu mengecek Stay jika proyektil tidak langsung hancur saat hit
        if (!DespawnOnHit)
        {
            TryHitTarget(other);
        }
    }

    private void TryHitTarget(Collider2D other) {
        if (!IsInit) return;
        if ((HitLayers.value & (1 << other.gameObject.layer)) == 0) return;
        // Cek apakah target masih dalam masa cooldown hit
        if (lastHitTimes.TryGetValue(other, out float lastHitTime)) {
            if (durationTimer - lastHitTime < HitCooldown) return;
        }

        // Catat waktu hit terbaru untuk collider ini
        lastHitTimes[other] = durationTimer;

        OnHit?.Invoke(other);

        if (DespawnOnHit)
        {
            Despawn();
        }
    }

    private void OnDisable() {
        Cleanup();
    }

    private void Tick(float dt) {
        if (!IsInit) return;

        durationTimer += dt;
        if (MaxDuration > 0 && durationTimer >= MaxDuration) {
            OnTimer?.Invoke();
            Despawn();
            return;
        }

        if (Mode == ProjMode.Orbit) {
            UpdateOrbitPosition(dt);
        }
        else {
            UpdateLinearOrHoming(dt);
        }
    }

    private void UpdateOrbitPosition(float dt)
    {
        Vector2 center = TargetPos;
        if (LockedTarget != null)
        {
            if (LockedTarget.IsValid)
            {
                center = LockedTarget.Position;
                TargetPos = center;
            }
            else
            {
                Despawn();
                return;
            }
        }

        currentOrbitAngle = (currentOrbitAngle + Speed * dt) % 360f;
        float rad = currentOrbitAngle * Mathf.Deg2Rad;

        Vector2 offset = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * OrbitRadius;
        Vector2 nextPos = center + offset;

        Vector2 tangentDir = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad)) * Mathf.Sign(Speed);
        RotateTowards(tangentDir);

        if (rb != null) rb.MovePosition(nextPos);
        else transform.position = nextPos;
    }
    private void UpdateLinearOrHoming(float dt)
    {
        if (LockedTarget != null)
        {
            if (LockedTarget.IsValid)
            {
                Vector2 targetPos = LockedTarget.Position;
                Vector2 desiredDir = (targetPos - (Vector2)transform.position).normalized;
                float maxRadians = TurnSpeed * Mathf.Deg2Rad * dt;
                TargetDir = Vector3.RotateTowards(TargetDir, desiredDir, maxRadians, 0f).normalized;
                RotateTowards(TargetDir);
            }
            else
            {
                LockedTarget = null;
            }
        }

        Vector2 moveStep = TargetDir * Speed * dt;
        if (rb != null) rb.MovePosition(rb.position + moveStep);
        else transform.position += (Vector3)moveStep;

        if (MaxRadius > 0 && Vector2.Distance(startPos, transform.position) >= MaxRadius)
        {
            OnRadius?.Invoke();
            Despawn();
        }
    }
}
