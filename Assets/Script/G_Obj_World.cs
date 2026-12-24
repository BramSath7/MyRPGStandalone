using System.Collections.Generic;
using UnityEngine;

public class Obj_Unit_World : Obj_Unit, ITargetable, IDamageable {
    public Rigidbody2D rb;
    public AudioSource walk;
    public Vector2 InputDir;
    public Vector2 FaceDir = Vector2.down;
    Vector2 ITargetable.Position => transform.position;
    bool ITargetable.IsValid => gameObject.activeSelf;
    public bool IsPlayer => Runtime?.IsPlayer ?? false;
    //
    private ForceContext _activeForce;
    private Vector2 _forceStartPos;
    private float _forceElapsed;
    private bool _isForced => _activeForce != null;
    protected override void Awake() {
        base.Awake();
        rb = GetComponent<Rigidbody2D>();
        walk = GetComponent<AudioSource>();
    }


    //
    public override void BindObject(Unit u) {
        base.BindObject(u);
    }

    public void OnCombatStart() {
        NotifyTime.OnTick += OnUpdate;
        NotifyTime.OnFix += OnFixed;
        if (Runtime.IsPlayer) {
            GameNotify.OnMove += ApplyInput;
        }
    }
    public void OnCombatEnd() {
        NotifyTime.OnTick -= OnUpdate;
        NotifyTime.OnFix -= OnFixed;
        if (Runtime.IsPlayer) {
            GameNotify.OnMove -= ApplyInput;
        }
    }
    private void OnUpdate(float dt) {
        if (Runtime == null) return;
        Runtime.Update(dt);
        if (!Runtime.IsAlive) {
            Runtime.UnitDied();
            return;
        }
    }
    private void OnFixed(float fdt) {
        if (_isForced) {
            UpdateForce(fdt);
            return;
        }
        if (!Runtime.IsAI) {
            MoveTo(Runtime.Status.CanMove() ? InputDir : Vector2.zero, fdt);
        }
    }
    //
    private void ApplyInput(Vector2 dir) => InputDir = dir;
    public void ApplyForce(ForceContext ctx)
    {
        if (IsDead || rb == null || ctx == null) return;

        if (_activeForce != null)
            CancelForce();

        // Hentakan Knockback memutus ability yang sedang di-cast
        if (ctx.Type == ForceType.Knockback)
        {
            Runtime.Abilities?.CancelAll(); // Sesuaikan jika ada method pembatal cast aktif
        }

        Vector2 dir = ctx.TargetPos - rb.position;
        if (ctx.UpdateFacing && dir.sqrMagnitude > 0.001f)
        {
            FaceDir = dir.normalized;
            Runtime.CurrentDir = FaceDir;
            AnimBody(FaceDir);
        }

        ctx.ForceStart();

        if (ctx.Type == ForceType.Blink || ctx.Duration <= 0.01f)
        {
            Vector2? newDir = (ctx.UpdateFacing && dir.sqrMagnitude > 0.001f) ? dir.normalized : null;
            TeleportTo(ctx.TargetPos, newDir);
            ctx.ForceComplete();
            return;
        }

        _activeForce = ctx;
        _forceStartPos = rb.position;
        _forceElapsed = 0f;
    }
    //
    public void MoveTo(Vector2 dir, float fdt)
    {
        if (dir.sqrMagnitude > 0.001f)
        {
            FaceDir = dir.normalized;
            Runtime.CurrentDir = FaceDir;
            Vector2 newPos = rb.position + FaceDir * 5f * fdt;
            rb.MovePosition(newPos);
            Runtime.CurrentPos = newPos;
            Runtime.CurrentState = CharState.Moving;
        }
        else
        {
            Runtime.CurrentState = CharState.Idle;
        }
        AnimBody(FaceDir);
    }
    public void TeleportTo(Vector2 targetPos, Vector2? newFaceDir = null)
    {
        if (IsDead || rb == null) return;

        if (newFaceDir.HasValue && newFaceDir.Value.sqrMagnitude > 0.001f)
        {
            FaceDir = newFaceDir.Value.normalized;
            Runtime.CurrentDir = FaceDir;
        }
        rb.position = targetPos;
        transform.position = targetPos;
        Runtime.CurrentPos = targetPos;
        AnimBody(FaceDir);
    }
    private void UpdateForce(float fdt)
    {
        if (_activeForce == null) return;

        float dur = Mathf.Max(0.01f, _activeForce.Duration);
        _forceElapsed += fdt;
        float t = Mathf.Clamp01(_forceElapsed / dur);
        float eval = _activeForce.Curve != null ? _activeForce.Curve.Evaluate(t) : t;
        Vector2 nextPos = Vector2.Lerp(_forceStartPos, _activeForce.TargetPos, eval);

        if (_activeForce.StopMask.value != 0)
        {
            Vector2 step = nextPos - rb.position;
            if (step.sqrMagnitude > 0.0001f)
            {
                RaycastHit2D hit = Physics2D.Raycast(rb.position, step.normalized, step.magnitude, _activeForce.StopMask);
                if (hit.collider != null)
                {
                    Vector2 safePos = hit.point - step.normalized * 0.1f;
                    rb.MovePosition(safePos);
                    Runtime.CurrentPos = safePos;
                    FinishForce();
                    return;
                }
            }
        }

        rb.MovePosition(nextPos);
        Runtime.CurrentPos = nextPos;
        _activeForce.ForceUpdate(t);

        if (t >= 1f) FinishForce();
    }

    //
    public float ApplyDamage(float damage)
    {
        if (IsDead || damage <= 0f) return 0f;
        return Runtime.Stats.Get<GamePoint>("Health").Decay(damage);
    }
    //
    public override void AnimBody(Vector2 newDir, string trigger = null, int comboIndex = -1) {
        FaceDir = newDir;
        animBody.SetFloat("MoveX", newDir.x);
        animBody.SetFloat("MoveY", newDir.y);
        if (Runtime != null) {
            animBody.SetBool("IsMoving", Runtime.CurrentState == CharState.Moving);
            animBody.SetBool("IsDead", Runtime.CurrentState == CharState.Died);
            animBody.SetBool("IsCasting", Runtime.CurrentState == CharState.Casting);
        }

        base.AnimBody(newDir, trigger, comboIndex);
    }
    //

    private void FinishForce()
    {
        var finished = _activeForce;
        _activeForce = null;
        finished?.ForceComplete();
    }
    public void CancelForce()
    {
        if (_activeForce == null) return;
        var canceled = _activeForce;
        _activeForce = null;
        canceled?.ForceCancel();
    }
}
