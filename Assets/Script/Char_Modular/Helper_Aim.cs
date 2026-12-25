using System;
using System.Collections.Generic;
using UnityEngine;

public static class Helper_Aim {
    public static void ApplyShapeTransform(this ShapeData data, Transform targetTransform)
    {
        if (targetTransform == null || data == null) return;
        bool isActive = data.Shape != AreaShape.None;
        if (targetTransform.gameObject.activeSelf != isActive)
            targetTransform.gameObject.SetActive(isActive);
        if (isActive)
            targetTransform.localScale = data.GetVisualScale();
    }
    public static Vector3 GetVisualScale(this ShapeData data)
    {
        switch (data.Shape)
        {
            case AreaShape.Circle:
            case AreaShape.Ring:
            case AreaShape.Cone:
                float diameter = data.Radius * 2f;
                return new Vector3(diameter, diameter, 1f);

            case AreaShape.Box:
                return new Vector3(data.Size.x, data.Size.y, 1f);

            case AreaShape.Point:
            default:
                return Vector3.one;
        }
    }
    public static Vector2 ClampOffsetByShape(this ShapeData boundary, Vector2 normalizedDelta, Vector2 fallbackDir)
    {
        if (boundary == null) return Vector2.zero;

        float mag = Mathf.Clamp01(normalizedDelta.magnitude);
        Vector2 safeFallback = fallbackDir.sqrMagnitude > 0.001f ? fallbackDir.normalized : Vector2.right;
        Vector2 dir = mag > 0.001f ? normalizedDelta.normalized : safeFallback;

        switch (boundary.Shape)
        {
            case AreaShape.Point:
            case AreaShape.None:
                return Vector2.zero;

            case AreaShape.Circle:
                return dir * (boundary.Radius * mag);

            case AreaShape.Ring:
                float ringDist = Mathf.Lerp(boundary.InnerRadius, boundary.Radius, mag);
                return dir * ringDist;

            case AreaShape.Box:
                Vector2 halfBox = boundary.Size * 0.5f;
                return new Vector2(
                    Mathf.Clamp(normalizedDelta.x, -1f, 1f) * halfBox.x,
                    Mathf.Clamp(normalizedDelta.y, -1f, 1f) * halfBox.y
                );

            case AreaShape.Cone:
                float maxHalfAngle = boundary.Angle * 0.5f;
                float signedAngle = Vector2.SignedAngle(safeFallback, dir);
                float clampedAngle = Mathf.Clamp(signedAngle, -maxHalfAngle, maxHalfAngle);
                Vector2 clampedDir = Quaternion.Euler(0f, 0f, clampedAngle) * safeFallback;
                return clampedDir * (boundary.Radius * mag);
            case AreaShape.Custom:
                return boundary.Custom != null ? boundary.Custom.ClampOffset(normalizedDelta, safeFallback) : Vector2.zero;
            default:
                return dir * (boundary.Radius * mag);
        }
    }
    public static float GetAngleFromDir(this Vector2 dir)
        => dir.sqrMagnitude <= 0.0001f ? 0f : Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
    public static Quaternion GetRotationFromDir(this Vector2 dir)
        => Quaternion.Euler(0f, 0f, dir.GetAngleFromDir());
    public static void FindTargetsInShape(this ShapeData shapeData, Vector2 center, Vector2 direction, LayerMask mask, int maxTargets, List<ITargetable> results)
    {
        results.Clear();
        if (shapeData == null || shapeData.Shape == AreaShape.None) return;

        Collider2D[] hits = Array.Empty<Collider2D>();

        switch (shapeData.Shape)
        {
            case AreaShape.Point:
            case AreaShape.Circle:
            case AreaShape.Ring:
            case AreaShape.Cone:
                hits = Physics2D.OverlapCircleAll(center, shapeData.Radius, mask);
                break;
            case AreaShape.Box:
                float boxAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                hits = Physics2D.OverlapBoxAll(center, shapeData.Size, boxAngle, mask);
                break;
        }

        if (hits.Length == 0) return;

        Array.Sort(hits, (a, b) => {
            float distA = ((Vector2)a.transform.position - center).sqrMagnitude;
            float distB = ((Vector2)b.transform.position - center).sqrMagnitude;
            return distA.CompareTo(distB);
        });

        float innerSqr = shapeData.InnerRadius * shapeData.InnerRadius;
        float halfCone = shapeData.Angle * 0.5f;

        foreach (var hit in hits)
        {
            if (maxTargets > 0 && results.Count >= maxTargets) break;
            if (!hit.TryGetComponent<ITargetable>(out var target)) continue;

            Vector2 toTarget = (Vector2)hit.transform.position - center;

            if (shapeData.Shape == AreaShape.Ring && toTarget.sqrMagnitude < innerSqr)
                continue;

            if (shapeData.Shape == AreaShape.Cone && Vector2.Angle(direction, toTarget) > halfCone)
                continue;

            if (!results.Contains(target))
                results.Add(target);
        }
    }
    public static void FindTargetsAlongRay(this Vector2 origin, Vector2 direction, float distance, LayerMask mask, int maxTargets, List<ITargetable> results)
    {
        results.Clear();
        if (distance <= 0.01f) return;

        var hits = Physics2D.RaycastAll(origin, direction, distance, mask);
        foreach (var hit in hits)
        {
            if (maxTargets > 0 && results.Count >= maxTargets) break;
            if (hit.collider == null || !hit.collider.TryGetComponent<ITargetable>(out var target)) continue;

            if (!results.Contains(target))
                results.Add(target);
        }
    }
}
