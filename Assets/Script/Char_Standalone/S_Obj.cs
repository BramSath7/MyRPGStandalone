using System.Collections.Generic;
using UnityEngine;

public class Object_Character : MonoBehaviour, IDamageable {
    public Unit Runtime;
    public Rigidbody2D rb;
    public Animator anim;
    public AudioSource walk;
    public AudioSource Ability;
    public Vector2 FaceDir;
    public Vector2 InputDir;
    public bool IsPlayer => Runtime?.IsPlayer ?? false;
    public bool IsDead => !Runtime.IsAlive; 
    public List<AbilityObj> abilityObjs;
    public Dictionary<string, AbilityObj> colliderMap = new();
    // 
    public float Udt { get; set; }
    public float Fixed {  get; set; }
    private void Awake() {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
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
            GameNotify.PlayerDied();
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
        HandleAnim(FaceDir);
    }
    //
    public void HandleAnim(Vector2 newDir, string trigger = null, int comboIndex = -1) {
        anim.SetFloat("MoveX", newDir.x);
        anim.SetFloat("MoveY", newDir.y);
        //
        anim.SetBool("IsMoving", Runtime.CurrentState == CharState.Moving);
        anim.SetBool("IsDead", Runtime.CurrentState == CharState.Died);
        anim.SetBool("IsCasting", Runtime.CurrentState == CharState.Casting);
        if (comboIndex >= 0) {
            anim.SetInteger("ComboIndex", comboIndex);
        }
        if (!string.IsNullOrEmpty(trigger)) {
            anim?.SetTrigger(trigger);
        }
    }
    // 
    public void ApplyDamage(float damage) {

    }
    public void ApplyBuff(Buff_Inst eff) => Runtime.Buff.Add(eff);
    // Dash 
    public void ApplyForce(Vector2 dir, float dist) {
        Vector2 newPos = rb.position + dir * dist;
        rb.MovePosition(newPos);
        Runtime.CurrentPos = newPos;
        Runtime.CurrentDir = dir.normalized;
    }
}

[System.Serializable]
public class AbilityObj {
    public string Group;
    public List<Obj_Hitboxes> Combo = new();
    public Obj_Aim AIM;
    public S_Obj_Wave Wave;
}
[System.Serializable]
public class Obj_Hitboxes {
    public List<Hitbox_Ability> Hitboxes = new();
}