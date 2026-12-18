using UnityEngine;

public abstract class Obj_Unit : MonoBehaviour {
    public Unit Runtime;
    public Animator animBody;
    public Vector2 FaceDir = Vector2.down;

    protected virtual void Awake() {
        if (animBody == null) animBody = GetComponent<Animator>();
    }

    public virtual void BindObject(Unit u)
    {
        Runtime = u;
        if (Runtime == null) return;
        //Runtime.LoadedUnit = this;
    }

    public virtual void AnimBody(Vector2 newDir, string trigger = null, int comboIndex = -1)
    {
        if (animBody == null) return;
        FaceDir = newDir;
        animBody.SetFloat("MoveX", newDir.x);
        animBody.SetFloat("MoveY", newDir.y);

        if (Runtime != null)
        {
            animBody.SetBool("IsMoving", Runtime.CurrentState == CharState.Moving);
            animBody.SetBool("IsDead", Runtime.CurrentState == CharState.Died);
            animBody.SetBool("IsCasting", Runtime.CurrentState == CharState.Casting);
        }

        if (comboIndex >= 0)
            animBody.SetInteger("ComboIndex", comboIndex);

        if (!string.IsNullOrEmpty(trigger))
            animBody.SetTrigger(trigger);
    }
}
