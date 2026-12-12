using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Obj_Bomb : MonoBehaviour
{
    [SerializeField] private GameObject visual;
    public float delay;
    public Action<Obj_Bomb> OnRelease;

    private Context_Damage Ctx;
    private Collider2D col;
    private bool triggered;
    private Coroutine delayRoutine;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        col.isTrigger = true;
        if (visual == null)
        {
            var v = transform.Find("Visual");
            if (v != null) visual = v.gameObject;
        }
    }

    private void OnDisable()
    {
        if (delayRoutine != null)
        {
            StopCoroutine(delayRoutine);
            delayRoutine = null;
        }
        triggered = false;
        Ctx = null;
    }

    public void Init(Context_Damage ctx = null, bool hideVisual = true)
    {
        if (delayRoutine != null)
        {
            StopCoroutine(delayRoutine);
            delayRoutine = null;
        }
        Ctx = ctx;
        triggered = false;
        col.enabled = true;
        if (visual != null) visual.SetActive(!hideVisual);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered) return;

        var targetUnit = other.GetComponentInParent<Unit>();
        if (Ctx != null && targetUnit == Ctx.Attacker) return;

        var damageable = other.GetComponentInParent<IDamageable>();
        if (damageable == null) return;

        triggered = true;
        col.enabled = false;
        if (visual != null) visual.SetActive(true);

        if (delay > 0f)
        {
            delayRoutine = StartCoroutine(ExplodeAfterDelay(damageable));
        }
        else
        {
            FinishExplode(damageable);
        }
    }

    private IEnumerator ExplodeAfterDelay(IDamageable damageable)
    {
        yield return new WaitForSeconds(delay);
        delayRoutine = null;
        FinishExplode(damageable);
    }

    private void FinishExplode(IDamageable damageable)
    {
        if (Ctx != null) damageable?.HandleDamage(Ctx);
        if (OnRelease != null)
        {
            OnRelease.Invoke(this);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}
