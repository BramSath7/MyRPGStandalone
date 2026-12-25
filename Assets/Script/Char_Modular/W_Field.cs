using UnityEngine;

public class W_Field : MonoBehaviour {
    private void OnTriggerEnter2D(Collider2D collision)
    {
        GameSpawner.Instance.OnCombatStart();
    }
}