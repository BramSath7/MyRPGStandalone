using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

public class Object_Character : MonoBehaviour, IDamageable, IHealable, IForceable {
    public Unit Runtime;
    public Rigidbody2D rb;
    public Animator animBody;
    public AudioSource walk;
    public Vector2 FaceDir;
    public Vector2 InputDir;
    public Vector2 Position => transform.position;
    bool ITargetable.IsValid => gameObject.activeSelf;
    bool IForceable.CanBeMoved => Runtime.Status.CanBeForced();
        public bool IsPlayer => Runtime?.IsPlayer ?? false;
    public bool IsDead => !Runtime.IsAlive; 
    public float Udt { get; set; }
    public float Fixed {  get; set; }
    //
    private ForceContext _activeForce;
    private Vector2 _forceStartPos;
    private float _forceElapsed;
    private bool _isForced => _activeForce != null;
    //
    private AnimatorOverrideController _overrideController;
    //
    public List<AbilityObj> abilityObjs;
    public Dictionary<string, AbilityObj> colliderMap = new();
    // 
    private void Awake() {
        rb = GetComponent<Rigidbody2D>();
        animBody = GetComponent<Animator>();
        walk = GetComponent<AudioSource>();
        if (animBody != null && animBody.runtimeAnimatorController != null) {
            _overrideController = new AnimatorOverrideController(animBody.runtimeAnimatorController);
            animBody.runtimeAnimatorController = _overrideController;
        }
    }
    private void OnDestroy() {
        NotifyTime.OnTick -= OnUpdate;
        NotifyTime.OnFix -= OnFixed;
        GameNotify.OnMove -= InputMove;
        Runtime = null;
    }
    //
    public void BindObject(Unit u) {
        Runtime = u;
        if (Runtime == null) return;
        Runtime.LoadedUnit = this;
        colliderMap.Clear();
        foreach (var col in abilityObjs) {
            colliderMap[col.Group] = col;
        }
    }
    public void OnCombatStart() {
        NotifyTime.OnTick += OnUpdate;
        NotifyTime.OnFix += OnFixed;
        if (Runtime.IsPlayer) {
            GameNotify.OnMove += InputMove;
        }
    }
    public void OnCombatEnd() {
        NotifyTime.OnTick -= OnUpdate;
        NotifyTime.OnFix -= OnFixed;
        if (Runtime.IsPlayer) {
            GameNotify.OnMove -= InputMove;
        }
    }
    private void OnUpdate(float dt) {
        if (Runtime == null) return;
        Runtime.Update(dt);
        if (Runtime.IsAlive) {
            Udt += dt;
        } else if (!Runtime.IsAlive) {
            Runtime.UnitDied();
            return;
        }
    }
    private void OnFixed(float fdt) {
        Fixed = fdt;
        if (_isForced) {
            UpdateForce(fdt);
            return;
        }
        if (!Runtime.IsAI) {
            MoveTo(Runtime.Status.CanMove() ? InputDir : Vector2.zero, fdt);
        }
    }
    //
    private void InputMove(Vector2 dir) => InputDir = dir;
    public void MoveTo(Vector2 dir, float fdt) {
        if (dir.sqrMagnitude > 0.001f) {
            FaceDir = dir.normalized;
            Runtime.CurrentDir = FaceDir;
            Vector2 newPos = rb.position + FaceDir * 5f * fdt;
            rb.MovePosition(newPos);
            Runtime.CurrentPos = newPos;
            Runtime.CurrentState = CharState.Moving;
        } else {
            Runtime.CurrentState = CharState.Idle;
        }
        AnimBody(FaceDir);
    }
    public void TeleportTo(Vector2 targetPos, Vector2? newFaceDir = null) {
        if (IsDead || rb == null) return;

        if (newFaceDir.HasValue && newFaceDir.Value.sqrMagnitude > 0.001f) {
            FaceDir = newFaceDir.Value.normalized;
            Runtime.CurrentDir = FaceDir;
        }
        rb.position = targetPos;
        transform.position = targetPos;
        Runtime.CurrentPos = targetPos;
        AnimBody(FaceDir);
    }
    private void UpdateForce(float fdt) {
        if (_activeForce == null) return;

        float dur = Mathf.Max(0.01f, _activeForce.Duration);
        _forceElapsed += fdt;
        float t = Mathf.Clamp01(_forceElapsed / dur);
        float eval = _activeForce.Curve != null ? _activeForce.Curve.Evaluate(t) : t;
        Vector2 nextPos = Vector2.Lerp(_forceStartPos, _activeForce.TargetPos, eval);

        if (_activeForce.StopMask.value != 0) {
            Vector2 step = nextPos - rb.position;
            if (step.sqrMagnitude > 0.0001f) {
                RaycastHit2D hit = Physics2D.Raycast(rb.position, step.normalized, step.magnitude, _activeForce.StopMask);
                if (hit.collider != null) {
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
    public void BindAbilityClip(string defaultClipName, AnimationClip newClip) {
        if (_overrideController == null || string.IsNullOrEmpty(defaultClipName)) return;
        _overrideController[defaultClipName] = newClip;
    }

    public void UnbindAbilityClip(string defaultClipName) {
        if (_overrideController == null || string.IsNullOrEmpty(defaultClipName)) return;
        _overrideController[defaultClipName] = null;
    }
    public void AnimBody(Vector2 newDir, string trigger = null, int comboIndex = -1) {
        if (animBody == null || Runtime == null) return;
        if (!string.IsNullOrEmpty(trigger) && newDir.sqrMagnitude > 0.001f) {
            FaceDir = newDir.normalized;
            Runtime.CurrentDir = FaceDir;
        }
        Vector2 animDir = newDir.sqrMagnitude > 0.001f ? newDir.normalized : FaceDir;
        animBody.SetFloat("MoveX", animDir.x);
        animBody.SetFloat("MoveY", animDir.y);
        animBody.SetBool("IsMoving", Runtime.CurrentState == CharState.Moving);
        animBody.SetBool("IsDead", Runtime.CurrentState == CharState.Died);
        animBody.SetBool("IsCasting", Runtime.CurrentState == CharState.Casting);
        if (comboIndex >= 0) {
            animBody.SetInteger("ComboIndex", comboIndex);
        }
        if (!string.IsNullOrEmpty(trigger)) {
            animBody?.SetTrigger(trigger);
        }
    }
    // 
    public float ApplyDamage(float damage) {
        if (IsDead || damage <= 0f) return 0f;
        return Runtime.Stats.Get<GamePoint>("Health").Decay(damage);
    }
    public float ApplyHeal(float heal) {
        if (IsDead || heal <= 0f) return 0f;
        return Runtime.Stats.Get<GamePoint>("Health").Regen(heal);
    }
    public Context_Damage HandleDamage(Context_Damage applied) {
        if (IsDead || applied == null || applied.BaseDamage <= 0f)
            return applied;
        applied.ApplyAttacked();                                    // Counter 
        if (IsDead) return applied;
        if (Runtime.Stats.Has("Invulnerablility")) {
            applied.FinalDmg = 0f;
            Runtime.ApplyBlocked(applied);
            return applied;
        }
        var blockStat = Runtime.Stats.Get<GamePoint>("Block");
        if (blockStat != null && blockStat.HasValue()) {
            blockStat.ModifyCurrent(-1);
            applied.FinalDmg = 0f;
            Runtime.ApplyBlocked(applied);
            return applied;
        }
        float incomingDmg = applied.RawDamage;
        if (!applied.DEFPen) {
            var defStat = Runtime.Stats.Get("DEF");
            float defValue = defStat != null ? Mathf.Max(0f, defStat.Value) : 0f;
            float multiplier = 100f / (100f + defValue);
            incomingDmg = Mathf.Max(1f, incomingDmg * multiplier);
        }
        float absorb = 0f;
        if (!applied.IgnoreShield) {
            var shieldStat = Runtime.Stats.Get<GamePoint>("Shield");
            if (shieldStat != null && shieldStat.Current > 0f) {
                absorb = Mathf.Abs(shieldStat.ModifyCurrent(-incomingDmg));
                incomingDmg = Mathf.Max(0f, incomingDmg - absorb);
            }
        }
        if (incomingDmg > 0f) {
            float healthLost = Runtime.Stats.Get<GamePoint>("Health").ModifyCurrent(-incomingDmg);
            applied.FinalDmg = Mathf.Abs(healthLost);
        }
        else {
            applied.FinalDmg = 0f;
        }
        if (applied.FinalDmg > 0f|| absorb > 0f) {
            applied.ApplyOnHit();                                   // Reflect Dmg - Lifesteal 
            if (IsDead) {
                applied.ApplyOnKill();
                Runtime.UnitDied();
            }
        }
        return applied;
    }
    public Context_Heal HandleHeal(Context_Heal applied) {
        float modifiedHeal = applied.BaseAmount * Runtime.Stats.Get<GamePoint>("HealReceived")?.Value ?? 1f;
        applied.FinalAmount = Mathf.Max(0f, modifiedHeal);
        var hp = Runtime.Stats.Get<GamePoint>("Health");
        float misingHP = hp.Missing;
        float actualHealed = Mathf.Min(applied.FinalAmount, misingHP);
        float overheal = applied.FinalAmount - actualHealed;
        if (overheal > 0f && applied.AllowOverHeal) {
            //
        }

        return applied;
    }
    public void ApplyBuff(Buff_Inst eff) => Runtime.HandleBuff(eff);
    public void ApplyForce(ForceContext ctx) {
        if (IsDead || rb == null || ctx == null) return;

        if (_activeForce != null)
            CancelForce();

        // Hentakan Knockback memutus ability yang sedang di-cast
        if (ctx.Type == ForceType.Knockback) {
            Runtime.Abilities?.CancelAll(); // Sesuaikan jika ada method pembatal cast aktif
        }

        Vector2 dir = ctx.TargetPos - rb.position;
        if (ctx.UpdateFacing && dir.sqrMagnitude > 0.001f) {
            FaceDir = dir.normalized;
            Runtime.CurrentDir = FaceDir;
            AnimBody(FaceDir);
        }

        ctx.ForceStart();

        if (ctx.Type == ForceType.Blink || ctx.Duration <= 0.01f) {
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
    private void FinishForce() {
        var finished = _activeForce;
        _activeForce = null;
        finished?.ForceComplete();
    }
    public void CancelForce() {
        if (_activeForce == null) return;
        var canceled = _activeForce;
        _activeForce = null;
        canceled?.ForceCancel();
    }
    //
    public List<Hitbox_Ability> GetHitboxes(string group, int comboIndex = 0) {
        if (!colliderMap.TryGetValue(group, out var abObj)) return null;
        if (comboIndex < 0 || comboIndex >= abObj.Combo.Count) return null;

        return abObj.Combo[comboIndex].Hitboxes;
    }
}

[System.Serializable]
public class AbilityObj {
    public string Group;
    public List<Obj_Hitboxes> Combo = new();
    public Obj_Aim AIM;
}
[System.Serializable]
public class Obj_Hitboxes {
    public List<Hitbox_Ability> Hitboxes = new();
    public void StopAll() {
        if (Hitboxes == null) return;
        foreach (var hb in Hitboxes) {
            if (hb != null && hb.gameObject.activeSelf) {
                hb.gameObject.SetActive(false);
            }
        }
    }
}