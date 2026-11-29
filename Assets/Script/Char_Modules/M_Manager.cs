using UnityEngine;

public class M_Manager : MonoBehaviour {
    public Char_Data Challenger;
    private Char_Runtime _active;
    private async void Start() {
        Debug.Log("Memulai initial");
        _active = await Game_Addressable.Instance?.Initialize(Challenger);
    }
    private void StartCombat() {
        var ability_001 = _active.Ability.Abilities[0];
        
    }
    private void OnDestroy() {
        if (Challenger != null && Game_Addressable.Instance != null) {
            foreach (var a in Challenger.Abilities) {
                Game_Addressable.Instance.ReleaseAbility(a);
            }
        }
    }
}
