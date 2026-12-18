using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
public class S_Obj_Wave : MonoBehaviour
{
    [Header("Wave Expansion")]
    public float StartScale = 0.5f;
    public float MaxScale = 5f;
    public float ExpandDuration = 0.45f; // Durasi gelombang membesar dari kecil ke maksimal

    public event Action<Collider2D> OnWaveHit;

    private float timer;
    private bool isExpanding;
    private readonly HashSet<Collider2D> hitTargets = new();

    private void Awake() {
        // Pastikan Rigidbody2D bertipe Kinematic & Collider bertipe Trigger
        var rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        GetComponent<Collider2D>().isTrigger = true;

        gameObject.SetActive(false);
    }

    public void TriggerWave() {
        hitTargets.Clear();
        timer = 0f;
        isExpanding = true;

        transform.localScale = Vector3.one * StartScale;
        gameObject.SetActive(true);
        NotifyTime.OnTick += OnUpdate;
    }
    private void OnDisable() {
        NotifyTime.OnTick -= OnUpdate;
        OnWaveHit -= null;
    }
    private void OnUpdate(float dt) {
        if (!isExpanding) return;

        timer += dt;
        float progress = Mathf.Clamp01(timer / ExpandDuration);

        // Interpolasi skala dari StartScale ke MaxScale
        float currentScale = Mathf.Lerp(StartScale, MaxScale, progress);
        transform.localScale = Vector3.one * currentScale;

        if (progress >= 1f) {
            isExpanding = false;
            gameObject.SetActive(false); // Otomatis mati setelah mencapai radius maksimal
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isExpanding) return;

        // Pastikan 1 target hanya terkena 1x dalam 1 gelombang
        if (hitTargets.Add(other))
        {
            OnWaveHit?.Invoke(other);
        }
    }
}
