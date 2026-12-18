using UnityEngine;
using UnityEngine.EventSystems;

public class Obj_Unit_UI : Obj_Unit, IPointerClickHandler
{
    public bool PlayIdleOnBind = true;

    public override void BindObject(Unit u)
    {
        base.BindObject(u);
        if (PlayIdleOnBind)
            AnimBody(Vector2.down);
    }

    // Contoh: Klik karakter di UI untuk memutar animasi preview atau ganti arah hadap
    public void OnPointerClick(PointerEventData eventData)
    {
        Vector2 nextDir = FaceDir == Vector2.down ? Vector2.right :
                          FaceDir == Vector2.right ? Vector2.up :
                          FaceDir == Vector2.up ? Vector2.left : Vector2.down;
        AnimBody(nextDir, "Basic", 0);
    }
}
