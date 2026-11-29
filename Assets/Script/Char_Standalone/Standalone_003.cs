using UnityEngine;

public class Standalone_003 : Unit {
    public override void OnInstance(int level = 1) {
    }
    public override void OnCombatStart() {
        Energy.OnEmpty += OnMana;
        
    }
    public override void OnCombatEnd() {
        Energy.OnEmpty -= OnMana;
    }
    private void OnMana() {

    }
}
