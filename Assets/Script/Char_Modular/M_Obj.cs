using System.Collections.Generic;
using UnityEngine;

public class Object_Character : MonoBehaviour, ITargetable, IDamageable {
    public Unit Runtime;
    public Rigidbody2D rb;
    public Animator animBody;
    public AudioSource walk;
    public AudioSource Ability;
    public Vector2 FaceDir;
    public Vector2 InputDir;
    Vector2 ITargetable.Position => transform.position;
    bool ITargetable.IsValid => gameObject.activeSelf;
    bool IDamageable.IsPlayer => Runtime?.IsPlayer ?? false;
    bool IDamageable.IsDead => !Runtime.IsAlive;
    public bool IsPlayer => Runtime?.IsPlayer ?? false;
    public bool IsDead => !Runtime.IsAlive; 
    public List<AbilityObj> abilityObjs;
    public Dictionary<string, AbilityObj> colliderMap = new();
    // 
    public float Udt { get; set; }
    public float Fixed {  get; set; }
    private void Awake() {
        rb = GetComponent<Rigidbody2D>();
        animBody = GetComponent<Animator>();
        walk = GetComponent<AudioSource>();
        Ability = transform.Find("Ability").GetComponent<AudioSource>();
    }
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
    private void OnDestroy() {
        NotifyTime.OnTick -= OnUpdate;
        NotifyTime.OnFix -= OnFixed;
        GameNotify.OnMove -= InputMove;
        Runtime = null;
    }
    private void InputMove(Vector2 dir) => InputDir = dir;
    //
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
        if (!Runtime.IsAI) {
            MoveTo(InputDir, fdt);
        }
    }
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
    //
    public void AnimBody(Vector2 newDir, string trigger = null, int comboIndex = -1) {
        animBody.SetFloat("MoveX", newDir.x);
        animBody.SetFloat("MoveY", newDir.y);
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
    public void AnimAbility(AudioClip clip) {
        Ability.PlayOneShot(clip);
    }
    // 
    public float ApplyDamage(float damage) {
        if (IsDead || damage <= 0f) return 0f;
        return Runtime.Stats.Get<GamePoint>("Health").Decay(damage);
    }
    public Context_Damage HandleDamage(Context_Damage applied) {
        if (IsDead || applied == null || applied.BaseDamage <= 0f)
            return applied;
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
            applied.ApplyOnHit();
            if (IsDead) {
                applied.ApplyOnKill();
                Runtime.UnitDied();
            }
        }
        return applied;
    }
    public void ApplyBuff(Buff_Inst eff) => Runtime.HandleBuff(eff);
    // Dash 
    public void HandleForce(Vector2 dir, float dist) {
        Vector2 newPos = rb.position + dir * dist;
        rb.MovePosition(newPos);
        Runtime.CurrentPos = newPos;
        Runtime.CurrentDir = dir.normalized;
    }
    public List<Hitbox_Ability> GetHitboxes(string group, int comboIndex = 0) {
        if (!colliderMap.TryGetValue(group, out var abObj)) return null;
        if (comboIndex < 0 || comboIndex >= abObj.Combo.Count) return null;

        return abObj.Combo[comboIndex].Hitboxes;
    }
    public List<Hitbox_Ability> GetAllHitboxes(string group) {
        if (!colliderMap.TryGetValue(group, out var abObj)) return null;

        List<Hitbox_Ability> result = new();
        for (int i = 0; i < abObj.Combo.Count; i++) {
            result.AddRange(abObj.Combo[i].Hitboxes);
        }
        return result;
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
}