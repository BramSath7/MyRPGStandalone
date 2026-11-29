using UnityEngine;

public class Game_NPC : MonoBehaviour {
    public Animator anim;
    public AudioSource aud;
    public UI_Pop popUp;
    private void Awake() {
        anim = GetComponent<Animator>();
        aud = GetComponent<AudioSource>();
    }
    public void InitPopup(string name, string message, System.Action<int> events) {
        popUp = new UI_Pop() {
            Name = name,
            Message = message
        };
        if (events != null) {
            popUp.OnPop += events;
        }
    }
    public void SetPop(int part, System.Action act){
        if (popUp == null) return;
        popUp.AddAction(part, act);
    }
    private void OnTriggerEnter2D(Collider2D other) {
        if (other.TryGetComponent<IDamageable>(out var target)) {
            if (target.IsPlayer) {
                GameNotify.PlayerDetected();
                var ui = Game_UI.instance?.OpenPopup("Interact");
                ui.GetComponent<UI_Popup>().Initialize(popUp);
            }
        }
    }
    public void OnDestroy() {
        popUp?.ClearEvents();
    }
}