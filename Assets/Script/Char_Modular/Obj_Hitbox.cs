using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Hitbox_Ability : MonoBehaviour {
    public event System.Action<Collider2D> OnHit;
    private Collider2D col;
    private readonly HashSet<IHitable> hits = new();
    private void Awake()
    {
        col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }
    // Otomatis terpanggil saat GameObject atau Script ini dicentang (aktif) di Animasi
    private void OnEnable()
    {
        hits.Clear();
        if (col != null) col.enabled = true;
    }
    // Otomatis terpanggil saat GameObject atau Script ini di-uncheck (nonaktif) di Animasi
    private void OnDisable()
    {
        if (col != null) col.enabled = false;
        hits.Clear();
    }
    private void OnTriggerEnter2D(Collider2D other)
    {
        // Mencegah trigger jalan jika script sedang nonaktif
        if (!enabled) return;

        IHitable target = other.GetComponentInParent<IHitable>();
        if (target != null)
        {
            // Hanya memukul target yang sama 1 kali per siklus aktif
            if (hits.Add(target))
            {
                target.OnHit();
                OnHit?.Invoke(other);
            }
        }
    }
}
