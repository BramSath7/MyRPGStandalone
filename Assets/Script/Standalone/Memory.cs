
using UnityEngine;

public class MemoryTraceInteractable : MonoBehaviour
{
    private MemoryTraceData _traceData;

    public void Initialize(MemoryTraceData data)
    {
        _traceData = data;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (SamsaraCycleManager.Instance != null && _traceData != null)
        {
            SamsaraCycleManager.Instance.RecoverMemoryTrace(other.gameObject);
            Destroy(gameObject);
        }
    }
}

