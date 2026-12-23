using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
public class S_Obj_Wave : MonoBehaviour
{
    [Header("Wave Expansion")]
    public float StartScale = 0.5f;
    public float MaxScale = 5f;
    public float ExpandDuration = 0.45f;

    private Ability boundAbility;
    private float timer;
    private float tickTimer;
    private float auraDuration;
    private float auraInterval;
    private float auraRadius;
    private bool isExpanding;
    private bool isAuraActive;
    private Transform defaultParent;
    private Collider2D cachedCollider;
    private readonly HashSet<Collider2D> hitTargets = new();

    private void Awake()
    {
        var rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        cachedCollider = GetComponent<Collider2D>();
        cachedCollider.isTrigger = true;
        defaultParent = transform.parent;

        gameObject.SetActive(false);
    }

    public void TriggerWave(Ability ab)
    {
        boundAbility = ab;
        hitTargets.Clear();
        timer = 0f;
        isExpanding = true;
        isAuraActive = false;

        if (cachedCollider != null) cachedCollider.enabled = true;
        transform.localScale = Vector3.one * StartScale;
        gameObject.SetActive(true);

        NotifyTime.OnTick -= OnUpdate;
        NotifyTime.OnTick += OnUpdate;
    }

    public void TriggerAura(Ability ab, Vector2 worldPos, float diameter, float duration, float interval, Transform followTarget, Transform resetParent)
    {
        boundAbility = ab;
        hitTargets.Clear();
        timer = 0f;
        tickTimer = interval;
        auraDuration = duration;
        auraInterval = Mathf.Max(0.05f, interval);
        auraRadius = diameter * 0.5f;
        defaultParent = resetParent;

        isExpanding = false;
        isAuraActive = true;

        if (cachedCollider != null) cachedCollider.enabled = false;

        if (followTarget != null)
        {
            transform.SetParent(followTarget);
            transform.localPosition = Vector3.zero;
        }
        else
        {
            transform.SetParent(null);
            transform.position = worldPos;
        }

        transform.localScale = new Vector3(diameter, diameter, 1f);
        gameObject.SetActive(true);

        NotifyTime.OnTick -= OnUpdate;
        NotifyTime.OnTick += OnUpdate;
    }

    public void StopAura()
    {
        if (isAuraActive) gameObject.SetActive(false);
    }

    private void OnUpdate(float dt)
    {
        if (isExpanding)
        {
            timer += dt;
            float progress = Mathf.Clamp01(timer / ExpandDuration);
            transform.localScale = Vector3.one * Mathf.Lerp(StartScale, MaxScale, progress);

            if (progress >= 1f) gameObject.SetActive(false);
        }
        else if (isAuraActive)
        {
            timer += dt;
            tickTimer += dt;

            if (tickTimer >= auraInterval)
            {
                tickTimer -= auraInterval;
                Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, auraRadius);
                for (int i = 0; i < hits.Length; i++)
                {
                    NotifyHit(hits[i]);
                }
            }

            if (timer >= auraDuration) gameObject.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isExpanding) return;
        if (hitTargets.Add(other))
        {
            NotifyHit(other);
        }
    }

    private void NotifyHit(Collider2D other)
    {
        if (other == null || boundAbility == null) return;
        if (other.TryGetComponent<IDamageable>(out var target) && !target.IsDead)
        {

        }
    }

    private void OnDisable()
    {
        NotifyTime.OnTick -= OnUpdate;
        isExpanding = false;
        isAuraActive = false;
        boundAbility = null;

        if (defaultParent != null && transform.parent != defaultParent)
        {
            transform.SetParent(defaultParent);
            transform.localPosition = Vector3.zero;
        }
    }
}
