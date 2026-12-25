using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class CustomPolygonShape : CustomAimShape
{
    [Tooltip("Titik-titik sudut poligon lokal (menghadap ke kanan / +X)")]
    public List<Vector2> Points = new()
    {
        new Vector2(0f, -0.5f),
        new Vector2(4f, -2f),
        new Vector2(4f, 2f),
        new Vector2(0f, 0.5f)
    };

    public override void FindTargets(Vector2 center, Vector2 direction, LayerMask mask, int maxTargets, List<ITargetable> results)
    {
        results.Clear();
        if (Points == null || Points.Count < 3) return;

        // Cari bounding radius terjauh dari titik poligon untuk filter awal Physics2D
        float maxRadiusSqr = 0f;
        for (int i = 0; i < Points.Count; i++)
            maxRadiusSqr = Mathf.Max(maxRadiusSqr, Points[i].sqrMagnitude);

        float maxRadius = Mathf.Sqrt(maxRadiusSqr);
        var hits = Physics2D.OverlapCircleAll(center, maxRadius, mask);
        if (hits.Length == 0) return;

        Quaternion invRot = Quaternion.Inverse(direction.GetRotationFromDir());

        foreach (var hit in hits)
        {
            if (maxTargets > 0 && results.Count >= maxTargets) break;
            if (!hit.TryGetComponent<ITargetable>(out var target)) continue;

            // Ubah posisi target ke ruang lokal poligon
            Vector2 localPos = invRot * ((Vector2)hit.transform.position - center);

            if (IsPointInPolygon(localPos, Points) && !results.Contains(target))
                results.Add(target);
        }
    }

    private bool IsPointInPolygon(Vector2 p, List<Vector2> poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
        {
            if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
            {
                inside = !inside;
            }
        }
        return inside;
    }
}
[Serializable]
public class CustomMultiCircleShape : CustomAimShape
{
    public List<Vector2> LocalOffsets = new()
    {
        new Vector2(0f, 0f),
        new Vector2(2f, 1.5f),
        new Vector2(2f, -1.5f)
    };
    public float CircleRadius = 1f;

    public override void FindTargets(Vector2 center, Vector2 direction, LayerMask mask, int maxTargets, List<ITargetable> results)
    {
        results.Clear();
        Quaternion rot = direction.GetRotationFromDir();

        foreach (var offset in LocalOffsets)
        {
            Vector2 worldPoint = center + (Vector2)(rot * offset);
            var hits = Physics2D.OverlapCircleAll(worldPoint, CircleRadius, mask);

            foreach (var hit in hits)
            {
                if (maxTargets > 0 && results.Count >= maxTargets) return;
                if (hit.TryGetComponent<ITargetable>(out var target) && !results.Contains(target))
                    results.Add(target);
            }
        }
    }
}
