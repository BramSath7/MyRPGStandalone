using UnityEngine;

public class Obj_interact : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other) {
        if (other.TryGetComponent<IHitable>(out var player)) {

        }
    }
}
