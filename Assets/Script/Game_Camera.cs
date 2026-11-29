using UnityEngine;
public class Game_Camera : MonoBehaviour {
    public static Game_Camera Instance { get; private set; }

    [Header("Bounds")]
    public Vector2 minRange;
    public Vector2 maxRange;

    [Header("Follow Settings")]
    public Transform Target;
    [Tooltip("Kecepatan kehalusan Lerp (semakin besar = semakin cepat menempel ke target)")]
    public float smoothSpeed = 10f;

    private bool isSubscribed;

    private void Awake() {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    public void SetRange(Vector2 min, Vector2 max) {
        minRange = min;
        maxRange = max;
    }

    public void SetTarget(Transform tgt, bool snapImmediately = true)
    {
        Target = tgt;

        if (Target != null)
        {
            if (snapImmediately)
            {
                transform.position = GetClampedTargetPos();
            }

            if (!isSubscribed)
            {
                NotifyTime.OnLate += OnLateUpdate;
                isSubscribed = true;
            }
        }
        else
        {
            Unsubscribe();
        }
    }

    private void Unsubscribe()
    {
        if (isSubscribed)
        {
            NotifyTime.OnLate -= OnLateUpdate;
            isSubscribed = false;
        }
    }

    private Vector3 GetClampedTargetPos()
    {
        return new Vector3(
            Mathf.Clamp(Target.position.x, minRange.x, maxRange.x),
            Mathf.Clamp(Target.position.y, minRange.y, maxRange.y),
            transform.position.z
        );
    }

    public void OnLateUpdate(float dt)
    {
        if (Target == null) return;

        Vector3 desired = GetClampedTargetPos();

        // Lerp independen terhadap framerate (tidak berubah kecepatannya di 60Hz maupun 144Hz)
        float t = 1f - Mathf.Exp(-smoothSpeed * dt);
        transform.position = Vector3.Lerp(transform.position, desired, t);
    }
}
