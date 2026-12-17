
using UnityEngine;

public class LootPickup : MonoBehaviour
{
    [SerializeField] private string _itemId = "Iron"; // Iron, Carbon, Silica, Resin, Concentrate
    [SerializeField] private int _amount = 1;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        var inventory = other.GetComponent<InventoryAndSynthesis>();
        if (inventory != null)
        {
            inventory.AddItem(_itemId, _amount);
            Destroy(gameObject);
        }
    }
}
