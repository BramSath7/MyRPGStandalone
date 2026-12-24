using UnityEngine;

public abstract class Obj_Unit : MonoBehaviour {
    public Unit Runtime;
    public bool IsDead => !Runtime.IsAlive;
    //
    public Animator animBody;
    public AudioSource Aud;
    private AnimatorOverrideController _overrideController;
    protected virtual void Awake() {
        if (animBody == null) animBody = GetComponent<Animator>();
    }
    public virtual void BindObject(Unit u) {
        Runtime = u;
        if (Runtime == null) return;
    }
    public void BindBodyClip(string defaultClipName, AnimationClip newClip) {
        if (_overrideController == null || string.IsNullOrEmpty(defaultClipName)) return;
        _overrideController[defaultClipName] = newClip;
    }
    public void UnbindBodyClip(string defaultClipName) {
        if (_overrideController == null || string.IsNullOrEmpty(defaultClipName)) return;
        _overrideController[defaultClipName] = null;
    }
    public virtual void AnimBody(Vector2 newDir, string trigger = null, int comboIndex = -1) {
        if (comboIndex >= 0)
            animBody.SetInteger("ComboIndex", comboIndex);
        if (!string.IsNullOrEmpty(trigger))
            animBody.SetTrigger(trigger);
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
        if (incomingDmg > 0f)
        {
            float healthLost = Runtime.Stats.Get<GamePoint>("Health").ModifyCurrent(-incomingDmg);
            applied.FinalDmg = Mathf.Abs(healthLost);
        }
        else {  applied.FinalDmg = 0f;  }
        if (applied.FinalDmg > 0f || absorb > 0f)  {
            applied.ApplyOnHit();                                  
            if (IsDead) {
                applied.ApplyOnKill();
                Runtime.UnitDied();
            }
        }
        return applied;
    }
}
